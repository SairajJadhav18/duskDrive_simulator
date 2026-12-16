using System.Collections.Generic;
using UnityEngine;

namespace DuskDrift
{
    /// <summary>Collects coloured quads (in screen units, y up). The renderer turns them into a mesh.</summary>
    public class QuadBuffer
    {
        public readonly List<Vector3> Verts = new List<Vector3>(8192);
        public readonly List<Color> Colors = new List<Color>(8192);
        public int QuadCount => Verts.Count / 4;

        public void Clear() { Verts.Clear(); Colors.Clear(); }

        public void Quad(float x0, float y0, float x1, float y1, float x2, float y2, float x3, float y3, Color c)
        {
            Verts.Add(new Vector3(x0, y0, 0f)); Verts.Add(new Vector3(x1, y1, 0f));
            Verts.Add(new Vector3(x2, y2, 0f)); Verts.Add(new Vector3(x3, y3, 0f));
            Colors.Add(c); Colors.Add(c); Colors.Add(c); Colors.Add(c);
        }
    }

    public struct Proj
    {
        public float x, y, w, scale, camZ;
    }

    /// <summary>The colours the road is drawn with. One per level.</summary>
    public class RoadStyle
    {
        public Color grassLight, grassDark;
        public Color roadLight, roadDark;
        public Color rumbleA, rumbleB;
        public Color lane;
        public Color wallLight, wallDark, wallTop;
        public Color fog;
        public float fogDensity = 5f;
    }

    /// <summary>
    /// Classic pseudo-3D road projection. Walks the segments ahead of the camera, projects each to the
    /// screen and records what is visible. Screen units: x right, y up, (0,0) = screen centre.
    /// </summary>
    public class RoadView
    {
        public RoadTrack Track;
        public float ViewH = 10f, ViewW = 17.78f;
        public float CameraDepth = 0.86f;       // 1 / tan(fov / 2)
        public float CameraHeight = 850f;
        public float PlayerDistance;           // how far ahead of the camera the player's car sits
        public float HorizonShift = 0.9f;      // horizon height above screen centre (screen units)
        public int DrawDistance = 240;

        public const float WallOffset = 1.42f;   // barrier position in road half-widths
        public const float WallHeight = 150f;
        public const float RumbleFraction = 1f / 7f;

        // Per drawn slot (n = segments ahead of the camera)
        public Proj[] P1, P2;
        public bool[] Drawn;
        public float[] Top;          // highest screen y covered by nearer segments
        public int[] SegIndex;
        public bool[] Looped;
        public int Slots;

        public float CameraZ, CameraX, CameraY, PlayerX;
        public int BaseIndex;
        public float BasePercent;

        float K => ViewH / 2f;

        public RoadView(RoadTrack track)
        {
            Track = track;
            PlayerDistance = CameraHeight * CameraDepth;
            Allocate();
        }

        void Allocate()
        {
            P1 = new Proj[DrawDistance]; P2 = new Proj[DrawDistance];
            Drawn = new bool[DrawDistance]; Top = new float[DrawDistance];
            SegIndex = new int[DrawDistance]; Looped = new bool[DrawDistance];
        }

        Proj Project(float worldX, float worldY, float worldZ, float camX, float camY, float camZ)
        {
            float cx = worldX - camX, cy = worldY - camY, cz = worldZ - camZ;
            float scale = CameraDepth / cz;
            return new Proj
            {
                camZ = cz,
                scale = scale,
                x = scale * cx * K,
                y = scale * cy * K + HorizonShift,
                w = scale * RoadTrack.HalfWidth * K
            };
        }

        /// <summary>Project the road for a camera at cameraZ, with the player at playerX (road half-widths).</summary>
        public void Update(float cameraZ, float playerX, float cameraYOffset = 0f)
        {
            var t = Track;
            CameraZ = t.WrapZ(cameraZ);
            PlayerX = playerX;
            int N = t.Count;
            BaseIndex = Mathf.Min(N - 1, (int)(CameraZ / RoadTrack.SegLen));
            BasePercent = (CameraZ - BaseIndex * RoadTrack.SegLen) / RoadTrack.SegLen;

            float playerY = t.YAt(CameraZ + PlayerDistance);
            CameraY = playerY + CameraHeight + cameraYOffset;
            CameraX = playerX * RoadTrack.HalfWidth;

            float x = 0f, dx = -(t.Curve[BaseIndex] * BasePercent);
            float top = -ViewH;       // below the bottom of the screen
            Slots = DrawDistance;

            for (int n = 0; n < DrawDistance; n++)
            {
                int abs = BaseIndex + n;
                int idx = abs % N;
                bool looped = abs >= N;
                float z1 = idx * RoadTrack.SegLen - (looped ? CameraZ - t.Length : CameraZ);
                // idx*SegLen - position  (+ trackLength once we have wrapped round)
                float y1 = t.Y[idx], y2 = t.Y[idx + 1];

                P1[n] = Project(x, y1, z1 + CameraZ, CameraX, CameraY, CameraZ);
                P2[n] = Project(x + dx, y2, z1 + RoadTrack.SegLen + CameraZ, CameraX, CameraY, CameraZ);
                SegIndex[n] = idx; Looped[n] = looped;
                Top[n] = top;

                x += dx;
                dx += t.Curve[idx];

                bool visible = P1[n].camZ > CameraDepth && P2[n].y > P1[n].y && P2[n].y > top;
                Drawn[n] = visible;
                if (visible) top = P2[n].y;
            }
        }

        // ---------------- drawing ----------------

        static Color Fog(Color c, Color fog, float f) => Color.Lerp(c, fog, f);

        public float FogAmount(int n, RoadStyle s)
        {
            float d = n / (float)DrawDistance;
            return 1f - 1f / Mathf.Exp(d * d * s.fogDensity);
        }

        /// <summary>Emit the ground (grass, rumble strips, road, lane dashes) near to far, then the barriers far to near.</summary>
        public void BuildMesh(QuadBuffer q, RoadStyle s)
        {
            q.Clear();
            float halfW = ViewW / 2f + 1f;
            for (int n = 0; n < DrawDistance; n++)
            {
                if (!Drawn[n]) continue;
                var a = P1[n]; var b = P2[n];
                float top = Top[n];
                // Clip the near end to the part not already covered
                float x1 = a.x, y1 = a.y, w1 = a.w;
                if (y1 < top)
                {
                    float u = (top - a.y) / (b.y - a.y);
                    x1 = Mathf.Lerp(a.x, b.x, u); w1 = Mathf.Lerp(a.w, b.w, u); y1 = top;
                }
                float x2 = b.x, y2 = b.y, w2 = b.w;

                int idx = SegIndex[n];
                bool light = (idx / 3) % 2 == 0;
                float fog = FogAmount(n, s);

                Color grass = Fog(light ? s.grassLight : s.grassDark, s.fog, fog);
                Color rumble = Fog(light ? s.rumbleA : s.rumbleB, s.fog, fog);
                Color road = Fog(light ? s.roadLight : s.roadDark, s.fog, fog);

                q.Quad(-halfW, y1, halfW, y1, halfW, y2, -halfW, y2, grass);

                float r1 = w1 * RumbleFraction, r2 = w2 * RumbleFraction;
                q.Quad(x1 - w1 - r1, y1, x1 - w1, y1, x2 - w2, y2, x2 - w2 - r2, y2, rumble);
                q.Quad(x1 + w1, y1, x1 + w1 + r1, y1, x2 + w2 + r2, y2, x2 + w2, y2, rumble);
                q.Quad(x1 - w1, y1, x1 + w1, y1, x2 + w2, y2, x2 - w2, y2, road);

                if (light)
                {
                    float l1 = w1 * 0.025f, l2 = w2 * 0.025f;
                    q.Quad(x1 - l1, y1, x1 + l1, y1, x2 + l2, y2, x2 - l2, y2, Fog(s.lane, s.fog, fog));
                }
            }

            // Barriers: far to near so that near ones overlap far ones
            for (int n = DrawDistance - 1; n >= 0; n--)
            {
                if (!Drawn[n]) continue;
                var a = P1[n]; var b = P2[n];
                float top = Top[n];
                float x1 = a.x, y1 = a.y, w1 = a.w, sc1 = a.scale;
                if (y1 < top)
                {
                    float u = (top - a.y) / (b.y - a.y);
                    x1 = Mathf.Lerp(a.x, b.x, u); w1 = Mathf.Lerp(a.w, b.w, u); y1 = top;
                    sc1 = Mathf.Lerp(a.scale, b.scale, u);
                }
                int idx = SegIndex[n];
                float fog = FogAmount(n, s);
                Color wall = Fog((idx / 4) % 2 == 0 ? s.wallLight : s.wallDark, s.fog, fog);
                Color cap = Fog(s.wallTop, s.fog, fog);
                float h1 = sc1 * WallHeight * K, h2 = b.scale * WallHeight * K;
                float c1 = h1 * 0.22f, c2 = h2 * 0.22f;
                foreach (float side in new[] { -1f, 1f })
                {
                    float bx1 = x1 + side * w1 * WallOffset, bx2 = b.x + side * b.w * WallOffset;
                    q.Quad(bx1, y1, bx2, b.y, bx2, b.y + h2, bx1, y1 + h1, wall);
                    q.Quad(bx1, y1 + h1 - c1, bx2, b.y + h2 - c2, bx2, b.y + h2, bx1, y1 + h1, cap);
                }
            }
        }

        // ---------------- placing sprites ----------------

        /// <summary>Screen position and scale of something at (z, lateral) on the road. Returns false if it is not visible.</summary>
        public bool Place(float z, float lateral, out float sx, out float sy, out float scale, out int slot)
        {
            sx = sy = scale = 0f; slot = 0;
            float rel = Track.DeltaZ(CameraZ, z);
            if (rel < 0f) rel += Track.Length;
            int n = (int)(rel / RoadTrack.SegLen);
            if (n < 1 || n >= DrawDistance - 1) return false;
            slot = n;
            if (!Drawn[n]) return false;
            float pct = (rel - n * RoadTrack.SegLen) / RoadTrack.SegLen;
            var a = P1[n]; var b = P2[n];
            scale = Mathf.Lerp(a.scale, b.scale, pct);
            sx = Mathf.Lerp(a.x, b.x, pct) + scale * lateral * RoadTrack.HalfWidth * K;
            sy = Mathf.Lerp(a.y, b.y, pct);
            return sy >= Top[n] - 0.001f;
        }

        public float Unit => K;    // screen units per (scale * world unit)
    }
}
