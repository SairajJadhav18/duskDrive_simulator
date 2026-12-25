using UnityEngine;

namespace DuskDrift
{
    /// <summary>
    /// The time-trial overlay: a TIME TRIAL tag where the race position normally sits, the record and the live gap to
    /// the ghost under the race time, and the finish screen (time, laps, new record, retry / garage / main menu).
    /// </summary>
    public class TimeTrialHUD : MonoBehaviour
    {
        public TimeTrialState state;
        public bool paused, menuOpen;
        public System.Action OnRetry, OnGarage, OnMainMenu;

        GUIStyle tagStyle, small, midRight, big, banner, row, rowRight, btn, hint, timeBig;
        float styleFor = -1f, s = 1f;
        float shownAt = -1f;
        bool wasFinished;

        static readonly Color Cream = new Color(1f, 0.96f, 0.86f);
        static readonly Color Gold = new Color(1f, 0.84f, 0.30f);
        static readonly Color Ghostly = new Color(0.62f, 0.88f, 1f);
        static readonly Color Good = new Color(0.45f, 1f, 0.55f);
        static readonly Color Bad = new Color(1f, 0.45f, 0.45f);

        void LateUpdate() { state?.Tick(); }

        void Styles()
        {
            float scale = Screen.height / 1080f;
            if (tagStyle != null && Mathf.Approximately(scale, styleFor)) return;
            styleFor = scale; s = scale;
            GUIStyle Make(int size, TextAnchor a, FontStyle f = FontStyle.Bold) => new GUIStyle(GUI.skin.label)
            {
                fontSize = Mathf.Max(8, Mathf.RoundToInt(size * s)), fontStyle = f, alignment = a, wordWrap = false, clipping = TextClipping.Overflow
            };
            tagStyle = Make(54, TextAnchor.MiddleLeft, FontStyle.BoldAndItalic);
            small = Make(26, TextAnchor.MiddleLeft);
            midRight = Make(34, TextAnchor.MiddleRight);
            big = Make(54, TextAnchor.MiddleRight, FontStyle.BoldAndItalic);
            banner = Make(60, TextAnchor.MiddleCenter, FontStyle.BoldAndItalic);
            row = Make(26, TextAnchor.MiddleLeft);
            rowRight = Make(26, TextAnchor.MiddleRight);
            btn = Make(34, TextAnchor.MiddleCenter, FontStyle.BoldAndItalic);
            hint = Make(20, TextAnchor.MiddleCenter, FontStyle.Normal);
            timeBig = Make(76, TextAnchor.MiddleCenter, FontStyle.BoldAndItalic);
        }

        static string Gap(float d)
        {
            return (d >= 0f ? "+" : "-") + Mathf.Abs(d).ToString("0.00");
        }

        void OnGUI()
        {
            if (state == null || state.World.Player == null) return;
            Styles();
            float W = Screen.width, H = Screen.height;
            float k = Mathf.Max(1f, Mathf.Round(4f * s));
            var world = state.World;
            var p = world.Player;
            var pal = world.Theme.palette;
            Color text = pal.uiText;

            // Top left, where the race position would be
            float x0 = 44f * s;
            UiKit.Embossed(new Rect(x0, 18f * s, 520f * s, 70f * s), "TIME TRIAL", tagStyle, Cream, k * 0.6f);
            UiKit.Embossed(new Rect(x0, 84f * s, 520f * s, 40f * s), state.Best != null ? "RACING YOUR GHOST" : "SET A TIME TO MAKE A GHOST", small, Ghostly, k * 0.5f);

            // Top right, under the lap and best lap lines
            float rx = W - 44f * s - 420f * s;
            float y = 214f * s;
            UiKit.Embossed(new Rect(rx, y, 420f * s, 38f * s), "RECORD  " + RaceHUD.FormatTime(state.BestTime), midRight, Ghostly, k * 0.5f);
            if (state.HasDelta && world.CurrentPhase == RaceWorld.Phase.Racing)
            {
                float d = state.Delta;
                var c = d <= 0f ? Good : Bad;
                UiKit.Embossed(new Rect(rx, y + 40f * s, 420f * s, 70f * s), Gap(d), big, c, k * 0.7f);
            }

            bool fin = p.Finished && world.CurrentPhase == RaceWorld.Phase.Finished;
            if (fin && !wasFinished) shownAt = Time.unscaledTime;
            wasFinished = fin;
            if (fin && !paused) Results(W, H, k, text);
        }

        void Results(float W, float H, float k, Color text)
        {
            float t = Time.unscaledTime - shownAt;
            var run = state.Current;
            int laps = Mathf.Min(run.LapTimes.Count, 6);
            float pw = 700f * s;
            float rowH = 36f * s;
            float timeH = 150f * s, lapsH = laps > 1 ? rowH * laps + 22f * s : 0f, btnH = 96f * s;
            float ph = 128f * s + timeH + (lapsH > 0f ? lapsH + 20f * s : 0f) + 24f * s + btnH + 40f * s;
            float px = (W - pw) / 2f, py = (H - ph) / 2f;

            var old = GUI.color;
            GUI.color = new Color(0.02f, 0.01f, 0.06f, Mathf.Clamp01(t * 3f) * 0.6f);
            GUI.DrawTexture(new Rect(0, 0, W, H), Texture2D.whiteTexture);
            GUI.color = old;

            UiKit.Panel(new Rect(px, py, pw, ph), k);
            var bn = new Rect(px - 20f * s, py + 18f * s, pw + 40f * s, 92f * s);
            UiKit.Nine(bn, UiKit.ButtonTex(ButtonSkin.Steel), UiArt.ButtonSize, UiArt.ButtonBorder, k, Color.white);
            string title = state.NewRecord ? (state.PreviousBest < 0f ? "FIRST TIME SET!" : "NEW RECORD!") : "RUN COMPLETE";
            UiKit.Outlined(bn, title, banner, state.NewRecord ? Gold : Cream, new Color(0.25f, 0.10f, 0.05f), 3f * s);

            float y = py + 128f * s;
            var box = new Rect(px + 40f * s, y, pw - 80f * s, timeH);
            UiKit.Inset(box, k);
            UiKit.Embossed(new Rect(box.x, box.y + 8f * s, box.width, 90f * s), RaceHUD.FormatTime(run.FinishTime), timeBig, Cream, k * 0.75f);
            string sub;
            Color subCol;
            if (state.NewRecord && state.PreviousBest >= 0f) { sub = $"BEAT YOUR BEST BY {state.PreviousBest - run.FinishTime:0.00}"; subCol = Good; }
            else if (state.NewRecord) { sub = "THIS RUN IS NOW YOUR GHOST"; subCol = Ghostly; }
            else { sub = $"BEST  {RaceHUD.FormatTime(state.BestTime)}   ({Gap(run.FinishTime - state.BestTime)})"; subCol = Ghostly; }
            var subStyle = new GUIStyle(small) { alignment = TextAnchor.MiddleCenter };
            UiKit.Embossed(new Rect(box.x, box.yMax - 50f * s, box.width, 36f * s), sub, subStyle, subCol, k * 0.5f);

            y = box.yMax + 20f * s;
            if (lapsH > 0f)
            {
                var table = new Rect(px + 40f * s, y, pw - 80f * s, lapsH);
                UiKit.Inset(table, k);
                float best = float.MaxValue;
                for (int i = 0; i < laps; i++) best = Mathf.Min(best, run.LapTimes[i]);
                for (int i = 0; i < laps; i++)
                {
                    float ry = table.y + 11f * s + i * rowH;
                    bool fastest = Mathf.Approximately(run.LapTimes[i], best);
                    Color c = fastest ? Gold : Cream;
                    GUI.Label(new Rect(table.x + 30f * s, ry, 200f * s, rowH), "LAP " + (i + 1), Colored(row, c));
                    GUI.Label(new Rect(table.x, ry, table.width - 30f * s, rowH), (fastest ? "FASTEST  " : "") + RaceHUD.FormatTime(run.LapTimes[i]), Colored(rowRight, c));
                }
                y = table.yMax + 20f * s;
            }

            y += 4f * s;
            float gap = 16f * s, bw = (pw - 80f * s - gap * 2f) / 3f;
            bool ready = t > 0.45f;
            if (UiKit.Button(new Rect(px + 40f * s, y, bw, btnH), "RETRY", btn, ButtonSkin.Green, k, Cream) && ready) OnRetry?.Invoke();
            if (UiKit.Button(new Rect(px + 40f * s + bw + gap, y, bw, btnH), "GARAGE", btn, ButtonSkin.Steel, k, Cream) && ready) OnGarage?.Invoke();
            if (UiKit.Button(new Rect(px + 40f * s + (bw + gap) * 2f, y, bw, btnH), "MENU", btn, ButtonSkin.Orange, k, Cream) && ready) OnMainMenu?.Invoke();
            UiKit.Embossed(new Rect(0, py + ph + 10f * s, W, 30f * s), "R or ENTER retry  ·  G garage  ·  1 2 3 pick a track", hint, new Color(1f, 1f, 1f, 0.75f), k * 0.5f);
        }

        static GUIStyle Colored(GUIStyle st, Color c)
        {
            st.normal.textColor = c;
            return st;
        }
    }
}
