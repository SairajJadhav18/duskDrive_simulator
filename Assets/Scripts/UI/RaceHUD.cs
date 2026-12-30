using UnityEngine;

namespace DuskDrift
{
    /// <summary>
    /// Immediate-mode race HUD, laid out like a beach-rally game:
    /// position and lap top-left with thin underlines, race and lap time top-right, style points top-centre,
    /// a round minimap bottom-left, the 3D rev gauge bottom-right with boost, shield and item slots beside it,
    /// rival name tags over their cars, the lights-out gantry, results and pause.
    /// </summary>
    public partial class RaceHUD : MonoBehaviour
    {
        public RaceWorld world;
        public RaceFrame frame;
        public bool paused;
        public float bestLapRecord = -1f;
        /// <summary>Best finishing time on this track with this car before the current race (-1 if none).</summary>
        public float bestRaceRecord = -1f;
        public System.Action OnRestart, OnContinue, OnGarage, OnResume, OnSettings, OnMainMenu;
        /// <summary>True while the settings screen is open over the pause menu.</summary>
        public bool menuOpen;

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

        /// <summary>Like Label, but shrinks the text until it fits the rect's width (never below 60%).</summary>
        void FitLabel(Rect r, string text, GUIStyle st, Color c)
        {
            int size = st.fontSize;
            var content = new GUIContent(text);
            float w = st.CalcSize(content).x;
            if (w > r.width && w > 0f) st.fontSize = Mathf.Max(Mathf.RoundToInt(size * 0.6f), Mathf.FloorToInt(size * r.width / w));
            Label(r, text, st, c);
            st.fontSize = size;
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
            if (world != null && world.Player != null) GaugeUpdate(world.Player, paused ? 0f : Time.deltaTime);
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

            NitroScreenFX(W, H);
            NameTags(W, H);
            Gantry(W);

            // ---- top left: position and lap ----
            float x0 = 44f * s;
            int place = world.PlaceOf(p);
            if (!timeTrial)     // a time trial has nobody to place against: TimeTrialHUD draws its own tag here
            {
                Label(new Rect(x0, 10f * s, 300f * s, 140f * s), place.ToString(), posStyle, text);
                Label(new Rect(x0 + (place >= 10 ? 150f : 82f) * s, 30f * s, 200f * s, 60f * s), Ordinal(place), mid, accent);
                Label(new Rect(x0 + (place >= 10 ? 150f : 82f) * s, 70f * s, 200f * s, 60f * s), "/" + world.Racers.Count, mid, new Color(text.r, text.g, text.b, 0.7f));
            }
            Underline(x0, 146f * s, 300f * s, accent);
            if (world.Track.Open)
            {
                // A point-to-point run has no laps: show how far along it you are
                int pct = Mathf.Clamp(Mathf.FloorToInt(Mathf.Max(0f, p.Distance) / world.Track.Length * 100f), 0, 100);
                Label(new Rect(x0, 156f * s, 300f * s, 50f * s), "COURSE", small, new Color(text.r, text.g, text.b, 0.7f));
                Label(new Rect(x0 + 130f * s, 146f * s, 300f * s, 70f * s), p.Finished ? "FINISH" : pct + "%", big, text);
            }
            else
            {
                Label(new Rect(x0, 156f * s, 300f * s, 50f * s), "LAP", small, new Color(text.r, text.g, text.b, 0.7f));
                Label(new Rect(x0 + 60f * s, 146f * s, 300f * s, 70f * s), $"{Mathf.Clamp(p.Lap, 1, world.TotalLaps)}/{world.TotalLaps}", big, text);
            }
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
            if (!countdown && !p.Finished)      // the results panel shows the style total itself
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

            // ---- trick keys, shown while the car is flying ----
            if (p.Airborne && !p.Finished)
                TrickCards(W, H, p);

            // ---- road signs that pop up before a tunnel or the big jump ----
            if (!countdown && !p.Finished && !p.Airborne && world.CurrentPhase == RaceWorld.Phase.Racing)
            {
                bool jump = JumpAhead(p), tun = !jump && TunnelAhead(p);
                if (jump || tun) WarningSign(W, H, jump ? "JUMP" : "TUNNEL", jump ? "HOLD TIGHT" : "LIGHTS ON");
                else signTime = 0f;
            }

            // ---- controls reminder for the first seconds ----
            if (countdown || world.RaceTime < 10f)
                Label(new Rect(0, H - 34f * s, W, 30f * s),
                    "W/S or MOUSE (L gas, R brake, steer to cursor)  ·  A/D steer  ·  SPACE drift  ·  SHIFT boost  ·  Q shield  ·  E item  ·  (in the air: Q spin · E roll · C tilt)  ·  R restart  ·  G garage  ·  ESC pause",
                    new GUIStyle(tiny) { alignment = TextAnchor.UpperCenter }, new Color(text.r, text.g, text.b, 0.75f));

            if (p.Finished && !timeTrial) { Celebrate(W, H, place); Results(W, H); }
            if (paused && !menuOpen) PauseMenu(W, H);
        }

        // ---------------- the finish: the crowd goes wild ----------------

        static float Hash(float n) { float f = Mathf.Sin(n * 12.9898f) * 43758.5453f; return f - Mathf.Floor(f); }

        /// <summary>Confetti and firework bursts over the finish. A win gets the full show, a podium a smaller one, and the rest just a little confetti.</summary>
        void Celebrate(float W, float H, int place)
        {
            float T = Time.unscaledTime, since = Mathf.Max(0f, world.RaceTime - world.Player.FinishTime);
            float power = place <= 1 ? 1f : (place <= 3 ? 0.55f : 0.2f);
            Color[] cols = { new Color(1f, 0.23f, 0.42f), new Color(1f, 0.82f, 0.4f), new Color(0.25f, 0.82f, 1f), Color.white, new Color(1f, 0.54f, 0.23f), new Color(0.48f, 0.88f, 0.42f), new Color(0.69f, 0.38f, 1f) };
            // fireworks: a new burst every 0.7 s at a random spot in the sky, each one a ring of sparks that falls as it fades
            int bursts = place <= 1 ? 5 : (place <= 3 ? 3 : 0);
            for (int b = 0; b < bursts; b++)
            {
                float cycle = T * 1.35f + b * 0.62f, id = Mathf.Floor(cycle), age = cycle - id;
                if (age > 0.9f) continue;
                float cx = (0.12f + 0.76f * Hash(id * 3.7f + b * 11f)) * W, cy = (0.1f + 0.3f * Hash(id * 5.3f + b * 7f)) * H;
                Color c1 = cols[(int)(Hash(id + b) * 70f) % cols.Length];
                float rad = Mathf.Sqrt(age) * 0.16f * H * (0.8f + 0.4f * Hash(id));
                int n = 28;
                for (int i = 0; i < n; i++)
                {
                    float a = i / (float)n * Mathf.PI * 2f + id;
                    float fall = age * age * 0.07f * H;
                    float sz = Mathf.Max(2f, 5f * s) * (1f - age * 0.6f);
                    Box(new Rect(cx + Mathf.Cos(a) * rad - sz / 2f, cy + Mathf.Sin(a) * rad + fall - sz / 2f, sz, sz), new Color(c1.r, c1.g, c1.b, (1f - age / 0.9f) * 0.95f));
                }
                if (age < 0.12f) Box(new Rect(cx - 8f * s, cy - 8f * s, 16f * s, 16f * s), new Color(1f, 1f, 0.9f, 1f - age / 0.12f));
            }
            // confetti streaming down, swaying; it builds up over the first second
            int count = Mathf.RoundToInt(110f * power * Mathf.Clamp01(since / 1.2f + 0.2f));
            for (int i = 0; i < count; i++)
            {
                float h = Hash(i * 1.7f), h2 = Hash(i * 4.1f + 3f), h3 = Hash(i * 2.3f + 9f);
                float y = ((T * (0.18f + 0.22f * h) + h2) % 1f) * (H + 30f * s) - 15f * s;
                float x = h3 * W + Mathf.Sin(T * (1.5f + h) + i) * 22f * s;
                float flip = Mathf.Abs(Mathf.Sin(T * (4f + h * 4f) + i));
                Box(new Rect(x, y, 5f * s, Mathf.Max(1f, 7f * s * flip)), cols[i % cols.Length]);
            }
        }

        float signTime;

        /// <summary>A vintage marquee road sign: a glowing cream diamond board on two posts, a rim of bulbs whose lights chase round it,
        /// the hazard's name in neon letters in red discs along the top, a starburst above and "AHEAD" in big red letters.
        /// It pops in with a bounce; only the bulbs move, so the words stay steady and easy to read at speed.</summary>
        // ---------------- air tricks: one card per move, with its picture and key ----------------

        static readonly string[] TrickName = { "", "SPIN", "BARREL ROLL", "SIDE TILT" };
        static readonly string[] TrickKey = { "", "Q", "E", "C" };
        static readonly string[] TrickHint = { "", "Flat spin", "Full roll", "Lean over" };

        /// <summary>While the car hangs at the top of the jump: three cards to choose from. Once a trick is on: just that card.</summary>
        void TrickCards(float W, float H, Racer p)
        {
            bool choosing = p.Hovering;
            if (!choosing && p.TrickKind == Racer.Trick.None) return;
            float cw = 210f * s, ch = 270f * s, gap = 26f * s;
            int first = choosing ? 1 : (int)p.TrickKind, last = choosing ? 3 : first;
            int count = last - first + 1;
            float total = count * cw + (count - 1) * gap, x0 = (W - total) * 0.5f, y0 = H * (choosing ? 0.2f : 0.17f);
            if (choosing)
            {
                float pulse = 0.8f + 0.2f * Mathf.Sin(Time.unscaledTime * 6f);
                Label(new Rect(0f, y0 - 70f * s, W, 60f * s), "CHOOSE YOUR TRICK", big2(), new Color(1f, 0.95f, 0.5f, pulse));
            }
            for (int t = first; t <= last; t++)
            {
                var r = new Rect(x0 + (t - first) * (cw + gap), y0, cw, ch);
                float done = choosing ? 0f : p.TrickT;
                Color accent = t == 1 ? TrickArt.Spin : t == 2 ? TrickArt.Roll : TrickArt.Tilt;
                UiKit.Panel(r, s);
                // picture: arrows behind, the car doing the move in front
                var pic = new Rect(r.x + cw * 0.12f, r.y + 14f * s, cw * 0.76f, cw * 0.76f);
                Draw(pic, T("trickArrows" + t, () => t == 1 ? TrickArt.SpinArrows() : t == 2 ? TrickArt.RollArrow() : TrickArt.TiltArrows()), new Color(1f, 1f, 1f, 0.9f));
                var car = new Rect(pic.x + pic.width * 0.2f, pic.y + pic.height * 0.2f, pic.width * 0.6f, pic.height * 0.6f);
                float ang = 0f, tt = Time.unscaledTime;
                if (choosing) ang = t == 1 ? tt * 160f : t == 2 ? tt * 200f : Mathf.Sin(tt * 3.2f) * 28f;
                else ang = t == 3 ? -p.TrickDir * 28f * Mathf.Sin(Mathf.PI * done) : -p.TrickDir * 360f * done;
                var oldM = GUI.matrix;
                GUIUtility.RotateAroundPivot(ang, car.center);
                Draw(car, T(t == 1 ? "trickTop" : "trickRear", () => t == 1 ? TrickArt.CarTop() : TrickArt.CarRear()), Color.white);
                GUI.matrix = oldM;
                Label(new Rect(r.x, r.y + cw * 0.84f, cw, 36f * s), TrickName[t], midC(), Color.white);
                // the key cap
                float kc = 54f * s;
                var cap = new Rect(r.center.x - kc / 2f, r.yMax - kc * 0.62f, kc, kc);
                Box(new Rect(cap.x - 3f * s, cap.y - 3f * s, cap.width + 6f * s, cap.height + 6f * s), new Color(0.05f, 0.06f, 0.1f));
                Box(cap, accent);
                Label(cap, TrickKey[t], midC(), new Color(0.05f, 0.06f, 0.1f));
            }
            if (choosing)
                Label(new Rect(0f, y0 + ch + 40f * s, W, 40f * s), "Press the key to go", tiny2(), new Color(1f, 1f, 1f, 0.85f));
        }

        GUIStyle big2() => new GUIStyle(huge) { fontSize = Mathf.RoundToInt(huge.fontSize * 0.55f), alignment = TextAnchor.MiddleCenter };
        GUIStyle midC() => new GUIStyle(mid) { alignment = TextAnchor.MiddleCenter };
        GUIStyle tiny2() => new GUIStyle(center);

        void WarningSign(float W, float H, string word, string note)
        {
            signTime += Time.unscaledDeltaTime;
            float pop = Mathf.Clamp01(signTime / 0.25f);
            float k = s * 0.8f * (pop < 1f ? 1.25f * Mathf.Sin(pop * Mathf.PI * 0.5f) : 1f);
            float bw = 560f * k, bh = 250f * k;
            float cx = W * 0.5f, top = H * 0.115f;                 // top of the board (the discs and star sit above it)
            var board = new Rect(cx - bw * 0.5f, top + 40f * s * 0.8f, bw, bh);
            var gold = new Color(0.8f, 0.6f, 0.22f);

            // two blue posts behind the board
            foreach (float px in new[] { -0.17f, 0.17f })
            {
                Box(new Rect(cx + px * bw - 12f * k, board.center.y, 24f * k, bh * 0.5f + 52f * k), new Color(0.07f, 0.1f, 0.42f));
                Box(new Rect(cx + px * bw - 12f * k, board.center.y, 7f * k, bh * 0.5f + 52f * k), new Color(0.2f, 0.28f, 0.7f));
            }
            // soft glow, then the board
            Draw(new Rect(board.x - 50f * k, board.y - 60f * k, bw + 100f * k, bh + 120f * k), T("glow", () => HorizonArt.Glow(128, Color.white)), new Color(1f, 0.7f, 0.25f, 0.30f));
            Draw(new Rect(board.x - bw * 0.06f, board.y - bh * 0.06f, bw * 1.12f, bh * 1.12f), T("signboard", () => HudArt.SignBoard()), Color.white);
            var dia = new Rect(board.x, board.y, bw, bh);

            // bulbs along the four rim edges (the corners are rounded, so each edge stops short of them)
            float br = 9.5f * k;
            int per = 6;                                              // 24 bulbs in all, so alternate bulbs are lit with no gap at the seam
            int total = per * 4, step = Mathf.FloorToInt(signTime * 14f);
            Vector2 L = new Vector2(dia.x + 0.02f * bw, dia.center.y), Tp = new Vector2(dia.center.x, dia.y + 0.03f * bh),
                    Rr = new Vector2(dia.xMax - 0.02f * bw, dia.center.y), Bt = new Vector2(dia.center.x, dia.yMax - 0.03f * bh);
            Vector2[] corners = { L, Tp, Rr, Bt };
            for (int i = 0; i < total; i++)
            {
                int e = i / per; float f = 0.10f + 0.80f * ((i % per) + 0.5f) / per;
                var p = Vector2.Lerp(corners[e], corners[(e + 1) % 4], f);
                bool lit = ((i - step) % 2 + 2) % 2 == 0;
                Circle(p, br + 2.2f * s, new Color(0.35f, 0.22f, 0.05f, 1f));
                if (lit)
                {
                    Circle(p, br * 1.9f, new Color(1f, 0.55f, 0.1f, 0.42f));
                    Circle(p, br, new Color(1f, 0.62f, 0.12f, 1f));
                    Circle(p, br * 0.6f, new Color(1f, 1f, 0.85f, 1f));
                }
                else Circle(p, br, new Color(0.55f, 0.2f, 0.08f, 1f));
            }

            // starburst on top
            var sc = new Vector2(cx, top - 34f * k);
            float sr = 40f * k;
            var red = new Color(1f, 0.28f, 0.1f); var yel = new Color(1f, 0.85f, 0.25f);
            Circle(sc, sr * 0.75f, new Color(0.6f, 0.08f, 0.04f, 0.9f));
            var oldM = GUI.matrix;
            foreach (float ang in new[] { 0f, 45f, 90f, 135f })
            {
                float len = (ang % 90f == 0f ? 1f : 0.62f) * sr;
                GUIUtility.RotateAroundPivot(ang, sc);
                Box(new Rect(sc.x - 2.5f * k, sc.y - len, 5f * k, len * 2f), red);
                Box(new Rect(sc.x - 1.1f * k, sc.y - len * 0.92f, 2.2f * k, len * 1.84f), yel);
                GUI.matrix = oldM;
            }
            Circle(sc, 6f * k, yel);

            // neon letters in red discs along the upper edges
            int n = word.Length;
            float pitch = Mathf.Min(78f * k, bw * 0.80f / n), dr = pitch * 0.46f;
            var lt = new GUIStyle(center) { fontSize = Mathf.RoundToInt(dr * 1.35f), alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            for (int i = 0; i < n; i++)
            {
                float dx = (i - (n - 1) * 0.5f) * pitch;
                float ey = dia.y + 0.5f * bh * (Mathf.Sqrt(dx * dx + (0.24f * bw) * (0.24f * bw)) - 0.24f * bw) / (bw * 0.5f) * 1.0f;
                var dc = new Vector2(cx + dx, ey - dr * 0.25f + 2f * k);
                Circle(dc, dr + 3f * k, new Color(0.45f, 0.3f, 0.08f, 1f));
                Circle(dc, dr + 0.5f * k, new Color(1f, 0.96f, 0.85f, 1f));
                Circle(dc, dr - 2.5f * k, new Color(0.85f, 0.14f, 0.08f, 1f));
                Circle(dc, dr - 5.5f * k, new Color(0.62f, 0.07f, 0.05f, 1f));
                var lr = new Rect(dc.x - dr, dc.y - dr, dr * 2f, dr * 2f);
                lt.normal.textColor = new Color(1f, 0.6f, 0.1f, 0.6f);
                foreach (var o in new[] { new Vector2(-1.5f, 0), new Vector2(1.5f, 0), new Vector2(0, -1.5f), new Vector2(0, 1.5f) })
                    GUI.Label(new Rect(lr.x + o.x * k, lr.y + o.y * k, lr.width, lr.height), word.Substring(i, 1), lt);
                lt.normal.textColor = new Color(1f, 0.93f, 0.35f, 1f);
                GUI.Label(lr, word.Substring(i, 1), lt);
            }

            // the face: a small blue line, then big red AHEAD
            var big = new GUIStyle(center) { fontSize = Mathf.RoundToInt(80f * k), alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            big.normal.textColor = new Color(0.92f, 0.1f, 0.08f);
            GUI.Label(new Rect(dia.x, dia.center.y - 38f * k, bw, 90f * k), "AHEAD", big);
            var sm = new GUIStyle(center) { fontSize = Mathf.RoundToInt(28f * k), alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            sm.normal.textColor = new Color(0.1f, 0.2f, 0.75f);
            GUI.Label(new Rect(dia.x, dia.center.y + 44f * k, bw, 34f * k), note, sm);
        }

        /// <summary>How far ahead a warning sign shows: the old fixed distance plus two seconds of driving at the current speed, so it is two seconds earlier at any speed.</summary>
        static float SignLead(Racer p, float baseLead) => baseLead + 2f * Mathf.Max(0f, p.Speed);

        bool TunnelAhead(Racer p)
        {
            var tr = world.Track;
            if (tr.Tunnel == null) return false;
            int a = tr.SegmentAt(p.Z);
            if (tr.IsTunnel(a)) return false;
            int ahead = Mathf.CeilToInt(SignLead(p, 14000f) / RoadTrack.SegLen);
            for (int i = 1; i <= ahead; i++)
                if (tr.TunnelStart[tr.Wrap(a + i)]) return true;
            return false;
        }

        bool JumpAhead(Racer p)
        {
            if (!world.Track.HasJump || p.Airborne) return false;
            float d = world.Track.DeltaZ(p.Z, world.Track.JumpLipZ);
            return d > 0f && d < SignLead(p, 14000f);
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

        static Texture2D T(string key, System.Func<PixelCanvas> paint, bool repeat = false) => UiKit.Tex(key, paint, true, repeat);
        static readonly Color LampRed = new Color(1f, 0.12f, 0.1f), LampGreen = new Color(0.15f, 1f, 0.3f);

        void Draw(Rect r, Texture2D t, Color tint)
        {
            var old = GUI.color;
            GUI.color = tint;
            GUI.DrawTexture(r, t);
            GUI.color = old;
        }

        Rect Around(Vector2 c, float half) => new Rect(c.x - half, c.y - half, half * 2f, half * 2f);

        /// <summary>
        /// The lights-out gantry: a chrome banner with smoked glass and a checkered flag waving behind it,
        /// carrying five glossy light pods. It drops in on its cables with a bounce and a swing, the red lamps
        /// come on one by one, then all go out together, the green lamps flash, the flag snaps to full
        /// brightness and the gantry is pulled up out of view.
        /// </summary>
        void Gantry(float W)
        {
            var st = world.CurrentPhase;
            float y, swing, go;   // go: 0 while waiting, 1 at lights out fading to 0
            if (st == RaceWorld.Phase.Countdown)
            {
                float t = world.StartClock;
                // damped spring drop: overshoots a little and settles
                y = -Mathf.Exp(-5.5f * t) * Mathf.Cos(10f * t) * 330f;
                swing = 3.2f * Mathf.Exp(-3f * t) * Mathf.Sin(8.5f * t);
                go = 0f;
            }
            else
            {
                if (st != RaceWorld.Phase.Racing || world.RaceTime > 1.7f) return;
                float t = Mathf.Clamp01((world.RaceTime - 0.85f) / 0.6f);
                y = -t * t * 330f;
                swing = -1.5f * t;
                go = 1f - Mathf.Clamp01((world.RaceTime - 0.9f) / 0.8f);
            }

            float P = 230f * s;                  // pod canvas size on screen
            float spacing = 150f * s;
            float bannerW = spacing * 5f + 70f * s, bannerH = P * 0.6f;
            float cy = (24f + y) * s + P / 2f;
            var banner = new Rect(W / 2f - bannerW / 2f, cy - bannerH / 2f, bannerW, bannerH);

            var m = GUI.matrix;
            GUIUtility.RotateAroundPivot(swing, new Vector2(W / 2f, 0f));

            // cables
            foreach (float cx in new[] { banner.x + bannerW * 0.2f, banner.xMax - bannerW * 0.2f })
            {
                Box(new Rect(cx - 2.5f * s, 0f, 5f * s, Mathf.Max(0f, banner.y + 6f * s)), new Color(0.06f, 0.06f, 0.09f, 1f));
                Box(new Rect(cx - 1.5f * s, 0f, 1.5f * s, Mathf.Max(0f, banner.y + 6f * s)), new Color(0.4f, 0.44f, 0.56f, 1f));
            }
            // soft shadow under the banner
            Draw(new Rect(banner.x - 30f * s, banner.y + 10f * s, banner.width + 60f * s, banner.height + 50f * s), T("glow", () => HorizonArt.Glow(128, Color.white)), new Color(0f, 0f, 0f, 0.55f));

            float k = 0.75f * s;   // banner art px to screen px
            UiKit.Nine(banner, T("banner", () => HudArt.Banner()), 128, 40, k, Color.white);

            // checkered flag waving behind the glass
            var inner = new Rect(banner.x + 15f * k, banner.y + 15f * k, banner.width - 30f * k, banner.height - 30f * k);
            GUI.BeginGroup(inner);
            {
                var flag = T("checker", () => HudArt.Checker(), true);
                float tile = 96f * s;
                const int N = 56;
                float sw = inner.width / N, time = Time.time * (go > 0f ? 11f : 5f);
                float alpha = 0.55f + 0.45f * go;
                for (int j = 0; j < N; j++)
                {
                    float f = j / (float)N;
                    float ph = f * Mathf.PI * 2f * 1.4f - time;
                    float amp = inner.height * (0.05f + 0.07f * f) * (1f + go * 0.6f);
                    float yo = Mathf.Sin(ph) * amp;
                    float shade = 0.72f + 0.3f * Mathf.Cos(ph);
                    var old = GUI.color;
                    GUI.color = new Color(shade, shade, shade, alpha);
                    float u0 = j * sw / tile, v0 = 0f;
                    GUI.DrawTextureWithTexCoords(new Rect(j * sw, -inner.height * 0.15f + yo, sw + 1f, inner.height * 1.3f), flag,
                        new Rect(u0, v0, sw / tile, inner.height * 1.3f / tile));
                    GUI.color = old;
                }
                // smoked glass over the flag, with a reflection band
                Box(new Rect(0f, 0f, inner.width, inner.height), new Color(0.02f, 0.02f, 0.06f, 0.3f * (1f - go)));
                Box(new Rect(0f, 0f, inner.width, inner.height * 0.22f), new Color(1f, 1f, 1f, 0.07f));
            }
            GUI.EndGroup();

            var podTex = T("pod", () => HudArt.Pod());
            for (int i = 0; i < 5; i++)
            {
                float px = W / 2f + spacing * (i - 2f);
                var pr = new Rect(px - P / 2f, cy - P / 2f, P, P);
                Draw(new Rect(pr.x + 8f * s, pr.y + 10f * s, P, P), podTex, new Color(0f, 0f, 0f, 0.45f));
                Draw(pr, podTex, Color.white);

                bool red = st == RaceWorld.Phase.Countdown && i < world.LightsLit;
                float litFor = world.StartClock - (world.LightsDelay + i * world.LightInterval);
                float pop = red ? 1f + 0.35f * Mathf.Exp(-Mathf.Max(0f, litFor) * 8f) : 1f;
                bool green = go > 0f && Mathf.Repeat(world.RaceTime, 0.24f) < 0.17f;
                for (int lamp = 0; lamp < 2; lamp++)
                {
                    var lc = new Vector2(px, pr.y + P * (1f - HudArt.PodLampY[lamp]));
                    float lr = HudArt.PodLensR * P;
                    bool on = lamp == 0 ? red : green;
                    Color tint = lamp == 0 ? LampRed : LampGreen;
                    string key = (lamp == 0 ? "red" : "green") + (on ? "On" : "Off");
                    Draw(Around(lc, lr), T("lens" + key, () => HudArt.Lens(tint, on)), Color.white);
                    if (on)
                    {
                        float a = lamp == 0 ? 0.55f : 0.65f * go;
                        Draw(Around(lc, lr * 2.6f * pop), T("glow", () => HorizonArt.Glow(128, Color.white)), new Color(tint.r, tint.g, tint.b, a));
                        Draw(Around(lc, lr * 1.25f), T("glow", () => HorizonArt.Glow(128, Color.white)), new Color(1f, 1f, 1f, 0.25f * pop));
                    }
                }
            }
            GUI.matrix = m;
        }

        // ---------------- rev gauge ----------------

        static float DialAngle(float value01) => HudArt.DialAngle(value01);

        float needle = 0.12f, needleVel, gearPop, shiftFlash;
        int lastGear = int.MinValue;

        /// <summary>Needle spring, start-up sweep, limiter flutter and gear-change pop. Runs once per frame.</summary>
        void GaugeUpdate(Racer car, float dt)
        {
            if (dt <= 0f) return;
            float target = car.Engine.Rpm01;
            if (world.CurrentPhase == RaceWorld.Phase.Countdown && world.StartClock < 1.6f)
            {
                // ignition sweep: needle runs to the stop and back while the gantry drops in
                float t = world.StartClock / 1.6f;
                float sweep = t < 0.45f ? Mathf.SmoothStep(0f, 1f, t / 0.45f) : 1f - Mathf.SmoothStep(0f, 1f, (t - 0.45f) / 0.55f);
                target = Mathf.Max(target, sweep);
            }
            if (car.Engine.Rpm01 > 0.965f) target += Random.Range(-0.025f, 0.01f);   // bouncing on the limiter
            const float K = 260f, D = 20f;                                             // slightly underdamped
            for (float left = dt; left > 0f; left -= 1f / 240f)
            {
                float h = Mathf.Min(left, 1f / 240f);
                needleVel += (K * (target - needle) - D * needleVel) * h;
                needle += needleVel * h;
            }
            needle = Mathf.Clamp(needle, -0.02f, 1.03f);
            int g = car.Engine.Gear;
            if (lastGear != int.MinValue && g != lastGear) gearPop = 1f;
            lastGear = g;
            gearPop = Mathf.Max(0f, gearPop - dt * 3.5f);
            shiftFlash += dt;
        }

        /// <summary>
        /// A solid, lit rev gauge: drop shadow and a visible side wall so it reads as a thick puck, chrome bezel,
        /// recessed face, a sprung blade needle with its own shadow, a glass reflection, an LCD speed readout,
        /// and a row of shift lights over the top that fill up with revs and flash on the limiter.
        /// </summary>
        /// <summary>
        /// Screen effects for the nitro: glowing blue edges that pulse while it burns, and a white flash
        /// that fades fast the moment it lights. Drawn first so the HUD stays on top.
        /// </summary>
        void NitroScreenFX(float W, float H)
        {
            if (frame == null) return;
            float n = frame.Nitro01, kick = world.NitroKick;
            if (n < 0.01f && kick < 0.01f) return;
            var vig = T("nitroVignette", () =>
            {
                const int N = 64;
                var cv = new PixelCanvas(N);
                for (int y = 0; y < N; y++)
                    for (int x = 0; x < N; x++)
                    {
                        float dx = (x + 0.5f) / N * 2f - 1f, dy = (y + 0.5f) / N * 2f - 1f;
                        float d = Mathf.Sqrt(dx * dx + dy * dy) / 1.2f;
                        float a = Mathf.Clamp01((d - 0.45f) / 0.55f);
                        cv.Px[y * N + x] = new Color(1f, 1f, 1f, a * a);
                    }
                return cv;
            });
            float pulse = 0.85f + 0.15f * Mathf.Sin(Time.unscaledTime * 24f);
            var edge = new Color(0.25f, 0.65f, 1f, Mathf.Clamp01(0.75f * n * pulse + 0.5f * kick));
            Draw(new Rect(0f, 0f, W, H), vig, edge);
            if (kick > 0.01f) Box(new Rect(0f, 0f, W, H), new Color(0.8f, 0.92f, 1f, 0.3f * kick * kick));
        }

        void Dial(Vector2 c, float R, Racer car)
        {
            float speed01 = Mathf.Clamp01(Mathf.Abs(car.Speed) / Mathf.Max(1f, car.Spec.TopSpeed));
            if (Event.current.type == EventType.Repaint && (speed01 > 0.85f || car.IsBoosting))
                c += new Vector2(Random.Range(-1f, 1f), Random.Range(-1f, 1f)) * (car.IsBoosting ? 1.8f : 0.9f) * s;

            float Ro = R + 12f * s;                 // bezel outer radius
            float Rf = Ro * HudArt.FaceR;           // face radius
            var glow = T("glow", () => HorizonArt.Glow(128, Color.white));

            // boost halo
            if (car.IsBoosting)
            {
                var fl = world.Theme.palette.flame;
                Draw(Around(c, Ro * 1.55f), glow, new Color(fl.r, fl.g, fl.b, 0.45f + 0.15f * Mathf.Sin(Time.time * 30f)));
            }
            // drop shadow and the side wall of the puck
            Draw(Around(c + new Vector2(10f, 16f) * s, Ro * 1.3f), glow, new Color(0f, 0f, 0f, 0.75f));
            var body = T("gaugeBody", () => HudArt.GaugeBody());
            for (int i = 7; i >= 1; i--)
            {
                float k = i / 7f;
                Draw(Around(c + new Vector2(0f, 11f * s * k), Ro), body, new Color(0.22f - 0.1f * k, 0.24f - 0.1f * k, 0.34f - 0.12f * k, 1f));
            }
            Draw(Around(c, Ro), body, Color.white);

            // red zone heats up as the needle gets near it, and the face flashes on the limiter
            float heat = Mathf.Clamp01((needle - 0.72f) / 0.2f);
            if (heat > 0f)
            {
                float a = DialAngle(0.9f) * Mathf.Deg2Rad;
                Draw(Around(c + new Vector2(Mathf.Sin(a), -Mathf.Cos(a)) * Rf * 0.86f, Rf * 0.55f), glow, new Color(1f, 0.15f, 0.25f, 0.45f * heat));
            }
            bool limiter = car.Engine.Rpm01 > 0.95f;
            if (limiter && Mathf.Repeat(shiftFlash, 0.12f) < 0.06f) Circle(c, Rf * 0.98f, new Color(1f, 0.1f, 0.2f, 0.12f));

            // numbers
            for (int n = 0; n <= 10; n++)
            {
                float a = DialAngle(n / 10f) * Mathf.Deg2Rad;
                var pos = c + new Vector2(Mathf.Sin(a), -Mathf.Cos(a)) * Rf * 0.70f;
                CenterText(pos + new Vector2(1.5f, 2f) * s, n.ToString(), dialNum, new Color(0f, 0f, 0f, 0.7f));
                CenterText(pos, n.ToString(), dialNum, n >= 8 ? new Color(1f, 0.35f, 0.42f) : Color.white);
            }
            CenterText(c + new Vector2(0f, -Rf * 0.42f), "x1000 rpm", tiny, new Color(0.75f, 0.85f, 1f, 0.7f));

            // gear: a small chrome-ringed window that pops on a shift
            var gc = c + new Vector2(Rf * 0.44f, -Rf * 0.02f);
            Circle(gc, Rf * 0.17f, new Color(0.5f, 0.56f, 0.7f, 1f));
            Circle(gc, Rf * 0.15f, new Color(0.02f, 0.02f, 0.05f, 1f));
            if (gearPop > 0f) Draw(Around(gc, Rf * 0.4f * (1f + gearPop * 0.4f)), glow, new Color(Orange.r, Orange.g, Orange.b, 0.6f * gearPop));
            var gm = GUI.matrix;
            float gs = 1f + 0.45f * gearPop * gearPop;
            GUIUtility.ScaleAroundPivot(new Vector2(gs, gs), gc);
            CenterText(gc, car.Engine.GearLabel, gearStyle, Orange, 0.35f);
            GUI.matrix = gm;

            // LCD speed readout with unlit segments behind the digits
            var lcd = new Rect(c.x - Rf * 0.42f, c.y + Rf * 0.34f, Rf * 0.84f, Rf * 0.4f);
            UiKit.Nine(lcd, T("lcd", () => HudArt.Lcd()), 128, 24, 0.5f * s, Color.white);
            int kmh = Mathf.RoundToInt(Mathf.Abs(car.Speed) * 0.024f);
            var lc = new Vector2(lcd.center.x, lcd.center.y + 1f * s);
            CenterText(lc, "888", speedStyle, new Color(Teal.r, Teal.g, Teal.b, 0.08f));
            CenterText(lc, kmh.ToString("000"), speedStyle, Teal, 0.3f);
            CenterText(c + new Vector2(0f, Rf * 0.86f), "km/h", tiny, Pink);

            // needle: shadow first, then the blade, a glow at the tip and the chrome hub
            float ang = DialAngle(needle);
            float Hn = Rf * 0.93f / 0.96f;
            var ntex = T("needle", () => HudArt.Needle());
            var m = GUI.matrix;
            GUIUtility.RotateAroundPivot(ang, c + new Vector2(6f, 9f) * s);
            Draw(Around(c + new Vector2(6f, 9f) * s, Hn), ntex, new Color(0f, 0f, 0f, 0.5f));
            GUI.matrix = m;
            GUIUtility.RotateAroundPivot(ang, c);
            Draw(Around(c, Hn), ntex, Color.white);
            Draw(Around(c + new Vector2(0f, -Hn * 0.84f), Rf * 0.12f), glow, new Color(1f, 0.4f, 0.55f, 0.55f));
            GUI.matrix = m;
            Draw(Around(c, Rf * 0.13f), T("hub", () => HudArt.Hub()), Color.white);

            Draw(Around(c, Ro), T("glass", () => HudArt.Glass()), Color.white);

            // shift lights across the top
            const int L = 9;
            float lit = Mathf.Clamp01((needle - 0.58f) / (0.93f - 0.58f)) * L;
            bool flash = limiter && Mathf.Repeat(shiftFlash, 0.14f) < 0.07f;
            var ledOn = T("ledOn", () => HudArt.Led(true));
            var ledOff = T("ledOff", () => HudArt.Led(false));
            for (int i = 0; i < L; i++)
            {
                float a = Mathf.Lerp(-34f, 34f, i / (L - 1f)) * Mathf.Deg2Rad;
                var p = c + new Vector2(Mathf.Sin(a), -Mathf.Cos(a)) * (Ro + 20f * s);
                Color col = i < 4 ? new Color(0.2f, 1f, 0.45f) : (i < 7 ? new Color(1f, 0.8f, 0.15f) : new Color(1f, 0.15f, 0.25f));
                if (limiter) col = new Color(0.4f, 0.75f, 1f);
                bool on = limiter ? flash : i < lit;
                float r = 11f * s;
                Draw(Around(p, r), on ? ledOn : ledOff, on ? col : Color.Lerp(col, Color.white, 0.1f));
                if (on) Draw(Around(p, r * 2.8f), glow, new Color(col.r, col.g, col.b, 0.5f));
            }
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
                    if (world.Track.Open && i + 4 >= path.Length) break;     // an open run does not join back up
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
            if (world.Track.Open)
            {
                // finish flag at the far end, and the jump as a yellow dot
                var fin = P(path[path.Length - 1]);
                cv.Disc(fin.x, fin.y, 6f, Color.white);
                cv.Disc(fin.x, fin.y, 3.5f, new Color(0.9f, 0.1f, 0.15f));
                if (world.Track.HasJump)
                {
                    var jp = P(path[Mathf.Min(path.Length - 1, world.Track.SegmentAt(world.Track.JumpLipZ))]);
                    cv.Disc(jp.x, jp.y, 4f, new Color(1f, 0.82f, 0.12f));
                }
            }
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

        void OnDestroy()
        {
            if (disc != null) Destroy(disc);
            if (mapTex != null) Destroy(mapTex);
        }
    }
}
