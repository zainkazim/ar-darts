using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

namespace ARDarts
{
    public sealed class ARDartsGameManager : MonoBehaviour
    {
        [Header("AR")]
        [SerializeField] private Camera arCamera;
        [SerializeField] private ARRaycastManager raycastManager;
        [SerializeField] private ARPlaneManager planeManager;
        [SerializeField] private ARAnchorManager anchorManager;

        [Header("Prefabs")]
        [SerializeField] private GameObject dartboardPrefab;
        [SerializeField] private GameObject dartPrefab;

        [Header("Throw")]
        [SerializeField] private float minSwipePixels = 70f;
        [SerializeField] private float minThrowSpeed = 4.5f;
        [SerializeField] private float maxThrowSpeed = 13f;
        [SerializeField] private float aimAssistStrength = 0.35f;
        [SerializeField] private float spawnForwardOffset = 0.35f;
        [SerializeField] private float spawnDownOffset = 0.08f;

        [Header("UI")]
        [SerializeField] private Text statusText;
        [SerializeField] private Text scoreText;
        [SerializeField] private Text dartsText;
        [SerializeField] private Button resetButton;
        [SerializeField] private Button moveButton;

        private static readonly List<ARRaycastHit> RaycastHits = new List<ARRaycastHit>();

        private Transform board;
        private int totalScore;
        private int dartsThrown;
        private int dartsLanded;
        private int turnScore;
        private const int DartsPerTurn = 3;
        private Vector2 touchStart;
        private float touchStartTime;
        private bool touchBeganOnButton;

        private void Start()
        {
            if (resetButton != null)
                resetButton.onClick.AddListener(ResetRound);
            if (moveButton != null)
                moveButton.onClick.AddListener(MoveBoard);

            UpdateUi("Scan a wall or clear surface, then tap to place the board.");
        }

        private void OnEnable()
        {
            ARSession.stateChanged += OnSessionChanged;
        }

        private void OnDisable()
        {
            ARSession.stateChanged -= OnSessionChanged;
        }

        private void OnSessionChanged(ARSessionStateChangedEventArgs change)
        {
            if (change.state == ARSessionState.Unsupported)
                UpdateUi("This phone does not support augmented reality.");
            else if (change.state == ARSessionState.NeedsInstall)
                UpdateUi("Please install Google Play Services for AR.");
        }

        private void Update()
        {
            if (Input.touchCount == 0)
                return;

            Touch touch = Input.GetTouch(0);
            if (touch.phase == TouchPhase.Began)
                touchBeganOnButton = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject(touch.fingerId);
            if (touchBeganOnButton)
                return;

            if (board == null)
            {
                TryPlaceBoard(touch);
                return;
            }

            HandleThrowTouch(touch);
        }

        public void ReportMiss()
        {
            Land(0);
        }

        /// <summary>Takes the board and all darts away, so the board can be placed again.</summary>
        public void MoveBoard()
        {
            if (board != null)
                Destroy(board.gameObject);
            board = null;
            ShowSurfaces(true);
            ResetRound();
        }

        /// <summary>The found surfaces are only needed until the board is placed.</summary>
        private void ShowSurfaces(bool show)
        {
            if (planeManager == null)
                return;
            planeManager.enabled = show;
            foreach (ARPlane plane in planeManager.trackables)
                plane.gameObject.SetActive(show);
        }

        /// <summary>A turn is three darts, as in the real game. The total runs on.</summary>
        private void Land(int score)
        {
            if (dartsLanded % DartsPerTurn == 0)
                turnScore = 0;
            dartsLanded++;
            turnScore += score;
            totalScore += score;
            string result = score > 0 ? "+" + score + " points" : "Miss";
            UpdateUi(dartsLanded % DartsPerTurn == 0 ? result + ". Turn over: " + turnScore : result);
        }

        public void ReportHit(int score, Vector3 worldPoint)
        {
            Land(score);
        }

        public void ResetRound()
        {
            totalScore = 0;
            dartsThrown = 0;
            dartsLanded = 0;
            turnScore = 0;

            foreach (DartProjectile dart in FindObjectsOfType<DartProjectile>())
                Destroy(dart.gameObject);

            UpdateUi(board == null ? "Tap to place the board." : "Aim at the board and flick up to throw.");
        }

        private void TryPlaceBoard(Touch touch)
        {
            if (touch.phase != TouchPhase.Ended)
                return;

            if (!raycastManager.Raycast(touch.position, RaycastHits, TrackableType.PlaneWithinPolygon))
            {
                UpdateUi("No surface there yet. Move the phone slowly and try again.");
                return;
            }

            Pose pose = RaycastHits[0].pose;
            board = Instantiate(dartboardPrefab, pose.position, BoardRotation(pose)).transform;
            if (anchorManager != null)
                board.gameObject.AddComponent<ARAnchor>();

            ShowSurfaces(false);

            UpdateUi("Board placed. Aim at it and flick up to throw.");
        }

        /// <summary>Upright, with the 20 at the top. Flat on a wall, or facing the player on any other surface.</summary>
        private Quaternion BoardRotation(Pose surface)
        {
            Vector3 toCamera = arCamera.transform.position - surface.position;
            bool isWall = Mathf.Abs(surface.up.y) < 0.5f;
            Vector3 front = isWall ? surface.up * Mathf.Sign(Vector3.Dot(surface.up, toCamera)) : toCamera;
            front.y = 0f;
            if (front.sqrMagnitude < 0.001f)
            {
                front = -arCamera.transform.forward;
                front.y = 0f;
            }

            // Local +Y is the front of the board and local +Z points to the 20.
            return Quaternion.LookRotation(Vector3.up, front.normalized);
        }

        private void HandleThrowTouch(Touch touch)
        {
            if (touch.phase == TouchPhase.Began)
            {
                touchStart = touch.position;
                touchStartTime = Time.time;
                return;
            }

            if (touch.phase != TouchPhase.Ended)
                return;

            Vector2 swipe = touch.position - touchStart;
            float elapsed = Mathf.Max(Time.time - touchStartTime, 0.05f);

            if (swipe.y < minSwipePixels)
            {
                UpdateUi("Flick upward to throw.");
                return;
            }

            float speed01 = Mathf.Clamp01((swipe.y / elapsed) / 2200f);
            float speed = Mathf.Lerp(minThrowSpeed, maxThrowSpeed, speed01);
            ThrowDart(speed);
        }

        private void ThrowDart(float speed)
        {
            Vector3 spawnPosition = arCamera.transform.position
                + arCamera.transform.forward * spawnForwardOffset
                - arCamera.transform.up * spawnDownOffset;

            // The point on the board the phone is aimed at, pulled a little towards the middle.
            float distance = Vector3.Distance(board.position, arCamera.transform.position);
            Vector3 aimPoint = arCamera.transform.position + arCamera.transform.forward * distance;
            aimPoint = Vector3.Lerp(aimPoint, board.position, aimAssistStrength);

            // Thrown slightly upwards, so that gravity brings the dart back to the aimed point.
            Vector3 path = aimPoint - spawnPosition;
            float flightTime = path.magnitude / speed;
            Vector3 velocity = path / flightTime - Physics.gravity * flightTime * 0.5f;

            GameObject dartObject = Instantiate(dartPrefab, spawnPosition, Quaternion.LookRotation(velocity, Vector3.up));
            DartProjectile dart = dartObject.GetComponent<DartProjectile>();
            dart.Launch(velocity, this);

            dartsThrown++;
            UpdateUi("Dart thrown");
        }

        private void UpdateUi(string status)
        {
            if (statusText != null)
                statusText.text = status;

            if (scoreText != null)
                scoreText.text = "Score " + totalScore;

            if (dartsText != null)
                dartsText.text = "Darts " + dartsThrown;
        }
    }
}
