using UnityEngine;

namespace ARDarts
{
    public sealed class DartboardScorer : MonoBehaviour
    {
        [SerializeField] private float boardRadius = 0.225f;
        [SerializeField] private float innerBullRadius = 0.0127f;
        [SerializeField] private float outerBullRadius = 0.0318f;
        [SerializeField] private float tripleInnerRadius = 0.099f;
        [SerializeField] private float tripleOuterRadius = 0.107f;
        [SerializeField] private float doubleInnerRadius = 0.162f;
        [SerializeField] private float doubleOuterRadius = 0.170f;

        private static readonly int[] SegmentValues =
        {
            20, 1, 18, 4, 13, 6, 10, 15, 2, 17,
            3, 19, 7, 16, 8, 11, 14, 9, 12, 5
        };

        public int ScoreWorldHit(Vector3 worldPoint)
        {
            Vector3 local = transform.InverseTransformPoint(worldPoint);
            float radius = new Vector2(local.x, local.z).magnitude;

            if (radius > boardRadius)
                return 0;

            if (radius <= innerBullRadius)
                return 50;

            if (radius <= outerBullRadius)
                return 25;

            int segment = SegmentAt(local.x, local.z);
            int baseScore = SegmentValues[segment];

            if (radius >= doubleInnerRadius && radius <= doubleOuterRadius)
                return baseScore * 2;

            if (radius >= tripleInnerRadius && radius <= tripleOuterRadius)
                return baseScore * 3;

            return baseScore;
        }

        private static int SegmentAt(float x, float z)
        {
            float angle = Mathf.Atan2(x, z) * Mathf.Rad2Deg;
            if (angle < 0f)
                angle += 360f;

            return Mathf.FloorToInt((angle + 9f) / 18f) % 20;
        }
    }
}
