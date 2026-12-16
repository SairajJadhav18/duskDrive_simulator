using UnityEngine;

namespace DuskDrift
{
    /// <summary>
    /// The track's centre line as evenly spaced points in a closed loop.
    /// Used for lap counting, race positions, off-road checks and AI steering.
    /// </summary>
    public class TrackPath : MonoBehaviour
    {
        public Vector2[] Points { get; private set; }
        public Vector2[] Tangents { get; private set; }
        public Vector2[] Normals { get; private set; }   // left-hand normals
        public float HalfWidth { get; private set; }
        public float Length { get; private set; }
        public int Count => Points.Length;
        public float Spacing => Length / Count;

        public void Init(Vector2[] points, float halfWidth)
        {
            Points = points;
            HalfWidth = halfWidth;
            int n = points.Length;
            Tangents = new Vector2[n];
            Normals = new Vector2[n];
            Length = 0f;
            for (int i = 0; i < n; i++)
            {
                Vector2 t = (points[(i + 1) % n] - points[(i - 1 + n) % n]).normalized;
                Tangents[i] = t;
                Normals[i] = new Vector2(-t.y, t.x);
                Length += Vector2.Distance(points[i], points[(i + 1) % n]);
            }
        }

        public int Wrap(int i)
        {
            int n = Count;
            return ((i % n) + n) % n;
        }

        public Vector2 Point(int i) => Points[Wrap(i)];
        public Vector2 Tangent(int i) => Tangents[Wrap(i)];
        public Vector2 Normal(int i) => Normals[Wrap(i)];

        /// <summary>Nearest point, searching only near the last known index (stops shortcuts across the infield).</summary>
        public int FindNearest(Vector2 pos, int hint, int window, out float dist)
        {
            int best = hint;
            float bestD = float.MaxValue;
            for (int o = -window; o <= window; o++)
            {
                int i = Wrap(hint + o);
                float d = (Points[i] - pos).sqrMagnitude;
                if (d < bestD) { bestD = d; best = i; }
            }
            dist = Mathf.Sqrt(bestD);
            return best;
        }

        public int FindNearestGlobal(Vector2 pos, out float dist)
        {
            int best = 0;
            float bestD = float.MaxValue;
            for (int i = 0; i < Count; i++)
            {
                float d = (Points[i] - pos).sqrMagnitude;
                if (d < bestD) { bestD = d; best = i; }
            }
            dist = Mathf.Sqrt(bestD);
            return best;
        }

        /// <summary>How far left (+) or right (-) of the centre line a position is.</summary>
        public float SignedLateral(int i, Vector2 pos) => Vector2.Dot(pos - Point(i), Normal(i));

        /// <summary>How much the track turns (degrees) between two indices. Used by AI to brake for corners.</summary>
        public float AngleAhead(int from, int span) => Vector2.Angle(Tangent(from), Tangent(from + span));

        /// <summary>Staggered starting grid behind the start line.</summary>
        public void GridSlot(int slot, out Vector2 pos, out float angle)
        {
            int row = slot / 2;
            int side = slot % 2 == 0 ? -1 : 1;
            int idx = Wrap(-Mathf.RoundToInt((3f + row * 4f + (side > 0 ? 1.5f : 0f)) / Spacing));
            pos = Point(idx) + Normal(idx) * side * HalfWidth * 0.4f;
            Vector2 t = Tangent(idx);
            angle = Mathf.Atan2(t.y, t.x) * Mathf.Rad2Deg - 90f;
        }

        void OnDrawGizmos()
        {
            if (Points == null) return;
            Gizmos.color = Color.yellow;
            for (int i = 0; i < Count; i++)
                Gizmos.DrawLine(Points[i], Points[(i + 1) % Count]);
        }
    }
}
