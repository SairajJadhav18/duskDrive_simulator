using UnityEngine;

namespace DuskDrift
{
    /// <summary>
    /// The animated title screen and the settings screen, in the same chunky bevelled pixel style as the garage.
    /// Title: a synth sunset with a scrolling road. Settings: volume sliders, mouse steering, controls cheat sheet.
    /// Settings can be opened from the title or from the pause menu (OpenSettings with a callback for when it closes).
    /// Keys: W/S or arrows pick a row, A/D or arrows change it, Enter selects, Esc goes back. Mouse works everywhere.
    /// </summary>
    public class MenuScreens : MonoBehaviour
    {
        enum Mode { None, Title, Settings, About }

        public System.Action OnPlay, OnQuit, OnStory;

        /// <summary>True while the title or settings screen is showing.</summary>
        public bool Active => mode != Mode.None;
        public bool TitleShowing => mode == Mode.Title;
        /// <summary>Frame the last screen closed, so a key that closed it is not also read by the game.</summary>
        public int ClosedAt { get; private set; } = -10;

        Mode mode = Mode.None, below = Mode.None;
        System.Action onSettingsClosed;
        System.Action pending;
        int row, titleRow, activeSlider = -1;
        float openedAt;

        GUIStyle nameStyle; float nameStyleFor = -1f;
        GUIStyle logoA, logoB, tagline, btn, label, value, hint, bannerStyle, small;
        float styleFor = -1f, s = 1f;
        Texture2D disc;

        // ---------------- opening and closing ----------------

        public void ShowTitle()
        {
            mode = Mode.Title; below = Mode.None; titleRow = 0; openedAt = Time.unscaledTime;
        }

        public void HideAll()
        {
            if (mode != Mode.None) ClosedAt = Time.frameCount;
            mode = Mode.None; below = Mode.None;
        }

        public void OpenSettings(System.Action closed = null)
        {
            below = mode; mode = Mode.Settings; row = 0; onSettingsClosed = closed; openedAt = Time.unscaledTime;
        }

        bool typingName, focusName;
        string nameDraft = "";

        void StopTyping()
        {
            GameSettings.DriverName = nameDraft;
            nameDraft = GameSettings.DriverName;
            typingName = false; focusName = false;
            GUI.FocusControl(null);
        }

        void OpenAbout()
        {
            below = mode; mode = Mode.About; openedAt = Time.unscaledTime;
        }

        void CloseAbout()
        {
            mode = below; below = Mode.None;
            if (mode == Mode.None) ClosedAt = Time.frameCount;
        }

        void CloseSettings()
        {
            if (typingName) StopTyping();
            GameSettings.Apply();
            activeSlider = -1;
            mode = below;
            below = Mode.None;
            if (mode == Mode.None) ClosedAt = Time.frameCount;
            var cb = onSettingsClosed; onSettingsClosed = null;
            cb?.Invoke();
        }

        // Actions run after every Update of this frame, so a key press that picks a menu item is gone
        // before the screen it opens (the garage) starts reading input.
        void Defer(System.Action a) => pending = a;
        void LateUpdate() { if (pending != null) { var a = pending; pending = null; a(); } }

        // ---------------- keyboard / gamepad ----------------

        const int TitleRows = 5;      // play, story, settings, about, quit
        const int SettingsRows = 7;   // master, music, sfx, mouse steering, mouse sensitivity, driver name, back

        void Update()
        {
            if (mode == Mode.None || Time.unscaledTime - openedAt < 0.05f) return;
            int v = GameInput.MenuVertical(), h = GameInput.MenuHorizontal();
            if (mode == Mode.Title)
            {
                titleRow = (titleRow + v + TitleRows) % TitleRows;
                if (GameInput.ConfirmPressed()) ChooseTitle(titleRow);
                return;
            }
            if (typingName)
            {
                // Letters go to the text field; Enter or Esc finish typing, nothing else is read as a menu key.
                if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Escape)) StopTyping();
                return;
            }
            if (mode == Mode.About)
            {
                if (GameInput.BackPressed() || GameInput.ConfirmPressed()) CloseAbout();
                return;
            }
            row = (row + v + SettingsRows) % SettingsRows;
            if (GameInput.BackPressed()) { CloseSettings(); return; }
            if (h != 0) Nudge(row, h);
            if (GameInput.ConfirmPressed())
            {
                if (row == 6) CloseSettings();
                else if (row == 5) { nameDraft = GameSettings.DriverName; focusName = true; }
                else if (row == 3) GameSettings.MouseSteer = !GameSettings.MouseSteer;
            }
        }

        void ChooseTitle(int i)
        {
            titleRow = i;
            if (i == 0) Defer(() => OnPlay?.Invoke());      // the caller hides the title once the screen has faded out
            else if (i == 1) Defer(() => OnStory?.Invoke());
            else if (i == 2) OpenSettings();
            else if (i == 3) OpenAbout();
            else Defer(() => OnQuit?.Invoke());
        }

        void Nudge(int r, int dir)
        {
            switch (r)
            {
                case 0: GameSettings.Master += 0.05f * dir; break;
                case 1: GameSettings.Music += 0.05f * dir; break;
                case 2: GameSettings.Sfx += 0.05f * dir; break;
                case 3: GameSettings.MouseSteer = dir > 0; break;
                case 4: GameSettings.MouseSensitivity += 0.1f * dir; break;
            }
        }

        // ---------------- drawing ----------------

        void Styles()
        {
            float scale = Screen.height / 1080f;
            if (logoA != null && Mathf.Approximately(scale, styleFor)) return;
            styleFor = scale; s = scale;
            GUIStyle Make(int size, TextAnchor a, FontStyle f = FontStyle.Bold) => new GUIStyle(GUI.skin.label)
            {
                fontSize = Mathf.Max(8, Mathf.RoundToInt(size * s)), fontStyle = f, alignment = a, wordWrap = false, clipping = TextClipping.Overflow
            };
            logoA = Make(210, TextAnchor.MiddleCenter, FontStyle.BoldAndItalic);
            logoB = Make(210, TextAnchor.MiddleCenter, FontStyle.BoldAndItalic);
            tagline = Make(30, TextAnchor.MiddleCenter, FontStyle.Italic);
            btn = Make(46, TextAnchor.MiddleCenter, FontStyle.BoldAndItalic);
            label = Make(32, TextAnchor.MiddleLeft);
            value = Make(30, TextAnchor.MiddleRight);
            hint = Make(20, TextAnchor.MiddleCenter, FontStyle.Normal);
            small = Make(22, TextAnchor.MiddleLeft, FontStyle.Normal);
            bannerStyle = Make(64, TextAnchor.MiddleCenter, FontStyle.BoldAndItalic);
        }

        static readonly Color Cream = new Color(1f, 0.96f, 0.86f);
        static readonly Color Gold = new Color(1f, 0.84f, 0.30f);

        static void Fill(Rect r, Color c)
        {
            var old = GUI.color; GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = old;
        }

        void OnGUI()
        {
            if (mode == Mode.None) return;
            Styles();
            float W = Screen.width, H = Screen.height;
            float k = Mathf.Max(1f, Mathf.Round(4f * s));
            if (mode == Mode.Title || below == Mode.Title) { DrawScene(W, H, k); if (mode == Mode.Title) DrawTitle(W, H, k); }
            else Fill(new Rect(0, 0, W, H), new Color(0.02f, 0.01f, 0.06f, 0.78f));   // over a paused race
            if (mode == Mode.Settings)
            {
                if (below == Mode.Title) Fill(new Rect(0, 0, W, H), new Color(0.02f, 0.01f, 0.06f, 0.6f));
                DrawSettings(W, H, k);
            }
            else if (mode == Mode.About)
            {
                if (below == Mode.Title) Fill(new Rect(0, 0, W, H), new Color(0.02f, 0.01f, 0.06f, 0.6f));
                DrawAbout(W, H, k);
            }
        }

        // ---- about and credits ----

        static readonly string[][] AboutCredits =
        {
            new[] { "RALLY CARS LOW POLY 3D MODELS", "Kayque Rotondo  ·  CC0", "Every player and rival car, the garage and the intro racecar (pre-rendered to pixel sprites)" },
            new[] { "PIXEL CHARACTER BASE ANIMATIONS", "Retraissance  ·  CC0", "The base our hero in the intro is drawn after" },
        };

        /// <summary>The maker's name and story for the About page. Left empty, the "ABOUT THE MAKER" section is not drawn at all.
        /// Paragraphs are separated by a new line.</summary>
        public static string MakerName = "";
        public static string MakerStory = "";

        void DrawAbout(float W, float H, float k)
        {
            bool maker = !string.IsNullOrEmpty(MakerStory);
            float contentW = (1000f - 100f) * s;
            var wrap = new GUIStyle(small) { wordWrap = true, alignment = TextAnchor.UpperLeft };
            var storyStyle = new GUIStyle(small) { wordWrap = true, alignment = TextAnchor.UpperLeft, fontSize = Mathf.Max(8, Mathf.RoundToInt(24f * s)) };
            float storyH = maker ? storyStyle.CalcHeight(new GUIContent(MakerStory), contentW - 48f * s) + 36f * s : 0f;
            float creditBoxH = 128f * s;

            // Everything stacks from the top; the panel is as tall as the content, up to the screen
            float ph = 135f * s + 84f * s                          // banner + title lines
                     + (maker ? 50f * s + storyH + 22f * s : 0f)   // maker heading + box
                     + 50f * s + AboutCredits.Length * (creditBoxH + 12f * s) + 40f * s   // credits heading + boxes + note
                     + 130f * s;                                   // back button
            ph = Mathf.Min(ph, H - 60f * s);
            float pw = 1000f * s;
            float px = (W - pw) / 2f, py = (H - ph) / 2f;
            UiKit.Panel(new Rect(px, py, pw, ph), k);
            var banner = new Rect(px - 20f * s, py + 18f * s, pw + 40f * s, 92f * s);
            UiKit.Nine(banner, UiKit.ButtonTex(ButtonSkin.Steel), UiArt.ButtonSize, UiArt.ButtonBorder, k, Color.white);
            UiKit.Outlined(banner, "ABOUT", bannerStyle, Gold, new Color(0.25f, 0.10f, 0.05f), 3f * s);

            float rx = px + 50f * s, rw = pw - 100f * s, y = py + 130f * s;
            var centre = new GUIStyle(small) { alignment = TextAnchor.MiddleCenter };
            UiKit.Embossed(new Rect(rx, y, rw, 40f * s), "DUSK DRIFT  ·  DRIFT TO CHARGE, BOOST TO WIN", centre, Cream, k * 0.5f);
            UiKit.Embossed(new Rect(rx, y + 36f * s, rw, 32f * s), "The road, scenery, menus, sound and music are all made in code.", centre, new Color(1f, 1f, 1f, 0.8f), k * 0.5f);
            y += 84f * s;

            var head = new GUIStyle(label) { fontSize = Mathf.Max(8, Mathf.RoundToInt(28f * s)) };
            if (maker)
            {
                UiKit.Embossed(new Rect(rx, y, rw, 40f * s), string.IsNullOrEmpty(MakerName) ? "ABOUT THE MAKER" : "ABOUT THE MAKER  ·  " + MakerName.ToUpper(), head, Gold, k * 0.6f);
                y += 50f * s;
                var sbox = new Rect(rx, y, rw, storyH);
                UiKit.Inset(sbox, k);
                GUI.Label(new Rect(sbox.x + 24f * s, sbox.y + 18f * s, sbox.width - 48f * s, storyH - 24f * s), MakerStory, storyStyle);
                y += storyH + 22f * s;
            }

            UiKit.Embossed(new Rect(rx, y, rw, 40f * s), "CREDITS", head, Gold, k * 0.6f);
            y += 50f * s;
            foreach (var c in AboutCredits)
            {
                var box = new Rect(rx, y, rw, creditBoxH);
                UiKit.Inset(box, k);
                UiKit.Embossed(new Rect(box.x + 24f * s, box.y + 12f * s, box.width - 48f * s, 32f * s), c[0], small, Cream, k * 0.5f);
                UiKit.Embossed(new Rect(box.x + 24f * s, box.y + 44f * s, box.width - 48f * s, 28f * s), c[1], small, Gold, k * 0.5f);
                GUI.Label(new Rect(box.x + 24f * s, box.y + 76f * s, box.width - 48f * s, 48f * s), c[2], wrap);
                y += creditBoxH + 12f * s;
            }
            UiKit.Embossed(new Rect(rx, y, rw, 30f * s), "The full list, with links and licences, is in CREDITS.md in the project.", new GUIStyle(hint) { alignment = TextAnchor.MiddleCenter }, new Color(1f, 1f, 1f, 0.75f), k * 0.4f);

            var back = new Rect(px + (pw - 420f * s) / 2f, py + ph - 110f * s, 420f * s, 88f * s);
            if (UiKit.Button(back, "BACK", btn, ButtonSkin.Green, k, Cream, true)) CloseAbout();
            UiKit.Embossed(new Rect(px, py + ph + 8f * s, pw, 30f * s), "ENTER or ESC: back", hint, new Color(1f, 1f, 1f, 0.75f), k);
        }

        // ---- the title ----

        void DrawScene(float W, float H, float k)
        {
            float t = Time.unscaledTime;
            float hy = H * 0.56f;

            // Sky: purple to hot pink to amber, in chunky bands
            Color top = new Color(0.10f, 0.04f, 0.26f), mid = new Color(0.82f, 0.22f, 0.50f), low = new Color(1f, 0.70f, 0.38f);
            int bands = 36;
            for (int i = 0; i < bands; i++)
            {
                float f = i / (float)(bands - 1);
                Color c = f < 0.6f ? Color.Lerp(top, mid, f / 0.6f) : Color.Lerp(mid, low, (f - 0.6f) / 0.4f);
                Fill(new Rect(0, hy * i / bands, W, hy / bands + 1f), c);
            }

            // Stars, twinkling in the dark top of the sky
            for (int i = 0; i < 60; i++)
            {
                float sx = Hash(i * 7.1f) * W, sy = Hash(i * 3.7f + 1f) * hy * 0.45f;
                float tw = 0.5f + 0.5f * Mathf.Sin(t * (1.5f + Hash(i) * 2f) + i);
                Fill(new Rect(Mathf.Round(sx / k) * k, Mathf.Round(sy / k) * k, k, k), new Color(1f, 1f, 1f, 0.25f + 0.6f * tw));
            }

            // Sun with slits that slide down
            if (disc == null) disc = MakeDisc(96);
            float sr = H * 0.20f, scx = W * 0.5f, scy = hy - sr * 0.30f;
            GUI.DrawTexture(new Rect(scx - sr, scy - sr, sr * 2f, sr * 2f), disc);
            for (int i = 0; i < 7; i++)
            {
                float f = ((i + t * 0.12f) % 7f) / 7f;           // 0 top .. 1 bottom
                float y = scy + sr * (-0.1f + 1.1f * f);
                if (y > hy) continue;
                float th = Mathf.Max(k, sr * 0.03f * (0.4f + f * 2f));
                Fill(new Rect(scx - sr, y, sr * 2f, Mathf.Min(th, hy - y)), Color.Lerp(mid, low, 0.5f));
            }

            // Two layers of stepped mountains
            for (int layer = 0; layer < 2; layer++)
            {
                float step = k * (layer == 0 ? 6f : 4f), amp = H * (layer == 0 ? 0.13f : 0.075f);
                Color col = layer == 0 ? new Color(0.30f, 0.10f, 0.38f) : new Color(0.18f, 0.06f, 0.28f);
                float drift = t * (layer == 0 ? 3f : 7f);
                for (float x = 0; x < W; x += step)
                {
                    float u = (x + drift) / (H * (layer == 0 ? 0.55f : 0.35f));
                    float hgt = amp * (0.35f + 0.65f * (0.5f + 0.5f * Mathf.Sin(u * 3.1f + layer * 2f) * Mathf.Cos(u * 1.3f + 1f)));
                    hgt = Mathf.Round(hgt / k) * k;
                    Fill(new Rect(x, hy - hgt, step + 1f, hgt + 1f), col);
                }
            }

            // Ground and road, projected: each row is a slice of road at depth 1/d
            Fill(new Rect(0, hy, W, H - hy), new Color(0.10f, 0.04f, 0.18f));
            float rowH = Mathf.Max(2f, 3f * s);
            for (float y = hy; y < H; y += rowH)
            {
                float d = (y - hy + rowH * 0.5f) / (H - hy);              // 0 at the horizon, 1 at the bottom
                float z = 1f / Mathf.Max(d, 0.001f);
                bool band = Mathf.FloorToInt(z * 0.9f - t * 6f) % 2 == 0;
                float half = Mathf.Lerp(W * 0.012f, W * 0.62f, d);
                float cx = W * 0.5f + Mathf.Sin(t * 0.5f) * W * 0.05f * (1f - d);   // gentle sway
                float fog = Mathf.Clamp01(1f - d * 3.5f);
                Color grass = band ? new Color(0.20f, 0.07f, 0.30f) : new Color(0.16f, 0.05f, 0.25f);
                Fill(new Rect(0, y, W, rowH + 1f), Color.Lerp(grass, low, fog * 0.6f));
                float rumble = half * 1.14f;
                Fill(new Rect(cx - rumble, y, rumble * 2f, rowH + 1f), band ? new Color(1f, 0.25f, 0.45f) : Color.white);
                Fill(new Rect(cx - half, y, half * 2f, rowH + 1f), Color.Lerp(band ? new Color(0.20f, 0.19f, 0.27f) : new Color(0.16f, 0.15f, 0.23f), low, fog * 0.7f));
                if (band) Fill(new Rect(cx - half * 0.012f, y, half * 0.024f, rowH + 1f), new Color(1f, 0.85f, 0.3f));
                // lane lines
                if (band) { Fill(new Rect(cx - half * 0.5f, y, half * 0.012f, rowH + 1f), new Color(1f, 1f, 1f, 0.35f)); Fill(new Rect(cx + half * 0.5f, y, half * 0.012f, rowH + 1f), new Color(1f, 1f, 1f, 0.35f)); }
            }
            // vignette
            Fill(new Rect(0, 0, W, H * 0.04f), new Color(0, 0, 0, 0.25f));
            Fill(new Rect(0, H * 0.96f, W, H * 0.04f), new Color(0, 0, 0, 0.35f));
        }

        void DrawTitle(float W, float H, float k)
        {
            float t = Time.unscaledTime - openedAt;
            float slide = EaseOut(Mathf.Clamp01(t / 0.7f));
            float bob = Mathf.Sin(Time.unscaledTime * 1.8f) * 6f * s;
            var dusk = new Rect(0, H * 0.04f - (1f - slide) * H * 0.4f + bob, W, 230f * s);
            var drift = new Rect(0, dusk.y + 175f * s + Mathf.Sin(Time.unscaledTime * 1.8f + 1.2f) * 4f * s, W, 230f * s);
            UiKit.Outlined(dusk, "DUSK", logoA, Cream, new Color(0.30f, 0.07f, 0.30f), 5f * s);
            UiKit.Outlined(new Rect(drift.x + 14f * s, drift.y, drift.width, drift.height), "DRIFT", logoB, new Color(1f, 0.38f, 0.58f), new Color(0.18f, 0.04f, 0.28f), 5f * s);
            var tag = new Rect(0, drift.y + 150f * s, W, 40f * s);
            UiKit.Embossed(tag, "ARCADE CHASE RACER", tagline, Color.Lerp(Gold, Cream, 0.4f), k);

            float bw = 480f * s, bh = 64f * s, gap = 10f * s;
            float x = (W - bw) / 2f, y = H * 0.585f;
            string[] names = { "PLAY", "STORY", "SETTINGS", "ABOUT", "QUIT" };
            ButtonSkin[] skins = { ButtonSkin.Green, ButtonSkin.Pink, ButtonSkin.Steel, ButtonSkin.Steel, ButtonSkin.Orange };
            for (int i = 0; i < TitleRows; i++)
            {
                // buttons fly in one after another
                float slideI = EaseOut(Mathf.Clamp01((t - 0.25f - 0.12f * i) / 0.6f));
                var r = new Rect(x + (1f - slideI) * W * 0.5f * (i % 2 == 0 ? 1f : -1f), y + i * (bh + gap), bw, bh);
                if (r.Contains(Event.current.mousePosition) && Event.current.type == EventType.MouseMove) titleRow = i;
                if (i == titleRow)
                {
                    float p = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 6f);
                    Fill(new Rect(r.x - 8f * s, r.y - 8f * s, r.width + 16f * s, r.height + 16f * s), new Color(1f, 0.85f, 0.3f, 0.25f + 0.25f * p));
                }
                if (UiKit.Button(r, names[i], btn, skins[i], k, Cream, i == titleRow)) ChooseTitle(i);
            }
            UiKit.Embossed(new Rect(0, H - 54f * s, W, 30f * s), "W/S + ENTER or click  ·  Esc pauses in a race", hint, new Color(1f, 1f, 1f, 0.75f), k);
        }

        // ---- settings ----

        void DrawSettings(float W, float H, float k)
        {
            float pw = 900f * s, ph = 940f * s;
            float px = (W - pw) / 2f, py = (H - ph) / 2f;
            UiKit.Panel(new Rect(px, py, pw, ph), k);
            var banner = new Rect(px - 20f * s, py + 18f * s, pw + 40f * s, 92f * s);
            UiKit.Nine(banner, UiKit.ButtonTex(ButtonSkin.Steel), UiArt.ButtonSize, UiArt.ButtonBorder, k, Color.white);
            UiKit.Outlined(banner, "SETTINGS", bannerStyle, Gold, new Color(0.25f, 0.10f, 0.05f), 3f * s);

            float rx = px + 50f * s, rw = pw - 100f * s, rh = 84f * s;
            float y = py + 140f * s;
            Slider(0, "MASTER VOLUME", GameSettings.Master, v => GameSettings.Master = v, new Rect(rx, y, rw, rh), k, new Color(1f, 0.85f, 0.3f));
            Slider(1, "MUSIC", GameSettings.Music, v => GameSettings.Music = v, new Rect(rx, y + rh, rw, rh), k, new Color(0.45f, 0.85f, 1f));
            Slider(2, "EFFECTS", GameSettings.Sfx, v => GameSettings.Sfx = v, new Rect(rx, y + rh * 2f, rw, rh), k, new Color(1f, 0.45f, 0.6f));

            // mouse steering toggle
            var tr = new Rect(rx, y + rh * 3f, rw, rh);
            RowBack(3, tr);
            GUI.Label(new Rect(tr.x + 16f * s, tr.y, tr.width * 0.55f, tr.height), "MOUSE STEERING", label);
            bool on = GameSettings.MouseSteer;
            if (UiKit.Button(new Rect(tr.xMax - 190f * s, tr.y + 10f * s, 180f * s, tr.height - 20f * s), on ? "ON" : "OFF", btn, on ? ButtonSkin.Green : ButtonSkin.Steel, k, Cream))
            { row = 3; GameSettings.MouseSteer = !on; }

            float sens = (GameSettings.MouseSensitivity - GameSettings.MouseSensMin) / (GameSettings.MouseSensMax - GameSettings.MouseSensMin);
            Slider(4, "MOUSE SENSITIVITY", sens, v => GameSettings.MouseSensitivity = Mathf.Lerp(GameSettings.MouseSensMin, GameSettings.MouseSensMax, v),
                new Rect(rx, y + rh * 4f, rw, rh), k, new Color(0.7f, 1f, 0.55f), GameSettings.MouseSensitivity.ToString("0.0") + "x");

            // driver name
            var nr = new Rect(rx, y + rh * 5f, rw, rh);
            RowBack(5, nr);
            GUI.Label(new Rect(nr.x + 16f * s, nr.y, nr.width * 0.36f, nr.height), "DRIVER NAME", label);
            var field = new Rect(nr.x + nr.width * 0.40f, nr.y + 12f * s, nr.width * 0.60f, nr.height - 24f * s);
            Fill(field, typingName ? new Color(1f, 0.85f, 0.3f, 0.25f) : new Color(0f, 0f, 0f, 0.35f));
            if (!typingName) nameDraft = GameSettings.DriverName;
            if (nameStyle == null || !Mathf.Approximately(nameStyleFor, s))
            {
                nameStyleFor = s;
                nameStyle = new GUIStyle(GUI.skin.textField) { fontSize = Mathf.Max(8, Mathf.RoundToInt(32f * s)), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };
                nameStyle.normal.textColor = nameStyle.focused.textColor = nameStyle.hover.textColor = Cream;
                nameStyle.normal.background = nameStyle.focused.background = nameStyle.hover.background = null;
            }
            GUI.SetNextControlName("driverName");
            string typed = GUI.TextField(field, nameDraft, GameSettings.NameMax, nameStyle);
            if (focusName) { GUI.FocusControl("driverName"); focusName = false; }
            bool focused = GUI.GetNameOfFocusedControl() == "driverName";
            if (focused && !typingName) { typingName = true; row = 5; }
            else if (!focused && typingName && Event.current.type == EventType.Repaint) StopTyping();
            if (typingName) nameDraft = typed.ToUpperInvariant();

            // controls cheat sheet
            var box = new Rect(rx, y + rh * 6f + 10f * s, rw, 140f * s);
            UiKit.Inset(box, k);
            string[] lines =
            {
                "W S / mouse buttons: gas, brake      A D / mouse: steer",
                "Space: drift      Shift: boost      Q: shield      E: item",
                "R: restart      G: garage      Esc: pause      1 2 3 / Tab: track",
            };
            for (int i = 0; i < lines.Length; i++)
                GUI.Label(new Rect(box.x + 24f * s, box.y + (10f + i * 40f) * s, box.width - 48f * s, 40f * s), lines[i], small);

            // back + reset
            float by = py + ph - 120f * s;
            var back = new Rect(rx, by, rw * 0.62f, 88f * s);
            var reset = new Rect(back.xMax + 20f * s, by, rw - back.width - 20f * s, 88f * s);
            if (back.Contains(Event.current.mousePosition) && Event.current.type == EventType.MouseMove) row = 6;
            if (UiKit.Button(back, "BACK", btn, ButtonSkin.Green, k, Cream, row == 6)) CloseSettings();
            if (UiKit.Button(reset, "RESET", btn, ButtonSkin.Orange, k, Cream)) GameSettings.ResetToDefaults();
            UiKit.Embossed(new Rect(px, py + ph + 8f * s, pw, 30f * s), "W/S pick  ·  A/D change  ·  Enter on name to type  ·  ESC back", hint, new Color(1f, 1f, 1f, 0.75f), k);
        }

        void RowBack(int i, Rect r)
        {
            if (row == i) Fill(r, new Color(1f, 0.85f, 0.3f, 0.14f));
            if (r.Contains(Event.current.mousePosition) && Event.current.type == EventType.MouseMove) row = i;
        }

        void Slider(int i, string name, float v, System.Action<float> set, Rect r, float k, Color fill, string text = null)
        {
            RowBack(i, r);
            GUI.Label(new Rect(r.x + 16f * s, r.y, r.width * 0.36f, r.height), name, label);
            var bar = new Rect(r.x + r.width * 0.40f, r.y + r.height * 0.5f - 15f * s, r.width * 0.42f, 30f * s);
            UiKit.Bar(bar, v, fill, k);
            GUI.Label(new Rect(r.xMax - 110f * s, r.y, 100f * s, r.height), text ?? Mathf.RoundToInt(v * 100f) + "%", value);

            var e = Event.current;
            var hit = new Rect(bar.x - 10f * s, r.y, bar.width + 20f * s, r.height);
            if (e.type == EventType.MouseDown && e.button == 0 && hit.Contains(e.mousePosition)) { activeSlider = i; row = i; }
            if (activeSlider == i && (e.type == EventType.MouseDown || e.type == EventType.MouseDrag))
            { set(Mathf.Clamp01((e.mousePosition.x - bar.x) / bar.width)); e.Use(); }
            if (e.type == EventType.MouseUp && activeSlider == i) activeSlider = -1;
        }

        // ---------------- helpers ----------------

        static float Hash(float x) { float f = Mathf.Sin(x * 12.9898f) * 43758.5453f; return f - Mathf.Floor(f); }
        static float EaseOut(float t) { t = 1f - t; return 1f - t * t * t; }

        static Texture2D MakeDisc(int n)
        {
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "DuskDrift title sun" };
            var px = new Color[n * n];
            Color a = new Color(1f, 0.93f, 0.45f), b = new Color(1f, 0.30f, 0.52f);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    px[y * n + x] = d <= 1f ? Color.Lerp(b, a, (dy + 1f) * 0.5f) : Color.clear;
                }
            tex.SetPixels(px); tex.Apply();
            return tex;
        }
    }
}
