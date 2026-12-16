# Dusk Drift (working title)

A top-down 2D arcade racer with a cozy-indie look: chunky pixel cars, a dusk-purple world, candy-striped curbs and pastel trees. The prototype runs with **zero imported art**. Everything is generated from code, so you can play it in two minutes and then replace pieces as you go.

## The hook

**Drift to charge, boost to win.** Holding drift makes the car slide and fills the boost meter. Spend the boost on straights for a big burst of speed. You start at the back of the grid against four AI rivals, so every race is about overtaking.

## What's in the prototype

- Arcade car handling with grip, drift, braking, reversing and a slow off-road band
- Drift-charged boost with flame trail; skid marks that stay on the road and fade
- Spline-built circuit: road mesh, curbs, lane dashes, checkered start line, walls, scattered trees
- 4 AI racers (corner braking, boosting on straights, unsticking themselves, mild catch-up)
- 3-lap race with countdown, live positions, lap and best-lap times (best lap is saved)
- Wrong-way warning, minimap, results screen, pause, instant restart
- After you finish, autopilot drives your cool-down lap
- Camera look-ahead, speed zoom and impact shake

## Controls

| Action  | Keyboard        | Gamepad          |
|---------|-----------------|------------------|
| Gas / brake / reverse | W S or ↑ ↓ | RT / LT |
| Steer   | A D or ← →      | Left stick       |
| Drift   | Space           | B or RB          |
| Boost   | Left Shift      | A                |
| Restart | R               | Select / View    |
| Pause   | Esc             | Start / Menu     |

## Setup (about 2 minutes)

1. In Unity Hub, create a new project with **Unity 6 (6000.x)** using the **Universal 2D** template. Unity 2022.3 LTS also works.
2. Copy the `Assets/Scripts` folder from here into your project's `Assets` folder.
3. Create a new empty scene (File > New Scene > Empty or Basic 2D), add an empty GameObject and name it `Game`.
4. Add the **GameBootstrap** component to it.
5. Press **Play**.

That's it. No prefabs, sprites, Canvas or Input Actions asset needed. Input works with both the new Input System (Unity 6 default) and the old Input Manager.

## Making it yours

- **Colours**: every colour is in the `Palette` section of GameBootstrap in the inspector. A different palette is an instant new theme (try pastel daytime or neon night).
- **Race settings**: AI count, laps, AI skill range and your name are on GameBootstrap.
- **Your own track**: add an empty GameObject with **TrackBuilder** to the scene. Edit its Control Points (they draw as cyan gizmos when selected) and press Play. Keep corners gentle: a corner tighter than the road half-width plus the off-road width will make the inner wall fold over itself.
- **Car feel**: select a car in Play mode and tune CarController (grip, drift grip, turn speed, boost). Copy good values back into the script defaults.

## Before you make a build

The track and sprites use an unlit shader found by name at runtime. In a standalone build Unity may strip it. Add `Universal Render Pipeline/2D/Sprite-Unlit-Default` (or `Sprites/Default` on the Built-in pipeline) to **Project Settings > Graphics > Always Included Shaders**.

## Suggested next steps

1. **Art pass**: real pixel-art car sprites and a tileset, a pixel font for the HUD
2. **Juice**: URP Volume with Bloom and Vignette, dust particles off-road, speed lines while boosting
3. **Audio**: engine pitch tied to speed, drift screech, boost whoosh, a lo-fi or chiptune soundtrack
4. **Menus**: title screen, track select, car colour picker
5. **More tracks** saved as ScriptableObjects, plus a time-trial mode with a ghost replay
6. **Items or hazards** that suit the theme (oil puddles, ramps, shortcuts)

## Script map

| Script | Job |
|---|---|
| `Core/GameBootstrap` | Builds the whole game at Play |
| `Core/RaceManager` | Countdown, clock, laps, standings, finish, pause, restart |
| `Core/CameraFollow` | Smooth follow, speed zoom, shake |
| `Core/GameInput` | Keyboard and gamepad reading |
| `Core/ThemePalette` | All colours |
| `Core/SpriteFactory` | Procedural pixel sprites and the unlit material |
| `Core/Rb2DCompat` | Unity 6 / 2022 physics API differences |
| `Car/CarController` | Car physics, drift, boost |
| `Car/AIDriver` | AI rivals and the player's autopilot |
| `Car/RacerProgress` | Track position and lap counting |
| `Car/CarFX` | Skid marks and boost flame |
| `Car/PlayerCarInput`, `Car/CarInputSource` | Input abstraction |
| `Track/TrackBuilder` | Generates the circuit |
| `Track/TrackPath` | Centre-line data and queries |
| `UI/RaceHUD` | HUD, minimap, results |
