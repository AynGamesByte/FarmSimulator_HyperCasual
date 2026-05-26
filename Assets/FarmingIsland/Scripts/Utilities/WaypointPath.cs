using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    public class WaypointPath : MonoBehaviour
    {
        [SerializeField] private Transform[] points;

        public int Count => points != null ? points.Length : 0;
        public bool IsValid => Count > 0;

        public Vector3 GetPoint(int index)
        {
            if (!IsValid) return transform.position;

            index = Mathf.Clamp(index, 0, points.Length - 1);
            return points[index] != null ? points[index].position : transform.position;
        }

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            if (points == null || points.Length == 0) return;

            Gizmos.color = Color.cyan;

            for (int i = 0; i < points.Length; i++)
            {
                if (points[i] == null) continue;

                Gizmos.DrawSphere(points[i].position, 0.15f);

                if (i + 1 < points.Length && points[i + 1] != null)
                    Gizmos.DrawLine(points[i].position, points[i + 1].position);
            }
        }
#endif
    }
}
