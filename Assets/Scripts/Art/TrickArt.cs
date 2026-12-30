using UnityEngine;

namespace DuskDrift
{
    /// <summary>Pictures for the air-trick cards: a car seen from behind and from above, and the arrows that show each move.</summary>
    public static class TrickArt
    {
        static readonly Color Body = new Color(0.95f, 0.32f, 0.12f), BodyDark = new Color(0.72f, 0.2f, 0.08f), Glass = new Color(0.14f, 0.2f, 0.32f),
                              Tyre = new Color(0.08f, 0.08f, 0.1f), Rim = new Color(0.75f, 0.78f, 0.85f), Lamp = new Color(1f, 0.15f, 0.2f);
        public static readonly Color Spin = new Color(0.35f, 0.85f, 1f), Roll = new Color(1f, 0.82f, 0.25f), Tilt = new Color(0.55f, 1f, 0.55f);

        static PixelCanvas New(int n) => new PixelCanvas(n) { Wrap = false };

        /// <summary>The car seen from behind, centred, facing the camera.</summary>
        public static PixelCanvas CarRear(int n = 256)
        {
            var c = New(n); float k = n / 256f;
            // tyres, body, cabin, glass, lamps
            c.RotRect(54 * k, 92 * k, 34 * k, 70 * k, 0f, Tyre); c.RotRect(202 * k, 92 * k, 34 * k, 70 * k, 0f, Tyre);
            c.RotRect(128 * k, 100 * k, 190 * k, 60 * k, 0f, BodyDark);
            c.RotRect(128 * k, 108 * k, 186 * k, 56 * k, 0f, Body);
            c.Poly(new[] { new Vector2(64 * k, 132 * k), new Vector2(192 * k, 132 * k), new Vector2(172 * k, 186 * k), new Vector2(84 * k, 186 * k) }, Body);
            c.Poly(new[] { new Vector2(76 * k, 136 * k), new Vector2(180 * k, 136 * k), new Vector2(165 * k, 178 * k), new Vector2(91 * k, 178 * k) }, Glass);
            c.RotRect(128 * k, 150 * k, 4 * k, 40 * k, 0f, new Color(1f, 1f, 1f, 0.08f));
            c.RotRect(62 * k, 108 * k, 40 * k, 16 * k, 0f, Lamp); c.RotRect(194 * k, 108 * k, 40 * k, 16 * k, 0f, Lamp);
            c.RotRect(128 * k, 82 * k, 70 * k, 14 * k, 0f, new Color(0.15f, 0.15f, 0.18f));
            c.RotRect(128 * k, 66 * k, 200 * k, 10 * k, 0f, BodyDark);
            c.Disc(56 * k, 64 * k, 12 * k, Rim); c.Disc(200 * k, 64 * k, 12 * k, Rim);
            return c;
        }

        /// <summary>The car seen from above, nose up.</summary>
        public static PixelCanvas CarTop(int n = 256)
        {
            var c = New(n); float k = n / 256f;
            foreach (float x in new[] { 74f, 182f }) foreach (float y in new[] { 78f, 184f }) c.RotRect(x * k, y * k, 26 * k, 48 * k, 0f, Tyre);
            c.RotRect(128 * k, 128 * k, 92 * k, 190 * k, 0f, BodyDark);
            c.RotRect(128 * k, 128 * k, 86 * k, 184 * k, 0f, Body);
            c.Poly(new[] { new Vector2(94 * k, 150 * k), new Vector2(162 * k, 150 * k), new Vector2(154 * k, 178 * k), new Vector2(102 * k, 178 * k) }, Glass);
            c.RotRect(128 * k, 118 * k, 70 * k, 36 * k, 0f, Glass);
            c.RotRect(128 * k, 82 * k, 76 * k, 22 * k, 0f, Glass);
            c.RotRect(128 * k, 70 * k, 90 * k, 8 * k, 0f, BodyDark);
            c.RotRect(104 * k, 36 * k, 18 * k, 8 * k, 0f, Lamp); c.RotRect(152 * k, 36 * k, 18 * k, 8 * k, 0f, Lamp);
            c.RotRect(128 * k, 206 * k, 8 * k, 70 * k, 0f, new Color(1f, 0.95f, 0.9f, 0.5f));
            return c;
        }

        static void Arc(PixelCanvas c, float cx, float cy, float r, float fromDeg, float toDeg, float thick, Color col, bool head)
        {
            int steps = Mathf.Max(8, Mathf.CeilToInt(Mathf.Abs(toDeg - fromDeg) / 4f));
            Vector2 prev = Vector2.zero; float dirSign = Mathf.Sign(toDeg - fromDeg);
            for (int i = 0; i <= steps; i++)
            {
                float a = Mathf.Lerp(fromDeg, toDeg, i / (float)steps) * Mathf.Deg2Rad;
                var p = new Vector2(cx + Mathf.Cos(a) * r, cy + Mathf.Sin(a) * r);
                if (i > 0) c.Line(prev.x, prev.y, p.x, p.y, thick, col);
                prev = p;
            }
            if (!head) return;
            float ea = toDeg * Mathf.Deg2Rad;
            Vector2 tip = new Vector2(cx + Mathf.Cos(ea) * r, cy + Mathf.Sin(ea) * r);
            Vector2 tan = new Vector2(-Mathf.Sin(ea), Mathf.Cos(ea)) * dirSign, nrm = new Vector2(Mathf.Cos(ea), Mathf.Sin(ea));
            float hl = thick * 3.2f, hw = thick * 2.4f;
            c.Poly(new[] { tip + tan * hl, tip + nrm * hw, tip - nrm * hw }, col);
        }

        /// <summary>Spin: a full circle of arrows around the car (top view).</summary>
        public static PixelCanvas SpinArrows(int n = 256)
        {
            var c = New(n); float k = n / 256f, m = 128 * k;
            Arc(c, m, m, 116 * k, 20f, 150f, 9 * k, Spin, true);
            Arc(c, m, m, 116 * k, 200f, 330f, 9 * k, Spin, true);
            return c;
        }

        /// <summary>Barrel roll: one big arrow circling round.</summary>
        public static PixelCanvas RollArrow(int n = 256)
        {
            var c = New(n); float k = n / 256f, m = 128 * k;
            Arc(c, m, m, 116 * k, 120f, -150f, 9 * k, Roll, true);
            return c;
        }

        /// <summary>Side tilt: two short arrows curving over the car.</summary>
        public static PixelCanvas TiltArrows(int n = 256)
        {
            var c = New(n); float k = n / 256f, m = 128 * k;
            Arc(c, m, m, 116 * k, 150f, 105f, 9 * k, Tilt, true);
            Arc(c, m, m, 116 * k, 30f, 75f, 9 * k, Tilt, true);
            return c;
        }
    }
}
