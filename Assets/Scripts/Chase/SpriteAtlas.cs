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
        public readonly Color[] Pixels;      // bottom-up rows, like Texture2D
        public Vector2 WhiteUV { get; private set; }
        public Texture2D Texture { get; private set; }

        readonly List<Vector4> uvs = new List<Vector4>();
        int penX = 1, penY = 1, rowH;

        public SpriteAtlas(int size = 1024)
        {
            Size = size;
            Pixels = new Color[size * size];
            // 2x2 white block at the origin for flat-coloured quads
            for (int y = 0; y < 3; y++) for (int x = 0; x < 3; x++) Pixels[y * size + x] = Color.white;
            WhiteUV = new Vector2(1.5f / size, 1.5f / size);
            penX = 4;
            rowH = 3;
        }

        public int Count => uvs.Count;
        public Vector4 UV(int id) => uvs[id];

        /// <summary>Add a canvas and get its id. Pixels are copied with a one-pixel transparent gap.</summary>
        public int Add(PixelCanvas c)
        {
            int s = c.Size;
            if (penX + s + 1 > Size) { penX = 1; penY += rowH + 1; rowH = 0; }
            if (penY + s + 1 > Size) throw new System.Exception("Sprite atlas is full");
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                    Pixels[(penY + y) * Size + penX + x] = c.Px[y * s + x];
            uvs.Add(new Vector4(penX / (float)Size, penY / (float)Size, (penX + s) / (float)Size, (penY + s) / (float)Size));
            penX += s + 1;
            rowH = Mathf.Max(rowH, s);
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
            Texture.SetPixels(Pixels);
            Texture.Apply();
#endif
        }
    }
}
