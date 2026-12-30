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

            float ty = y0 + 250f * s;
            Label(new Rect(x0 + 4f * s, ty, 200f * s, 30f * s), "TRACK", hint, new Color(1f, 1f, 1f, 0.7f));
            var left = new Rect(x0, ty + 34f * s, 56f * s, 56f * s);
            var right = new Rect(x0 + 470f * s, ty + 34f * s, 56f * s, 56f * s);
            UiKit.Inset(new Rect(left.xMax + 4f * s, left.y + 2f * s, right.x - left.xMax - 8f * s, left.height - 4f * s), k);
            bool trackL = UiKit.IconButton(left, Glyph.Left, ButtonSkin.Orange, k);
            bool trackR = UiKit.IconButton(right, Glyph.Right, ButtonSkin.Orange, k);
            var theme = LevelThemes.Get(Level);
            // The name has the whole box to itself (it shrinks to fit); the stars sit on the line below
            Label(new Rect(left.xMax + 18f * s, left.y, right.x - left.xMax - 36f * s, left.height), theme.name, trackStyle, Ink, true);
            Label(new Rect(x0 + 4f * s, left.yMax + 6f * s, 520f * s, 30f * s), $"{(int)Level + 1}/3  ·  {TrackBlurb[(int)Level]}", cardType, new Color(1f, 1f, 1f, 0.75f), true);
            int stars = Progress.Stars(Level);
            float starY = left.yMax + 40f * s, starS = 28f * s;
            for (int i = 0; i < 3; i++)
                DrawStar(new Rect(x0 + 4f * s + i * (starS + 4f * s), starY, starS, starS), i < stars);
            float starTextX = x0 + 4f * s + 3f * (starS + 4f * s) + 10f * s;
            Label(new Rect(starTextX, starY - 1f * s, x0 + 530f * s - starTextX, 30f * s),
                stars >= 3 ? "ALL 3 STARS!" : $"NEXT STAR: {Progress.StarRule(stars + 1).ToUpper()}", cardType, stars >= 3 ? Accent : new Color(1f, 0.9f, 0.5f, 0.9f), true);
            if (trackL) ChangeLevel(-1);
            if (trackR) ChangeLevel(1);

            // ---- top centre: a preview of the chosen track ----
            TrackPanel(W, k);

            // ---- under the car: model picker ----
            var models = CarArtCatalog.ForClass(Car);
            int mi = System.Array.IndexOf(models, ArtId);
            float mw = 560f * s, mx = W * 0.5f - mw * 0.5f, my = H * 0.745f;
            var mLeft = new Rect(mx, my, 56f * s, 56f * s);
            var mRight = new Rect(mx + mw - 56f * s, my, 56f * s, 56f * s);
            UiKit.Inset(new Rect(mLeft.xMax + 4f * s, my + 2f * s, mRight.x - mLeft.xMax - 8f * s, 52f * s), k);
            bool modelL = UiKit.IconButton(mLeft, Glyph.Left, ButtonSkin.Orange, k);
            bool modelR = UiKit.IconButton(mRight, Glyph.Right, ButtonSkin.Orange, k);
            var mid = new GUIStyle(trackStyle) { alignment = TextAnchor.MiddleCenter };
            // The name and body type fit between the arrows; the count and any lock price go on a small line below
            Label(new Rect(mLeft.xMax + 12f * s, my + 2f * s, mw - 112f * s - 24f * s, 52f * s), art != null ? $"{art.DisplayName}  ·  {art.Body}" : "", mid, Ink, true);
            bool modelLocked = !Progress.ModelOwned(Car, ArtId);
            var sub = new GUIStyle(hint) { alignment = TextAnchor.MiddleCenter };
            Label(new Rect(mx, my + 58f * s, mw, 24f * s), $"{mi + 1} / {models.Length}" + (modelLocked ? $"   ·   LOCKED  {Progress.ModelPrice(Car, ArtId)} COINS" : ""), sub, modelLocked ? Accent : new Color(1f, 1f, 1f, 0.75f), true);
            if (modelL) ChangeModel(-1);
            if (modelR) ChangeModel(1);

            // ---- right: stat sheet ----
            float pw = 500f * s, px = W - pw - 48f * s, py = 110f * s, rowH = 90f * s;
            UiKit.Panel(new Rect(px, py, pw, rowH * 5f + 70f * s), k);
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
            float uy = py + rowH * 5f + 70f * s + 14f * s;
            UiKit.Panel(new Rect(px, uy, pw, 232f * s), k);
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
                    float ry = uy + 64f * s + i * 54f * s;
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
                Label(new Rect(lx + 4f * s, ny, 540f * s, 30f * s), $"NEXT UNLOCK:  {nextName}", cardName, Ink);
                UiKit.Inset(new Rect(lx, ny + 36f * s, 560f * s, 40f * s), k);
                UiKit.Bar(new Rect(lx + 12f * s, ny + 44f * s, 536f * s, 24f * s), Mathf.Clamp01(Progress.Wallet / (float)nextPrice), Accent, k * 0.5f);
                Label(new Rect(lx, ny + 36f * s, 548f * s, 40f * s), $"{Mathf.Min(Progress.Wallet, nextPrice)} / {nextPrice}", rightSmall, Ink);
            }
            if (noticeT > 0f)
                Label(new Rect(W * 0.5f - 400f * s, H * 0.2f, 800f * s, 60f * s), notice, noticeStyle, new Color(1f, 0.9f, 0.4f, Mathf.Clamp01(noticeT)));

            // ---- bottom: car cards ----
            float cw = 330f * s, ch = 150f * s, cy = H - ch - 40f * s, cx = 48f * s;
            for (int i = 0; i < CarSpec.Count; i++)
            {
                var cs = CarSpec.Upgraded((CarModel)i);
                var r = new Rect(cx + i * (cw + 16f * s), cy, cw, ch);
                bool sel = (int)Car == i;
                UiKit.Nine(r, UiKit.ButtonTex(sel ? ButtonSkin.Orange : ButtonSkin.Steel), UiArt.ButtonSize, UiArt.ButtonBorder, k, Color.white);
                if (sel) UiKit.Nine(new Rect(r.x + 3f * k, r.y + 3f * k, r.width - 6f * k, r.height - 6f * k), UiKit.ButtonTex(ButtonSkin.Steel), UiArt.ButtonSize, UiArt.ButtonBorder, k * 0.5f, Color.white);
                GUI.DrawTextureWithTexCoords(new Rect(r.x + 6f * s, r.y + 15f * s, 128f * s, 120f * s), Icon(artIds[i]), new Rect(0.18f, 0.12f, 0.64f, 0.6f));
                Label(new Rect(r.x + 140f * s, r.y + 30f * s, 175f * s, 30f * s), cs.name.Replace("MONSTER ", ""), cardName, sel ? Accent : Ink, true);
                Label(new Rect(r.x + 140f * s, r.y + 64f * s, 160f * s, 30f * s), cs.type, cardType, new Color(1f, 1f, 1f, 0.75f), true);
                Label(new Rect(r.x + 140f * s, r.y + 94f * s, 160f * s, 30f * s), $"TOP {Mathf.RoundToInt(cs.TopSpeed * 0.024f)} km/h", cardType, new Color(1f, 1f, 1f, 0.75f), true);
                if (!Progress.CarOwned((CarModel)i))
                {
                    Box(r, new Color(0f, 0f, 0.05f, 0.55f));
                    Label(new Rect(r.x, r.y + 38f * s, r.width, 40f * s), "LOCKED", lockStyle, Accent);
                    Label(new Rect(r.x, r.y + 80f * s, r.width, 36f * s), Progress.CarPrice((CarModel)i) + " COINS", lockSmall, Ink);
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

            Label(new Rect(0, H - 34f * s, W, 30f * s),
                "A/D or click a card: change car  ·  Q/E: change model  ·  W/S: change track  ·  drag: turn the car  ·  ENTER: go" + (CanGoBack ? "  ·  ESC: back" : ""),
                hint, new Color(1f, 1f, 1f, 0.7f));
        }

        /// <summary>Top centre: a still of the chosen track's scenery, its map, difficulty and a short description.</summary>
        void TrackPanel(float W, float k)
        {
            var info = TrackPreview.InfoFor(Level);
            var pv = TrackPreview.Get(Level);
            float pw = 600f * s, ph = 262f * s;
            float px = Mathf.Max(W * 0.5f - pw / 2f, 740f * s), py = 24f * s;
            UiKit.Panel(new Rect(px, py, pw, ph), k);
            string mode = TimeTrial ? "TIME TRIAL" : "LEVEL SELECT";
            Label(new Rect(px + 24f * s, py + 12f * s, pw - 48f * s, 26f * s), "TRACK PREVIEW  ·  " + mode, hint, new Color(1f, 1f, 1f, 0.75f), true);
            var img = new Rect(px + 20f * s, py + 44f * s, 300f * s, 300f * s * TrackPreview.H / TrackPreview.W);
            GUI.DrawTexture(img, pv.Scene);
            float ms = 84f * s;
            GUI.DrawTexture(new Rect(img.xMax - ms - 6f * s, img.yMax - ms - 6f * s, ms, ms), pv.Map);

            float cx = img.xMax + 18f * s, cw = px + pw - 20f * s - cx;
            Label(new Rect(cx, py + 44f * s, cw, 30f * s), info.Name, cardName, Accent, true);
            Color[] diffCol = { new Color(0.45f, 0.9f, 0.4f), new Color(1f, 0.78f, 0.2f), new Color(1f, 0.35f, 0.3f) };
            float y = py + 80f * s;
            for (int d = 0; d < 3; d++)
                Box(new Rect(cx + d * 22f * s, y + 3f * s, 18f * s, 14f * s), d < info.Difficulty ? diffCol[info.Difficulty - 1] : new Color(1f, 1f, 1f, 0.18f));
            Label(new Rect(cx + 70f * s, y - 3f * s, cw - 70f * s, 26f * s), info.DifficultyName, hint, diffCol[info.Difficulty - 1], true);
            Label(new Rect(cx, y + 24f * s, cw, 24f * s), info.Laps, hint, Accent, true);
            var desc = new GUIStyle(blurb) { fontSize = Mathf.Max(8, Mathf.RoundToInt(17f * s)), clipping = TextClipping.Clip };
            var old = desc.normal.textColor; desc.normal.textColor = new Color(1f, 1f, 1f, 0.85f);
            GUI.Label(new Rect(cx, y + 52f * s, cw, img.yMax - (y + 52f * s) + 4f * s), info.Description, desc);
        }

        void OnDestroy()
        {
            TrackPreview.Dispose();
            foreach (var o in owned) if (o != null) Destroy(o);
            foreach (var o in carOwned) if (o != null) Destroy(o);
        }
    }
}
