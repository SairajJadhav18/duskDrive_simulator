using UnityEngine;

namespace DuskDrift
{
    /// <summary>
    /// Immediate-mode HUD so the prototype needs no Canvas or TextMeshPro setup.
    /// Position, laps, timers, speed, boost meter, minimap, countdown, wrong-way warning and results.
    /// Replace with a uGUI / UI Toolkit HUD and a pixel font when you do the art pass.
    /// </summary>
    public class RaceHUD : MonoBehaviour
    {
        public RaceManager race;
        public TrackPath track;
        public ThemePalette palette;

        GUIStyle huge, big, mid, small, bigRight, midRight;
        float s = -1f;
        Vector2 mapMin, mapMax;
        bool mapReady;

        void Styles()
        {
            float scale = Screen.height / 1080f;
            if (huge != null && Mathf.Approximately(scale, s)) return;
            s = scale;
            GUIStyle Make(int size, TextAnchor a) => new GUIStyle(GUI.skin.label)
            {
                fontSize = Mathf.Max(8, Mathf.RoundToInt(size * s)),
                fontStyle = FontStyle.Bold,
                alignment = a,
                wordWrap = false,
                clipping = TextClipping.Overflow
            };
            huge = Make(180, TextAnchor.MiddleCenter);
            big = Make(64, TextAnchor.UpperLeft);
            mid = Make(34, TextAnchor.UpperLeft);
            small = Make(22, TextAnchor.UpperLeft);
            bigRight = Make(64, TextAnchor.UpperRight);
            midRight = Make(34, TextAnchor.UpperRight);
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

        static void Box(Rect r, Color c)
        {
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = old;
        }

        void OnGUI()
        {
            if (race == null || race.Player == null || track == null) return;
            Styles();
            float W = Screen.width, H = Screen.height;
            var p = race.Player;
            Color text = palette.uiText;
            Color accent = palette.laneLine;

            // Top left: position and lap
            Label(new Rect(40 * s, 24 * s, 600 * s, 90 * s), $"POS {race.PlaceOf(p)}/{race.Racers.Count}", big, text);
            Label(new Rect(44 * s, 100 * s, 600 * s, 50 * s), $"LAP {Mathf.Clamp(p.Lap, 1, race.totalLaps)}/{race.totalLaps}", mid, accent);

            // Top right: timers
            float shown = p.Finished ? p.FinishTime : race.RaceTime;
            Label(new Rect(W - 640 * s, 24 * s, 600 * s, 90 * s), RaceManager.FormatTime(race.CurrentState == RaceManager.State.Countdown ? 0f : shown), bigRight, text);
            Label(new Rect(W - 640 * s, 100 * s, 600 * s, 50 * s), $"LAST {RaceManager.FormatTime(p.LastLapTime)}", midRight, text);
            Label(new Rect(W - 640 * s, 140 * s, 600 * s, 50 * s), $"BEST {RaceManager.FormatTime(race.BestLapRecord)}", midRight, accent);

            // Bottom left: speed and boost meter
            Label(new Rect(40 * s, H - 200 * s, 600 * s, 90 * s), $"{Mathf.RoundToInt(p.car.Speed * 9f)} km/h", big, text);
            var bar = new Rect(44 * s, H - 104 * s, 420 * s, 26 * s);
            Box(new Rect(bar.x - 4 * s, bar.y - 4 * s, bar.width + 8 * s, bar.height + 8 * s), new Color(0f, 0f, 0f, 0.5f));
            bool full = p.car.Boost01 >= 0.999f;
            Color fill = p.car.IsBoosting ? palette.flame : (full && Mathf.Repeat(Time.unscaledTime, 0.4f) < 0.2f ? Color.white : palette.curbA);
            Box(new Rect(bar.x, bar.y, bar.width * p.car.Boost01, bar.height), fill);
            Label(new Rect(44 * s, H - 70 * s, 800 * s, 40 * s), "HOLD SPACE TO DRIFT  ·  SHIFT TO BOOST", small, text);

            Minimap(new Rect(W - 300 * s, H - 300 * s, 260 * s, 260 * s));

            // Centre messages
            var centre = new Rect(0f, H * 0.5f - 120 * s, W, 240 * s);
            if (race.CurrentState == RaceManager.State.Countdown)
                Label(centre, Mathf.CeilToInt(race.CountdownRemaining).ToString(), huge, text);
            else if (race.CurrentState == RaceManager.State.Racing && race.RaceTime < 0.8f)
                Label(centre, "GO!", huge, accent);
            else if (!p.Finished && p.car.Speed > 2f && p.Index >= 0 &&
                     Vector2.Dot(p.transform.up, track.Tangent(p.Index)) < -0.4f)
                Label(centre, "WRONG WAY", huge, palette.curbA);

            if (p.Finished) Results(W, H);
            if (race.Paused)
            {
                Box(new Rect(0, 0, W, H), new Color(0f, 0f, 0f, 0.5f));
                Label(centre, "PAUSED", huge, text);
                Label(new Rect(0, centre.yMax, W, 50 * s), "Esc to resume  ·  R to restart", new GUIStyle(mid) { alignment = TextAnchor.UpperCenter }, text);
            }
        }

        void Minimap(Rect r)
        {
            if (!mapReady)
            {
                mapMin = mapMax = track.Points[0];
                foreach (var q in track.Points) { mapMin = Vector2.Min(mapMin, q); mapMax = Vector2.Max(mapMax, q); }
                mapReady = true;
            }
            Box(r, new Color(0f, 0f, 0f, 0.35f));
            float range = Mathf.Max(mapMax.x - mapMin.x, mapMax.y - mapMin.y);
            float pad = 14f * s, size = r.width - pad * 2f;
            Vector2 ToMap(Vector2 w) => new Vector2(
                r.x + pad + (w.x - mapMin.x) / range * size,
                r.y + pad + size - (w.y - mapMin.y) / range * size);

            float dot = 4f * s;
            for (int i = 0; i < track.Count; i += 4)
            {
                var m = ToMap(track.Points[i]);
                Box(new Rect(m.x - dot / 2, m.y - dot / 2, dot, dot), new Color(1f, 1f, 1f, 0.5f));
            }
            foreach (var racer in race.Racers)
            {
                float d = (racer.IsPlayer ? 14f : 10f) * s;
                var m = ToMap(racer.transform.position);
                if (racer.IsPlayer) Box(new Rect(m.x - d / 2 - 2 * s, m.y - d / 2 - 2 * s, d + 4 * s, d + 4 * s), Color.white);
                Box(new Rect(m.x - d / 2, m.y - d / 2, d, d), racer.Color);
            }
        }

        void Results(float W, float H)
        {
            float w = 760 * s, rowH = 52 * s;
            float h = 150 * s + rowH * race.Standings.Count;
            var panel = new Rect((W - w) / 2f, (H - h) / 2f, w, h);
            Box(panel, new Color(0.05f, 0.04f, 0.1f, 0.85f));
            Label(new Rect(panel.x + 40 * s, panel.y + 20 * s, w, 80 * s), $"FINISHED  P{race.Player.FinishPlace}", big, palette.laneLine);
            for (int i = 0; i < race.Standings.Count; i++)
            {
                var r = race.Standings[i];
                float y = panel.y + 110 * s + i * rowH;
                Box(new Rect(panel.x + 40 * s, y + 12 * s, 22 * s, 22 * s), r.Color);
                Label(new Rect(panel.x + 80 * s, y, 400 * s, rowH), $"{i + 1}. {r.DisplayName}", mid, r.IsPlayer ? palette.laneLine : palette.uiText);
                Label(new Rect(panel.x, y, w - 40 * s, rowH), r.Finished ? RaceManager.FormatTime(r.FinishTime) : "racing…", midRight, palette.uiText);
            }
            Label(new Rect(panel.x, panel.yMax + 16 * s, w, 50 * s), "Press R to race again", new GUIStyle(mid) { alignment = TextAnchor.UpperCenter }, palette.uiText);
        }
    }
}
