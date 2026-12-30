using System.Collections.Generic;
using UnityEngine;

namespace DuskDrift
{
    /// <summary>
    /// The picture and the little map shown for each track in the garage. The picture is a pixel-art still of the level's
    /// own scenery (sky, sun, horizon layers, road) drawn from the same theme and the same art generators the race uses;
    /// the map is the track's top-down outline. Built once per level and kept.
    /// </summary>
    public static class TrackPreview
    {
        public const int W = 178, H = 100;       // one pixel is 0.1 screen units, like the race view (17.78 x 10)

        public class Preview
        {
            public Texture2D Scene, Map;
            public bool Loop;
        }

        public class Info
        {
            public string Name, Blurb, Description, Laps;
            public int Difficulty;      // 1 easy, 2 medium, 3 hard
            public string DifficultyName => Difficulty <= 1 ? "EASY" : (Difficulty == 2 ? "MEDIUM" : "HARD");
        }

        static readonly Info[] infos =
        {
            new Info { Name = "SUNSET BEACH", Blurb = "Palm-lined seaside sprint at sunset", Difficulty = 1, Laps = "3 LAPS",
                Description = "A wide, flowing loop along the shore. Plenty of room to learn drifting, but watch the sky: bomber planes drop bombs on the road." },
            new Info { Name = "GOLDEN DUNES", Blurb = "Sandstone canyon run under a hot sun", Difficulty = 2, Laps = "3 LAPS",
                Description = "Hills and tighter bends through sandstone canyons, with two rock tunnels. Blind crests reward a steady line." },
            new Info { Name = "ENDLESS CASTLE", Blurb = "Lantern-lit halls under a blood moon", Difficulty = 3, Laps = "ONE LONG RUN",
                Description = "One long run up through the castle grounds, past swinging wrecking balls and through a tunnel, ending in a huge jump before the finish." },
        };

        public static Info InfoFor(LevelId id) => infos[(int)id];

        static readonly Dictionary<LevelId, Preview> cache = new Dictionary<LevelId, Preview>();

        public static Preview Get(LevelId id)
        {
            if (cache.TryGetValue(id, out var p) && p.Scene != null) return p;
            var theme = LevelThemes.Get(id);
            p = new Preview { Scene = Scene(theme), Map = Map(theme), Loop = !theme.pointToPoint };
            cache[id] = p;
            return p;
        }

        public static void Dispose()
        {
            foreach (var p in cache.Values)
            {
                if (p.Scene != null) Object.Destroy(p.Scene);
                if (p.Map != null) Object.Destroy(p.Map);
            }
            cache.Clear();
        }

        static Color Over(Color d, Color s)
        {
            float a = s.a;
            return new Color(d.r + (s.r - d.r) * a, d.g + (s.g - d.g) * a, d.b + (s.b - d.b) * a, 1f);
        }

        static Color Sample(PixelCanvas cv, float u, float v)      // u, v in 0..1, v from the bottom
        {
            int x = Mathf.Clamp(Mathf.FloorToInt(u * cv.Size), 0, cv.Size - 1), y = Mathf.Clamp(Mathf.FloorToInt(v * cv.Size), 0, cv.Size - 1);
            return cv.Px[y * cv.Size + x];
        }

        const float HorizonY = 0.9f, ViewTop = 5f, Unit = 0.1f;
        const float TileUnits = 256f / 18f;     // a 512-texel horizon tile at 36 texels per unit = 14.2 units

        static Texture2D Scene(LevelTheme t)
        {
            var px = ScenePixels(t);
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "DuskDrift track preview " + t.id };
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        /// <summary>The scene as W x H pixels, bottom row first.</summary>
        public static Color[] ScenePixels(LevelTheme t)
        {
            var px = new Color[W * H];
            var layerArt = new PixelCanvas[t.layers.Length];
            for (int i = 0; i < layerArt.Length; i++)
            {
                var L = t.layers[i];
                layerArt[i] = HorizonArt.Generate(L.kind, L.a, L.b, L.c, 7 * 31 + i * 7 + 1);
            }
            PixelCanvas sun = null, glow = null;
            if (t.sun != SunStyle.None)
            {
                sun = HorizonArt.Sun(128, t.sunTop, t.sunBottom, t.sun == SunStyle.Sunset);
                glow = HorizonArt.Glow(128, new Color(t.sunGlow.r, t.sunGlow.g, t.sunGlow.b, 0.55f));
            }
            var rs = t.road;
            for (int y = 0; y < H; y++)
            {
                float wy = (y + 0.5f) * Unit - ViewTop;               // screen units above the view centre
                for (int x = 0; x < W; x++)
                {
                    float wx = (x + 0.5f) * Unit - 8.89f;
                    Color c;
                    if (wy >= HorizonY)
                    {
                        float f = Mathf.Clamp01((wy - HorizonY) / (ViewTop - HorizonY));
                        c = f < 0.5f ? Color.Lerp(t.skyHorizon, t.skyMid, f * 2f) : Color.Lerp(t.skyMid, t.skyTop, (f - 0.5f) * 2f);
                        if (glow != null)
                        {
                            float gd = t.sunRadius * 6f;
                            float u = (wx - t.sunPos.x) / gd + 0.5f, v = (wy - (HorizonY + t.sunPos.y)) / gd + 0.5f;
                            if (u >= 0f && u < 1f && v >= 0f && v < 1f) c = Over(c, Sample(glow, u, v));
                        }
                        if (sun != null)
                        {
                            float sd = t.sunRadius * 2f;
                            float u = (wx - t.sunPos.x) / sd + 0.5f, v = (wy - (HorizonY + t.sunPos.y)) / sd + 0.5f;
                            if (u >= 0f && u < 1f && v >= 0f && v < 1f) c = Over(c, Sample(sun, u, v));
                        }
                        for (int i = 0; i < layerArt.Length; i++)
                        {
                            float v = (wy - (HorizonY + t.layers[i].yOffset)) / TileUnits;
                            if (v < 0f || v >= 1f) continue;
                            float u = Mathf.Repeat(0.37f + wx / TileUnits, 1f);
                            var s = Sample(layerArt[i], u, v);
                            s.a *= t.layers[i].alpha;
                            c = Over(c, s);
                        }
                    }
                    else
                    {
                        float d = (HorizonY - wy) / (HorizonY + ViewTop);       // 0 at the horizon, 1 at the bottom edge
                        float z = 1f / Mathf.Max(d, 0.02f);
                        bool band = Mathf.FloorToInt(z * 0.7f) % 2 == 0;
                        float half = d * 6.2f, ax = Mathf.Abs(wx);
                        if (ax < half) c = band ? rs.roadLight : rs.roadDark;
                        else if (ax < half * 1.14f) c = band ? rs.rumbleA : rs.rumbleB;
                        else c = band ? rs.grassLight : rs.grassDark;
                        if (ax < half && band && (ax < half * 0.02f || Mathf.Abs(ax - half * 0.5f) < half * 0.015f)) c = rs.lane;
                        c = Color.Lerp(c, t.skyHorizon, Mathf.Clamp01(1f - d * 5f) * 0.8f);       // haze toward the horizon
                    }
                    c.a = 1f;
                    px[y * W + x] = c;
                }
            }
            return px;
        }

        /// <summary>The track's top-down outline in a round frame, like the race minimap: start dot, and a finish flag on a point-to-point run.</summary>
        static Texture2D Map(LevelTheme t)
        {
            var track = RoadTrack.FromLayout(t.layout, t.segments, t.curveStrength, t.hills, t.pointToPoint);
            var path = track.Path;
            Vector2 mn = path[0], mx = path[0];
            foreach (var q in path) { mn = Vector2.Min(mn, q); mx = Vector2.Max(mx, q); }
            float range = Mathf.Max(mx.x - mn.x, mx.y - mn.y);
            Vector2 mid = (mn + mx) / 2f;
            const int N = 128;
            var cv = new PixelCanvas(N) { Wrap = false };
            cv.Disc(N / 2f, N / 2f, N / 2f - 1f, new Color(0.04f, 0.03f, 0.10f, 0.78f));
            for (int i = 0; i < 360; i += 3)
            {
                float a = i * Mathf.Deg2Rad;
                cv.Disc(N / 2f + Mathf.Cos(a) * (N / 2f - 2f), N / 2f + Mathf.Sin(a) * (N / 2f - 2f), 1.1f, new Color(0.35f, 0.9f, 1f, 0.8f));
            }
            Vector2 P(Vector2 w) => new Vector2(N / 2f + (w.x - mid.x) / range * N * 0.7f, N / 2f + (w.y - mid.y) / range * N * 0.7f);
            int step = 6;
            for (int pass = 0; pass < 2; pass++)
                for (int i = 0; i < path.Length; i += step)
                {
                    if (track.Open && i + step >= path.Length) break;
                    var a = P(path[i]); var b = P(path[(i + step) % path.Length]);
                    cv.Line(a.x, a.y, b.x, b.y, pass == 0 ? 5f : 2.6f, pass == 0 ? new Color(0f, 0f, 0f, 0.6f) : new Color(1f, 1f, 1f, 0.95f));
                }
            var st = P(path[0]);
            cv.Disc(st.x, st.y, 3.4f, Color.white);
            cv.Disc(st.x, st.y, 2f, new Color(0.1f, 0.1f, 0.1f));
            if (track.Open)
            {
                var fin = P(path[path.Length - 1]);
                cv.Disc(fin.x, fin.y, 3.8f, Color.white);
                cv.Disc(fin.x, fin.y, 2.3f, new Color(0.9f, 0.1f, 0.15f));
            }
            var tex = cv.ToTexture(false, true);
            tex.name = "DuskDrift track map " + t.id;
            return tex;
        }
    }
}
