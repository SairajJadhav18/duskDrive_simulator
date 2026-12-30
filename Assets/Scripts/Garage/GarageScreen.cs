using System.Collections.Generic;
using UnityEngine;

namespace DuskDrift
{
    /// <summary>
    /// Car select. The chosen car sits on a lit turntable as a flipbook of 72 pre-rendered angles, so it can
    /// spin through a full 360 degrees; changing car whips it round a full turn and swaps the model mid-spin.
    /// Each class offers three models (Q/E or the arrows under the car).
    /// Layout: back arrow, car name and class badge top-left, track picker under them, a big stat sheet on
    /// the right, car cards along the bottom and the SELECT button bottom-right.
    /// Keys: A/D or arrows change car, W/S change track, Enter or Space to race, Esc to go back.
    /// Mouse: click a card, the track arrows or SELECT; drag the car to turn it.
    /// </summary>
    public class GarageScreen : MonoBehaviour
    {
        public System.Action<CarModel, string, LevelId> Selected;
        public System.Action Back;
        public bool CanGoBack;
        /// <summary>Level select (a race against rivals) or a solo time trial against your ghost. Set before Show, read when Selected fires.</summary>
        public bool TimeTrial;

        public CarModel Car { get; private set; } = CarModel.Racecar;
        public LevelId Level { get; private set; } = LevelId.Beach;
        /// <summary>The chosen model (art id) for each class.</summary>
        readonly string[] artIds = new string[CarSpec.Count];
        public string ArtId => artIds[(int)Car];

        const float CarWorldWidth = 6.4f;   // world width of one 6 m garage frame (the turntable is about 10 wide)
        const float RestAngle = 140f;       // three-quarter front view

        Camera cam;
        Transform root, carRoot;
        SpriteRenderer carSr, shadowSr;
        Sprite[] frames;
        readonly List<Object> owned = new List<Object>();
        readonly List<Object> carOwned = new List<Object>();
        readonly Dictionary<string, Texture2D> icons = new Dictionary<string, Texture2D>();
        float angle = RestAngle, spinT = -1f, dragLast;
        string shownArt;
        bool swapped, dragging;
        GUIStyle title, badge, statLabel, statNum, cardName, cardType, button, hint, trackStyle, blurb;
        float s = -1f;
        GUIStyle small, rightBig, rightSmall, noticeStyle, lockStyle, lockSmall;
        string notice;
        float noticeT;

        static readonly Color Accent = ThemePalette.Hex("#FFD166");
        static readonly Color Ink = ThemePalette.Hex("#FFF6E5");
        static readonly Color[] BarColors =
        {
            new Color(0.30f, 0.62f, 1f),    // speed: blue
            new Color(0.95f, 0.28f, 0.25f), // braking: red
            new Color(0.32f, 0.82f, 0.30f), // traction: green
            new Color(1f, 0.62f, 0.15f),    // power: orange
            new Color(0.70f, 0.45f, 0.95f), // weight: purple
        };
        static readonly string[] TrackBlurb =
        {
            "Palm-lined seaside sprint at sunset",
            "Sandstone canyon run under a hot sun",
            "Lantern-lit halls under a blood moon"
        };

        public void Init(Camera camera)
        {
            cam = camera;
            root = new GameObject("Garage").transform;
            root.SetParent(transform, false);

            var tex = GarageArt.Texture();
            owned.Add(tex);
            var sprite = Sprite.Create(tex, new Rect(0, 0, GarageArt.W, GarageArt.H), new Vector2(0.5f, 0.5f), 18f);
            owned.Add(sprite);
            var bg = new GameObject("Backdrop").AddComponent<SpriteRenderer>();
            bg.transform.SetParent(root, false);
            bg.sprite = sprite;
            bg.sharedMaterial = Materials.Unlit;
            bg.sortingOrder = -50;

            carRoot = new GameObject("Turntable Car").transform;
            carRoot.SetParent(root, false);
            carRoot.localPosition = new Vector3(0f, (GarageArt.Turntable.y - GarageArt.H / 2f) / 18f + 0.2f, 0f);

            // contact shadow under the car
            var shadowCv = new PixelCanvas(32) { Wrap = false };
            shadowCv.Ellipse(16, 16, 15f, 15f, 0, new Color(0f, 0f, 0f, 0.45f));
            var shTex = shadowCv.ToTexture(false, true);
            var shSp = Sprite.Create(shTex, new Rect(0, 0, 32, 32), new Vector2(0.5f, 0.5f), 32f);
            owned.Add(shTex); owned.Add(shSp);
            shadowSr = new GameObject("Shadow").AddComponent<SpriteRenderer>();
            shadowSr.transform.SetParent(carRoot, false);
            shadowSr.sprite = shSp;
            shadowSr.sharedMaterial = Materials.Unlit;
            shadowSr.sortingOrder = -1;

            carSr = new GameObject("Car").AddComponent<SpriteRenderer>();
            carSr.transform.SetParent(carRoot, false);
            carSr.sharedMaterial = Materials.Unlit;
            carSr.sortingOrder = 0;

            for (int i = 0; i < CarSpec.Count; i++)
            {
                var list = CarArtCatalog.ForClass((CarModel)i);
                string saved = PlayerPrefs.GetString(PrefKey((CarModel)i), list[0]);
                artIds[i] = CarArtCatalog.Resolve((CarModel)i, saved).Id;
                if (!Progress.ModelOwned((CarModel)i, artIds[i])) artIds[i] = list[0];
            }
            BuildCar(ArtId);
        }

        static string PrefKey(CarModel m) => "DuskDrift.CarArt." + m;

        public void Show(bool canGoBack, CarModel car, LevelId level)
        {
            CanGoBack = canGoBack;
            Level = level;
            if (car != Car) { Car = car; BuildCar(ArtId); }
            root.gameObject.SetActive(true);
            enabled = true;
            if (cam != null)
            {
                cam.orthographic = true;
                cam.orthographicSize = BaseSize;
                cam.transform.position = new Vector3(0f, 0f, -10f);
                cam.transform.rotation = Quaternion.identity;
                cam.backgroundColor = ThemePalette.Hex("#141327");
            }
        }

        public void Hide()
        {
            root.gameObject.SetActive(false);
            enabled = false;
        }

        // ---------------- the spinning car ----------------

        void BuildCar(string artId)
        {
            foreach (var o in carOwned) if (o != null) Destroy(o);
            carOwned.Clear();

            var art = CarArtCatalog.Find(artId);
            var sheet = CarSpriteBank.Get(artId + "_garage");
            int px = CarArtCatalog.GaragePx, n = CarArtCatalog.GarageFrames, cols = CarArtCatalog.GarageCols;
            frames = new Sprite[n];
            if (sheet.Valid)
            {
                var tex = new Texture2D(sheet.W, sheet.H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
                tex.SetPixels32(sheet.Px);
                tex.Apply(false, true);
                carOwned.Add(tex);
                float ppu = px / CarWorldWidth;
                for (int i = 0; i < n; i++)
                {
                    var r = new Rect((i % cols) * px, sheet.H - (i / cols + 1) * px, px, px);
                    frames[i] = Sprite.Create(tex, r, new Vector2(0.5f, CarArtCatalog.GarageAnchor), ppu);
                    carOwned.Add(frames[i]);
                }
            }
            float perM = CarWorldWidth / CarArtCatalog.GarageMeters;
            float len = (art != null ? art.Length : 4.8f) * perM;
            shadowSr.transform.localScale = new Vector3(len * 1.1f, len * 0.42f, 1f);
            shownArt = artId;
        }

        Texture2D Icon(string artId)
        {
            if (icons.TryGetValue(artId, out var t)) return t;
            var sheet = CarSpriteBank.Get(artId + "_garage");
            int frame = Mathf.RoundToInt(RestAngle / 5f) % CarArtCatalog.GarageFrames;
            var px = CarSpriteBank.Frame(sheet, frame % CarArtCatalog.GarageCols, frame / CarArtCatalog.GarageCols, CarArtCatalog.GaragePx);
            t = CarSpriteBank.ToTexture(px, CarArtCatalog.GaragePx);
            owned.Add(t);
            icons[artId] = t;
            return t;
        }

        bool Locked => !Progress.CarOwned(Car) || !Progress.ModelOwned(Car, ArtId);
        int LockPrice => !Progress.CarOwned(Car) ? Progress.CarPrice(Car) : Progress.ModelPrice(Car, ArtId);

        void Notice(string text) { notice = text; noticeT = 2.5f; }

        /// <summary>Race with this car, or buy it first if it is still locked.</summary>
        void Activate()
        {
            if (Locked)
            {
                bool ok = !Progress.CarOwned(Car) ? Progress.BuyCar(Car) : Progress.BuyModel(Car, ArtId);
                if (ok) { GameAudio.Play(Sfx.Buy); Notice("UNLOCKED!"); }
                else { GameAudio.Play(Sfx.Deny); Notice($"NEED {LockPrice - Progress.Wallet} MORE COINS"); }
                return;
            }
            GameAudio.Play(Sfx.Click);
            Selected?.Invoke(Car, ArtId, Level);
        }

        void BuyUpgrade(UpgradeKind u)
        {
            int price = Progress.UpgradePrice(Progress.UpgradeLevel(Car, u));
            if (Progress.BuyUpgrade(Car, u)) { GameAudio.Play(Sfx.Buy); Notice(u.ToString().ToUpper() + " UPGRADED"); }
            else { GameAudio.Play(Sfx.Deny); Notice($"NEED {price - Progress.Wallet} MORE COINS"); }
        }

        void ChangeModel(int dir)
        {
            GameAudio.Play(Sfx.Click);
            var list = CarArtCatalog.ForClass(Car);
            int i = System.Array.IndexOf(list, ArtId);
            artIds[(int)Car] = list[((i < 0 ? 0 : i) + dir + list.Length) % list.Length];
            if (Progress.ModelOwned(Car, ArtId)) PlayerPrefs.SetString(PrefKey(Car), ArtId);
            spinT = 0f;
            swapped = false;
        }

        void ChangeCar(int dir)
        {
            int n = ((int)Car + dir + CarSpec.Count) % CarSpec.Count;
            PickCar((CarModel)n);
        }

        void PickCar(CarModel m)
        {
            if (m == Car && spinT < 0f) return;
            GameAudio.Play(Sfx.Click);
            Car = m;
            spinT = 0f;
            swapped = false;
        }

        void ChangeLevel(int dir) { GameAudio.Play(Sfx.Click); Level = (LevelId)(((int)Level + dir + LevelThemes.Count) % LevelThemes.Count); }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;

            // Keys
            int h = GameInput.MenuHorizontal();
            if (h != 0) ChangeCar(h);
            int v = GameInput.MenuVertical();
            if (v != 0) ChangeLevel(v);
            int hot = GameInput.LevelHotkey();
            if (hot >= 0) Level = (LevelId)hot;
            if (GameInput.ModelPrevPressed()) ChangeModel(-1);
            if (GameInput.ModelNextPressed()) ChangeModel(1);
            if (GameInput.ConfirmPressed()) { Activate(); return; }
            if (GameInput.BackPressed() && CanGoBack) { Back?.Invoke(); return; }

            // The 360 whip when the car changes, otherwise a slow showroom spin (or the mouse)
            float scale = 1f;
            if (spinT >= 0f)
            {
                spinT += dt / 0.9f;
                float e = spinT < 1f ? 1f - Mathf.Pow(1f - spinT, 3f) : 1f;
                float prev = spinT - dt / 0.9f;
                float ePrev = prev < 1f ? 1f - Mathf.Pow(1f - Mathf.Max(0f, prev), 3f) : 1f;
                angle += 360f * (e - ePrev);
                if (!swapped && spinT >= 0.35f) { BuildCar(ArtId); swapped = true; }
                if (spinT >= 1f) spinT = -1f;
            }
            else if (!dragging) angle += 22f * dt;

            if (ArtId != shownArt && spinT < 0f) BuildCar(ArtId);

            int f = Mathf.RoundToInt(Mathf.Repeat(angle, 360f) / 5f) % CarArtCatalog.GarageFrames;
            if (frames != null) carSr.sprite = frames[f];
            carRoot.localScale = new Vector3(scale, scale, 1f);
            carSr.color = Locked ? new Color(0.22f, 0.22f, 0.3f, 1f) : Color.white;
            noticeT = Mathf.Max(0f, noticeT - dt);
        }

        /// <summary>
        /// Each time the vehicle changes the camera pushes in on the turntable while the car whips round and
        /// swaps, then eases back out: a quick zoom in, a slower zoom out.
        /// </summary>
        void LateUpdate() => ApplyZoom();

        void ApplyZoom()
        {
            if (cam == null) return;
            float z = 0f;
            if (spinT >= 0f && spinT < 1f)
            {
                float t = spinT;
                float u = t < ZoomPeak ? t / ZoomPeak : 1f - (t - ZoomPeak) / (1f - ZoomPeak);
                z = u * u * (3f - 2f * u);
            }
            float size = BaseSize - ZoomAmount * z;
            cam.orthographicSize = size;
            // aim at the car, not the middle of the room, so the push-in lands on it
            float focus = 1f - size / BaseSize;
            cam.transform.position = new Vector3(0f, carRoot.localPosition.y * focus, -10f);
        }

        const float BaseSize = 5f, ZoomAmount = 0.95f, ZoomPeak = 0.35f;

        // ---------------- interface ----------------

        void Styles()
        {
            float scale = Screen.height / 1080f;
            if (title != null && Mathf.Approximately(scale, s)) return;
            s = scale;
            GUIStyle Make(int size, TextAnchor a, FontStyle f = FontStyle.Bold) => new GUIStyle(GUI.skin.label)
            {
                fontSize = Mathf.Max(8, Mathf.RoundToInt(size * s)), fontStyle = f, alignment = a, wordWrap = false, clipping = TextClipping.Overflow
            };
            title = Make(78, TextAnchor.UpperLeft, FontStyle.BoldAndItalic);
            badge = Make(24, TextAnchor.MiddleCenter);
            statLabel = Make(24, TextAnchor.LowerLeft);
            statNum = Make(46, TextAnchor.LowerRight, FontStyle.BoldAndItalic);
            cardName = Make(24, TextAnchor.UpperLeft);
            cardType = Make(18, TextAnchor.UpperLeft, FontStyle.Normal);
            button = Make(40, TextAnchor.MiddleCenter, FontStyle.BoldAndItalic);
            hint = Make(18, TextAnchor.MiddleCenter, FontStyle.Normal);
            trackStyle = Make(30, TextAnchor.MiddleLeft);
            blurb = Make(22, TextAnchor.UpperLeft, FontStyle.Normal);
            blurb.wordWrap = true;
            small = Make(20, TextAnchor.MiddleCenter);
            rightBig = Make(44, TextAnchor.MiddleRight, FontStyle.BoldAndItalic);
            rightSmall = Make(20, TextAnchor.MiddleRight);
            noticeStyle = Make(44, TextAnchor.MiddleCenter, FontStyle.BoldAndItalic);
            lockStyle = Make(30, TextAnchor.MiddleCenter, FontStyle.BoldAndItalic);
            lockSmall = Make(20, TextAnchor.MiddleCenter);
        }

        static void DrawStar(Rect r, bool on)
        {
            var old = GUI.color;
            GUI.color = on ? Color.white : new Color(0f, 0f, 0f, 0.5f);
            GUI.DrawTexture(r, UiKit.Tex("star", ResultsArt.Star));
            GUI.color = old;
        }

        static void Box(Rect r, Color c)
        {
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = old;
        }

        /// <summary>Text with a drop shadow. The shadow offset grows with the font, so small text is not smeared into a double image.
        /// With fit, the font shrinks until the text fits the rectangle's width instead of spilling out of its frame.</summary>
        void Label(Rect r, string text, GUIStyle st, Color c, bool fit = false)
        {
            int oldSize = st.fontSize;
            if (fit && !string.IsNullOrEmpty(text))
            {
                float w = st.CalcSize(new GUIContent(text)).x;
                if (w > r.width) st.fontSize = Mathf.Max(8, Mathf.FloorToInt(oldSize * r.width / w));
            }
            var old = st.normal.textColor;
            float o = Mathf.Max(1f, Mathf.Round(st.fontSize / 20f));
            st.normal.textColor = new Color(0f, 0f, 0f, 0.55f);
            GUI.Label(new Rect(r.x + o, r.y + o, r.width, r.height), text, st);
            st.normal.textColor = c;
            GUI.Label(r, text, st);
            st.normal.textColor = old;
            st.fontSize = oldSize;
        }

        bool Clicked(Rect r)
        {
            var e = Event.current;
            if (e.type == EventType.MouseDown && e.button == 0 && r.Contains(e.mousePosition)) { e.Use(); return true; }
            return false;
        }

        void OnGUI()
        {
            Styles();
            float W = Screen.width, H = Screen.height;
            var spec = CarSpec.Upgraded(Car);
            var e = Event.current;

            // Drag the car round
            var carArea = new Rect(W * 0.2f, H * 0.3f, W * 0.45f, H * 0.5f);
            if (e.type == EventType.MouseDown && e.button == 0 && carArea.Contains(e.mousePosition)) { dragging = true; dragLast = e.mousePosition.x; }
            if (e.type == EventType.MouseDrag && dragging) { angle += (e.mousePosition.x - dragLast) * 0.5f; dragLast = e.mousePosition.x; }
            if (e.type == EventType.MouseUp) dragging = false;

            float k = Mathf.Max(1f, Mathf.Round(4f * s));

            // ---- top left: back arrow, name, class badge, track picker ----
            float x0 = 48f * s, y0 = 40f * s;
            if (CanGoBack)
            {
                var back = new Rect(x0, y0 + 14f * s, 64f * s, 64f * s);
                if (UiKit.IconButton(back, Glyph.Back, ButtonSkin.Orange, k)) { Back?.Invoke(); return; }
                x0 += 88f * s;
            }
            Label(new Rect(x0, y0, 900f * s, 100f * s), spec.name, title, Ink);
            var art = CarArtCatalog.Find(ArtId);
            var badgeRect = new Rect(x0 + 4f * s, y0 + 104f * s, 260f * s, 40f * s);
            Box(badgeRect, Accent);
            var old = badge.normal.textColor; badge.normal.textColor = ThemePalette.Hex("#1B1530");
            GUI.Label(badgeRect, spec.type, badge); badge.normal.textColor = old;
            GUI.Label(new Rect(x0 + 4f * s, y0 + 156f * s, 560f * s, 90f * s), spec.blurb, blurb);

            // ---- left: the chosen track, with its picture, map, difficulty and stars ----
            TrackPanel(48f * s, 262f * s, k);

            // ---- under the car: model picker (name, body and count on one bar; a lock price on a line below) ----
            var models = CarArtCatalog.ForClass(Car);
            int mi = System.Array.IndexOf(models, ArtId);
            float mw = 560f * s, mx = W * 0.5f - mw * 0.5f, my = H * 0.79f, mh = 48f * s;
            var mLeft = new Rect(mx, my, mh, mh);
            var mRight = new Rect(mx + mw - mh, my, mh, mh);
            UiKit.Inset(new Rect(mLeft.xMax + 4f * s, my + 2f * s, mRight.x - mLeft.xMax - 8f * s, mh - 4f * s), k);
            bool modelL = UiKit.IconButton(mLeft, Glyph.Left, ButtonSkin.Orange, k);
            bool modelR = UiKit.IconButton(mRight, Glyph.Right, ButtonSkin.Orange, k);
            var mid = new GUIStyle(trackStyle) { alignment = TextAnchor.MiddleCenter };
            Label(new Rect(mLeft.xMax + 14f * s, my + 2f * s, mw - 2f * mh - 28f * s, mh - 4f * s), art != null ? $"{art.DisplayName}  ·  {art.Body}   {mi + 1}/{models.Length}" : "", mid, Ink, true);
            if (!Progress.ModelOwned(Car, ArtId))
            {
                var lockLine = new GUIStyle(hint) { alignment = TextAnchor.MiddleCenter };
                Label(new Rect(mx, my + mh + 2f * s, mw, 22f * s), $"LOCKED  ·  {Progress.ModelPrice(Car, ArtId)} COINS", lockLine, Accent, true);
            }
            if (modelL) ChangeModel(-1);
            if (modelR) ChangeModel(1);

            // ---- right: stat sheet ----
            float pw = 500f * s, px = W - pw - 48f * s, py = 110f * s, rowH = 84f * s;
            float specsH = rowH * 4f + 172f * s;
            UiKit.Panel(new Rect(px, py, pw, specsH), k);
            Label(new Rect(px + 46f * s, py + 30f * s, pw, 40f * s), "SPECS", cardName, Accent);
            string[] names = { "SPEED", "BRAKING", "TRACTION", "POWER", "WEIGHT" };
            float[] vals = { spec.SpeedStat, spec.BrakingStat, spec.TractionStat, spec.PowerStat, spec.WeightStat };
            for (int i = 0; i < 5; i++)
            {
                float ry = py + 56f * s + i * rowH;
                Label(new Rect(px + 50f * s, ry, 300f * s, 52f * s), names[i], statLabel, new Color(1f, 1f, 1f, 0.8f));
                Label(new Rect(px, ry, pw - 50f * s, 56f * s), Mathf.RoundToInt(vals[i] * 10f).ToString(), statNum, Ink);
                UiKit.Bar(new Rect(px + 46f * s, ry + 58f * s, pw - 92f * s, 24f * s), vals[i] / 10f, BarColors[i], k * 0.5f);
            }

            // ---- wallet ----
            var coinTex = UiKit.Tex("coin", ResultsArt.Coin);
            GUI.DrawTexture(new Rect(px + pw - 330f * s, 38f * s, 48f * s, 48f * s), coinTex);
            Label(new Rect(px + pw - 270f * s, 34f * s, 270f * s, 56f * s), Progress.Wallet.ToString("N0"), rightBig, Accent);

            // ---- tune-up ----
            float uy = py + specsH + 14f * s;
            UiKit.Panel(new Rect(px, uy, pw, 250f * s), k);
            Label(new Rect(px + 46f * s, uy + 24f * s, pw, 34f * s), "TUNE-UP", cardName, Accent);
            if (!Progress.CarOwned(Car))
                Label(new Rect(px + 46f * s, uy + 80f * s, pw - 92f * s, 100f * s), "Unlock this car to tune it.", blurb, new Color(1f, 1f, 1f, 0.8f));
            else
            {
                string[] upNames = { "ENGINE", "BRAKES", "TYRES" };
                for (int i = 0; i < 3; i++)
                {
                    var u = (UpgradeKind)i;
                    int lv = Progress.UpgradeLevel(Car, u);
                    float ry = uy + 64f * s + i * 52f * s;
                    Label(new Rect(px + 50f * s, ry, 150f * s, 44f * s), upNames[i], cardName, Ink);
                    for (int pip = 0; pip < Progress.MaxUpgrade; pip++)
                        Box(new Rect(px + 190f * s + pip * 40f * s, ry + 12f * s, 34f * s, 20f * s), pip < lv ? BarColors[3] : new Color(1f, 1f, 1f, 0.15f));
                    var br = new Rect(px + pw - 46f * s - 190f * s, ry, 190f * s, 44f * s);
                    if (lv >= Progress.MaxUpgrade) Label(br, "MAX", small, Accent);
                    else
                    {
                        int price = Progress.UpgradePrice(lv);
                        if (UiKit.Button(br, "UPGRADE  " + price, small, Progress.CanAfford(price) ? ButtonSkin.Orange : ButtonSkin.Steel, k * 0.5f, Ink)) BuyUpgrade(u);
                    }
                }
            }

            // ---- left column: today's challenges and the next unlock ----
            float lx = 48f * s, ly = 470f * s;
            UiKit.Panel(new Rect(lx, ly, 560f * s, 236f * s), k);
            Label(new Rect(lx + 46f * s, ly + 22f * s, 400f * s, 34f * s), "TODAY'S CHALLENGES", cardName, Accent);
            var dailies = Progress.Daily();
            for (int i = 0; i < dailies.Length; i++)
            {
                var d = dailies[i];
                float ry = ly + 64f * s + i * 54f * s;
                Color c = d.Done ? new Color(0.5f, 0.95f, 0.5f) : Ink;
                Label(new Rect(lx + 50f * s, ry, 400f * s, 44f * s), d.Text, cardType, c);
                Label(new Rect(lx + 360f * s, ry, 150f * s, 44f * s), d.Done ? "DONE" : "+" + d.Reward, rightSmall, d.Done ? c : Accent);
            }
            if (Progress.NextUnlock(out string nextName, out int nextPrice))
            {
                float ny = ly + 252f * s;
                Label(new Rect(lx + 4f * s, ny, 380f * s, 30f * s), $"NEXT UNLOCK:  {nextName}", cardName, Ink, true);
                Label(new Rect(lx + 380f * s, ny, 176f * s, 30f * s), $"{Mathf.Min(Progress.Wallet, nextPrice)} / {nextPrice}", rightSmall, Accent, true);
                UiKit.Inset(new Rect(lx, ny + 36f * s, 560f * s, 40f * s), k);
                UiKit.Bar(new Rect(lx + 12f * s, ny + 44f * s, 536f * s, 24f * s), Mathf.Clamp01(Progress.Wallet / (float)nextPrice), Accent, k * 0.5f);
            }
            if (noticeT > 0f)
                Label(new Rect(W * 0.5f - 400f * s, H * 0.2f, 800f * s, 60f * s), notice, noticeStyle, new Color(1f, 0.9f, 0.4f, Mathf.Clamp01(noticeT)));

            // ---- bottom: car cards ----
            float cw = 330f * s, ch = 130f * s, cy = H - ch - 36f * s, cx = 48f * s;
            for (int i = 0; i < CarSpec.Count; i++)
            {
                var cs = CarSpec.Upgraded((CarModel)i);
                var r = new Rect(cx + i * (cw + 16f * s), cy, cw, ch);
                bool sel = (int)Car == i;
                UiKit.Nine(r, UiKit.ButtonTex(sel ? ButtonSkin.Orange : ButtonSkin.Steel), UiArt.ButtonSize, UiArt.ButtonBorder, k, Color.white);
                if (sel) UiKit.Nine(new Rect(r.x + 3f * k, r.y + 3f * k, r.width - 6f * k, r.height - 6f * k), UiKit.ButtonTex(ButtonSkin.Steel), UiArt.ButtonSize, UiArt.ButtonBorder, k * 0.5f, Color.white);
                GUI.DrawTextureWithTexCoords(new Rect(r.x + 6f * s, r.y + 12f * s, 112f * s, 106f * s), Icon(artIds[i]), new Rect(0.18f, 0.12f, 0.64f, 0.6f));
                Label(new Rect(r.x + 124f * s, r.y + 20f * s, 195f * s, 30f * s), cs.name.Replace("MONSTER ", ""), cardName, sel ? Accent : Ink, true);
                Label(new Rect(r.x + 124f * s, r.y + 54f * s, 190f * s, 30f * s), cs.type, cardType, new Color(1f, 1f, 1f, 0.75f), true);
                Label(new Rect(r.x + 124f * s, r.y + 82f * s, 190f * s, 30f * s), $"TOP {Mathf.RoundToInt(cs.TopSpeed * 0.024f)} km/h", cardType, new Color(1f, 1f, 1f, 0.75f), true);
                if (!Progress.CarOwned((CarModel)i))
                {
                    Box(r, new Color(0f, 0f, 0.05f, 0.55f));
                    Label(new Rect(r.x, r.y + 28f * s, r.width, 40f * s), "LOCKED", lockStyle, Accent);
                    Label(new Rect(r.x, r.y + 72f * s, r.width, 36f * s), Progress.CarPrice((CarModel)i) + " COINS", lockSmall, Ink);
                }
                if (Clicked(r)) PickCar((CarModel)i);
            }

            // ---- bottom right: select ----
            float pulse = 1f + 0.025f * Mathf.Sin(Time.unscaledTime * 4f);
            var selBase = new Rect(W - 408f * s, H - 170f * s, 360f * s, 110f * s);
            var sel2 = new Rect(selBase.center.x - selBase.width * pulse / 2f, selBase.center.y - selBase.height * pulse / 2f, selBase.width * pulse, selBase.height * pulse);
            string selText = Locked ? "BUY  " + LockPrice : (TimeTrial ? "START  >" : "SELECT  >");
            var selSkin = !Locked ? ButtonSkin.Green : (Progress.CanAfford(LockPrice) ? ButtonSkin.Orange : ButtonSkin.Steel);
            if (UiKit.Button(sel2, selText, button, selSkin, k, ThemePalette.Hex("#FFF6E5"))) { Activate(); return; }

            Label(new Rect(12f * s, H - 30f * s, W - 24f * s, 26f * s),
                "A/D: car  ·  Q/E: model  ·  W/S: track  ·  drag: turn car  ·  ENTER: go" + (CanGoBack ? "  ·  ESC: back" : ""),
                hint, new Color(1f, 1f, 1f, 0.7f), true);
        }

        /// <summary>
        /// The chosen track in one panel: a still of its scenery with the map in the corner, arrows and name, difficulty, a one-line
        /// blurb and the stars. Everything sits on the panel, so nothing is drawn straight over the garage props.
        /// </summary>
        void TrackPanel(float x, float y, float k)
        {
            var info = TrackPreview.InfoFor(Level);
            var pv = TrackPreview.Get(Level);
            float pw = 560f * s, ph = 196f * s;
            UiKit.Panel(new Rect(x, y, pw, ph), k);

            var img = new Rect(x + 26f * s, y + 26f * s, 232f * s, 232f * s * TrackPreview.H / TrackPreview.W);
            GUI.DrawTexture(img, pv.Scene);
            float ms = 62f * s;
            GUI.DrawTexture(new Rect(img.xMax - ms - 4f * s, img.yMax - ms - 4f * s, ms, ms), pv.Map);
            Label(new Rect(img.x, img.yMax + 6f * s, img.width, 24f * s), TimeTrial ? "TIME TRIAL" : "LEVEL SELECT", hint, TimeTrial ? new Color(1f, 0.55f, 0.7f) : new Color(0.55f, 0.95f, 0.45f), true);

            float cx = img.xMax + 18f * s, cw = x + pw - 26f * s - cx;
            // arrows and name
            var left = new Rect(cx, y + 24f * s, 40f * s, 40f * s);
            var right = new Rect(cx + cw - 40f * s, y + 24f * s, 40f * s, 40f * s);
            bool trackL = UiKit.IconButton(left, Glyph.Left, ButtonSkin.Orange, k * 0.75f);
            bool trackR = UiKit.IconButton(right, Glyph.Right, ButtonSkin.Orange, k * 0.75f);
            Label(new Rect(left.xMax + 6f * s, y + 24f * s, cw - 92f * s, 40f * s), info.Name, trackStyle, Ink, true);
            // difficulty and length
            Color[] diffCol = { new Color(0.45f, 0.9f, 0.4f), new Color(1f, 0.78f, 0.2f), new Color(1f, 0.35f, 0.3f) };
            float ry = y + 76f * s;
            for (int d = 0; d < 3; d++)
                Box(new Rect(cx + d * 24f * s, ry + 5f * s, 20f * s, 14f * s), d < info.Difficulty ? diffCol[info.Difficulty - 1] : new Color(1f, 1f, 1f, 0.18f));
            Label(new Rect(cx + 80f * s, ry, cw - 80f * s, 24f * s), info.DifficultyName + "  ·  " + info.Laps, hint, diffCol[info.Difficulty - 1], true);
            // one line about the track
            var bl = new GUIStyle(cardType) { wordWrap = true, fontSize = Mathf.Max(8, Mathf.RoundToInt(17f * s)) };
            var oldCol = bl.normal.textColor;
            GUI.Label(new Rect(cx, ry + 30f * s, cw, 44f * s), info.Blurb, WithColor(bl, new Color(1f, 1f, 1f, 0.8f)));
            // stars earned, and what the next one needs
            int stars = Progress.Stars(Level);
            float sy = y + ph - 26f * s - 26f * s;
            for (int i = 0; i < 3; i++) DrawStar(new Rect(cx + i * 28f * s, sy, 24f * s, 24f * s), i < stars);
            Label(new Rect(cx + 90f * s, sy - 1f * s, cw - 90f * s, 26f * s),
                stars >= 3 ? "ALL 3 STARS!" : "NEXT: " + Progress.StarRule(stars + 1).ToUpper(), hint, stars >= 3 ? Accent : new Color(1f, 0.9f, 0.5f, 0.95f), true);

            if (trackL) ChangeLevel(-1);
            if (trackR) ChangeLevel(1);
        }

        static GUIStyle WithColor(GUIStyle st, Color c) { st.normal.textColor = c; return st; }

        void OnDestroy()
        {
            TrackPreview.Dispose();
            foreach (var o in owned) if (o != null) Destroy(o);
            foreach (var o in carOwned) if (o != null) Destroy(o);
        }
    }
}
