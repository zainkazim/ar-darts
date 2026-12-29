using UnityEngine;

namespace ARDarts
{
    /// <summary>The board's front looks along its local +Y, with the 20 towards local +Z.</summary>
    public sealed class DartboardScorer : MonoBehaviour
    {
        public int ScoreWorldHit(Vector3 worldPoint)
        {
            Vector3 local = transform.InverseTransformPoint(worldPoint);
            return DartboardLayout.Score(local.x, local.z);
        }
    }
}
