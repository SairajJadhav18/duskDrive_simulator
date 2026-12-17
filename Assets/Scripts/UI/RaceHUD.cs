using UnityEngine;

namespace DuskDrift
{
    /// <summary>
    /// Immediate-mode race HUD, laid out like a beach-rally game:
    /// position and lap top-left with thin underlines, race and lap time top-right, style points top-centre,
    /// a round minimap bottom-left, the neon rev dial bottom-right with boost, shield and item slots beside it,
    /// rival name tags over their cars, the lights-out gantry, results and pause.
    /// </summary>
    public class RaceHUD : MonoBehaviour
    {
        public RaceWorld world;
        public RaceFrame frame;
        public bool paused;
        public float bestLapRecord = -1f;

        static readonly Color Cyan = new Color(0.32f, 0.90f, 1f);
        static readonly Color Pink = new Color(1f, 0.30f, 0.55f);
        static readonly Color Teal = new Color(0.24f, 0.95f, 0.82f);
        static readonly Color Orange = new Color(1f, 0.64f, 0.23f);
        static readonly Color Red = new Color(1f, 0.23f, 0.36f);
        static readonly Color Face = new Color(0.05f, 0.04f, 0.14f);
        static readonly Color Gold = new Color(1f, 0.85f, 0.3f);

        GUIStyle huge, big, posStyle, mid, small, tiny, bigRight, midRight, smallRight, center, dialNum, gearStyle, speedStyle, tagStyle;
        float s = -1f;
        Texture2D disc, mapTex;
        RaceWorld mapFor;
        Vector2 mapMin; float mapRange;
        float shownStyle;

        // ---------------- drawing helpers ----------------

        void Styles()
        {
            float scale = Screen.height / 1080f;
            if (huge != null && Mathf.Approximately(scale, s)) return;
            s = scale;
            GUIStyle Make(int size, TextAnchor a, FontStyle f = FontStyle.Bold) => new GUIStyle(GUI.skin.label)
            {
                fontSize = Mathf.Max(8, Mathf.RoundToInt(size * s)), fontStyle = f, alignment = a, wordWrap = false, clipping = TextClipping.Overflow
            };
            huge = Make(150, TextAnchor.MiddleCenter);
            posStyle = Make(120, TextAnchor.UpperLeft, FontStyle.BoldAndItalic);
            big = Make(58, TextAnchor.UpperLeft, FontStyle.BoldAndItalic);
            mid = Make(32, TextAnchor.UpperLeft);
            small = Make(22, TextAnchor.UpperLeft);
            tiny = Make(16, TextAnchor.MiddleCenter);
            bigRight = Make(58, TextAnchor.UpperRight, FontStyle.BoldAndItalic);
            midRight = Make(32, TextAnchor.UpperRight);
            smallRight = Make(22, TextAnchor.UpperRight);
            center = Make(30, TextAnchor.UpperCenter);
            dialNum = Make(20, TextAnchor.MiddleCenter);
            gearStyle = Make(58, TextAnchor.MiddleCenter);
            speedStyle = Make(64, TextAnchor.MiddleCenter);
            tagStyle = Make(20, TextAnchor.LowerCenter);
        }

        void Label(Rect r, string text, GUIStyle st, Color c)
        {
            var old = st.normal.textColor;
            st.normal.textColor = new Color(0f, 0f, 0f, 0.55f * c.a);
            GUI.Label(new Rect(r.x + 3f * s, r.y + 3f * s, r.width, r.height), text, st);
            st.normal.textColor = c;
            GUI.Label(r, text, st);
            st.normal.textColor = old;
        }

        void CenterText(Vector2 p, string text, GUIStyle st, Color c, float glow = 0f)
        {
            var r = new Rect(p.x - 300f * s, p.y - 60f * s, 600f * s, 120f * s);
            var old = st.normal.textColor;
            var oldA = st.alignment;
            st.alignment = TextAnchor.MiddleCenter;
            if (glow > 0f)
            {
                st.normal.textColor = new Color(c.r, c.g, c.b, glow);
                foreach (var o in new[] { new Vector2(-2, 0), new Vector2(2, 0), new Vector2(0, -2), new Vector2(0, 2) })
                    GUI.Label(new Rect(r.x + o.x * s, r.y + o.y * s, r.width, r.height), text, st);
            }
            st.normal.textColor = c;
            GUI.Label(r, text, st);
            st.normal.textColor = old;
            st.alignment = oldA;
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

        void Spoke(Vector2 pivot, float angleDeg, float r0, float r1, float thick, Color col)
        {
            var m = GUI.matrix;
            GUIUtility.RotateAroundPivot(angleDeg, pivot);
            Box(new Rect(pivot.x - thick / 2f, pivot.y - r1, thick, r1 - r0), col);
            GUI.matrix = m;
        }

        void Underline(float x, float y, float w, Color c)
        {
            Box(new Rect(x, y, w, 2f * s), c);
            Box(new Rect(x, y, w * 0.25f, 4f * s), c);
        }

        // ---------------- main ----------------

        void Update()
        {
            if (world != null && world.Player != null)
                shownStyle = Mathf.MoveTowards(shownStyle, world.Player.Style, Mathf.Max(30f, Mathf.Abs(world.Player.Style - shownStyle) * 6f) * Time.unscaledDeltaTime);
        }

        void OnGUI()
        {
            if (world == null || world.Player == null) return;
            Styles();
            float W = Screen.width, H = Screen.height;
            var p = world.Player;
            var pal = world.Theme.palette;
            Color text = pal.uiText, accent = pal.laneLine;
            bool countdown = world.CurrentPhase == RaceWorld.Phase.Countdown;

            NameTags(W, H);
            Gantry(W);

            // ---- top left: position and lap ----
            float x0 = 44f * s;
            int place = world.PlaceOf(p);
            Label(new Rect(x0, 10f * s, 300f * s, 140f * s), place.ToString(), posStyle, text);
            Label(new Rect(x0 + (place >= 10 ? 150f : 82f) * s, 30f * s, 200f * s, 60f * s), Ordinal(place), mid, accent);
            Label(new Rect(x0 + (place >= 10 ? 150f : 82f) * s, 70f * s, 200f * s, 60f * s), "/" + world.Racers.Count, mid, new Color(text.r, text.g, text.b, 0.7f));
            Underline(x0, 146f * s, 300f * s, accent);
            Label(new Rect(x0, 156f * s, 300f * s, 50f * s), "LAP", small, new Color(text.r, text.g, text.b, 0.7f));
            Label(new Rect(x0 + 60f * s, 146f * s, 300f * s, 70f * s), $"{Mathf.Clamp(p.Lap, 1, world.TotalLaps)}/{world.TotalLaps}", big, text);
            Underline(x0, 218f * s, 300f * s, accent);
            Label(new Rect(x0, 228f * s, 300f * s, 40f * s), $"COINS  {p.Coins}", small, Gold);

            // ---- top right: race time, this lap, best ----
            float rx = W - 44f * s - 420f * s;
            float raceTime = p.Finished ? p.FinishTime : (countdown ? 0f : world.RaceTime);
            Label(new Rect(rx, 14f * s, 420f * s, 40f * s), "TIME", smallRight, new Color(text.r, text.g, text.b, 0.7f));
            Label(new Rect(rx, 36f * s, 420f * s, 70f * s), FormatTime(raceTime), bigRight, text);
            Underline(rx + 120f * s, 110f * s, 300f * s, accent);
            float lapTime = countdown || p.Finished ? 0f : world.RaceTime - p.LapStartTime;
            Label(new Rect(rx, 120f * s, 420f * s, 40f * s), $"LAP  {FormatTime(lapTime)}", midRight, text);
            Label(new Rect(rx, 160f * s, 420f * s, 40f * s), $"BEST  {FormatTime(bestLapRecord)}", smallRight, accent);
            Underline(rx + 120f * s, 196f * s, 300f * s, accent);

            // ---- top centre: level name, then style points ----
            if (!countdown)
            {
                if (world.RaceTime < 3f)
                    Label(new Rect(0, 24f * s, W, 40f * s), world.Theme.name, center, new Color(text.r, text.g, text.b, Mathf.Clamp01(3f - world.RaceTime)));
                else
                {
                    CenterText(new Vector2(W / 2f, 50f * s), Mathf.RoundToInt(shownStyle).ToString("N0"), big, Gold, 0.25f);
                    CenterText(new Vector2(W / 2f, 92f * s), "STYLE", tiny, new Color(1f, 1f, 1f, 0.7f));
                }
                for (int i = 0; i < world.StylePops.Count; i++)
                {
                    var pop = world.StylePops[i];
                    float a = Mathf.Clamp01(1.6f - pop.Age) * Mathf.Clamp01(pop.Age * 8f);
                    float y = (150f + (world.StylePops.Count - 1 - i) * 44f - pop.Age * 30f) * s;
                    CenterText(new Vector2(W / 2f, y), $"{pop.Text}  +{pop.Points}", mid, new Color(Gold.r, Gold.g, Gold.b, a), 0.3f * a);
                }
            }

            // ---- bottom left: round minimap ----
            float mapR = 150f * s;
            Minimap(new Vector2(44f * s + mapR, H - 44f * s - mapR), mapR);

            // ---- bottom right: rev dial with the gadget slots beside it ----
            float R = 150f * s;
            var dialCentre = new Vector2(W - 44f * s - R, H - 44f * s - R);
            Dial(dialCentre, R, p);
            float sx = dialCentre.x - R - 30f * s - 340f * s;
            Gadgets(sx, H - 44f * s - 196f * s, p, pal);

            // ---- warnings and big messages ----
            var centre = new Rect(0f, H * 0.36f - 90f * s, W, 180f * s);
            if (world.CurrentPhase == RaceWorld.Phase.Racing && world.RaceTime < 0.8f)
                Label(centre, "GO!", huge, accent);
            else if (p.SpinTime > 0f)
                Label(centre, "OIL!", huge, new Color(0.75f, 0.55f, 1f));
            else if (!p.Finished && !countdown && p.Lap == world.TotalLaps && world.RaceTime - p.LapStartTime < 2.5f && world.TotalLaps > 1)
                Label(centre, "FINAL LAP", huge, Pink);
            else if (!countdown && WorksAhead(p) && Mathf.Repeat(Time.unscaledTime, 0.6f) < 0.4f)
                Label(new Rect(0f, H * 0.30f, W, 60f * s), "ROAD WORKS AHEAD", center, new Color(1f, 0.78f, 0.12f));

            // ---- controls reminder for the first seconds ----
            if (countdown || world.RaceTime < 10f)
                Label(new Rect(0, H - 34f * s, W, 30f * s),
                    "W/S or MOUSE (L gas, R brake, steer to cursor)  ·  A/D steer  ·  SPACE drift  ·  SHIFT boost  ·  Q shield  ·  E item  ·  R restart  ·  G garage  ·  ESC pause",
                    new GUIStyle(tiny) { alignment = TextAnchor.UpperCenter }, new Color(text.r, text.g, text.b, 0.75f));

            if (p.Finished) Results(W, H);
            if (paused)
            {
                Box(new Rect(0, 0, W, H), new Color(0f, 0f, 0f, 0.5f));
                Label(centre, "PAUSED", huge, text);
                Label(new Rect(0, centre.yMax, W, 50f * s), "ESC resume  ·  R restart  ·  G garage  ·  1 2 3 change track", new GUIStyle(mid) { alignment = TextAnchor.UpperCenter }, text);
            }
        }

        bool WorksAhead(Racer p)
        {
            foreach (var w in world.Works)
            {
                float d = world.Track.DeltaZ(p.Z, w.StartZ);
                if (d > 0f && d < 9000f) return true;
            }
            return false;
        }

        static string Ordinal(int n)
        {
            if (n % 100 >= 11 && n % 100 <= 13) return "TH";
            switch (n % 10) { case 1: return "ST"; case 2: return "ND"; case 3: return "RD"; default: return "TH"; }
        }

        public static string FormatTime(float t)
        {
            if (t < 0f) return "--:--.--";
            int m = (int)(t / 60f);
            return $"{m}:{t - m * 60f:00.00}";
        }

        // ---------------- name tags ----------------

        void NameTags(float W, float H)
        {
            if (frame == null) return;
            float vw = frame.View.ViewW, vh = frame.View.ViewH;
            foreach (var t in frame.Tags)
            {
                if (t.alpha <= 0.02f) continue;
                float gx = (t.x / vw + 0.5f) * W, gy = (0.5f - t.y / vh) * H;
                int place = world.PlaceOf(t.racer);
                var col = new Color(1f, 1f, 1f, t.alpha);
                var r = new Rect(gx - 150f * s, gy - 34f * s, 300f * s, 30f * s);
                Box(new Rect(gx - 4f * s, gy - 6f * s, 8f * s, 6f * s), new Color(t.racer.Color.r, t.racer.Color.g, t.racer.Color.b, t.alpha));
                Label(r, $"{place}  {t.racer.Name}", tagStyle, col);
            }
        }

        // ---------------- start lights ----------------

        void Gantry(float W)
        {
            var st = world.CurrentPhase;
            float y;
            if (st == RaceWorld.Phase.Countdown)
            {
                float t = Mathf.Clamp01(world.StartClock / 0.5f);
                y = -(1f - (1f - (1f - t) * (1f - t))) * 230f;
            }
            else
            {
                if (world.RaceTime > 1.6f) return;
                float t = Mathf.Clamp01((world.RaceTime - 0.9f) / 0.5f);
                y = -t * t * 230f;
            }

            float spacing = 98f * s, r = 34f * s;
            float panelW = spacing * 5f + 30f * s, panelH = 190f * s;
            var panel = new Rect((W - panelW) / 2f, (24f + y) * s, panelW, panelH);
            Box(new Rect(W / 2f - 5f * s, 0f, 10f * s, Mathf.Max(0f, panel.y + 4f * s)), new Color(0.12f, 0.12f, 0.16f, 1f));
            Box(new Rect(panel.x - 5f * s, panel.y - 5f * s, panel.width + 10f * s, panel.height + 10f * s), new Color(0.35f, 0.36f, 0.45f, 1f));
            Box(panel, new Color(0.06f, 0.06f, 0.09f, 1f));

            for (int i = 0; i < 5; i++)
            {
                bool lit = st == RaceWorld.Phase.Countdown && i < world.LightsLit;
                float litFor = world.StartClock - (world.LightsDelay + i * world.LightInterval);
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

        void Dial(Vector2 c, float R, Racer car)
        {
            Circle(c, R + 7f * s, new Color(Cyan.r, Cyan.g, Cyan.b, 0.30f));
            Circle(c, R + 3f * s, Cyan);
            Circle(c, R, new Color(Face.r, Face.g, Face.b, 0.92f));
            Circle(c, R * 0.60f, new Color(0f, 0f, 0f, 0.28f));

            for (int i = 0; i <= 50; i++)
            {
                float v = i * 0.2f;
                bool major = i % 5 == 0, red = v >= 8f - 0.01f;
                Color col = red ? Red : (major ? Color.white : new Color(0.7f, 0.85f, 1f, 0.7f));
                Spoke(c, DialAngle(v / 10f), R * (major ? 0.80f : 0.88f), R * 0.95f, (major ? 3.5f : 1.6f) * s, col);
            }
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

            CenterText(c + new Vector2(R * 0.44f, -R * 0.04f), car.Engine.GearLabel, gearStyle, Orange, 0.35f);
            int kmh = Mathf.RoundToInt(Mathf.Abs(car.Speed) * 0.024f);
            CenterText(c + new Vector2(-R * 0.06f, R * 0.24f), kmh.ToString("000"), speedStyle, Teal, 0.35f);
            CenterText(c + new Vector2(0f, R * 0.58f), "km/h", tiny, Pink);

            float ang = DialAngle(car.Engine.Rpm01);
            Spoke(c, ang, -R * 0.16f, R * 0.84f, 10f * s, new Color(Pink.r, Pink.g, Pink.b, 0.22f));
            Spoke(c, ang, -R * 0.16f, R * 0.84f, 4f * s, Pink);
            Circle(c, 11f * s, Color.white);
            Circle(c, 6f * s, Pink);
        }

        // ---------------- boost / shield / item ----------------

        void Gadgets(float x, float y, Racer car, ThemePalette pal)
        {
            float w = 340f * s, h = 50f * s, gap = 10f * s;
            Color dim = new Color(1f, 1f, 1f, 0.4f);

            // Shield
            var r1 = new Rect(x, y, w, h);
            Box(r1, new Color(0f, 0f, 0f, 0.5f));
            bool shieldReady = car.ShieldCharge01 >= 1f;
            float shieldFill = car.ShieldActive ? car.ShieldTime / Racer.ShieldDuration : car.ShieldCharge01;
            Box(new Rect(r1.x, r1.yMax - 6f * s, r1.width * Mathf.Clamp01(shieldFill), 6f * s), car.ShieldActive || shieldReady ? Cyan : new Color(Cyan.r, Cyan.g, Cyan.b, 0.35f));
            Circle(new Vector2(x + 26f * s, y + h / 2f), 12f * s, shieldReady || car.ShieldActive ? Cyan : new Color(0.3f, 0.3f, 0.4f));
            Label(new Rect(x + 52f * s, y + 9f * s, w, h), car.ShieldActive ? "SHIELD ON" : (shieldReady ? "Q  SHIELD READY" : "Q  SHIELD CHARGING"), small, shieldReady || car.ShieldActive ? Color.white : dim);

            // Item
            var r2 = new Rect(x, y + h + gap, w, h);
            Box(r2, new Color(0f, 0f, 0f, 0.5f));
            bool has = car.Held != PowerUp.None;
            Circle(new Vector2(x + 26f * s, r2.y + h / 2f), 12f * s, has ? Orange : new Color(0.3f, 0.3f, 0.4f));
            string label = car.TurboTime > 0f ? "TURBO!" : (has ? $"E  {PowerUpInfo.Label(car.Held)}" : "E  ITEM  (grab a ? box)");
            Label(new Rect(x + 52f * s, r2.y + 9f * s, w, h), label, small, has || car.TurboTime > 0f ? Color.white : dim);

            // Boost tank
            var bar = new Rect(x, r2.yMax + gap + 6f * s, w, 22f * s);
            Box(new Rect(bar.x - 3f * s, bar.y - 3f * s, bar.width + 6f * s, bar.height + 6f * s), new Color(0f, 0f, 0f, 0.5f));
            bool full = car.Boost01 >= 0.999f;
            Color fill = car.IsBoosting ? pal.flame : (full && Mathf.Repeat(Time.unscaledTime, 0.4f) < 0.2f ? Color.white : pal.curbA);
            Box(new Rect(bar.x, bar.y, bar.width * car.Boost01, bar.height), fill);
            Label(new Rect(x, bar.yMax + 4f * s, w, 30f * s), "SHIFT  BOOST   (drift to charge)", small, new Color(1f, 1f, 1f, 0.8f));
        }

        // ---------------- minimap ----------------

        void BuildMap()
        {
            var path = world.Track.Path;
            Vector2 mn = path[0], mx = path[0];
            foreach (var q in path) { mn = Vector2.Min(mn, q); mx = Vector2.Max(mx, q); }
            mapRange = Mathf.Max(mx.x - mn.x, mx.y - mn.y);
            mapMin = (mn + mx) / 2f;

            const int N = 256;
            var cv = new PixelCanvas(N) { Wrap = false };
            cv.Disc(N / 2f, N / 2f, N / 2f - 1f, new Color(0.04f, 0.03f, 0.10f, 0.72f));
            for (int i = 0; i < 360; i += 2)
            {
                float a = i * Mathf.Deg2Rad;
                cv.Disc(N / 2f + Mathf.Cos(a) * (N / 2f - 3f), N / 2f + Mathf.Sin(a) * (N / 2f - 3f), 1.6f, new Color(Cyan.r, Cyan.g, Cyan.b, 0.8f));
            }
            Vector2 P(Vector2 w) => new Vector2(N / 2f + (w.x - mapMin.x) / mapRange * N * 0.72f, N / 2f + (w.y - mapMin.y) / mapRange * N * 0.72f);
            for (int pass = 0; pass < 2; pass++)
                for (int i = 0; i < path.Length; i += 4)
                {
                    var a = P(path[i]); var b = P(path[(i + 4) % path.Length]);
                    cv.Line(a.x, a.y, b.x, b.y, pass == 0 ? 9f : 5f, pass == 0 ? new Color(0f, 0f, 0f, 0.6f) : new Color(1f, 1f, 1f, 0.9f));
                }
            foreach (var w in world.Works)
            {
                int seg = world.Track.SegmentAt(w.StartZ), end = world.Track.SegmentAt(w.EndZ);
                for (int i = seg; i < end; i += 2) { var a = P(path[i % path.Length]); cv.Disc(a.x, a.y, 3f, new Color(1f, 0.75f, 0.1f)); }
            }
            var st = P(path[0]);
            cv.Disc(st.x, st.y, 5f, Color.white);
            cv.Disc(st.x, st.y, 3f, new Color(0.1f, 0.1f, 0.1f));
            if (mapTex != null) Destroy(mapTex);
            mapTex = cv.ToTexture(false, true);
            mapFor = world;
        }

        void Minimap(Vector2 c, float r)
        {
            if (mapFor != world || mapTex == null) BuildMap();
            GUI.DrawTexture(new Rect(c.x - r, c.y - r, r * 2f, r * 2f), mapTex);
            var path = world.Track.Path;
            Vector2 G(Vector2 w) => new Vector2(c.x + (w.x - mapMin.x) / mapRange * r * 2f * 0.72f, c.y - (w.y - mapMin.y) / mapRange * r * 2f * 0.72f);
            for (int i = world.Racers.Count - 1; i >= 0; i--)
            {
                var racer = world.Racers[i];
                if (racer.IsPlayer) continue;
                Circle(G(path[world.Track.SegmentAt(racer.Z)]), 7f * s, racer.Color);
            }
            var pp = G(path[world.Track.SegmentAt(world.Player.Z)]);
            Circle(pp, 12f * s, Color.white);
            Circle(pp, 8f * s, world.Player.Color);
        }

        // ---------------- results ----------------

        void Results(float W, float H)
        {
            float w = 820 * s, rowH = 52 * s;
            float h = 170 * s + rowH * world.Standings.Count;
            var panel = new Rect((W - w) / 2f, (H - h) / 2f, w, h);
            Box(panel, new Color(0.05f, 0.04f, 0.1f, 0.88f));
            var p = world.Player;
            Label(new Rect(panel.x + 40 * s, panel.y + 20 * s, w, 80 * s), $"FINISHED  {p.FinishPlace}{Ordinal(p.FinishPlace)}", big, world.Theme.palette.laneLine);
            Label(new Rect(panel.x, panel.y + 36 * s, w - 40 * s, 50 * s), $"STYLE {p.Style:N0}   COINS {p.Coins}", midRight, Gold);
            for (int i = 0; i < world.Standings.Count; i++)
            {
                var r = world.Standings[i];
                float y = panel.y + 120 * s + i * rowH;
                Box(new Rect(panel.x + 40 * s, y + 12 * s, 22 * s, 22 * s), r.Color);
                Label(new Rect(panel.x + 80 * s, y, 500 * s, rowH), $"{i + 1}. {r.Name}   {CarSpec.Get(r.Spec.model).name}", mid, r.IsPlayer ? world.Theme.palette.laneLine : world.Theme.palette.uiText);
                Label(new Rect(panel.x, y, w - 40 * s, rowH), r.Finished ? FormatTime(r.FinishTime) : "racing…", midRight, world.Theme.palette.uiText);
            }
            Label(new Rect(panel.x, panel.yMax + 16 * s, w, 50 * s), "R race again  ·  G garage  ·  1 2 3 change track", new GUIStyle(mid) { alignment = TextAnchor.UpperCenter }, world.Theme.palette.uiText);
        }

        void OnDestroy()
        {
            if (disc != null) Destroy(disc);
            if (mapTex != null) Destroy(mapTex);
        }
    }
}
