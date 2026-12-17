using UnityEngine;

namespace DuskDrift
{
    /// <summary>
    /// The reward card beside the results panel: stars for this race, every coin payout line by line (place, coins, style,
    /// new stars, daily goals, milestones), the wallet total and a bar towards the next thing to unlock.
    /// </summary>
    public partial class RaceHUD
    {
        public RaceReward reward;

        GUIStyle rwLabel, rwAmount, rwTitle;
        float rwStylesFor = -1f;

        void RewardStyles()
        {
            if (rwLabel != null && Mathf.Approximately(rwStylesFor, s)) return;
            rwStylesFor = s;
            GUIStyle Make(int size, TextAnchor a, FontStyle f = FontStyle.Bold) => new GUIStyle(GUI.skin.label)
            {
                fontSize = Mathf.Max(8, Mathf.RoundToInt(size * s)), fontStyle = f, alignment = a, wordWrap = false, clipping = TextClipping.Overflow
            };
            rwLabel = Make(22, TextAnchor.MiddleLeft);
            rwAmount = Make(26, TextAnchor.MiddleRight, FontStyle.BoldAndItalic);
            rwTitle = Make(30, TextAnchor.MiddleCenter, FontStyle.BoldAndItalic);
        }

        void RewardCard(float W, float H, float resultsX, float resultsW, float resultsY, float t, float k)
        {
            if (reward == null) return;
            RewardStyles();
            float w = Mathf.Min(470f * s, W - (resultsX + resultsW) - 30f * s);
            if (w < 300f * s) return;       // a very narrow window: skip the card rather than squash it
            float x = resultsX + resultsW + 22f * s;
            float rowH = 36f * s;
            int n = reward.Lines.Count;
            float h = 100f * s + 70f * s + n * rowH + 190f * s;
            float y = resultsY + 40f * s;
            UiKit.Panel(new Rect(x, y, w, h), k);
            UiKit.Outlined(new Rect(x, y + 18f * s, w, 44f * s), "RACE REWARD", rwTitle, BannerGold, new Color(0.25f, 0.10f, 0.05f), 2f * s);

            // stars for this race
            float sx = x + w / 2f - 3f * 40f * s;
            for (int i = 0; i < 3; i++)
            {
                bool got = i < reward.StarsEarned;
                float pop = Mathf.Clamp01((t - 0.5f - i * 0.25f) / 0.25f);
                float size = 64f * s * (got ? Mathf.Lerp(1.5f, 1f, pop) : 1f);
                var r = new Rect(sx + i * 80f * s + 40f * s - size / 2f, y + 112f * s - size / 2f, size, size);
                var old = GUI.color;
                GUI.color = got ? new Color(1f, 1f, 1f, pop) : new Color(0f, 0f, 0f, 0.45f);
                GUI.DrawTexture(r, UiKit.Tex("star", ResultsArt.Star));
                GUI.color = old;
            }
            string starNote = reward.StarsEarned >= 3 ? "PERFECT RACE" : "NEXT STAR: " + Progress.StarRule(reward.StarsEarned + 1).ToUpper();
            Label(new Rect(x, y + 142f * s, w, 28f * s), starNote, rHint, new Color(1f, 0.9f, 0.5f, 0.9f));

            // payout lines appear one after another
            float ly = y + 186f * s;
            int shown = 0;
            for (int i = 0; i < n; i++)
            {
                float appear = 0.7f + i * 0.28f;
                if (t < appear) break;
                shown++;
                var line = reward.Lines[i];
                Color c = line.Highlight ? BannerGold : Cream;
                float a = Mathf.Clamp01((t - appear) / 0.2f);
                c.a = a;
                FitLabel(new Rect(x + 34f * s, ly + i * rowH, w - 68f * s - 90f * s, rowH), line.Label, rwLabel, c);
                Label(new Rect(x + 34f * s, ly + i * rowH, w - 68f * s, rowH), "+" + line.Amount, rwAmount, c);
            }

            // total and wallet
            float ty = ly + n * rowH + 10f * s;
            float done = 0.7f + n * 0.28f;
            if (t >= done)
            {
                Box(new Rect(x + 34f * s, ty, w - 68f * s, 3f * s), SoftBlue);
                var coin = UiKit.Tex("coin", ResultsArt.Coin);
                GUI.DrawTexture(new Rect(x + 34f * s, ty + 12f * s, 40f * s, 40f * s), coin);
                Label(new Rect(x + 84f * s, ty + 8f * s, 200f * s, 48f * s), "EARNED", rwLabel, Cream);
                Label(new Rect(x + 34f * s, ty + 8f * s, w - 68f * s, 48f * s), "+" + reward.Total, rwAmount, BannerGold);
                Label(new Rect(x + 34f * s, ty + 56f * s, w - 68f * s, 32f * s), "WALLET  " + reward.Wallet.ToString("N0"), rwLabel, SoftBlue);

                if (reward.NextName != null)
                {
                    float by = ty + 96f * s;
                    FitLabel(new Rect(x + 34f * s, by, w - 68f * s, 30f * s), "NEXT UNLOCK  " + reward.NextName, rwLabel, Cream);
                    UiKit.Inset(new Rect(x + 30f * s, by + 34f * s, w - 60f * s, 36f * s), k);
                    UiKit.Bar(new Rect(x + 40f * s, by + 41f * s, w - 80f * s, 22f * s), reward.NextProgress, BannerGold, k * 0.5f);
                    FitLabel(new Rect(x + 34f * s, by + 34f * s, w - 78f * s, 36f * s),
                        reward.NextProgress >= 1f ? "READY TO BUY!" : $"{reward.Wallet} / {reward.NextPrice}", rwAmount, Cream);
                }
            }
        }
    }
}
