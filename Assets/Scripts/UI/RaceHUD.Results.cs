using UnityEngine;

namespace DuskDrift
{
    /// <summary>
    /// The end-of-race screen and the pause menu, drawn with the chunky pixel UI kit:
    /// a framed panel under a trophy and checkered flags, a banner, the race time and best in a sunken box,
    /// a rewards row, the standings, and a round restart button beside a big green CONTINUE.
    /// </summary>
    public partial class RaceHUD
    {
        static readonly Color BannerGold = new Color(1f, 0.84f, 0.30f);
        static readonly Color Cream = new Color(1f, 0.96f, 0.86f);
        static readonly Color SoftBlue = new Color(0.62f, 0.78f, 1f);

        GUIStyle rBanner, rTime, rBest, rLabel, rRow, rRowRight, rButton, rCount, rHint;
        float rStylesFor = -1f;
        float resultsShownAt = -1f;
        Racer resultsFor;

        void ResultStyles()
        {
            if (rBanner != null && Mathf.Approximately(rStylesFor, s)) return;
            rStylesFor = s;
            GUIStyle Make(int size, TextAnchor a, FontStyle f = FontStyle.Bold) => new GUIStyle(GUI.skin.label)
            {
                fontSize = Mathf.Max(8, Mathf.RoundToInt(size * s)), fontStyle = f, alignment = a, wordWrap = false, clipping = TextClipping.Overflow
            };
            rBanner = Make(64, TextAnchor.MiddleCenter, FontStyle.BoldAndItalic);
            rTime = Make(76, TextAnchor.MiddleLeft, FontStyle.BoldAndItalic);
            rBest = Make(26, TextAnchor.MiddleCenter);
            rLabel = Make(24, TextAnchor.MiddleCenter);
            rRow = Make(26, TextAnchor.MiddleLeft);
            rRowRight = Make(26, TextAnchor.MiddleRight);
            rButton = Make(46, TextAnchor.MiddleCenter, FontStyle.BoldAndItalic);
            rCount = Make(38, TextAnchor.MiddleLeft, FontStyle.BoldAndItalic);
            rHint = Make(20, TextAnchor.MiddleCenter, FontStyle.Normal);
        }

        static float EaseOutBack(float t)
        {
            t = Mathf.Clamp01(t);
            const float c1 = 1.70158f, c3 = c1 + 1f;
            return 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
        }

        void Results(float W, float H)
        {
            ResultStyles();
            var p = world.Player;
            if (resultsFor != p || resultsShownAt < 0f || Time.unscaledTime < resultsShownAt) { resultsFor = p; resultsShownAt = Time.unscaledTime; }
            float t = Time.unscaledTime - resultsShownAt;
            float k = Mathf.Max(1f, Mathf.Round(4f * s));   // one art pixel on screen

            Box(new Rect(0, 0, W, H), new Color(0.02f, 0.01f, 0.06f, Mathf.Clamp01(t * 3f) * 0.6f));

            // Layout, in 1080p units
            float pw = 700f * s;
            float timeH = 132f * s, rewardsH = 96f * s, rowH = 36f * s;
            float standingsH = rowH * world.Standings.Count + 22f * s, buttonH = 104f * s;
            float ph = 92f * s + timeH + 54f * s + rewardsH + 24f * s + standingsH + 30f * s + buttonH + 40f * s;
            float overhang = 120f * s;   // trophy above the frame
            float px = (W - pw) / 2f, py = (H - ph - overhang) / 2f + overhang;

            // Pop in: scale about the centre
            float pop = EaseOutBack(t / 0.45f);
            var oldMatrix = GUI.matrix;
            var pivot = new Vector2(W / 2f, H / 2f);
            GUIUtility.ScaleAroundPivot(new Vector2(Mathf.Max(0.01f, pop), Mathf.Max(0.01f, pop)), pivot);

            int place = p.FinishPlace;
            bool podium = place >= 1 && place <= 3;
            Color trophyTint = place == 1 ? Color.white : place == 2 ? new Color(0.82f, 0.88f, 1f) : new Color(1f, 0.72f, 0.52f);

            // Light rays behind the trophy
            var tc = new Vector2(W / 2f, py - 10f * s);
            for (int i = 0; i < 12; i++)
                Spoke(tc, i * 30f + t * 12f, 40f * s, 230f * s, 26f * s, new Color(1f, 0.9f, 0.5f, podium ? 0.10f : 0.05f));

            // Panel
            UiKit.Panel(new Rect(px, py, pw, ph), k);

            // Flags and trophy
            float fs = 168f * s;
            float sway = Mathf.Sin(t * 3f) * 2f;
            var m = GUI.matrix;
            GUIUtility.RotateAroundPivot(-12f + sway, new Vector2(W / 2f - 150f * s, py - 20f * s));
            UiKit.Image(new Rect(W / 2f - 150f * s - fs * 0.85f, py - 20f * s - fs * 0.85f, fs, fs), UiKit.Tex("flagL", () => ResultsArt.Flag(-1)));
            GUI.matrix = m;
            GUIUtility.RotateAroundPivot(12f - sway, new Vector2(W / 2f + 150f * s, py - 20f * s));
            UiKit.Image(new Rect(W / 2f + 150f * s - fs * 0.15f, py - 20f * s - fs * 0.85f, fs, fs), UiKit.Tex("flagR", () => ResultsArt.Flag(1)));
            GUI.matrix = m;
            if (podium)
            {
                float ts = 200f * s, bob = Mathf.Sin(t * 2.5f) * 5f * s;
                var old = GUI.color;
                GUI.color = trophyTint;
                GUI.DrawTexture(new Rect(W / 2f - ts / 2f, py - ts * 0.78f + bob, ts, ts), UiKit.Tex("trophy", ResultsArt.Trophy));
                GUI.color = old;
            }

            // Banner across the top of the frame, with folded tails
            float by = py + 18f * s, bh = 92f * s;
            var tailL = new Rect(px - 46f * s, by + 22f * s, 120f * s, bh - 20f * s);
            var tailR = new Rect(px + pw - 74f * s, by + 22f * s, 120f * s, bh - 20f * s);
            UiKit.Nine(tailL, UiKit.ButtonTex(ButtonSkin.Steel), UiArt.ButtonSize, UiArt.ButtonBorder, k, new Color(0.6f, 0.6f, 0.75f));
            UiKit.Nine(tailR, UiKit.ButtonTex(ButtonSkin.Steel), UiArt.ButtonSize, UiArt.ButtonBorder, k, new Color(0.6f, 0.6f, 0.75f));
            var banner = new Rect(px - 20f * s, by, pw + 40f * s, bh);
            UiKit.Nine(banner, UiKit.ButtonTex(ButtonSkin.Steel), UiArt.ButtonSize, UiArt.ButtonBorder, k, Color.white);
            string title = place == 1 ? "YOU WIN!" : podium ? $"{place}{Ordinal(place)} PLACE!" : $"FINISHED {place}{Ordinal(place)}";
            UiKit.Outlined(banner, title, rBanner, BannerGold, new Color(0.25f, 0.10f, 0.05f), 3f * s);

            // Race time and best in a sunken box
            float y = by + bh + 12f * s;
            var timeBox = new Rect(px + 40f * s, y, pw - 80f * s, timeH);
            UiKit.Inset(timeBox, k);
            string timeText = FormatTime(p.FinishTime);
            var size = rTime.CalcSize(new GUIContent(timeText));
            float iconS = 64f * s, gap = 18f * s, total = iconS + gap + size.x;
            float ix = timeBox.center.x - total / 2f;
            GUI.DrawTexture(new Rect(ix, timeBox.y + 18f * s, iconS, iconS), UiKit.Tex("watch", ResultsArt.Stopwatch));
            UiKit.Embossed(new Rect(ix + iconS + gap, timeBox.y + 10f * s, size.x + 10f, 80f * s), timeText, rTime, Cream, k * 0.75f);
            bool record = bestRaceRecord < 0f || p.FinishTime < bestRaceRecord - 0.001f;
            if (record)
            {
                float blink = 0.65f + 0.35f * Mathf.Sin(t * 8f);
                Label(new Rect(timeBox.x, timeBox.yMax - 40f * s, timeBox.width, 30f * s), "NEW BEST TIME!", rBest, new Color(1f, 0.45f, 0.65f, blink));
            }
            else Label(new Rect(timeBox.x, timeBox.yMax - 40f * s, timeBox.width, 30f * s), "BEST  " + FormatTime(bestRaceRecord), rBest, SoftBlue);

            // REWARDS divider
            y = timeBox.yMax + 12f * s;
            float lineY = y + 21f * s;
            Box(new Rect(px + 60f * s, lineY, pw / 2f - 160f * s, 3f * s), SoftBlue);
            Box(new Rect(W / 2f + 100f * s, lineY, pw / 2f - 160f * s, 3f * s), SoftBlue);
            Label(new Rect(px, y, pw, 42f * s), "REWARDS", rLabel, SoftBlue);

            // Rewards row: coins, style, best lap (numbers count up)
            y += 54f * s;
            var rewards = new Rect(px + 40f * s, y, pw - 80f * s, rewardsH);
            UiKit.Inset(rewards, k);
            float count = Mathf.Clamp01((t - 0.5f) / 1.2f);
            count = 1f - (1f - count) * (1f - count);
            float colW = rewards.width / 3f, icon = 48f * s;
            void Reward(int col, Texture2D tex, string value)
            {
                float cx = rewards.x + colW * col + 30f * s;
                GUI.DrawTexture(new Rect(cx, rewards.center.y - icon / 2f, icon, icon), tex);
                var vr = new Rect(cx + icon + 10f * s, rewards.y, colW - icon - 30f * s, rewardsH);
                int old = rCount.fontSize;
                float tw = rCount.CalcSize(new GUIContent(value)).x;
                if (tw > vr.width) rCount.fontSize = Mathf.Max(10, Mathf.FloorToInt(old * vr.width / tw));
                UiKit.Embossed(vr, value, rCount, Cream, k * 0.6f);
                rCount.fontSize = old;
            }
            Reward(0, UiKit.Tex("coin", ResultsArt.Coin), "x" + Mathf.RoundToInt(p.Coins * count));
            Reward(1, UiKit.Tex("star", ResultsArt.Star), "x" + Mathf.RoundToInt(p.Style * count).ToString("N0"));
            Reward(2, UiKit.Tex("trophySmall", ResultsArt.Trophy), p.BestLapTime > 0f ? FormatTime(p.BestLapTime) : "--");

            // Standings
            y = rewards.yMax + 24f * s;
            var table = new Rect(px + 40f * s, y, pw - 80f * s, standingsH);
            UiKit.Inset(table, k);
            for (int i = 0; i < world.Standings.Count; i++)
            {
                var r = world.Standings[i];
                float ry = table.y + 11f * s + i * rowH;
                if (r.IsPlayer) Box(new Rect(table.x + 6f * s, ry, table.width - 12f * s, rowH), new Color(1f, 0.84f, 0.3f, 0.16f));
                Box(new Rect(table.x + 20f * s, ry + rowH / 2f - 8f * s, 16f * s, 16f * s), r.Color);
                Color rc = r.IsPlayer ? BannerGold : Cream;
                Label(new Rect(table.x + 48f * s, ry, 60f * s, rowH), (i + 1).ToString(), rRow, rc);
                Label(new Rect(table.x + 90f * s, ry, 220f * s, rowH), r.Name, rRow, rc);
                FitLabel(new Rect(table.x + 250f * s, ry, 190f * s, rowH), CarSpec.Get(r.Spec.model).name.Replace("MONSTER ", ""), rRow, new Color(rc.r, rc.g, rc.b, 0.7f));
                Label(new Rect(table.x, ry, table.width - 20f * s, rowH), r.Finished ? FormatTime(r.FinishTime) : "racing…", rRowRight, rc);
            }

            // Buttons: round restart, big CONTINUE, small garage
            y = table.yMax + 30f * s;
            var restart = new Rect(px + 40f * s, y, buttonH, buttonH);
            var garage = new Rect(px + pw - 40f * s - buttonH * 0.8f, y + buttonH * 0.1f, buttonH * 0.8f, buttonH * 0.8f);
            var cont = new Rect(restart.xMax + 22f * s, y, garage.x - restart.xMax - 44f * s, buttonH);
            bool ready = t > 0.45f;
            if (UiKit.IconButton(restart, Glyph.Restart, ButtonSkin.Pink, k) && ready) OnRestart?.Invoke();
            float pulse = 1f + 0.03f * Mathf.Sin(t * 5f);
            var contP = new Rect(cont.center.x - cont.width * pulse / 2f, cont.center.y - cont.height * pulse / 2f, cont.width * pulse, cont.height * pulse);
            if (UiKit.Button(contP, "CONTINUE", rButton, ButtonSkin.Green, k, Cream) && ready) OnContinue?.Invoke();
            if (UiKit.IconButton(garage, Glyph.Menu, ButtonSkin.Orange, k) && ready) OnGarage?.Invoke();

            RewardCard(W, H, px, pw, py, t, k);
            GUI.matrix = oldMatrix;
            if (t > 0.6f)
                Label(new Rect(0, Mathf.Min(H - 40f * s, (py + ph) * 1f + 10f * s), W, 30f * s),
                    "R restart  ·  ENTER next track  ·  G garage  ·  1 2 3 pick a track", rHint, new Color(1f, 1f, 1f, 0.75f));
        }

        void PauseMenu(float W, float H)
        {
            ResultStyles();
            float k = Mathf.Max(1f, Mathf.Round(4f * s));
            Box(new Rect(0, 0, W, H), new Color(0.02f, 0.01f, 0.06f, 0.6f));
            float pw = 520f * s, bh = 78f * s, gap = 16f * s;
            float ph = 150f * s + 5f * bh + 4f * gap + 40f * s;
            float px = (W - pw) / 2f, py = (H - ph) / 2f;
            UiKit.Panel(new Rect(px, py, pw, ph), k);
            var banner = new Rect(px - 20f * s, py + 18f * s, pw + 40f * s, 92f * s);
            UiKit.Nine(banner, UiKit.ButtonTex(ButtonSkin.Steel), UiArt.ButtonSize, UiArt.ButtonBorder, k, Color.white);
            UiKit.Outlined(banner, "PAUSED", rBanner, BannerGold, new Color(0.25f, 0.10f, 0.05f), 3f * s);
            float y = py + 140f * s;
            float bw = pw - 80f * s;
            Rect Row(int i) => new Rect(px + 40f * s, y + i * (bh + gap), bw, bh);
            if (UiKit.Button(Row(0), "RESUME", rButton, ButtonSkin.Green, k, Cream)) OnResume?.Invoke();
            if (UiKit.Button(Row(1), "RESTART", rButton, ButtonSkin.Steel, k, Cream)) OnRestart?.Invoke();
            if (UiKit.Button(Row(2), "SETTINGS", rButton, ButtonSkin.Steel, k, Cream)) OnSettings?.Invoke();
            if (UiKit.Button(Row(3), "GARAGE", rButton, ButtonSkin.Steel, k, Cream)) OnGarage?.Invoke();
            if (UiKit.Button(Row(4), "MAIN MENU", rButton, ButtonSkin.Orange, k, Cream)) OnMainMenu?.Invoke();
            Label(new Rect(0, py + ph + 10f * s, W, 30f * s), "ESC resume  ·  R restart  ·  G garage  ·  1 2 3 change track", rHint, new Color(1f, 1f, 1f, 0.75f));
        }
    }
}
