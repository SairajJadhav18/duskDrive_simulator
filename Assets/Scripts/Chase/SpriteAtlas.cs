using System.Collections.Generic;
using UnityEngine;

namespace DuskDrift
{
    /// <summary>
    /// Packs every pixel-art canvas the race needs (scenery, cars, traffic, pickups, hazards, effects)
    /// into one texture, so the road and all billboards draw as a single mesh with one material.
    /// </summary>
    public class SpriteAtlas
    {
        public readonly int Size;
        public readonly Color32[] Pixels;    // bottom-up rows, like Texture2D
        public Vector2 WhiteUV { get; private set; }
        public Texture2D Texture { get; private set; }

        readonly List<Vector4> uvs = new List<Vector4>();
        int penX = 1, penY = 1, rowH;

        public SpriteAtlas(int size = 2048)
        {
            Size = size;
            Pixels = new Color32[size * size];
            // 2x2 white block at the origin for flat-coloured quads
            for (int y = 0; y < 3; y++) for (int x = 0; x < 3; x++) Pixels[y * size + x] = new Color32(255, 255, 255, 255);
            WhiteUV = new Vector2(1.5f / size, 1.5f / size);
            penX = 4;
            rowH = 3;
        }

        public int Count => uvs.Count;
        public Vector4 UV(int id) => uvs[id];

        /// <summary>Add a canvas and get its id. Pixels are copied with a one-pixel transparent gap.</summary>
        public int Add(PixelCanvas c)
        {
            int n = c.Size;
            var px = new Color32[n * n];
            for (int i = 0; i < px.Length; i++) px[i] = c.Px[i];
            return Add(px, n, n);
        }

        /// <summary>Add a block of bottom-up pixels (w by h) and get its id.</summary>
        public int Add(Color32[] px, int w, int h)
        {
            if (penX + w + 1 > Size) { penX = 1; penY += rowH + 1; rowH = 0; }
            if (penY + h + 1 > Size) throw new System.Exception("Sprite atlas is full");
            for (int y = 0; y < h; y++)
                System.Array.Copy(px, y * w, Pixels, (penY + y) * Size + penX, w);
            uvs.Add(new Vector4(penX / (float)Size, penY / (float)Size, (penX + w) / (float)Size, (penY + h) / (float)Size));
            penX += w + 1;
            rowH = Mathf.Max(rowH, h);
            return uvs.Count - 1;
        }

        public void Build()
        {
#if !PREVIEW_HARNESS
            Texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                name = "DuskDrift Atlas"
            };
            Texture.SetPixels32(Pixels);
            Texture.Apply();
#endif
        }
    }
}
