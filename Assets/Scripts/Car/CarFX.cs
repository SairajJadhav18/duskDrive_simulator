using UnityEngine;

namespace DuskDrift
{
    /// <summary>
    /// Skid marks while drifting and a flame trail while boosting.
    /// Each skid is its own trail that gets left behind on the road and fades out.
    /// </summary>
    public class CarFX : MonoBehaviour
    {
        CarController car;
        ThemePalette pal;
        TrailRenderer skidL, skidR, flame;

        public void Init(CarController c, ThemePalette p) { car = c; pal = p; }

        void LateUpdate()
        {
            if (car == null) return;
            Toggle(ref skidL, car.IsDrifting, new Vector3(-0.38f, -0.55f), false);
            Toggle(ref skidR, car.IsDrifting, new Vector3(0.38f, -0.55f), false);
            Toggle(ref flame, car.IsBoosting, new Vector3(0f, -0.9f), true);
        }

        void Toggle(ref TrailRenderer tr, bool on, Vector3 local, bool isFlame)
        {
            if (on && tr == null) tr = Make(local, isFlame);
            else if (!on && tr != null) Release(ref tr);
        }

        void Release(ref TrailRenderer tr)
        {
            tr.emitting = false;
            tr.transform.SetParent(null, true);
            Destroy(tr.gameObject, tr.time + 0.1f);
            tr = null;
        }

        TrailRenderer Make(Vector3 local, bool isFlame)
        {
            var go = new GameObject(isFlame ? "BoostFlame" : "Skid");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = local;
            var t = go.AddComponent<TrailRenderer>();
            t.material = SpriteFactory.UnlitMaterial;
            t.numCapVertices = isFlame ? 4 : 0;
            t.minVertexDistance = 0.15f;
            if (isFlame)
            {
                t.time = 0.25f;
                t.startWidth = 0.55f; t.endWidth = 0f;
                t.startColor = pal.flame;
                t.endColor = new Color(1f, 0.35f, 0.2f, 0f);
                t.sortingOrder = 9;
            }
            else
            {
                t.time = 3f;
                t.startWidth = t.endWidth = 0.18f;
                t.startColor = pal.skid;
                t.endColor = new Color(pal.skid.r, pal.skid.g, pal.skid.b, 0f);
                t.sortingOrder = 5;
            }
            return t;
        }

        /// <summary>Drop trails instantly, e.g. before teleporting the car to the grid.</summary>
        public void ResetFX()
        {
            foreach (var tr in new[] { skidL, skidR, flame })
                if (tr != null) Destroy(tr.gameObject);
            skidL = skidR = flame = null;
        }
    }
}
