using UnityEngine;

namespace DuskDrift
{
    public enum PickupKind { Coin, ItemBox, ShieldOrb, Oil }

    /// <summary>
    /// Anything you drive into: coins, item boxes (random power-up for E), shield orbs (a charge for Q)
    /// and oil slicks (spin out unless shielded). Collectibles come back after a few seconds.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class Pickup : MonoBehaviour
    {
        public PickupKind kind;
        public float respawnTime = 8f;

        SpriteRenderer sr;
        Collider2D col;
        float hiddenUntil = -1f;
        bool hidden;
        float phase;
        Vector3 baseScale;
        CarController owner;     // the car that dropped an oil slick is immune to it for a moment
        float ownerImmuneUntil;
        float expireAt = -1f;
        bool temporary;

        void Awake()
        {
            sr = GetComponent<SpriteRenderer>();
            col = GetComponent<Collider2D>();
            baseScale = transform.localScale;
            phase = Random.value * 6.28f;
        }

        void Update()
        {
            if (hidden)
            {
                if (Time.time >= hiddenUntil) Show();
                return;
            }
            if (temporary && Time.time > expireAt) { Destroy(gameObject); return; }

            float t = Time.time * 3f + phase;
            switch (kind)
            {
                case PickupKind.Coin:
                    transform.localScale = new Vector3(baseScale.x * Mathf.Abs(Mathf.Cos(t)) * 0.8f + baseScale.x * 0.2f, baseScale.y, 1f);
                    break;
                case PickupKind.ItemBox:
                    transform.rotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 0.6f) * 12f);
                    transform.localScale = baseScale * (1f + 0.08f * Mathf.Sin(t * 1.6f));
                    break;
                case PickupKind.ShieldOrb:
                    transform.localScale = baseScale * (1f + 0.1f * Mathf.Sin(t * 1.4f));
                    break;
            }
        }

        void Show()
        {
            hidden = false;
            sr.enabled = true;
            col.enabled = true;
        }

        void Hide()
        {
            hidden = true;
            hiddenUntil = Time.time + respawnTime;
            sr.enabled = false;
            col.enabled = false;
        }

        /// <summary>Back to the start-of-race state: collectibles return, dropped oil disappears.</summary>
        public void ResetPickup()
        {
            if (temporary) { Destroy(gameObject); return; }
            Show();
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (hidden) return;
            var car = other.attachedRigidbody != null ? other.attachedRigidbody.GetComponent<CarController>() : other.GetComponent<CarController>();
            if (car == null) return;
            var racer = car.GetComponent<RacerProgress>();
            bool isPlayer = racer != null && racer.IsPlayer;

            switch (kind)
            {
                case PickupKind.Coin:
                    if (!isPlayer) return;
                    car.Coins++;
                    Hide();
                    break;
                case PickupKind.ItemBox:
                    if (car.Held != PowerUp.None) return;
                    float r = Random.value;
                    car.Held = r < 0.45f ? PowerUp.Turbo : (r < 0.75f ? PowerUp.Refill : PowerUp.OilDrop);
                    Hide();
                    break;
                case PickupKind.ShieldOrb:
                    if (!isPlayer || car.ShieldCharges >= car.maxShieldCharges) return;
                    car.ShieldCharges++;
                    Hide();
                    break;
                case PickupKind.Oil:
                    if (car == owner && Time.time < ownerImmuneUntil) return;
                    car.SpinOut();
                    break;
            }
        }

        // ---------------- factories ----------------

        public static Pickup Create(PickupKind kind, Sprite sprite, Vector2 pos, float scale, Transform parent, float colliderRadius)
        {
            var go = new GameObject(kind.ToString());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = Vector3.one * scale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sharedMaterial = SpriteFactory.UnlitMaterial;
            sr.sortingOrder = kind == PickupKind.Oil ? 6 : 7;
            var cc = go.AddComponent<CircleCollider2D>();
            cc.isTrigger = true;
            cc.radius = colliderRadius;
            var p = go.AddComponent<Pickup>();
            p.kind = kind;
            return p;
        }

        static Sprite oilSprite;

        public static void DropOil(CarController dropper, Vector2 pos)
        {
            if (oilSprite == null) oilSprite = PickupSprites.Oil(new System.Random(11));
            var p = Create(PickupKind.Oil, oilSprite, pos, 0.7f, null, 2.2f);
            p.owner = dropper;
            p.ownerImmuneUntil = Time.time + 1.5f;
            p.temporary = true;
            p.expireAt = Time.time + 20f;
            p.transform.rotation = Quaternion.Euler(0, 0, Random.value * 360f);
        }
    }
}
