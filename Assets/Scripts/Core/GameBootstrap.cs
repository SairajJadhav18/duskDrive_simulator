using UnityEngine;

namespace DuskDrift
{
    /// <summary>
    /// Drop this on an empty GameObject in an empty scene and press Play.
    /// It builds the camera, track, cars, AI, race logic and HUD entirely from code.
    /// If the scene already has a TrackBuilder, that one is used, so you can design your own circuit.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class GameBootstrap : MonoBehaviour
    {
        public ThemePalette palette = new ThemePalette();
        [Range(0, 7)] public int aiRacers = 4;
        [Range(1, 10)] public int laps = 3;
        [Tooltip("Lowest and highest AI skill. 1 = drives at the car's full top speed.")]
        public Vector2 aiSkillRange = new Vector2(0.84f, 0.97f);
        public int decorSeed = 7;
        public string playerName = "You";

        static readonly string[] AINames = { "Mochi", "Static", "Juniper", "Pixel", "Nova", "Biscuit", "Moth" };

        void Awake()
        {
            // Camera
            var cam = Camera.main;
            if (cam == null)
            {
                var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
                cam = camGo.AddComponent<Camera>();
            }
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = palette.ground;

            // Track
            var builder = FindFirstObjectByType<TrackBuilder>();
            if (builder == null) builder = new GameObject("Track").AddComponent<TrackBuilder>();
            var track = builder.Build(palette, decorSeed);

            // Race
            var race = new GameObject("RaceManager").AddComponent<RaceManager>();
            race.totalLaps = laps;

            var carMaterial = new PhysicsMaterial2D("Car") { friction = 0.1f, bounciness = 0.25f };
            int total = aiRacers + 1;
            RacerProgress player = null;
            for (int i = 0; i < total; i++)
            {
                bool isPlayer = i == total - 1;   // player starts at the back: more overtakes, more fun
                string name = isPlayer ? playerName : AINames[i % AINames.Length];
                Color col = isPlayer ? palette.cars[0] : palette.cars[1 + i % (palette.cars.Length - 1)];
                float skill = aiRacers <= 1 ? aiSkillRange.y : Mathf.Lerp(aiSkillRange.y, aiSkillRange.x, i / (float)(aiRacers - 1));
                var r = CreateCar(name, col, isPlayer, skill, i, track, carMaterial);
                race.Register(r);
                if (isPlayer) player = r;
            }

            // Camera follow
            var follow = cam.GetComponent<CameraFollow>();
            if (follow == null) follow = cam.gameObject.AddComponent<CameraFollow>();
            follow.target = player.transform;
            follow.targetBody = player.GetComponent<Rigidbody2D>();
            follow.Snap();
            player.car.Impact += speed => { if (speed > 3f) follow.Shake(Mathf.Clamp01(speed / 15f)); };

            // HUD
            var hud = new GameObject("HUD").AddComponent<RaceHUD>();
            hud.race = race;
            hud.track = track;
            hud.palette = palette;

            race.StartRace();
        }

        RacerProgress CreateCar(string name, Color color, bool isPlayer, float skill, int slot, TrackPath track, PhysicsMaterial2D mat)
        {
            var go = new GameObject(name);
            var sprite = SpriteFactory.Car(color, isPlayer ? Color.white : palette.curbB);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sharedMaterial = SpriteFactory.UnlitMaterial;   // no 2D light needed
            sr.sortingOrder = 10;

            var shadow = new GameObject("Shadow").AddComponent<SpriteRenderer>();
            shadow.sprite = sprite;
            shadow.sharedMaterial = SpriteFactory.UnlitMaterial;
            shadow.color = new Color(0f, 0f, 0f, 0.35f);
            shadow.sortingOrder = 8;
            shadow.transform.SetParent(go.transform, false);
            shadow.transform.localPosition = new Vector3(0.12f, -0.12f, 0f);

            var rb = go.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.mass = 1f;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.SetAngularDamping(6f);

            var col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(0.85f, 1.55f);
            col.sharedMaterial = mat;

            var car = go.AddComponent<CarController>();
            var progress = go.AddComponent<RacerProgress>();
            progress.DisplayName = name;
            progress.Color = color;
            progress.IsPlayer = isPlayer;
            progress.track = track;
            progress.car = car;

            var ai = go.AddComponent<AIDriver>();
            ai.Setup(track, progress, car, skill);
            progress.autopilot = ai;
            if (isPlayer)
            {
                ai.rubberBand = false;
                progress.humanInput = go.AddComponent<PlayerCarInput>();
                car.input = progress.humanInput;
            }
            else
            {
                car.input = ai;
            }

            go.AddComponent<CarFX>().Init(car, palette);

            track.GridSlot(slot, out Vector2 pos, out float angle);
            progress.SetSpawn(pos, angle);
            return progress;
        }
    }
}
