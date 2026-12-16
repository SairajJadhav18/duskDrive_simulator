using UnityEngine;

namespace DuskDrift
{
    /// <summary>Makes a lantern's glow breathe and flicker.</summary>
    public class LanternFlicker : MonoBehaviour
    {
        public SpriteRenderer glow;
        public float baseScale = 4f;
        public float baseAlpha = 0.45f;
        float seed;
        Color col;

        void Start()
        {
            seed = Random.value * 100f;
            if (glow != null) col = glow.color;
        }

        void Update()
        {
            if (glow == null) return;
            float n = Mathf.PerlinNoise(seed, Time.time * 2.2f);
            glow.transform.localScale = Vector3.one * baseScale * Mathf.Lerp(0.88f, 1.1f, n);
            col.a = baseAlpha * Mathf.Lerp(0.7f, 1.1f, n);
            glow.color = col;
        }
    }
}
