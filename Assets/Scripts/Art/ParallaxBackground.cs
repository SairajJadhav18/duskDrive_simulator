using System.Collections.Generic;
using UnityEngine;

namespace DuskDrift
{
    /// <summary>
    /// Endless scrolling background. Each layer is a camera-sized quad whose UVs slide at a fraction
    /// of the camera's movement, so distant layers drift slowly and foreground layers rush past.
    /// Sorting order decides whether a layer sits behind the track or in front of the cars.
    /// </summary>
    [DefaultExecutionOrder(200)]
    public class ParallaxBackground : MonoBehaviour
    {
        class Layer
        {
            public ParallaxLayerSpec spec;
            public Transform t;
            public Mesh mesh;
            public Material mat;
            public Texture2D tex;
            public readonly Vector3[] verts = new Vector3[4];
            public readonly Vector2[] uvs = new Vector2[4];
        }

        readonly List<Layer> layers = new List<Layer>();
        Camera cam;

        public void Init(Camera camera, ParallaxLayerSpec[] specs, int seed)
        {
            cam = camera;
            for (int i = 0; i < specs.Length; i++)
            {
                var spec = specs[i];
                var L = new Layer { spec = spec };
                L.tex = ParallaxArt.Generate(spec, seed * 31 + i * 7 + 1).ToTexture(true);
                L.mat = new Material(SpriteFactory.UnlitMaterial) { name = "Parallax " + spec.kind, mainTexture = L.tex };

                var go = new GameObject("Layer " + spec.kind);
                go.transform.SetParent(transform, false);
                L.t = go.transform;

                L.mesh = new Mesh { name = spec.kind.ToString() };
                L.mesh.MarkDynamic();
                L.mesh.vertices = L.verts;
                L.mesh.uv = L.uvs;
                var col = new Color(1f, 1f, 1f, spec.opacity);
                L.mesh.colors = new[] { col, col, col, col };
                L.mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
                go.AddComponent<MeshFilter>().sharedMesh = L.mesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = L.mat;
                mr.sortingOrder = spec.sortingOrder;
                layers.Add(L);
            }
            Refresh();
        }

        void LateUpdate() => Refresh();

        void Refresh()
        {
            if (cam == null) return;
            Vector2 cp = cam.transform.position;
            float hh = cam.orthographicSize + 1f;
            float hw = hh * cam.aspect;
            foreach (var L in layers)
            {
                var sp = L.spec;
                L.t.position = new Vector3(cp.x, cp.y, 0f);
                L.verts[0] = new Vector3(-hw, -hh); L.verts[1] = new Vector3(-hw, hh);
                L.verts[2] = new Vector3(hw, hh);   L.verts[3] = new Vector3(hw, -hh);

                float time = Time.time;
                float ox = Mathf.Repeat((cp.x * sp.factor - sp.drift.x * time) / sp.tileWorldSize, 1f);
                float oy = Mathf.Repeat((cp.y * sp.factor - sp.drift.y * time) / sp.tileWorldSize, 1f);
                float uw = hw / sp.tileWorldSize, uh = hh / sp.tileWorldSize;
                L.uvs[0] = new Vector2(ox - uw, oy - uh); L.uvs[1] = new Vector2(ox - uw, oy + uh);
                L.uvs[2] = new Vector2(ox + uw, oy + uh); L.uvs[3] = new Vector2(ox + uw, oy - uh);

                L.mesh.vertices = L.verts;
                L.mesh.uv = L.uvs;
                L.mesh.RecalculateBounds();
            }
        }

        void OnDestroy()
        {
            foreach (var L in layers)
            {
                if (L.tex != null) Destroy(L.tex);
                if (L.mat != null) Destroy(L.mat);
                if (L.mesh != null) Destroy(L.mesh);
            }
        }
    }
}
