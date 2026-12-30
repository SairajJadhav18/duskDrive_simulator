# Dusk Drift (working title)

A behind-the-car arcade racer with a retro pseudo-3D road (the classic arcade "road projection" trick) and chunky pixel art. Almost everything is generated from code: the road, the scenery, the garage and the HUD. The cars are low-poly 3D models pre-rendered into pixel-art rotation sprites (see Credits). Open an empty scene, add one component, press Play.

## The hook

**Drift to charge, boost to win.** Drifting fills the boost tank; spend it on straights. You start at the back of a six-car grid on a five-lane road full of slow traffic, potholes and road works, so every race is about threading through gaps and overtaking.

## What's in it

- **Menus**: animated synth-sunset title screen (Play, Settings, Quit), a pause menu (Resume, Restart, Settings, Garage, Main menu) and a settings screen with master, music and effects volume, mouse steering on/off, mouse sensitivity and a controls cheat sheet. Settings are saved. Audio code reads `GameSettings.Music` and `GameSettings.Sfx`.
- **Mode and track screens**: PLAY opens a mode screen (LEVEL SELECT or TIME TRIAL), then three track cards with a picture, map, description and difficulty, then the garage.
- **Garage**: pick a racecar, dune buggy or monster truck on a lit turntable, with three models per class. The car spins a full 360° when you change it, and you can drag it round with the mouse. Stats sheet on the right (speed, braking, traction, power, weight), car cards along the bottom, track picker under the name.
- **Three tracks**: Sunset Beach, Golden Dunes and Endless Castle (an original lantern-lit castle at night), each with its own sky, sun or moon, scrolling horizon layers, roadside scenery, hills and bends.
- **Tunnels**: Golden Dunes has two rock tunnels and Endless Castle a gatehouse tunnel. Inside, the road is lit by ceiling lamps and wall strips, with a stepped stone portal at the mouth.
- **Endless Castle is a point-to-point run**, not a loop: one long trip from the start line to a finish line (the HUD shows how far along you are instead of laps), with a **big jump** just before the finish. Hit the ramp fast and your car flies about a second and a half; traffic and hazards are cleared away so you can land clean, and you score BIG AIR style points.
- **Garage polish**: a workbench with a pegboard of tools stands beside the tyre stacks, and the camera pushes in and eases back out each time you change vehicle.
- **Five-lane road** with bend warning signs, a start gantry, barriers and fog.
- **Obstacles**: slow minivans and box trucks that change lanes, potholes that jolt you (the buggy and truck shrug them off better), and road-works zones that close one or two lanes with signs, barriers and cones.
- **Swinging hazards**: Endless Castle has striped gantries across the road with **wrecking balls** that swing side to side (their shadow sweeps the road as a warning; a hit spins you and halves your speed, a shield bounces it off). Sunset Beach has **bomber planes** that fly across the road as you approach: each bomb shows a blinking red target, then bursts (spin) and leaves a smouldering crater (slows you). Dunes stay clear. Tuning lives in `Race/SwingHazards.cs`.
- **Pickups**: coin lines (feed the boost tank), item boxes (Turbo, Overcharge, Oil Drop; cars further back get better items), shield orbs.
- **Shield (Q)**: four seconds of protection; ram traffic and barriers out of the way. Recharges slowly or from orbs.
- **Five AI rivals** that brake for bends, pick the clearest lane, dodge road works, grab items and use them, with a gentle catch-up.
- **Lights-out start** with a random hold, 3 laps, live positions, lap and best-lap times (saved per track and car), results screen, pause, instant restart, autopilot cool-down lap.
- **HUD** laid out like a rally game: position and lap top-left, times top-right, style points top-centre (drifts, near misses, overtakes, smashes), round minimap bottom-left, neon rev dial with gear and km/h bottom-right, rival name tags.

- **Time trial and ghost car**: "TIME TRIAL" on the title screen picks a car and track as usual, then gives you a clean solo run (no rivals or traffic, no random item boxes; coins stay to fuel the boost). Your best run is recorded and replays as a translucent blue ghost on the next try, with a live gap (green = ahead, red = behind) and the record under the race timer. A new best saves automatically (one file per track, car and lap count in `Application.persistentDataPath`, named `DuskDrift_Ghost_*.bin`). The finish screen shows your time, lap splits and retry / garage / menu. Time trials pay no coins and never touch the normal race records.

- **Sound, all made in code** (no audio files, nothing to license): engine pitch follows the rev dial for you and nearby rivals, tyre squeal, gravel, boost whoosh, start-light beeps, coin and item pickups, crashes, lap chime, finish jingle, and a music loop for the menus and each track. M mutes.
- **Progression**: races pay coins (place, coins grabbed, style, new stars). Spend them in the garage on the dune buggy and truck, extra models, and three-level engine, brake and tyre upgrades. Every track has three stars (podium, win, win with 1200 style points; each new star pays 100). Three daily challenges (easy, medium, hard) are the same all day and reset at midnight. Milestones (first win, near-miss counts) pay bonuses. The garage and results screen always show the cheapest thing still locked and how close you are.

## Controls

| Action | Keyboard / mouse | Gamepad |
|---|---|---|
| Gas / brake / reverse | W S or ↑ ↓, or hold left / right mouse button | RT / LT |
| Steer | A D or ← →, or point the mouse left or right of centre while holding a button | Left stick |
| Drift | Space | B or RB |
| Boost | Left Shift | A |
| Shield | Q | LB |
| Use item | E | X |
| Restart | R | Select / View |
| Pause | Esc | Start / Menu |
| Garage | G | Y |
| Change track | 1 2 3 or Tab | D-pad |
| Mute | M | |

Garage: A/D or click a card to change car, Q/E or the arrows under the car to change model, W/S to change track, drag the car to turn it, Enter to race, Esc to go back.

## Setup (about 2 minutes)

1. In Unity Hub, create a new project with **Unity 6 (6000.x)** using the **Universal 2D** template. Unity 2022.3 LTS also works.
2. Copy the `Assets/Scripts` and `Assets/Resources` folders from here into your project's `Assets` folder (Resources holds the car sprites).
3. Create a new empty scene, add an empty GameObject and name it `Game`.
4. Add the **GameBootstrap** component to it.
5. Press **Play**.

No prefabs, sprites, Canvas or Input Actions asset needed. Input works with both the new Input System (Unity 6 default) and the old Input Manager.

## Before you make a build

The road and sprites use an unlit shader found by name at runtime. In a standalone build Unity may strip it. Add `Universal Render Pipeline/2D/Sprite-Unlit-Default` (or `Sprites/Default` on the Built-in pipeline) to **Project Settings > Graphics > Always Included Shaders**.

## Tuning

- **Race**: number of rivals, laps, AI skill range and your name are on GameBootstrap.
- **Cars**: `Core/CarSpec` holds each car's numbers; the garage stat bars are worked out from them, so the sheet never lies.
- **Tracks**: `Levels/LevelTheme` holds each level's colours, sky, horizon layers, layout (top-down control points that also drive the minimap), hills and scenery rules.
- **Obstacles**: `Race/RaceWorld.BuildCourse` places road works, coins, item boxes, shield orbs and traffic.
- **Bend physics**: `RaceWorld.Centrifugal` sets how hard bends throw you outwards.
- **Tunnels and the jump**: `LevelTheme.tunnels` (segment ranges), `pointToPoint` and `finaleJump`; the ramp height is in `LevelKit.BuildTrack`, gravity and the launch cap in `Racer.Gravity` / `Racer.MaxLaunch`.

## How it works

The race is plain C# (`Race/*`, `Chase/RoadTrack`, `Chase/RoadView`, `Chase/RaceFrame`): no physics engine, cars live on the road as distance, lane position and speed. Each frame `RaceFrame` projects the road segments, then paints barriers, scenery, hazards, pickups, traffic, cars and effects far to near into one quad list; `RaceRenderer` uploads it as a single mesh using one sprite atlas. Because the core is plain C#, it can be run and rendered outside Unity for testing.

## Script map

| Script | Job |
|---|---|
| `Core/GameBootstrap` | Garage, race setup, restart, track switch, pause, best laps |
| `Core/GameInput` | Keyboard, mouse and gamepad reading |
| `Core/CarSpec` | Car numbers and garage stats (`Upgraded` applies the player's tune-ups) |
| `Core/Progress` | Coins, unlocks, upgrades, stars, daily challenges, milestones and race payouts (all in PlayerPrefs) |
| `Audio/Synth`, `Audio/GameAudio` | Builds every sound and music loop from maths, and plays them by watching the race |
| `Race/RaceWorld` | Lights-out start, laps, standings, traffic, hazards, pickups, collisions, effects, style points |
| `Race/Racer` | One car's driving model (steering against bends, drift, boost, shield, items) |
| `Race/AIDriver`, `Race/PlayerDriver` | Who drives a car |
| `Chase/RoadTrack` | The circuit: segments, bends, hills, lanes, scenery |
| `Chase/RoadView` | Road projection and placing sprites on it |
| `Chase/RaceFrame` | Builds each frame as quads |
| `Chase/RaceRenderer` | Sky, sun, horizon layers, road mesh, camera shake |
| `Chase/SpriteAtlas` | Packs all pixel art into one texture |
| `Garage/GarageScreen`, `Garage/GarageArt` | Car select and the garage backdrop |
| `Art/CarArt`, `Art/CarArtCatalog` | Baked car sprites: loading, frame lookup, the model list (the catalog is generated) |
| `Levels/LevelTheme` | The three tracks |
| `Art/*` | Pixel-art generators: billboards, horizon layers, voxel cars, pickups and hazards |
| `UI/RaceHUD` | The race HUD, results and the reward card (`RaceHUD.Reward`) |

## Car sprites

The cars live in `Assets/Resources/Cars` as PNG sheets with a `.bytes` extension, so the game can read their pixels at runtime. Race sheets hold 12 angles (straight, steering, drifting and spin-outs); garage sheets hold 72 angles, one every 5°, for the turntable. To re-bake them, see `Tools/CarBaker/bake.py` (three.js in headless Chromium, then a Python pixel-art pass).

## Credits

- Cars: [Rally Cars Low Poly 3D Models](https://github.com/kayquer/rally-cars-low-poly-3d-models) by Kayque Rotondo, CC0 1.0 (public domain).
- Intro hero: [Pixel Character Base Animations](https://retraissance.itch.io/pixel-character-base-animations-64x64) by Retraissance, CC0.
- Full list with licences and what we changed: [CREDITS.md](CREDITS.md).

## Next steps

1. **Juice**: URP Bloom on the castle lanterns, speed lines while boosting
2. **Title screen** and a time-trial mode with a ghost
