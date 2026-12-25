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
    /// A circuit made of 200-unit road segments (a closed loop, or one open run from the start line to a
    /// finish line; an open run is still stored as a ring so everything that wraps keeps working, with
    /// both ends flat and straight so the join is invisible). Each segment has a curve and a height.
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

        /// <summary>True for a point-to-point run: the start line is also the finish line, and the road does not loop back.</summary>
        public bool Open { get; private set; }
        /// <summary>Per segment: is the road inside a tunnel? (null = no tunnels)</summary>
        public bool[] Tunnel { get; private set; }
        /// <summary>Per segment: the first segment of a tunnel (draws the portal).</summary>
        public bool[] TunnelStart { get; private set; }
        public bool IsTunnel(int segment) => Tunnel != null && Tunnel[segment];
        /// <summary>Per segment: how far into the tunnel look the light has faded (0 = daylight, 1 = full tunnel). It eases in over
        /// the first stretch inside (about 1.5 to 2 seconds at speed) and eases back out near the exit, instead of switching at the portal.</summary>
        public float[] TunnelAmt { get; private set; }
        public float TunnelLight(int segment) => TunnelAmt == null ? 0f : TunnelAmt[segment];
        public const int TunnelEntryRamp = 80, TunnelExitRamp = 45;

        // ---- the big jump ----
        public bool HasJump { get; private set; }
        /// <summary>World z of the ramp's lip: cars that cross it fast enough take off.</summary>
        public float JumpLipZ { get; private set; }
        public float JumpLipY { get; private set; }
        /// <summary>Rise over run of the ramp. A car leaves the lip climbing at slope x speed.</summary>
        public float JumpSlope { get; private set; }
        /// <summary>Stretch around the jump that is kept free of traffic, hazards and pickups.</summary>
        public float JumpZoneStart { get; private set; }
        public bool InJumpZone(float z) => HasJump && WrapZ(z) >= JumpZoneStart;
        int rampFirst, rampLast;
        /// <summary>Is this segment part of the climb to the lip?</summary>
        public bool IsRamp(int segment) => HasJump && segment >= rampFirst && segment <= rampLast;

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
        public static RoadTrack FromLayout(Vector2[] control, int segments, float curveStrength, Hill[] hills, bool open = false)
        {
            var t = new RoadTrack { Count = segments, Open = open };
            int n = segments;

            // Dense closed Catmull-Rom spline, then resample at even spacing.
            int c = control.Length;
            var dense = new List<Vector2>();
            if (!open)
            {
                for (int i = 0; i < c; i++)
                    for (int s = 0; s < 50; s++)
                        dense.Add(CatmullRom(control[(i - 1 + c) % c], control[i], control[(i + 1) % c], control[(i + 2) % c], s / 50f));
            }
            else
            {
                // an open run: the end points are doubled so the spline starts and ends on them
                for (int i = 0; i < c - 1; i++)
                    for (int s = 0; s < 50; s++)
                        dense.Add(CatmullRom(control[Mathf.Max(0, i - 1)], control[i], control[i + 1], control[Mathf.Min(c - 1, i + 2)], s / 50f));
                dense.Add(control[c - 1]);
            }
            int m = dense.Count;
            int links = open ? m - 1 : m;
            var cum = new float[m + 1];
            for (int i = 1; i <= links; i++) cum[i] = cum[i - 1] + Vector2.Distance(dense[i - 1], dense[i % m]);
            float total = cum[links];
            t.Path = new Vector2[n];
            int seg = 0;
            for (int k = 0; k < n; k++)
            {
                float d = open ? k * total / (n - 1) : k * total / n;
                while (seg < links - 1 && cum[seg + 1] < d) seg++;
                float u = Mathf.Clamp01((d - cum[seg]) / Mathf.Max(1e-5f, cum[seg + 1] - cum[seg]));
                t.Path[k] = Vector2.Lerp(dense[seg], dense[(seg + 1) % m], u);
            }

            // Heading and turn per segment
            t.Heading = new float[n];
            var turn = new float[n];
            int last = open ? n - 1 : n;     // an open run has no segment joining its end back to its start
            for (int i = 0; i < last; i++)
            {
                Vector2 a = t.Path[i], b = t.Path[(i + 1) % n];
                t.Heading[i] = Mathf.Atan2(b.y - a.y, b.x - a.x);
            }
            if (open) t.Heading[n - 1] = t.Heading[n - 2];
            for (int i = 0; i < last; i++)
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
                for (int k = -4; k <= 4; k++) sum += turn[open ? Mathf.Clamp(i + k, 0, n - 1) : ((i + k) % n + n) % n];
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
            if (open) t.FlattenEnds(40, 90, 330);
            return t;
        }

        static float Smooth(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }

        /// <summary>
        /// Make an open run join up with itself: both ends are flat and straight (the lead-in stays calm, the
        /// last stretch is straight and level for the run-out after the big jump).
        /// </summary>
        void FlattenEnds(int startStraight, int startBlend, int endStraight)
        {
            int n = Count;
            for (int i = 0; i < n; i++)
            {
                float live = 1f;
                if (i < startStraight + startBlend) live = Smooth((i - startStraight) / (float)startBlend);
                int fromEnd = n - 1 - i;
                if (fromEnd < endStraight + 120) live = Mathf.Min(live, Smooth((fromEnd - endStraight) / 120f));
                Curve[i] *= live;
                Y[i] *= live;
            }
            Y[n] = Y[0];
            MaxCurve = 0f;
            foreach (var c in Curve) MaxCurve = Mathf.Max(MaxCurve, Mathf.Abs(c));
        }

        /// <summary>A tunnel from segment start for length segments. The road is levelled inside it (and blended in and out).</summary>
        public void AddTunnel(int start, int length)
        {
            int n = Count;
            if (Tunnel == null) { Tunnel = new bool[n]; TunnelStart = new bool[n]; TunnelAmt = new float[n]; }
            const int blend = 30;
            float level = Y[Wrap(start + length / 2)];
            for (int i = start - blend; i < start + length + blend; i++)
            {
                int k = Wrap(i);
                float w = i < start ? Smooth((start - i) / (float)blend) : (i >= start + length ? Smooth((i - (start + length - 1)) / (float)blend) : 0f);
                Y[k] = Mathf.Lerp(level, Y[k], w);
            }
            Y[n] = Y[0];
            for (int i = start; i < start + length; i++) Tunnel[Wrap(i)] = true;
            TunnelStart[Wrap(start)] = true;
            for (int i = start; i < start + length; i++)
                TunnelAmt[Wrap(i)] = Mathf.Min(Smooth((i - start + 1) / (float)TunnelEntryRamp), Smooth((start + length - i) / (float)TunnelExitRamp));
        }

        /// <summary>
        /// The big jump: the road climbs a steep ramp for rampSegs segments, then ends at the lip. Past the lip the road
        /// is level again, so a fast car flies over it and lands on the flat. Needs the road around it to be level.
        /// </summary>
        public void AddJump(int lipSegment, int rampSegs, float rise)
        {
            int n = Count;
            int first = lipSegment - rampSegs;
            for (int i = first - 40; i < n; i++)    // level the approach and the landing first
                Y[i] = 0f;
            for (int i = first; i <= lipSegment; i++)
            {
                float u = (i - first) / (float)rampSegs;
                Y[i] = rise * (u * u * 0.25f + u * 0.75f);   // eases into the climb, then keeps the full slope to the lip
            }
            // The lip: the road falls away over two segments
            Y[lipSegment + 1] = rise * 0.45f;
            Y[Mathf.Min(n, lipSegment + 2)] = 0f;
            Y[n] = Y[0];
            HasJump = true;
            rampFirst = first; rampLast = lipSegment;
            JumpLipZ = lipSegment * SegLen;
            JumpLipY = rise;
            JumpSlope = rise * 1.25f / (rampSegs * SegLen);    // the gradient of the ramp's curve at its end
            JumpZoneStart = (first - 15) * SegLen;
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
