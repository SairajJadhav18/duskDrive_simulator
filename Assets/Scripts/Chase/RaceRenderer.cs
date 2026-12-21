using System.Collections.Generic;
using UnityEngine;

namespace DuskDrift
{
    /// <summary>
    /// Shows a RaceFrame on screen: a sky gradient, the sun, the scrolling horizon layers, and one mesh for
    /// the road and every billboard. The orthographic camera spans RoadView.ViewH units vertically.
    /// </summary>
    public class RaceRenderer : MonoBehaviour
    {
        public RaceFrame Frame { get; private set; }
        public bool Paused;

        Camera cam;
        Mesh roadMesh, skyMesh;
        Material roadMat, skyMat;
        readonly List<int> indices = new List<int>(24000);
        readonly List<Mesh> layerMeshes = new List<Mesh>();
        readonly List<Material> ownedMaterials = new List<Material>();
        readonly List<Object> owned = new List<Object>();
        float builtAspect = -1f;
        float tile;
        Vector3 camHome;

        const float TexelsPerUnit = HorizonArt.Size / (256f / 18f);   // horizon art: 512 px textures, 36 px per screen unit

        public void Init(RaceFrame frame, Camera camera)
        {
            Frame = frame;
            cam = camera;
            var theme = frame.World.Theme;
            float viewH = frame.View.ViewH;
            cam.orthographic = true;
            cam.orthographicSize = viewH / 2f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = theme.skyHorizon;
            camHome = new Vector3(0f, 0f, -10f);
            cam.transform.position = camHome;
            tile = HorizonArt.Size / TexelsPerUnit;

            // Sky
            skyMat = Own(new Material(Materials.Unlit) { name = "Sky" });
            skyMesh = OwnMesh("Sky");
            MakeRenderer("Sky", skyMesh, skyMat, -20);

            // Sun and its glow
            if (theme.sun != SunStyle.None)
            {
                var glow = HorizonArt.Glow(128, new Color(theme.sunGlow.r, theme.sunGlow.g, theme.sunGlow.b, 0.55f));
                var sun = HorizonArt.Sun(128, theme.sunTop, theme.sunBottom, theme.sun == SunStyle.Sunset);
                Vector3 pos = new Vector3(theme.sunPos.x, frame.View.HorizonShift + theme.sunPos.y, 0f);
                MakeSprite("SunGlow", glow, 128f / (theme.sunRadius * 6f), pos, -19, true);
                MakeSprite("Sun", sun, 128f / (theme.sunRadius * 2f), pos, -18, false);
            }

            // Horizon layers, back to front
            for (int i = 0; i < theme.layers.Length; i++)
            {
                var L = theme.layers[i];
                var tex = HorizonArt.Generate(L.kind, L.a, L.b, L.c, 7 * 31 + i * 7 + 1).ToTexture(true);
                tex.wrapMode = TextureWrapMode.Repeat;
                owned.Add(tex);
                var mat = Own(new Material(Materials.Unlit) { name = "Layer " + i, mainTexture = tex });
                var mesh = OwnMesh("Layer " + i);
                layerMeshes.Add(mesh);
                MakeRenderer("Layer " + i, mesh, mat, -15 + i);
            }

            // Road and billboards
            roadMat = Own(new Material(Materials.Unlit) { name = "Road", mainTexture = frame.Atlas.Texture });
            roadMesh = OwnMesh("Road");
            roadMesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            MakeRenderer("Road", roadMesh, roadMat, 0);
        }

        Material Own(Material m) { ownedMaterials.Add(m); return m; }

        Mesh OwnMesh(string name)
        {
            var m = new Mesh { name = name };
            m.MarkDynamic();
            owned.Add(m);
            return m;
        }

        void MakeRenderer(string name, Mesh mesh, Material mat, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.sortingOrder = order;
        }

        void MakeSprite(string name, PixelCanvas c, float ppu, Vector3 pos, int order, bool smooth)
        {
            var sprite = c.ToSprite(ppu, smooth);
            owned.Add(sprite.texture);
            owned.Add(sprite);
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = pos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sharedMaterial = Materials.Unlit;
            sr.sortingOrder = order;
        }

        void BuildSky(float viewW)
        {
            var theme = Frame.World.Theme;
            float h = Frame.View.ViewH / 2f + 1f, w = viewW / 2f + 2f, hz = Frame.View.HorizonShift;
            float mid = Mathf.Lerp(h, hz, 0.6f);
            var v = new List<Vector3>
            {
                new Vector3(-w, -h, 0), new Vector3(w, -h, 0), new Vector3(w, hz, 0), new Vector3(-w, hz, 0),
                new Vector3(w, mid, 0), new Vector3(-w, mid, 0), new Vector3(w, h, 0), new Vector3(-w, h, 0)
            };
            var c = new List<Color>
            {
                theme.skyHorizon, theme.skyHorizon, theme.skyHorizon, theme.skyHorizon,
                theme.skyMid, theme.skyMid, theme.skyTop, theme.skyTop
            };
            skyMesh.Clear();
            skyMesh.SetVertices(v);
            skyMesh.SetColors(c);
            skyMesh.SetTriangles(new List<int> { 0, 2, 1, 0, 3, 2, 3, 4, 2, 3, 5, 4, 5, 6, 4, 5, 7, 6 }, 0);
            skyMesh.bounds = new Bounds(Vector3.zero, new Vector3(1000f, 1000f, 10f));
        }

        void UpdateLayers(float viewW)
        {
            var theme = Frame.World.Theme;
            float w = viewW / 2f + 1f;
            for (int i = 0; i < layerMeshes.Count; i++)
            {
                var L = theme.layers[i];
                float y0 = Frame.View.HorizonShift + L.yOffset, y1 = y0 + tile;
                float u0 = 0.37f + Frame.LayerOffset[i] - w / tile, u1 = 0.37f + Frame.LayerOffset[i] + w / tile;
                var m = layerMeshes[i];
                m.Clear();
                m.SetVertices(new List<Vector3> { new Vector3(-w, y0, 0), new Vector3(w, y0, 0), new Vector3(w, y1, 0), new Vector3(-w, y1, 0) });
                m.SetUVs(0, new List<Vector2> { new Vector2(u0, 0), new Vector2(u1, 0), new Vector2(u1, 1), new Vector2(u0, 1) });
                var tint = new Color(1f, 1f, 1f, L.alpha);
                m.SetColors(new List<Color> { tint, tint, tint, tint });
                m.SetTriangles(new List<int> { 0, 2, 1, 0, 3, 2 }, 0);
                m.bounds = new Bounds(Vector3.zero, new Vector3(1000f, 1000f, 10f));
            }
        }

        void LateUpdate()
        {
            if (Frame == null || cam == null) return;
            float viewW = Frame.View.ViewH * cam.aspect;
            if (!Mathf.Approximately(viewW, builtAspect)) { BuildSky(viewW); builtAspect = viewW; }

            Frame.Build(viewW, Paused ? 0f : Time.deltaTime);
            UpdateLayers(viewW);

            var q = Frame.Q;
            int quads = q.QuadCount;
            if (indices.Count != quads * 6)
            {
                indices.Clear();
                for (int i = 0; i < quads; i++)
                {
                    int b = i * 4;
                    indices.Add(b); indices.Add(b + 2); indices.Add(b + 1);
                    indices.Add(b); indices.Add(b + 3); indices.Add(b + 2);
                }
            }
            roadMesh.Clear();
            roadMesh.SetVertices(q.Verts);
            roadMesh.SetUVs(0, q.UVs);
            roadMesh.SetColors(q.Colors);
            roadMesh.SetTriangles(indices, 0);
            roadMesh.bounds = new Bounds(Vector3.zero, new Vector3(1000f, 1000f, 10f));

            cam.transform.position = camHome + new Vector3(Frame.ShakeX, Frame.ShakeY, 0f);
            cam.transform.rotation = Quaternion.Euler(0f, 0f, Frame.Roll + Frame.ShakeRoll);
        }

        void OnDestroy()
        {
            foreach (var m in ownedMaterials) if (m != null) Destroy(m);
            foreach (var o in owned) if (o != null) Destroy(o);
            if (Frame != null && Frame.Atlas.Texture != null) Destroy(Frame.Atlas.Texture);
        }
    }
}
