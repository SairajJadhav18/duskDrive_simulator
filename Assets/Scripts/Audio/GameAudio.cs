using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace DuskDrift
{
    public enum Sfx { Click, Buy, Deny, Coin, Item, Shield, Turbo, Thud, Lap, Win, Finish, BeepLow, BeepGo }
    public enum MusicId { None, Menu, Beach, Dunes, Castle }

    /// <summary>
    /// All the sound in the game, synthesised in code (see Synth): engine revs for you and nearby rivals, tyre squeal,
    /// gravel, boost whoosh, start-light beeps, pickups, crashes, a lap chime, a finish jingle and a music loop for the
    /// menus and for each level. It watches the race each frame instead of needing hooks scattered through the game.
    /// Volumes come from GameSettings (music and effects). M mutes everything.
    /// </summary>
    public class GameAudio : MonoBehaviour
    {
        public static GameAudio Instance { get; private set; }

        /// <summary>Set while paused: the engine and tyre loops go quiet and the music dips.</summary>
        public bool Paused;

        const float MusicLevel = 0.6f;
        const float SfxLevel = 0.8f;
        const int RivalVoices = 5;

        readonly Dictionary<Sfx, AudioClip> sfx = new Dictionary<Sfx, AudioClip>();
        readonly Dictionary<MusicId, AudioClip> music = new Dictionary<MusicId, AudioClip>();
        readonly Dictionary<MusicId, float[]> musicData = new Dictionary<MusicId, float[]>();   // made on a worker thread
        AudioClip engineClip, squealClip, gravelClip, whooshClip;

        AudioSource musicSrc, oneShot, engine, squeal, gravel, whoosh;
        readonly List<AudioSource> rivals = new List<AudioSource>();
        MusicId musicWanted = MusicId.None, musicPlaying = MusicId.None;
        float musicFade;
        bool muted;

        // race watching
        RaceWorld world;
        Racer player;
        int lastLights, lastCoins, lastLaps;
        bool lastShield, lastFinished, lastRacing, lastSpin, lastBoostItem;
        PowerUp lastHeld;
        float coinCombo, coinPitch = 1f, turboWas;
        float squealVol, gravelVol, whooshVol, engineVol;

        // ---------------------------------------------------------------- setup

        public static GameAudio Create()
        {
            var go = new GameObject("Game Audio");
            return go.AddComponent<GameAudio>();
        }

        AudioSource Source(string name, AudioClip clip, bool loop)
        {
            var s = new GameObject(name).AddComponent<AudioSource>();
            s.transform.SetParent(transform, false);
            s.playOnAwake = false; s.loop = loop; s.spatialBlend = 0f; s.clip = clip; s.volume = 0f;
            return s;
        }

        void Awake()
        {
            Instance = this;
            if (FindFirstObjectByType<AudioListener>() == null)
            {
                var cam = Camera.main;
                if (cam != null) cam.gameObject.AddComponent<AudioListener>(); else gameObject.AddComponent<AudioListener>();
            }

            engineClip = Synth.ToClip("engine", Synth.EngineLoop(), true, 0.8f);
            squealClip = Synth.ToClip("squeal", Synth.SquealLoop(), true, 0.7f);
            gravelClip = Synth.ToClip("gravel", Synth.GravelLoop(), true, 0.8f);
            whooshClip = Synth.ToClip("whoosh", Synth.WhooshLoop(), true, 0.8f);

            musicSrc = Source("Music", null, true);
            oneShot = Source("One Shots", null, false);
            engine = Source("Engine", engineClip, true);
            squeal = Source("Squeal", squealClip, true);
            gravel = Source("Gravel", gravelClip, true);
            whoosh = Source("Whoosh", whooshClip, true);
            for (int i = 0; i < RivalVoices; i++) rivals.Add(Source("Rival " + i, engineClip, true));

            StartCoroutine(Pregenerate());
        }

        void OnDestroy() { if (Instance == this) Instance = null; Unbind(); }

        /// <summary>Builds the music and effects over the first few frames so start-up stays smooth.</summary>
        IEnumerator Pregenerate()
        {
            // The tunes are long (about 40 seconds each), so the maths runs on a worker thread; only the clip creation happens here.
            var ids = new[] { MusicId.Menu, MusicId.Beach, MusicId.Dunes, MusicId.Castle };
            var styles = new[] { Synth.MenuStyle, Synth.BeachStyle, Synth.DunesStyle, Synth.CastleStyle };
            for (int i = 0; i < ids.Length; i++)
            {
                int k = i;
                System.Threading.ThreadPool.QueueUserWorkItem(_ =>
                {
                    var d = Synth.Music(styles[k]);
                    lock (musicData) { musicData[ids[k]] = d; }
                });
            }
            foreach (Sfx s in System.Enum.GetValues(typeof(Sfx))) { GetSfx(s); yield return null; }
        }

        AudioClip GetMusic(MusicId id)
        {
            if (id == MusicId.None) return null;
            if (music.TryGetValue(id, out var c)) return c;
            float[] data;
            lock (musicData) { if (!musicData.TryGetValue(id, out data)) return null; }     // still being made
            c = Synth.ToClip("music " + id, data, true, 0.9f);
            music[id] = c;
            return c;
        }

        AudioClip GetSfx(Sfx id)
        {
            if (sfx.TryGetValue(id, out var c)) return c;
            switch (id)
            {
                case Sfx.Click: c = Synth.ToClip("click", Synth.Beep(1250f, 0.05f)); break;
                case Sfx.Buy: c = Synth.ToClip("buy", Synth.Notes(new float[] { 76, 83, 88, 95 }, 0.07f, 0.12f, 0.25f)); break;
                case Sfx.Deny: c = Synth.ToClip("deny", Synth.Deny()); break;
                case Sfx.Coin: c = Synth.ToClip("coin", Synth.Notes(new float[] { 83, 90 }, 0.055f, 0.1f, 0.18f)); break;
                case Sfx.Item: c = Synth.ToClip("item", Synth.Notes(new float[] { 72, 76, 79, 84 }, 0.05f, 0.09f, 0.16f)); break;
                case Sfx.Shield: c = Synth.ToClip("shield", Synth.Sweep(260f, 1100f, 0.5f, 0.1f, 0.02f)); break;
                case Sfx.Turbo: c = Synth.ToClip("turbo", Synth.Sweep(120f, 700f, 0.7f, 0.5f)); break;
                case Sfx.Thud: c = Synth.ToClip("thud", Synth.Thud()); break;
                case Sfx.Lap: c = Synth.ToClip("lap", Synth.Notes(new float[] { 72, 79, 84 }, 0.1f, 0.14f, 0.3f)); break;
                case Sfx.Win: c = Synth.ToClip("win", Synth.Notes(new float[] { 72, 76, 79, 84, 79, 84, 88, 91 }, 0.13f, 0.2f, 0.5f)); break;
                case Sfx.Finish: c = Synth.ToClip("finish", Synth.Notes(new float[] { 67, 64, 60 }, 0.18f, 0.25f, 0.4f)); break;
                case Sfx.BeepLow: c = Synth.ToClip("beep low", Synth.Beep(440f, 0.28f)); break;
                default: c = Synth.ToClip("beep go", Synth.Beep(880f, 0.7f)); break;
            }
            sfx[id] = c;
            return c;
        }

        // ---------------------------------------------------------------- public

        /// <summary>Play a one-shot effect. Safe to call when audio is not set up.</summary>
        public static void Play(Sfx id, float volume = 1f, float pitch = 1f)
        {
            if (Instance != null) Instance.PlayOne(id, volume, pitch);
        }

        public static void PlayMusic(MusicId id)
        {
            if (Instance != null) Instance.musicWanted = id;
        }

        void PlayOne(Sfx id, float volume, float pitch)
        {
            if (muted) return;
            oneShot.pitch = pitch;
            oneShot.PlayOneShot(GetSfx(id), volume * SfxLevel * GameSettings.Sfx);
        }

        /// <summary>Start listening to a race. Call again whenever the race screen comes back.</summary>
        public void Bind(RaceWorld w)
        {
            Unbind();
            world = w;
            player = w.Player;
            if (player != null) player.Impact += OnImpact;
            lastOilHits = player.OilHits; oilT = -1f;
            lastLights = 0; lastCoins = player.Coins; lastLaps = player.LapsDone; lastShield = player.ShieldActive;
            lastFinished = player.Finished; lastRacing = w.CurrentPhase == RaceWorld.Phase.Racing; lastHeld = player.Held;
            turboWas = player.TurboTime; coinCombo = 0f;
        }

        public void Unbind()
        {
            if (player != null) player.Impact -= OnImpact;
            player = null; world = null;
        }

        void OnImpact(float strength)
        {
            if (strength < 0.05f) return;
            PlayOne(Sfx.Thud, Mathf.Lerp(0.35f, 1f, strength), Random.Range(0.9f, 1.1f));
        }

        // ---------------------------------------------------------------- per frame

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (GameInput.MutePressed()) muted = !muted;
            float master = muted ? 0f : 1f;

            UpdateMusic(dt, master);
            UpdateMusicFx(dt, world != null && player != null && !Paused);

            bool live = world != null && player != null && !Paused;
            float sfxVol = SfxLevel * GameSettings.Sfx * master;
            if (world == null || player == null)
            {
                Fade(engine, 0f, dt); Fade(squeal, 0f, dt); Fade(gravel, 0f, dt); Fade(whoosh, 0f, dt);
                foreach (var r in rivals) Fade(r, 0f, dt);
                return;
            }
            if (!live)
            {
                Fade(engine, 0f, dt * 2f); Fade(squeal, 0f, dt * 2f); Fade(gravel, 0f, dt * 2f); Fade(whoosh, 0f, dt * 2f);
                foreach (var r in rivals) Fade(r, 0f, dt * 2f);
                return;
            }

            WatchEvents();
            DriveLoops(dt, sfxVol);
        }

        static void Fade(AudioSource s, float target, float dt)
        {
            s.volume = Mathf.MoveTowards(s.volume, target, dt * 4f);
            if (s.volume <= 0.001f && s.isPlaying && target <= 0f) s.Pause();
        }

        void Drive(AudioSource s, float target, float dt, float rate = 8f)
        {
            if (target > 0.002f && !s.isPlaying) s.Play();
            s.volume = Mathf.MoveTowards(s.volume, target, dt * rate);
            if (s.volume <= 0.001f && target <= 0.001f && s.isPlaying) s.Pause();
        }

        void UpdateMusic(float dt, float master)
        {
            float target = musicWanted == MusicId.None ? 0f : 1f;
            if (musicWanted != musicPlaying)
            {
                musicFade = Mathf.MoveTowards(musicFade, 0f, dt * 2.5f);
                var next = GetMusic(musicWanted);
                if (musicFade <= 0.001f && (next != null || musicWanted == MusicId.None))
                {
                    musicPlaying = musicWanted;
                    musicSrc.clip = next;
                    if (next != null) musicSrc.Play(); else musicSrc.Stop();
                }
            }
            else musicFade = Mathf.MoveTowards(musicFade, target, dt * 1.2f);
            float duck = Paused ? 0.35f : 1f;
            musicSrc.volume = MusicLevel * GameSettings.Music * musicFade * duck * master;
        }

        void WatchEvents()
        {
            var p = player;

            // start lights: a beep for each light, a higher one at lights-out
            int lights = world.LightsLit;
            if (lights > lastLights && world.CurrentPhase == RaceWorld.Phase.Countdown) PlayOne(Sfx.BeepLow, 0.8f, 1f);
            lastLights = lights;
            bool racing = world.CurrentPhase == RaceWorld.Phase.Racing;
            if (racing && !lastRacing) PlayOne(Sfx.BeepGo, 0.9f, 1f);
            lastRacing = racing;

            // coins climb in pitch when you grab them in a row
            if (p.Coins > lastCoins)
            {
                coinCombo = coinCombo > 0f ? Mathf.Min(coinCombo + 1f, 8f) : 0f;
                PlayOne(Sfx.Coin, 0.55f, 1f + coinCombo * 0.06f);
                coinCombo = coinCombo <= 0f ? 0.001f : coinCombo;
                coinTimer = 0.9f;
            }
            else if (coinTimer > 0f) { coinTimer -= Time.unscaledDeltaTime; if (coinTimer <= 0f) coinCombo = 0f; }
            lastCoins = p.Coins;

            if (p.Held != PowerUp.None && lastHeld == PowerUp.None) PlayOne(Sfx.Item, 0.8f, 1f);
            lastHeld = p.Held;

            bool shield = p.ShieldActive;
            if (shield && !lastShield) PlayOne(Sfx.Shield, 0.8f, 1f);
            lastShield = shield;

            if (p.TurboTime > 0f && turboWas <= 0f) PlayOne(Sfx.Turbo, 0.8f, 1f);
            turboWas = p.TurboTime;

            bool spin = p.SpinTime > 0f;
            if (spin && !lastSpin) PlayOne(Sfx.Thud, 0.5f, 0.8f);
            lastSpin = spin;

            if (p.LapsDone > lastLaps && !p.Finished) PlayOne(Sfx.Lap, 0.8f, 1f);
            lastLaps = p.LapsDone;

            if (p.Finished && !lastFinished) PlayOne(p.FinishPlace <= 3 ? Sfx.Win : Sfx.Finish, 1f, 1f);
            lastFinished = p.Finished;
        }

        float coinTimer;

        // ---- music reacting to the race: slow motion in the air, faster in tunnels, a short tape wind-down on oil ----
        AudioLowPassFilter musicLp;
        float musicPitch = 1f, oilT = -1f;
        int lastOilHits;
        const float OilLen = 2.4f;

        /// <summary>The pitch (and so tempo) factor for the music this frame, and how dull to make it.</summary>
        void UpdateMusicFx(float dt, bool live)
        {
            float target = 1f, dull = 1f;
            if (live)
            {
                // big-jump slow motion follows the game's own slow-motion factor, so music and game wind down together
                float slow = Mathf.Clamp01((world.SlowMo - 0.45f) / 0.55f);
                target *= Mathf.Lerp(0.55f, 1f, slow);
                dull = Mathf.Min(dull, Mathf.Lerp(0.12f, 1f, slow));

                // tunnels: up a little (about two semitones) while inside
                int seg = Mathf.FloorToInt(player.Z / RoadTrack.SegLen);
                target *= 1f + 0.12f * world.Track.TunnelLight(world.Track.Wrap(seg));   // eases in with the tunnel light

                // oil: a quick tape wind-down, a beat of dreamy low, then recover
                if (player.OilHits != lastOilHits) { lastOilHits = player.OilHits; oilT = 0f; }
                if (oilT >= 0f)
                {
                    oilT += dt;
                    float u = oilT / OilLen;
                    float dip = u < 0.22f ? Ease01(u / 0.22f) : (u < 0.45f ? 1f : 1f - Ease01((u - 0.45f) / 0.55f));
                    target *= Mathf.Lerp(1f, 0.55f, dip);
                    dull = Mathf.Min(dull, Mathf.Lerp(1f, 0.14f, dip));
                    if (oilT >= OilLen) oilT = -1f;
                }
            }
            else oilT = -1f;
            // the slow-mo factor and the oil dip are already smooth; this only smooths the tunnel step and the pause
            musicPitch = Mathf.MoveTowards(musicPitch, target, dt * 1.5f);
            if (target < musicPitch) musicPitch = Mathf.MoveTowards(musicPitch, target, dt * 4f);
            musicSrc.pitch = musicPitch;
            if (musicLp == null) { musicLp = musicSrc.gameObject.AddComponent<AudioLowPassFilter>(); musicLp.lowpassResonanceQ = 0.8f; }
            musicLp.cutoffFrequency = Mathf.Lerp(1800f, 22000f, dull * dull);
            slowFactor = live ? Mathf.Lerp(0.6f, 1f, Mathf.Clamp01((world.SlowMo - 0.45f) / 0.55f)) : 1f;
        }

        static float Ease01(float u) { u = Mathf.Clamp01(u); return u * u * (3f - 2f * u); }
        float slowFactor = 1f;

        void DriveLoops(float dt, float sfxVol)
        {
            var p = player;
            float speed01 = Mathf.Clamp01(Mathf.Abs(p.Speed) / Mathf.Max(1f, p.Spec.TopSpeed));
            float throttle = Mathf.Clamp01(p.LastInput.Throttle);

            // engine: pitch follows the rev dial, louder under power
            engine.pitch = Mathf.Lerp(0.95f, 3.1f, p.Engine.Rpm01) * slowFactor;
            float eng = Mathf.Lerp(0.30f, 0.62f, throttle) * (p.Finished ? 0.5f : 1f);
            Drive(engine, eng * sfxVol, dt);

            // tyres: a squeal while drifting or spinning, a hint of it through hard bends
            float sq = (p.Drifting || p.SpinTime > 0f) && speed01 > 0.15f ? 0.5f + 0.2f * Mathf.Sin(Time.unscaledTime * 9f) : 0f;
            float bend = Mathf.Abs(p.SteerSmoothed) * Mathf.Clamp01((speed01 - 0.75f) * 4f) * 0.12f;
            squeal.pitch = 0.85f + 0.4f * Mathf.Clamp01(p.DriftTime / 2f) + 0.1f * speed01;
            Drive(squeal, Mathf.Max(sq, bend) * sfxVol, dt, 6f);

            // gravel and rumble strips
            float gr = p.OffRoad ? Mathf.Clamp01(speed01 * 1.4f) * 0.55f : 0f;
            gravel.pitch = 0.7f + 0.6f * speed01;
            Drive(gravel, gr * sfxVol, dt, 5f);

            // boost rush
            whoosh.pitch = 0.9f + 0.3f * speed01;
            Drive(whoosh, p.IsBoosting ? 0.5f * sfxVol : 0f, dt, 5f);

            // rivals: only the cars close enough to hear, panned by where they are beside you
            int slot = 0;
            foreach (var r in world.Racers)
            {
                if (r == p || slot >= rivals.Count) continue;
                var s = rivals[slot++];
                float dz = Mathf.Abs(world.Track.DeltaZ(p.Z, r.Z));
                float near = Mathf.Clamp01(1f - dz / 5000f);
                float v = near * near * 0.28f * (r.InputEnabled || world.CurrentPhase == RaceWorld.Phase.Countdown ? 1f : 0.4f);
                s.pitch = Mathf.Lerp(0.95f, 3.1f, r.Engine.Rpm01) * Mathf.Lerp(0.97f, 1.03f, slot / (float)rivals.Count);
                s.panStereo = Mathf.Clamp((r.X - p.X) * 0.7f, -0.8f, 0.8f);
                Drive(s, v * sfxVol, dt);
            }
            for (; slot < rivals.Count; slot++) Fade(rivals[slot], 0f, dt);
        }
    }
}
