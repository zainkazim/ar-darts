using System.Collections.Generic;
using UnityEngine;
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

        private static readonly List<ARRaycastHit> RaycastHits = new List<ARRaycastHit>();

        private Transform board;
        private int totalScore;
        private int dartsThrown;
        private Vector2 touchStart;
        private float touchStartTime;

        private void Start()
        {
            if (resetButton != null)
                resetButton.onClick.AddListener(ResetRound);

            UpdateUi("Scan a wall or clear surface, then tap to place the board.");
        }

        private void Update()
        {
            if (Input.touchCount == 0)
                return;

            Touch touch = Input.GetTouch(0);
            if (board == null)
            {
                TryPlaceBoard(touch);
                return;
            }

            HandleThrowTouch(touch);
        }

        public void ReportHit(int score, Vector3 worldPoint)
        {
            totalScore += score;
            UpdateUi(score > 0 ? "+" + score + " points" : "Miss");
        }

        public void ResetRound()
        {
            totalScore = 0;
            dartsThrown = 0;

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
            board = Instantiate(dartboardPrefab, pose.position, BoardRotation(pose.position)).transform;
            if (anchorManager != null)
                board.gameObject.AddComponent<ARAnchor>();

            if (planeManager != null)
                planeManager.enabled = false;

            UpdateUi("Board placed. Aim at it and flick up to throw.");
        }

        private Quaternion BoardRotation(Vector3 boardPosition)
        {
            Vector3 toCamera = arCamera.transform.position - boardPosition;
            toCamera.y = 0f;
            if (toCamera.sqrMagnitude < 0.001f)
                toCamera = -arCamera.transform.forward;

            return Quaternion.LookRotation(toCamera.normalized, Vector3.up) * Quaternion.Euler(90f, 0f, 0f);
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

            Vector3 aimDirection = arCamera.transform.forward;
            if (board != null && aimAssistStrength > 0f)
            {
                Vector3 assisted = (board.position - spawnPosition).normalized;
                aimDirection = Vector3.Slerp(aimDirection, assisted, aimAssistStrength).normalized;
            }

            GameObject dartObject = Instantiate(dartPrefab, spawnPosition, Quaternion.LookRotation(aimDirection, Vector3.up));
            DartProjectile dart = dartObject.GetComponent<DartProjectile>();
            dart.Launch(aimDirection * speed, this);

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
