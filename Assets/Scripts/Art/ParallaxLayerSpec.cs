using UnityEngine;

namespace DuskDrift
{
    public enum LayerKind
    {
        // Beach
        Water, WaveCrests, SandBars, CloudShadows,
        // Sand
        DuneRipples, DuneShade, Pebbles, DustStreaks,
        // Castle
        ShojiVoid, TatamiSlabs, Beams, Embers, CrimsonMist
    }

    /// <summary>One scrolling layer of a level's background (or foreground).</summary>
    [System.Serializable]
    public class ParallaxLayerSpec
    {
        public LayerKind kind;
        [Tooltip("1 = fixed to the world, below 1 = far away (slides slowly), above 1 = close to the camera.")]
        public float factor = 1f;
        [Tooltip("World units covered by one repeat of the texture.")]
        public float tileWorldSize = 40f;
        public int textureSize = 128;
        [Tooltip("Track is drawn at 0-4 and cars at 10. Below 0 = behind the track, above 20 = in front of everything.")]
        public int sortingOrder = -30;
        public Color colorA = Color.white, colorB = new Color(0.5f,0.5f,0.5f,1f), colorC = Color.black;
        [Tooltip("Constant scroll speed of the layer's content, in world units per second.")]
        public Vector2 drift;
        [Range(0f, 1f)] public float opacity = 1f;

        public static ParallaxLayerSpec Make(LayerKind kind, float factor, float tile, int tex, int order,
            string a, string b, string c, float opacity = 1f, float driftX = 0f, float driftY = 0f)
        {
            return new ParallaxLayerSpec
            {
                kind = kind, factor = factor, tileWorldSize = tile, textureSize = tex, sortingOrder = order,
                colorA = ThemePalette.Hex(a), colorB = ThemePalette.Hex(b), colorC = ThemePalette.Hex(c),
                opacity = opacity, drift = new Vector2(driftX, driftY)
            };
        }
    }
}
