using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.XR.ARFoundation;

namespace ARDarts
{
    /// <summary>Plays the game without a phone: the board hangs on a virtual wall and the mouse aims and throws.</summary>
    [DefaultExecutionOrder(-1000)]
    public sealed class PcMode : MonoBehaviour
    {
        // Regulation distances in metres.
        private const float BoardHeight = 1.73f;
        private const float ThrowDistance = 2.37f;

        [SerializeField] private ARDartsGameManager game;
        [SerializeField] private ARSession session;
        [SerializeField] private Camera playerCamera;
        [SerializeField] private GameObject room;
        [SerializeField] private GameObject crosshair;
        [SerializeField] private float aimDegrees = 12f;
        [SerializeField] private float swayDegrees = 0.35f;

        private bool holding;
        private Vector2 flickStart;
        private float flickStartTime;

        private void Awake()
        {
            if (Application.isMobilePlatform)
            {
                enabled = false;
                return;
            }

            session.gameObject.SetActive(false);
            foreach (MonoBehaviour part in playerCamera.GetComponents<MonoBehaviour>())
                part.enabled = false;
            foreach (MonoBehaviour part in playerCamera.transform.parent.GetComponents<MonoBehaviour>())
                part.enabled = false;

            playerCamera.fieldOfView = 20f;
            playerCamera.transform.position = new Vector3(0f, BoardHeight, 0f);
            room.SetActive(true);
            crosshair.SetActive(true);
        }

        private void Start()
        {
            game.StartOnPc(new Vector3(0f, BoardHeight, ThrowDistance), Quaternion.LookRotation(Vector3.up, Vector3.back));
        }

        private void Update()
        {
            if (Input.GetMouseButtonDown(0) && !EventSystem.current.IsPointerOverGameObject())
            {
                holding = true;
                flickStart = Input.mousePosition;
                flickStartTime = Time.time;
            }

            // The aim stays still during the flick.
            if (!holding)
                Aim(new Vector2(Input.mousePosition.x / Screen.width, Input.mousePosition.y / Screen.height));

            if (holding && Input.GetMouseButtonUp(0))
            {
                holding = false;
                game.Flick((Vector2)Input.mousePosition - flickStart, Time.time - flickStartTime);
            }
        }

        /// <summary>Turns the view with the mouse. The hand is never quite still, so the aim sways a little.</summary>
        private void Aim(Vector2 mouse)
        {
            float yaw = (Mathf.Clamp01(mouse.x) - 0.5f) * aimDegrees + Mathf.Sin(Time.time * 1.3f) * swayDegrees;
            float pitch = (0.5f - Mathf.Clamp01(mouse.y)) * aimDegrees + Mathf.Sin(Time.time * 1.9f) * swayDegrees;
            playerCamera.transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
        }
    }
}
