using System.Collections.Generic;
using UnityEngine;

namespace DuskDrift
{
    /// <summary>One baked car: its size in metres and the colour used for its name tag and minimap dot.</summary>
    public class CarArt
    {
        public readonly string Id;
        public readonly float Width, Length, Height;   // metres
        public readonly Color TagColor;
        public readonly bool Player;

        public CarArt(string id, float width, float length, float height, string hex, bool player)
        {
            Id = id; Width = width; Length = length; Height = height; Player = player;
            TagColor = ThemePalette.Hex(hex);
        }

        /// <summary>Short display name, e.g. "REDEMOINHO".</summary>
        public string DisplayName
        {
            get
            {
                int i = Id.LastIndexOf('_');
                return (i >= 0 ? Id.Substring(i + 1) : Id).ToUpperInvariant();
            }
        }

        /// <summary>Body style from the id, e.g. "COUPE".</summary>
        public string Body
        {
            get
            {
                var parts = Id.Split('_');
                return parts.Length >= 3 ? parts[1].ToUpperInvariant() : "";
            }
        }
    }

    public static partial class CarArtCatalog
    {
        /// <summary>The three models offered for each class in the garage. The first one is the default.</summary>
        static readonly string[][] choices =
        {
            new[] { "rally_coupe_redemoinho", "rally_coupe_basalto", "rally_hatchback_vendaval" },        // Racecar
            new[] { "rally_convertible_atoleiro", "rally_convertible_procela", "rally_convertible_fornalha" }, // Dune buggy
            new[] { "rally_pickup_jararaca", "rally_pickup_tabuleiro", "rally_pickup_grota" },             // Truck
        };

        /// <summary>Small traffic: minivans, wagons and hatchbacks. Big traffic: long vans (the slow "trucks").</summary>
        public static readonly string[] SmallTraffic = { "street_minivan_pudim", "rally_minivan_pacoca", "street_wagon_rapadura", "street_hatchback_brigadeiro" };
        public static readonly string[] BigTraffic = { "rally_van_borralho", "rally_van_chuvarada", "rally_van_cafune", "rally_van_borralho" };

        static Dictionary<string, CarArt> byId;

        public static CarArt Find(string id)
        {
            if (byId == null)
            {
                byId = new Dictionary<string, CarArt>();
                foreach (var a in All) byId[a.Id] = a;
            }
            return id != null && byId.TryGetValue(id, out var art) ? art : null;
        }

        public static string[] ForClass(CarModel m) => choices[Mathf.Clamp((int)m, 0, choices.Length - 1)];

        /// <summary>The art for a class, falling back to the class default when the id is unknown or belongs to another class.</summary>
        public static CarArt Resolve(CarModel m, string id)
        {
            var list = ForClass(m);
            foreach (var s in list) if (s == id) return Find(s);
            return Find(list[0]);
        }

        /// <summary>Index of the race frame closest to a yaw in degrees (positive = nose turned right).</summary>
        public static int RaceFrame(float yaw)
        {
            yaw = Mathf.Repeat(yaw + 180f, 360f) - 180f;
            int best = 0;
            float bestD = float.MaxValue;
            for (int i = 0; i < RaceYaws.Length; i++)
            {
                float d = Mathf.Abs(Mathf.DeltaAngle(yaw, RaceYaws[i]));
                if (d < bestD) { bestD = d; best = i; }
            }
            return best;
        }
    }

    /// <summary>
    /// Loads the baked car sheets (PNG data stored as .bytes in Resources/Cars) and cuts them into frames.
    /// Pixels are bottom-up rows, like Texture2D.
    /// </summary>
    public static class CarSpriteBank
    {
        public struct Sheet
        {
            public Color32[] Px;
            public int W, H;
            public bool Valid => Px != null;
        }

        /// <summary>Reads a sheet by name ("&lt;id&gt;_race" or "&lt;id&gt;_garage"). The preview tool swaps this out.</summary>
        public static System.Func<string, Sheet> Loader = LoadFromResources;

        static readonly Dictionary<string, Sheet> cache = new Dictionary<string, Sheet>();

        public static Sheet Get(string name)
        {
            if (cache.TryGetValue(name, out var s)) return s;
            s = Loader(name);
            if (!s.Valid) Debug.LogWarning("DuskDrift: missing car sheet " + name);
            cache[name] = s;
            return s;
        }

        public static void ClearCache() => cache.Clear();

        /// <summary>Copies one px-by-px cell (column col, row counted from the top) out of a sheet.</summary>
        public static Color32[] Frame(Sheet s, int col, int row, int px)
        {
            var o = new Color32[px * px];
            if (!s.Valid) return o;
            int x0 = col * px, y0 = s.H - (row + 1) * px;
            if (x0 < 0 || y0 < 0 || x0 + px > s.W) return o;
            for (int y = 0; y < px; y++)
                System.Array.Copy(s.Px, (y0 + y) * s.W + x0, o, y * px, px);
            return o;
        }

        public static Color32[] RaceFrame(string id, int frame)
        {
            var s = Get(id + "_race");
            int n = s.Valid ? s.W / CarArtCatalog.RacePx : 1;
            return Frame(s, Mathf.Clamp(frame, 0, n - 1), 0, CarArtCatalog.RacePx);
        }

        static Sheet LoadFromResources(string name)
        {
#if !PREVIEW_HARNESS
            var ta = Resources.Load<TextAsset>("Cars/" + name);
            if (ta == null) return default;
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!tex.LoadImage(ta.bytes)) { Object.Destroy(tex); return default; }
            var s = new Sheet { Px = tex.GetPixels32(), W = tex.width, H = tex.height };
            Object.Destroy(tex);
            Resources.UnloadAsset(ta);
            return s;
#else
            return default;
#endif
        }

#if !PREVIEW_HARNESS
        /// <summary>A frame as a small point-filtered texture, for OnGUI (garage cards and the turntable).</summary>
        public static Texture2D ToTexture(Color32[] px, int size)
        {
            var t = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            t.SetPixels32(px);
            t.Apply();
            return t;
        }
#endif
    }
}
