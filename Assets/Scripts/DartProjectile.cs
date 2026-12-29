using UnityEngine;

namespace ARDarts
{
    [RequireComponent(typeof(Rigidbody))]
    public sealed class DartProjectile : MonoBehaviour
    {
        [SerializeField] private float noseOffset = 0.12f;
        [SerializeField] private float alignmentSpeed = 12f;
        [SerializeField] private float missAfterSeconds = 3f;

        private Rigidbody body;
        private bool stuck;
        private ARDartsGameManager gameManager;

        public void Launch(Vector3 velocity, ARDartsGameManager owner)
        {
            gameManager = owner;
            body = GetComponent<Rigidbody>();
            body.isKinematic = false;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            body.velocity = velocity;
            body.angularVelocity = Vector3.zero;
            transform.rotation = Quaternion.LookRotation(velocity.normalized, Vector3.up);
            Invoke(nameof(Miss), missAfterSeconds);
        }

        private void Miss()
        {
            gameManager.ReportMiss();
            Destroy(gameObject);
        }

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
        }

        private void FixedUpdate()
        {
            if (stuck || body.velocity.sqrMagnitude < 0.1f)
                return;

            Quaternion target = Quaternion.LookRotation(body.velocity.normalized, Vector3.up);
            body.MoveRotation(Quaternion.Slerp(body.rotation, target, Time.fixedDeltaTime * alignmentSpeed));
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (stuck)
                return;

            DartboardScorer scorer = collision.collider.GetComponentInParent<DartboardScorer>();
            if (scorer == null)
                return;

            ContactPoint contact = collision.GetContact(0);
            stuck = true;
            CancelInvoke(nameof(Miss));
            body.isKinematic = true;
            body.velocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            transform.position = contact.point - transform.forward * noseOffset;
            transform.SetParent(scorer.transform, true);
            gameManager.ReportHit(scorer.ScoreWorldHit(contact.point), contact.point);
        }
    }
}
