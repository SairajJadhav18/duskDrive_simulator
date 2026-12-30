using UnityEngine;

namespace DuskDrift
{
    /// <summary>
    /// Drop this on an empty GameObject in an empty scene and press Play.
    /// It opens the garage; picking a car and track builds the race entirely from code:
    /// road, scenery, traffic, road works, rivals, renderer and HUD.
    /// In a race: R restarts, 1 2 3 switch track, G goes back to the garage, Esc pauses.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class GameBootstrap : MonoBehaviour
    {
        [Range(1, 7)] public int rivals = 5;
        [Range(1, 10)] public int laps = 3;
        [Tooltip("Lowest and highest rival skill. 1 = drives at the car's full top speed.")]
        public Vector2 aiSkillRange = new Vector2(0.88f, 0.97f);
        public int levelSeed = 7;

        static readonly string[] RivalNames = { "MOCHI", "STATIC", "JUNIPER", "PIXEL", "NOVA", "BISCUIT", "MOTH" };

        Camera cam;
        GarageScreen garage;
        MenuScreens menus;
        Cutscene cut;
        GameAudio audio;
        RaceWorld world;
        RaceFrame frame;
        RaceRenderer raceRenderer;
        RaceHUD hud;
        GameObject raceRoot;
        CarModel car = CarModel.Racecar;
        string carArt;
        LevelId level = LevelId.Beach;
        bool inGarage, inTitle, paused;
        bool timeTrial;
        TimeTrialState tt;
        TimeTrialHUD ttHud;
        int shownAt = -1;

        /// <summary>
        /// Keeps the pixel art crisp whatever the project's quality settings say: no MSAA, and if the project uses URP,
        /// render at full resolution (a render scale below 1 upscales the whole frame and blurs it).
        /// </summary>
        static void SharpRendering()
        {
            QualitySettings.antiAliasing = 0;
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.Disable;
            var rp = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline;
            if (rp == null) return;
            var scale = rp.GetType().GetProperty("renderScale");
            if (scale != null && scale.CanWrite)
            {
                float now = (float)scale.GetValue(rp);
                if (now < 0.999f) { scale.SetValue(rp, 1f); Debug.Log($"DuskDrift: URP render scale was {now:0.00}, set to 1 for sharp pixels."); }
            }
        }

        void Awake()
        {
            SharpRendering();
            GameSettings.Apply();
            Application.targetFrameRate = 60;
            cam = Camera.main;
            if (cam == null)
            {
                var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
                cam = camGo.AddComponent<Camera>();
            }
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            audio = GameAudio.Create();

            garage = new GameObject("Garage Screen").AddComponent<GarageScreen>();
            garage.Init(cam);
            cut = new GameObject("Cutscene").AddComponent<Cutscene>();
            garage.Selected = (c, a, l) => { if (cut.Busy) return; timeTrial = garage.TimeTrial; cut.Run(() => { car = c; carArt = a; level = l; BuildRace(); }); };
            garage.Back = () => { if (world != null) ShowRace(); else cut.Run(ShowTrackScreen); };

            menus = new GameObject("Menus").AddComponent<MenuScreens>();
            menus.OnPlay = PlayPressed;
            menus.OnStory = StoryPressed;
            menus.OnModePicked = tt => { timeTrial = tt; menus.ShowTracks(tt, level); };
            menus.OnModesBack = () => cut.Run(ShowTitle);
            menus.OnTrackPicked = l => { level = l; ShowGarage(); };
            menus.OnTracksBack = () => menus.ShowModes();
            menus.OnQuit = QuitGame;

            // The intro plays as soon as the game starts (a press skips it); the main menu appears when it ends
            inTitle = true;
            garage.Hide();      // the garage draws itself whenever it is enabled, so keep it off during the intro
            cam.backgroundColor = ThemePalette.Hex("#1A0B2E");
            cut.Run(() => cut.PlayIntro(ShowTitle));
        }

        // PLAY: opens the mode screen (level select or time trial), then the garage. STORY on the title replays the intro.
        void PlayPressed()
        {
            if (cut.Busy) return;
            cut.Run(() => menus.ShowModes());
        }

        void StoryPressed()
        {
            if (cut.Busy) return;
            cut.Run(() => { menus.HideAll(); cut.PlayIntro(ShowTitle); });
        }

        // The track cards (after the mode screen); the garage's back arrow returns here
        void ShowTrackScreen()
        {
            inTitle = true; inGarage = false; paused = false;
            garage.Hide();
            if (raceRoot != null) raceRoot.SetActive(false);
            cam.backgroundColor = ThemePalette.Hex("#1A0B2E");
            menus.ShowTracks(timeTrial, level);
        }

        void ShowTitle()
        {
            inTitle = true; inGarage = false; paused = false;
            garage.Hide();
            if (raceRoot != null) raceRoot.SetActive(false);
            cam.backgroundColor = ThemePalette.Hex("#1A0B2E");
            menus.ShowTitle();
        }

        void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        void ShowGarage()
        {
            inTitle = false;
            inGarage = true;
            audio.Unbind();
            audio.Paused = false;
            GameAudio.PlayMusic(MusicId.Menu);
            if (raceRoot != null) raceRoot.SetActive(false);
            garage.TimeTrial = timeTrial;
            garage.Show(true, car, level);
        }

        void ShowRace()
        {
            inGarage = false; inTitle = false;
            shownAt = Time.frameCount;      // ignore the key that closed the garage
            garage.Hide();
            if (world != null) { audio.Bind(world); GameAudio.PlayMusic(level == LevelId.Beach ? MusicId.Beach : (level == LevelId.Sand ? MusicId.Dunes : MusicId.Castle)); }
            if (raceRoot != null) raceRoot.SetActive(true);
            if (raceRenderer != null && raceRenderer.Frame != null)
            {
                cam.orthographicSize = raceRenderer.Frame.View.ViewH / 2f;
                cam.backgroundColor = world.Theme.skyHorizon;
            }
        }

        void BuildRace()
        {
            if (raceRoot != null) Destroy(raceRoot);
            paused = false;

            var theme = LevelThemes.Get(level);
            var kit = LevelKit.Build(theme, levelSeed);
            var track = LevelKit.BuildTrack(theme, levelSeed);
            world = new RaceWorld(track, theme, levelSeed + (int)level * 101) { TotalLaps = laps };

            // Rivals line up ahead, the player starts at the back of the grid: more overtakes, more fun
            var colors = theme.palette.cars;
            int rivalCount = timeTrial ? 0 : rivals;
            for (int i = 0; i < rivalCount; i++)
            {
                var model = (CarModel)(i % CarSpec.Count);
                // Rivals drive the other models of their class, so nobody looks like the player
                var pool = CarArtCatalog.ForClass(model);
                string artId = pool[(i / CarSpec.Count + 1) % pool.Length];
                if (artId == carArt) artId = pool[(i / CarSpec.Count + 2) % pool.Length];
                float skill = rivalCount <= 1 ? aiSkillRange.y : Mathf.Lerp(aiSkillRange.y, aiSkillRange.x, i / (float)(rivalCount - 1));
                var ai = new AIDriver(skill, levelSeed * 13 + i);
                var r = new Racer
                {
                    Name = RivalNames[i % RivalNames.Length],
                    Spec = CarSpec.Get(model),
                    ArtId = artId,
                    Color = colors[1 + i % (colors.Length - 1)],
                    Input = ai, Autopilot = ai
                };
                world.AddRacer(r, i);
            }
            var playerSpec = CarSpec.Upgraded(car);
            var player = new Racer
            {
                Name = GameSettings.DriverName, IsPlayer = true, Spec = playerSpec, ArtId = carArt, Color = ThemePalette.Hex("#FFD166"),
                Input = new PlayerDriver(),
                Autopilot = new AIDriver(0.95f, 999) { RubberBand = false }
            };
            world.AddRacer(player, rivalCount);
            player.Impact += strength => world.Shake = Mathf.Max(world.Shake, strength);

            tt = null;
            if (timeTrial)
            {
                // A clean lap: no traffic, no random item boxes or shield orbs (coins stay, they fuel the boost)
                world.Traffic.Clear();
                world.Pickups.RemoveAll(pk => pk.Kind != PickupKind.Coin);
                tt = new TimeTrialState(world, level, car, carArt, playerSpec);
            }

            raceRoot = new GameObject("Race");
            var view = new RoadView(track);
            frame = new RaceFrame(world, kit, view);
            raceRenderer = raceRoot.AddComponent<RaceRenderer>();
            raceRenderer.Init(frame, cam);
            hud = raceRoot.AddComponent<RaceHUD>();
            hud.world = world;
            hud.frame = frame;
            hud.bestLapRecord = PlayerPrefs.GetFloat(BestKey, -1f);
            hud.bestRaceRecord = PlayerPrefs.GetFloat(BestRaceKey, -1f);
            hud.timeTrial = timeTrial;
            hud.OnRestart = Restart;
            hud.OnContinue = timeTrial ? (System.Action)Restart : NextTrack;
            hud.OnGarage = () => { paused = false; ShowGarage(); };
            hud.OnResume = () => paused = false;
            hud.OnSettings = () => { hud.menuOpen = true; menus.OpenSettings(() => hud.menuOpen = false); };
            hud.OnMainMenu = () => { menus.HideAll(); ShowTitle(); };
            raceSaved = false;
            hud.reward = null;
            if (timeTrial)
            {
                ttHud = raceRoot.AddComponent<TimeTrialHUD>();
                ttHud.state = tt;
                ttHud.OnRetry = Restart;
                ttHud.OnGarage = hud.OnGarage;
                ttHud.OnMainMenu = hud.OnMainMenu;
            }

            world.StartRace();
            ShowRace();
        }

        string BestKey => $"DuskDrift.BestLap.{level}.{car}";
        string BestRaceKey => $"DuskDrift.BestRace.{level}.{car}";
        bool raceSaved;

        void Restart()
        {
            paused = false;
            world.SlowMo = 1f;
            world.Player.Input = new PlayerDriver();
            hud.bestRaceRecord = PlayerPrefs.GetFloat(BestRaceKey, -1f);
            raceSaved = false;
            hud.reward = null;
            world.StartRace();
            audio.Bind(world);
        }

        void NextTrack()
        {
            if (cut.Busy) return;
            paused = false;
            bool last = (int)level == LevelThemes.Count - 1, champion = world.Player.Finished && world.Player.FinishPlace == 1;
            // a short story card between levels, then the next race. The castle is the final: win it and he is the champion, otherwise it is raced again.
            cut.Run(() =>
            {
                audio.Unbind();
                if (raceRoot != null) raceRoot.SetActive(false);
                if (last && champion) { cut.PlayEnding(ShowTitle); return; }
                if (last) { cut.PlayRematch(BuildRace); return; }
                level = (LevelId)((int)level + 1);
                cut.PlayCard(level, BuildRace);
            });
        }

        void Update()
        {
            if (inGarage || inTitle || world == null || cut.Active) return;
            if (menus.Active || Time.frameCount - menus.ClosedAt <= 1) { raceRenderer.Paused = paused; hud.paused = paused; return; }
            if (Time.frameCount == shownAt) { world.Step(Time.deltaTime); return; }

            if (GameInput.GaragePressed()) { paused = false; ShowGarage(); return; }
            int hot = GameInput.LevelHotkey();
            if (hot >= 0) { level = (LevelId)hot; BuildRace(); return; }
            int cycle = GameInput.LevelCycle();
            if (cycle != 0) { level = (LevelId)(((int)level + cycle + LevelThemes.Count) % LevelThemes.Count); BuildRace(); return; }
            if (GameInput.RestartPressed()) Restart();
            if (world.Player.Finished && GameInput.ConfirmPressed()) { if (timeTrial) Restart(); else NextTrack(); return; }
            if (GameInput.PausePressed()) paused = !paused;

            // Big jump: the game drops into slow motion while the car is in the air and eases back on landing. Only in the live race:
            // never during the countdown, after the finish, or while paused (a paused game never calls Step at all).
            var pl = world.Player;
            bool slow = pl.Airborne && world.CurrentPhase == RaceWorld.Phase.Racing && !pl.Finished;
            world.SlowMo = Mathf.MoveTowards(world.SlowMo, slow ? 0.45f : 1f, Time.deltaTime * (slow ? 5f : 2.5f));
            if (!paused) world.Step(Time.deltaTime * world.SlowMo);
            raceRenderer.Paused = paused;
            audio.Paused = paused;
            hud.paused = paused;

            // Save the best lap and best race time per track and car
            var p = world.Player;
            if (timeTrial)
            {
                // A time trial pays nothing and keeps its own records (TimeTrialState), so it never touches the race bests
                raceSaved = raceSaved || p.Finished;
                return;
            }
            if (p.Finished && !raceSaved)
            {
                raceSaved = true;
                hud.reward = Progress.Settle(world, level);
                float prev = PlayerPrefs.GetFloat(BestRaceKey, -1f);
                if (prev < 0f || p.FinishTime < prev) { PlayerPrefs.SetFloat(BestRaceKey, p.FinishTime); PlayerPrefs.Save(); }
            }
            if (p.BestLapTime > 0f && (hud.bestLapRecord < 0f || p.BestLapTime < hud.bestLapRecord - 0.001f))
            {
                hud.bestLapRecord = p.BestLapTime;
                PlayerPrefs.SetFloat(BestKey, p.BestLapTime);
                PlayerPrefs.Save();
            }
        }
    }
}
