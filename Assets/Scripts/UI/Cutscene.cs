using UnityEngine;

namespace DuskDrift
{
    /// <summary>
    /// The story: an opening cutscene, short story cards between levels, and a fade used for every screen change.
    /// Everything is drawn in code on a virtual 320x180 pixel grid (no art files), in the same chunky pixel style as the rest of the game.
    ///
    /// Intro (about 42 s): a driver stranded in the Dusk Desert finds a rusted scrap car body half buried in the sand,
    /// digs it out, rebuilds it from scrap (wheels, engine, paint, lights) and drives off to enter the race.
    /// Skip with Enter, Space, Esc, Backspace or a click. Card: Enter or click (the first press finishes the typing).
    /// </summary>
    public class Cutscene : MonoBehaviour
    {
        enum Mode { None, Intro, Card, Ending }

        public const string IntroSeenKey = "DuskDrift.IntroSeen";
        const int VW = 320, VH = 180;
        const float Pro = 13.2f;         // wake-up prologue (with his first lines) before the old story starts
        const float StageCam = 340f;     // the camera for the repair montage and the ending: he is on the left, the car in the middle, the road runs off to the right
        const float VPy = 112f;          // the horizon
        const float GateK = 0.62f;        // the size of the tournament gate once he has arrived in front of it
        const float Trip = 7.4f;         // the long drive to the stadium, added to the story once he pulls away
        const float Greeting = 6.8f;     // the extra time in the arena, while the plane flies past with its welcome
        const float Hold = 9.5f;         // fireworks scene, inserted once the car is finished
        const float HoldAt = 29.9f;      // story time the story freezes at while the fireworks play
        const float DigAt = 16.7f, DigLen = 10.8f;       // he digs the car out: the story waits at DigAt while he does
        const float PullAt = 31.7f, PullLen = 3.4f;      // the car drives off the sand onto the road: the story waits again, just before the turn
        const float IntroLength = 45.5f + Trip + Greeting + Pro + Hold + DigLen + PullLen;
        const float CarX = 490f;       // world x of the car once it stands on the road, where the turn begins
        const float SpotX = CarX - 125f;  // world x of the scrap car in the sand, well clear of the road
        const float DigX = SpotX - 90f;  // where he stands to dig, and to work on the car

        Mode mode = Mode.None;
        float t, prevT, openedAt;
        System.Action onDone;
        bool ending, clicked, typedAll;
        LevelId cardLevel;

        // screen fade (used by Run)
        float fade;
        int fadePhase;                 // 0 none, 1 fading out, 2 fading in
        System.Action fadeAction;

        /// <summary>True while the intro or a story card is on screen.</summary>
        public bool Active => mode != Mode.None;
        /// <summary>True while a fade is running: ignore new menu clicks.</summary>
        public bool Busy => fadePhase != 0 || ending;

        // ---------------- public API ----------------

        /// <summary>Fades to black, runs the action while the screen is black, then fades back in.</summary>
        public void Run(System.Action a)
        {
            if (fadePhase != 0) return;
            fadeAction = a; fadePhase = 1;
        }

        public void PlayIntro(System.Action done)
        {
            mode = Mode.Intro; t = 0f; prevT = -1f; cardIdx = 0; cardU = 0f; cardRush = false; cardTick = -99; ShuffleRivals(); openedAt = Time.unscaledTime; onDone = done; ending = false; clicked = false;
            GameAudio.PlayMusic(MusicId.Menu);
        }

        public void PlayCard(LevelId level, System.Action done)
        {
            mode = Mode.Card; t = 0f; prevT = -1f; openedAt = Time.unscaledTime; onDone = done; ending = false; clicked = false;
            cardLevel = level; typedAll = false; rematch = false;
            GameAudio.PlayMusic(MusicId.Menu);
        }

        /// <summary>He has won the last race: the prize-giving in the arena. He lifts the cup and the other drivers applaud him.</summary>
        public void PlayEnding(System.Action done)
        {
            mode = Mode.Ending; t = 0f; prevT = -1f; openedAt = Time.unscaledTime; onDone = done; ending = false; clicked = false; typedAll = false;
            GameAudio.PlayMusic(MusicId.Menu);
        }

        /// <summary>He finished the last race, but not first: the final again.</summary>
        public void PlayRematch(System.Action done) { PlayCard(LevelId.Castle, done); rematch = true; }
        bool rematch;

        static string[] CardText(LevelId l)
        {
            switch (l)
            {
                case LevelId.Sand:
                    return new[] { "ROUND 2", "GOLDEN DUNES",
                        "One win, and the sand started to remember his name. The dunes are where he learned to drive: loose, hot and honest. Nobody here lets a rival slip by." };
                case LevelId.Castle:
                    return new[] { "FINAL ROUND", "THE ENDLESS CASTLE",
                        "Past the last dune, a red castle rises out of the dust. Nobody has ever found its finish line. If he wants to be the best racer in the world, it ends here." };
                default:
                    return new[] { "ROUND 1", "SUNSET BEACH",
                        "Every championship starts somewhere. The tide is out, the lights are low, and nobody on the grid has heard of him yet." };
            }
        }

        // ---------------- update ----------------

        void Update()
        {
            float dt = Time.unscaledDeltaTime;

            // fades
            if (fadePhase == 1)
            {
                fade += dt / 0.22f;
                if (fade >= 1f) { fade = 1f; var a = fadeAction; fadeAction = null; fadePhase = 2; a?.Invoke(); }
            }
            else if (fadePhase == 2)
            {
                fade -= dt / 0.28f;
                if (fade <= 0f) { fade = 0f; fadePhase = 0; }
            }

            if (mode == Mode.None) return;
            prevT = t;
            if (CardsOn) TickCards(Mathf.Min(dt, 0.05f));                     // the story waits while the rivals are introduced
            else
            {
                t += mode == Mode.Intro ? Mathf.Min(dt, 0.05f) : dt;            // one slow frame must not make the picture jump
                if (CardsOn) { t = CardsAt; cardU = 0f; }
            }

            if (mode == Mode.Intro) IntroSounds(); else if (mode == Mode.Ending) EndingSounds();

            bool back = GameInput.BackPressed(), pressed = clicked || GameInput.ConfirmPressed() || back;
            clicked = false;
            if (ending || Time.unscaledTime - openedAt < 0.5f) return;

            if (mode == Mode.Intro)
            {
                if (CardsOn && !back) { if (pressed) PressCard(); }                // a press hurries the wheel, or moves on from an open card; Escape still skips the whole intro
                else if (pressed || t > IntroLength) End();
            }
            else
            {
                if (pressed)
                {
                    if (mode == Mode.Ending && t < LiftAt + 2.2f) { }               // let him lift it first
                    else if (!typedAll) { t = mode == Mode.Ending ? Mathf.Max(t, 30f) : 100f; typedAll = true; }   // first press finishes the typing
                    else End();
                }
            }
        }

        void End()
        {
            if (ending) return;
            ending = true;
            GameAudio.Play(Sfx.Click);
            bool intro = mode == Mode.Intro;
            Run(() =>
            {
                mode = Mode.None; ending = false;
                if (intro) { PlayerPrefs.SetInt(IntroSeenKey, 1); PlayerPrefs.Save(); }
                var d = onDone; onDone = null;
                d?.Invoke();
            });
        }

        // story-time cues (shifted to real time by StoryToReal); fireworks pops are cued from the Fireworks table
        static readonly float[] sfxAt = { 20.2f, 21.2f, 22.2f, 28.4f, 8.4f };
        static readonly Sfx[] sfxId = { Sfx.Thud, Sfx.Thud, Sfx.Click, Sfx.Coin, Sfx.Item };
        void IntroSounds()
        {
            for (int i = 0; i < sfxAt.Length; i++)
            {
                float at = StoryToReal(sfxAt[i]);
                if (prevT < at && t >= at) GameAudio.Play(sfxId[i]);
            }
            float turbo = StoryToReal(PullAt) + 0.2f;
            if (prevT < turbo && t >= turbo) GameAudio.Play(Sfx.Turbo);
            float launch = StoryToReal(32f + LaunchU);
            if (prevT < launch && t >= launch) GameAudio.Play(Sfx.Turbo);
            float greet = StoryToReal(ArenaT + PlaneIn + 1.5f);
            if (prevT < greet && t >= greet) GameAudio.Play(Sfx.Coin);
            for (int i = 0; i < scoopAt.Length; i++)                         // the blade going into the sand, and the sand landing: soft and low
            {
                float dg = Pro + DigAt + scoopAt[i], inAt = dg + 0.19f * ScoopLen, land = dg + 1.18f * ScoopLen;
                if (prevT < inAt && t >= inAt) GameAudio.Play(Sfx.Thud, 0.32f, 0.8f + 0.05f * (i % 3));
                if (prevT < land && t >= land) GameAudio.Play(Sfx.Thud, 0.14f, 1.5f);
            }
            float thud = 3.0f;
            if (prevT < thud && t >= thud) GameAudio.Play(Sfx.Click);
            for (int i = 0; i < fwT.Length; i++)
            {
                float at = StoryToReal(HoldAt) + fwT[i] + 0.75f;
                if (prevT < at && t >= at) GameAudio.Play(i % 2 == 0 ? Sfx.Coin : Sfx.Item);
            }
        }

        /// <summary>Story time (the old 0..42 s timeline) to real intro time.</summary>
        static float StoryToReal(float st) => Pro + st + (st > DigAt ? DigLen : 0f) + (st > HoldAt ? Hold : 0f) + (st > PullAt ? PullLen : 0f);

        // ---------------- drawing basics ----------------

        float sc, ox, oy, styleFor = -1f;
        GUIStyle capStyle, bigStyle, subStyle, tagStyle, hintStyle;

        static Color K(int rgb, float a = 1f) => new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, a);
        static float Hs(float n) { float f = Mathf.Sin(n * 12.9898f) * 43758.5453f; return f - Mathf.Floor(f); }
        static float Smooth(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }
        static float Ease(float x) { x = Mathf.Clamp01(x); return 1f - (1f - x) * (1f - x); }
        static Color Mul(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, c.a);
        static Color A(Color c, float a) => new Color(c.r, c.g, c.b, a);

        // camera zoom about a screen point (zfx, zfy): everything drawn through Rc is scaled, text and overlays reset it to 1
        float zm = 1f, zfx, zfy;

        // Things that glide (the car as it turns and drives, and its lights and smoke) are drawn at their exact position:
        // rounding a slowly moving sprite to whole screen pixels makes its edges hop one after the other, which reads as jitter.
        bool soft; float texA = 1f;
        float rcA = 1f;                   // fades everything drawn while it is below 1

        void Rc(float x, float y, float w, float h, Color c)
        {
            c.a *= rcA;
            if (c.a <= 0.003f || w <= 0f || h <= 0f) return;
            if (zm != 1f) { x = (x - zfx) * zm + zfx; y = (y - zfy) * zm + zfy; w *= zm; h *= zm; }
            if (soft)
            {
                GUI.color = c;
                GUI.DrawTexture(new Rect(ox + x * sc, oy + y * sc, Mathf.Max(1f, w * sc), Mathf.Max(1f, h * sc)), Texture2D.whiteTexture);
                return;
            }
            float x0 = Mathf.Round(ox + x * sc), y0 = Mathf.Round(oy + y * sc);
            float x1 = Mathf.Round(ox + (x + w) * sc), y1 = Mathf.Round(oy + (y + h) * sc);
            if (x1 <= x0) x1 = x0 + 1f;
            if (y1 <= y0) y1 = y0 + 1f;
            GUI.color = c;
            GUI.DrawTexture(new Rect(x0, y0, x1 - x0, y1 - y0), Texture2D.whiteTexture);
        }

        void Disc(float cx, float cy, float r, Color c)
        {
            int ri = Mathf.CeilToInt(r);
            for (int dy = -ri; dy < ri; dy++)
            {
                float yy = dy + 0.5f;
                float hw = Mathf.Sqrt(Mathf.Max(0f, r * r - yy * yy));
                if (hw > 0.2f) Rc(Mathf.Round(cx - hw), Mathf.Round(cy) + dy, Mathf.Round(hw * 2f), 1f, c);
            }
        }

        void Styles()
        {
            if (capStyle != null && Mathf.Approximately(styleFor, sc)) return;
            styleFor = sc;
            GUIStyle Make(float size, TextAnchor a, FontStyle f) => new GUIStyle(GUI.skin.label)
            {
                fontSize = Mathf.Max(8, Mathf.RoundToInt(size * sc)), fontStyle = f, alignment = a, wordWrap = true, clipping = TextClipping.Overflow
            };
            capStyle = Make(6.4f, TextAnchor.MiddleCenter, FontStyle.BoldAndItalic);
            bigStyle = Make(17f, TextAnchor.MiddleCenter, FontStyle.BoldAndItalic);
            subStyle = Make(6.8f, TextAnchor.UpperCenter, FontStyle.Bold);
            tagStyle = Make(5.2f, TextAnchor.MiddleLeft, FontStyle.Bold);
            hintStyle = Make(5f, TextAnchor.MiddleRight, FontStyle.Normal);
            bubStyle = Make(5.3f, TextAnchor.UpperCenter, FontStyle.Bold);
            cardNum = Make(10f, TextAnchor.MiddleCenter, FontStyle.BoldAndItalic);
            cardBig = Make(23f, TextAnchor.MiddleCenter, FontStyle.BoldAndItalic);
            cardMid = Make(5.6f, TextAnchor.MiddleCenter, FontStyle.Bold);
            cardMidSmall = Make(4.3f, TextAnchor.MiddleCenter, FontStyle.Bold);
            cardStory = Make(4.75f, TextAnchor.MiddleLeft, FontStyle.Normal);
        }

        void Txt(string s, float x, float y, float w, float h, GUIStyle st, Color c, float shadow = 0.7f)
        {
            var r = new Rect(x * sc, y * sc, w * sc, h * sc);
            GUI.color = Color.white;                                       // Unity multiplies the letters by this, and it still holds the last shape's colour
            st.normal.textColor = new Color(0.04f, 0.01f, 0.08f, 0.9f);
            GUI.Label(new Rect(r.x + sc * shadow, r.y + sc * shadow, r.width, r.height), s, st);
            st.normal.textColor = c;
            GUI.Label(r, s, st);
        }

        static string Typed(string s, float age, float cps)
        {
            int n = Mathf.Clamp(Mathf.FloorToInt(age * cps), 0, s.Length);
            return s.Substring(0, n);
        }

        void OnGUI()
        {
            var e = Event.current;
            if (e.type == EventType.MouseDown && mode != Mode.None) { clicked = true; e.Use(); }
            if (e.type != EventType.Repaint) return;
            GUI.depth = -1000;
            float W = Screen.width, H = Screen.height;

            if (mode != Mode.None)
            {
                sc = Mathf.Max(1f, Mathf.Min(W / VW, H / VH));
                float px = (W - VW * sc) / 2f, py = (H - VH * sc) / 2f;
                GUI.color = Color.black;
                GUI.DrawTexture(new Rect(0, 0, W, H), Texture2D.whiteTexture);
                Styles();
                GUI.BeginClip(new Rect(px, py, VW * sc, VH * sc));
                ox = 0f; oy = 0f;
                if (mode == Mode.Intro) DrawIntro(); else if (mode == Mode.Ending) DrawEnding(); else DrawCard();
                GUI.EndClip();

                // skip hint, blinking gently
                if (t > 1.5f && !ending)
                {
                    float b = 0.55f + 0.35f * Mathf.Sin(Time.unscaledTime * 4f);
                    string h = CardsOn ? "ENTER / SPACE / CLICK: " + (cardU < UpAt(cardIdx) ? "SPEED UP" : "NEXT RIVAL") + "     ESC: SKIP" : mode == Mode.Intro ? "ENTER / SPACE / CLICK: SKIP" : ((mode == Mode.Ending ? t > LiftAt + 2.2f : typedAll || t > 4f) ? "ENTER / CLICK: CONTINUE" : "");
                    GUI.color = Color.white;
                    hintStyle.normal.textColor = new Color(1f, 1f, 1f, b);
                    GUI.Label(new Rect(W - px - 326f * sc, H - py - 14f * sc, 320f * sc, 12f * sc), h, hintStyle);
                }
            }

            if (fade > 0.002f)
            {
                GUI.color = new Color(0.02f, 0.01f, 0.05f, Mathf.Clamp01(fade));
                GUI.DrawTexture(new Rect(0, 0, W, H), Texture2D.whiteTexture);
            }
            GUI.color = Color.white;
        }

        // ---------------- palettes ----------------

        static readonly Color[] skyTop = { K(0x3d8fe0), K(0x5b3a8f), K(0x140a30) };
        static readonly Color[] skyHor = { K(0xf5e0a8), K(0xff9a5a), K(0xc2386a) };
        static readonly Color[] duneFar = { K(0xe7b56a), K(0xb5604a), K(0x4a2250) };
        static readonly Color[] duneMid = { K(0xd99a4e), K(0x9a4a42), K(0x3a1a46) };
        static readonly Color[] duneNear = { K(0xc9823a), K(0x7a3a3a), K(0x2c1238) };

        static Color Pal(Color[] a, float tod)
        {
            int i = Mathf.Clamp(Mathf.FloorToInt(tod), 0, a.Length - 2);
            return Color.Lerp(a[i], a[i + 1], Mathf.Clamp01(tod - i));
        }

        static float Tod(float t)
        {
            if (t < 19f) return Mathf.Lerp(0f, 0.35f, t / 19f);
            if (t < 30f) return Mathf.Lerp(0.35f, 1.9f, (t - 19f) / 11f);
            return 1.9f;
        }

        static float GroundYf(float wx) => 148f + 3f * Mathf.Sin(wx * 0.021f) + 1.5f * Mathf.Sin(wx * 0.07f + 2f);      // the same ground, not snapped to whole rows: things that move along it glide
        static float GroundY(float wx) => Mathf.Round(148f + 3f * Mathf.Sin(wx * 0.021f) + 1.5f * Mathf.Sin(wx * 0.07f + 2f));

        // ---------------- the desert ----------------

        static readonly Color[] mesaC = { K(0xa9a6d8), K(0xc56f9c), K(0x3a2262) };
        static readonly Color[] cliffC = { K(0xd98a4c), K(0xa8484c), K(0x3e2050) };
        static readonly Color[] cliffHi = { K(0xeaa868), K(0xd06a60), K(0x57306a) };
        static readonly Color[] cliffLo = { K(0xb06838), K(0x82383f), K(0x2c1640) };

        static int MesaTop(float wx)
        {
            int cell = Mathf.FloorToInt(wx / 170f);
            float best = 0f;
            for (int k = cell - 1; k <= cell + 1; k++)
            {
                float r1 = Hs(k * 3.7f + 1f), r2 = Hs(k * 5.9f + 2f), r3 = Hs(k * 8.3f + 3f);
                float cx = k * 170f + 40f + r1 * 90f, half = 22f + r2 * 30f, hgt = 16f + r3 * 26f;
                float dx = Mathf.Abs(wx - cx);
                float h = hgt * Mathf.Clamp01((half - dx) / 6f);
                if (dx > half * 0.62f && h > 0f) h = Mathf.Min(h, hgt * 0.55f);          // a lower ledge on the flanks
                if (h > best) best = h;
            }
            return best > 0.5f ? 100 - (int)Mathf.Round(best / 2f) * 2 : 200;
        }

        static int CliffTop(float wx)
        {
            float h = Hs(Mathf.Floor(wx / 34f) + 7f) * 14f + Hs(Mathf.Floor(wx / 95f) + 31f) * 14f;
            int t = 112 - (int)Mathf.Round(h / 4f) * 4;                                  // terraces of four rows
            if (Hs(Mathf.Floor(wx / 22f) + 91f) > 0.94f) t += 12;                         // a narrow slot between blocks
            return t;
        }

        static Color Lit(Color c, float k) => Color.Lerp(c, Color.white, k);

        // ---- the backdrop ----
        // Story shots: every parallax layer is its own texture, rebuilt only when its own whole-pixel offset (or the time of day) changes, and drawn shifted by the
        // fractional part, so the camera glides at screen resolution instead of stepping a whole low-res pixel at a time. The sand and rock grain comes from
        // tables built once. The wake-up close-up uses one hi-res bake instead (see PrologueScene), which the GPU zooms.

        const int LW = 321, LH = 180, LHZ = 112, TabW = 1024;
        class SceneLayer { public Texture2D tex; public Color32[] buf; public int off = int.MinValue; public float key = -99f; }
        SceneLayer lyMesa, lyCliff, lyFar, lyMid, lyGnd;
        Texture2D skyTex2, sunTex; Color32[] skyBuf2; float skyKey = -99f, sunKey = -99f;
        byte[] gndTab, cliffTab;                    // grain classes for the near sand (rows 140..179) and weathering streaks for the canyon wall
        static readonly Color32 Clear32 = new Color32(0, 0, 0, 0);

        SceneLayer NewLayer()
        {
            var l = new SceneLayer { buf = new Color32[LW * LH] };
            l.tex = new Texture2D(LW, LH, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            return l;
        }

        void BuildTables()
        {
            gndTab = new byte[TabW * 40];
            for (int iw = 0; iw < TabW; iw++)
                for (int r = 0; r < 40; r++)
                {
                    int y = 140 + r; byte c = 0;
                    float rp = Mathf.Sin(iw * 0.22f + y * 0.9f + Mathf.Sin(iw * 0.045f + y * 0.2f) * 2.5f);
                    if (rp > 0.9f) c = 1; else if (rp < -0.93f) c = 2;
                    float h1 = Hs(iw * 1.31f + y * 17.7f);
                    if (h1 > 0.985f) c = 3; else if (h1 < 0.012f) c = 4;
                    if ((iw / 3 + y) % 23 == 0 && Hs(iw * 0.37f + y) > 0.55f) c = 5;
                    gndTab[iw * 40 + r] = c;
                }
            cliffTab = new byte[TabW * 26];
            for (int iw = 0; iw < TabW; iw++)
                for (int r = 0; r < 26; r++) cliffTab[iw * 26 + r] = (byte)(Hs(iw * 0.5f + r * 11f) > 0.9f ? 1 : 0);
        }

        static Color32 C32(Color c) => new Color32((byte)Mathf.Clamp(Mathf.RoundToInt(c.r * 255f), 0, 255), (byte)Mathf.Clamp(Mathf.RoundToInt(c.g * 255f), 0, 255), (byte)Mathf.Clamp(Mathf.RoundToInt(c.b * 255f), 0, 255), 255);
        static int Wrap(int i) => ((i % TabW) + TabW) % TabW;

        void SkyAndSun(float tod)
        {
            float key = Mathf.Round(tod * 100f);
            if (skyTex2 == null)
            {
                skyTex2 = new Texture2D(320, LH, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
                skyBuf2 = new Color32[320 * LH];
            }
            Color top = Pal(skyTop, tod), hor = Pal(skyHor, tod);
            if (key != skyKey)
            {
                skyKey = key;
                const int Levels = 20;
                for (int y = 0; y < LH; y++)
                {
                    float f = Mathf.Clamp01(y / (LHZ - 1f)); f = f * f * (3f - 2f * f);
                    float q = f * Levels; int bq = Mathf.Min(Levels - 1, (int)q);
                    Color32 ca = C32(Color.Lerp(top, hor, bq / (float)Levels)), cb = C32(Color.Lerp(top, hor, (bq + 1) / (float)Levels));
                    float fr = q - bq;
                    int row = (LH - 1 - y) * 320;
                    for (int x = 0; x < 320; x++)
                    {
                        float th = (Bayer4[(y & 3) * 4 + (x & 3)] + 0.5f) / 16f;
                        skyBuf2[row + x] = fr > th ? cb : ca;
                    }
                }
                skyTex2.SetPixels32(skyBuf2); skyTex2.Apply();
            }
            // the sun is its own little sprite so it can glide at sub-pixel speed
            float arc = Mathf.Clamp(tod / 2.05f, -0.08f, 1f);
            float sx = 40f + tod * 110f, sy = 108f - 78f * Mathf.Sin(Mathf.PI * arc);
            float low = 1f - Mathf.Clamp01((108f - sy) / 50f);
            const int R = 30, SZ = 61;
            if (sunTex == null) sunTex = new Texture2D(SZ, SZ, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            float skey = Mathf.Round(low * 50f) + key * 1000f;
            if (skey != sunKey)
            {
                sunKey = skey;
                Color sun = Color.Lerp(K(0xfff4c0), K(0xff6a3a), Mathf.Clamp01(tod / 2f * 0.6f + low * 0.55f));
                Color core = Lit(sun, 0.4f), halo = Color.Lerp(sun, hor, 0.45f);
                float sr = 12f + low * 3f, stripes = Mathf.Clamp01((low - 0.2f) / 0.5f);
                var px = new Color32[SZ * SZ];
                for (int j = 0; j < SZ; j++)
                    for (int i = 0; i < SZ; i++)
                    {
                        float dx = i - R, dy = j - R, dd = Mathf.Sqrt(dx * dx + dy * dy);
                        Color32 c = Clear32;
                        if (dd < sr)
                        {
                            float k = (dy - 2f) / 2.4f;
                            bool cut = stripes > 0f && dy > 2f && (k - Mathf.Floor(k)) < (0.18f + 0.08f * Mathf.Floor(k)) * stripes;
                            if (!cut) c = C32((dd < sr * 0.6f && dx + dy < 0f) ? core : sun);
                        }
                        else if (dd < sr + 14f)
                        {
                            float th = (Bayer4[(j & 3) * 4 + (i & 3)] + 0.5f) / 16f;
                            if (0.55f * (1f - (dd - sr) / 14f) > th) { c = C32(halo); c.a = 153; }
                        }
                        px[(SZ - 1 - j) * SZ + i] = c;
                    }
                sunTex.SetPixels32(px); sunTex.Apply();
            }
            Tex(skyTex2, 0f, 0f, 320f, LH, new Rect(0f, 0f, 1f, 1f), 1f);
            Tex(sunTex, sx - R - 0.5f, sy - R - 0.5f, SZ, SZ, new Rect(0f, 0f, 1f, 1f), 1f);
        }

        /// <summary>Paints one layer's columns: top row per column, then everything below down to <paramref name="bottom"/> (nearer layers cover the rest).</summary>
        void FillLayer(SceneLayer L, int bottom, System.Func<int, int> topOf, System.Func<int, int, int, Color32> pix)
        {
            for (int x = 0; x < LW; x++)
            {
                int top = Mathf.Clamp(topOf(x), 0, LH);
                int lim = Mathf.Min(bottom, LH);
                for (int y = 0; y < LH; y++)
                    L.buf[(LH - 1 - y) * LW + x] = (y >= top && y < lim) ? pix(x, y, top) : Clear32;
            }
            L.tex.SetPixels32(L.buf); L.tex.Apply();
        }

        void StoryScene(float cam, float tod)
        {
            if (gndTab == null) BuildTables();
            if (lyGnd == null) { lyMesa = NewLayer(); lyCliff = NewLayer(); lyFar = NewLayer(); lyMid = NewLayer(); lyGnd = NewLayer(); }
            float tkey = Mathf.Round(tod * 100f);
            Color hor = Pal(skyHor, tod);
            SkyAndSun(tod);

            // (the clouds, stars and birds are drawn by the caller between the sky and the land)
            _storyHor = hor; _storyTod = tod; _storyKey = tkey; _storyCam = cam;
        }

        float _storyTod, _storyKey, _storyCam; Color _storyHor;

        void StoryLand()
        {
            float cam = _storyCam, tod = _storyTod, tkey = _storyKey; Color hor = _storyHor;
            Color mesa = Color.Lerp(Pal(mesaC, tod), hor, 0.35f);
            Color cliff = Color.Lerp(Pal(cliffC, tod), hor, 0.12f), cHi = Color.Lerp(Pal(cliffHi, tod), hor, 0.12f), cLo = Color.Lerp(Pal(cliffLo, tod), hor, 0.12f);
            Color dF = Pal(duneFar, tod), dM = Pal(duneMid, tod), dN = Pal(duneNear, tod);

            // --- mesas (parallax .06) ---
            {
                float f = cam * 0.06f; int off = Mathf.FloorToInt(f);
                if (off != lyMesa.off || tkey != lyMesa.key)
                {
                    lyMesa.off = off; lyMesa.key = tkey;
                    var rowC = new Color32[LH]; var rowTop = new Color32[LH]; var rowSt = new Color32[LH];
                    for (int y = 0; y < LH; y++)
                    {
                        Color c = Color.Lerp(mesa, hor, Mathf.Clamp01((y + 0.5f - 60f) / 55f) * 0.5f);
                        rowC[y] = C32(c); rowTop[y] = C32(Lit(c, 0.18f)); rowSt[y] = C32(Mul(c, 0.94f));
                    }
                    FillLayer(lyMesa, 127, x => MesaTop(x + off), (x, y, top) => y == top ? rowTop[y] : (y % 6 == 0 ? rowSt[y] : rowC[y]));
                }
                DrawLayer(lyMesa, f - off);
            }
            // --- canyon wall (.16) ---
            {
                float f = cam * 0.16f; int off = Mathf.FloorToInt(f);
                if (off != lyCliff.off || tkey != lyCliff.key)
                {
                    lyCliff.off = off; lyCliff.key = tkey;
                    Color32 cH = C32(cHi), cM = C32(cliff), cL = C32(cLo), cTop = C32(Lit(cHi, 0.28f)), cTop2 = C32(Mul(cHi, 0.97f));
                    var band = new Color32[3] { cH, cM, cL };
                    var seeds = new int[LW];
                    for (int x = 0; x < LW; x++) seeds[x] = (int)(Hs(Mathf.Floor((x + off) / 60f)) * 9f);
                    FillLayer(lyCliff, 122, x => CliffTop(x + off), (x, y, top) =>
                    {
                        int d = y - top, iw = x + off;
                        Color32 c = band[((y + seeds[x]) / 4) % 3];
                        if (d == 0) return cTop; if (d == 1) return cTop2;
                        if (cliffTab[Wrap(iw) * 26 + Mathf.Min(25, y / 7)] != 0) c = new Color32((byte)(c.r * 0.86f), (byte)(c.g * 0.86f), (byte)(c.b * 0.86f), 255);
                        if ((iw % 17) == 0 && d > 2) c = new Color32((byte)(c.r * 0.8f), (byte)(c.g * 0.8f), (byte)(c.b * 0.8f), 255);
                        return c;
                    });
                }
                DrawLayer(lyCliff, f - off);
            }
            // --- far dunes (.15) ---
            {
                float f = cam * 0.15f; int off = Mathf.FloorToInt(f);
                if (off != lyFar.off || tkey != lyFar.key)
                {
                    lyFar.off = off; lyFar.key = tkey;
                    Color32 b0 = C32(dF), b1 = C32(Lit(dF, 0.14f)), b2 = C32(Mul(dF, 0.94f));
                    FillLayer(lyFar, 136, x => (int)Mathf.Round(LHZ + 5f * Mathf.Sin((x + off) * 0.02f) + 2f * Mathf.Sin((x + off) * 0.07f + 1.7f)),
                        (x, y, top) => { int d = y - top; return d == 0 ? b1 : (d >= 6 && d < 8 ? b2 : b0); });
                }
                DrawLayer(lyFar, f - off);
            }
            // --- mid dunes (.45) ---
            {
                float f = cam * 0.45f; int off = Mathf.FloorToInt(f);
                if (off != lyMid.off || tkey != lyMid.key)
                {
                    lyMid.off = off; lyMid.key = tkey;
                    Color32 b0 = C32(dM), b1 = C32(Lit(dM, 0.16f)), b2 = C32(Mul(dM, 0.93f)), b3 = C32(Mul(dM, 0.92f));
                    FillLayer(lyMid, 152, x => (int)Mathf.Round(124f + 6f * Mathf.Sin((x + off) * 0.016f) + 3f * Mathf.Sin((x + off) * 0.05f + 1.7f)),
                        (x, y, top) => { int d = y - top; if (d == 0) return b1; if (d >= 6 && d < 8) return b2; if (d > 8 && ((x + off) + y * 3) % 31 == 0) return b3; return b0; });
                }
                DrawLayer(lyMid, f - off);
            }
            // --- the sand we walk on (1.0) ---
            {
                float f = cam; int off = Mathf.FloorToInt(f);
                if (off != lyGnd.off || tkey != lyGnd.key)
                {
                    lyGnd.off = off; lyGnd.key = tkey;
                    var rows = new Color32[40 * 6];
                    for (int r = 0; r < 40; r++)
                    {
                        float deep = 1f - Mathf.Clamp01((140 + r + 0.5f - 150f) / 50f) * 0.24f;
                        Color[] v = { dN, Lit(dN, 0.11f), Mul(dN, 0.88f), Mul(dN, 0.74f), Lit(dN, 0.24f), Mul(dN, 0.84f) };
                        for (int k = 0; k < 6; k++) rows[r * 6 + k] = C32(Mul(v[k], deep));
                    }
                    Color32 lipC = C32(Lit(dN, 0.2f));
                    FillLayer(lyGnd, LH, x => (int)GroundY(x + off), (x, y, top) =>
                    {
                        int d = y - top;
                        if (d == 0) return lipC;
                        int r = Mathf.Clamp(y - 140, 0, 39);
                        int k = gndTab[Wrap(x + off) * 40 + r];
                        if (k == 5 && d <= 6) k = 0;
                        return rows[r * 6 + k];
                    });
                }
                DrawLayer(lyGnd, f - off);
            }
        }

        void DrawLayer(SceneLayer L, float frac) => Tex(L.tex, -frac, 0f, LW, LH, new Rect(0f, 0f, 1f, 1f), 1f);

        // --- the wake-up close-up: one hi-res bake (3 texels per unit), zoomed by the GPU; built a slice per frame behind the opening black ---
        const int Hi = 3;
        Texture2D hiSky, hiLand; Color32[] hiSkyBuf, hiLandBuf; int hiCols; bool hiBaking;

        public bool ScenePrebaked => hiCols >= 320 * Hi;

        /// <summary>Builds the hi-res backdrop for the wake-up shot. Called a slice at a time during the opening black; call with a big number to finish it at once.</summary>
        public void Prebake(int cols = 320 * Hi)
        {
            const int HW = 320 * Hi, HH = 180 * Hi;
            if (hiSky == null)
            {
                hiSky = new Texture2D(HW, HH, TextureFormat.RGBA32, true) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
                hiLand = new Texture2D(HW, HH, TextureFormat.RGBA32, true) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
                hiSkyBuf = new Color32[HW * HH]; hiLandBuf = new Color32[HW * HH];
                if (gndTab == null) BuildTables();
            }
            if (hiCols >= HW) return;
            int to = Mathf.Min(HW, hiCols + cols);
            PaintHi(hiCols, to, -0.03f);
            hiCols = to;
            if (hiCols >= HW) { hiSky.SetPixels32(hiSkyBuf); hiSky.Apply(true); hiLand.SetPixels32(hiLandBuf); hiLand.Apply(true); }
        }

        void PaintHi(int xFrom, int xTo, float tod)
        {
            const int HW = 320 * Hi, HH = 180 * Hi, HZ = 112, dz = Hi;
            const float cam = -90f;
            Color top = Pal(skyTop, tod), hor = Pal(skyHor, tod);
            Color mesa = Color.Lerp(Pal(mesaC, tod), hor, 0.35f);
            Color cliff = Color.Lerp(Pal(cliffC, tod), hor, 0.12f), cHi = Color.Lerp(Pal(cliffHi, tod), hor, 0.12f), cLo = Color.Lerp(Pal(cliffLo, tod), hor, 0.12f);
            Color dF = Pal(duneFar, tod), dM = Pal(duneMid, tod), dN = Pal(duneNear, tod);
            const int Levels = 20;
            for (int x = xFrom; x < xTo; x++)
            {
                float wx = (x + 0.5f) / Hi;
                float wxM = wx + cam * 0.06f, wxC = wx + cam * 0.16f;
                int fxw = Mathf.FloorToInt((wx + cam) * dz);
                int yMesa = MesaTop(wxM), yCan = CliffTop(wxC);
                int yFar = (int)Mathf.Round(HZ + 5f * Mathf.Sin((wx + cam * 0.15f) * 0.02f) + 2f * Mathf.Sin((wx + cam * 0.15f) * 0.07f + 1.7f));
                int yMid = (int)Mathf.Round(124f + 6f * Mathf.Sin((wx + cam * 0.45f) * 0.016f) + 3f * Mathf.Sin((wx + cam * 0.45f) * 0.05f + 1.7f));
                int yGnd = (int)GroundY(Mathf.Floor(wx + cam));
                int iw = Mathf.FloorToInt(wx + cam);
                int iwC = Mathf.FloorToInt(wxC), iwM = Mathf.FloorToInt(wx + cam * 0.45f);
                float colSeed = Hs(Mathf.Floor(wxC / 60f)) * 9f;
                for (int y = 0; y < HH; y++)
                {
                    float wy = (y + 0.5f) / Hi; int iy = Mathf.FloorToInt(wy); int fyw = y;
                    float fwx = fxw / (float)dz, fwy = fyw / (float)dz;
                    Color c; bool land = true;
                    if (iy >= yGnd)
                    {
                        int d = iy - yGnd;
                        c = dN;
                        if (d == 0) c = Lit(dN, 0.2f);
                        else
                        {
                            float rp = Mathf.Sin(fwx * 0.22f + fwy * 0.9f + Mathf.Sin(fwx * 0.045f + fwy * 0.2f) * 2.5f);
                            if (rp > 0.9f) c = Lit(dN, 0.11f); else if (rp < -0.93f) c = Mul(dN, 0.88f);
                            float h1 = Hs(fxw * 1.31f + fyw * 17.7f);
                            if (h1 > 0.985f) c = Mul(dN, 0.74f); else if (h1 < 0.012f) c = Lit(dN, 0.24f);
                            float h2 = Hs(Mathf.Floor(fwx * 0.5f) * 3.7f + Mathf.Floor(fwy * 0.5f) * 11.3f);
                            if (h2 > 0.8f) c = Lit(c, 0.05f); else if (h2 < 0.15f) c = Mul(c, 0.94f);
                            if (d > 6 && (iw / 3 + iy) % 23 == 0 && Hs(fwx * 0.37f + fwy) > 0.55f) c = Mul(dN, 0.84f);
                            c = Mul(c, 1f - Mathf.Clamp01((wy - 150f) / 50f) * 0.24f);
                        }
                    }
                    else if (iy >= yMid)
                    {
                        int d = iy - yMid;
                        c = d == 0 ? Lit(dM, 0.16f) : (d >= 6 && d < 8 ? Mul(dM, 0.93f) : dM);
                        if (d > 8 && (iwM + iy * 3) % 31 == 0) c = Mul(dM, 0.92f);
                        if (Hs(fxw * 2.3f + fyw * 5.1f) > 0.97f) c = Mul(c, 0.92f);
                    }
                    else if (iy >= yFar)
                    {
                        int d = iy - yFar;
                        c = d == 0 ? Lit(dF, 0.14f) : (d >= 6 && d < 8 ? Mul(dF, 0.94f) : dF);
                    }
                    else if (iy >= yCan)
                    {
                        int d = iy - yCan;
                        int band = ((iy + (int)colSeed) / 4) % 3;
                        c = band == 0 ? cHi : (band == 1 ? cliff : cLo);
                        if (d == 0) c = Lit(cHi, 0.28f); else if (d == 1) c = Mul(cHi, 0.97f);
                        if (Hs(iwC * 0.5f + Mathf.Floor(iy / 7f) * 11f) > 0.9f) c = Mul(c, 0.86f);
                        if ((iwC % 17) == 0 && d > 2) c = Mul(c, 0.8f);
                        float h3 = Hs(Mathf.Floor(wxC * dz) * 1.7f + Mathf.Floor(wy * dz) * 13.1f);
                        if (h3 > 0.93f) c = Lit(c, 0.07f); else if (h3 < 0.07f) c = Mul(c, 0.92f);
                    }
                    else if (iy >= yMesa)
                    {
                        int d = iy - yMesa;
                        c = Color.Lerp(mesa, hor, Mathf.Clamp01((wy - 60f) / 55f) * 0.5f);
                        if (d == 0) c = Lit(c, 0.18f); else if (iy % 6 == 0) c = Mul(c, 0.94f);
                    }
                    else { c = hor; land = false; }
                    hiLandBuf[(HH - 1 - y) * HW + x] = land ? C32(c) : Clear32;

                    Color sk;
                    if (wy < HZ)
                    {
                        float f = Mathf.Clamp01(wy / (HZ - 1f)); f = f * f * (3f - 2f * f);
                        float q = f * Levels; int bq = Mathf.Min(Levels - 1, (int)q);
                        float th = (Bayer4[((y / Hi) & 3) * 4 + ((x / Hi) & 3)] + 0.5f) / 16f;
                        sk = Color.Lerp(top, hor, ((q - bq) > th ? bq + 1 : bq) / (float)Levels);
                    }
                    else sk = hor;
                    hiSkyBuf[(HH - 1 - y) * HW + x] = C32(sk);
                }
            }
        }

        static readonly int[] Bayer4 = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };

        void Desert(float cam, float tod)
        {
            const float horizon = 112f;
            float camI = cam;                                   // the camera is a float all the way: Rc/Tex snap to screen pixels, not to whole low-res pixels
            bool hi = hiScene && ScenePrebaked;
            if (hi)
            {
                hiSky.filterMode = zm < 1.6f ? FilterMode.Trilinear : FilterMode.Point; hiLand.filterMode = hiSky.filterMode;
                Wide(hiSky);
            }
            else { float zKeep = zm; zm = 1f; StoryScene(cam, tod); zm = zKeep; }

            // stars when it gets dark
            float night = Mathf.Clamp01((tod - 1.3f) / 0.5f);
            if (night > 0f)
                for (int i = 0; i < 46; i++)
                {
                    float tw = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * (1.5f + Hs(i) * 2f) + i);
                    Rc((Mathf.Round(Hs(i * 3.1f) * VW) + farX + VW) % VW, Mathf.Round(Hs(i * 7.7f + 1f) * 70f), 1, 1, new Color(1f, 1f, 1f, night * (0.3f + 0.6f * tw)));
                }

            // clouds: little cumulus puffs lit from above, shaded underneath, drifting slowly
            Color hor = Pal(skyHor, tod);
            Color cl = Color.Lerp(Color.white, K(0xff9fb0), Mathf.Clamp01(tod / 1.6f));
            cl = Mul(cl, Mathf.Lerp(1f, 0.55f, Mathf.Clamp01((tod - 1.4f) / 0.6f)));
            Color clShade = Color.Lerp(cl, Pal(skyTop, tod), 0.45f);
            for (int i = 0; i < 6 && zm < 1.3f; i++)
            {
                float cw = 24f + Hs(i * 2.9f) * 26f;
                float cx = ((Hs(i * 6.1f) * 520f + Time.unscaledTime * (1.2f + i * 0.45f) - camI * 0.04f) % 520f + 520f) % 520f - 100f + farX;
                float cy = 14f + Hs(i * 4.3f) * 46f;
                Rc(cx + cw * 0.15f, cy - 3f, cw * 0.30f, 1, A(Lit(cl, 0.2f), 0.9f));
                Rc(cx + cw * 0.10f, cy - 2f, cw * 0.55f, 1, A(cl, 0.92f));
                Rc(cx + cw * 0.05f, cy - 1f, cw * 0.80f, 1, A(cl, 0.95f));
                Rc(cx, cy, cw, 2, A(cl, 0.95f));
                Rc(cx + cw * 0.05f, cy + 2f, cw * 0.90f, 1, A(clShade, 0.9f));
                Rc(cx + cw * 0.20f, cy + 3f, cw * 0.55f, 1, A(clShade, 0.55f));
            }
            // birds, only by day
            if (tod < 1.5f && zm < 1.3f)
                for (int i = 0; i < 3; i++)
                {
                    float bx = ((Time.unscaledTime * (9f + i * 2f) + i * 97f) % 400f) - 40f, by = 30f + i * 11f + Mathf.Sin(Time.unscaledTime * 0.9f + i * 2f) * 3f;
                    bool up = Mathf.FloorToInt(Time.unscaledTime * 4f + i) % 2 == 0;
                    Color bc = Mul(K(0x2a1a3a), 1f);
                    Rc(bx, by + (up ? 0f : 1f), 2, 1, bc); Rc(bx + 2f, by + (up ? 1f : 0f), 1, 1, bc); Rc(bx + 3f, by + (up ? 0f : 1f), 2, 1, bc);
                }

            if (hold) Fireworks(holdU);                          // far away: they go up from behind the hills and burst in the sky over them

            // the land goes over sky, stars, clouds, birds and fireworks, so nothing floats in front of the canyon wall
            if (hi) Wide(hiLand);
            else { float zk = zm; zm = 1f; StoryLand(); zm = zk; }
            if (zm < 1.3f && farX == 0f) Props(camI, tod);
        }

        float farX;                       // how far the camera has swung towards the road: the sky and the far mesas slide by this much

        /// <summary>A full-screen backdrop, slid sideways by farX. Past its edge it carries on as its own mirror image, so there is no seam.</summary>
        void Wide(Texture2D tex)
        {
            Tex(tex, farX, 0f, VW, VH, new Rect(0f, 0f, 1f, 1f), 1f);
            if (farX < 0f) Tex(tex, farX + VW, 0f, VW, VH, new Rect(1f, 0f, -1f, 1f), 1f);
        }

        // ---- things standing in the sand ----

        Color Tn(int rgb, float shade) => Mul(K(rgb), shade);

        void Saguaro(float x, float gy, float h, float shade, float seed)
        {
            Color g = Tn(0x3f7a3a, shade), gd = Mul(g, 0.75f), gh = Mul(g, 1.3f);
            Rc(x - 2, gy - h, 4, h, g); Rc(x - 2, gy - h, 1, h, gh); Rc(x + 1, gy - h, 1, h, gd); Rc(x - 1, gy - h - 1, 2, 1, g);
            float la = gy - h * (0.5f + Hs(seed) * 0.2f), ra = gy - h * (0.35f + Hs(seed + 1f) * 0.2f);
            Rc(x - 7, la, 5, 3, g); Rc(x - 7, la - 6, 3, 7, g); Rc(x - 7, la - 6, 1, 7, gh); Rc(x - 7, la - 7, 3, 1, g);
            Rc(x + 2, ra, 5, 3, g); Rc(x + 5, ra - 5, 3, 6, g); Rc(x + 7, ra - 5, 1, 6, gd); Rc(x + 5, ra - 6, 3, 1, g);
            for (int i = 0; i < 5; i++) Rc(x - 3 + (i % 2) * 5f, gy - h + 3 + i * (h / 6f), 1, 1, Tn(0xe8dca8, shade));
            Rc(x - 1, gy - h - 2, 2, 1, Tn(0xff7aa8, shade));                                                     // a flower on top
        }

        void Barrel(float x, float gy, float shade, float seed)
        {
            Color g = Tn(0x4a8a3e, shade);
            Rc(x - 3, gy - 2, 7, 2, g); Rc(x - 4, gy - 5, 9, 3, g); Rc(x - 3, gy - 7, 7, 2, g); Rc(x - 2, gy - 8, 5, 1, g);
            Rc(x - 4, gy - 5, 1, 3, Mul(g, 1.3f)); Rc(x, gy - 8, 1, 7, Mul(g, 0.8f));
            for (int i = 0; i < 4; i++) Rc(x - 3 + i * 2f, gy - 7 + (i % 2) * 2f, 1, 1, Tn(0xf0e6b4, shade));
            Rc(x - 1, gy - 9, 3, 1, Tn(0xff6a9a, shade));
        }

        void PricklyPear(float x, float gy, float shade)
        {
            Color g = Tn(0x4f8a45, shade), gh = Mul(g, 1.25f);
            Rc(x - 5, gy - 4, 6, 4, g); Rc(x - 5, gy - 4, 6, 1, gh);
            Rc(x - 1, gy - 8, 6, 5, g); Rc(x - 1, gy - 8, 6, 1, gh);
            Rc(x + 3, gy - 5, 5, 4, g);
            Rc(x, gy - 9, 1, 1, Tn(0xff5a8a, shade)); Rc(x + 4, gy - 9, 1, 1, Tn(0xff5a8a, shade)); Rc(x + 7, gy - 6, 1, 1, Tn(0xffb04a, shade));
        }

        void RockPile(float x, float gy, float shade, float seed)
        {
            Color r = Tn(0x8a5a4a, shade), hi = Mul(r, 1.3f), lo = Mul(r, 0.7f);
            Rc(x - 6, gy - 3, 8, 3, r); Rc(x - 6, gy - 3, 8, 1, hi); Rc(x + 1, gy - 2, 1, 2, lo);
            Rc(x - 2, gy - 6, 6, 4, r); Rc(x - 2, gy - 6, 6, 1, hi); Rc(x + 3, gy - 5, 1, 3, lo);
            Rc(x + 3, gy - 3, 5, 3, r); Rc(x + 3, gy - 3, 5, 1, hi); Rc(x + 7, gy - 2, 1, 2, lo);
        }

        void Bones(float x, float gy, float shade)
        {
            Color b = Tn(0xe8dcc0, shade), s = Mul(b, 0.7f);
            Rc(x - 8, gy - 5, 5, 4, b); Rc(x - 8, gy - 5, 5, 1, Mul(b, 1.1f)); Rc(x - 7, gy - 4, 1, 1, s); Rc(x - 5, gy - 4, 1, 1, s); Rc(x - 7, gy - 2, 3, 1, s);   // skull
            for (int i = 0; i < 4; i++) { Rc(x - 1 + i * 3f, gy - 6 + (i % 2), 1, 5 - (i % 2), b); Rc(x - 1 + i * 3f, gy - 6 + (i % 2), 3, 1, b); }                   // ribs
            Rc(x - 2, gy - 1, 14, 1, s);
        }

        void Tyres(float x, float gy, float shade)
        {
            Color t = Tn(0x241c2c, shade), t2 = Tn(0x3a3040, shade);
            Disc(x, gy - 3, 4f, t); Disc(x, gy - 3, 1.6f, t2); Rc(x - 4, gy - 1, 8, 1, Mul(t, 0.7f));
            Disc(x + 4, gy - 6, 3.4f, t); Disc(x + 4, gy - 6, 1.4f, t2);
        }

        void OilDrum(float x, float gy, float shade)
        {
            Color r = Tn(0x9a3a2a, shade);
            Rc(x - 3, gy - 8, 7, 8, r); Rc(x - 3, gy - 8, 1, 8, Mul(r, 1.3f)); Rc(x + 3, gy - 8, 1, 8, Mul(r, 0.7f));
            Rc(x - 3, gy - 6, 7, 1, Mul(r, 0.65f)); Rc(x - 3, gy - 3, 7, 1, Mul(r, 0.65f)); Rc(x - 3, gy - 9, 7, 1, Tn(0xb0a090, shade));
            Rc(x - 1, gy - 5, 3, 1, Tn(0xe8c060, shade));
        }

        void SignPost(float x, float gy, float shade)
        {
            Color w = Tn(0x6a4a32, shade), b = Tn(0xd8b060, shade);
            Rc(x, gy - 16, 2, 16, w);
            Rc(x - 7, gy - 15, 14, 6, b); Rc(x - 7, gy - 15, 14, 1, Mul(b, 1.2f)); Rc(x - 7, gy - 10, 14, 1, Mul(b, 0.7f));
            Rc(x + 7, gy - 14, 1, 4, b); Rc(x + 8, gy - 13, 1, 2, b);                                          // arrow point
            Rc(x - 5, gy - 13, 8, 1, Tn(0x4a2a1c, shade)); Rc(x - 5, gy - 11, 5, 1, Tn(0x4a2a1c, shade));
        }

        void DeadTree(float x, float gy, float shade)
        {
            Color w = Tn(0x4a3a34, shade), wh = Mul(w, 1.3f);
            Rc(x - 1, gy - 18, 3, 18, w); Rc(x - 1, gy - 18, 1, 18, wh);
            Rc(x - 6, gy - 14, 6, 2, w); Rc(x - 6, gy - 18, 2, 5, w); Rc(x + 2, gy - 11, 6, 2, w); Rc(x + 6, gy - 16, 2, 6, w); Rc(x - 4, gy - 21, 2, 4, w);
        }

        void Scrap(float x, float gy, float shade)
        {
            Color r = Tn(0x8a4b2a, shade), d = Tn(0x5e2f1c, shade);
            Rc(x - 7, gy - 3, 14, 3, r); Rc(x - 7, gy - 3, 14, 1, Tn(0xb5651d, shade)); Rc(x - 3, gy - 7, 8, 4, r); Rc(x - 3, gy - 7, 8, 1, Tn(0xb5651d, shade));
            Rc(x - 5, gy - 2, 3, 1, d); Rc(x + 2, gy - 5, 2, 2, d);
        }

        void Bush(float x, float gy, float shade, float seed)
        {
            Color b = Tn(0x6a5a3a, shade);
            for (int i = 0; i < 9; i++) Rc(x - 5 + Hs(seed + i) * 10f, gy - 1 - Hs(seed + i * 2.3f) * 6f, 1, 2 + Hs(seed + i * 4.1f) * 3f, i % 3 == 0 ? Mul(b, 1.25f) : b);
        }

        void Props(float camI, float tod)
        {
            float shade = Mathf.Lerp(1f, 0.42f, tod / 2f);
            int k0 = Mathf.FloorToInt(camI / 52f) - 1;
            for (int k = k0; k < k0 + 8; k++)
            {
                float wx = k * 52f + Hs(k * 2.3f) * 34f;
                if (Mathf.Abs(wx - CarX) < 105f || Mathf.Abs(wx - SpotX) < 150f) continue;                                // keep the car's patch and the digging spot clear
                float x = wx - camI, gy = GroundY(wx);
                if (x < -16 || x > VW + 16) continue;
                int kind = (int)(Hs(k * 9.1f + 4f) * 11f);
                switch (kind)
                {
                    case 0: case 1: Saguaro(x, gy, 14f + Hs(k * 4.4f) * 10f, shade, k * 1.7f); break;
                    case 2: Barrel(x, gy, shade, k); break;
                    case 3: PricklyPear(x, gy, shade); break;
                    case 4: RockPile(x, gy, shade, k); break;
                    case 5: Bones(x, gy, shade); break;
                    case 6: Tyres(x, gy, shade); break;
                    case 7: if (k % 2 == 0) SignPost(x, gy, shade); else OilDrum(x, gy, shade); break;
                    case 8: DeadTree(x, gy, shade); break;
                    case 9: Scrap(x, gy, shade); break;
                    default: Bush(x, gy, shade, k * 3.1f); break;
                }
            }
            // a few small things lying close to the camera, below the ground line where the characters never stand
            int f0 = Mathf.FloorToInt(camI / 38f) - 1;
            for (int k = f0; k < f0 + 10; k++)
            {
                float wx = k * 38f + Hs(k * 6.7f) * 30f;
                float x = wx - camI;
                if (x < -10 || x > VW + 10) continue;
                float gy = GroundY(wx) + 12f + Hs(k * 3.3f) * 14f;
                int kind = (int)(Hs(k * 1.9f + 8f) * 5f);
                Color near = Pal(duneNear, tod);
                if (kind == 0) { Rc(x, gy - 2, 4, 2, Mul(near, 0.7f)); Rc(x, gy - 3, 3, 1, Lit(near, 0.18f)); }                      // a pebble
                else if (kind == 1) { Rc(x, gy - 1, 6, 1, Tn(0xe8dcc0, shade)); Rc(x - 1, gy - 2, 2, 2, Tn(0xe8dcc0, shade)); Rc(x + 5, gy - 2, 2, 2, Tn(0xe8dcc0, shade)); }   // a bone
                else if (kind == 2) { Color gr = Tn(0x6a5a3a, shade); Rc(x, gy - 4, 1, 4, gr); Rc(x + 2, gy - 5, 1, 5, gr); Rc(x + 4, gy - 3, 1, 3, gr); Rc(x - 2, gy - 3, 1, 3, gr); }      // dry grass
                else if (kind == 3) { Rc(x, gy - 3, 7, 3, Mul(near, 0.62f)); Rc(x + 1, gy - 4, 4, 1, Mul(near, 0.8f)); }                  // a flat rock
                else { Rc(x, gy - 1, 5, 1, Mul(near, 0.78f)); Rc(x + 6, gy - 1, 3, 1, Mul(near, 0.78f)); }                                // a wind scratch
            }
        }

        // ---------------- the man ----------------

        static readonly string[] Stand =
        {
            ".hhhhh..", "hhhhhhh.", "..sss...", "..sss...", ".bbbbb..", "sbbbbbs.", "s.bbb.s.", "..bbb...", "..ppp...", "..ppp...", "..p.p...", "..p.p...", ".kk.kk.."
        };
        static readonly string[] WalkA =
        {
            ".hhhhh..", "hhhhhhh.", "..sss...", "..sss...", ".bbbbb..", "sbbbbbs.", "s.bbb.s.", "..bbb...", "..ppp...", ".pp.pp..", ".p...pp.", "pp....p.", "k.....kk"
        };
        static readonly string[] WalkB =
        {
            ".hhhhh..", "hhhhhhh.", "..sss...", "..sss...", ".bbbbb..", ".sbbbs..", ".sbbbs..", "..bbb...", "..ppp...", "..ppp...", "..p.p...", "..p.p...", "..k.kk.."
        };
        static readonly string[] Point =
        {
            ".hhhhh..", "hhhhhhh.", "..sss..s", "..sss.s.", ".bbbbbs.", "sbbbbb..", "s.bbb...", "..bbb...", "..ppp...", "..ppp...", "..p.p...", "..p.p...", ".kk.kk.."
        };
        static readonly string[] Work =
        {
            ".hhhhh..", "hhhhhhh.", "..sss...", "..sss...", ".bbbbb..", ".bbbbbss", ".bbbbs..", "..bbb...", "..ppp...", "..ppp...", "..p.p...", "..p.p...", ".kk.kk.."
        };

        static readonly string[] Cheer =
        {
            "s.hhhhh.", "s.hhhhhs", "s.sss.s.", "s.sss.s.", ".bbbbb..", ".bbbbb..", "..bbb...", "..bbb...", "..ppp...", "..ppp...", "..p.p...", "..p.p...", ".kk.kk.."
        };

        /// <summary>Four-frame walk (step, pass, step, pass): much smoother than flipping between two poses.</summary>
        static string[] WalkCycle(float phase)
        {
            switch (Mathf.FloorToInt(phase * 4f) & 3)
            {
                case 0: return WalkA;
                case 2: return WalkB;
                default: return Stand;
            }
        }

        // ---- the hero sprite (recoloured CC0 "Pixel Character Base Animations" by Retraissance, baked to 26x52 cells) ----
        /// <summary>Set to false to go back to the small drawn hero.</summary>
        public static bool UseHeroSprite = true;
        const int HeroW = 64, HeroH = 128, HeroFoot = 96;    // native cell size, and the row of his soles
        const float HeroScale = 0.75f;                       // world units per sprite pixel
        Texture2D heroTex; bool heroTried;
        float heroDist; bool heroMoving; const float HeroStride = 3.4f;       // world units of travel per run-cycle frame
        const int PoseW = 96, PoseH = 80, PoseGround = 76;                    // lying / sitting / stretching cells built from the hero's pixels
        Texture2D poseTex; bool poseTried;
        Texture2D Pose()
        {
            if (!UseHeroSprite) return null;
            if (poseTried) return poseTex;
            poseTried = true;
            var ta = Resources.Load<TextAsset>("Intro/pose");
            if (ta == null) return null;
            var t2 = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!t2.LoadImage(ta.bytes)) return null;
            t2.filterMode = FilterMode.Point; t2.wrapMode = TextureWrapMode.Clamp;
            poseTex = t2;
            return poseTex;
        }

        Texture2D Hero()
        {
            if (!UseHeroSprite) return null;
            if (heroTried) return heroTex;
            heroTried = true;
            var ta = Resources.Load<TextAsset>("Intro/hero");
            if (ta == null) return null;
            var t2 = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!t2.LoadImage(ta.bytes)) return null;
            t2.filterMode = FilterMode.Point; t2.wrapMode = TextureWrapMode.Clamp;
            heroTex = t2;
            return heroTex;
        }

        // ---- the full-size hero (our own jointed drawing, Tools/Recolor/figure.py + bake_hero.py): one sheet at 1:1 for normal shots, one at 1:1 for the close-up ----
        class HeroCell { public float x, y, w, h, ox, oy; }
        class HeroSheet
        {
            public Texture2D tex; public float ppu;                          // sheet pixels per figure unit
            public readonly System.Collections.Generic.Dictionary<string, System.Collections.Generic.List<HeroCell>> sets = new System.Collections.Generic.Dictionary<string, System.Collections.Generic.List<HeroCell>>();
        }
        HeroSheet heroHd, heroClose; bool hdTried, closeTried;
        const float WalkTravel = 28.4f, RunTravel = 43.7f;                   // world units per full cycle: matches the drawn stride, so his feet don't skate
        float heroSpd;

        HeroSheet LoadHero(string name, float ppu)
        {
            var map = Resources.Load<TextAsset>("Intro/hero_map"); var ta = Resources.Load<TextAsset>("Intro/hero_" + name);
            if (map == null || ta == null) return null;
            var t2 = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!t2.LoadImage(ta.bytes, true)) return null;
            t2.wrapMode = TextureWrapMode.Clamp;
            var s = new HeroSheet { tex = t2, ppu = ppu };
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            foreach (var ln in System.Text.Encoding.ASCII.GetString(map.bytes).Split('\n'))
            {
                var f = ln.Trim().Split(' ');
                if (f.Length < 8 || f[0] != name) continue;
                if (!s.sets.TryGetValue(f[1], out var list)) s.sets[f[1]] = list = new System.Collections.Generic.List<HeroCell>();
                list.Add(new HeroCell { x = float.Parse(f[2], inv), y = float.Parse(f[3], inv), w = float.Parse(f[4], inv), h = float.Parse(f[5], inv), ox = float.Parse(f[6], inv), oy = float.Parse(f[7], inv) });
            }
            return s;
        }
        HeroSheet HeroHd() { if (!hdTried) { hdTried = true; if (UseHeroSprite) heroHd = LoadHero("hd", 4.5f); } return heroHd; }
        HeroSheet HeroClose() { if (!closeTried) { closeTried = true; if (UseHeroSprite) heroClose = LoadHero("close", 13.05f); } return heroClose; }
        /// <summary>The close-up sheet is large and only the wake-up uses it, so it is let go once he is on his feet.</summary>
        void DropClose() { if (heroClose == null) return; Destroy(heroClose.tex); heroClose = null; closeTried = false; }

        /// <summary>One frame of a set, with his soles (or the sand he lies on) at (x, y). Drawn dot for dot when the sheet matches the screen, smoothly scaled when it doesn't.</summary>
        void Cell(HeroSheet s, string set, int i, float x, float y, bool flip, float shade)
        {
            if (!s.sets.TryGetValue(set, out var list)) return;
            var c = list[(i % list.Count + list.Count) % list.Count];
            float u = HeroScale, px = u * sc * zm / s.ppu;                    // screen pixels per sheet pixel
            float wx = flip ? x - (c.ox + c.w / s.ppu) * u : x + c.ox * u, wy = y + c.oy * u;
            float X = ox + ((wx - zfx) * zm + zfx) * sc, Y = oy + ((wy - zfy) * zm + zfy) * sc;
            if (zm == 1f) { X = ox + wx * sc; Y = oy + wy * sc; }
            bool exact = Mathf.Abs(px - 1f) < 0.012f;
            s.tex.filterMode = exact ? FilterMode.Point : FilterMode.Bilinear;
            var r = exact ? new Rect(Mathf.Round(X), Mathf.Round(Y), c.w, c.h) : new Rect(X, Y, c.w * px, c.h * px);
            float tw = s.tex.width, th = s.tex.height;
            GUI.color = new Color(shade, shade, shade, texA * rcA);
            GUI.DrawTextureWithTexCoords(r, s.tex, flip ? new Rect((c.x + c.w) / tw, 1f - (c.y + c.h) / th, -c.w / tw, c.h / th) : new Rect(c.x / tw, 1f - (c.y + c.h) / th, c.w / tw, c.h / th));
        }

        void DrawHd(HeroSheet s, string[] pose, float x, float y, bool flip, float shade, float spd)
        {
            if (pose == Cheer) { Cell(s, "cheer", Mathf.FloorToInt(t * 9f + holdU * 9f), x, y - Mathf.Abs(Mathf.Sin((t + holdU) * 6f)) * 4f, flip, shade); return; }
            if (pose == Point) { Cell(s, "point", Mathf.FloorToInt(t * 2f), x, y, flip, shade); return; }
            if (heroMoving)
            {
                bool run = spd > 40f; float k = heroDist * (flip ? -1f : 1f) / (run ? RunTravel : WalkTravel);
                Cell(s, run ? "run" : "walk", Mathf.FloorToInt((k - Mathf.Floor(k)) * 12f), x, y, flip, shade); return;
            }
            if (pose == Work) { Cell(s, "work", Mathf.FloorToInt(t * 14f), x, y, flip, shade); return; }
            float b = (t + 100f) % 3.4f;                                     // he blinks now and then
            if (b < 0.12f) Cell(s, "blink", 0, x, y, flip, shade); else Cell(s, "stand", Mathf.FloorToInt((t + 100f) * 4f), x, y, flip, shade);
        }

        // frames: 0 stand, 1-2 walk steps, 3-8 run, 9 point, 10-11 work, 12-13 cheer (arms up, drawn tall)
        int HeroFrame(string[] pose, float spd)
        {
            if (pose == Cheer) return 12 + (Mathf.FloorToInt(t * 2.5f) & 1);          // arm thrown up at the fireworks, in a jump
            if (pose == Point) return 9;
            if (heroMoving && pose != Work) return 3 + (Mathf.FloorToInt(heroDist / HeroStride) % 6 + 6) % 6;     // the legs follow the ground he covers, so his feet don't skate
            if (pose == Work) return 10 + (Mathf.FloorToInt(t / 0.17f) & 1);
            if (spd > 45f) return 3 + (Mathf.FloorToInt(t * 11f) % 6);
            if (pose == WalkA) return 1;
            if (pose == WalkB) return 2;
            return 0;
        }

        /// <summary>The hero standing with his soles at (x, y). Falls back to the drawn sprite when the PNG is missing.</summary>
        void DrawMan(string[] pose, float x, float y, bool flip, float shade, float spd)
        {
            var hd = HeroHd();
            if (hd != null) { DrawHd(hd, pose, x, y, flip, shade, spd); return; }
            var tex = Hero();
            if (tex == null) { Man(pose, x, y, flip, shade); return; }
            var pc = pose == Cheer ? Pose() : null;
            if (pc != null)
            {
                // cheering: arm thrown up at the fireworks, face tipped to the sky, with a hop
                float hop = Mathf.Round(Mathf.Abs(Mathf.Sin(t * 6f)) * 4f);
                float ux = (3f * PoseW) / pc.width, uw = (float)PoseW / pc.width;
                Tex(pc, x - 48f * HeroScale, y - PoseGround * HeroScale - hop, PoseW * HeroScale, PoseH * HeroScale, flip ? new Rect(ux + uw, 0f, -uw, 1f) : new Rect(ux, 0f, uw, 1f), shade);
                return;
            }
            int f = HeroFrame(pose, spd);
            // the cheer frames are drawn tall (soles 7 rows lower): lift them so his feet land on the sand, plus a little hop
            float off = pose == Cheer ? Mathf.Round(Mathf.Abs(Mathf.Sin(t * 6f)) * 4f) + 6.75f : 0f;
            Spr(tex, f, x - HeroW * HeroScale / 2f, y - HeroFoot * HeroScale - off, flip, shade);
        }

        void Spr(Texture2D tex, int frame, float x, float y, bool flip, float shade)
        {
            float u0 = frame * (float)HeroW / tex.width, uw = (float)HeroW / tex.width;
            Tex(tex, x, y, HeroW * HeroScale, HeroH * HeroScale, flip ? new Rect(u0 + uw, 0f, -uw, 1f) : new Rect(u0, 0f, uw, 1f), shade);
        }

        /// <summary>Draws part of a texture (uv rect, v counted from the bottom) at a world rectangle, honouring the camera zoom.</summary>
        void Tex(Texture2D tex, float x, float y, float w, float h, Rect uv, float shade)
        {
            if (zm != 1f) { x = (x - zfx) * zm + zfx; y = (y - zfy) * zm + zfy; w *= zm; h *= zm; }
            float x0 = Mathf.Round(ox + x * sc), y0 = Mathf.Round(oy + y * sc);
            var r = soft ? new Rect(ox + x * sc, oy + y * sc, w * sc, h * sc)
                         : new Rect(x0, y0, Mathf.Round(ox + (x + w) * sc) - x0, Mathf.Round(oy + (y + h) * sc) - y0);
            GUI.color = new Color(shade, shade, shade, texA * rcA);
            GUI.DrawTextureWithTexCoords(r, tex, uv);
        }

        static Color ManColor(char ch)
        {
            switch (ch)
            {
                case 'h': return K(0xc9a15a);
                case 's': return K(0xe0a878);
                case 'b': return K(0x4f86b0);
                case 'p': return K(0x3b3350);
                case 'k': return K(0x241a1a);
                default: return Color.clear;
            }
        }

        /// <summary>Draws a sprite with its feet at (x, y). flip mirrors it so he can face left.</summary>
        void Man(string[] rows, float x, float y, bool flip, float shade)
        {
            float top = y - rows.Length;
            for (int r = 0; r < rows.Length; r++)
            {
                string row = rows[r];
                int c = 0;
                while (c < row.Length)
                {
                    char ch = row[c];
                    int e = c;
                    while (e < row.Length && row[e] == ch) e++;
                    if (ch != '.')
                    {
                        float x0 = flip ? x + 4f - e : x - 4f + c;
                        Rc(Mathf.Round(x0), Mathf.Round(top + r), e - c, 1, Mul(ManColor(ch), shade));
                    }
                    c = e;
                }
            }
        }

        // ---------------- particles ----------------

        /// <summary>n little bits thrown out from a point at time t0, falling back down under gravity and fading.</summary>
        void Burst(float x, float y, float t0, float dur, int n, Color c, float speed, float up, float grav, float size, float seed)
        {
            float age = t - t0;
            if (age < 0f || age > dur) return;
            float f = age / dur;
            for (int i = 0; i < n; i++)
            {
                float ang = (Hs(i * 3.7f + seed) - 0.5f) * 3.1f;
                float sp = speed * (0.4f + Hs(i * 1.9f + seed));
                float px = x + Mathf.Sin(ang) * sp * age;
                float py = y - up * Hs(i * 5.1f + seed) * age * 6f * (1f - f) + grav * age * age * 14f - Mathf.Cos(ang) * sp * age * 0.5f;
                Rc(Mathf.Round(px), Mathf.Round(py), size, size, A(c, (1f - f)));
            }
        }

        /// <summary>Soft rising puffs, for smoke and dust.</summary>
        void Puffs(float x, float y, float t0, float dur, int n, Color c, float rise, float drift, float seed)
        {
            float age = t - t0;
            if (age < 0f || age > dur) return;
            for (int i = 0; i < n; i++)
            {
                float a = age - i * (dur / (n * 2f));
                if (a < 0f) continue;
                float f = a / dur;
                if (f > 1f) continue;
                float sz = 2f + f * 5f;
                Rc(Mathf.Round(x + drift * a + (Hs(i + seed) - 0.5f) * 3f - sz / 2f), Mathf.Round(y - rise * a - sz / 2f), Mathf.Round(sz), Mathf.Round(sz), A(c, 0.5f * (1f - f)));
            }
        }

        // ---------------- the car ----------------

        // Everything below is relative to the car: local x from -32 to 32 (it faces right), local y up is negative from the body's bottom edge.
        float carX, carGy, carBy, paintX, carWorldX;

        class CarPose
        {
            public float paint = -40f;         // local x the new paint has reached
            public float wheelF, wheelR;       // 0 not there .. 1 fitted
            public float hood;                 // 0 closed .. 1 open
            public float lights;
            public float buried;               // 0 free .. 1 deep in the sand
            public float dip;                  // body squash after a wheel lands
            public float spin;                 // wheel rotation
            public bool driver;
            public float idle;                                    // 0..1: the engine is running, the body breathes on its springs
        }

        void Car(float wx, float cam, float tod, CarPose p)
        {
            carWorldX = wx;
            carX = wx - cam;                                    // parked means parked: it never moves sideways
            carGy = flatGround ? flatY : GroundYf(wx);
            float wheelsDone = Mathf.Min(p.wheelF, p.wheelR);
            carBy = carGy - 4f + 4f * (1f - wheelsDone) + p.dip;
            paintX = p.paint;
            var sprite = CarTexture();
            if (sprite != null) { CarSprite(sprite, tod, p); return; }
            Color paint = K(0xe8362a), paintDk = K(0xb02218), rust = K(0x8a4b2a), rustDk = K(0x5e2f1c), glass = K(0x1d1624);

            // shadow
            Rc(carX - 33, carGy - 1, 66, 2, new Color(0f, 0f, 0f, 0.28f));
            // wheel wells
            Rc(carX - 26, carBy - 6, 14, 6, K(0x120c14));
            Rc(carX + 12, carBy - 6, 14, 6, K(0x120c14));

            // hull
            PR(-31, -9, 62, 9, rust, paint);
            PR(-31, -2, 62, 2, rustDk, paintDk);
            PR(-31, -12, 14, 3, rust, paint);
            if (p.hood < 0.05f) PR(17, -12, 14, 3, rust, paint);
            else
            {
                // hood propped open: engine block showing, hood lifted
                Rc(carX + 18, carBy - 12, 12, 3, K(0x6b6f7a)); Rc(carX + 20, carBy - 14, 4, 2, K(0xd9602e)); Rc(carX + 26, carBy - 13, 2, 1, K(0x9aa0aa));
                Rc(carX + 17, carBy - 12 - 9 * p.hood, 14, 2, paintX > 24f ? paint : rust);
                Rc(carX + 17, carBy - 12 - 9 * p.hood, 1, 9 * p.hood, rustDk);
            }
            PR(-16, -19, 31, 7, rust, paint);
            PR(-13, -21, 25, 2, rust, paint);
            // windows: cracked and dusty until the paint reaches them, then clean glass
            Window(-14, -18, 12, 5, glass); Window(0, -18, 12, 5, glass);
            if (p.driver)
            {
                Rc(carX + 3, carBy - 19, 5, 1, K(0xc9a15a)); Rc(carX + 4, carBy - 18, 3, 3, K(0xe0a878));
            }
            // gold racing stripe, only where the paint is
            float sw = Mathf.Clamp(paintX + 31f, 0f, 62f);
            if (sw > 0f) { Rc(carX - 31, carBy - 6, sw, 1, K(0xff8a1f)); Rc(carX - 31, carBy - 5, sw, 2, K(0xffd23a)); }
            // rust patches until painted over
            DrawRust(-26, -8, 5, 3); DrawRust(-8, -7, 7, 2); DrawRust(10, -9, 4, 4); DrawRust(22, -6, 6, 3); DrawRust(-6, -17, 4, 2); DrawRust(-20, -12, 3, 2);

            // wheels
            Wheel(-19, p.wheelR, p.spin, 1);
            Wheel(19, p.wheelF, p.spin, 0);

            // lights
            if (p.lights > 0.01f)
            {
                float fl = p.lights * (0.85f + 0.15f * Mathf.Sin(Time.unscaledTime * 30f));
                Rc(carX + 29, carBy - 8, 3, 3, Color.Lerp(K(0xfff2a8), Color.white, 0.5f));
                Rc(carX - 32, carBy - 8, 2, 2, K(0xff2a3a));
                Rc(carX + 32, carBy - 9, 22 * fl, 5, new Color(1f, 0.95f, 0.6f, 0.10f));
                Rc(carX + 32, carBy - 8, 34 * fl, 3, new Color(1f, 0.95f, 0.6f, 0.12f));
                Rc(carX + 32, carBy - 7, 14 * fl, 1, new Color(1f, 1f, 0.9f, 0.25f));
            }

            // sand over the buried part
            if (p.buried > 0.01f)
            {
                Color near = Pal(duneNear, tod);
                for (int x = -44; x < 44; x += 2)
                {
                    float f = 1f - (x * x) / (44f * 44f);
                    float h = Mathf.Round(p.buried * 22f * f);
                    if (h < 1f) continue;
                    Rc(carX + x, carGy - h, 2, h + 2f, near);
                    Rc(carX + x, carGy - h, 2, 1, Color.Lerp(near, Color.white, 0.18f));
                }
            }
        }

        // ---- the baked racecar sprite (same 3D model as the garage racecar, rendered from the side) ----
        /// <summary>Set to false to go back to the old block-drawn car.</summary>
        public static bool UseCarSprite = true;
        const int CarCW = 243, CarCH = 102;           // one body cell in car.png: [finished | rusted], wheels below
        const float CarS = 0.5f;                      // world units per sprite pixel
        const float CarGroundRow = 93f;               // the row of the tyres' soles in a cell
        const float WheelFrontX = 173f, WheelRearX = 71f, WheelY = 78f;
        Texture2D carTex; bool carTried;

        Texture2D CarTexture()
        {
            if (!UseCarSprite) return null;
            if (carTried) return carTex;
            carTried = true;
            var ta = Resources.Load<TextAsset>("Intro/car");
            if (ta == null) return null;
            var t2 = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!t2.LoadImage(ta.bytes)) return null;
            t2.filterMode = FilterMode.Point; t2.wrapMode = TextureWrapMode.Clamp;
            carTex = t2;
            return carTex;
        }

        Rect CarUv(Texture2D t, float px, float py, float pw, float ph) =>
            new Rect(px / t.width, 1f - (py + ph) / t.height, pw / t.width, ph / t.height);

        void CarSprite(Texture2D tex, float tod, CarPose p)
        {
            float wheelsDone = Mathf.Min(p.wheelF, p.wheelR);
            float groundY = carGy; carGy += 3f;            // the tyres sink slightly into the sand
            float low = 5.5f * (1f - wheelsDone) + p.dip, idleY = p.idle * 0.3f * Mathf.Sin(Time.unscaledTime * 14f);
            float x0 = carX - CarCW * CarS / 2f, y0 = carGy - CarGroundRow * CarS + low;      // not rounded: body and wheels share one position, Tex snaps both to screen pixels
            float W = CarCW * CarS, H = CarCH * CarS;

            // rusted body, then the new paint wiped over it from the back to the front
            Tex(tex, x0, y0 + idleY, W, H, CarUv(tex, CarCW, 0, CarCW, CarCH), 1f);
            float f = Mathf.Clamp01((paintX + 31f) / 62f);
            if (f > 0.001f) Tex(tex, x0, y0 + idleY, W * f, H, CarUv(tex, 0, 0, CarCW * f, CarCH), 1f);

            // engine bay with the hood propped open: a dark bay over the hood, an engine inside, the hood plate hinged at the windscreen
            if (p.hood > 0.03f) DrawEngineBay(p);
            // a driver in the window
            if (p.driver && HeroHd() != null) { texA = Mathf.Clamp01((t - 30.6f) / 0.2f); Cell(HeroHd(), "driver", (t + 100f) % 3.4f < 0.12f ? 1 : 0, carX - 1.5f, carGy - 18f + low + idleY, false, Mathf.Lerp(1f, 0.55f, tod / 2f)); texA = 1f; }
            else if (p.driver) { Rc(carX - 1, carGy - 26, 5, 5, K(0xffb594)); Rc(carX - 2, carGy - 28, 7, 3, K(0xf2e44c)); }

            // wheels drop in one at a time
            // (the wheels hang off the body's own position, so they follow its sag and dip exactly; only the body idles)
            DrawWheel(tex, x0 + WheelRearX * CarS, y0 + WheelY * CarS, p.wheelR, p.spin, 1);
            DrawWheel(tex, x0 + WheelFrontX * CarS, y0 + WheelY * CarS, p.wheelF, p.spin, 0);

            // lights at the nose and the tail
            if (p.lights > 0.01f)
            {
                float fl = p.lights * (0.85f + 0.15f * Mathf.Sin(Time.unscaledTime * 30f));
                float nx = carX + 44f, ny = carGy - 15f;
                Rc(nx - 2, ny - 1, 3, 3, Color.Lerp(K(0xfff2a8), Color.white, 0.5f));
                Rc(carX - 45, carGy - 17f, 2, 2, K(0xff2a3a));
                Rc(nx + 1, ny - 3, 30 * fl, 7, new Color(1f, 0.95f, 0.6f, 0.10f));
                Rc(nx + 1, ny - 2, 48 * fl, 5, new Color(1f, 0.95f, 0.6f, 0.12f));
                Rc(nx + 1, ny - 1, 20 * fl, 2, new Color(1f, 1f, 0.9f, 0.25f));
            }

            carGy = groundY;
            // the car settles into the sand: a short flat pad of sand over the soles of the tyres, a soft shadow on it
            if (!flatGround)
            {
                Color padCol = A(Pal(duneNear, tod), padA), padLip = A(Color.Lerp(padCol, Color.white, 0.18f), padA);
                for (int x = -72; x < 72; x++)
                {
                    float ax = Mathf.Abs(x), wx = carWorldX + x;
                    float blend = Smooth((ax - 56f) / 16f);
                    float top = Mathf.Round(Mathf.Lerp(carGy - 1f, GroundY(wx), blend));
                    Rc(carX + x, top, 1, 8, padCol);
                    Rc(carX + x, top, 1, 1, padLip);
                }
                Rc(carX - 60, carGy, 120, 1, new Color(0f, 0f, 0f, 0.22f));
            }

            // sand heaped over the buried part
            if (p.buried > 0.15f)
            {
                SandPile(tod, -70f, 70f);
            }
        }

        // ---------------- digging the car out ----------------

        const float ScoopLen = 1.1f, RoadEdge = CarX - RoadHW;
        // when each scoop starts, where he stands for it (from the car), and how far the edge of the sand has been dug back afterwards
        static readonly float[] scoopAt = { 0.5f, 1.6f, 3.15f, 4.25f, 6.55f, 7.65f, 9.2f };
        static readonly float[] scoopMan = { -90f, -90f, -62f, -62f, 88f, 88f, 62f };
        static readonly float[] scoopEdge = { -66f, -50f, -34f, -10f, 62f, 42f, -12f };
        float pileL = -80f, pileR = 80f;                                                    // the two edges of the sand still heaped over the car

        static float Glide(float x) { x = Mathf.Clamp01(x); return x * x * x * (x * (x * 6f - 15f) + 10f); }
        static float Bump(float x) => Mathf.Exp(-x * x / 30f);
        static float PullMove(float u) => Glide((u - 0.3f) / (PullLen - 0.5f));

        /// <summary>How high the sand lies at x (from the middle of the car): the mound, cut back from both sides at the slope that loose sand keeps.</summary>
        float PileAt(float x)
        {
            float h = 34.2f * (1f - x * x / (68f * 68f));
            return Mathf.Max(0f, Mathf.Min(h, Mathf.Min((x - pileL) * 0.9f + 1.5f, (pileR - x) * 0.9f + 1.5f)));
        }

        void SandPile(float tod, float from, float to)
        {
            Color near = Pal(duneNear, tod), lip = Color.Lerp(near, Color.white, 0.2f), mid = Color.Lerp(near, Color.white, 0.07f), dark = Color.Lerp(near, K(0x3a1420), 0.22f);
            for (int x = -70; x < 70; x++)
            {
                if (x < from || x > to) continue;
                float h = Mathf.Round(PileAt(x + 0.5f) * 2f) / 2f;
                if (h < 1f) continue;
                Rc(carX + x, carGy - h, 1, h + 2f, Color.Lerp(near, dark, 0.35f * Mathf.Clamp01(x / 60f)));
                if (h > 5f) Rc(carX + x, carGy - h, 1, 3f, mid);
                Rc(carX + x, carGy - h, 1, 1, lip);
                for (int j = 0; j < 5; j++)                                                  // ripples and grit
                {
                    float y = 4f + j * 6.5f + 2f * Mathf.Sin(x * 0.13f + j * 1.7f);
                    if (y < h - 3f && Hs((x >> 1) * 1.4f + j * 13f) > 0.42f) Rc(carX + x, carGy - y, 1, 0.75f, (j & 1) == 0 ? dark : mid);
                }
            }
        }

        /// <summary>How far he has dug: the sand gives way as the blade lifts.</summary>
        void DigEdges()
        {
            pileL = -80f; pileR = 80f;
            for (int i = 0; i < 7; i++)
            {
                float k = Smooth(((digU - scoopAt[i]) / ScoopLen - 0.3f) / 0.32f);
                if (k <= 0f) break;
                if (i < 4) pileL = Mathf.Lerp(pileL, scoopEdge[i], k); else pileR = Mathf.Lerp(pileR, scoopEdge[i], k);
            }
        }

        /// <summary>A small heap of thrown sand.</summary>
        void Heap(float x, float gy, float w, float h, float tod, float a)
        {
            if (h < 0.5f || a <= 0f) return;
            Color near = Pal(duneNear, tod);
            for (float i = -w; i < w; i += 2f)
            {
                float f = 1f - i * i / (w * w), y = Mathf.Round(h * f * (0.9f + 0.1f * Mathf.Sin(i * 0.9f)) * 2f) / 2f;
                if (y < 0.5f) continue;
                Rc(x + i, gy - y, 2, y + 1f, A(Color.Lerp(near, K(0x3a1420), 0.06f), a)); Rc(x + i, gy - y, 2, 1, A(Color.Lerp(near, Color.white, 0.2f), a));
            }
        }

        /// <summary>What digging leaves behind: a heap on each side and the shovel standing in the sand, gone once the days of repairs begin.</summary>
        void Spoil(float cam, float tod)
        {
            int nl = 4, nr = 3; float a = 1f - Smooth((t - 19f) / 0.5f);
            if (digging) { nl = nr = 0; for (int i = 0; i < 7; i++) if (digU > scoopAt[i] + 1.18f * ScoopLen) { if (i < 4) nl++; else nr++; } }
            float L = SpotX - 132f, R = SpotX + 134f;
            Heap(L - cam, GroundYf(L) + 2f, 12f + nl * 3f, nl * 2.6f, tod, a); Heap(R - cam, GroundYf(R) + 2f, 12f + nr * 3f, nr * 2.8f, tod, a);
            if (!digging && a > 0f && HeroHd() != null) { texA = a; Cell(HeroHd(), "planted", 0, SpotX + 84f - cam, GroundYf(SpotX + 84f) + 5f, false, Mathf.Lerp(1f, 0.55f, tod / 2f)); texA = 1f; }
        }

        /// <summary>He digs the wreck out: seven scoops, first from the tail, then round at the nose. The blade goes into the sand, comes up loaded, and the sand flies over his shoulder.</summary>
        void DigScene(float cam, float tod)
        {
            float shade = Mathf.Lerp(1f, 0.55f, tod / 2f), man = -90f, ph = -1f, off = 0f; bool left = digU > 5.9f, run = false; int cur = -1;
            for (int i = 0; i < 7; i++)
            {
                if (digU < scoopAt[i]) { if (i > 0) { float a = scoopAt[i - 1] + ScoopLen, b = scoopAt[i], k = (digU - a) / Mathf.Max(0.01f, b - a); run = scoopMan[i] != scoopMan[i - 1]; man = Mathf.Lerp(scoopMan[i - 1], scoopMan[i], k * k * (3f - 2f * k)); } break; }
                man = scoopMan[i]; cur = i; ph = (digU - scoopAt[i]) / ScoopLen; run = false;
                if (ph <= 1f) break;
            }
            off = 5f * Smooth((man + 88f) / 20f) * Smooth((84f - man) / 20f);                 // he passes in front of the car
            float wx = SpotX + man, x = wx - cam, y = GroundYf(wx) + off, dir = left ? -1f : 1f;
            var hd = HeroHd(); bool scoop = ph >= 0f && ph <= 1f && !run;
            if (hd == null) DrawMan(Work, x, y, left, shade, 0f);
            else if (run) { if (cur == 3) left = false; float k = man * (left ? -1f : 1f) / RunTravel; Cell(hd, "digrun", Mathf.FloorToInt((k - Mathf.Floor(k)) * 12f), x, y, left, shade); }
            else if (digU > scoopAt[6] + ScoopLen) Cell(hd, "stand", Mathf.FloorToInt(t * 4f + digU * 4f), x, y, left, shade);
            else Cell(hd, "dig", scoop ? Mathf.Clamp((int)(ph * 20f), 0, 19) : 0, x, y, left, shade);
            if (digU > scoopAt[6] + ScoopLen && hd != null) Cell(hd, "planted", 0, SpotX + 84f - cam, GroundYf(SpotX + 84f) + 5f, false, shade);

            if (cur < 0) return;
            Color near = Pal(duneNear, tod), pale = Color.Lerp(near, Color.white, 0.25f), deep = Color.Lerp(near, K(0x3a1420), 0.25f);
            // the blade is under the sand while it pushes in: the slope is drawn again over its tip
            if (scoop && ph > 0.1f && ph < 0.46f) { if (dir > 0f) SandPile(tod, man + 24f, man + 46f); else SandPile(tod, man - 46f, man - 24f); }
            for (int q = Mathf.Max(0, cur - 1); q <= cur; q++)
            {
                float age = digU - scoopAt[q], d = q < 4 ? 1f : -1f, mx = SpotX + scoopMan[q] - cam, my = GroundYf(SpotX + scoopMan[q]) + (Mathf.Abs(scoopMan[q]) < 70f ? 5f : 0f);
                // a puff where the blade goes in, grains running down the slope
                float a1 = age - 0.17f * ScoopLen;
                if (a1 > 0f && a1 < 0.5f)
                    for (int i = 0; i < 9; i++) { float h = Hs(i * 3.1f + q * 7f), vx = (h - 0.65f) * 34f * d, vy = 16f + 26f * Hs(i * 5.3f + q); Rc(mx + d * 31f + vx * a1, my - 6f - vy * a1 + 70f * a1 * a1, 1.5f, 1.5f, A(i % 3 == 0 ? pale : near, 1f - a1 / 0.5f)); }
                // grains trickling off the loaded blade
                float a2 = age - 0.36f * ScoopLen;
                if (a2 > 0f && a2 < 0.45f)
                    for (int i = 0; i < 7; i++) { float b = a2 - i * 0.045f; if (b <= 0f || b > 0.3f) continue; Rc(mx + d * (26f + 7f * Hs(i + q * 3f)), my - 10f - 26f * (i / 7f) + 90f * b * b, 1f, 1.5f, A(pale, 1f - b / 0.3f)); }
                // the throw: a clump that spreads over his shoulder and lands on the heap
                float a3 = age - 0.69f * ScoopLen, dur = 0.49f * ScoopLen;
                if (a3 > 0f && a3 < dur + 0.05f)
                    for (int i = 0; i < 26; i++)
                    {
                        float lag = Hs(i * 2.7f + q) * 0.09f, f = Mathf.Clamp01((a3 - lag) / (dur - 0.06f)); if (f <= 0f || f >= 1f) continue;
                        float ex = (q < 4 ? SpotX - 132f : SpotX + 134f) - cam + (Hs(i * 4.9f + q) - 0.5f) * 22f, ey = GroundYf(q < 4 ? SpotX - 132f : SpotX + 134f) - 3f;
                        float sx = mx + d * (4f + 5f * Hs(i * 1.3f)), sy = my - 56f + 5f * Hs(i * 8.1f), sz = i % 4 == 0 ? 3f : (i % 2 == 0 ? 2f : 1.5f);
                        Rc(Mathf.Lerp(sx, ex, f), Mathf.Lerp(sy, ey, f) - (20f + 9f * Hs(i * 6.7f)) * 4f * f * (1f - f), sz, sz, i % 5 == 0 ? pale : (i % 5 == 1 ? deep : near));
                    }
                float a4 = age - 1.16f * ScoopLen;
                if (a4 > 0f && a4 < 0.45f)
                    for (int i = 0; i < 8; i++) { float h = Hs(i * 3.3f + q * 5f) - 0.5f; Rc((q < 4 ? SpotX - 132f : SpotX + 134f) - cam + h * (18f + 50f * a4), GroundYf(SpotX) - 3f - (10f + 14f * Hs(i + q)) * a4 + 34f * a4 * a4, 2f + 3f * a4, 1.5f + 2f * a4, A(pale, 0.7f * (1f - a4 / 0.45f))); }
            }
        }

        // ---------------- driving out of the sand onto the road ----------------

        void TyreMarks(float cam, float tod, float carWx)
        {
            if (t < PullAt) return;
            Color c = A(Color.Lerp(Pal(duneNear, tod), K(0x140a18), 0.4f), 0.85f);
            for (float wx = SpotX - 40f; wx < Mathf.Min(carWx - 24f, RoadEdge - 2f); wx += 2f)
            {
                float y = GroundYf(wx) + 1.5f;
                Rc(wx - cam, y, 2f, 1f, c); if ((int)(wx / 2f) % 2 == 0) Rc(wx - cam, y + 1.5f, 2f, 0.75f, c);
            }
        }

        /// <summary>Sand thrown back off the tyres while they are on it, and the dust that hangs behind the car.</summary>
        void PullSand(float cam, float tod)
        {
            Color near = Pal(duneNear, tod), pale = Color.Lerp(near, K(0xffc890), 0.35f);
            for (int i = 0; i < 150; i++)
            {
                float b = 0.3f + i * 0.019f, age = pullU - b, h = Hs(i * 3.7f), h2 = Hs(i * 7.9f);
                if (age <= 0f || age > 0.75f) continue;
                float at = Mathf.Lerp(SpotX, CarX, PullMove(b)) + (i % 3 == 0 ? 26f : -38f);
                if (at > RoadEdge + 26f) continue;                                          // the last of it falls off as the tyres reach the road
                float v = Mathf.Clamp01((PullMove(b + 0.02f) - PullMove(b)) * 90f), on = at < RoadEdge ? 1f : 0.45f;
                float gy = GroundYf(at) + 2f, y = gy - (22f + 46f * h) * v * on * age + 95f * age * age;
                if (y > gy + 2f) continue;
                Rc(at - cam - (14f + 52f * h2) * v * age, y, h > 0.75f ? 2.5f : 1.5f, h > 0.75f ? 2f : 1.5f, A(i % 4 == 0 ? pale : near, 1f - age / 0.75f));
            }
            for (int i = 0; i < 22; i++)
            {
                float b = 0.35f + i * 0.1f, age = pullU - b; if (age <= 0f || age > 1.1f) continue;
                float at = Mathf.Lerp(SpotX, CarX, PullMove(b)) - 42f; if (at > RoadEdge) continue;
                float f = age / 1.1f, sz = 4f + 13f * f;
                Rc(at - cam - 9f * age - sz / 2f, GroundYf(at) - 9f * age - sz * 0.6f, sz, sz * 0.7f, A(pale, 0.2f * (1f - f)));
            }
        }

        /// <summary>The first puffs from the exhaust: they stay where the car stood when it drives away.</summary>
        void PullPuffs(float tod, float cam)
        {
            float keep = t; t += pullU;
            Puffs(SpotX - 62f - cam, GroundY(SpotX) - 6f, 31.0f, 1.4f, 7, K(0xcccccc), 6f, -3f, 8f);
            t = keep;
        }

        void DrawEngineBay(CarPose p)
        {
            float h = Mathf.Clamp01(p.hood);
            // bay: the hood area (cell x 148..204, y 24..44) in car units, dark, with a chamfered nose end
            Color bay = K(0x1a1218), steel = K(0x59606e), steelHi = K(0x8a92a2), cyl = K(0x3c414c);
            Rc(carX + 13, carGy - 29, 24, 10, bay); Rc(carX + 37, carGy - 28, 3, 8, bay); Rc(carX + 40, carGy - 26, 2, 5, bay);
            Rc(carX + 16, carGy - 27, 20, 6, steel);                                   // engine block
            Rc(carX + 16, carGy - 27, 20, 1, steelHi);
            Rc(carX + 18, carGy - 28, 4, 2, cyl); Rc(carX + 24, carGy - 28, 4, 2, cyl); Rc(carX + 30, carGy - 28, 4, 2, cyl);   // cylinder heads
            Rc(carX + 19, carGy - 30, 8, 3, K(0xd9602e)); Rc(carX + 19, carGy - 30, 8, 1, K(0xff9a5a));                        // air intake
            Rc(carX + 14, carGy - 21, 24, 1, K(0x9aa0aa));                              // pipe along the front of the bay
            Rc(carX + 38, carGy - 26, 3, 4, K(0x3a5a8a)); Rc(carX + 38, carGy - 27, 1, 1, K(0xff3b3b));                       // battery
            // the hood plate, hinged at the windscreen end and propped up
            float a = h * 1.0f, ca = Mathf.Cos(a), sa = Mathf.Sin(a);
            Color plate = paintX > 24f ? K(0xe8362a) : K(0x8a4b2a), under = paintX > 24f ? K(0xb02218) : K(0x5e2f1c);
            for (int s = 0; s < 26; s++)
            {
                float px = 13f + s * ca, py = -29f - s * sa;
                Rc(Mathf.Round(carX + px), Mathf.Round(carGy + py), 3, 3, plate);
                Rc(Mathf.Round(carX + px), Mathf.Round(carGy + py + 3f), 3, 1, under);
                if (s % 5 == 0) Rc(Mathf.Round(carX + px), Mathf.Round(carGy + py), 3, 1, Color.Lerp(plate, Color.white, 0.3f));
            }
            // the prop rod from the bay to the plate
            float rx = 13f + 20f * ca, ry = -29f - 20f * sa;
            for (int s = 0; s < 8; s++) Rc(Mathf.Round(carX + 38f + (rx - 38f) * s / 8f), Mathf.Round(carGy - 21f + (ry + 21f) * s / 8f), 1, 1, K(0xaab0bc));
        }

        Texture2D wheelTex; bool wheelTried;
        void DrawWheel(Texture2D tex, float cx, float cy, float u, float spin, int id)
        {
            if (u <= 0.001f) return;
            float drop = -Mathf.Pow(1f - Mathf.Clamp01(u), 2f) * 40f;
            if (spin > 0.001f && !wheelTried) { wheelTried = true; wheelTex = LoadArt("Intro/wheels", FilterMode.Point); }
            if (spin > 0.001f && wheelTex != null)                                         // rolling: spin counts whole turns
            {
                int f = Mathf.FloorToInt((spin - Mathf.Floor(spin)) * 16f + 0.02f) & 15;
                Tex(wheelTex, cx - 8f, cy - 8f + drop, 16f, 16f, new Rect(f / 16f, id == 0 ? 0.5f : 0f, 1f / 16f, 0.5f), 1f);
                return;
            }
            int cell = (Mathf.FloorToInt(spin * 1.5f + id) & 1) * 32;
            Tex(tex, cx - 8f, cy - 8f + drop, 16f, 16f, CarUv(tex, cell, CarCH, 32, 32), 1f);
        }

        void PR(float x, float y, float w, float h, Color rust, Color paint)
        {
            float a = Mathf.Clamp(paintX, x, x + w);
            if (a > x) Rc(carX + x, carBy + y, a - x, h, paint);
            if (a < x + w) Rc(carX + a, carBy + y, x + w - a, h, rust);
            // a bright top edge on the painted part
            if (a > x && h <= 3f) Rc(carX + x, carBy + y, a - x, 1, Color.Lerp(paint, Color.white, 0.35f));
        }

        void Window(float x, float y, float w, float h, Color broken)
        {
            bool clean = paintX > x + w * 0.5f;
            Rc(carX + x, carBy + y, w, h, clean ? K(0x7fd7ff) : broken);
            if (clean) { Rc(carX + x + 1, carBy + y + 1, 3, 1, Color.white); Rc(carX + x, carBy + y + h - 1, w, 1, K(0x4aa8d6)); }
            else { Rc(carX + x + 2, carBy + y, 1, h, K(0x4a4252)); Rc(carX + x + 3, carBy + y + 2, 4, 1, K(0x4a4252)); }
        }

        void DrawRust(float x, float y, float w, float h)
        {
            if (paintX > x + w) return;
            float x0 = Mathf.Max(x, paintX);
            Rc(carX + x0, carBy + y, x + w - x0, h, K(0x3a2118));
            Rc(carX + x0, carBy + y, Mathf.Max(0f, x + w - x0 - 1), 1, K(0xb5651d));
        }

        void Wheel(float lx, float u, float spin, int id)
        {
            if (u <= 0.001f) return;
            float drop = -Mathf.Pow(1f - Mathf.Clamp01(u), 2f) * 36f;
            float cx = carX + lx, cy = carGy - 5f + drop;
            Disc(cx, cy, 5f, K(0x16121a));
            Disc(cx, cy, 2.6f, K(0xaab0bc));
            Disc(cx, cy, 1.2f, K(0x555a66));
            // two spokes that turn
            bool a = Mathf.FloorToInt(spin * 1.5f + id) % 2 == 0;
            if (a) { Rc(cx - 3, cy, 6, 1, K(0x555a66)); } else { Rc(cx, cy - 3, 1, 6, K(0x555a66)); }
            Rc(cx - 4, cy - 4, 2, 1, K(0x3a3442));
        }

        // ---------------- the intro ----------------

        // ---------------- his words: comic speech bubbles ----------------

        struct SayLine { public float t, life; public string s; public char emote; public SayLine(float t, float life, string s, char e) { this.t = t; this.life = life; this.s = s; emote = e; } }

        // wake-up (real intro time)
        static readonly SayLine[] wakeLines =
        {
            new SayLine(3.1f, 3.7f, "Huh! Where am I? I was sleeping in my cozy bed, getting ready for college.", '?'),
            new SayLine(6.9f, 3.4f, "What place is this, and why am I in the middle of a scorching desert?", '?'),
            new SayLine(10.4f, 2.5f, "Where is my family?", 'd'),
        };
        // story time
        static readonly SayLine[] storyLines =
        {
            new SayLine(8.0f, 3.6f, "What is that? A big mound... wait, something is sticking out!", '!'),
            new SayLine(16.9f, 4.4f, "Oh wait a minute... this is a car! Maybe I can put my mechanical skills to the test.", '*'),
            new SayLine(20.9f, 1.6f, "Huss!", 'd'),
            new SayLine(23.0f, 1.6f, "Huss!", 'd'),
            new SayLine(25.2f, 1.6f, "Huss!", 'd'),
            new SayLine(26.9f, 1.6f, "This should work.", '*'),
            new SayLine(28.7f, 1.15f, "Awesome! It fired up!", '!'),
        };
        // the fireworks hold (seconds into the hold)
        static readonly SayLine[] holdLines =
        {
            new SayLine(0.5f, 3.0f, "What's that in the distance?", '?'),
            new SayLine(3.7f, 3.0f, "That could be my way out!", '!'),
        };

        GUIStyle bubStyle;
        int sayId = -1, sayChars;

        static readonly string[] glyphQ = { ".###.", "#...#", "....#", "...#.", "..#..", ".....", "..#.." };
        static readonly string[] glyphX = { "..#..", "..#..", "..#..", "..#..", "..#..", ".....", "..#.." };
        static readonly string[] glyphD = { "..#..", "..#..", ".###.", "#####", "#####", ".###." };
        static readonly string[] glyphS = { "..#..", ".###.", "#####", ".###.", "..#.." };

        void Glyph(string[] g, float x, float y, Color c)
        {
            Color ink = new Color(0.1f, 0.07f, 0.16f, c.a);
            for (int r = 0; r < g.Length; r++)
                for (int k = 0; k < g[r].Length; k++)
                    if (g[r][k] == '#')
                    {
                        Rc(x + k + 1f, y + r + 1f, 1, 1, ink); Rc(x + k - 1f, y + r, 1, 1, ink); Rc(x + k, y + r - 1f, 1, 1, ink); Rc(x + k + 1f, y + r - 1f, 1, 1, ink);
                    }
            for (int r = 0; r < g.Length; r++)
                for (int k = 0; k < g[r].Length; k++)
                    if (g[r][k] == '#') Rc(x + k, y + r, 1, 1, c);
        }

        /// <summary>A speech bubble above (ax, ay) in screen units: it types out with a talking blip per couple of letters, and a small comic mark shows how he feels.</summary>
        void Say(int id, string text, float age, float life, float ax, float ay, char emote)
        {
            if (age < 0f || age > life) return;
            float a = Mathf.Clamp01(age / 0.12f) * Mathf.Clamp01((life - age) / 0.25f);
            if (a <= 0.01f || bubStyle == null) return;
            int n = Mathf.Clamp(Mathf.FloorToInt(age * 26f), 0, text.Length);
            if (id != sayId) { sayId = id; sayChars = 0; }
            if (n > sayChars)
            {
                if (text[n - 1] != ' ' && (n & 1) == 0) GameAudio.Play(Sfx.Click, 0.22f, 1.55f + Hs(n * 1.7f) * 0.5f);
                sayChars = n;
            }
            float w = Mathf.Clamp(text.Length * 3.15f + 12f, 36f, 132f);
            int lines = w < 132f ? 1 : Mathf.CeilToInt(text.Length * 3.4f / (w - 12f));      // a bubble that isn't at full width was made to fit its one line
            float h = lines * 7.4f + 7f;
            float bx = Mathf.Clamp(ax - w / 2f, 4f, VW - 4f - w);
            float by = Mathf.Max(15f, ay - h - 8f);
            Color ink = new Color(0.1f, 0.07f, 0.16f, a), paper = new Color(1f, 0.98f, 0.92f, a);
            Rc(bx, by + 2f, w, h - 4f, ink); Rc(bx + 2f, by, w - 4f, h, ink); Rc(bx + 1f, by + 1f, w - 2f, h - 2f, ink);
            Rc(bx + 1f, by + 3f, w - 2f, h - 6f, paper); Rc(bx + 3f, by + 1f, w - 6f, h - 2f, paper); Rc(bx + 2f, by + 2f, w - 4f, h - 4f, paper);
            // the tail points at his head
            float tx = Mathf.Clamp(ax, bx + 9f, bx + w - 9f);
            for (int k = 0; k < 6; k++)
            {
                float lean = (ax - tx) * (k / 6f) * 0.6f;
                Rc(tx - 4f + k * 0.5f + lean, by + h - 2f + k, 8f - k * 1.3f, 1, ink);
                if (k < 5) Rc(tx - 3f + k * 0.5f + lean, by + h - 2f + k, 6f - k * 1.3f, 1, paper);
            }
            bubStyle.normal.textColor = new Color(0.1f, 0.07f, 0.16f, a);
            GUI.color = Color.white;
            GUI.Label(new Rect((bx + 5f) * sc, (by + 3.2f) * sc, (w - 10f) * sc, (h - 4f) * sc), text.Substring(0, n), bubStyle);
            // comic mark above the bubble's corner
            float pop = 1f + 0.12f * Mathf.Sin(age * 14f);
            string[] g = emote == '?' ? glyphQ : (emote == '!' ? glyphX : (emote == 'd' ? glyphD : glyphS));
            Color mc = emote == '?' ? new Color(1f, 0.85f, 0.3f, a) : (emote == '!' ? new Color(1f, 0.35f, 0.4f, a) : (emote == 'd' ? new Color(0.5f, 0.85f, 1f, a) : new Color(1f, 0.9f, 0.4f, a)));
            Glyph(g, bx + w - 10f, by - 8f - (pop - 1f) * 20f, mc);
        }

        // ---------------- intro wrapper: wake-up, story, fireworks ----------------

        bool hold, hiScene; float holdU, camPan, lastManX, bakeDoneU = -1f;

        // firework launch times (seconds into the hold), screen x, burst height, colour
        static readonly float[] fwT = { 0.5f, 0.9f, 1.4f, 1.8f, 2.3f, 2.7f, 3.2f, 3.6f, 4.1f, 4.5f, 5.0f, 5.4f, 5.9f, 6.3f, 6.8f, 7.2f, 7.6f };
        static readonly float[] fwX = { 80f, 215f, 140f, 265f, 45f, 175f, 105f, 240f, 155f, 60f, 205f, 120f, 275f, 30f, 190f, 90f, 160f };
        static readonly float[] fwY = { 52f, 46f, 66f, 54f, 62f, 40f, 50f, 64f, 44f, 58f, 48f, 68f, 42f, 70f, 56f, 46f, 52f };
        static readonly int[] fwC = { 0xff3d7a, 0xffd23a, 0x3fd0ff, 0xb070ff, 0xff8a2a, 0x4dff9a, 0xff3d7a, 0xffd23a, 0x3fd0ff, 0xff8a2a, 0xb070ff, 0x4dff9a, 0xff3d7a, 0xffd23a, 0x3fd0ff, 0xff8a2a, 0xffffff };
        static readonly int[] fwC2 = { 0xffd23a, 0xff3d7a, 0xffffff, 0x3fd0ff, 0xffe27a, 0xffffff, 0x3fd0ff, 0xff8a2a, 0xffffff, 0xffd23a, 0x4dff9a, 0xffffff, 0xffd23a, 0xff3d7a, 0xb070ff, 0xffffff, 0xffd23a };

        /// <summary>A scene of its own inside the story: the story's clock stands at 'at' for 'len' seconds while the scene's clock u runs.</summary>
        static void Wait(ref float st, float at, float len, ref bool on, ref float u)
        {
            if (st >= at + len) st -= len;
            else if (st >= at) { on = true; u = st - at; st = at; }
        }
        bool digging, pulling; float digU, pullU, camShift, padA = 1f;

        void DrawIntro()
        {
            float real = t;
            hold = false; holdU = 0f; camPan = 0f; zm = 1f;
            if (real < Pro) { DrawWake(real); return; }
            DropClose();
            cardsNow = CardsOn;                                        // asked now: below, t is the story's own clock
            float st = real - Pro;
            digging = pulling = false; digU = pullU = 0f;
            Wait(ref st, DigAt, DigLen, ref digging, ref digU);
            if (!digging) Wait(ref st, HoldAt, Hold, ref hold, ref holdU);
            if (!digging && !hold) Wait(ref st, PullAt, PullLen, ref pulling, ref pullU);
            t = st;
            DrawStory();
            t = real;
            hold = false;
        }

        /// <summary>The opening: he sleeps in the sand under his hat at sunrise, wakes, the camera pushes in, then he sits up, stretches and stands.</summary>
        // The wake-up animation has its own clock: it holds on the sitting pose while he talks, then carries on (stretch, stand) at a slightly quicker pace.
        static float WakeTime(float ur)
        {
            if (ur < 3.4f) return ur;
            if (ur < 10.4f) return 3.4f;
            return 3.4f + (ur - 10.4f) * (6.6f - 3.4f) / (Pro - 10.4f);
        }

        /// <summary>Everything the later scenes need is made during the wake-up, one thing at a time, so no scene has to stop and build its pictures when it begins (that was a hitch right as the car turned).</summary>
        int preload;
        void Preload(float ur)
        {
            if (Event.current.type != EventType.Repaint || ur < 1.2f + preload * 0.25f) return;
            switch (preload++)
            {
                case 0: DriveTexture(); break;
                case 1: CarTexture(); break;
                case 2: if (crowdTex == null) BuildCrowd(); break;
                case 3: if (bowlTex == null) BuildBowl(); break;
                case 4: if (farTex == null) BuildArena(); break;
                case 5: if (planeTex == null) BuildPlane(); if (clothTex == null) BuildCloth(); if (duneTex == null) BuildDune(); if (roadside == null) BuildRoadside(); break;
                case 6: LoadRivals(); break;
                case 7: if (cardTex == null) { cardTex = LoadArt("Intro/card_art", FilterMode.Bilinear); cardCarTex = LoadArt("Intro/card_cars", FilterMode.Bilinear); } break;
            }
        }

        void DrawWake(float ur)
        {
            const float cam = -90f;
            float u = WakeTime(ur);
            if (ur < 0.05f && ScenePrebaked) bakeDoneU = ur;
            if (!ScenePrebaked)
            {
                // the hi-res backdrop is baked a slice a frame behind a black screen
                Prebake(40); HeroHd(); HeroClose();
                Rc(0, 0, VW, VH, Color.black);
                return;
            }
            if (bakeDoneU < 0f) bakeDoneU = ur;
            Preload(ur);
            float tod = Mathf.Lerp(-0.14f, 0f, ur / Pro);
            float sx = 90f, gy = GroundY(0f);

            // camera: slow push-in as he stirs, hold on his face, ease back out as he stands
            float z = 1f + 1.9f * Smooth((u - 1.5f) / 1.9f) - 1.9f * Smooth((u - 4.7f) / 1.7f);
            zm = z; zfx = sx - 4f; zfy = gy - 7f;

            hiScene = true; Desert(cam, tod); hiScene = false;
            pileL = -80f; pileR = 80f; Car(SpotX, cam, tod, new CarPose { buried = 0.9f });

            Texture2D pose = Pose();
            Color hat = K(0xd9b45a), dark = K(0x241a1a);
            // soft shadow under him
            float shw = Mathf.Lerp(58f, 30f, Smooth((u - 5.2f) / 1f));
            Rc(sx + 2f - shw / 2f, gy - 1, shw, 2, new Color(0f, 0f, 0f, 0.22f));

            var close = HeroClose();
            if (close != null) WakeClose(close, u, ur, sx, gy);
            else if (pose == null || u >= 5.55f)
            {
                DrawMan(Stand, sx, gy - Mathf.Round(Mathf.Sin(Mathf.Clamp01((u - 5.55f) / 0.35f) * Mathf.PI) * 2f), false, 1f, 0f);
            }
            else
            {
                // lying (cell 0), sitting (1), stretching (2): made from the hero's own pixels
                const float S = HeroScale;
                int cell = u < 2.9f ? 0 : (u > 3.9f && u < 4.9f ? 2 : 1);
                float rise = cell == 0 ? 0f : Smooth((u - 2.9f) / 0.5f);
                float x0 = sx - 46f * S, y0 = gy - PoseGround * S;      // the cells' sand line
                if (cell == 0 && u > 2.3f) y0 -= Mathf.Round(Smooth((u - 2.3f) / 0.6f) * 1f);          // props himself up a touch
                float cu = cell * (float)PoseW / pose.width, cw = (float)PoseW / pose.width;
                bool look = cell == 1 && ((ur > 7.0f && ur < 8.2f) || (ur > 8.9f && ur < 9.6f));                  // glances back over his shoulder while he wonders where everyone is
                Tex(pose, x0, y0, PoseW * S, PoseH * S, look ? new Rect(cu + cw, 0f, -cw, 1f) : new Rect(cu, 0f, cw, 1f), 1f);
                if (cell == 0)
                {
                    float hx = x0 + 15f * S, hy = y0 + 35f * S;                                      // his head, on the left
                    if (u < 1.9f)
                    {
                        Rc(hx - 1f, hy + 2f, 18f * S, 2, hat); Rc(hx + 3f, hy - 1f, 10f * S, 3, hat);        // hat tipped over his face
                        for (int i = 0; i < 3; i++)
                        {
                            float k = (u * 0.45f + i / 3f) % 1f;
                            float zx = sx - 14f + k * 11f, zy = gy - 20f - k * 15f, a = Mathf.Sin(k * Mathf.PI);
                            Color zc = new Color(1f, 1f, 1f, a * 0.9f);
                            int zs = 2 + i;
                            Rc(zx, zy, zs, 1, zc); Rc(zx + zs - 1f, zy + 1f, 1, zs > 3 ? 2 : 1, zc); Rc(zx, zy + zs - 1f, zs, 1, zc);
                        }
                    }
                    else
                    {
                        float f = Smooth((u - 1.9f) / 0.55f);                                        // the hat slides off into the sand
                        Rc(hx - 1f - 8f * f, hy + 2f + 5f * f, 18f * S, 2, hat); Rc(hx + 3f - 8f * f, hy - 1f + 5f * f, 10f * S, 3, hat);
                    }
                }
                else if (u > 3.9f && u < 4.9f) { }
            }

            zm = 1f;
            if (bakeDoneU >= 0f) Rc(0, 0, VW, VH, new Color(0f, 0f, 0f, 1f - Smooth((ur - bakeDoneU) / 0.6f)));         // fade in from black
            float bars = 12f * Smooth((ur - bakeDoneU) / 1.2f) * (1f - Smooth((ur - (Pro - 0.9f)) / 0.9f));        // the letterbox slides away into the story
            Rc(0, 0, VW, bars, Color.black); Rc(0, VH - bars - 8f, VW, bars + 8f, Color.black);
            if (ur > 0.6f && ur < 3.0f)
                Txt(Typed("Dawn in the Dusk Desert.", ur - 0.6f, 24f), 14f, VH - 8f - bars + 1f, VW - 28f, 12f, capStyle, new Color(1f, 0.96f, 0.86f, Mathf.Clamp01((3.0f - ur) / 0.4f)));

            // his first words, in a comic bubble over his head (the camera is pushed in, so the anchor goes through the same zoom)
            {
                float headY = u < 3.9f ? gy - 34f : (u < 4.9f ? gy - 46f : gy - 53f);
                bool glance = u >= 2.9f && u < 5.55f && !(u > 3.9f && u < 4.9f) && ((ur > 7.0f && ur < 8.2f) || (ur > 8.9f && ur < 9.6f));
                float headX = u < 5.55f ? (glance ? sx - 1f : sx + 11f) : sx;
                float ax = (headX - zfx) * z + zfx, ay = (headY - zfy) * z + zfy;
                for (int i = 0; i < wakeLines.Length; i++)
                    Say(i, wakeLines[i].s, ur - wakeLines[i].t, wakeLines[i].life, ax, ay, wakeLines[i].emote);
            }
        }

        /// <summary>Asleep with his hat over his face, eyes open, props himself up, wonders where everyone is, stretches and gets up: every step has its own full-size frames.</summary>
        void WakeClose(HeroSheet s, float u, float ur, float sx, float gy)
        {
            string set; int i;
            bool look = (ur > 7.0f && ur < 8.2f) || (ur > 8.9f && ur < 9.6f);
            if (u < 1.9f) { set = "lie"; i = Mathf.FloorToInt(ur * 2.2f); }
            else if (u < 2.45f) { set = "lieopen"; i = u < 2.02f || (u > 2.2f && u < 2.28f) ? 0 : 1; }
            else if (u < 3.15f) { set = "rise"; i = Mathf.Clamp((int)(Smooth((u - 2.45f) / 0.7f) * 7f), 0, 6); }
            else if (u < 3.85f)
            {
                float blink = (ur + 0.6f) % 2.3f;
                float edge = Mathf.Min(Mathf.Min(Mathf.Abs(ur - 7.0f), Mathf.Abs(ur - 8.2f)), Mathf.Min(Mathf.Abs(ur - 8.9f), Mathf.Abs(ur - 9.6f)));
                if (look) { set = "back"; i = edge < 0.09f ? 0 : 1; }                       // he blinks as he turns his head
                else if (blink < 0.13f || edge < 0.09f) { set = "sitblink"; i = 0; }
                else { set = "sit"; i = Mathf.FloorToInt(ur * 2.4f); }
            }
            else if (u < 4.95f) { set = "stretch"; i = Mathf.Clamp((int)((u - 3.85f) / 1.1f * 8f), 0, 7); }
            else if (u < 5.85f) { set = "getup"; i = Mathf.Clamp((int)((u - 4.95f) / 0.9f * 8f), 0, 7); }
            else { set = "stand"; i = 0; }
            Cell(s, set, i, sx, gy, false, 1f);

            if (u < 5.4f)
            {   // the hat lies tipped over his face, then slides off into the sand and stays there
                float f = Smooth((u - 1.75f) / 0.5f), b = u < 1.75f ? Mathf.Sin(ur * 3.45f) * 0.25f : 0f;
                Cell(s, "hat", 0, sx - 15.5f - 17f * f, gy - 8.6f + 8.0f * f * f - Mathf.Sin(f * Mathf.PI) * 3f + b, false, 1f);
            }
            if (u < 1.9f)
                for (int j = 0; j < 3; j++)
                {
                    float k = (u * 0.45f + j / 3f) % 1f;
                    float zx = sx - 10f + k * 11f, zy = gy - 20f - k * 15f, a = Mathf.Sin(k * Mathf.PI);
                    Color zc = new Color(1f, 1f, 1f, a * 0.9f);
                    int zs = 2 + j;
                    Rc(zx, zy, zs, 1, zc); Rc(zx + zs - 1f, zy + 1f, 1, zs > 3 ? 2 : 1, zc); Rc(zx, zy + zs - 1f, zs, 1, zc);
                }
        }

        /// <summary>A striped top: rows of red, orange and yellow.</summary>
        void Top(float x, float y, float w, float h, Color a, Color b, Color c)
        {
            for (int r = 0; r < (int)h; r++) Rc(x, y + r, w, 1, ((r / 1) % 3) == 0 ? a : (r % 3 == 1 ? b : c));
        }

        /// <summary>Rockets climb from behind the hills and burst into glowing, falling sparks. They are far off, so small, and the land is drawn over them.</summary>
        void Fireworks(float u)
        {
            for (int i = 0; i < fwT.Length; i++)
            {
                float lt = u - fwT[i];
                if (lt < 0f) continue;
                Color c = K(fwC[i]), c2 = K(fwC2[i]);
                float bx = fwX[i], by = 20f + fwY[i] * 0.87f, size = 0.42f + 0.16f * Hs(i * 5.3f);                 // some are farther than others
                if (lt < 0.75f)
                {
                    float k = lt / 0.75f;
                    for (int j = 0; j < 10; j++)
                    {
                        float kk = Mathf.Max(0f, k - j * 0.02f);
                        Rc(bx + Mathf.Sin(kk * 12f + i) * 0.7f, Mathf.Lerp(116f, by, Ease(kk)), 1f, 1.5f, new Color(1f, 0.88f, 0.55f, (1f - j / 10f) * 0.95f));
                    }
                    continue;
                }
                float e = lt - 0.75f;
                if (e > 2.4f) continue;
                float f = e / 2.4f;
                if (e < 0.6f)
                {   // the glow lights up the sky just above the hills
                    float g = 1f - e / 0.6f;
                    for (int j = 0; j < 3; j++)
                    {
                        float rad = (52f - j * 15f) * size;
                        for (int q = -9; q < 9; q++) { float v = (q + 0.5f) / 9f, w = rad * Mathf.Sqrt(1f - v * v); Rc(bx - w, by + q * rad / 9f, w * 2f, rad / 9f, A(c, 0.06f * g)); }
                    }
                    Rc(0, 60, VW, 60, A(c, 0.05f * g));
                }
                if (e < 0.22f)
                {
                    float fk = 1f - e / 0.22f, fl = 2f + 5f * fk;                        // a bright spark with four rays
                    Color fc = new Color(1f, 1f, 0.92f, fk);
                    Rc(bx - fl, by, fl * 2f + 0.75f, 0.75f, fc); Rc(bx, by - fl, 0.75f, fl * 2f + 0.75f, fc); Rc(bx - 0.75f, by - 0.75f, 2.25f, 2.25f, fc);
                }
                int n = i % 4 == 3 ? 56 : 44;
                for (int j = 0; j < n; j++)
                {
                    float ang = j * (2f * Mathf.PI / n) + Hs(i) * 2f, ca = Mathf.Cos(ang), sa = Mathf.Sin(ang);
                    bool inner = (j % 2 == 1);                                           // two rings, two colours
                    float sp = 56f * size * (inner ? 0.6f : 1f) * (0.92f + 0.16f * Hs(j * 1.7f + i));
                    float fall = 8f * size * e * e;
                    float tw = 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 30f + j * 1.9f);
                    float al = Mathf.Clamp01(Mathf.Pow(1f - f, 0.9f) * 1.6f) * tw;
                    Color cc = Color.Lerp(Color.white, inner ? c2 : c, Mathf.Clamp01(e * 3f));
                    float dist = sp * (1f - Mathf.Exp(-2.6f * e)), sz = e < 1.2f ? 1.75f : 1.5f;
                    Rc(bx + ca * dist - sz / 2f, by + sa * dist + fall - sz / 2f, sz, sz, A(cc, al));
                    for (int q = 1; q <= 2 && e > 0.12f && e < 1.9f; q++)                  // a trail that fades towards the middle
                    {
                        float d2 = dist - q * 1.7f;
                        Rc(bx + ca * d2 - 0.5f, by + sa * d2 + fall * (1f - 0.12f * q) - 0.5f, 1f, 1f, A(inner ? c2 : c, al * (0.55f - 0.2f * q)));
                    }
                }
            }
        }


        void DrawStory()
        {
            zm = 1f;
            float tod = Tod(t);

            // ---- the man's story path ----
            float manX, manY; string[] pose = Stand; bool flip = false; bool manVisible = true;
            float cam;

            if (t < 7f)
            {
                manX = 14f * t; pose = WalkCycle(t * 1.1f);
                cam = manX - 90f;
            }
            else if (t < 11.6f)
            {
                manX = 98f; cam = 8f;
                pose = t > 9.2f ? Point : Stand;
            }
            else if (t < 16.6f)
            {
                float u = Smooth((t - 11.6f) / 5f);
                manX = Mathf.Lerp(98f, DigX, u); pose = WalkCycle(t * 2.4f);
                cam = manX - 90f;
            }
            else if (digging)
            {
                manX = DigX; pose = Work; cam = Mathf.Lerp(DigX - 90f, StageCam - 125f, Smooth((digU - 0.4f) / 1.8f));
            }
            else if (t < 19f)
            {   // he leaves the shovel standing in the sand, looks at what he has found, and runs back round to the tail
                float u = Smooth((t - 17.6f) / 1.3f);
                manX = Mathf.Lerp(SpotX + 62f, DigX - 5f, u); flip = t < 18.9f; cam = StageCam - 125f; pose = Stand;
            }
            else
            {
                cam = StageCam - 125f; manX = DigX - 5f; pose = Work;
            }

            // car state through the story
            var p = new CarPose();
            p.buried = t < DigAt || digging ? 0.9f : 0.04f;
            if (t < DigAt) { pileL = -80f; pileR = 80f; }
            if (digging) DigEdges();
            if (t > 19f)
            {
                p.wheelR = Ease((t - 19.5f) / 0.9f); p.wheelF = Ease((t - 20.4f) / 0.9f);
                if (t < 19.5f) p.wheelR = 0f;
                if (t < 20.4f) p.wheelF = 0f;
                // the body dips as each wheel lands
                p.dip = (t > 20.4f && t < 20.55f ? 1f : 0f) + (t > 21.3f && t < 21.45f ? 1f : 0f);
                // engine bay
                if (t > 22.0f && t < 24.2f) p.hood = Smooth((t - 22.0f) / 0.6f) * (t > 23.6f ? 1f - Smooth((t - 23.6f) / 0.6f) : 1f);
                // paint wipes along the body
                if (t > 24.4f) p.paint = Mathf.Lerp(-40f, 40f, Mathf.Clamp01((t - 24.4f) / 3.6f));
                if (t > 28.2f) p.lights = Mathf.Clamp01((t - 28.2f) * 2f);
            }
            float carWx = SpotX;
            // the camera: beside the wreck in the sand, half way over to the road for the fireworks, then on to the road with the car
            camShift = hold ? Mathf.Lerp(125f, 65f, Smooth((holdU - 0.2f) / 2.2f)) : t < HoldAt ? 125f : 65f;
            padA = hold ? 1f - Smooth((holdU - 0.8f) / 1f) : t < HoldAt ? 1f : 0f;                             // the patch of sand it was dug out of
            if (pulling || t > PullAt)
            {
                float m = pulling ? PullMove(pullU) : 1f;
                camShift = 65f * (1f - m);
                carWx = Mathf.Lerp(SpotX, CarX, m);
                p.spin = m * 3f;                                                     // three whole turns, so the wheels stand as they do when the turn begins
                if (pulling) p.dip = -0.9f * (Bump(carWx - 32f - RoadEdge) + Bump(carWx + 31f - RoadEdge)) + 0.35f * Mathf.Sin(carWx * 0.55f) * (1f - Smooth((carWx - 32f - RoadEdge + 20f) / 20f)) * Mathf.Clamp01(m * 12f);      // it rocks over the sand and hops up onto the tarmac
            }
            if (t >= 19f) cam = StageCam - camShift;
            if (t > 30.8f) p.driver = true;
            if (t > 31.0f) p.idle = Smooth((t - 31.0f) / 0.3f) * (1f - Smooth((t - 31.8f) / 0.2f));      // once he is in and turns the key, a slow idle
            if (t >= 32f) cam = StageCam;

            // stage positions for the man during the montage
            float manYOff = 0f;
            if (t >= 19f && t < 30.8f)
            {
                float[] ax = { DigX - 5f, DigX - 5f, SpotX + 68f, SpotX + 68f, SpotX - 66f, SpotX + 66f, SpotX + 76f, SpotX + 76f };
                float[] at = { 19f, 21.6f, 22.4f, 24.0f, 24.4f, 28.0f, 28.8f, 30.4f };
                manX = ax[0];
                for (int i = 1; i < at.Length; i++) if (t >= at[i - 1] && t < at[i]) manX = Mathf.Lerp(ax[i - 1], ax[i], Smooth((t - at[i - 1]) / (at[i] - at[i - 1]) * 1.6f));
                if (t >= at[at.Length - 1]) manX = Mathf.Lerp(SpotX + 76f, SpotX - 2f, Smooth((t - 30.0f) / 0.6f));
                bool moving = (t >= 21.6f && t < 22.4f) || (t >= 24.0f && t < 24.4f) || (t >= 28.0f && t < 28.8f) || (t >= 30f);
                if (moving) pose = WalkCycle(t * 2.4f); else pose = Work;
                if (t >= 24.4f && t < 28f) { manX = SpotX + p.paint * 1.65f; manYOff = 7f; }
                if (t >= 28.8f) pose = Stand;
                // walks in front of the car for the paint stage, then to the door
                if (t >= 28f) manYOff = Mathf.Lerp(7f, 4f, Smooth((t - 28f) / 0.8f));
                flip = t > 30.0f && t < 30.6f;                                         // he watches from the nose of the car, then runs back to the door
            }
            if (t >= 30.6f) manVisible = false;
            float prevManX = lastManX; lastManX = manX;
            if (t >= 7f && t < 11.6f) flip = false;


            // ---- scene ----
            DriveSetup();
            Desert(cam, tod);

            // the road and the tournament gate in the distance appear when the fireworks draw his eye
            float appear = hold ? Smooth((holdU - 1.0f) / 1.2f) : (t >= HoldAt ? 1f : 0f);
            float gLit = hold ? Smooth((holdU - 2.2f) / 1.4f) : 1f;
            float gy0 = GroundY(CarX);
            bool driving = t >= 32f;
            float du = t - 32f;                                                       // seconds since he pulled away
            startLit = du >= LightsU ? Mathf.Clamp((int)((du - LightsU) / 0.3f) + 1, 0, 5) : 0; startGreen = du >= LaunchU - 0.1f;
            cheer = 0.3f + 0.35f * Smooth((du - 5f) / 2f) + 0.35f * Smooth((du - LaunchU + 0.1f) / 0.6f);
            bool carFirst = driving && CarGap(du) > 0.66f + RoadLen - camDist;                           // once he is through the opening the gate stands in front of him
            // a gentle push-in towards the horizon while he drives in: the road, the gate and the car grow about the vanishing point, the far desert stays put
            pushZ = 1f + 0.22f * Smooth((du - LaunchU) / 2.4f);
            roadA = appear;
            if (appear > 0.01f)
            {
                Push(); Ground(tod, gy0, Smooth((du - 0.75f) / 1.1f)); Road(appear, tod, gy0);
                BowlAt(tod, gLit, appear, gy0);
                if (!carFirst) GateAt(tod, gLit, appear, gy0);
                Roadside(appear, tod, gy0);
            }
            zm = 1f;

            // glint from the car in the distance (7.6 to 11.6)
            if (t > 7.6f && t < 11.8f)
            {
                float gx = SpotX - cam, gy = GroundY(SpotX) - 7f;
                if (gx < VW)
                {
                    float tw = 0.5f + 0.5f * Mathf.Sin(t * 9f);
                    Color w = new Color(1f, 1f, 0.9f, 0.4f + 0.6f * tw);
                    Rc(gx - 3, gy, 7, 1, w); Rc(gx, gy - 3, 1, 7, w); Rc(gx - 1, gy - 1, 3, 3, Color.white);
                }
            }
            if (t >= DigAt && t < 32f) { Spoil(cam, tod); TyreMarks(cam, tod, carWx); }
            if (pulling) soft = true;                                                   // it glides
            if (t < 32.12f) Car(carWx, cam, tod, p);                                  // the turning sprite fades in over the parked one, so there is no cut
            soft = false;
            if (pulling) PullSand(cam, tod);
            if (driving) { Push(); DriveDust(tod, gy0); DriveCar(tod, gy0); }     // the dust is kicked up behind the car, not over it
            if (appear > 0.01f && carFirst) GateAt(tod, gLit, appear, gy0);
            zm = 1f;

            // dig dust / welding sparks / smoke / paint spray
            if (t > 20.35f && t < 20.6f) Burst(carX0(SpotX - 25f, cam), GroundY(SpotX) - 1f, 20.35f, 0.5f, 8, Pal(duneFar, tod), 18f, 0.5f, 1f, 2f, 11f);
            if (t > 21.3f && t < 21.5f) Burst(carX0(SpotX + 26f, cam), GroundY(SpotX) - 1f, 21.3f, 0.5f, 8, Pal(duneFar, tod), 18f, 0.5f, 1f, 2f, 17f);
            if (t > 22.0f && t < 24.2f)
            {
                float by = GroundY(SpotX) - 28f;
                if ((int)(t * 10f) % 3 != 0) Burst(SpotX + 32f - cam, by, Mathf.Floor(t * 6f) / 6f, 0.28f, 8, K(0xffe27a), 28f, 1f, 1f, 1f, 5f);
                Puffs(SpotX + 32f - cam, by - 2f, 22.6f, 1.6f, 6, K(0x2a2530), 7f, 2f, 3f);
            }
            if (t >= 24.4f && t < 28.2f)
            {
                float lx = SpotX + p.paint * 1.65f - cam, by = GroundY(SpotX) - 8f;
                for (int i = 0; i < 5; i++) Rc(lx + 1f + Hs(i + Mathf.Floor(t * 20f)) * 6f, by - 4f - Hs(i * 3f + Mathf.Floor(t * 20f)) * 18f, 1, 1, new Color(1f, 0.5f, 0.2f, 0.9f));
            }
            if (t > 28.2f && t < 29.2f)
            {
                // a polish sparkle at the roof
                float s = 1f - Mathf.Abs((t - 28.7f) / 0.5f);
                if (s > 0f) { float sx = SpotX - 4f - cam, sy = GroundY(SpotX) - 42f; Rc(sx - 3, sy, 7, 1, new Color(1f, 1f, 1f, s)); Rc(sx, sy - 3, 1, 7, new Color(1f, 1f, 1f, s)); }
            }
            // the engine starts
            if (t > 31.0f && t <= PullAt + 0.001f) PullPuffs(tod, cam);


            if (digging) DigScene(cam, tod);
            else if (manVisible && t < 30.6f)
            {
                float gy = GroundYf(manX);
                bool walking = Mathf.Abs(manX - prevManX) > 0.02f;
                heroMoving = walking; heroDist = manX;
                float bob = walking ? (pose == Stand ? 0f : 1f) : (pose == Work && t > 16.8f && t < 19f ? (Mathf.FloorToInt(t / 0.17f) % 2) : 0f);
                if (hold && holdU > 0.4f && holdU < Hold - 1.2f) pose = Cheer;
                float spd = Mathf.Abs(manX - prevManX) / Mathf.Max(0.001f, Time.unscaledDeltaTime);
                DrawMan(pose, manX - cam, gy + manYOff + ((HeroHd() != null || Hero() != null) ? 0f : bob), flip, Mathf.Lerp(1f, 0.55f, tod / 2f), spd);
                DrawTools(manX - cam, gy + manYOff);
                // an exclamation mark when he spots the glint
                if (t > 8.5f && t < 10.8f)
                {
                    float hop = Mathf.Abs(Mathf.Sin((t - 8.5f) * 10f)) * 3f * (t < 9.2f ? 1f : 0f);
                    float ey = gy - (HeroHd() != null || Hero() != null ? 56f : 24f); Rc(manX - cam - 1f, ey - hop, 2, 5, K(0xffd166)); Rc(manX - cam - 1f, ey + 6f - hop, 2, 2, K(0xffd166));
                }
            }

            // ---- overlays: cinema bars, captions, day counter, stage tag ----
            float bars = 12f * Smooth(t / 1.2f) * (t >= ArenaT ? 0f : 1f);
            Rc(0, 0, VW, bars, Color.black); Rc(0, VH - bars - 8f, VW, bars + 8f, Color.black);

            if (t >= 19f && t < 30.8f)
            {
                int day = 1 + Mathf.FloorToInt((t - 19f) / 11.8f * 7f);
                Txt("DAY " + day, 240f, 14f, 76f, 12f, tagStyle, new Color(1f, 0.92f, 0.7f));
                string st = t < 22f ? "WHEELS" : (t < 24.3f ? "ENGINE" : (t < 28.2f ? "PAINT" : "LIGHTS"));
                Txt("FIXING UP: " + st, 6f, 14f, 160f, 12f, tagStyle, new Color(0.7f, 0.95f, 1f));
            }

            // his words
            {
                float hx = manVisible ? manX - cam : (carWx - cam), hyy = manVisible ? GroundYf(manX) + manYOff - (pose == Cheer ? 58f : 54f) : GroundYf(carWx) - 30f;
                if (hold)
                {
                    for (int i = 0; i < holdLines.Length; i++) Say(20 + i, holdLines[i].s, holdU - holdLines[i].t, holdLines[i].life, hx, hyy, holdLines[i].emote);
                }
                else
                    for (int i = 0; i < storyLines.Length; i++) Say(10 + i, storyLines[i].s, t - storyLines[i].t, storyLines[i].life, hx, hyy, storyLines[i].emote);
            }

            // inside the arena, then the closing title
            if (t >= ArenaT) { Arena(t - ArenaT, tod); }
            if (cardsNow) RivalCards();
            {
                float fa = t < ArenaT ? Smooth((t - ArenaT + 0.5f) / 0.5f) : (t < ArenaT + 0.6f ? 1f - Smooth((t - ArenaT) / 0.6f) : Smooth((t - Trip - Greeting - 38.7f) / 0.8f));
                if (fa > 0.001f) Rc(0, 0, VW, VH, new Color(0.02f, 0.01f, 0.06f, fa));
            }
            float te = t - Trip - Greeting;
            if (te > 39.4f)
            {
                ClosingTitle(te - 39.4f);
            }
        }

        // ---------------- the ending: the road, the gate in the distance, and the car turning away and driving in ----------------

        // Everything on the road shares one perspective. Distances are measured from where the car first stood (1 = the camera's distance to it),
        // so a thing d ahead is drawn at scale k = 1 / (1 + d - camDist): 1 where the car stood, 0 at the horizon.
        const float RoadLen = 10f;        // how far the stadium lies down the road
        const float RoadHW = 72.8f;       // half the road's width, at scale 1
        const float LightsU = 6.8f, LaunchU = 8.6f;      // seconds after he pulls away: the start lights begin to count, and green just as he gets there
        float vpx = 250f, roadX = 150f;   // where the road meets the horizon, and its centre at scale 1
        float camDist;                    // how far the camera has followed him

        /// <summary>The camera follows him down the road: it picks up speed smoothly and coasts to a stop in front of the gate.</summary>
        static float CamDist(float du)
        {
            float x = Mathf.Clamp01((du - 0.6f) / 7.9f), a = x / 0.25f;
            float y = (x < 0.25f ? 0.25f * (a * a * a - a * a * a * a * 0.5f) : x - 0.125f) / 0.875f;
            return RoadLen * (1f - Mathf.Pow(1f - y, 2.2f));
        }

        /// <summary>How far ahead of the camera the car is: he pulls out, cruises, rolls up to the line, and shoots through the gate as the lights go green.</summary>
        static float CarGap(float du)
        {
            float go = Mathf.Max(0f, du - LaunchU);
            return 0.40f * Smooth((du - 0.45f) / 1.9f) - 0.33f * Smooth((du - 5.2f) / 3.3f) + 0.42f * go * go;
        }

        void DriveSetup()
        {
            float du = t - 32f, pan = Smooth((du - 0.9f) / 3.4f);
            camDist = CamDist(du);
            vpx = Mathf.Lerp(250f, 160f, pan); roadX = Mathf.Lerp(CarX - StageCam + (t < 32f ? camShift : 0f), 160f, pan);        // from beside the road to right behind him
            farX = vpx - 250f;
        }

        /// <summary>The scale of something that ends up at scale kEnd once the camera has arrived.</summary>
        float FarK(float kEnd) => 1f / (1f / kEnd + RoadLen - camDist);
        float RoadX(float k) => vpx + (roadX - vpx) * k;
        void Push() { zm = pushZ; zfx = vpx; zfy = VPy; }
        /// <summary>Draw at scale k with the origin at (x, y); returns through zfx, zfy where that is on screen.</summary>
        void At(float k, float x, float y) { zm = k * pushZ; zfx = vpx + (x - vpx) * pushZ; zfy = VPy + (y - VPy) * pushZ; }

        void BowlAt(float tod, float lit, float appear, float gy0)
        {
            float k = FarK(BowlK);
            At(k * (0.4f + 0.6f * Ease(appear)), RoadX(k), VPy + (gy0 - VPy) * k);      // it rises out of the haze with the fireworks
            soft = true;
            float away = 1f - Smooth((k - 0.1f) / 0.15f);
            if (lit > 0.01f && away > 0f)                                                // from far off its lights stand like a dome of light over the desert
            {
                for (int i = 0; i < 9; i++)
                {
                    float rx = 760f - i * 62f, ry = 560f - i * 46f;
                    for (int j = 0; j < 14; j++) { float f = (j + 0.5f) / 14f, w = rx * Mathf.Sqrt(1f - f * f); Rc(zfx - w, zfy - ry * (j + 1f) / 14f, w * 2f, ry / 14f, new Color(1f, 0.62f, 0.38f, 0.035f * lit * away)); }
                }
                float T = Time.unscaledTime;
                for (int sd = -1; sd <= 1; sd += 2)                                        // and two searchlights turn slowly in the sky
                {
                    float sway = sd * 0.35f + 0.22f * Mathf.Sin(T * 0.6f + sd);
                    for (int j = 0; j < 40; j++) { float h = j * 24f, w = 14f + j * 2.2f; Rc(zfx + sd * 250f + sway * h - w / 2f, zfy - 150f - h - 24f, w, 24.5f, new Color(1f, 0.93f, 0.75f, 0.16f * lit * away * (1f - j / 40f))); }
                }
            }
            StadiumBack(zfx, zfy, tod, lit);
            soft = false; zm = 1f;
        }

        void GateAt(float tod, float lit, float appear, float gy0)
        {
            float k = FarK(GateK);
            At(k * (0.25f + 0.75f * Ease(appear)), RoadX(k), VPy + (gy0 - VPy) * k);    // it rises out of the haze as the fireworks go off
            bannerA = Ease(appear);
            float near = Smooth((k - 0.15f) / 0.12f);                                   // far away only its shape and lamps are drawn; the people and the banner come in as he gets close
            soft = camDist < RoadLen;
            if (near < 1f) GateFar(zfx, zfy, tod, lit);
            if (near > 0f) { rcA = near; Gantry(zfx, zfy, tod, lit); rcA = 1f; }
            soft = false; zm = 1f;
        }

        /// <summary>The gate and its two stands as seen from far down the road.</summary>
        void GateFar(float x, float gy, float tod, float lit)
        {
            float sh = Mathf.Lerp(1f, 0.6f, tod / 2f), PX = RoadHW + 7f;
            Color steelDk = Mul(K(0x2b2d44), sh), steel = Mul(K(0x5a6283), sh), gold = K(0xffd166), pink = K(0xff3b6b);
            for (int side = -1; side <= 1; side += 2)
            {
                float x0 = side < 0 ? x - PX - 15f - CrowdW : x + PX + 15f;
                Rc(x0 - 6f, gy - 68f, CrowdW + 12f, 68f, Mul(K(0x2a2440), sh));
                for (int j = 0; j < 3; j++) Rc(x0, gy - 24f - j * 14f, CrowdW, 7f, Mul(j == 1 ? K(0x8a5a3a) : K(0x7a4660), sh));       // rows of people, melted together by the distance
                Rc(x0 - 6f, gy - 68f, CrowdW + 12f, 4f, steel); Rc(x0, gy - 62f, CrowdW, 4f, A(gold, 0.8f * lit));
                Rc(x0 - 3f, gy - 9f, CrowdW + 6f, 9f, Mul(side < 0 ? K(0xe8362a) : K(0x2a6fdb), sh));
                Rc(x + side * PX - 7f, gy - 84f, 14f, 84f, steelDk); Rc(x + side * PX - 5f, gy - 84f, 6f, 84f, steel);
                Rc(x + side * PX - 10f, gy - 91f, 20f, 7f, Color.Lerp(K(0x6a6f8a), Color.white, lit));
            }
            Rc(x - PX - 6f, gy - 82f, PX * 2f + 12f, 11f, steelDk); Rc(x - PX - 4f, gy - 75f, PX * 2f + 8f, 5f, A(pink, 0.4f + 0.6f * lit));
            Rc(x - PX + 13f, gy - 60f, PX * 2f - 26f, 17f, K(0x15101f)); Rc(x - PX + 13f, gy - 60f, PX * 2f - 26f, 4f, A(gold, 0.8f * lit));
        }

        /// <summary>A flat patch on the road plane from d0 to d1 ahead, between two sideways offsets (at scale 1) that are given for its near and far end. Drawn a row at a time.</summary>
        void Slab(float d0, float d1, float l0, float r0, float l1, float r1, float gy0, Color c)
        {
            float z0 = Mathf.Max(0.62f, 1f + d0 - camDist), z1 = 1f + d1 - camDist;
            if (z1 <= z0) return;
            float span = gy0 - VPy, yb = VPy + span / z0, ya = VPy + span / z1;
            for (float y = ya; y < yb;)
            {
                float yn = Mathf.Min(yb, Mathf.Floor(y + 1.0001f)), k = ((y + yn) / 2f - VPy) / span, f = Mathf.InverseLerp(d0, d1, 1f / k - 1f + camDist);
                float cx = RoadX(k), xl = cx + Mathf.Lerp(l0, l1, f) * k, xr = cx + Mathf.Lerp(r0, r1, f) * k;
                Rc(xl, y, xr - xl, yn - y, c);
                y = yn;
            }
        }

        Color Haze(float tod) => Color.Lerp(Pal(duneFar, tod), Pal(skyHor, tod), 0.45f);

        /// <summary>The desert floor once the camera is moving: it runs under us in bands that get closer together and melt into haze towards the horizon.</summary>
        void Ground(float tod, float gy0, float a)
        {
            if (a <= 0.01f) return;
            float span = gy0 - VPy;
            Color haze = Haze(tod), mid = Pal(duneMid, tod), near = Pal(duneNear, tod);
            for (float y = VPy; y < VH; y += 1f)
            {
                float k = (y + 0.5f - VPy) / span;
                Color c = k < 0.4f ? Color.Lerp(haze, mid, Smooth(k / 0.4f)) : Color.Lerp(mid, near, Smooth((k - 0.4f) / 0.7f));
                Rc(-2f, y, VW + 4f, 1.05f, A(c, a));
            }
            const float Band = 0.34f;                                                    // one dark and one light band of sand
            int i0 = Mathf.FloorToInt((camDist - 0.4f) / Band);
            for (int i = i0; i < i0 + 16; i++)
            {
                float z0 = Mathf.Max(0.55f, 1f + i * Band - camDist), z1 = 1f + (i + 0.5f) * Band - camDist;
                if (z1 <= z0) continue;
                float con = Mathf.Clamp01((5.2f - z1) / 3f);
                Rc(-2f, VPy + span / z1, VW + 4f, span / z0 - span / z1, A(K(0x12061c), 0.30f * con * a));
                Rc(-2f, VPy + span / z1, VW + 4f, Mathf.Max(0.25f, 0.8f / z1), A(haze, 0.35f * con * a));                    // a lit lip on each ripple
            }
        }

        /// <summary>The road to the stadium: it runs from the foreground all the way to the horizon, narrowing as it goes.</summary>
        void Road(float a, float tod, float gy0)
        {
            float shade = Mathf.Lerp(1f, 0.6f, tod / 2f), span = gy0 - VPy;
            Color asphalt = Mul(K(0x2a2236), shade), far = Color.Lerp(Haze(tod), asphalt, 0.45f), edge = K(0xff5c8a), dash = K(0xffd166);
            float kEnd = FarK(BowlK);                                                    // it ends in the stadium's tunnel
            for (float y = Mathf.Floor(VPy + span * kEnd); y < VH; y += 1f)
            {
                float k = (y + 0.5f - VPy) / span, cx = RoadX(k), hw = RoadHW * k, ew = Mathf.Max(0.5f, hw * 0.05f);
                float fog = Smooth((k - 0.06f) / 0.3f);
                Rc(cx - hw, y, hw * 2f, 1, A(Color.Lerp(far, asphalt, fog), a));
                Rc(cx - hw, y, ew, 1, A(edge, a * (0.55f + 0.45f * fog))); Rc(cx + hw - ew, y, ew, 1, A(edge, a * (0.55f + 0.45f * fog)));
            }
            const float Dash = 0.3f;
            int i0 = Mathf.FloorToInt((camDist - 0.4f) / Dash);
            for (int i = i0; i < i0 + 34; i++)
            {
                float d = i * Dash;
                if (d + Dash * 0.5f > RoadLen + 0.02f) break;
                Slab(d, d + Dash * 0.5f, -2.4f, 2.4f, -2.4f, 2.4f, gy0, A(dash, a * 0.85f * Mathf.Clamp01((9f - d + camDist) / 4f)));
            }
            StartLine(a * Smooth((FarK(GateK) - 0.12f) / 0.1f), tod, gy0);
        }

        /// <summary>The start of the race, painted in the road's perspective: a wide chequered band, grid boxes before it, and striped barriers with sponsor boards along both edges.</summary>
        void StartLine(float a, float tod, float gy0)
        {
            if (a <= 0.01f) return;
            float shade = Mathf.Lerp(1f, 0.6f, tod / 2f), span = gy0 - VPy;
            Color white = Mul(Color.white, 0.95f * shade), chkW = Mul(Color.white, 0.93f - 0.25f * (1f - shade)), chkB = K(0x07050c);

            // chequered band: two rows of big squares across the whole road just before the gate, framed in white
            const float L0 = RoadLen + 0.24f, L1 = RoadLen + 0.54f, Hw = RoadHW;
            Slab(L0 - 0.03f, L1 + 0.03f, -Hw, Hw, -Hw, Hw, gy0, A(chkW, a));
            for (int row = 0; row < 2; row++)
                for (int c = 0; c < 8; c++)
                    if (((c + row) & 1) == 1)
                    {
                        float xa = -Hw + c * Hw / 4f, xb = xa + Hw / 4f, da = Mathf.Lerp(L0, L1, row * 0.5f), db = Mathf.Lerp(L0, L1, row * 0.5f + 0.5f);
                        Slab(da, db, xa, xb, xa, xb, gy0, A(chkB, a));
                    }
            // grid boxes for the cars lined up before the line
            for (int g = 0; g < 4; g++)
                for (int lane = -1; lane <= 1; lane += 2)
                {
                    float d0 = RoadLen - 0.75f + g * 0.24f + (lane > 0 ? 0.1f : 0f), d1 = d0 + 0.17f, xo = lane * 45f, xi = lane * 13f;
                    Slab(d0, d0 + 0.02f, Mathf.Min(xo, xi), Mathf.Max(xo, xi), Mathf.Min(xo, xi), Mathf.Max(xo, xi), gy0, A(white, 0.75f * a));
                    Slab(d0, d1, xo - 0.8f, xo + 0.8f, xo - 0.8f, xo + 0.8f, gy0, A(white, 0.75f * a)); Slab(d0, d1, xi - 0.8f, xi + 0.8f, xi - 0.8f, xi + 0.8f, gy0, A(white, 0.75f * a));
                }
            // barriers: red and white blocks along both edges, with tall sponsor boards (made-up names) every few blocks
            Color red = Mul(K(0xe8362a), shade), board0 = K(0x2a6fdb), board1 = K(0xffd166), board2 = K(0x2fa35a);
            for (int i = 39; i >= 0; i--)
                for (int side = -1; side <= 1; side += 2)
                {
                    float z = 1f + RoadLen - 0.6f + i * 0.03f - camDist;
                    if (z < 0.3f) continue;
                    float k = 1f / z, y = VPy + span * k, h = 4.6f * k, w = 4.2f * k, bx = RoadX(k) + side * (RoadHW + 4f) * k;
                    Rc(bx - w / 2f, y - h, w, h, A(((i / 2) & 1) == 0 ? red : white, a));
                    if (i % 10 == 4)
                    {
                        float bw = 26f * k, bh = 11f * k, bxx = bx + side * (bw * 0.5f + 2f * k);
                        Color bc = (i / 10) % 3 == 0 ? board0 : ((i / 10) % 3 == 1 ? board1 : board2);
                        Rc(bxx - bw / 2f, y - h - bh, bw, bh, A(Mul(bc, shade), a));
                        Rc(bxx - bw / 2f, y - h - bh, bw, bh * 0.14f, A(Color.white, 0.5f * a));
                        Rc(bxx - bw * 0.35f, y - h - bh * 0.6f, bw * 0.3f, bh * 0.35f, A(Mul(Color.white, shade), a));             // logo: a box ...
                        Rc(bxx + bw * 0.05f, y - h - bh * 0.55f, bw * 0.3f, bh * 0.12f, A(Mul(Color.white, shade), a));    // ... and a line
                    }
                }
        }

        struct SideThing { public float d, lat, seed; public int kind; }
        SideThing[] roadside;

        /// <summary>What he passes on the way: low dunes, cacti, rocks and signs scattered over the desert, and a pair of lit posts every so often along the road.</summary>
        void BuildRoadside()
        {
            var l = new System.Collections.Generic.List<SideThing>();
            for (int i = 0; i < 19; i++)
                for (int side = -1; side <= 1; side += 2) l.Add(new SideThing { d = 1.1f + i * 0.48f, lat = side * (RoadHW + 9f), kind = 0 });
            for (int i = 0; i < 62; i++)
            {
                float h = Hs(i * 3.7f + 1f), h2 = Hs(i * 8.3f + 2f);
                var o = new SideThing { d = 1.3f + i * 0.14f + h2 * 0.1f, kind = 1 + (int)(Hs(i * 5.9f + 7f) * 6.99f), seed = i * 1.7f };
                bool tall = o.kind <= 2 || o.kind == 6;
                o.lat = ((i & 1) == 0 ? -1f : 1f) * (RoadHW + (tall ? 85f : 42f) + 310f * h * h);
                float k = 1f / (1f + o.d), px = 250f + (CarX - StageCam - 250f + o.lat) * k;            // where it stands on screen before he sets off:
                if (tall && px > 190f && px < 292f) o.kind = 5;                                          // nothing tall may hide the stadium in the distance
                l.Add(o);
            }
            for (int i = 0; i < 22; i++)
                l.Add(new SideThing { d = 1.8f + i * 0.38f, lat = ((i & 1) == 0 ? -1f : 1f) * (RoadHW + 150f + 260f * Hs(i * 2.9f + 5f)), kind = 9, seed = i });
            l.Sort((a, b) => b.d.CompareTo(a.d));
            roadside = l.ToArray();
        }

        void Roadside(float a, float tod, float gy0)
        {
            if (roadside == null) BuildRoadside();
            if (duneTex == null) BuildDune();
            float span = gy0 - VPy, sh = Mathf.Lerp(1f, 0.42f, tod / 2f), zHaze = 9f, zGate = 1f / FarK(GateK);
            Color haze = Haze(tod), glow = K(0xffd166);
            soft = true;
            for (int i = 0; i < roadside.Length; i++)
            {
                var o = roadside[i];
                float z = 1f + o.d - camDist;
                // veils of dusty air between the far things and the nearer ones: this is what sets the stadium far behind the foreground
                while (zHaze > z && zHaze > 1.6f) { Veil(haze, zHaze, a * Smooth((zGate - zHaze) / 1.5f)); zHaze *= 0.62f; }
                if (z < 0.34f) continue;
                float k = 1f / z, x = RoadX(k) + o.lat * k, y = VPy + span * k;
                if (x < -120f * k || x > VW + 120f * k) continue;
                float shade = Mathf.Lerp(sh * 1.35f, sh, Smooth(k * 2f));
                rcA = a * Smooth((k - 0.05f) / 0.05f);
                if (o.kind == 0)
                {   // a marker post with a lamp
                    At(k, x, y);
                    Rc(zfx - 1.2f, zfy - 20f, 2.4f, 20f, Mul(K(0xc8c4d8), sh * 1.3f)); Rc(zfx - 1.2f, zfy - 13f, 2.4f, 4f, K(0xe8362a));
                    Rc(zfx - 1.8f, zfy - 23f, 3.6f, 3.6f, glow); Rc(zfx - 4.5f, zfy - 26f, 9f, 9f, A(glow, 0.16f));
                }
                else if (o.kind == 9)
                {
                    zm = pushZ; zfx = vpx; zfy = VPy;
                    float w = (150f + 90f * Hs(o.seed * 4.3f)) * k, h = (15f + 12f * Hs(o.seed * 7.1f)) * k;
                    Tex(duneTex, x - w / 2f, y - h, w, h * 1.04f, new Rect(0f, 0f, 1f, 1f), 1f);
                }
                else
                {
                    At(k * (o.kind <= 2 ? 3.1f + Hs(o.seed) * 0.8f : 2.3f), x, y);
                    switch (o.kind)
                    {
                        case 1: case 2: Saguaro(zfx, zfy, 15f + Hs(o.seed * 2f) * 7f, shade, o.seed); break;
                        case 3: RockPile(zfx, zfy, shade, o.seed); break;
                        case 4: PricklyPear(zfx, zfy, shade); break;
                        case 5: Bush(zfx, zfy, shade, o.seed); break;
                        case 6: DeadTree(zfx, zfy, shade); break;
                        default: RockPile(zfx, zfy, shade, o.seed); break;
                    }
                }
                rcA = 1f;
            }
            soft = false; rcA = 1f; zm = 1f;
        }

        /// <summary>A soft band of dust along the horizon. The farther it hangs, the thinner and lower it lies.</summary>
        void Veil(Color haze, float z, float a)
        {
            float zk = zm, fx = zfx, fy = zfy; zm = 1f;
            float h = 5f + 22f / z, below = 42f / z;
            for (int j = 0; j < 6; j++) { float f = 1f - j / 6f; Rc(-1f, VPy - h * f, VW + 2f, h * f + below * f, A(haze, 0.045f * a)); }
            zm = zk; zfx = fx; zfy = fy;
        }

        Texture2D duneTex;
        /// <summary>One low dune: lit on the crest, falling into shadow, with a dithered pixel edge between the tones.</summary>
        void BuildDune()
        {
            const int W = 128, H = 20;
            var b = new Color32[W * H];
            Color crest = K(0x8a3f62), body = K(0x55284f), foot = K(0x3a1a46);
            for (int x = 0; x < W; x++)
            {
                float u = x / (W - 1f), top = Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Pow(u, 0.8f)), 1.4f) * (H - 2);
                for (int y = 0; y < H; y++)
                {
                    float f = top <= 0.01f ? 2f : (top - y) / Mathf.Max(3f, top);                       // 0 on the crest, 1 at the foot
                    float di = ((x * 2 + y * 3) & 3) / 4f * 0.22f;
                    Color c = f + di < 0.3f ? crest : (f + di < 0.72f ? body : foot);
                    c.a = y <= top ? Mathf.Clamp01((y + 1) / 3f) * (y == 0 ? 0.6f : 1f) : 0f;
                    b[y * W + x] = c;
                }
            }
            duneTex = new Texture2D(W, H, TextureFormat.RGBA32, true) { filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp };
            duneTex.SetPixels32(b); duneTex.Apply();
        }

        // ---------------- the plane that greets him ----------------

        const string Greet1 = "WELCOME, OUTSIDER,", Greet2 = "TO THE WORLD OF RACING";
        const int PlaneW = 80, PlaneH = 50, ClothW = 156, ClothH = 38, ArtUp = 4;      // sizes in the cutscene's own pixels; the textures hold ArtUp dots for each
        const float HitchX = 3f, HitchY = 25f;                                          // where the ropes are tied to the plane's tail
        Texture2D planeTex, clothTex; bool planeArt;

        // 5x7 capitals, one string per letter, rows from the top
        static readonly System.Collections.Generic.Dictionary<char, string> font57 = new System.Collections.Generic.Dictionary<char, string>
        {
            { 'A', ".###.#...##...#######...##...##...#" }, { 'C', ".####" + "#...." + "#...." + "#...." + "#...." + "#...." + ".####" },
            { 'D', "####.#...##...##...##...##...#####." }, { 'E', "######....#....####.#....#....#####" },
            { 'F', "######....#....####.#....#....#...." }, { 'G', ".#####....#....#..###...##...#.###." },
            { 'H', "#...##...##...#######...##...##...#" }, { 'I', "#####..#....#....#....#....#..#####" },
            { 'L', "#....#....#....#....#....#....#####" }, { 'M', "#...###.###.#.##.#.##...##...##...#" },
            { 'N', "#...###..###..##.#.##..###..###...#" }, { 'O', ".###.#...##...##...##...##...#.###." },
            { 'R', "####.#...##...#####.#.#..#..#.#...#" }, { 'S', ".#####....#.....###.....#....#####." },
            { 'T', "#####..#....#....#....#....#....#.." }, { 'U', "#...##...##...##...##...##...#.###." },
            { 'W', "#...##...##...##.#.##.#.###.###...#" }, { ',', "......................##...#...#..." }, { ' ', "..................................." }
        };

        /// <summary>How wide a line of the pixel letters is: five dots a letter and one between them.</summary>
        static int TextW(string s) => s.Length * 6 - 1;

        /// <summary>Turns a small picture, drawn from the top row down, into a texture with hard-edged dots: crisp close up, smooth while it glides.</summary>
        static Texture2D Blow(Color32[] lo, int w, int h)
        {
            int W = w * ArtUp, H = h * ArtUp;
            var hi = new Color32[W * H];
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) hi[(H - 1 - y) * W + x] = lo[(y / ArtUp) * w + x / ArtUp];
            var tx = new Texture2D(W, H, TextureFormat.RGBA32, true) { filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp };
            tx.SetPixels32(hi); tx.Apply();
            return tx;
        }

        /// <summary>
        /// The little plane. A picture at Resources/Intro/plane.bytes (a PNG with a clear background, 8:5, nose to the right, the tail's rope ring 4% in from the left and half-way down)
        /// takes the place of the one drawn here, pilot and all.
        /// </summary>
        void BuildPlane()
        {
            var ta = Resources.Load<TextAsset>("Intro/plane");
            if (ta != null)
            {
                var t2 = new Texture2D(2, 2, TextureFormat.RGBA32, true);
                if (t2.LoadImage(ta.bytes)) { t2.filterMode = FilterMode.Trilinear; t2.wrapMode = TextureWrapMode.Clamp; planeTex = t2; planeArt = true; return; }
            }
            var lo = new Color32[PlaneW * PlaneH];
            void Put(int x, int y, Color c) { if (x >= 0 && x < PlaneW && y >= 0 && y < PlaneH) lo[y * PlaneW + x] = c; }
            void Ball(float cx, float cy, float rx, float ry, Color c)
            {
                for (int y = 0; y < PlaneH; y++) for (int x = 0; x < PlaneW; x++) { float u = (x + 0.5f - cx) / rx, v = (y + 0.5f - cy) / ry; if (u * u + v * v <= 1f) Put(x, y, c); }
            }
            Color ink = K(0x1c1030), red = K(0xd8242e), redHi = K(0xff5a4a), redLo = K(0x96162e), cream = K(0xfff1d6), creamLo = K(0xd9bfae);
            Color silver = K(0xb8bfd0), silverHi = K(0xeef2fa), silverLo = K(0x7a8099), skin = K(0xf0b088), skinLo = K(0xc98460), hat = K(0x6b4630), hatHi = K(0x8f6244);

            // wheels under the belly
            foreach (int wx in new[] { 45, 59 })
            {
                for (int y = 36; y < 43; y++) { Put(wx, y, silverLo); Put(wx + 1, y, silver); }
                Ball(wx + 0.5f, 44f, 3.8f, 3.8f, K(0x565071)); Ball(wx + 0.5f, 44f, 2f, 2f, silverHi);
            }
            // the tail fin, a rounded triangle leaning back
            for (int y = 8; y < 26; y++)
            {
                float f = (y - 8) / 18f; int x0 = Mathf.RoundToInt(Mathf.Lerp(3f, 5f, f)), x1 = Mathf.RoundToInt(Mathf.Lerp(8f, 21f, f));
                for (int x = x0; x < x1; x++) Put(x, y, x == x0 ? redHi : (x > x1 - 3 ? redLo : red));
            }
            // the pilot sits behind a small windscreen; the body is drawn over his lap
            for (int y = 16; y < 24; y++) for (int x = 33; x < 44; x++) Put(x, y, hat);                          // leather jacket
            for (int y = 15; y < 18; y++) for (int x = 32; x < 43; x++) Put(x, y, y == 15 ? K(0xffd84a) : K(0xf0a82a));   // scarf round his neck
            Ball(38.5f, 9.5f, 6f, 6.3f, skin);
            for (int y = 11; y < 16; y++) for (int x = 33; x < 37; x++) Put(x, y, skinLo);
            for (int y = 2; y < 16; y++) for (int x = 31; x < 45; x++)
                {
                    float u = (x + 0.5f - 38f) / 6.8f, v = (y + 0.5f - 9f) / 7f;
                    if (u * u + v * v <= 1f && (y < 7 || x < 36 && y < 13)) Put(x, y, y < 4 ? hatHi : hat);                // flying cap with an ear flap
                }
            for (int x = 32; x < 45; x++) Put(x, 7, ink);                                                                   // goggles on their strap
            for (int y = 6; y < 11; y++) for (int x = 39; x < 45; x++) Put(x, y, y == 6 || y == 10 || x == 39 || x == 44 ? ink : (x + y < 49 ? K(0xd8f4ff) : K(0x5fc0ea)));
            Put(45, 10, skin); Put(45, 11, skin); Put(44, 11, skin); for (int x = 40; x < 44; x++) Put(x, 13, K(0x8a3a30)); Put(44, 12, K(0x8a3a30));     // nose and a grin
            // the windscreen
            for (int y = 12; y < 21; y++) { int x0 = 47 + (y - 12) / 3; for (int x = x0; x < x0 + 3; x++) Put(x, y, x == x0 ? silverHi : K(0x9fdcf2)); }
            // the body: slim at the tail, fat at the front
            for (int x = 4; x < 58; x++)
            {
                float hh = Mathf.Lerp(3f, 11f, Smooth((x - 2f) / 42f)), cy = 25.5f + 2.5f * Smooth(x / 50f);
                for (int y = 0; y < PlaneH; y++)
                {
                    float v = (y + 0.5f - cy) / hh;
                    if (Mathf.Abs(v) > 1f) continue;
                    if (x >= 32 && x <= 46 && v < -0.62f) { if (v > -0.8f) Put(x, y, ink); continue; }                       // the cockpit's rim
                    float di = ((x + y) & 1) * 0.12f;
                    bool band = x >= 18 && x < 23;
                    Color c = v + di < -0.55f ? (band ? K(0xffffff) : redHi) : (v + di < 0.45f ? (band ? cream : red) : (band ? creamLo : redLo));
                    Put(x, y, c);
                }
            }
            // the engine cowling: silver, riveted, with a dark mouth
            for (int x = 56; x < 72; x++)
            {
                float hh = x < 58 ? 11.2f : 12.4f - Mathf.Pow((x - 58f) / 14f, 3f) * 2.4f, cy = 28f;
                for (int y = 0; y < PlaneH; y++)
                {
                    float v = (y + 0.5f - cy) / hh;
                    if (Mathf.Abs(v) > 1f) continue;
                    float di = ((x + y) & 1) * 0.12f;
                    Put(x, y, x == 56 || x == 63 ? silverLo : (v + di < -0.5f ? silverHi : (v + di < 0.4f ? silver : silverLo)));
                }
            }
            for (int i = 0; i < 4; i++) { Put(59, 20 + i * 5, ink); Put(66, 20 + i * 5, ink); }
            Ball(71f, 28f, 3.2f, 8.6f, ink); Ball(71.6f, 28f, 2.2f, 7f, K(0x3a3350)); Ball(73f, 28f, 2.6f, 2.8f, K(0xffc23a));      // and a yellow hub
            // the near wing sweeps down towards us
            for (int y = 28; y < 42; y++)
            {
                float f = (y - 28) / 13f; int x0 = Mathf.RoundToInt(Mathf.Lerp(30f, 17f, f)), x1 = Mathf.RoundToInt(Mathf.Lerp(49f, 33f, f));
                for (int x = x0; x < x1; x++) Put(x, y, y == 28 || y == 41 || x == x0 || x == x1 - 1 ? ink : (y < 31 ? creamLo : (y >= 37 && y < 40 ? red : (x > x1 - 4 ? K(0xffffff) : cream))));
            }
            // the small tail wing
            for (int y = 24; y < 29; y++) for (int x = 6 - (y - 24); x < 15 - (y - 24); x++) Put(x, y, y == 28 || y == 24 ? ink : cream);
            // one dark line round everything
            var outl = (Color32[])lo.Clone();
            for (int y = 0; y < PlaneH; y++)
                for (int x = 0; x < PlaneW; x++)
                    if (lo[y * PlaneW + x].a == 0 && ((x > 0 && lo[y * PlaneW + x - 1].a > 0) || (x < PlaneW - 1 && lo[y * PlaneW + x + 1].a > 0) || (y > 0 && lo[(y - 1) * PlaneW + x].a > 0) || (y < PlaneH - 1 && lo[(y + 1) * PlaneW + x].a > 0)))
                        outl[y * PlaneW + x] = ink;
            planeTex = Blow(outl, PlaneW, PlaneH);
        }

        /// <summary>The cloth: white, a little torn at the corners, with the greeting on it in two lines.</summary>
        void BuildCloth()
        {
            var lo = new Color32[ClothW * ClothH];
            Color ink = K(0x1c1030), white = K(0xfffaf0), grey = K(0xe2d8dc), hem = K(0xc9bcc8);
            bool In(int x, int y)
            {
                if (x < 0 || y < 0 || x >= ClothW || y >= ClothH) return false;
                int r = Mathf.Min(y, ClothH - 1 - y);
                if (r < 9 && x < (int)(Hs(y * 1.7f) * 5f) * (9 - r) / 9 + (r < 4 ? 2 : 0)) return false;                       // frayed at the loose end ...
                if (r < 4 && ClothW - 1 - x < (int)(Hs(y * 2.9f + 4f) * 3f)) return false;                                     // ... and a little where it is tied
                return !((x == 11 || x == 12) && y > ClothH - 5) && !(x == 7 && y < 4);
            }
            for (int y = 0; y < ClothH; y++)
                for (int x = 0; x < ClothW; x++)
                    if (In(x, y))
                    {
                        bool rim = !In(x - 1, y) || !In(x + 1, y) || !In(x, y - 1) || !In(x, y + 1);
                        lo[y * ClothW + x] = rim ? ink : (y > ClothH - 5 ? hem : (x < 6 || x > ClothW - 6 || y > ClothH - 7 + (x & 1) ? grey : white));
                    }
            void Line(string s, int y0)
            {
                int x0 = (ClothW - TextW(s)) / 2;
                for (int i = 0; i < s.Length; i++)
                {
                    string g = font57[s[i]];
                    for (int n = 0; n < 35; n++) if (g[n] == '#') lo[(y0 + n / 5) * ClothW + x0 + i * 6 + n % 5] = ink;
                }
            }
            Line(Greet1, 9); Line(Greet2, 20);
            clothTex = Blow(lo, ClothW, ClothH);
        }

        const float PlaneIn = 1.0f;        // seconds after he has come into the arena
        const float FastV = 125f, SlowV = 34f, SlowAt = 1.7f, FastAt = 7.2f, Shift = 0.9f;

        /// <summary>How far the plane has flown: briskly in, slowly while the whole banner is in the picture, briskly out, with no jump in speed.</summary>
        static float Flown(float b)
        {
            float Ramp(float x) => x <= 0f ? 0f : (x < 1f ? x * x * x - x * x * x * x * 0.5f : x - 0.5f);
            return FastV * b + (FastV - SlowV) * Shift * (Ramp((b - FastAt) / Shift) - Ramp((b - SlowAt) / Shift));
        }

        /// <summary>A little plane flies past high over the track, left to right, towing its greeting behind it on two ropes. b = seconds since it set off.</summary>
        void Plane(float b)
        {
            if (b <= 0f) return;
            if (planeTex == null) BuildPlane();
            if (clothTex == null) BuildCloth();
            float px = Flown(b) - PlaneW, py = 1f + Mathf.Sin(b * 1.7f) * 1.1f;
            const float Rope = 24f;
            float hx = px + HitchX, hy = py + HitchY, cx = hx - Rope - ClothW, top = 25f - ClothH / 2f + Mathf.Sin(b * 1.7f - 0.8f) * 0.9f;
            if (cx > VW) return;
            soft = true;
            // the cloth ripples: narrow strips ride a wave that runs back from the ropes and swells towards the loose end
            const int Strip = 2;
            float Wave(float x) { float d = ClothW - x; return Mathf.Sin(b * 5f - d * 0.062f) * (0.5f + 2.1f * d / ClothW); }
            for (int x = 0; x < ClothW; x += Strip)
            {
                if (cx + x > VW || cx + x + Strip < 0f) continue;
                float slope = Wave(x + 3f) - Wave(x - 3f);
                Tex(clothTex, cx + x, top + Wave(x), Strip, ClothH, new Rect(x / (float)ClothW, 0f, Strip / (float)ClothW, 1f), 0.96f + 0.12f * Mathf.Clamp(slope, -1f, 0.33f));
            }
            // the two ropes from the cloth's corners meet, and one goes on to the tail
            float jx = hx - 7f, jy = hy + Mathf.Sin(b * 1.7f - 0.3f) * 0.4f; Color rope = K(0xe8dcc8);
            void Rp(float x0, float y0, float x1, float y1)
            {
                int n = Mathf.CeilToInt(Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0)) * 2f);
                for (int i = 0; i <= n; i++) Rc(Mathf.Lerp(x0, x1, i / (float)n) - 0.35f, Mathf.Lerp(y0, y1, i / (float)n) - 0.35f, 0.7f, 0.7f, rope);
            }
            Rp(cx + ClothW - 2f, top + Wave(ClothW) + 2f, jx, jy); Rp(cx + ClothW - 2f, top + Wave(ClothW) + ClothH - 3f, jx, jy); Rp(jx, jy, hx, hy);
            // his scarf streams out behind him
            if (!planeArt)
                for (int i = 0; i < 9; i++)
                {
                    float w = Mathf.Sin(b * 11f - i * 0.75f) * (0.3f + i * 0.24f), sx = px + 31f - i * 1.9f, sy = py + 14.5f + w - i * 0.15f;
                    Rc(sx - 0.5f, sy - 0.8f, 2.9f, 4.4f, K(0x1c1030)); Rc(sx, sy, 2.2f, 2.8f, (i & 1) == 0 ? K(0xffd84a) : K(0xf0a82a));
                }
            Tex(planeTex, px, py, PlaneW, PlaneH, new Rect(0f, 0f, 1f, 1f), 1f);
            // the propeller is a blur with a blade flickering in it
            float pr = Mathf.Abs(Mathf.Sin(b * 31f)) * 13f;
            Rc(px + 74.5f, py + 14f, 2f, 28f, new Color(0.9f, 0.95f, 1f, 0.28f)); Rc(px + 74.8f, py + 28f - pr, 1.4f, pr * 2f, A(K(0x6b4630), 0.8f));
            soft = false;
        }

        // The turning car: 49 frames in a 7x7 grid of 256 px cells, 43 px to the metre. Yaw 90 is side-on with the nose to the right, 0 is straight on from behind.
        // Frames 0-28 go from 90 to 20 in steps of 2.5 degrees, 28-48 from 20 to 0 a degree at a time. The car's centre on the ground is at the same pixel in every frame,
        // so nothing hops when the frame changes, and two neighbouring frames are blended for the angles in between.
        const float DriveS = 0.5f, DrivePx = 256f / 6f, PivX = 128f, PivY = 204.8f;
        const int DriveCols = 7, DriveFrames = 49;

        static float DriveFrame(float yaw) => yaw >= 20f ? (90f - Mathf.Min(yaw, 90f)) / 2.5f : 28f + (20f - Mathf.Max(yaw, 0f));

        /// <summary>Draws the racecar with its ground centre at (px, py), at scale S, turned to yaw.</summary>
        void DriveSprite(float px, float py, float S, float yaw, float shade, float alpha = 1f)
        {
            var tex = DriveTexture();
            if (tex == null) return;
            float ff = DriveFrame(yaw); int f0 = Mathf.Min(DriveFrames - 1, (int)ff); float mix = ff - f0;
            for (int i = 0; i < 2; i++)
            {
                int f = Mathf.Min(DriveFrames - 1, f0 + i);
                if (i == 1 && mix < 0.02f) break;
                texA = alpha * (i == 0 ? 1f : mix);
                Tex(tex, px - PivX * S, py - PivY * S, 256f * S, 256f * S, new Rect((f % DriveCols) / (float)DriveCols, 1f - (f / DriveCols + 1) / (float)DriveCols, 1f / DriveCols, 1f / DriveCols), shade);
            }
            texA = 1f;
        }

        /// <summary>Where a point on the car (metres: x to its left, y up, z forward from its centre on the ground) lands on screen for the pose DriveSprite draws.</summary>
        static Vector2 OnCar(float px, float py, float S, float yaw, float x, float y, float z)
        {
            float a = yaw * Mathf.Deg2Rad, sa = Mathf.Sin(a), ca = Mathf.Cos(a);
            float right = -x * ca + z * sa, away = x * sa + z * ca;
            return new Vector2(px + right * DrivePx * S, py - (y * 0.9925f + away * 0.1219f) * DrivePx * S);      // the sprites look down 7 degrees
        }

        Texture2D driveTex; bool driveTried;

        Texture2D DriveTexture()
        {
            if (driveTried) return driveTex;
            driveTried = true;
            var ta = Resources.Load<TextAsset>("Intro/drive");
            if (ta == null) return null;
            var t2 = new Texture2D(2, 2, TextureFormat.RGBA32, true);
            if (!t2.LoadImage(ta.bytes)) return null;
            t2.filterMode = FilterMode.Trilinear; t2.wrapMode = TextureWrapMode.Clamp;      // smooth when it shrinks into the distance
            driveTex = t2;
            return driveTex;
        }

        void DriveCar(float tod, float gy0)
        {
            float turn = Smooth((t - 32f) / 1.15f);
            float du = t - 32f, k = 1f / (1f + CarGap(du)), tau = Mathf.Max(0f, du - 0.45f);
            float weave = Mathf.Sin(du * 0.9f) * Smooth((du - 2.5f) / 1.5f) * (1f - Smooth((du - 6f) / 2f));      // he takes the empty road with a lazy sway
            float px = RoadX(k) + weave * 5f * k, py = VPy + (gy0 - VPy) * k;
            float yaw = Mathf.Lerp(90f, 15f * k * (vpx - roadX) / 100f + 2f + 2f * weave, turn);   // while the road still leans away we see a little of his right side
            float dShade = 1f - 0.88f * Smooth((0.34f - k) / 0.12f);                          // it rolls into the dark tunnel
            float S = DriveS * k;
            float high = 1f - Smooth(DriveFrame(yaw) / 17f);                                  // the camera sinks from the parked car's height to road level over the first 17 frames
            px += SideDX * high;                                                       // starts exactly where the parked car stood
            soft = true;
            float wid = (4.6f * Mathf.Sin(yaw * Mathf.Deg2Rad) + 1.8f * Mathf.Cos(yaw * Mathf.Deg2Rad)) * DrivePx * S;
            Rc(px - wid / 2f, py - 1f * k, wid, Mathf.Max(1f, 3f * k), new Color(0f, 0f, 0f, 0.28f * dShade));
            float bob = Mathf.Sin(tau * 7f) * 0.35f * k * Mathf.Exp(-tau * 0.7f);              // one soft heave of the springs as he pulls away
            float y = py + Mathf.Lerp(0f, SideDY, high) + bob;
            DriveSprite(px, y, S, yaw, dShade, Smooth((t - 32f) / 0.12f));
            if (turn < 0.16f)
            {   // the driver stays in the window, which slides along with the body, until it swings out of sight
                float a = 1f - Smooth(turn / 0.16f); Vector2 win = OnCar(0f, 0f, S, yaw, -0.8f, 1f, 0.05f) - OnCar(0f, 0f, S, 90f, -0.8f, 1f, 0.05f);
                if (HeroHd() != null) { texA = a; Cell(HeroHd(), "driver", 0, px - 1.5f - SideDX + win.x, gy0 - 15f + win.y + y - py - SideDY, false, Mathf.Lerp(1f, 0.55f, tod / 2f)); texA = 1f; }
                else { Rc(px - 1f, gy0 - 23f, 5f, 5f, A(K(0xffb594), a)); Rc(px - 2f, gy0 - 25f, 7f, 3f, A(K(0xf2e44c), a)); }
            }
            if (dShade > 0.3f) RearFx(px, y, S, yaw, 0.85f, Smooth((turn - 0.6f) / 0.4f) * dShade);
            soft = false;
        }

        const float SideDX = 0.25f, SideDY = -5.1f;                                         // lines the side frame's wheels up with the parked car's

        /// <summary>
        /// Brings the car's tail to life: the lamps glow, the twin exhausts crackle with little flames and puff smoke.
        /// The pose is the one given to DriveSprite. rev 0..1 is how hard it is revving.
        /// </summary>
        void RearFx(float px, float py, float S, float yaw, float rev, float fade)
        {
            float T = Time.unscaledTime;
            float u = Mathf.Max(S, 0.08f);
            float glow = (0.75f + 0.25f * Mathf.Sin(T * 5f)) * (0.5f + 0.5f * rev) * fade;
            Vector2 a = OnCar(px, py, S, yaw, 0.7f, 0.76f, -2.18f), b = OnCar(px, py, S, yaw, -0.7f, 0.76f, -2.18f);
            float x0 = Mathf.Min(a.x, b.x), wd = Mathf.Abs(a.x - b.x), my = (a.y + b.y) / 2f;
            for (int i = 1; i <= 3; i++) Rc(x0 - i * 2f * S, my - i * 3f * S, wd + i * 4f * S, i * 6f * S, new Color(1f, 0.1f, 0.1f, 0.07f * glow));      // the tail strip's halo
            // exhaust: a flame pops out of one pipe then the other; the harder it revs the bigger and quicker
            for (int side = 0; side < 2; side++)
            {
                Vector2 e = OnCar(px, py, S, yaw, side == 0 ? 0.4f : -0.4f, 0.3f, -2.48f);
                float cx = e.x, cy = e.y;
                float rate = 5f + 7f * rev;
                float cyc = T * rate + side * 0.5f, id = Mathf.Floor(cyc), age = cyc - id;
                float h = Hs(id * 3.3f + side * 7.7f);
                bool pop = h < 0.45f + 0.5f * rev;
                if (pop && age < 0.45f)
                {
                    float w = (1.8f + 2.4f * rev + 1.2f * h) * u * 2f * (1f - age * 1.5f);          // a small round flare at the lip, brightest at its heart
                    float al = (1f - age * 2.1f) * fade;
                    Rc(cx - w / 2f, cy - w / 4f, w, Mathf.Max(1f, w / 2f), new Color(1f, 0.5f, 0.08f, 0.85f * al));
                    Rc(cx - w / 4f, cy - w / 2f, Mathf.Max(1f, w / 2f), w, new Color(1f, 0.5f, 0.08f, 0.85f * al));
                    Rc(cx - w / 5f, cy - w / 5f, Mathf.Max(1f, w * 0.4f), Mathf.Max(1f, w * 0.4f), new Color(1f, 0.96f, 0.65f, al));
                }
                // smoke: puffs grow as they come towards us and drift up, fading
                for (int i = 0; i < 4; i++)
                {
                    float a2 = (T * (1.1f + 0.5f * rev) + i * 0.25f + side * 0.12f) % 1f;
                    float sz = (2f + 8f * a2) * u * 2f;
                    Rc(cx - sz / 2f + Mathf.Sin(a2 * 6f + i + side) * u * 2f, cy - a2 * 7f * u * 2f - sz / 2f + 2f, sz, sz * 0.8f, new Color(0.78f, 0.74f, 0.8f, 0.3f * (1f - a2) * fade * (0.5f + 0.5f * rev)));
                }
            }
        }

        void DriveDust(float tod, float gy0)
        {
            Color d = Pal(duneFar, tod);
            soft = true;
            for (int i = 0; i < 18; i++)
            {
                float slot = Mathf.Floor(t / 0.07f) - i, tt = slot * 0.07f, age = t - tt;                // every puff is left where the car was, so it falls behind as the camera follows
                if (tt < 32.3f) break;
                float at = CamDist(tt - 32f) + CarGap(tt - 32f), speed = (CamDist(tt - 31.95f) + CarGap(tt - 31.95f) - at) / 0.05f;
                float depth = 1f + at - camDist;
                if (depth < 0.45f) continue;
                float k = 1f / depth, f = age / 1.3f, sz = (3f + f * 12f) * k;
                float px = RoadX(k) + (Hs(slot * 3.1f) - 0.5f) * 26f * k, py = VPy + (gy0 - VPy) * k;
                Rc(px - sz / 2f, py - 2f * k - f * 8f * k - sz / 2f, sz, sz, A(d, 0.42f * (1f - f) * Mathf.Clamp01(speed)));
            }
            soft = false;
        }

        // ---------------- tools that pop out ----------------

        const string ToolPal = "sSwWrykt";
        static readonly string[] toolShovel =
        {
            "........WW", ".......Ww.", "......Ww..", ".....Ww...", "....Ww....", "..ssw.....", ".sSss.....", "sSsss.....", "sSss......", ".ss......."
        };
        static readonly string[] toolLug =
        {
            "s........s", ".s......s.", "..s....s..", "...s..s...", "....ss....", "....ss....", "...s..s...", "..s....s..", ".s......s.", "s........s"
        };
        static readonly string[] toolSpanner =
        {
            "..ss.ss...", "..s...s...", "..ss.ss...", "...sSs....", "....sS....", "....sS....", ".....sS...", ".....sS...", "......sS..", "......ss.."
        };
        static readonly string[] toolSpray =
        {
            "....yy....", "...kkkk...", "..rrrrrr..", "..rWWWWr..", "..rrrrrr..", "..rWrrWr..", "..rrrrrr..", "..ssssss..", "..ssssss..", "..SSSSSS.."
        };
        static readonly string[] toolBulb =
        {
            "...yyyy...", "..yyyyyy..", "..yywwyy..", "..yyyyyy..", "...yyyy...", "...ssss...", "...SsSs...", "...ssss...", "....SS....", ".........."
        };

        Color ToolColor(char c)
        {
            switch (c)
            {
                case 's': return K(0xc4cad6); case 'S': return K(0x6a7284); case 'w': return K(0xb07a3a); case 'W': return K(0x7a4f24);
                case 'r': return K(0xe8362a); case 'y': return K(0xffd23a); case 'k': return K(0x1a141f);
            }
            return Color.clear;
        }

        void DrawTool(string[] ic, float cx, float cy, float scale, float age)
        {
            float pop = age < 0.4f ? 1f + 0.4f * Mathf.Sin(age / 0.4f * Mathf.PI) * (1f - age / 0.4f) + Mathf.Sin(age / 0.4f * Mathf.PI * 0.5f) * 0f : 1f;
            float s = scale * (age < 0.4f ? Ease(age / 0.25f) * (1f + 0.35f * Mathf.Sin(Mathf.Clamp01(age / 0.4f) * Mathf.PI)) : 1f);
            float w = ic[0].Length * s, h = ic.Length * s;
            float x0 = cx - w / 2f, y0 = cy - h / 2f - Mathf.Sin(age * 5f) * 0.8f;
            Color ink = new Color(0.1f, 0.07f, 0.16f, 0.9f);
            for (int r = 0; r < ic.Length; r++)
                for (int c = 0; c < ic[r].Length; c++)
                    if (ic[r][c] != '.')
                    {
                        float px = x0 + c * s, py = y0 + r * s;
                        Rc(px - s * 0.5f, py, s * 2f, s, ink); Rc(px, py - s * 0.5f, s, s * 2f, ink);
                    }
            for (int r = 0; r < ic.Length; r++)
                for (int c = 0; c < ic[r].Length; c++)
                    if (ic[r][c] != '.') Rc(x0 + c * s, y0 + r * s, s, s, ToolColor(ic[r][c]));
            if (age < 0.35f)
                for (int i = 0; i < 6; i++)                                   // a little burst of sparkle as it pops out
                {
                    float an = i * 1.047f + 0.5f, d = (4f + age * 40f) * scale;
                    Rc(cx + Mathf.Cos(an) * d, cy + Mathf.Sin(an) * d, 1.5f, 1.5f, new Color(1f, 0.95f, 0.6f, 1f - age / 0.35f));
                }
        }

        /// <summary>The tool he is using pops out beside his hands (a shovel to dig, then a lug wrench, a spanner, a spray can and a bulb).</summary>
        void DrawTools(float hx, float gy)
        {
            string[] ic = null; float t0 = 0f, t1 = 0f;
            if (t >= 19.4f && t < 21.9f) { ic = toolLug; t0 = 19.4f; t1 = 21.9f; }
            else if (t >= 22.0f && t < 24.2f) { ic = toolSpanner; t0 = 22.0f; t1 = 24.2f; }
            else if (t >= 24.4f && t < 28.0f) { ic = toolSpray; t0 = 24.4f; t1 = 28.0f; }
            else if (t >= 28.1f && t < 28.9f) { ic = toolBulb; t0 = 28.1f; t1 = 28.9f; }
            if (ic == null) return;
            float age = t - t0, left = t1 - t;
            float fade = Mathf.Clamp01(left / 0.2f);
            float s = 1.5f * (0.5f + 0.5f * fade);
            DrawTool(ic, hx + 17f, gy - 36f - (1f - fade) * 6f, s, age);
        }

        static float carX0(float wx, float cam) => wx - cam;

        /// <summary>The tournament entrance: two steel pylons with a lit crossbeam, a hanging banner, flags, floodlights and a grandstand on each side.</summary>
        float bannerA = 1f, cheer = 0.3f, pushZ = 1f, roadA;
        int startLit; bool startGreen;
        void Gantry(float x, float gy, float tod, float lit = 0f)
        {
            float T = Time.unscaledTime;
            float sh = Mathf.Lerp(1f, 0.6f, tod / 2f);
            Color steelDk = Mul(K(0x2b2d44), sh), steel = Mul(K(0x5a6283), sh), steelHi = Mul(K(0x8b94b8), sh), dark = K(0x15101f);
            Color pink = K(0xff3b6b), gold = K(0xffd166), orange = K(0xff8a3a), hazY = Mul(K(0xf5c33a), sh);
            const float PH = 84f, PW = 14f;                                         // pylon height and width
            float PX = RoadHW + PW / 2f;                                    // the pylons stand just outside the road edges

            // the glow of the arena over the horizon behind it
            if (lit > 0.01f)
                for (int k = 0; k < 3; k++)
                    for (int j = -24; j < 24; j += 3)
                    {
                        float w = (170f - k * 36f) * Mathf.Sqrt(1f - (j / 24f) * (j / 24f));
                        Rc(x - w / 2f, gy - 58f + j * (1f - k * 0.25f), w, 3, A(k == 0 ? pink : (k == 1 ? orange : gold), 0.045f * lit));
                    }

            Stands(x, gy, sh, lit);

            // the two pylons: dark frame, lighter face, X-braced truss, lit windows, hazard-striped plinth, flood lights on top
            for (int side = -1; side <= 1; side += 2)
            {
                float px = side < 0 ? x - PX - PW / 2f : x + PX - PW / 2f;
                Rc(px - 2f, gy - 7f, PW + 4f, 7, steelDk);
                for (int i = 0; i < (int)((PW + 4f) / 3f); i++) Rc(px - 2f + i * 3f, gy - 6f, 2, 5, (i & 1) == 0 ? hazY : dark);
                Rc(px, gy - PH, PW, PH - 7f, steelDk);
                Rc(px + 2f, gy - PH + 2f, PW - 4f, PH - 11f, steel);
                Rc(px + 2f, gy - PH + 2f, 1, PH - 11f, steelHi);
                for (int seg = 0; seg < 6; seg++)                                    // X braces
                {
                    float sy = gy - PH + 3f + seg * 12f;
                    for (int k = 0; k < 10; k++)
                    {
                        Rc(px + 3f + k, sy + k * 1.05f, 1, 1, steelDk);
                        Rc(px + PW - 4f - k, sy + k * 1.05f, 1, 1, steelDk);
                    }
                    Rc(px + 2f, sy + 11f, PW - 4f, 1, steelDk);
                    if (seg % 2 == 0) Rc(px + PW / 2f - 1f, sy + 3f, 2, 3, lit > 0.01f ? A(gold, 0.55f + 0.45f * lit) : K(0x3a3d5a));
                }
                // floodlight cluster
                Rc(px - 3f, gy - PH - 6f, PW + 6f, 5, steelDk); Rc(px - 3f, gy - PH - 6f, PW + 6f, 1, steelHi);
                for (int i = 0; i < 4; i++)
                {
                    float fl = lit > 0.01f ? (0.8f + 0.2f * Mathf.Sin(T * 9f + i + side)) : 0f;
                    Rc(px - 2f + i * 5f, gy - PH - 5f, 4, 3, Color.Lerp(K(0x6a6f8a), Color.white, fl));
                }
                // tall flagpole with a waving chequered flag
                float fpx = px + PW / 2f;
                Rc(fpx, gy - PH - 36f, 1, 30, steelHi);
                Rc(fpx - 1f, gy - PH - 38f, 3, 2, gold);
                for (int c = 0; c < 16; c++)
                {
                    float amp = c / 15f;
                    float yw = Mathf.Sin(T * 6f - c * 0.55f + side) * 1.6f * amp;
                    for (int r = 0; r < 3; r++)
                        Rc(fpx + 1f + c, gy - PH - 36f + r * 3f + yw, 1, 3, (((c / 3) + r) & 1) == 0 ? Mul(Color.white, sh) : dark);
                }
            }

            // searchlights sweeping the sky from the pylon tops
            if (lit > 0.01f)
                for (int k = 0; k < 2; k++)
                {
                    float sway = Mathf.Sin(T * 1.3f + k * 2.4f) * 26f;
                    float bx = k == 0 ? x - PX : x + PX;
                    for (int r = 0; r < 34; r++)
                    {
                        float yy = gy - PH - 8f - r * 3f;
                        Rc(bx + sway * r / 34f - 1f - r * 0.5f * (k == 0 ? 1f : -1f) * 0.3f, yy, 3f + r * 0.8f, 3, new Color(1f, 0.95f, 0.7f, 0.075f * lit * (1f - r / 36f)));
                    }
                }

            // crossbeam with a chequered top edge, a neon underline and warm lamps
            float by = gy - PH + 2f;
            Rc(x - PX - 6f, by, PX * 2f + 12f, 11, steelDk);
            Rc(x - PX - 6f, by, PX * 2f + 12f, 1, steelHi);
            for (int i = 0; i < (int)((PX * 2f + 12f) / 4f); i++) Rc(x - PX - 6f + i * 4f, by + 1f, 4, 2, (i & 1) == 0 ? Mul(Color.white, sh) : dark);
            Rc(x - PX - 4f, by + 8f, PX * 2f + 8f, 2, pink);
            for (int i = 0; i < 11; i++)
            {
                float fl = lit > 0.01f ? (0.7f + 0.3f * Mathf.Sin(T * 5f + i)) : 0.15f;
                Rc(x - PX + 2f + i * 9f, by + 4f, 4, 3, Color.Lerp(K(0x6a5a3a), K(0xfff2a8), fl));
            }

            // pennant string above the beam
            for (int i = 0; i < 22; i++)
            {
                float px = x - PX + i * 5f;
                float sag = Mathf.Sin(i / 21f * Mathf.PI) * 3f;
                float wv = Mathf.Sin(T * 4f + i * 0.7f) * 0.7f;
                Color pc = (i % 3) == 0 ? K(0xe8362a) : ((i % 3) == 1 ? orange : gold);
                Rc(px, by - 5f + sag, 4, 1, steelHi);
                Rc(px, by - 4f + sag, 3, 2, Mul(pc, sh)); Rc(px + 1f + wv, by - 2f + sag, 1, 2, Mul(pc, sh));
            }

            // the hanging banner
            float ty0 = by + 22f, bw = PX * 2f - 12f, bh = 17f;
            float bx0 = x - bw / 2f;
            Rc(bx0 + 4f, by + 10f, 1, 13, steelHi); Rc(bx0 + bw - 5f, by + 10f, 1, 13, steelHi);       // chains
            {
                // the five start lights hang under the beam: red one after another, then green
                Rc(x - 33f, by + 10f, 66, 11, dark); Rc(x - 33f, by + 10f, 66, 1, steelHi); Rc(x - 33f, by + 20f, 66, 1, pink);
                for (int i = 0; i < 5; i++)
                {
                    bool on = startGreen || i < startLit;
                    Color lc = !on ? K(0x3a1a22) : (startGreen ? K(0x42ff7a) : K(0xff2a2a));
                    Rc(x - 29f + i * 13f, by + 12f, 9, 7, lc);
                    if (on) { Rc(x - 29f + i * 13f + 2f, by + 13f, 3, 2, Color.white); Rc(x - 31f + i * 13f, by + 11f, 13, 9, A(lc, 0.18f)); }
                }
            }
            Rc(bx0, ty0, bw, bh, A(K(0x15101f), 0.95f));
            Rc(bx0, ty0, bw, 1, pink); Rc(bx0, ty0 + bh - 1f, bw, 1, pink); Rc(bx0, ty0, 1, bh, pink); Rc(bx0 + bw - 1f, ty0, 1, bh, pink);
            Rc(bx0 + 2f, ty0 + 2f, bw - 4f, 1, A(gold, 0.5f + 0.5f * lit)); Rc(bx0 + 2f, ty0 + bh - 3f, bw - 4f, 1, A(gold, 0.5f + 0.5f * lit));
            for (int i = 0; i < 6; i++) { Rc(bx0 + 2f + i * 3f, ty0 + 3f, 2, 2, (i & 1) == 0 ? K(0xe8362a) : orange); Rc(bx0 + bw - 4f - i * 3f, ty0 + 3f, 2, 2, (i & 1) == 0 ? gold : orange); }   // stripe ends in the car's colours
            {
                // text is not scaled by the zoom, so map its box and font through it by hand
                float k = zm, zx0 = (bx0 - zfx) * k + zfx, zy0 = (ty0 + 3f - zfy) * k + zfy;
                int fs = capStyle.fontSize; capStyle.fontSize = Mathf.Max(6, Mathf.RoundToInt(fs * k));
                Txt("DUSK TOURNAMENT", zx0, zy0, bw * k, 10f * k, capStyle, new Color(1f, 0.88f, 0.5f, (0.55f + 0.45f * lit) * bannerA * rcA), 0.4f * k);
                capStyle.fontSize = fs;
            }
        }

        // ---------------- the grandstands ----------------

        // The spectators are drawn from a small sprite sheet: one row per person, three frames per row (0 sitting, 1 both arms up, 2 waving one arm).
        // Each frame is CrowdFW x CrowdFH pixels. A sheet at Resources/Intro/crowd.bytes (PNG) replaces the generated one, so a chosen sprite pack can drop straight in.
        Texture2D crowdTex; int crowdVariants; Color32[] crowdPix;
        const int CrowdFW = 16, CrowdFH = 20, CrowdPoses = 3, CrowdTiers = 4, TierH = 11, CrowdCols = 11, CrowdStep = 12, CrowdW = CrowdCols * CrowdStep;

        void BuildCrowd()
        {
            var ta = Resources.Load<TextAsset>("Intro/crowd");
            if (ta != null)
            {
                var t2 = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (t2.LoadImage(ta.bytes) && t2.width == CrowdFW * CrowdPoses && t2.height % CrowdFH == 0)
                {
                    t2.filterMode = FilterMode.Point; t2.wrapMode = TextureWrapMode.Clamp;
                    crowdTex = t2; crowdVariants = t2.height / CrowdFH; crowdPix = t2.GetPixels32();
                    return;
                }
            }
            // generated people: skin, hair style and colour, clothes and a cap or two, each with three poses and a dark outline so they read at a glance
            const int V = 12;
            int W = CrowdFW * CrowdPoses, H = CrowdFH * V;
            var buf = new Color32[W * H];
            Color32 ink = new Color32(0x1a, 0x12, 0x26, 255);
            Color32[] skin = { new Color32(0xf3, 0xc9, 0xa8, 255), new Color32(0xe0, 0xa6, 0x7c, 255), new Color32(0xb7, 0x7a, 0x52, 255), new Color32(0x7f, 0x50, 0x34, 255) };
            Color32[] hairC = { new Color32(0x2a, 0x1c, 0x14, 255), new Color32(0x6b, 0x3a, 0x1c, 255), new Color32(0xd8, 0xa8, 0x40, 255), new Color32(0xc8, 0x4a, 0x2a, 255), new Color32(0x1a, 0x1a, 0x2a, 255), new Color32(0xb8, 0xb8, 0xc4, 255) };
            Color32[] shirtC = { new Color32(0xe8, 0x36, 0x4a, 255), new Color32(0xff, 0xc8, 0x3a, 255), new Color32(0x38, 0xb8, 0xf0, 255), new Color32(0xf2, 0xf2, 0xf2, 255), new Color32(0xff, 0x8a, 0x3a, 255), new Color32(0x4c, 0xc8, 0x6a, 255), new Color32(0xa8, 0x62, 0xf0, 255), new Color32(0x2a, 0x4a, 0xc8, 255) };
            for (int v = 0; v < V; v++)
            {
                float h1 = Hs(v * 3.17f + 1f), h2 = Hs(v * 5.31f + 2f), h3 = Hs(v * 7.13f + 3f), h4 = Hs(v * 2.71f + 4f);
                Color32 sk = skin[(int)(h1 * 4f) % 4], hr = hairC[(int)(h2 * 6f) % 6], sh = shirtC[(v + (int)(h3 * 3f)) % 8];
                Color32 shDk = new Color32((byte)(sh.r * 0.68f), (byte)(sh.g * 0.68f), (byte)(sh.b * 0.68f), 255), hrDk = new Color32((byte)(hr.r * 0.7f), (byte)(hr.g * 0.7f), (byte)(hr.b * 0.7f), 255);
                int style = (int)(h4 * 3f) % 3;                                  // 0 short hair, 1 long hair, 2 cap
                for (int pose = 0; pose < CrowdPoses; pose++)
                {
                    var f = new Color32[CrowdFW * CrowdFH];                      // y = 0 is the top row here
                    System.Action<int, int, int, int, Color32> R = (x, y, w, h, c) => { for (int yy = y; yy < y + h; yy++) for (int xx = x; xx < x + w; xx++) if (xx >= 0 && xx < CrowdFW && yy >= 0 && yy < CrowdFH) f[yy * CrowdFW + xx] = c; };
                    // torso and shoulders
                    R(4, 11, 8, 8, sh); R(4, 11, 8, 1, new Color32((byte)Mathf.Min(255, sh.r + 30), (byte)Mathf.Min(255, sh.g + 30), (byte)Mathf.Min(255, sh.b + 30), 255)); R(10, 12, 2, 7, shDk);
                    if (v % 3 == 0) R(6, 13, 4, 1, new Color32(255, 255, 255, 255));                       // a stripe on some shirts
                    // arms
                    bool upL = pose == 1 || pose == 2, upR = pose == 1;
                    if (upL) { R(2, 4, 2, 8, sh); R(2, 2, 2, 3, sk); } else { R(2, 12, 2, 6, sh); R(2, 17, 2, 2, sk); }
                    if (upR) { R(12, 4, 2, 8, shDk); R(12, 2, 2, 3, sk); } else { R(12, 12, 2, 6, shDk); R(12, 17, 2, 2, sk); }
                    // neck and head
                    R(7, 10, 2, 2, sk);
                    R(5, 4, 6, 6, sk);
                    R(5, 9, 6, 1, new Color32((byte)(sk.r * 0.85f), (byte)(sk.g * 0.85f), (byte)(sk.b * 0.85f), 255));
                    // face: eyes, a mouth that opens when they cheer
                    R(6, 6, 1, 1, ink); R(9, 6, 1, 1, ink);
                    if (pose == 0) R(7, 8, 2, 1, new Color32(0xa0, 0x40, 0x40, 255)); else { R(7, 8, 2, 2, ink); R(7, 9, 2, 1, new Color32(0xe8, 0x50, 0x60, 255)); }
                    // hair
                    if (style == 0) { R(5, 3, 6, 2, hr); R(4, 4, 1, 3, hr); R(11, 4, 1, 3, hr); R(5, 3, 6, 1, hrDk); }
                    else if (style == 1) { R(5, 3, 6, 2, hr); R(4, 4, 2, 9, hr); R(10, 4, 2, 9, hr); R(4, 12, 2, 1, hrDk); R(10, 12, 2, 1, hrDk); }
                    else { R(5, 3, 6, 2, shDk); R(4, 4, 8, 1, sh); R(9, 5, 4, 1, sh); R(4, 5, 1, 2, hr); R(11, 5, 1, 2, hr); }
                    // dark outline around the whole figure
                    var o = (Color32[])f.Clone();
                    for (int y = 0; y < CrowdFH; y++)
                        for (int x = 0; x < CrowdFW; x++)
                            if (f[y * CrowdFW + x].a == 0)
                                for (int d = 0; d < 4; d++)
                                {
                                    int nx = x + (d == 0 ? -1 : d == 1 ? 1 : 0), ny = y + (d == 2 ? -1 : d == 3 ? 1 : 0);
                                    if (nx >= 0 && nx < CrowdFW && ny >= 0 && ny < CrowdFH && f[ny * CrowdFW + nx].a != 0) { o[y * CrowdFW + x] = ink; break; }
                                }
                    for (int y = 0; y < CrowdFH; y++)
                        for (int x = 0; x < CrowdFW; x++)
                            buf[(H - 1 - (v * CrowdFH + y)) * W + pose * CrowdFW + x] = o[y * CrowdFW + x];
                }
            }
            var tx = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            tx.SetPixels32(buf); tx.Apply();
            crowdTex = tx; crowdVariants = V; crowdPix = buf;
        }

        /// <summary>A big tiered grandstand on each side of the gate. The spectators are sprites that sit, jump, wave and throw their arms up; the rows bounce one after another like a wave.</summary>
        void Stands(float x, float gy, float sh, float lit)
        {
            if (crowdTex == null) BuildCrowd();
            float T = Time.unscaledTime;
            Color back = Mul(K(0x1c1830), sh), step = Mul(K(0x3a3d5a), sh), stepHi = Mul(K(0x5a6283), sh), roof = Mul(K(0x2b2d44), sh), gold = K(0xffd166);
            float PXg = RoadHW + 7f;
            for (int side = -1; side <= 1; side += 2)
            {
                float x0 = side < 0 ? x - PXg - 7f - 8f - CrowdW : x + PXg + 7f + 8f;
                float sy = gy - 8f;
                float top = sy - (CrowdTiers - 1) * TierH - 14f;
                // the stand: back wall and the sponsor boards at the front
                Rc(x0 - 3f, top - 12f, CrowdW + 6f, sy - top + 12f, back);
                Color[] boards = { K(0xe8362a), K(0x2a6fdb), K(0xffd166), K(0x2fa35a) };
                for (int i = 0; i < 4; i++)
                {
                    float bx = x0 - 3f + i * (CrowdW + 6f) / 4f, bw = (CrowdW + 6f) / 4f - 1f;
                    Color bc = Mul(boards[(i + (side > 0 ? 2 : 0)) % 4], sh);
                    Rc(bx, gy - 8f, bw, 8, bc); Rc(bx, gy - 8f, bw, 1, A(Color.white, 0.4f));
                    Rc(bx + 3f, gy - 6f, 7, 4, Mul(Color.white, sh)); Rc(bx + 5f, gy - 5f, 3, 2, bc);              // a made-up logo: a box with a dot
                    Rc(bx + 13f, gy - 5f, bw - 18f, 1, Mul(Color.white, sh)); Rc(bx + 13f, gy - 3f, bw - 24f, 1, A(Color.white, 0.6f * sh));
                }
                // tiers from the back to the front, each a step with its row of people standing on it
                for (int j = CrowdTiers - 1; j >= 0; j--)
                {
                    float stepY = sy - j * TierH - 1f;
                    Rc(x0 - 3f, stepY + 5f, CrowdW + 6f, TierH + 2f, step); Rc(x0 - 3f, stepY + 5f, CrowdW + 6f, 1, stepHi);
                    float jump = Mathf.Abs(Mathf.Sin(T * 7.5f + j * 0.9f + side)) * (0.5f + 2.5f * cheer);
                    for (int i = 0; i < CrowdCols; i++)
                    {
                        float h = Hs(i * 2.1f + j * 5.3f + side * 9f);
                        if (h < 0.05f) continue;                                           // an empty seat now and then
                        int v = (int)(Hs(i * 1.7f + j * 3.1f + side * 4.4f) * crowdVariants) % crowdVariants;
                        float hop = Mathf.Round(Mathf.Abs(Mathf.Sin(T * 8f + h * 30f)) * (0.3f + 2.2f * cheer) * (h > 0.45f ? 1f : 0.4f));
                        int pose = 0;
                        float pw = Mathf.Sin(T * 7f + h * 40f);
                        if (h < 0.18f + 0.45f * cheer) pose = pw > 0f ? 1 : 0;              // arms up, then down, in time
                        else if (h < 0.4f + 0.5f * cheer) pose = pw > 0.2f ? 2 : 0;         // a wave
                        float px = x0 + i * CrowdStep + ((j & 1) * (CrowdStep / 2f)) - (j & 1) * 0f;
                        if (px + CrowdFW > x0 + CrowdW + 4f) continue;
                        float py = stepY + 6f - CrowdFH - hop - Mathf.Round(jump * 0.3f);
                        Tex(crowdTex, px, py, CrowdFW, CrowdFH, new Rect(pose / (float)CrowdPoses, 1f - (v + 1f) / crowdVariants, 1f / CrowdPoses, 1f / crowdVariants), sh);
                    }
                }
                // waving flags and banners held up at the back
                for (int f = 0; f < 6; f++)
                {
                    float fx = x0 + 8f + f * 21f + Hs(f * 3.3f + side) * 6f, fy = top + 4f - Hs(f + side * 4f) * 3f;
                    Color fc = Mul(new[] { K(0xff3b6b), K(0xffd166), K(0x3fd0ff), K(0xff8a3a), K(0x7ae06a), K(0xb062ff) }[f % 6], sh);
                    Rc(fx, fy - 13f, 1, 16, Mul(K(0xe8e8f0), sh));
                    for (int c = 0; c < 9; c++)
                        Rc(fx + 1f + c, fy - 13f + Mathf.Sin(T * 7f - c * 0.7f + f) * 1.3f * (c / 8f), 1, 6, ((f + c / 3) & 1) == 0 ? fc : Mul(Color.white, sh));
                }
                // roof canopy with warm lamps
                float ry = top - 12f;
                Rc(x0 - 6f, ry, CrowdW + 12f, 3, roof); Rc(x0 - 6f, ry, CrowdW + 12f, 1, Mul(K(0x8b94b8), sh));
                Rc(side < 0 ? x0 - 4f : x0 + CrowdW + 1f, ry, 3, sy - ry, roof);
                for (int i = 0; i < 10; i++) Rc(x0 + 4f + i * 12f, ry + 3f, 4, 2, lit > 0.01f ? A(gold, 0.9f) : Mul(K(0x5a6283), sh));
                if (lit > 0.01f) Rc(x0 - 6f, ry + 5f, CrowdW + 12f, 10, A(gold, 0.06f * lit));
                // camera flashes in the seats
                for (int i = 0; i < 9; i++)
                {
                    float ph = Mathf.Floor(T * 8f + i * 1.7f);
                    float h = Hs(ph * 1.9f + i * 7f + side * 3f);
                    if (h > 0.35f + 0.5f * cheer) continue;
                    float fx = x0 + Hs(ph + i * 5f) * CrowdW, fy = top + Hs(ph * 2.3f + i) * (sy - top);
                    Rc(fx - 1f, fy - 1f, 3, 3, A(Color.white, 0.9f)); Rc(fx - 3f, fy, 7, 1, A(Color.white, 0.5f)); Rc(fx, fy - 3f, 1, 7, A(Color.white, 0.5f));
                }
            }
            // confetti when he arrives
            if (cheer > 0.4f)
                for (int i = 0; i < 46; i++)
                {
                    float h = Hs(i * 1.7f), h2 = Hs(i * 4.1f + 3f);
                    float cy = (T * (24f + h * 20f) + h2 * 120f) % 120f;
                    Color cc = new[] { K(0xff3b6b), K(0xffd166), K(0x3fd0ff), Color.white, K(0xff8a3a) }[i % 5];
                    Rc(x - 150f + h2 * 300f + Mathf.Sin(T * 3f + i) * 3f, gy - 110f + cy, 2, 3, A(cc, 0.85f * Smooth((cheer - 0.4f) / 0.4f)));
                }
        }

        // ---------------- the stadium ----------------

        const float ArenaT = 35.5f + Trip;               // story time at which we cut inside the arena
        const float BowlK = 0.34f;                 // the bowl stands beyond the gate, with a tunnel on the road
        const int BowlW = 800, BowlH = 170;
        Texture2D bowlTex, farTex, sideTex;

        static Color32 Dim(Color32 c, float k) { return new Color32((byte)Mathf.Min(255f, c.r * k), (byte)Mathf.Min(255f, c.g * k), (byte)Mathf.Min(255f, c.b * k), c.a); }

        /// <summary>Paints rows of small people (the spectator sprites at half size) with aisles and dark tier walls into a buffer.</summary>
        void PaintTiers(Color32[] buf, int W, int H, int x0, int y0, int w, int h, int tierH, float dimNear, float dimFar, float seed)
        {
            if (crowdTex == null) BuildCrowd();
            int tiers = h / tierH;
            Color32 wall = new Color32(0x14, 0x10, 0x24, 255), wallHi = new Color32(0x2c, 0x2a, 0x48, 255), aisle = new Color32(0x24, 0x20, 0x3a, 255);
            for (int t = 0; t < tiers; t++)
            {
                int ty = y0 + t * tierH;                                       // top of this tier, y down
                float f = tiers > 1 ? t / (float)(tiers - 1) : 0f;
                float dim = Mathf.Lerp(dimFar, dimNear, f);
                for (int yy = ty; yy < ty + tierH; yy++)
                    for (int xx = x0; xx < x0 + w; xx++)
                    {
                        int yb = yy - ty;
                        Color32 c = yb >= tierH - 2 ? (yb == tierH - 2 ? wallHi : wall) : Dim(wall, 1.2f);
                        buf[(H - 1 - yy) * W + xx] = c;
                    }
                int slot = 0;
                for (int px = x0 + 2; px + 8 <= x0 + w; px += 9, slot++)
                {
                    if (slot % 8 == 7) { for (int yy = ty; yy < ty + tierH - 2; yy++) for (int xx = px; xx < px + 9 && xx < x0 + w; xx++) buf[(H - 1 - yy) * W + xx] = ((yy + t) & 1) == 0 ? aisle : Dim(aisle, 1.5f); px += 0; continue; }
                    float hh = Hs(slot * 2.3f + t * 7.1f + seed);
                    if (hh < 0.08f) continue;
                    int v = (int)(Hs(slot * 1.7f + t * 3.3f + seed * 1.3f) * crowdVariants) % crowdVariants, pose = hh > 0.93f ? 1 : 0;
                    float bright = dim * (0.85f + 0.3f * Hs(slot + t * 5f + seed));
                    for (int fy = 0; fy < 10; fy++)
                        for (int fx = 0; fx < 8; fx++)
                        {
                            int sx = pose * CrowdFW + fx * 2, sy = v * CrowdFH + fy * 2;
                            Color32 pc = crowdPix[(crowdTex.height - 1 - sy) * crowdTex.width + sx];
                            if (pc.a < 128) continue;
                            int dx = px + fx, dy = ty + tierH - 2 - 10 + fy;
                            if (dy < ty || dx >= x0 + w) continue;
                            buf[(H - 1 - dy) * W + dx] = Dim(pc, bright);
                        }
                }
            }
        }

        void BuildBowl()
        {
            var buf = new Color32[BowlW * BowlH];
            PaintTiers(buf, BowlW, BowlH, 0, 12, BowlW, BowlH - 12, 12, 0.95f, 0.6f, 5f);
            // cut the outline: a smooth dome, with a steel roof rim along the top edge
            Color32 clear = new Color32(0, 0, 0, 0), rim = new Color32(0x8b, 0x94, 0xb8, 255), rimDk = new Color32(0x2b, 0x2d, 0x44, 255), lamp = new Color32(0xff, 0xd1, 0x66, 255);
            for (int x = 0; x < BowlW; x++)
            {
                float u = Mathf.Abs((x - BowlW / 2f) / (BowlW / 2f));
                int top = Mathf.RoundToInt(BowlH * 0.14f + (BowlH * 0.86f) * Mathf.Pow(u, 2.4f));
                for (int y = 0; y < BowlH; y++)
                {
                    int idx = (BowlH - 1 - y) * BowlW + x;
                    if (y < top) buf[idx] = clear;
                    else if (y == top) buf[idx] = rim;
                    else if (y < top + 4) buf[idx] = (y == top + 2 && (x % 9) < 3) ? lamp : rimDk;
                }
            }
            bowlTex = new Texture2D(BowlW, BowlH, TextureFormat.RGBA32, true) { filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp };
            bowlTex.SetPixels32(buf); bowlTex.Apply();
        }

        static float BowlTop(float u) { return 0.14f + 0.86f * Mathf.Pow(Mathf.Abs(u), 2.4f); }

        /// <summary>The great bowl of the arena beyond the gate: a smooth dome of tiered crowd with a roof rim, big screens and floodlights, and a lit tunnel the road runs into.</summary>
        void StadiumBack(float x, float gy, float tod, float lit)
        {
            if (bowlTex == null) BuildBowl();
            float T = Time.unscaledTime;
            float sh = Mathf.Lerp(1f, 0.6f, tod / 2f);
            Color rim = Mul(K(0x8b94b8), sh), gold = K(0xffd166);
            float Wd = BowlW, Hd = BowlH * 1.4f;
            float x0 = x - Wd / 2f, y0 = gy - Hd;
            // soft glow above the rim
            if (lit > 0.01f) for (int i = 0; i < 6; i++) Rc(x0 + 60f, y0 + Hd * 0.1f - i * 5f, Wd - 120f, 5, new Color(1f, 0.55f, 0.35f, 0.035f * lit * (1f - i / 6f)));
            Tex(bowlTex, x0, y0, Wd, Hd, new Rect(0f, 0f, 1f, 1f), sh * (0.85f + 0.3f * lit));
            // cheering ripple and camera flashes over the tiers
            for (int i = 0; i < 34; i++)
            {
                float ph = Mathf.Floor(T * 9f + i * 1.3f), h = Hs(ph * 2.1f + i * 5f);
                if (h > 0.55f) continue;
                float u = (Hs(ph + i * 3f) - 0.5f) * 1.7f;
                float topY = BowlTop(u) * Hd + 8f, fy = y0 + topY + Hs(ph * 1.7f + i) * (Hd - topY - 12f);
                Rc(x + u * Wd / 2f, fy, 2, 2, A(Color.white, 0.9f * lit));
            }
            // flags along the rim
            for (int i = 0; i < 13; i++)
            {
                float u = -0.88f + i * (1.76f / 12f), fy = y0 + BowlTop(u) * Hd;
                Color fc = Mul(new[] { K(0xff3b6b), K(0xffd166), K(0x3fd0ff), K(0xff8a3a) }[i & 3], sh);
                float fx = x + u * Wd / 2f;
                Rc(fx, fy - 22f, 1, 22, rim);
                for (int c = 0; c < 10; c++) Rc(fx + 1f + c, fy - 22f + Mathf.Sin(T * 6f - c * 0.7f + i) * 1.3f * (c / 9f), 1, 7, fc);
            }
            // two big screens on the dome, flickering with replays
            for (int sd = -1; sd <= 1; sd += 2)
            {
                float sx = x + sd * 215f - 34f, sy = y0 + BowlTop(sd * 0.54f) * Hd + 18f;
                Rc(sx - 2f, sy - 2f, 72f, 34f, Mul(K(0x15101f), sh));
                for (int c = 0; c < 17; c++)
                {
                    float u = (c * 4f + T * 30f * sd) % 68f;
                    Color sc = Color.Lerp(K(0xff3b6b), K(0x3fd0ff), 0.5f + 0.5f * Mathf.Sin(T * 2f + c * 0.5f + sd));
                    Rc(sx + c * 4f, sy, 3, 30, A(sc, (0.35f + 0.4f * lit) * (0.6f + 0.4f * Mathf.Sin(T * 7f + c))));
                }
                Rc(sx, sy + 13f, 68f, 3, A(Color.white, 0.55f * lit));
            }
            // floodlight towers at both ends, with beams across the sky
            for (int sd = -1; sd <= 1; sd += 2)
            {
                float tx = x + sd * 345f, ty = y0 + BowlTop(sd * 0.86f) * Hd;
                Rc(tx - 2f, ty - 60f, 4, 60f + (gy - ty), Mul(K(0x2b2d44), sh)); Rc(tx - 1f, ty - 60f, 1, 70f, rim);
                Rc(tx - 13f, ty - 70f, 26f, 11f, Mul(K(0x2b2d44), sh));
                for (int i = 0; i < 6; i++) for (int j = 0; j < 2; j++) Rc(tx - 12f + i * 4f, ty - 69f + j * 5f, 3, 4, Color.Lerp(K(0x6a6f8a), Color.white, lit * (0.8f + 0.2f * Mathf.Sin(T * 9f + i + j))));
                if (lit > 0.01f)
                    for (int r = 0; r < 44; r++)
                        Rc(tx - sd * r * 2.2f - 4f - r * 0.35f, ty - 60f + r * 1.9f, 8f + r * 0.8f, 2, new Color(1f, 0.95f, 0.75f, 0.06f * lit * (1f - r / 48f)));
            }
            // the tunnel: a rounded dark mouth in the bowl's foot with glowing rings receding into it
            {
                float tw = 120f, th = 62f, tx = x - tw / 2f, ty = gy - th;
                Color mouth = K(0x050308);
                Rc(tx - 5f, ty - 5f, tw + 10f, th + 5f, Mul(K(0x2b2d44), sh));                       // concrete frame
                Rc(tx - 5f, ty - 5f, tw + 10f, 1, rim);
                for (int r = 0; r < 4; r++) { float ins = 6f + r * 10f; Rc(tx + ins, ty + ins * 0.9f, tw - ins * 2f, th - ins * 0.9f, r == 0 ? mouth : Color.Lerp(mouth, K(0x3a1a4a), 0.12f * r * lit)); }
                for (int r = 0; r < 4; r++) { float ins = 6f + r * 10f; Rc(tx + ins, ty + ins * 0.9f, tw - ins * 2f, 2, A(Color.Lerp(K(0xff5c8a), gold, r / 3f), (0.4f + 0.6f * lit) * (0.7f + 0.3f * Mathf.Sin(T * 4f - r)))); }
                Rc(tx + 4f, ty - 2f, tw - 8f, 3, A(K(0xff3b6b), 0.5f + 0.5f * lit));                // neon over the mouth
                for (int i = 0; i < 12; i++) Rc(tx + 8f + i * 9.5f, ty - 4f, 4, 2, A(gold, 0.5f + 0.5f * Mathf.Sin(T * 5f + i)));
            }
        }

        void BuildArena()
        {
            if (crowdTex == null) BuildCrowd();
            // far stand: 6 tiers of people across the whole width
            const int FW = 320, FH = 72;
            var fb = new Color32[FW * FH];
            PaintTiers(fb, FW, FH, 0, 0, FW, FH, 12, 0.7f, 0.38f, 11f);
            farTex = new Texture2D(FW, FH, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            farTex.SetPixels32(fb); farTex.Apply();
            // side stands: tall walls, squeezed into columns that lean towards the far end
            const int SW = 120, SH = 168;
            var sb = new Color32[SW * SH];
            PaintTiers(sb, SW, SH, 0, 0, SW, SH, 12, 0.8f, 0.42f, 23f);
            sideTex = new Texture2D(SW, SH, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            sideTex.SetPixels32(sb); sideTex.Apply();
        }

        // ---------------- the rivals ----------------

        // In the order they line up in the races, best first, with the same names, tag colours and cars (GameBootstrap, ThemePalette, CarArtCatalog).
        static readonly string[] rivalName = { "MOCHI", "STATIC", "JUNIPER", "PIXEL", "NOVA" };
        static readonly int[] rivalCol = { 0x06d6a0, 0x4cc9f0, 0xef476f, 0xffd166, 0xc77dff };
        static readonly int[] stepOf = { 2, 1, 3, 0, 4 };                                // which step each stands on: the best in the middle, the rest falling away to both sides
        static readonly float[] parkX = { 71f, 96f, 249f, 58f, 224f }, parkY = { 128f, 113f, 128f, 112f, 113f }, parkM = { 9.2f, 7f, 8.6f, 6.6f, 7f };      // where each car stands, and how many pixels a metre is there: well back, level with the podium, and clear of the road
        const int RivalW = 138, RivalH = 240, RivalFrames = 6; const float RivalS = 1f / 6f;      // a frame in sheet pixels, and world units per sheet pixel (1:1 at 1080p)
        Texture2D rivalTex, parkTex; bool rivalTried;

        static Texture2D LoadArt(string path, FilterMode mode)
        {
            var ta = Resources.Load<TextAsset>(path);
            if (ta == null) return null;
            var t2 = new Texture2D(2, 2, TextureFormat.RGBA32, mode != FilterMode.Point);
            if (!t2.LoadImage(ta.bytes)) return null;
            t2.filterMode = mode; t2.wrapMode = TextureWrapMode.Clamp;
            return t2;
        }

        void LoadRivals()
        {
            if (rivalTried) return;
            rivalTried = true;
            rivalTex = LoadArt("Intro/rivals_hd", FilterMode.Bilinear); parkTex = LoadArt("Intro/arena_cars", FilterMode.Trilinear);
        }

        // letters five rows high for the small name plates (most are three dots wide), one string per letter, rows from the top
        static readonly System.Collections.Generic.Dictionary<char, string> font35 = new System.Collections.Generic.Dictionary<char, string>
        {
            { 'A', ".#.#.#####.##.#" }, { 'C', ".###..#..#...##" }, { 'E', "####..##.#..###" }, { 'H', "#.##.#####.##.#" }, { 'I', "#####" }, { 'J', "..#..#..##.#.#." },
            { 'L', "#..#..#..#..###" }, { 'M', "#...###.###.#.##...##...#" }, { 'N', "#..###.##.###..##..#" }, { 'O', "####.##.##.####" }, { 'P', "##.#.###.#..#.." }, { 'R', "##.#.###.#.##.#" },
            { 'S', ".###...#...###." }, { 'T', "###.#..#..#..#." }, { 'U', "#.##.##.##.####" }, { 'V', "#.##.##.##.#.#." }, { 'X', "#.##.#.#.#.##.#" },
            { '1', ".#.##..#..#.###" }, { '2', "##...#.#.#..###" }, { '3', "##...#.#...###." }, { '4', "#.##.####..#..#" }, { '5', "####..##...###." }
        };

        void Small(string s, float cx, float y, Color c)
        {
            int w = -1;
            foreach (char ch in s) w += font35[ch].Length / 5 + 1;
            float x = Mathf.Round(cx - w / 2f);
            foreach (char ch in s)
            {
                string g = font35[ch]; int gw = g.Length / 5;
                for (int n = 0; n < g.Length; n++) if (g[n] == '#') Rc(x + n % gw, y + n / gw, 1, 1, c);
                x += gw + 1;
            }
        }

        const float StepW = 28f, PodiumY = 105f;

        /// <summary>The five rivals, already there: they stand on a stepped podium at the head of the track and each has a little habit of their own. tt = seconds since he drove in.</summary>
        void Podium(float tt)
        {
            LoadRivals();
            float T = Time.unscaledTime;
            float x0 = VW / 2f - StepW * 2.5f;
            Color dark = K(0x15101f), steel = K(0x3a3d5a), steelHi = K(0x8b94b8), gold = K(0xffd166);
            // a dark drape hides the crowd behind them, so they stand out
            Rc(x0 - 6f, 47f, StepW * 5f + 12f, PodiumY - 47f, A(K(0x130b22), 0.86f));
            Rc(x0 - 6f, 47f, 1, PodiumY - 47f, K(0x5a6283)); Rc(x0 + StepW * 5f + 5f, 47f, 1, PodiumY - 47f, K(0x5a6283));
            for (int r = 0; r < 5; r++)
            {
                int s = stepOf[r]; float cx = x0 + (s + 0.5f) * StepW, top = 84f + 4f * Mathf.Abs(s - 2);
                Color col = K(rivalCol[r]);
                for (int j = 0; j < 9; j++) Rc(cx - 5f - j * 0.9f, 48f + j * (top - 48f) / 9f, 10f + j * 1.8f, (top - 48f) / 9f, A(Color.Lerp(col, Color.white, 0.5f), 0.075f));      // a spotlight on each
                // the step: a lit top in the driver's colour, a panel with the place and the name
                Rc(cx - StepW / 2f, top, StepW, PodiumY - top, steel); Rc(cx - StepW / 2f, top, 1, PodiumY - top, steelHi); Rc(cx + StepW / 2f - 1f, top, 1, PodiumY - top, dark);
                Rc(cx - StepW / 2f, top, StepW, 1, Color.Lerp(col, Color.white, 0.45f)); Rc(cx - StepW / 2f, top + 1f, StepW, 1, col);
                Rc(cx - StepW / 2f + 1f, PodiumY - 7f, StepW - 2f, 7, dark);
                Small(rivalName[r], cx, PodiumY - 6f, col);
                float ny = (top + 2f + PodiumY - 7f) / 2f - 2.5f;
                if (r < 3) Small((r + 1).ToString(), cx, Mathf.Round(ny), r == 0 ? gold : Color.white);
                if (rivalTex == null) continue;
                // breathing, a blink now and then, and every few seconds a move of their own; they all do it as he rolls in
                float cyc = (T * 0.9f + r * 1.37f) % 5.2f, since = tt - 1.3f - r * 0.18f;
                bool act = cyc < 1.7f || (since > 0f && since < 1.7f);
                float a = since > 0f && since < 1.7f ? since : cyc;
                int f = act ? (a < 0.14f || a > 1.56f ? 3 : (Mathf.FloorToInt(a / 0.2f) % 2 == 0 ? 4 : 5)) : (cyc > 3.4f && cyc < 3.53f ? 2 : (Mathf.FloorToInt(T * 1.3f + r * 0.4f) % 2));
                rivalTex.filterMode = Mathf.Abs(sc * RivalS - 1f) < 0.012f ? FilterMode.Point : FilterMode.Bilinear;
                Tex(rivalTex, cx - 22f * 0.5f, top + 1f - 78f * 0.5f, RivalW * RivalS, RivalH * RivalS, new Rect(f / (float)RivalFrames, 1f - (r + 1) / 5f, 1f / RivalFrames, 1f / 5f), 1f);
            }
            Rc(x0 - 6f, PodiumY, StepW * 5f + 12f, 2, K(0x8b94b8)); Rc(x0 - 6f, PodiumY + 2f, StepW * 5f + 12f, 1, dark);
            for (int i = 0; i < 19; i++) Rc(x0 - 4f + i * 8f, PodiumY, 3, 1, A(gold, 0.55f + 0.45f * Mathf.Sin(T * 4f + i * 0.8f)));
        }

        /// <summary>Their cars, parked on lit bays on both sides of the track with their noses towards him.</summary>
        void ParkedRivals(float tt)
        {
            LoadRivals();
            if (parkTex == null) return;
            float T = Time.unscaledTime;
            int[] order = { 3, 1, 4, 0, 2 };                                              // from the back to the front
            foreach (int r in order)
            {
                float m = parkM[r], x = parkX[r], y = parkY[r], w = m * 5.1f, h = m * 1.4f;
                Color col = K(rivalCol[r]);
                for (int j = 0; j < (int)h; j++)                                          // the bay: a lighter patch of floor, narrower at the back, framed in the driver's colour
                {
                    float f = j / h, hw = w / 2f * (0.86f + 0.14f * f);
                    Rc(x - hw, y - h * 0.62f + j, hw * 2f, 1, K(0x6e6590)); Rc(x - hw, y - h * 0.62f + j, 1, 1, col); Rc(x + hw - 1f, y - h * 0.62f + j, 1, 1, col);
                }
                Rc(x - w / 2f, y + h * 0.38f, w, 1, A(col, 0.7f + 0.3f * Mathf.Sin(T * 3f + r)));
                float S = m / 70f;
                Tex(parkTex, x - 224f * S, y - 358.4f * S, 448f * S, 448f * S, new Rect(r / 5f, 0f, 1f / 5f, 1f), 1f);
            }
        }

        // ---------------- the rivals, introduced one by one ----------------

        const float CardsAt = Pro + Hold + DigLen + PullLen + 38.5f + Trip + Greeting;                     // once the plane has gone by, just before the arena fades
        const float CardLife = 7.8f, CardW = 134f, CardH = 164f;
        int cardIdx, cardTick = -99; float cardU; bool cardsNow, cardRush;
        GUIStyle cardNum, cardBig, cardMid, cardMidSmall, cardStory;
        Texture2D cardTex, cardCarTex, rowTex;
        /// <summary>True while a rival's card is on screen: the intro's clock stands still at CardsAt until all five have been shown and the wheel has gone.</summary>
        bool CardsOn => mode == Mode.Intro && t >= CardsAt && cardIdx <= rivalName.Length;

        static readonly string[] rivalCar = { "BASALTO", "PROCELA", "TABULEIRO", "VENDAVAL", "FORNALHA" };
        static readonly string[] rivalStory =
        {
            "Never raises a voice, never lifts off the gas. Five seasons on top, and still waiting for a rival worth smiling at.",
            "Learned to drive by desert radio. When the beat drops, so does the right foot, and the dunes start to dance.",
            "Grew up hauling water across the sands and knows every ridge by name. Waves hello, then takes your lane.",
            "Practised every corner on an arcade machine, then built the real car out of spare parts. Hops before every start.",
            "Once raced a meteor shower home and swears it was close. The shades stay on, even at midnight."
        };
        static readonly string[] statName = { "SPEED", "BRAKING", "TRACTION", "POWER", "WEIGHT", "SKILL" };

        // The introduction is a roulette: a row of cards side by side runs past a pointer, slows down and stops on a rival still in the
        // dark. That card comes forward and turns over, and when it is done it goes back to its place in the row, now lit, and the row spins again.
        const float RetLen = 0.5f, SettleLen = 0.26f, LandHold = 0.22f, PopLen = 0.55f, OutLen = 1.1f, RowS = 0.6f, RowY = 87f, Overrun = 0.3f;
        readonly int[] order = { 2, 4, 1, 3, 0 };                          // who the wheel stops on: shuffled every time, but the champion always comes last

        static float SpinAt(int k) => k == 0 ? 0.25f : RetLen - 0.06f;
        static float SpinLen(int k) => k == 0 ? 2.7f : (k == 4 ? 2.6f : 1.9f);
        static float PopAt(int k) => SpinAt(k) + SpinLen(k) + SettleLen + LandHold;
        static float UpAt(int k) => PopAt(k) + PopLen;

        void ShuffleRivals()
        {
            for (int i = 3; i > 0; i--) { int j = Random.Range(0, i + 1), o = order[i]; order[i] = order[j]; order[j] = o; }
        }
        /// <summary>Where on the endless row the wheel stops the k-th time.</summary>
        int Stop(int k)
        {
            int p = 0;
            for (int i = 0; i <= k; i++) { p += i == 0 ? 14 : (i == 4 ? 11 : 7); while (p % 5 != order[i]) p++; }
            return p;
        }
        /// <summary>Which place of the row is under the pointer: a quick start, a long run-out, a little past the card and back onto it.</summary>
        float RowPos(int k, float u)
        {
            float from = Stop(k - 1); if (k >= 5) return from;
            float to = Stop(k), x = Mathf.Clamp01((u - SpinAt(k)) / SpinLen(k));
            const float a = 0.14f, n = 1.7f;
            float run = x < a ? x * x / (2f * a) : a / 2f + (1f - a) / (n + 1f) * (1f - Mathf.Pow((1f - x) / (1f - a), n + 1f));
            run /= a / 2f + (1f - a) / (n + 1f);
            return Mathf.Lerp(from, to + Overrun, run) - Overrun * Smooth((u - SpinAt(k) - SpinLen(k)) / SettleLen);
        }

        void TickCards(float dt)
        {
            float was = cardU; int k = cardIdx;
            cardU += dt * (cardRush && k < 5 && cardU < PopAt(k) ? 5f : 1f);
            if (k >= 5) { if (cardU > OutLen) cardIdx++; return; }
            bool Passed(float at) => was < at && cardU >= at;
            int under = Mathf.RoundToInt(RowPos(k, cardU));
            if (under != cardTick)
            {   // a small tick for every card that runs past the pointer, softer and higher while it is quick
                float quick = Mathf.Clamp01((RowPos(k, cardU) - RowPos(k, cardU - 0.02f)) / 0.2f);
                if (cardTick >= 0 && (under & 1) == 0 || quick < 0.5f) GameAudio.Play(Sfx.Click, Mathf.Lerp(0.4f, 0.16f, quick), Mathf.Lerp(0.95f, 1.25f, quick));
                cardTick = under;
            }
            if (Passed(SpinAt(k) + SpinLen(k) + SettleLen)) GameAudio.Play(Sfx.Coin, 0.4f, 0.9f + 0.05f * k);
            if (Passed(PopAt(k) + PopLen * 0.5f)) GameAudio.Play(Sfx.Item, 0.45f, 0.9f + 0.05f * k);
            if (cardU > UpAt(k) + CardLife) NextCard();
        }
        void PressCard()
        {
            if (cardIdx >= 5) return;
            if (cardU < UpAt(cardIdx)) cardRush = true;
            else if (cardU > UpAt(cardIdx) + 0.15f) { GameAudio.Play(Sfx.Click, 0.6f); NextCard(); }
        }
        void NextCard() { cardIdx++; cardU = 0f; cardRush = false; }

        void RivalCards()
        {
            LoadRivals();
            if (cardTex == null)
            {
                cardTex = LoadArt("Intro/card_art", FilterMode.Bilinear); cardCarTex = LoadArt("Intro/card_cars", FilterMode.Bilinear); rowTex = LoadArt("Intro/rival_row", FilterMode.Trilinear);
            }
            int k = cardIdx; float u = cardU;
            bool outro = k >= 5, keep = soft; soft = true;
            float inA = k == 0 ? Smooth(u / 0.4f) : (outro ? 1f - Smooth((u - RetLen - 0.12f) / (OutLen - RetLen - 0.12f)) : 1f), y = RowY, half = 56f * inA;
            // the band opens and the row rolls in from the right; at the end it rolls out to the left and the band closes
            float roll = k == 0 ? 340f * Mathf.Pow(1f - Mathf.Clamp01(u / 0.65f), 2f) : (outro ? -340f * Mathf.Pow(Mathf.Clamp01((u - RetLen) / (OutLen - RetLen - 0.08f)), 2f) : 0f);
            // fwd: 0 = the card lies in the row, 1 = it stands in front
            float back = k > 0 ? 1f - Smooth((u - 0.1f) / (RetLen - 0.1f)) : 0f, pop = outro ? 0f : Mathf.Clamp01((u - PopAt(k)) / PopLen), fwd = Mathf.Max(back, Smooth(pop));
            float pos = RowPos(k, u), v = outro ? 0f : (RowPos(k, u + 0.01f) - RowPos(k, u - 0.01f)) / 0.02f;
            bool landed = !outro && u >= SpinAt(k) + SpinLen(k) + SettleLen;
            Rc(0, 0, VW, VH, new Color(0.03f, 0.01f, 0.08f, 0.62f * inA));
            // the band the cards run on, with a row of bulbs above and below that chase along with them
            Rc(0, y - half, VW, half * 2f, new Color(0.05f, 0.02f, 0.1f, 0.72f));
            for (int e = -1; e <= 1; e += 2)
            {
                float ry = y + e * (half + 100f * (1f - inA)) - 2.5f;
                Rc(0, ry, VW, 5f, K(0x2b2d44)); Rc(0, ry, VW, 0.7f, K(0x8b94b8)); Rc(0, ry + 4.3f, VW, 0.7f, K(0x15101f));
                for (int i = 0; i < 40; i++)
                {
                    float lit = landed ? (Mathf.Sin(u * 16f + (i & 1) * Mathf.PI) > 0f ? 1f : 0.35f) : 0.35f + 0.65f * Mathf.Pow(0.5f + 0.5f * Mathf.Cos((i - pos * 2.2f) * Mathf.PI / 2f), 3f);
                    lit *= 1f - 0.55f * fwd;
                    Rc(2.8f + i * 8f, ry + 1.2f, 2.4f, 2.4f, Color.Lerp(K(0x5a3a3a), K(0xffe08a), lit));
                }
            }

            // the row itself, the far ones first
            int mid = Mathf.RoundToInt(pos);
            for (int ring = 3; ring >= 0; ring--)
                for (int sd = -1; sd <= 1; sd += 2)
                {
                    if (ring == 0 && (sd > 0 || fwd > 0f)) continue;                            // the chosen one is drawn last, in front of everything
                    int i = mid + sd * ring; float d = i - pos, near = 1f - Smooth(Mathf.Abs(d));
                    float x = VW / 2f + roll + d * 62f + Mathf.Clamp(d * 1.6f, -1f, 1f) * 8f * Smooth(Mathf.Abs(d) * 1.6f) + sd * (ring == 0 ? 0f : fwd * 24f);
                    RowCard(((i % 5) + 5) % 5, x, y, Mathf.Lerp(0.41f, RowS, near) * (1f - 0.08f * fwd), 1f, Mathf.Lerp(0.78f, 1f, near) * (1f - 0.5f * fwd), Met(((i % 5) + 5) % 5), v, near);
                }

            // the pointer: two gold tongues that every card flicks as it goes by
            {
                float f = pos + 0.5f - Mathf.Floor(pos + 0.5f), flick = Mathf.Clamp01(v / 3f) * Mathf.Max(0f, 1f - f * 2.2f), show = Mathf.Clamp01(1f - fwd * 2.5f), beat = landed ? 0.5f + 0.5f * Mathf.Sin((u - PopAt(k)) * 28f) : 0f;
                rcA = show;
                if (landed) for (int j = 0; j < 4; j++) { float g = 1.2f + j * 1.3f, hw = CardW * RowS / 2f + g, hh = CardH * RowS / 2f + g; Color gc = A(K(0xffe08a), (0.55f - 0.12f * j) * (0.6f + 0.4f * beat)); Rc(VW / 2f - hw, y - hh, hw * 2f, 1.3f, gc); Rc(VW / 2f - hw, y + hh - 1.3f, hw * 2f, 1.3f, gc); Rc(VW / 2f - hw, y - hh + 1.3f, 1.3f, hh * 2f - 2.6f, gc); Rc(VW / 2f + hw - 1.3f, y - hh + 1.3f, 1.3f, hh * 2f - 2.6f, gc); }
                for (int e = -1; e <= 1; e += 2)
                    for (int j = 0; j < 20; j++)
                    {
                        float q = j / 20f, w = 13f * (1f - q) + 1f, px = VW / 2f - flick * 5f * q, py = y + e * (60.5f - j * 0.65f + 50f * (1f - inA)) - (e > 0 ? 0.65f : 0f);
                        Rc(px - w / 2f - 0.9f, py - (e < 0 && j == 0 ? 0.9f : 0f), w + 1.8f, 0.75f + (j == 0 ? 0.9f : 0f), K(0x120a20)); Rc(px - w / 2f, py, w, 0.75f, Color.Lerp(K(0xffe08a), K(0xe08a2a), q)); Rc(px - w / 2f, py, w * 0.3f, 0.75f, K(0xfff6d0));
                    }
                rcA = 1f;
                float ta = show * (k == 0 ? Smooth((u - 0.3f) / 0.4f) : 1f) * inA;
                if (ta > 0.01f && !outro) Txt(k == 0 ? "MEET YOUR RIVALS" : (k == 4 ? "ONE LEFT..." : "WHO IS NEXT?"), 0, y - 77f, VW, 12f, subStyle, A(K(0xffd166), ta), 0.5f);
            }

            // the card in front: out of the row, over, and up; and later the same way home
            if (back > 0f && k > 0)
            {
                float c = Mathf.Cos((1f - back) * Mathf.PI), s = Mathf.Lerp(RowS, 1f, back); int r = order[k - 1];
                if (c > 0f) { zm = s; zfx = VW / 2f; zfy = RowY; RivalCard(r, c, 99f, 1f - u / 0.1f, k); zm = 1f; }
                else RowCard(r, VW / 2f, y, s, -c, 1f, true, 0f, 1f);
            }
            else if (fwd > 0f)
            {
                float c = Mathf.Cos(Smooth(pop) * Mathf.PI), s = Mathf.Lerp(RowS, 1f, Smooth(pop)) + 0.05f * Mathf.Sin(pop * Mathf.PI); int r = order[k];
                if (c > 0f) RowCard(r, VW / 2f, y, s, c, 1f, false, 0f, 1f);
                else { soft = pop < 1f; zm = pop < 1f ? s : 1f; zfx = VW / 2f; zfy = RowY; RivalCard(r, -c, u - UpAt(k), 1f, k + 1); zm = 1f; }
            }
            soft = false;
            // how many he has met
            for (int i = 0; i < 5; i++) Rc(VW / 2f - 14f + i * 6f, 173f, 4, 2, A(i < k || (i == k && pop > 0.5f) ? K(rivalCol[order[i]]) : new Color(1f, 1f, 1f, 0.25f), inA * (i < k || (i == k && pop > 0.5f) ? 1f : 0.25f)));
            soft = keep;
        }
        /// <summary>Has the wheel already stopped on this rival, and the card been put back?</summary>
        bool Met(int r) { for (int i = 0; i < cardIdx && i < 5; i++) if (order[i] == r) return true; return false; }

        /// <summary>A tile as it runs in the row: one big face on the driver's colour, in a bold frame. met = already introduced, so it gets a tick. v = how fast the row runs, for the smear; pick = how much it is the one under the pointer.</summary>
        void RowCard(int r, float cx, float cy, float s, float fx, float shade, bool met, float v, float pick)
        {
            if (cx + CardW * s / 2f < -30f || cx - CardW * s / 2f > VW + 30f) return;
            Color ink = K(0x120a20), lt = Color.Lerp(K(rivalCol[r]), Color.white, 0.55f), frame = Color.Lerp(K(0xe9e6f4), K(0xffd84a), pick), frameLo = Color.Lerp(K(0x9a96b4), K(0xe08a1a), pick);
            fx = Mathf.Max(0.02f, fx);
            void B(float x, float y, float w, float h, Color c) => Rc(cx + (x - CardW / 2f) * s * fx, cy + (y - CardH / 2f) * s, w * s * fx, h * s, Mul(c, shade));
            // ink, a thick frame (white, gold for the one under the pointer), ink again
            B(3f, 0f, CardW - 6f, CardH, ink); B(0f, 3f, CardW, CardH - 6f, ink);
            B(4f, 2f, CardW - 8f, CardH - 4f, frame); B(2f, 4f, CardW - 4f, CardH - 8f, frame); B(4f, CardH - 5f, CardW - 8f, 3f, frameLo); B(CardW - 5f, 4f, 3f, CardH - 8f, frameLo);
            const float M = 8f, PW = CardW - 2f * M, PH = 126f;
            B(M - 1.5f, M - 1.5f, PW + 3f, CardH - 2f * M + 3f, ink);
            if (rowTex != null)
            {
                float w = PW * s * fx, h = PH * s, x0 = cx - w / 2f, y0 = cy + (M - CardH / 2f) * s;
                Tex(rowTex, x0, y0, w, h, new Rect(r / 5f, 0f, 1f / 5f, 1f), shade);
                float smear = Mathf.Clamp01((v - 3f) / 8f);
                if (smear > 0f) for (int j = 1; j <= 3; j++) { texA = 0.3f * smear * (1f - j * 0.22f); float o = Mathf.Min(j * 3.2f * smear * s * 1.6f, w * 0.3f); Tex(rowTex, x0 + o, y0, w - o, h, new Rect(r / 5f, 0f, (1f - o / w) / 5f, 1f), shade); }
                texA = 1f;
            }
            // the name plate
            float ny = M + PH + 1.5f, nh = CardH - M - ny;
            bool on = pick > 0.6f; B(M, ny, PW, nh, on ? frame : ink); B(M, ny, PW, 1.2f, lt);
            Dots(rivalName[r], cx, cy + (ny + nh / 2f - 6f - CardH / 2f) * s, 2.5f * s, fx, Mul(on ? ink : lt, shade));
            if (met && pick < 0.99f)
            {   // done: a green tick in the corner
                float rc = rcA; rcA = rc * (1f - pick);
                B(CardW - 38f, 10f, 27f, 27f, ink); B(CardW - 36f, 12f, 23f, 23f, K(0x3fbf5a));
                for (int j = 0; j < 8; j++) B(CardW - 33f + j * 2.1f, j < 3 ? 22f + j * 2.1f : 26.2f - (j - 2) * 2.1f, 3f, 4.4f, Color.white);
                rcA = rc;
            }
        }
        /// <summary>The small plate letters at any size, gliding.</summary>
        void Dots(string s, float cx, float y, float dot, float fx, Color c)
        {
            int w = -1; foreach (char ch in s) w += font35[ch].Length / 5 + 1;
            float x = -w / 2f;
            foreach (char ch in s)
            {
                string g = font35[ch]; int n = g.Length / 5;
                for (int i = 0; i < g.Length; i++) if (g[i] == '#') Rc(cx + (x + i % n) * dot * fx, y + i / n * dot, dot * fx + 0.05f, dot + 0.05f, c);
                x += n + 1;
            }
        }

        /// <summary>The full card. fx: 1 = facing us, 0 = edge on. u = seconds since it was turned over, ink = how much of the writing shows, no = the number on it.</summary>
        void RivalCard(int r, float fx, float u, float words, int no)
        {
            fx = Mathf.Max(0.02f, fx); float cx = VW / 2f, y0 = 5f;
            bool keep = soft; soft = fx < 0.999f || zm != 1f;                             // it glides while it moves and is dot-sharp once it rests
            Color col = K(rivalCol[r]), dk = Color.Lerp(col, K(0x120a20), 0.62f), lt = Color.Lerp(col, Color.white, 0.55f), ink = K(0x120a20);
            void B(float x, float y, float w, float h, Color c) => Rc(cx + (x - CardW / 2f) * fx, y0 + y, w * fx, h, c);

            // a chunky plate with cut corners: ink edge, bright rim, the driver's colour
            B(3f, 3f, CardW, CardH, new Color(0f, 0f, 0f, 0.35f));
            B(3f, 0f, CardW - 6f, CardH, ink); B(0f, 3f, CardW, CardH - 6f, ink); B(1.5f, 1.5f, CardW - 3f, CardH - 3f, ink);
            B(4f, 1f, CardW - 8f, CardH - 2f, lt); B(1f, 4f, CardW - 2f, CardH - 8f, lt); B(2.5f, 2.5f, CardW - 5f, CardH - 5f, lt);
            B(4f, 2f, CardW - 7f, CardH - 3f, dk); B(2f, 4f, CardW - 3f, CardH - 7f, dk);
            B(4f, 2f, CardW - 8f, CardH - 4f, col); B(2f, 4f, CardW - 4f, CardH - 8f, col);

            const float M = 4f, S = 1f / 6f;                                              // the margin inside the frame, and dot for dot at 1080p
            float a = Mathf.Clamp01(u / 0.25f) * Mathf.Clamp01(words), left = cx - CardW / 2f;      // the writing comes up once it lies flat
            bool crisp = !soft && Mathf.Abs(sc - 6f) < 0.05f;
            // the picture: paint splash, the driver in action, the name up the side
            if (cardTex != null) { cardTex.filterMode = crisp ? FilterMode.Point : FilterMode.Bilinear; Tex(cardTex, cx + (M - CardW / 2f) * fx, y0 + M, 126f * fx, 156f, new Rect(r / 5f, 0f, 1f / 5f, 1f), 1f); }

            // a plate with cut corners: rim, then the dark face, a little lit at the top
            void Plate(float x, float y, float w, float h, Color rim)
            {
                for (int j = 0; j < 3; j++) { float c = 3f - j; B(x + c, y + j, w - 2f * c, 1f, rim); B(x + c, y + h - 1f - j, w - 2f * c, 1f, rim); }
                B(x, y + 3f, w, h - 6f, rim);
                for (int j = 0; j < 3; j++) { float c = 3f - j; B(x + c + 0.9f, y + 0.9f + j, w - 2f * c - 1.8f, 1f, ink); B(x + c + 0.9f, y + h - 1.9f - j, w - 2f * c - 1.8f, 1f, ink); }
                B(x + 0.9f, y + 3.5f, w - 1.8f, h - 7f, ink); B(x + 0.9f, y + 3.6f, w - 1.8f, h * 0.3f, new Color(col.r, col.g, col.b, 0.13f));
            }
            // the car's numbers down the right side, the same ones the garage shows and the races use: they knock in one after the other
            var spec = CarSpec.Get((CarModel)(r % CarSpec.Count));
            float skill = Mathf.Lerp(0.97f, 0.88f, r / 4f);                                // GameBootstrap.aiSkillRange
            for (int i = 0; i < 5; i++)
            {
                float v = i == 0 ? spec.SpeedStat : i == 1 ? spec.BrakingStat : i == 2 ? spec.TractionStat : i == 3 ? spec.PowerStat : spec.WeightStat;
                float q = Mathf.Clamp01((u - 0.12f - i * 0.09f) / 0.28f), bx = 96f + (1f - Ease(q)) * 9f, by = 15f + i * 17.4f; if (q <= 0f) continue;
                float rc = rcA; rcA = rc * q;
                for (int j = 0; j < 16; j++)
                {
                    float cut = 5f * Mathf.Abs(j - 7.5f) / 7.5f, w = 34f - cut - (bx - 96f);
                    B(bx + cut, by + j, w, 1f, j == 0 || j == 15 ? lt : col);
                    if (j > 0 && j < 15) B(bx + cut + 1.1f, by + j, w - 2.2f, 1f, Color.Lerp(ink, col, j < 7 ? 0.2f : 0.1f));
                }
                rcA = rc;
                float wa = a * q;
                if (wa > 0f)
                {
                    Txt(statName[i], left + bx + 3f, y0 + by + 0.6f, 30f, 6f, cardMidSmall, new Color(1f, 1f, 1f, wa), 0.3f);
                    Txt(Mathf.RoundToInt(v * 10f * Ease((u - 0.15f - i * 0.09f) / 0.6f)).ToString(), left + bx + 3f, y0 + by + 5.4f, 30f, 11f, cardNum, A(Color.Lerp(lt, Color.white, 0.25f), wa), 0.5f);
                }
            }
            // the car, in front of everything
            if (cardCarTex != null)
            {
                float roll = 1f - Ease(u / 0.45f), sx = 21f - roll * 12f;
                for (int j = 0; j < 3; j++) B(sx + 8f + j * 2f, 113.6f + j * 0.9f, 58f - j * 4f, 0.9f, new Color(0f, 0f, 0f, 0.4f));
                cardCarTex.filterMode = crisp && roll <= 0f ? FilterMode.Point : FilterMode.Bilinear;
                Tex(cardCarTex, cx + (sx - CardW / 2f) * fx, y0 + 115f - 292f * S, 440f * S * fx, 300f * S, new Rect(r / 5f, 0f, 1f / 5f, 1f), 1f);
            }
            // the big number, the story and the facts along the foot
            Plate(39f, 117f, 91f, 25f, col); Plate(39f, 143.5f, 91f, 16.5f, col); Plate(4f, 117f, 34f, 43f, lt);
            B(76f, 146.5f, 0.6f, 10.5f, lt);
            if (a > 0f)
            {
                Txt("OVERALL", left + 4f, y0 + 120f, 34f, 7f, cardMid, A(Color.white, a), 0.4f);
                Txt(Mathf.RoundToInt(skill * 100f * Ease(u / 0.9f)).ToString(), left + 2f, y0 + 126f, 38f, 26f, cardBig, A(K(0xffd166), a), 0.8f);
                Txt("RIVAL " + no + " / 5", left + 4f, y0 + 151f, 34f, 6f, cardMidSmall, A(lt, a), 0.3f);
                Txt(rivalStory[r], left + 42.5f, y0 + 118f, 85f, 23f, cardStory, new Color(1f, 0.97f, 0.9f, a), 0.35f);
                Color hi = A(Color.Lerp(lt, Color.white, 0.25f), a), wh = new Color(1f, 1f, 1f, a);
                Txt("CAR", left + 40f, y0 + 144.6f, 36f, 6f, cardMidSmall, wh, 0.3f); Txt(rivalCar[r], left + 40f, y0 + 150f, 36f, 8f, cardMid, hi, 0.4f);
                Txt(spec.type, left + 77f, y0 + 144.6f, 52f, 6f, cardMidSmall, wh, 0.3f); Txt(spec.name, left + 77f, y0 + 150f, 52f, 8f, cardMid, hi, 0.4f);
            }
            // one glint runs over the card when it lands
            float g = u / 0.6f;
            if (g > 0f && g < 1f) for (int j = 0; j < 30; j++) { float gx = -30f + g * (CardW + 60f) - j * 0.9f, w = 7f; if (gx > 3f && gx + w < CardW - 3f) B(gx, 4f + j * 5.2f, w, 5.2f, new Color(1f, 1f, 1f, 0.16f)); }
            soft = keep;
        }

        /// <summary>Inside the arena: tiers of spectators all round, floodlights, his five rivals on the podium with their cars, and the car rolling up to the start line.</summary>
        void Arena(float tt, float tod)
        {
            if (farTex == null) BuildArena();
            float T = Time.unscaledTime;
            const float VY = 96f;                                           // where the track meets the far stand
            Rc(0, 0, VW, VH, K(0x0c0818));
            for (int i = 0; i < 8; i++) Rc(0, i * 3f, VW, 3, new Color(0.35f, 0.12f, 0.35f, 0.12f * (1f - i / 8f)));
            // far stand with a roof rim and flags
            Tex(farTex, 0f, 26f, 320f, 72f, new Rect(0f, 0f, 1f, 1f), 1f);
            for (int i = 0; i < 6; i++) { float rip = 0.5f + 0.5f * Mathf.Sin(T * 5.5f - i * 0.9f); Rc(0, 26f + i * 12f, VW, 10, new Color(1f, 0.9f, 0.7f, 0.06f * rip)); }
            Rc(0, 20f, VW, 6, K(0x2b2d44)); Rc(0, 20f, VW, 1, K(0x8b94b8));
            for (int i = 0; i < 40; i++) Rc(4f + i * 8f, 22f, 3, 2, A(K(0xffd166), 0.6f + 0.4f * Mathf.Sin(T * 3f + i)));
            for (int i = 0; i < 8; i++)
            {
                float fx = 18f + i * 40f; Color fc = new[] { K(0xff3b6b), K(0xffd166), K(0x3fd0ff), K(0xff8a3a) }[i & 3];
                Rc(fx, 4f, 1, 16, K(0xc4cad6));
                for (int c = 0; c < 9; c++) Rc(fx + 1f + c, 4f + Mathf.Sin(T * 6f - c * 0.7f + i) * 1.2f * (c / 8f), 1, 6, c / 3 % 2 == 0 ? fc : Color.white);
            }
            // side stands wrapping round: the people-wall squeezed into columns that lean in
            for (int sd = -1; sd <= 1; sd += 2)
                for (int c = 0; c < 29; c++)
                {
                    float f = c / 28f, x0 = sd < 0 ? c * 2f : VW - c * 2f - 2f;
                    float topY = Mathf.Lerp(8f, 40f, f), botY = Mathf.Lerp(172f, 102f, f);
                    Tex(sideTex, x0, topY, 2f, botY - topY, new Rect(c / 29f, 0f, 1f / 29f, 1f), Mathf.Lerp(1f, 0.65f, f));
                }
            // floodlight towers in front of the side stands
            for (int sd = -1; sd <= 1; sd += 2)
            {
                float tx = sd < 0 ? 30f : VW - 30f;
                Rc(tx - 2f, 0f, 4, 70f, K(0x2b2d44)); Rc(tx - 12f, 0f, 24f, 9f, K(0x2b2d44));
                for (int i = 0; i < 6; i++) Rc(tx - 11f + i * 4f, 2f, 3, 5, Color.Lerp(K(0x6a6f8a), Color.white, 0.8f + 0.2f * Mathf.Sin(T * 9f + i)));
            }
            // spotlights from the roof onto the track
            for (int b = 0; b < 4; b++)
            {
                float lx = 50f + b * 74f, tx2 = 90f + b * 46f, ty2 = 146f;
                for (int r = 0; r < 70; r++)
                {
                    float q = r / 70f;
                    Rc(Mathf.Lerp(lx, tx2, q) - (4f + 22f * q) / 2f, Mathf.Lerp(22f, ty2, q), 4f + 22f * q, 2, new Color(1f, 0.95f, 0.78f, 0.045f * (1f - 0.3f * q)));
                }
            }
            // the track: asphalt in perspective with edges, a centre line and red and white barriers
            float p0 = VW / 2f;
            Color asph = K(0x2a2236), edge = K(0xff5c8a);
            for (float y = VY; y < VH; y += 1f)
            {
                float k = (y - VY) / (VH - VY), hw = 8f + 100f * k;
                float pool = 0.82f + 0.3f * Mathf.Exp(-Mathf.Pow((y - 140f) / 26f, 2f));
                Rc(p0 - hw, y, hw * 2f, 1, Mul(asph, pool));
                Rc(p0 - hw, y, Mathf.Max(1f, hw * 0.04f), 1, edge); Rc(p0 + hw - Mathf.Max(1f, hw * 0.04f), y, Mathf.Max(1f, hw * 0.04f), 1, edge);
                if (((int)(6f / Mathf.Max(0.04f, k)) & 1) == 0) Rc(p0 - Mathf.Max(0.5f, hw * 0.02f), y, Mathf.Max(1f, hw * 0.04f), 1, A(K(0xffd166), 0.8f));
                float bh = Mathf.Max(1.5f, 6f * k);
                bool rw = ((int)(12f / Mathf.Max(0.04f, k)) & 1) == 0;
                Rc(p0 - hw - 5f * k - 2f, y - bh, Mathf.Max(2f, 6f * k), bh, rw ? K(0xe8362a) : Color.white);
                Rc(p0 + hw + 5f * k - 1f, y - bh, Mathf.Max(2f, 6f * k), bh, rw ? K(0xe8362a) : Color.white);
            }
            for (int sy = 0; sy < 14; sy++)
            {
                float y = 130f + sy, k = (y - VY) / (VH - VY), hw = 8f + 100f * k, cw = hw * 2f / 12f;
                if (sy == 0 || sy == 13) { Rc(p0 - hw, y, hw * 2f, 1, Color.white); continue; }
                int row = (sy - 1) / 6;
                for (int c = 0; c < 12; c++) Rc(Mathf.Round(p0 - hw + c * cw), y, Mathf.Round(cw) + 0.5f, 1.05f, ((c + row) & 1) == 0 ? Color.white : K(0x07050c));
            }
            Podium(tt);
            ParkedRivals(tt);
            // foreground spectators at the barrier, cheering
            for (int sd = -1; sd <= 1; sd += 2)
                for (int i = 0; i < 3; i++)
                {
                    float h = Hs(i * 3.3f + sd * 9f);
                    int v = (int)(h * crowdVariants) % crowdVariants;
                    int pose = Mathf.Sin(T * 7f + h * 40f) > 0f ? 1 : (h > 0.5f ? 2 : 0);
                    float bx = sd < 0 ? -6f + i * 21f : VW - 20f - i * 21f + 6f;
                    float by = VH - 20f * 1.7f + 10f - Mathf.Abs(Mathf.Sin(T * 8f + h * 30f)) * 5f + (i & 1) * 6f;
                    Tex(crowdTex, bx, by, CrowdFW * 1.7f, CrowdFH * 1.7f, new Rect(pose / (float)CrowdPoses, 1f - (v + 1f) / crowdVariants, 1f / CrowdPoses, 1f / crowdVariants), 0.9f);
                }
            // the car rolls up to the line: straight rear view, growing smaller as it settles
            {
                float u = Smooth(tt / 2.1f);
                float y = Mathf.Lerp(176f, 142f, u), S = DriveS * Mathf.Lerp(1.55f, 0.95f, u);
                float rev = 0.3f + 0.7f * Smooth((tt - 1.7f) / 0.7f);            // it blips the throttle as it settles on the line
                soft = true;
                Rc(p0 - 42f * S, y - 1f, 84f * S, Mathf.Max(2f, 4f * S), new Color(0f, 0f, 0f, 0.35f));
                float bob = Mathf.Sin(T * 9f) * 0.3f * rev * S - rev * 0.9f * S;      // the body breathes on its springs and squats as the revs rise; it never moves sideways
                float gy = y - 3f * S + bob;
                DriveSprite(p0, gy, S, 0f, 1f);
                RearFx(p0, gy, S, 0f, rev, 1f);
                soft = false;
            }
            // flashes and confetti over everything
            for (int i = 0; i < 30; i++)
            {
                float ph = Mathf.Floor(T * 10f + i * 1.9f), h = Hs(ph * 1.3f + i * 7f);
                if (h > 0.6f) continue;
                float fx = Hs(ph + i * 3f) * VW, fy = 20f + Hs(ph * 2.1f + i) * 120f;
                Rc(fx - 1f, fy - 1f, 3, 3, A(Color.white, 0.9f)); Rc(fx - 3f, fy, 7, 1, A(Color.white, 0.5f)); Rc(fx, fy - 3f, 1, 7, A(Color.white, 0.5f));
            }
            for (int i = 0; i < 60; i++)
            {
                float h = Hs(i * 1.7f), h2 = Hs(i * 4.1f + 3f);
                float cy = (T * (28f + h * 24f) + h2 * 180f) % 180f;
                Color cc = new[] { K(0xff3b6b), K(0xffd166), K(0x3fd0ff), Color.white, K(0xff8a3a) }[i % 5];
                Rc(h2 * VW + Mathf.Sin(T * 3f + i) * 4f, cy, 2, 3, A(cc, 0.85f));
            }
            Plane(tt - PlaneIn);                                     // in front of it all, so nothing covers the words
        }

        // ---------------- the closing title: down the road into the sunset ----------------

        /// <summary>The last picture of the intro: he drives away into a huge low sun, with the three tracks waiting on the horizon. u = seconds since it began.</summary>
        void ClosingTitle(float u)
        {
            const float HZ = 112f; float T = Time.unscaledTime;
            Color c0 = K(0x140a30), c1 = K(0x5a1c5e), c2 = K(0xd8385e), c3 = K(0xff9a4a);
            for (int i = 0; i < 28; i++)
            {   // the evening sky, in bands
                float f = i / 27f; Color c = f < 0.4f ? Color.Lerp(c0, c1, f / 0.4f) : (f < 0.78f ? Color.Lerp(c1, c2, (f - 0.4f) / 0.38f) : Color.Lerp(c2, c3, (f - 0.78f) / 0.22f));
                Rc(0, i * 4f, VW, 4, c);
            }
            for (int i = 0; i < 46; i++)
            {   // the first stars, only high up
                float sy = Mathf.Round(Hs(i * 8.1f) * 44f), tw = 0.5f + 0.5f * Mathf.Sin(T * (1f + Hs(i)) + i);
                Rc(Mathf.Round(Hs(i * 3.3f) * VW), sy, 1, 1, new Color(1f, 0.95f, 0.9f, (0.25f + 0.5f * tw) * (1f - sy / 50f)));
            }
            // the sun, half set, cut by the haze
            float sunY = HZ - 8f + 1.2f * Mathf.Min(u, 6f) * 0.5f; const float R = 34f;
            for (int i = 5; i > 0; i--) Disc(160f, sunY, R + i * 5f, new Color(1f, 0.62f, 0.32f, 0.06f));
            for (int j = -34; j < 34; j++)
            {
                float hw = Mathf.Sqrt(R * R - (j + 0.5f) * (j + 0.5f)), y = sunY + j; if (y >= HZ) break;
                if (j > -10 && ((j + 10) % 7) < (j + 10) / 9) continue;
                Rc(160f - Mathf.Round(hw), y, Mathf.Round(hw) * 2f, 1, Color.Lerp(K(0xfff3b0), K(0xff6a4a), (j + 34f) / 60f));
            }
            for (int i = 0; i < 6; i++)
            {   // long thin clouds, lit from below
                float w = 46f + 40f * Hs(i * 2.9f), x = (Hs(i * 7.3f) * 420f + T * (1.2f + i * 0.3f)) % 420f - 70f, y = 58f + i * 8f;
                Rc(x, y, w, 2, new Color(0.42f, 0.13f, 0.38f, 0.75f)); Rc(x + 6f, y - 1f, w * 0.6f, 1, new Color(0.42f, 0.13f, 0.38f, 0.75f)); Rc(x + 3f, y + 2f, w * 0.8f, 1, K(0xff9a6a, 0.8f));
            }
            // far away, what is waiting for him: the beach on the left, the dunes, the castle on the right
            Color far = K(0x6e2458), mid = K(0x481a4a), near = K(0x241034);
            for (int x = 0; x < 320; x += 2)
            {
                float h = 5f + 4f * Mathf.Sin(x * 0.021f + 1f) + 3f * Mathf.Sin(x * 0.05f); if (x < 84) h *= Smooth((x - 40f) / 44f); h = Mathf.Round(h);
                if (h > 0f) { Rc(x, HZ - h, 2, h, far); Rc(x, HZ - h, 2, 1, K(0xc24a6a)); }
            }
            Rc(0, HZ - 3f, 74, 3, K(0x8a3a78)); for (int i = 0; i < 9; i++) Rc((i * 17f + T * 3f) % 72f, HZ - 2f - i % 2, 5, 1, K(0xffb07a, 0.8f));      // the sea
            for (int i = 0; i < 4; i++)
            {   // palms
                float x = 10f + i * 17f, h = 17f + 5f * Hs(i * 3.1f), top = HZ - h;
                for (int j = 0; j < (int)h; j++) Rc(x + Mathf.Round(2f * Mathf.Pow(j / h, 2f)), HZ - j - 1f, 1.4f, 1, mid);
                for (int k = -3; k <= 3; k++) if (k != 0) for (int j = 0; j < 6; j++) Rc(x + 2f + Mathf.Sign(k) * j * (0.7f + 0.2f * (3 - Mathf.Abs(k))), top + j * j * 0.06f * Mathf.Abs(k) - (3 - Mathf.Abs(k)) + Mathf.Sin(T * 1.6f + i) * 0.3f, 1.6f, 1, mid);
            }
            {   // the red castle
                Color w = K(0x3e1238), l = K(0xffc85a);
                Rc(244f, HZ - 13f, 62, 13, w); for (int i = 0; i < 8; i++) Rc(244f + i * 8f, HZ - 16f, 5, 3, w);
                float[] tx = { 240f, 258f, 273f, 290f, 304f }, th = { 22f, 31f, 43f, 28f, 20f };
                for (int i = 0; i < 5; i++)
                {
                    Rc(tx[i], HZ - th[i], 9, th[i], w);
                    for (int j = 0; j < 7; j++) Rc(tx[i] - 2f + j, HZ - th[i] - j, 13f - 2f * j, 1, w);                     // roofs that sweep out over the walls
                    Rc(tx[i] - 3f, HZ - th[i], 15, 1, K(0x8a2440)); if (i == 2) Rc(tx[i] - 2f, HZ - 28f, 13, 1, K(0x8a2440));
                    Rc(tx[i] + 3f, HZ - th[i] + 5f, 2, 3, A(l, 0.7f + 0.3f * Mathf.Sin(T * 2f + i * 2f)));
                }
                for (int i = 0; i < 5; i++) Rc(250f + i * 11f, HZ - 8f, 2, 3, A(l, 0.6f + 0.3f * Mathf.Sin(T * 2.3f + i)));
            }
            // the ground and the road, rolling towards us
            for (float y = HZ; y < VH; y += 1f)
            {
                float k = (y - HZ + 1f) / (VH - HZ), hw = 3f + 118f * k, z = 5f / k + T * 11f; bool odd = ((int)Mathf.Floor(z * 0.5f) & 1) == 0;
                Rc(0, y, VW, 1, Color.Lerp(odd ? K(0x7a2a56) : K(0x6e2450), odd ? K(0x2c1238) : K(0x27102f), Mathf.Pow(k, 0.55f)));
                Rc(160f - hw, y, hw * 2f, 1, Color.Lerp(K(0x8e3a58), K(0x1e1830), Mathf.Pow(k, 0.4f)));
                Rc(160f - hw * 0.34f, y, hw * 0.68f, 1, new Color(1f, 0.55f, 0.35f, 0.26f * (1f - k)));                            // the sun on the asphalt
                float e = Mathf.Max(1f, hw * 0.05f); Color ec = odd ? K(0xff5c8a) : K(0xffe0d0); Rc(160f - hw, y, e, 1, ec); Rc(160f + hw - e, y, e, 1, ec);
                if ((z * 0.5f) % 1f < 0.5f) { float dw = Mathf.Max(0.6f, hw * 0.035f); Rc(160f - dw / 2f, y, dw, 1, K(0xffd166)); }
            }
            Rc(0, HZ, VW, 1, K(0xffb27a, 0.8f));
            // cacti and lamp posts rush past on both sides
            for (int i = 13; i >= 0; i--)
            {
                float d = ((i * 1.5f - T * 2.2f) % 21f + 21f) % 21f + 0.5f, k = 0.5f / d; if (k < 0.024f) continue;
                int id = i; float sd = (id & 1) == 0 ? -1f : 1f, y = HZ + 68f * k, x = 160f + sd * (3f + 118f * k + (26f + 34f * Hs(id * 3.7f)) * k), h = (id % 3 == 0 ? 74f : 40f) * k, a = Mathf.Clamp01((k - 0.024f) / 0.02f);
                Color c = A(Color.Lerp(mid, near, Mathf.Clamp01(k * 3f)), a), rim = K(0xff8a5a, a * 0.9f);
                soft = true;
                if (id % 3 == 0) { Rc(x, y - h, 2.4f * k + 0.3f, h, c); Rc(x - (sd > 0 ? 12f * k : 0f), y - h, 14f * k, 2.4f * k + 0.2f, c); float lx = x - sd * 11f * k; for (int g = 3; g > 0; g--) Rc(lx - 2.5f * k * g, y - h + 2f * k - 1.6f * k * (g - 1), 5f * k * g, 5f * k * g, K(0xffe08a, a * (g == 1 ? 1f : 0.16f))); }
                else
                {
                    float w = 8f * k; Rc(x - w / 2f, y - h, w, h, c); Rc(x - w * 1.9f, y - h * 0.62f, w * 1.5f, w * 0.8f, c); Rc(x - w * 1.9f, y - h * 0.86f, w * 0.8f, h * 0.28f, c); Rc(x + w * 0.4f, y - h * 0.48f, w * 1.5f, w * 0.8f, c); Rc(x + w * 1.1f, y - h * 0.74f, w * 0.8f, h * 0.3f, c);
                    Rc(sd < 0 ? x + w / 2f - w * 0.18f : x - w / 2f, y - h, w * 0.18f, h, rim);
                }
                soft = false;
            }
            // and him, getting smaller very slowly
            {
                float S = DriveS * Mathf.Lerp(0.98f, 0.74f, Smooth(u / 7f)), y = Mathf.Lerp(168f, 152f, Smooth(u / 7f)), x = 160f + 9f * Mathf.Sin(u * 0.7f);
                soft = true;
                Rc(x - 40f * S, y - 1f, 80f * S, 3f * S, new Color(0f, 0f, 0f, 0.3f));
                float bob = Mathf.Sin(T * 13f) * 0.25f; DriveSprite(x, y + bob, S, 4f * Mathf.Cos(u * 0.7f) + 2f, 0.95f); RearFx(x, y + bob, S, 4f * Mathf.Cos(u * 0.7f) + 2f, 0.8f, 1f);
                for (int i = 0; i < 12; i++)
                {   // dust off the rear tyres
                    float q = (T * 1.3f + i / 12f) % 1f, sd = (i & 1) == 0 ? -1f : 1f, sz = (3f + 9f * q) * S * 2f;
                    Rc(x + sd * (34f * S + 26f * q * S) - sz / 2f, y - 2f - 9f * q * S - sz / 2f + q * 8f, sz, sz, new Color(1f, 0.62f, 0.5f, 0.22f * (1f - q)));
                }
                soft = false;
            }
            float black = 1f - Smooth(u / 0.7f); if (black > 0.001f) Rc(0, 0, VW, VH, new Color(0.02f, 0.01f, 0.06f, black));
            // the words, on the dark part of the sky
            if (u > 0.5f) Txt(Typed("EVERY LEGEND", u - 0.5f, 16f), 0, 7f, VW, 22f, bigStyle, K(0xfff5dc), 0.9f);
            if (u > 1.4f) Txt(Typed("STARTS IN THE DUST.", u - 1.4f, 17f), 0, 26f, VW, 22f, bigStyle, K(0xffd166), 0.9f);
            if (u > 3.2f) Txt("THREE TRACKS. ONE CHAMPION.", 0, 49f, VW, 10f, subStyle, new Color(1f, 1f, 1f, Smooth((u - 3.2f) / 0.5f)), 0.6f);
        }

        // ---------------- the ending: champion ----------------

        const float LiftAt = 2.2f;                                        // when the cup goes up
        Texture2D champTex, winTex; bool endTried;
        static readonly float[] winX = { 105f, 215f, 260f, 26f, 65f };       // where each rival stands: the two best on the lower steps, the others on the floor
        static readonly float[] winY = { 136f, 141f, 150f, 150f, 150f };

        void EndingSounds()
        {
            bool At(float a) => prevT < a && t >= a;
            if (At(LiftAt + 0.3f)) GameAudio.Play(Sfx.Win);
            if (At(LiftAt)) GameAudio.Play(Sfx.Item, 0.5f);
            for (int i = 0; i < 5; i++) if (At(LiftAt + 1.5f + i * 1.3f)) GameAudio.Play(i % 2 == 0 ? Sfx.Coin : Sfx.Item, 0.3f);
        }

        void DrawEnding()
        {
            if (farTex == null) BuildArena();
            if (!endTried) { endTried = true; champTex = LoadArt("Intro/champion", FilterMode.Bilinear); winTex = LoadArt("Intro/rivals_win", FilterMode.Bilinear); }
            float T = Time.unscaledTime, up = t - LiftAt; zm = 1f; rcA = 1f; texA = 1f; soft = false;
            Color gold = K(0xffd166), steel = K(0x3a3d5a), steelHi = K(0x8b94b8), dark = K(0x15101f);
            Rc(0, 0, VW, VH, K(0x0c0818));
            for (int i = 0; i < 10; i++) Rc(0, i * 4f, VW, 4, new Color(0.35f, 0.12f, 0.35f, 0.2f * (1f - i / 10f)));
            // fireworks over the roof, once the cup is up
            for (int i = 0; i < 9 && up > 0.4f; i++)
            {
                float period = 2.6f, e = up - 0.4f - i * 0.31f; if (e < 0f) continue; int n = (int)(e / period); e -= n * period; if (e > 1.7f) continue;
                float bx = 18f + 284f * Hs(i * 5.7f + n * 3.1f), by = 10f + 18f * Hs(i * 2.3f + n * 7.7f), f = e / 1.7f; Color c = new[] { K(0xff3b6b), gold, K(0x3fd0ff), K(0x7ae06a), K(0xc77dff) }[(i + n) % 5];
                for (int j = 0; j < 26; j++) { float an = j * Mathf.PI * 2f / 26f, d = (j % 2 == 0 ? 25f : 15f) * (1f - Mathf.Exp(-3.2f * e)), sx = bx + Mathf.Cos(an) * d, sy = by + Mathf.Sin(an) * d + 7f * e * e; if (sy < 42f) Rc(sx, sy, 1.6f, 1.6f, A(Color.Lerp(Color.white, c, Mathf.Clamp01(e * 4f)), Mathf.Pow(1f - f, 0.8f))); }
            }
            // the stand behind them, closer than in the intro, and the roof rim
            Tex(farTex, -40f, 42f, 400f, 90f, new Rect(0f, 0f, 1f, 1f), 0.85f);
            Rc(0, 36f, VW, 7, K(0x2b2d44)); Rc(0, 36f, VW, 1, steelHi);
            for (int i = 0; i < 40; i++) Rc(3f + i * 8f, 38f, 3, 3, A(gold, 0.55f + 0.45f * Mathf.Sin(T * 5f - i * 0.8f)));
            for (int i = 0; i < 26; i++)
            {   // camera flashes in the stand
                float ph = Mathf.Floor(T * 8f + i * 1.9f), h = Hs(ph * 1.3f + i * 7f); if (h > (up > 0f ? 0.6f : 0.25f)) continue;
                float fx = Hs(ph + i * 3f) * VW, fy = 48f + Hs(ph * 2.1f + i) * 62f; Rc(fx - 1f, fy - 1f, 3, 3, A(Color.white, 0.8f)); Rc(fx - 3f, fy, 7, 1, A(Color.white, 0.4f)); Rc(fx, fy - 3f, 1, 7, A(Color.white, 0.4f));
            }
            // beams that swing in to him
            soft = true;
            for (int b = 0; b < 6; b++)
            {
                float lx = 20f + b * 56f, aim = Mathf.Lerp(lx + 50f * Mathf.Sin(T * 0.9f + b * 1.7f), 160f, 0.35f + 0.55f * Smooth(up / 0.7f)); Color bc = b % 2 == 0 ? K(0xfff0c0) : K(0xffa0c8);
                for (int j = 0; j < 36; j++) { float q = j / 36f, w = 3f + 24f * q; Rc(Mathf.Lerp(lx, aim, q) - w / 2f, 42f + j * 3f, w, 3f, A(bc, 0.075f * (1f - 0.4f * q))); }
            }
            soft = false;
            // the floor, with the chequered line running across it
            Rc(0, 128f, VW, 52, K(0x221a34)); Rc(0, 128f, VW, 1, steelHi);
            for (int j = 0; j < 8; j++) Rc(0, 129f + j * 3f, VW, 3, new Color(0.5f, 0.35f, 0.6f, 0.12f * (1f - j / 8f)));
            for (int i = 0; i < 40; i++) for (int j = 0; j < 2; j++) Rc(i * 8f, 152f + j * 4f, 8, 4, ((i + j) & 1) == 0 ? K(0xd8d4e6) : K(0x120e1e));
            // the podium: 2, 1, 3
            void Step(float cx, float top, float w, Color col, string no)
            {
                Rc(cx - w / 2f, top, w, 152f - top, steel); Rc(cx - w / 2f, top, 1, 152f - top, steelHi); Rc(cx + w / 2f - 1f, top, 1, 152f - top, dark);
                Rc(cx - w / 2f - 1f, top, w + 2f, 2, Color.Lerp(col, Color.white, 0.5f)); Rc(cx - w / 2f - 1f, top + 2f, w + 2f, 1, col); Rc(cx - w / 2f, top + 3f, w, 1, new Color(0f, 0f, 0f, 0.35f));
                float d = no == "1" ? 3f : 1.6f; Dots(no, cx, top + (152f - top) / 2f - d * 2f, d, 1f, no == "1" ? gold : Color.white);
            }
            Step(105f, 136f, 42f, K(rivalCol[0]), "2"); Step(215f, 141f, 42f, K(rivalCol[1]), "3"); Step(160f, 124f, 66f, gold, "1");
            for (int i = 0; i < 8; i++) Rc(130f + i * 8f, 126.5f, 2, 1.4f, A(K(0xfff6d0), 0.6f + 0.4f * Mathf.Sin(T * 6f + i)));

            // the five others: they clap, and when the cup goes up they cheer, one after the other
            const float P = 1f / 6f;                                         // both sheets are dot for dot at 1080p
            bool dot = Mathf.Abs(sc * P - 1f) < 0.012f;
            if (winTex != null)
            {
                winTex.filterMode = dot ? FilterMode.Point : FilterMode.Bilinear;
                int[] back = { 0, 1, 4, 2, 3 };
                foreach (int r in back)
                {
                    float q = up - 0.25f - r * 0.12f, x = winX[r], y = winY[r]; bool cheer = q > 0f && (q < 2.6f || (q + r * 1.9f) % 6.5f < 1.7f); float hop = 0f; int f;
                    if (cheer) { float ph = (T * 2.1f + r * 0.23f) % 1f; hop = Mathf.Abs(Mathf.Sin(ph * Mathf.PI)) * 4f; f = hop > 2f ? 4 : 3; }
                    else { float ph = (T * (3.1f + r * 0.17f) + r * 0.37f) % 1f; f = ph < 0.5f ? 0 : (((int)(T * 0.7f + r * 1.3f)) % 3 == 0 ? 2 : 1); }
                    Rc(x - 11f, y - 0.5f, 22, 2, new Color(0f, 0f, 0f, 0.3f));
                    Tex(winTex, x - 99f * P, y - 378f * P - hop, 198f * P, 387f * P, new Rect(f / 5f, 1f - (r + 1) / 5f, 0.2f, 0.2f), 1f);
                }
            }
            // light bursts out from behind the cup
            float cupX = 162.5f, cupY = 57f;
            if (up > 0.3f)
            {
                float g = Smooth((up - 0.3f) / 0.5f); soft = true;
                for (int i = 0; i < 14; i++)
                {
                    float an = i * Mathf.PI * 2f / 14f + T * 0.25f, ca = Mathf.Cos(an), sa = Mathf.Sin(an);
                    for (int j = 2; j < 13; j++) { float d = j * 3.4f * g, w = 1f + j * 0.5f; Rc(cupX + ca * d - w / 2f, cupY + sa * d - w / 2f, w, w, A(K(0xffe9a0), 0.3f * g * (1f - j / 13f))); }
                }
                soft = false;
            }
            // him
            if (champTex != null)
            {
                int f = up < 0f ? ((int)(T * 1.6f) & 1) : (up < 0.44f ? 2 + (int)(up / 0.11f) : 6 + (int)((up - 0.44f) * 7f) % 6);
                float hop = up > 0.44f && up < 3f ? Mathf.Abs(Mathf.Sin((up - 0.44f) * 5f)) * 3f * (1f - (up - 0.44f) / 2.56f) : 0f;
                champTex.filterMode = dot ? FilterMode.Point : FilterMode.Bilinear;
                Rc(149f, 123.5f, 22, 1.5f, new Color(0f, 0f, 0f, 0.35f));
                Tex(champTex, 160f - 135f * P, 124.5f - 450f * P - hop, 270f * P, 468f * P, new Rect(f % 6 / 6f, f < 6 ? 0.5f : 0f, 1f / 6f, 0.5f), 1f);
                if (up > 0.44f) for (int i = 0; i < 4; i++)
                {   // glints on the cup
                    float q = (T * 0.8f + i * 0.27f) % 1f, sz = 4f * Mathf.Sin(q * Mathf.PI), gx = cupX + (Hs(i * 3.3f + Mathf.Floor(T * 0.8f + i * 0.27f)) - 0.5f) * 16f, gy = cupY - 6f + Hs(i * 5.1f + Mathf.Floor(T * 0.8f + i * 0.27f)) * 14f;
                    Rc(gx - sz, gy - 0.4f, sz * 2f, 0.8f, A(Color.white, 0.95f)); Rc(gx - 0.4f, gy - sz, 0.8f, sz * 2f, A(Color.white, 0.95f));
                }
            }
            // confetti
            if (up > 0.2f) for (int i = 0; i < 110; i++)
            {
                float h = Hs(i * 1.7f), h2 = Hs(i * 4.1f + 3f), sp = 26f + h * 26f, fall = (up - 0.2f) * sp - h2 * 170f; if (fall < 0f) continue;
                float cy = fall % 186f - 6f, w = 0.6f + 1.9f * Mathf.Abs(Mathf.Sin(T * 5f + i));
                Rc(Hs(i * 9.3f) * VW + Mathf.Sin(T * 2f + i) * 5f, cy, w, 2.6f, A(new[] { K(0xff3b6b), gold, K(0x3fd0ff), Color.white, K(0x7ae06a), K(0xc77dff) }[i % 6], 0.92f));
            }
            if (up > 0.3f && up < 0.75f) Rc(0, 0, VW, VH, new Color(1f, 1f, 0.92f, 0.5f * (1f - (up - 0.3f) / 0.45f)));                // one flash as it goes up
            // the words
            float wa = Smooth((up - 0.9f) / 0.4f);
            if (wa > 0f)
            {
                Rc(0, 0, VW, 34f * wa, new Color(0.04f, 0.02f, 0.1f, 0.5f)); Rc(0, 34f * wa, VW, 1, gold);
                Rc(0, VH - 22f * wa, VW, 22f, new Color(0.04f, 0.02f, 0.1f, 0.84f)); Rc(0, VH - 22f * wa, VW, 1, gold);
                Txt("DUSK CHAMPION", 0, 2f, VW, 22f, bigStyle, A(gold, wa), 0.9f);
                Txt("CONQUEROR OF THE DUNES", 0, 22.5f, VW, 10f, subStyle, new Color(1f, 1f, 1f, wa), 0.6f);
                const string end = "From a wreck in the sand to the top of the world. They all know his name now.";
                float ta = up - 1.5f; if (ta > 0f) Txt(Typed(end, ta, 30f), 12f, VH - 18.5f, VW - 24f, 10f, subStyle, new Color(1f, 0.97f, 0.88f), 0.6f);
                typedAll = typedAll || ta * 30f >= end.Length;
            }
            float black = 1f - Smooth(t / 0.7f); if (black > 0.001f) Rc(0, 0, VW, VH, new Color(0.02f, 0.01f, 0.06f, black));
        }

        // ---------------- story cards ----------------

        void DrawCard()
        {
            var lines = rematch ? new[] { "FINAL ROUND, AGAIN", "THE ENDLESS CASTLE", "So close. But the cup only goes to the driver who crosses that line first. He wipes the dust off the glass and rolls back onto the grid." } : CardText(cardLevel);
            float tod = cardLevel == LevelId.Sand ? 0.9f : (cardLevel == LevelId.Castle ? 1.8f : 1.2f);

            // backdrop: the level's sky, scrolling dunes, a road, and the finished car driving across
            float cam = t * 40f;
            Desert(cam, tod);
            if (cardLevel == LevelId.Castle) CastleSilhouette(cam);
            if (cardLevel == LevelId.Beach) SeaStrip(tod);

            // road
            Rc(0, 150, VW, 30, K(0x2a2236));
            Rc(0, 150, VW, 1, K(0xff5c8a)); Rc(0, 179, VW, 1, K(0xff5c8a));
            for (int i = -1; i < 12; i++) Rc(((i * 32f - cam * 2.2f) % 384f + 384f) % 384f - 32f, 164, 16, 2, K(0xffd166));

            var p = new CarPose { paint = 99f, wheelF = 1f, wheelR = 1f, lights = 1f };
            p.spin = t * 24f;
            float slide = Ease(t / 1.1f);
            float cx = Mathf.Lerp(-50f, 150f, slide);
            float bob = Mathf.Round(Mathf.Sin(t * 14f) * 0.6f);
            // park the car on the road: Car() draws on the desert ground line, so shift the drawing origin
            carDrawOffset(cx, 168f + bob, tod, p);

            // text panel
            float pa = Smooth((t - 0.2f) / 0.5f);
            Rc(0, 0, VW, 92f * pa, new Color(0.04f, 0.02f, 0.1f, 0.78f));
            Rc(0, 92f * pa, VW, 1, K(0xff5c8a));
            if (pa > 0.9f)
            {
                Txt(lines[0], 0, 6f, VW, 10f, subStyle, K(0xffd166));
                Txt(lines[1], 0, 16f, VW, 22f, bigStyle, K(0xfff5dc));
                string body = Typed(lines[2], t - 0.9f, 38f);
                Txt(body, 30f, 42f, VW - 60f, 46f, subStyle, new Color(1f, 0.96f, 0.86f));
                typedAll = typedAll || (t - 0.9f) * 38f >= lines[2].Length;
            }
        }

        void carDrawOffset(float screenX, float groundY, float tod, CarPose p)
        {
            // Car() reads the ground from GroundY(world x); here the road is flat, so draw with a fixed world x
            // whose ground is close, then nudge: simplest is to temporarily draw relative to a flat ground.
            flatGround = true; flatY = groundY;
            Car(screenX, 0f, tod, p);
            flatGround = false;
        }

        bool flatGround; float flatY;

        void CastleSilhouette(float cam)
        {
            Color c = K(0x2a0f26);
            float off = -(cam * 0.2f) % 400f;
            for (int rep = 0; rep < 2; rep++)
            {
                float x = off + rep * 400f + 120f;
                Rc(x, 70, 60, 42, c);
                for (int i = 0; i < 6; i++) Rc(x + i * 10, 66, 6, 4, c);
                Rc(x - 14, 52, 12, 60, c); Rc(x + 62, 48, 12, 64, c);
                Rc(x - 16, 48, 16, 4, c); Rc(x + 60, 44, 16, 4, c);
                Rc(x + 24, 36, 12, 34, c); Rc(x + 22, 32, 16, 4, c);
                Rc(x + 28, 78, 4, 8, K(0xffb35a)); Rc(x - 10, 62, 3, 5, K(0xffb35a)); Rc(x + 66, 60, 3, 5, K(0xffb35a));
            }
        }

        void SeaStrip(float tod)
        {
            Color sea = Color.Lerp(K(0x2a6fb0), K(0x3a1a60), tod / 2f);
            Rc(0, 104, VW, 10, sea);
            for (int i = 0; i < 16; i++)
            {
                float x = ((i * 23f + Time.unscaledTime * 6f) % 340f) - 10f;
                Rc(x, 106f + (i % 3) * 3f, 6, 1, A(Color.white, 0.5f));
            }
        }
    }
}
