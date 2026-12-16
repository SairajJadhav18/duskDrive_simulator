using UnityEngine;

namespace DuskDrift
{
    public enum LevelId { Beach = 0, Sand = 1, Castle = 2 }

    public enum DecorStyle { Blobs, Beach, Desert, Castle }

    public class LevelTheme
    {
        public LevelId id;
        public string name;
        public ThemePalette palette;
        public DecorStyle decor;
        public ParallaxLayerSpec[] layers;
    }

    /// <summary>The three levels. Tweak colours and layers here to restyle a level.</summary>
    public static class LevelThemes
    {
        public const int Count = 3;

        public static LevelTheme Get(LevelId id)
        {
            switch (id)
            {
                case LevelId.Sand: return Sand();
                case LevelId.Castle: return Castle();
                default: return Beach();
            }
        }

        static Color H(string s) => ThemePalette.Hex(s);

        static ParallaxLayerSpec L(LayerKind k, float f, float tile, int tex, int order, string a, string b, string c,
            float opacity = 1f, float dx = 0f, float dy = 0f) =>
            ParallaxLayerSpec.Make(k, f, tile, tex, order, a, b, c, opacity, dx, dy);

        static LevelTheme Beach() => new LevelTheme
        {
            id = LevelId.Beach,
            name = "SUNSET BEACH",
            decor = DecorStyle.Beach,
            palette = new ThemePalette
            {
                ground = H("#0E7C95"), offRoad = H("#EBD7A4"), wall = H("#A07C4C"), road = H("#58647A"),
                curbA = H("#FF6B6B"), curbB = H("#FFF6E5"), laneLine = H("#FFF1C1"),
                decor = new[] { H("#2FBF71"), H("#FF6B6B"), H("#FFF1E0"), H("#E0C9A6") },
                skid = new Color(0.1f, 0.1f, 0.18f, 0.5f), flame = H("#FFB347"), uiText = H("#FFFDF5")
            },
            layers = new[]
            {
                L(LayerKind.Water,        0.45f, 36f, 128, -30, "#0E7C95", "#8BE8EE", "#075A74", 1f, 0.4f, 0.2f),
                L(LayerKind.WaveCrests,   0.65f, 32f, 128, -29, "#DDF8F8", "#FFFFFF", "#FFFFFF", 0.9f, 0.9f, -0.3f),
                L(LayerKind.SandBars,     0.85f, 56f, 160, -28, "#F2DDA8", "#CDB27A", "#E8FBFA"),
                L(LayerKind.CloudShadows, 1.30f, 70f, 128, 30,  "#06303F", "#000000", "#000000", 0.18f, 2f, 0.6f)
            }
        };

        static LevelTheme Sand() => new LevelTheme
        {
            id = LevelId.Sand,
            name = "GOLDEN DUNES",
            decor = DecorStyle.Desert,
            palette = new ThemePalette
            {
                ground = H("#D9A441"), offRoad = H("#C98B3C"), wall = H("#7A4E26"), road = H("#5D4B45"),
                curbA = H("#E4572E"), curbB = H("#FFF1D6"), laneLine = H("#FFD166"),
                decor = new[] { H("#5C8A4A"), H("#A07850"), H("#F28CB1"), H("#6E5039") },
                skid = new Color(0.12f, 0.07f, 0.04f, 0.5f), flame = H("#FFD166"), uiText = H("#FFF8E8")
            },
            layers = new[]
            {
                L(LayerKind.DuneRipples, 0.50f, 40f, 128, -30, "#E2B15C", "#F2C97A", "#C48A3A"),
                L(LayerKind.DuneShade,   0.75f, 56f, 160, -29, "#F6D58E", "#9A5E26", "#000000", 0.9f),
                L(LayerKind.Pebbles,     0.95f, 36f, 128, -28, "#8C6239", "#C99A66", "#6E7F3E"),
                L(LayerKind.DustStreaks, 1.30f, 60f, 128, 30,  "#FFF0C8", "#FFFFFF", "#FFFFFF", 0.35f, 6f, 1f)
            }
        };

        static LevelTheme Castle() => new LevelTheme
        {
            id = LevelId.Castle,
            name = "ENDLESS CASTLE",
            decor = DecorStyle.Castle,
            palette = new ThemePalette
            {
                ground = H("#12040A"), offRoad = H("#2B0F16"), wall = H("#08020A"), road = H("#3A2530"),
                curbA = H("#C1272D"), curbB = H("#E9D8B4"), laneLine = H("#F2B544"),
                decor = new[] { H("#E63946"), H("#FFB454"), H("#D8C3A5"), H("#5A2A2A") },
                skid = new Color(0f, 0f, 0f, 0.6f), flame = H("#FF9E3D"), uiText = H("#F6E7CB")
            },
            layers = new[]
            {
                L(LayerKind.ShojiVoid,   0.20f, 64f, 192, -30, "#14040A", "#3A1218", "#8A1F1F"),
                L(LayerKind.TatamiSlabs, 0.45f, 56f, 192, -29, "#4A2A24", "#7A5238", "#1A0A0C", 0.95f),
                L(LayerKind.Beams,       0.75f, 48f, 160, -28, "#2A0F12", "#6B2B22", "#000000"),
                L(LayerKind.Embers,      1.25f, 40f, 128, 30,  "#FFB454", "#FF5A36", "#FF5A36", 0.9f, 0.6f, 2.5f),
                L(LayerKind.CrimsonMist, 1.50f, 90f, 128, 31,  "#7A1020", "#000000", "#000000", 0.16f, 1.2f, 0.3f)
            }
        };
    }
}
