using System.Collections.Generic;
using UnityEngine;

namespace DuskDrift
{
    /// <summary>
    /// Turns a handful of control points into a full circuit at runtime: smooth spline, road mesh,
    /// curbs, lane dashes, checkered start line, invisible walls and scattered trees.
    /// Add this to a GameObject yourself to design your own track: edit Control Points in the inspector
    /// (they draw as gizmos in the Scene view) and press Play.
    /// </summary>
    public class TrackBuilder : MonoBehaviour
    {
        [Tooltip("Corners of the circuit, in order. The loop closes itself. The race runs from point 0 towards point 1.")]
        public Vector2[] controlPoints =
        {
            new Vector2(0, -20), new Vector2(25, -20), new Vector2(40, -12), new Vector2(42, 5),
            new Vector2(33, 15), new Vector2(21, 8), new Vector2(9, 15), new Vector2(10, 28),
            new Vector2(-5, 34), new Vector2(-22, 28), new Vector2(-30, 12), new Vector2(-26, -6),
            new Vector2(-15, -18)
        };
        public float scale = 2.8f;
        public float halfWidth = 4.5f;
        [Tooltip("Slow 'grass' band between the road edge and the wall.")]
        public float offRoadWidth = 3f;
        public int samples = 750;
        public int decorCount = 140;

        public TrackPath Build(ThemePalette pal, int seed)
        {
            // Track geometry is in world space, so keep this object at the origin.
            transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            transform.localScale = Vector3.one;

            var pts = SamplePath();
            var path = gameObject.GetComponent<TrackPath>();
            if (path == null) path = gameObject.AddComponent<TrackPath>();
            path.Init(pts, halfWidth);

            float hw = halfWidth, wallOff = halfWidth + offRoadWidth;

            Strip(path, "OffRoad", -wallOff, wallOff, 0, i => pal.offRoad);
            Strip(path, "WallLineL", wallOff, wallOff + 0.5f, 1, i => pal.wall);
            Strip(path, "WallLineR", -wallOff - 0.5f, -wallOff, 1, i => pal.wall);
            Strip(path, "Road", -hw, hw, 2, i => pal.road);
            Strip(path, "CurbL", hw - 0.6f, hw, 3, i => (i / 3) % 2 == 0 ? pal.curbA : pal.curbB);
            Strip(path, "CurbR", -hw, -hw + 0.6f, 3, i => (i / 3) % 2 == 0 ? pal.curbA : pal.curbB);
            Strip(path, "LaneDash", -0.12f, 0.12f, 3, i => (i / 6) % 2 == 0 ? pal.laneLine : (Color?)null);
            StartLine(path);
            Walls(path, wallOff);
            Decor(path, pal, seed, wallOff + 1.5f);
            return path;
        }

        Vector2[] SamplePath()
        {
            int c = controlPoints.Length;
            var dense = new List<Vector2>();
            for (int i = 0; i < c; i++)
            {
                Vector2 p0 = controlPoints[(i - 1 + c) % c] * scale, p1 = controlPoints[i] * scale;
                Vector2 p2 = controlPoints[(i + 1) % c] * scale, p3 = controlPoints[(i + 2) % c] * scale;
                for (int s = 0; s < 40; s++) dense.Add(CatmullRom(p0, p1, p2, p3, s / 40f));
            }

            // Re-sample to evenly spaced points so "index" maps linearly to distance.
            int m = dense.Count;
            var cum = new float[m + 1];
            for (int i = 1; i <= m; i++) cum[i] = cum[i - 1] + Vector2.Distance(dense[i - 1], dense[i % m]);
            float total = cum[m];
            var result = new Vector2[samples];
            int seg = 0;
            for (int k = 0; k < samples; k++)
            {
                float d = k * total / samples;
                while (seg < m - 1 && cum[seg + 1] < d) seg++;
                float t = (d - cum[seg]) / Mathf.Max(1e-5f, cum[seg + 1] - cum[seg]);
                result[k] = Vector2.Lerp(dense[seg], dense[(seg + 1) % m], t);
            }
            return result;
        }

        static Vector2 CatmullRom(Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, float t)
        {
            float t2 = t * t, t3 = t2 * t;
            return 0.5f * (2f * p1 + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
        }

        // ---------- mesh helpers ----------

        class MeshData
        {
            public readonly List<Vector3> v = new List<Vector3>();
            public readonly List<Color> c = new List<Color>();
            public readonly List<int> t = new List<int>();

            public void Quad(Vector2 a, Vector2 b, Vector2 cc, Vector2 d, Color col)
            {
                int s = v.Count;
                v.Add(a); v.Add(b); v.Add(cc); v.Add(d);
                c.Add(col); c.Add(col); c.Add(col); c.Add(col);
                t.Add(s); t.Add(s + 1); t.Add(s + 2);
                t.Add(s); t.Add(s + 2); t.Add(s + 3);
            }
        }

        GameObject MakeMeshObject(string name, MeshData md, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var mesh = new Mesh { name = name };
            if (md.v.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(md.v);
            mesh.SetColors(md.c);
            mesh.SetTriangles(md.t, 0);
            mesh.RecalculateBounds();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = SpriteFactory.UnlitMaterial;
            mr.sortingOrder = order;
            return go;
        }

        void Strip(TrackPath p, string name, float from, float to, int order, System.Func<int, Color?> colorAt)
        {
            var md = new MeshData();
            for (int i = 0; i < p.Count; i++)
            {
                Color? col = colorAt(i);
                if (col == null) continue;
                int j = (i + 1) % p.Count;
                md.Quad(p.Points[i] + p.Normals[i] * from, p.Points[i] + p.Normals[i] * to,
                        p.Points[j] + p.Normals[j] * to, p.Points[j] + p.Normals[j] * from, col.Value);
            }
            MakeMeshObject(name, md, order);
        }

        void StartLine(TrackPath p)
        {
            var md = new MeshData();
            const int cols = 8;
            float sq = 2f * p.HalfWidth / cols;
            Vector2 o = p.Points[0], n = p.Normals[0], t = p.Tangents[0];
            for (int r = 0; r < 2; r++)
                for (int c = 0; c < cols; c++)
                {
                    Vector2 a = o + n * (-p.HalfWidth + c * sq) + t * (r * sq - sq);
                    md.Quad(a, a + n * sq, a + n * sq + t * sq, a + t * sq,
                            (r + c) % 2 == 0 ? Color.white : new Color(0.08f, 0.07f, 0.12f));
                }
            MakeMeshObject("StartLine", md, 4);
        }

        void Walls(TrackPath p, float offset)
        {
            foreach (float side in new[] { 1f, -1f })
            {
                var go = new GameObject(side > 0 ? "WallL" : "WallR");
                go.transform.SetParent(transform, false);
                var pts = new Vector2[p.Count + 1];
                for (int i = 0; i < p.Count; i++) pts[i] = p.Points[i] + p.Normals[i] * offset * side;
                pts[p.Count] = pts[0];
                var edge = go.AddComponent<EdgeCollider2D>();
                edge.points = pts;
                edge.edgeRadius = 0.15f;
            }
        }

        void Decor(TrackPath p, ThemePalette pal, int seed, float clearance)
        {
            var root = new GameObject("Decor").transform;
            root.SetParent(transform, false);
            var rng = new System.Random(seed);
            float R() => (float)rng.NextDouble();

            Vector2 min = p.Points[0], max = p.Points[0];
            foreach (var q in p.Points) { min = Vector2.Min(min, q); max = Vector2.Max(max, q); }
            min -= Vector2.one * 25f; max += Vector2.one * 25f;

            int placed = 0;
            for (int attempt = 0; attempt < decorCount * 10 && placed < decorCount; attempt++)
            {
                var pos = new Vector2(Mathf.Lerp(min.x, max.x, R()), Mathf.Lerp(min.y, max.y, R()));
                p.FindNearestGlobal(pos, out float d);
                if (d < clearance) continue;

                float size = Mathf.Lerp(1.2f, 3f, R());
                Color col = pal.decor[rng.Next(pal.decor.Length)];

                var shadow = new GameObject("Shadow").AddComponent<SpriteRenderer>();
                shadow.sprite = SpriteFactory.Circle();
                shadow.sharedMaterial = SpriteFactory.UnlitMaterial;
                shadow.color = new Color(0, 0, 0, 0.35f);
                shadow.sortingOrder = 11;
                shadow.transform.SetParent(root, false);
                shadow.transform.localPosition = pos + new Vector2(0.25f, -0.25f) * size;
                shadow.transform.localScale = Vector3.one * size;

                var tree = new GameObject("Tree").AddComponent<SpriteRenderer>();
                tree.sprite = SpriteFactory.Circle();
                tree.sharedMaterial = SpriteFactory.UnlitMaterial;
                tree.color = col;
                tree.sortingOrder = 12;
                tree.transform.SetParent(root, false);
                tree.transform.localPosition = pos;
                tree.transform.localScale = Vector3.one * size;

                var shine = new GameObject("Shine").AddComponent<SpriteRenderer>();
                shine.sprite = SpriteFactory.Circle();
                shine.sharedMaterial = SpriteFactory.UnlitMaterial;
                shine.color = Color.Lerp(col, Color.white, 0.4f);
                shine.sortingOrder = 13;
                shine.transform.SetParent(tree.transform, false);
                shine.transform.localPosition = new Vector2(-0.18f, 0.18f);
                shine.transform.localScale = Vector3.one * 0.35f;
                placed++;
            }
        }

        void OnDrawGizmosSelected()
        {
            if (controlPoints == null || controlPoints.Length < 2) return;
            Gizmos.color = Color.cyan;
            for (int i = 0; i < controlPoints.Length; i++)
            {
                Vector2 a = controlPoints[i] * scale, b = controlPoints[(i + 1) % controlPoints.Length] * scale;
                Gizmos.DrawSphere(a, 1f);
                Gizmos.DrawLine(a, b);
            }
        }
    }
}
