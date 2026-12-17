using System.Collections.Generic;
using UnityEngine;

namespace DuskDrift
{
    /// <summary>
    /// Car select. The chosen car sits on a lit turntable, built as a stack of voxel slices so it can spin
    /// through a full 360 degrees; changing car whips it round a full turn and swaps the model mid-spin.
    /// Layout: back arrow, car name and class badge top-left, track picker under them, a big stat sheet on
    /// the right, car cards along the bottom and the SELECT button bottom-right.
    /// Keys: A/D or arrows change car, W/S change track, Enter or Space to race, Esc to go back.
    /// Mouse: click a card, the track arrows or SELECT; drag the car to turn it.
    /// </summary>
    public class GarageScreen : MonoBehaviour
    {
        public System.Action<CarModel, LevelId> Selected;
        public System.Action Back;
        public bool CanGoBack;

        public CarModel Car { get; private set; } = CarModel.Racecar;
        public LevelId Level { get; private set; } = LevelId.Beach;

        const float Ppu = 10f;            // car slices: 10 voxels per world unit
        const int CopiesPerLayer = 8;     // fill the gap between voxel layers at high resolutions
        const float Squash = 0.5f;        // how flat the turntable is seen

        Camera cam;
        Transform root, stackRoot;
        readonly List<SpriteRenderer> slices = new List<SpriteRenderer>();
        readonly List<Object> owned = new List<Object>();
        readonly List<Object> carOwned = new List<Object>();
        readonly Texture2D[] icons = new Texture2D[CarSpec.Count];
        float angle = 200f, spinT = -1f, dragLast;
        CarModel shownCar;
        bool swapped, dragging;
        GUIStyle title, badge, statLabel, statNum, cardName, cardType, button, hint, trackStyle, blurb;
        float s = -1f;

        static readonly Color Accent = ThemePalette.Hex("#FFD166");
        static readonly Color Ink = ThemePalette.Hex("#FFF6E5");
        static readonly Color PanelCol = new Color(0.05f, 0.04f, 0.12f, 0.78f);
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

            stackRoot = new GameObject("Turntable Car").transform;
            stackRoot.SetParent(root, false);
            stackRoot.localPosition = new Vector3(0f, (GarageArt.Turntable.y - GarageArt.H / 2f) / 18f + 0.15f, 0f);
            stackRoot.localScale = new Vector3(1f, Squash, 1f);

            for (int i = 0; i < CarSpec.Count; i++)
            {
                var spec = CarSpec.Get((CarModel)i);
                icons[i] = CarModels.Build(spec.model, spec.bodyColor, spec.accentColor).RearView(32).ToTexture(false);
                owned.Add(icons[i]);
            }
            BuildCar(Car);
        }

        public void Show(bool canGoBack, CarModel car, LevelId level)
        {
            CanGoBack = canGoBack;
            Level = level;
            if (car != Car) { Car = car; BuildCar(car); }
            root.gameObject.SetActive(true);
            enabled = true;
            if (cam != null)
            {
                cam.orthographic = true;
                cam.orthographicSize = 5f;
                cam.transform.position = new Vector3(0f, 0f, -10f);
                cam.backgroundColor = ThemePalette.Hex("#141327");
            }
        }

        public void Hide()
        {
            root.gameObject.SetActive(false);
            enabled = false;
        }

        // ---------------- the spinning car ----------------

        void BuildCar(CarModel model)
        {
            foreach (var sr in slices) if (sr != null) Destroy(sr.gameObject);
            slices.Clear();
            foreach (var o in carOwned) if (o != null) Destroy(o);
            carOwned.Clear();

            var spec = CarSpec.Get(model);
            var vc = CarModels.Build(model, spec.bodyColor, spec.accentColor);
            int size = Mathf.Max(vc.W, vc.L) + 4;
            int order = 0;
            for (int z = 0; z < vc.H; z++)
            {
                if (!vc.SliceHasPixels(z)) continue;
                var cv = vc.Slice(z, size);
                var tex = cv.ToTexture(false);
                var sp = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), Ppu);
                carOwned.Add(tex); carOwned.Add(sp);
                for (int k = 0; k < CopiesPerLayer; k++)
                {
                    var sr = new GameObject($"Slice {z}.{k}").AddComponent<SpriteRenderer>();
                    sr.transform.SetParent(stackRoot, false);
                    float h = (z + k / (float)CopiesPerLayer) / Ppu;
                    sr.transform.localPosition = new Vector3(0f, h / Squash, 0f);
                    sr.sprite = sp;
                    sr.sharedMaterial = Materials.Unlit;
                    sr.sortingOrder = order++;
                    if (k < CopiesPerLayer - 1) sr.color = new Color(0.86f, 0.86f, 0.9f);   // sides a touch darker than the tops
                    slices.Add(sr);
                }
            }
            // contact shadow
            var shadowCv = new PixelCanvas(32) { Wrap = false };
            shadowCv.Ellipse(16, 16, 15f, 15f, 0, new Color(0f, 0f, 0f, 0.5f));
            var shTex = shadowCv.ToTexture(false, true);
            var shSp = Sprite.Create(shTex, new Rect(0, 0, 32, 32), new Vector2(0.5f, 0.5f), 32f / (vc.L / Ppu * 1.1f));
            carOwned.Add(shTex); carOwned.Add(shSp);
            var shadow = new GameObject("Shadow").AddComponent<SpriteRenderer>();
            shadow.transform.SetParent(stackRoot, false);
            shadow.sprite = shSp;
            shadow.sharedMaterial = Materials.Unlit;
            shadow.sortingOrder = -1;
            shadow.transform.localScale = new Vector3(vc.W / (float)vc.L * 1.3f, 1f, 1f);
            slices.Add(shadow);
            shownCar = model;
        }

        void ChangeCar(int dir)
        {
            int n = ((int)Car + dir + CarSpec.Count) % CarSpec.Count;
            PickCar((CarModel)n);
        }

        void PickCar(CarModel m)
        {
            if (m == Car && spinT < 0f) return;
            Car = m;
            spinT = 0f;
            swapped = false;
        }

        void ChangeLevel(int dir) => Level = (LevelId)(((int)Level + dir + LevelThemes.Count) % LevelThemes.Count);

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
            if (GameInput.ConfirmPressed()) { Selected?.Invoke(Car, Level); return; }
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
                scale = 1f - 0.12f * Mathf.Sin(Mathf.Clamp01(spinT) * Mathf.PI);
                if (!swapped && spinT >= 0.35f) { BuildCar(Car); swapped = true; }
                if (spinT >= 1f) spinT = -1f;
            }
            else if (!dragging) angle += 22f * dt;

            if (Car != shownCar && spinT < 0f) BuildCar(Car);

            var q = Quaternion.Euler(0f, 0f, angle);
            foreach (var sr in slices) if (sr != null) sr.transform.localRotation = q;
            stackRoot.localScale = new Vector3(scale, Squash * scale, 1f);
        }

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
            statLabel = Make(26, TextAnchor.LowerLeft);
            statNum = Make(64, TextAnchor.LowerRight, FontStyle.BoldAndItalic);
            cardName = Make(24, TextAnchor.UpperLeft);
            cardType = Make(18, TextAnchor.UpperLeft, FontStyle.Normal);
            button = Make(40, TextAnchor.MiddleCenter, FontStyle.BoldAndItalic);
            hint = Make(18, TextAnchor.MiddleCenter, FontStyle.Normal);
            trackStyle = Make(30, TextAnchor.MiddleLeft);
            blurb = Make(22, TextAnchor.UpperLeft, FontStyle.Normal);
            blurb.wordWrap = true;
        }

        static void Box(Rect r, Color c)
        {
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = old;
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
            var spec = CarSpec.Get(Car);
            var e = Event.current;

            // Drag the car round
            var carArea = new Rect(W * 0.2f, H * 0.3f, W * 0.45f, H * 0.5f);
            if (e.type == EventType.MouseDown && e.button == 0 && carArea.Contains(e.mousePosition)) { dragging = true; dragLast = e.mousePosition.x; }
            if (e.type == EventType.MouseDrag && dragging) { angle -= (e.mousePosition.x - dragLast) * 0.5f; dragLast = e.mousePosition.x; }
            if (e.type == EventType.MouseUp) dragging = false;

            // ---- top left: back arrow, name, class badge, track picker ----
            float x0 = 48f * s, y0 = 40f * s;
            if (CanGoBack)
            {
                var back = new Rect(x0, y0 + 14f * s, 64f * s, 64f * s);
                Box(back, PanelCol);
                Label(back, "<", button, Ink);
                if (Clicked(back)) { Back?.Invoke(); return; }
                x0 += 88f * s;
            }
            Label(new Rect(x0, y0, 900f * s, 100f * s), spec.name, title, Ink);
            var badgeRect = new Rect(x0 + 4f * s, y0 + 104f * s, 260f * s, 40f * s);
            Box(badgeRect, Accent);
            var old = badge.normal.textColor; badge.normal.textColor = ThemePalette.Hex("#1B1530");
            GUI.Label(badgeRect, spec.type, badge); badge.normal.textColor = old;
            GUI.Label(new Rect(x0 + 4f * s, y0 + 156f * s, 560f * s, 90f * s), spec.blurb, blurb);

            float ty = y0 + 250f * s;
            Label(new Rect(x0 + 4f * s, ty, 200f * s, 30f * s), "TRACK", hint, new Color(1f, 1f, 1f, 0.7f));
            var left = new Rect(x0, ty + 34f * s, 48f * s, 52f * s);
            var right = new Rect(x0 + 470f * s, ty + 34f * s, 48f * s, 52f * s);
            Box(new Rect(left.x, left.y, right.xMax - left.x, left.height), PanelCol);
            Label(left, "<", button, Accent);
            Label(right, ">", button, Accent);
            var theme = LevelThemes.Get(Level);
            Label(new Rect(left.xMax + 10f * s, left.y, 400f * s, left.height), theme.name, trackStyle, Ink);
            Label(new Rect(x0 + 4f * s, left.yMax + 6f * s, 520f * s, 30f * s), $"{(int)Level + 1}/3  ·  {TrackBlurb[(int)Level]}", cardType, new Color(1f, 1f, 1f, 0.75f));
            if (Clicked(left)) ChangeLevel(-1);
            if (Clicked(right)) ChangeLevel(1);

            // ---- right: stat sheet ----
            float pw = 470f * s, px = W - pw - 48f * s, py = 110f * s, rowH = 116f * s;
            Box(new Rect(px, py, pw, rowH * 5f + 70f * s), PanelCol);
            Label(new Rect(px + 24f * s, py + 14f * s, pw, 40f * s), "SPECS", cardName, Accent);
            string[] names = { "SPEED", "BRAKING", "TRACTION", "POWER", "WEIGHT" };
            float[] vals = { spec.SpeedStat, spec.BrakingStat, spec.TractionStat, spec.PowerStat, spec.WeightStat };
            for (int i = 0; i < 5; i++)
            {
                float ry = py + 56f * s + i * rowH;
                Label(new Rect(px + 24f * s, ry, 300f * s, 70f * s), names[i], statLabel, new Color(1f, 1f, 1f, 0.8f));
                Label(new Rect(px, ry, pw - 24f * s, 76f * s), Mathf.RoundToInt(vals[i] * 10f).ToString(), statNum, Ink);
                float bw = (pw - 48f * s - 9f * 4f * s) / 10f;
                for (int k = 0; k < 10; k++)
                {
                    bool on = vals[i] >= k + 0.5f;
                    Box(new Rect(px + 24f * s + k * (bw + 4f * s), ry + 82f * s, bw, 14f * s), on ? Accent : new Color(1f, 1f, 1f, 0.12f));
                }
            }

            // ---- bottom: car cards ----
            float cw = 300f * s, ch = 150f * s, cy = H - ch - 40f * s, cx = 48f * s;
            for (int i = 0; i < CarSpec.Count; i++)
            {
                var cs = CarSpec.Get((CarModel)i);
                var r = new Rect(cx + i * (cw + 20f * s), cy, cw, ch);
                bool sel = (int)Car == i;
                if (sel) Box(new Rect(r.x - 4f * s, r.y - 4f * s, r.width + 8f * s, r.height + 8f * s), Accent);
                Box(r, sel ? new Color(0.12f, 0.10f, 0.24f, 0.95f) : PanelCol);
                GUI.DrawTexture(new Rect(r.x + 12f * s, r.y + 14f * s, 120f * s, 120f * s), icons[i]);
                Label(new Rect(r.x + 140f * s, r.y + 30f * s, 160f * s, 30f * s), cs.name, cardName, sel ? Accent : Ink);
                Label(new Rect(r.x + 140f * s, r.y + 64f * s, 160f * s, 30f * s), cs.type, cardType, new Color(1f, 1f, 1f, 0.75f));
                Label(new Rect(r.x + 140f * s, r.y + 94f * s, 160f * s, 30f * s), $"TOP {Mathf.RoundToInt(cs.TopSpeed * 0.024f)} km/h", cardType, new Color(1f, 1f, 1f, 0.75f));
                if (Clicked(r)) PickCar((CarModel)i);
            }

            // ---- bottom right: select ----
            var sel2 = new Rect(W - 360f * s - 48f * s, H - 110f * s - 60f * s, 360f * s, 110f * s);
            float pulse = 0.85f + 0.15f * Mathf.Sin(Time.unscaledTime * 4f);
            Box(sel2, new Color(Accent.r * pulse, Accent.g * pulse, Accent.b * pulse));
            old = button.normal.textColor; button.normal.textColor = ThemePalette.Hex("#1B1530");
            GUI.Label(sel2, "SELECT  >", button); button.normal.textColor = old;
            if (Clicked(sel2)) { Selected?.Invoke(Car, Level); return; }

            Label(new Rect(0, H - 34f * s, W, 30f * s),
                "A/D or click a card: change car  ·  W/S: change track  ·  drag: turn the car  ·  ENTER: race" + (CanGoBack ? "  ·  ESC: back" : ""),
                hint, new Color(1f, 1f, 1f, 0.7f));
        }

        void OnDestroy()
        {
            foreach (var o in owned) if (o != null) Destroy(o);
            foreach (var o in carOwned) if (o != null) Destroy(o);
        }
    }
}
