using System.Collections.Generic;
using UnityEngine;

namespace DuskDrift
{
    /// <summary>A roadside billboard attached to one road segment.</summary>
    public struct SceneryItem
    {
        public int sprite;       // index into the level's billboard kit
        public float offset;     // lateral position in road half-widths (negative = left of the road)
        public float scale;
    }

    /// <summary>
    /// A closed circuit made of 200-unit road segments. Each segment has a curve and a height.
    /// The curves come from a top-down layout (the same spline idea as the minimap), so the road
    /// you drive and the minimap always agree.
    /// </summary>
    public class RoadTrack
    {
        public const float SegLen = 200f;
        public const float HalfWidth = 1000f;
        public const int Lanes = 5;
        /// <summary>Width of one lane in road half-widths.</summary>
        public const float LaneWidth = 2f / Lanes;

        /// <summary>Centre of a lane (0 = leftmost) in road half-widths.</summary>
        public static float LaneX(int lane) => -1f + LaneWidth * (lane + 0.5f);
        public static int LaneOf(float x) => Mathf.Clamp(Mathf.FloorToInt((x + 1f) / LaneWidth), 0, Lanes - 1);

        public int Count { get; private set; }
        public float Length => Count * SegLen;
        public float[] Curve { get; private set; }
        public float[] Y { get; private set; }           // height at the start of each segment (Count + 1 entries)
        public Vector2[] Path { get; private set; }      // top-down layout point per segment (minimap)
        public float[] Heading { get; private set; }     // radians per segment, from the layout
        public List<SceneryItem>[] Scenery { get; private set; }
        public float MaxCurve { get; private set; }

        public int Wrap(int i) { int n = Count; return ((i % n) + n) % n; }
        public float WrapZ(float z) { float L = Length; z %= L; return z < 0f ? z + L : z; }

        public float YAt(float z)
        {
            z = WrapZ(z);
            int i = Mathf.Min(Count - 1, (int)(z / SegLen));
            float t = (z - i * SegLen) / SegLen;
            return Mathf.Lerp(Y[i], Y[i + 1], t);
        }

        public float CurveAt(float z) => Curve[Mathf.Min(Count - 1, (int)(WrapZ(z) / SegLen))];
        public int SegmentAt(float z) => Mathf.Min(Count - 1, (int)(WrapZ(z) / SegLen));

        /// <summary>Largest |curve| in the stretch from z to z + distance.</summary>
        public float MaxCurveAhead(float z, float distance)
        {
            int a = SegmentAt(z), n = Mathf.Max(1, (int)(distance / SegLen));
            float m = 0f;
            for (int i = 0; i <= n; i++) m = Mathf.Max(m, Mathf.Abs(Curve[(a + i) % Count]));
            return m;
        }

        /// <summary>Signed distance from a to b going forward round the loop, in (-Length/2, Length/2].</summary>
        public float DeltaZ(float a, float b)
        {
            float L = Length;
            float d = (b - a) % L;
            if (d > L / 2f) d -= L;
            if (d < -L / 2f) d += L;
            return d;
        }

        public struct Hill { public float amplitude; public int waves; public float phase; }

        /// <summary>Build a circuit from top-down control points (a closed spline) and a few sine hills.</summary>
        public static RoadTrack FromLayout(Vector2[] control, int segments, float curveStrength, Hill[] hills)
        {
            var t = new RoadTrack { Count = segments };
            int n = segments;

            // Dense closed Catmull-Rom spline, then resample at even spacing.
            int c = control.Length;
            var dense = new List<Vector2>();
            for (int i = 0; i < c; i++)
                for (int s = 0; s < 50; s++)
                    dense.Add(CatmullRom(control[(i - 1 + c) % c], control[i], control[(i + 1) % c], control[(i + 2) % c], s / 50f));
            int m = dense.Count;
            var cum = new float[m + 1];
            for (int i = 1; i <= m; i++) cum[i] = cum[i - 1] + Vector2.Distance(dense[i - 1], dense[i % m]);
            float total = cum[m];
            t.Path = new Vector2[n];
            int seg = 0;
            for (int k = 0; k < n; k++)
            {
                float d = k * total / n;
                while (seg < m - 1 && cum[seg + 1] < d) seg++;
                float u = (d - cum[seg]) / Mathf.Max(1e-5f, cum[seg + 1] - cum[seg]);
                t.Path[k] = Vector2.Lerp(dense[seg], dense[(seg + 1) % m], u);
            }

            // Heading and turn per segment
            t.Heading = new float[n];
            var turn = new float[n];
            for (int i = 0; i < n; i++)
            {
                Vector2 a = t.Path[i], b = t.Path[(i + 1) % n];
                t.Heading[i] = Mathf.Atan2(b.y - a.y, b.x - a.x);
            }
            for (int i = 0; i < n; i++)
            {
                float d = t.Heading[(i + 1) % n] - t.Heading[i];
                while (d > Mathf.PI) d -= 2f * Mathf.PI;
                while (d < -Mathf.PI) d += 2f * Mathf.PI;
                turn[i] = d;
            }
            // Smooth a little so single segments do not jitter
            var sm = new float[n];
            for (int i = 0; i < n; i++)
            {
                float sum = 0f;
                for (int k = -4; k <= 4; k++) sum += turn[((i + k) % n + n) % n];
                sm[i] = sum / 9f;
            }
            // Scale so a hard corner is about curveStrength (a "6" in classic pseudo-3D terms)
            var abs = new List<float>();
            foreach (var v in sm) abs.Add(Mathf.Abs(v));
            abs.Sort();
            float p95 = Mathf.Max(1e-5f, abs[Mathf.Min(n - 1, (int)(n * 0.95f))]);
            float gain = curveStrength / p95;
            t.Curve = new float[n];
            for (int i = 0; i < n; i++)
            {
                // A left turn (counter-clockwise) makes the road bend to the left on screen = negative curve.
                t.Curve[i] = Mathf.Clamp(-sm[i] * gain, -curveStrength * 1.5f, curveStrength * 1.5f);
                t.MaxCurve = Mathf.Max(t.MaxCurve, Mathf.Abs(t.Curve[i]));
            }

            // Hills: whole numbers of sine waves round the loop, so the height closes up seamlessly
            t.Y = new float[n + 1];
            for (int i = 0; i < n; i++)
            {
                float y = 0f;
                foreach (var h in hills) y += h.amplitude * Mathf.Sin(2f * Mathf.PI * h.waves * i / n + h.phase);
                t.Y[i] = y;
            }
            t.Y[n] = t.Y[0];

            t.Scenery = new List<SceneryItem>[n];
            return t;
        }

        static Vector2 CatmullRom(Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, float t)
        {
            float t2 = t * t, t3 = t2 * t;
            return new Vector2(
                0.5f * (2f * p1.x + (-p0.x + p2.x) * t + (2f * p0.x - 5f * p1.x + 4f * p2.x - p3.x) * t2 + (-p0.x + 3f * p1.x - 3f * p2.x + p3.x) * t3),
                0.5f * (2f * p1.y + (-p0.y + p2.y) * t + (2f * p0.y - 5f * p1.y + 4f * p2.y - p3.y) * t2 + (-p0.y + 3f * p1.y - 3f * p2.y + p3.y) * t3));
        }

        public void AddScenery(int segment, SceneryItem item)
        {
            segment = Wrap(segment);
            if (Scenery[segment] == null) Scenery[segment] = new List<SceneryItem>(2);
            Scenery[segment].Add(item);
        }
    }
}
