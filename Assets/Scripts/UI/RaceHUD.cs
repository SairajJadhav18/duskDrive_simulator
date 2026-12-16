using UnityEngine;

namespace DuskDrift
{
    /// <summary>
    /// Immediate-mode HUD so the prototype needs no Canvas or TextMeshPro setup.
    /// Start-lights gantry, position and laps, timers, neon rev dial with gear and km/h, boost meter,
    /// shield and power-up slots, coins, minimap, wrong-way warning and results.
    /// Replace with a uGUI / UI Toolkit HUD and a pixel font when you do the art pass.
    /// </summary>
    public class RaceHUD : MonoBehaviour
    {
        public RaceManager race;
        public TrackPath track;
        public ThemePalette palette;
        public string levelName = "";

        // Neon dashboard colours
        static readonly Color Cyan = new Color(0.32f, 0.90f, 1f);
        static readonly Color Pink = new Color(1f, 0.30f, 0.55f);
        static readonly Color Teal = new Color(0.24f, 0.95f, 0.82f);
        static readonly Color Orange = new Color(1f, 0.64f, 0.23f);
        static readonly Color Red = new Color(1f, 0.23f, 0.36f);
        static readonly Color Face = new Color(0.05f, 0.04f, 0.14f);

        GUIStyle huge, big, mid, small, tiny, bigRight, midRight, center, dialNum, gearStyle, speedStyle;
        float s = -1f;
        Vector2 mapMin, mapMax;
        bool mapReady;
        Texture2D disc;

        void Styles()
        {
            float scale = Screen.height / 1080f;
            if (huge != null && Mathf.Approximately(scale, s)) return;
            s = scale;
            GUIStyle Make(int size, TextAnchor a) => new GUIStyle(GUI.skin.label)
            {
                fontSize = Mathf.Max(8, Mathf.RoundToInt(size * s)),
                fontStyle = FontStyle.Bold,
                alignment = a,
                wordWrap = false,
                clipping = TextClipping.Overflow
            };
            huge = Make(180, TextAnchor.MiddleCenter);
            big = Make(64, TextAnchor.UpperLeft);
            mid = Make(34, TextAnchor.UpperLeft);
            small = Make(22, TextAnchor.UpperLeft);
            tiny = Make(16, TextAnchor.MiddleCenter);
            bigRight = Make(64, TextAnchor.UpperRight);
            midRight = Make(34, TextAnchor.UpperRight);
            center = Make(30, TextAnchor.UpperCenter);
            dialNum = Make(20, TextAnchor.MiddleCenter);
            gearStyle = Make(62, TextAnchor.MiddleCenter);
            speedStyle = Make(70, TextAnchor.MiddleCenter);
        }

        void Label(Rect r, string text, GUIStyle st, Color c)
        {
            var old = st.normal.textColor;
            st.normal.textColor = new Color(0f, 0f, 0f, 0.6f);
            GUI.Label(new Rect(r.x + 3f * s, r.y + 3f * s, r.width, r.height), text, st);
            st.normal.textColor = c;
            GUI.Label(r, text, st);
            st.normal.textColor = old;
        }

        /// <summary>Text centred on a point, with a coloured glow behind it.</summary>
        void CenterText(Vector2 p, string text, GUIStyle st, Color c, float glow = 0f)
        {
            var r = new Rect(p.x - 300f * s, p.y - 60f * s, 600f * s, 120f * s);
            var old = st.normal.textColor;
            if (glow > 0f)
            {
                st.normal.textColor = new Color(c.r, c.g, c.b, glow);
                foreach (var o in new[] { new Vector2(-2, 0), new Vector2(2, 0), new Vector2(0, -2), new Vector2(0, 2) })
                    GUI.Label(new Rect(r.x + o.x * s, r.y + o.y * s, r.width, r.height), text, st);
            }
            st.normal.textColor = c;
            GUI.Label(r, text, st);
            st.normal.textColor = old;
        }

        static void Box(Rect r, Color c)
        {
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = old;
        }

        Texture2D Disc()
        {
            if (disc != null) return disc;
            const int n = 128;
            disc = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Mathf.Sqrt((x + 0.5f - n / 2f) * (x + 0.5f - n / 2f) + (y + 0.5f - n / 2f) * (y + 0.5f - n / 2f));
                    px[y * n + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(n / 2f - d));
                }
            disc.SetPixels(px);
            disc.Apply();
            return disc;
        }

        void Circle(Vector2 c, float r, Color col)
        {
            var old = GUI.color;
            GUI.color = col;
            GUI.DrawTexture(new Rect(c.x - r, c.y - r, r * 2f, r * 2f), Disc());
            GUI.color = old;
        }

        /// <summary>A bar that points away from the pivot at angleDeg (clockwise from 12 o'clock), spanning radii r0 to r1.</summary>
        void Spoke(Vector2 pivot, float angleDeg, float r0, float r1, float thick, Color col)
        {
            var m = GUI.matrix;
            GUIUtility.RotateAroundPivot(angleDeg, pivot);
            Box(new Rect(pivot.x - thick / 2f, pivot.y - r1, thick, r1 - r0), col);
            GUI.matrix = m;
        }

        void OnGUI()
        {
            if (race == null || race.Player == null || track == null) return;
            Styles();
            float W = Screen.width, H = Screen.height;
            var p = race.Player;
            Color text = palette.uiText;
            Color accent = palette.laneLine;

            Gantry(W);

            // Top left: position, lap, coins
            Label(new Rect(40 * s, 24 * s, 600 * s, 90 * s), $"POS {race.PlaceOf(p)}/{race.Racers.Count}", big, text);
            Label(new Rect(44 * s, 100 * s, 600 * s, 50 * s), $"LAP {Mathf.Clamp(p.Lap, 1, race.totalLaps)}/{race.totalLaps}", mid, accent);
            Label(new Rect(44 * s, 142 * s, 600 * s, 50 * s), $"COINS {p.car.Coins}", mid, new Color(1f, 0.85f, 0.3f));

            // Top right: timers
            float shown = p.Finished ? p.FinishTime : race.RaceTime;
            Label(new Rect(W - 640 * s, 24 * s, 600 * s, 90 * s), RaceManager.FormatTime(race.CurrentState == RaceManager.State.Countdown ? 0f : shown), bigRight, text);
            Label(new Rect(W - 640 * s, 100 * s, 600 * s, 50 * s), $"LAST {RaceManager.FormatTime(p.LastLapTime)}", midRight, text);
            Label(new Rect(W - 640 * s, 140 * s, 600 * s, 50 * s), $"BEST {RaceManager.FormatTime(race.BestLapRecord)}", midRight, accent);

            // Level name, once the start gantry has gone
            if (race.CurrentState != RaceManager.State.Countdown && race.RaceTime > 1.2f && levelName.Length > 0)
                Label(new Rect(0, 14 * s, W, 40 * s), levelName, center, new Color(text.r, text.g, text.b, 0.8f));

            // Bottom left: rev dial
            float R = 150f * s;
            var dialCentre = new Vector2(40f * s + R + 6f * s, H - 40f * s - R - 6f * s);
            Dial(dialCentre, R, p.car);

            // Next to the dial: boost, shield, power-up
            float bx = dialCentre.x + R + 40f * s;
            var bar = new Rect(bx, H - 96 * s, 380 * s, 26 * s);
            Box(new Rect(bar.x - 4 * s, bar.y - 4 * s, bar.width + 8 * s, bar.height + 8 * s), new Color(0f, 0f, 0f, 0.5f));
            bool full = p.car.Boost01 >= 0.999f;
            Color fill = p.car.IsBoosting ? palette.flame : (full && Mathf.Repeat(Time.unscaledTime, 0.4f) < 0.2f ? Color.white : palette.curbA);
            Box(new Rect(bar.x, bar.y, bar.width * p.car.Boost01, bar.height), fill);
            Label(new Rect(bx, H - 70 * s, 600 * s, 30 * s), "SHIFT  BOOST", small, text);
            Slots(bx, H - 230 * s, p.car);

            // Bottom centre: controls
            Label(new Rect(0, H - 34 * s, W, 30 * s),
                "WASD / MOUSE (L-CLICK GAS, R-CLICK BRAKE)  ·  SPACE DRIFT  ·  Q SHIELD  ·  E POWER-UP  ·  1 2 3 LEVEL  ·  R RESTART",
                new GUIStyle(tiny) { alignment = TextAnchor.UpperCenter }, new Color(text.r, text.g, text.b, 0.7f));

            Minimap(new Rect(W - 300 * s, H - 330 * s, 260 * s, 260 * s));

            // Centre messages
            var centre = new Rect(0f, H * 0.5f - 120 * s, W, 240 * s);
            if (race.CurrentState == RaceManager.State.Racing && race.RaceTime < 0.8f)
                Label(centre, "GO!", huge, accent);
            else if (!p.Finished && p.car.Speed > 2f && p.Index >= 0 &&
                     Vector2.Dot(p.transform.up, track.Tangent(p.Index)) < -0.4f)
                Label(centre, "WRONG WAY", huge, palette.curbA);
            else if (p.car.SpinTime > 0f)
                Label(centre, "OIL!", huge, new Color(0.7f, 0.5f, 1f));

            if (p.Finished) Results(W, H);
            if (race.Paused)
            {
                Box(new Rect(0, 0, W, H), new Color(0f, 0f, 0f, 0.5f));
                Label(centre, "PAUSED", huge, text);
                Label(new Rect(0, centre.yMax, W, 50 * s), "Esc to resume  ·  R to restart", new GUIStyle(mid) { alignment = TextAnchor.UpperCenter }, text);
            }
        }

        // ---------------- start lights ----------------

        void Gantry(float W)
        {
            var st = race.CurrentState;
            float y = 0f;      // slide offset in design pixels (negative = off the top)
            if (st == RaceManager.State.Countdown)
            {
                float t = Mathf.Clamp01(race.StartClock / 0.5f);
                y = -(1f - (1f - (1f - t) * (1f - t))) * 230f;
            }
            else if (st == RaceManager.State.Racing || st == RaceManager.State.Finished)
            {
                if (race.RaceTime > 1.6f) return;
                float t = Mathf.Clamp01((race.RaceTime - 0.9f) / 0.5f);
                y = -t * t * 230f;
                if (race.RaceTime < 0f) return;
            }

            float spacing = 98f * s, r = 34f * s;
            float panelW = spacing * 5f + 30f * s, panelH = 190f * s;
            var panel = new Rect((W - panelW) / 2f, (24f + y) * s, panelW, panelH);
            Box(new Rect(W / 2f - 5f * s, 0f, 10f * s, panel.y + 4f * s), new Color(0.12f, 0.12f, 0.16f, 1f));
            Box(new Rect(panel.x - 5f * s, panel.y - 5f * s, panel.width + 10f * s, panel.height + 10f * s), new Color(0.35f, 0.36f, 0.45f, 1f));
            Box(panel, new Color(0.06f, 0.06f, 0.09f, 1f));

            for (int i = 0; i < 5; i++)
            {
                bool lit = st == RaceManager.State.Countdown && i < race.LightsLit;
                float litFor = race.StartClock - (race.lightsDelay + i * race.lightInterval);
                float pop = lit ? 1f + 0.18f * Mathf.Exp(-Mathf.Max(0f, litFor) * 9f) : 1f;
                float cx = panel.x + 15f * s + spacing * (i + 0.5f);
                for (int row = 0; row < 2; row++)
                {
                    var c = new Vector2(cx, panel.y + panelH * (row == 0 ? 0.3f : 0.7f));
                    Circle(c, r + 6f * s, new Color(0.02f, 0.02f, 0.03f, 1f));
                    if (lit)
                    {
                        Circle(c, r * 1.9f * pop, new Color(1f, 0.1f, 0.05f, 0.22f));
                        Circle(c, r * pop, new Color(1f, 0.12f, 0.08f, 1f));
                        Circle(c + new Vector2(-r * 0.25f, -r * 0.3f), r * 0.38f, new Color(1f, 0.7f, 0.6f, 0.9f));
                    }
                    else
                    {
                        Circle(c, r, new Color(0.20f, 0.04f, 0.04f, 1f));
                        Circle(c + new Vector2(-r * 0.25f, -r * 0.3f), r * 0.25f, new Color(0.35f, 0.12f, 0.12f, 1f));
                    }
                }
            }
        }

        // ---------------- rev dial ----------------

        static float DialAngle(float value01) => -135f + 270f * value01;

        void Dial(Vector2 c, float R, CarController car)
        {
            Circle(c, R + 7f * s, new Color(Cyan.r, Cyan.g, Cyan.b, 0.30f));
            Circle(c, R + 3f * s, Cyan);
            Circle(c, R, new Color(Face.r, Face.g, Face.b, 0.92f));
            Circle(c, R * 0.60f, new Color(0f, 0f, 0f, 0.28f));

            // Ticks every 0.2 (x1000 rpm); the last two thousand are the red zone
            for (int i = 0; i <= 50; i++)
            {
                float v = i * 0.2f;
                bool major = i % 5 == 0, red = v >= 8f - 0.01f;
                Color col = red ? Red : (major ? Color.white : new Color(0.7f, 0.85f, 1f, 0.7f));
                Spoke(c, DialAngle(v / 10f), R * (major ? 0.80f : 0.88f), R * 0.95f, (major ? 3.5f : 1.6f) * s, col);
            }
            // Red band along the rim
            for (float v = 8f; v <= 10f; v += 0.05f)
                Spoke(c, DialAngle(v / 10f), R * 0.955f, R * 0.985f, 3f * s, Red);

            for (int n = 0; n <= 10; n++)
            {
                float a = DialAngle(n / 10f) * Mathf.Deg2Rad;
                var pos = c + new Vector2(Mathf.Sin(a), -Mathf.Cos(a)) * R * 0.68f;
                CenterText(pos, n.ToString(), dialNum, n >= 8 ? Red : Color.white);
            }

            CenterText(c + new Vector2(0f, -R * 0.50f), "x1000", tiny, new Color(1f, 1f, 1f, 0.75f));
            CenterText(c + new Vector2(0f, -R * 0.39f), "rpm", tiny, new Color(1f, 1f, 1f, 0.75f));

            // Gear (orange) and speed (teal)
            CenterText(c + new Vector2(R * 0.44f, -R * 0.04f), car.Engine.GearLabel, gearStyle, Orange, 0.35f);
            int kmh = Mathf.RoundToInt(car.Speed * 9f);
            CenterText(c + new Vector2(-R * 0.06f, R * 0.24f), kmh.ToString("000"), speedStyle, Teal, 0.35f);
            CenterText(c + new Vector2(0f, R * 0.58f), "km/h", tiny, Pink);

            // Needle with a soft glow, then the hub
            float rpm = car.Engine.Rpm01;
            float ang = DialAngle(rpm);
            Spoke(c, ang, -R * 0.16f, R * 0.84f, 10f * s, new Color(Pink.r, Pink.g, Pink.b, 0.22f));
            Spoke(c, ang, -R * 0.16f, R * 0.84f, 4f * s, Pink);
            Circle(c, 11f * s, Color.white);
            Circle(c, 6f * s, Pink);
        }

        // ---------------- shield / power-up ----------------

        void Slots(float x, float y, CarController car)
        {
            float w = 380f * s, h = 52f * s, gap = 10f * s;

            var r1 = new Rect(x, y, w, h);
            Box(r1, new Color(0f, 0f, 0f, 0.5f));
            if (car.ShieldActive)
            {
                Box(new Rect(r1.x, r1.yMax - 6f * s, r1.width * Mathf.Clamp01(car.ShieldTime / car.shieldDuration), 6f * s), Cyan);
            }
            Circle(new Vector2(x + 28f * s, y + h / 2f), 13f * s, car.ShieldCharges > 0 || car.ShieldActive ? Cyan : new Color(0.3f, 0.3f, 0.4f));
            Label(new Rect(x + 56f * s, y + 9f * s, w, h), car.ShieldActive ? "SHIELD ON" : $"Q  SHIELD  x{car.ShieldCharges}", small, car.ShieldCharges > 0 || car.ShieldActive ? Color.white : new Color(1f, 1f, 1f, 0.4f));

            var r2 = new Rect(x, y + h + gap, w, h);
            Box(r2, new Color(0f, 0f, 0f, 0.5f));
            bool has = car.Held != PowerUp.None;
            Circle(new Vector2(x + 28f * s, r2.y + h / 2f), 13f * s, has ? Orange : new Color(0.3f, 0.3f, 0.4f));
            string label = car.TurboTime > 0f ? "TURBO!" : $"E  {PowerUpInfo.Label(car.Held)}";
            Label(new Rect(x + 56f * s, r2.y + 9f * s, w, h), label, small, has || car.TurboTime > 0f ? Color.white : new Color(1f, 1f, 1f, 0.4f));
        }

        // ---------------- minimap and results ----------------

        void Minimap(Rect r)
        {
            if (!mapReady)
            {
                mapMin = mapMax = track.Points[0];
                foreach (var q in track.Points) { mapMin = Vector2.Min(mapMin, q); mapMax = Vector2.Max(mapMax, q); }
                mapReady = true;
            }
            Box(r, new Color(0f, 0f, 0f, 0.35f));
            float range = Mathf.Max(mapMax.x - mapMin.x, mapMax.y - mapMin.y);
            float pad = 14f * s, size = r.width - pad * 2f;
            Vector2 ToMap(Vector2 w) => new Vector2(
                r.x + pad + (w.x - mapMin.x) / range * size,
                r.y + pad + size - (w.y - mapMin.y) / range * size);

            float dot = 4f * s;
            for (int i = 0; i < track.Count; i += 4)
            {
                var m = ToMap(track.Points[i]);
                Box(new Rect(m.x - dot / 2, m.y - dot / 2, dot, dot), new Color(1f, 1f, 1f, 0.5f));
            }
            foreach (var racer in race.Racers)
            {
                float d = (racer.IsPlayer ? 14f : 10f) * s;
                var m = ToMap(racer.transform.position);
                if (racer.IsPlayer) Box(new Rect(m.x - d / 2 - 2 * s, m.y - d / 2 - 2 * s, d + 4 * s, d + 4 * s), Color.white);
                Box(new Rect(m.x - d / 2, m.y - d / 2, d, d), racer.Color);
            }
        }

        void Results(float W, float H)
        {
            float w = 760 * s, rowH = 52 * s;
            float h = 150 * s + rowH * race.Standings.Count;
            var panel = new Rect((W - w) / 2f, (H - h) / 2f, w, h);
            Box(panel, new Color(0.05f, 0.04f, 0.1f, 0.85f));
            Label(new Rect(panel.x + 40 * s, panel.y + 20 * s, w, 80 * s), $"FINISHED  P{race.Player.FinishPlace}", big, palette.laneLine);
            for (int i = 0; i < race.Standings.Count; i++)
            {
                var r = race.Standings[i];
                float y = panel.y + 110 * s + i * rowH;
                Box(new Rect(panel.x + 40 * s, y + 12 * s, 22 * s, 22 * s), r.Color);
                Label(new Rect(panel.x + 80 * s, y, 400 * s, rowH), $"{i + 1}. {r.DisplayName}", mid, r.IsPlayer ? palette.laneLine : palette.uiText);
                Label(new Rect(panel.x, y, w - 40 * s, rowH), r.Finished ? RaceManager.FormatTime(r.FinishTime) : "racing…", midRight, palette.uiText);
            }
            Label(new Rect(panel.x, panel.yMax + 16 * s, w, 50 * s), "R to race again  ·  G for the garage", new GUIStyle(mid) { alignment = TextAnchor.UpperCenter }, palette.uiText);
        }
    }
}
