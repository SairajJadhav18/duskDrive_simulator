using System.Collections.Generic;
using UnityEngine;

namespace DuskDrift
{
    public enum LevelId { Beach = 0, Sand = 1, Castle = 2 }

    public class HorizonLayer
    {
        public HorizonKind kind;
        public float speed;                 // how fast it slides sideways in bends (tile widths per segment of curve)
        public Color a, b, c;
        public float yOffset;               // screen units above the horizon
        public float alpha = 1f;
    }

    public class SceneryRule
    {
        public int sprite;
        public float weight = 1f;
        public float minOffset, maxOffset;  // distance from the road centre, in road half-widths
        public float minScale = 1f, maxScale = 1.3f;
    }

    public enum SunStyle { None, Sunset, HighSun, BloodMoon }

    /// <summary>A stretch of road in whole segments.</summary>
    public struct SegRange
    {
        public int start, length;
        public SegRange(int start, int length) { this.start = start; this.length = length; }
    }

    /// <summary>Everything that makes one level look and drive different.</summary>
    public class LevelTheme
    {
        public LevelId id;
        public string name;
        public ThemePalette palette;        // HUD colours
        public RoadStyle road;
        public Color skyTop, skyMid, skyHorizon;
        public SunStyle sun;
        public Color sunTop, sunBottom, sunGlow;
        public Vector2 sunPos;              // x in screen units, y in units above the horizon
        public float sunRadius;
        public HorizonLayer[] layers;

        public Vector2[] layout;
        public int segments = 2800;
        public float curveStrength = 8f;
        public RoadTrack.Hill[] hills;

        /// <summary>A point-to-point run instead of a loop: one trip from the start line to a finish line at the far end.</summary>
        public bool pointToPoint;
        /// <summary>Tunnels the road runs through (segment ranges, away from the start and finish).</summary>
        public SegRange[] tunnels;
        /// <summary>Big jump just before the finish (point-to-point levels only).</summary>
        public bool finaleJump;

        public SceneryRule[] rules;
        public int signStart = 3;           // sprite index of the left-bend sign (the right-bend sign follows)
    }

    public static class LevelThemes
    {
        public const int Count = 3;
        public static LevelTheme Get(LevelId id)
        {
            switch (id)
            {
                case LevelId.Sand: return Sand();
                case LevelId.Castle: return Castle();
                default: return Beach();
            }
        }

        static Color H(string s) => ThemePalette.Hex(s);

        static SceneryRule Rule(int sprite, float w, float o0, float o1, float s0 = 0.9f, float s1 = 1.3f) =>
            new SceneryRule { sprite = sprite, weight = w, minOffset = o0, maxOffset = o1, minScale = s0, maxScale = s1 };

        static HorizonLayer Layer(HorizonKind k, float speed, string a, string b, string c, float y = 0f, float alpha = 1f) =>
            new HorizonLayer { kind = k, speed = speed, a = H(a), b = H(b), c = H(c), yOffset = y, alpha = alpha };

        // ---------------- Sunset Beach ----------------
        static LevelTheme Beach() => new LevelTheme
        {
            id = LevelId.Beach,
            name = "SUNSET BEACH",
            palette = new ThemePalette
            {
                curbA = H("#FF6B6B"), curbB = H("#FFF6E5"), laneLine = H("#FFF1C1"),
                flame = H("#FFB347"), uiText = H("#FFFDF5"), skid = new Color(0.1f, 0.1f, 0.18f, 0.5f)
            },
            road = new RoadStyle
            {
                grassLight = H("#EBD7A4"), grassDark = H("#E2CC96"),
                roadLight = H("#5E6A82"), roadDark = H("#58637A"),
                rumbleA = H("#FF6B6B"), rumbleB = H("#FFF6E5"), lane = H("#FFF1C1"),
                wallLight = H("#A6AEC6"), wallDark = H("#8890AB"), wallTop = H("#E9ECF6"),
                fog = H("#FFB98A"), fogDensity = 4.5f
            },
            skyTop = H("#241A60"), skyMid = H("#C2477F"), skyHorizon = H("#FFB98A"),
            sun = SunStyle.Sunset, sunTop = H("#FFE08A"), sunBottom = H("#FF4F86"), sunGlow = H("#FF9A7A"),
            sunPos = new Vector2(3.6f, 1.9f), sunRadius = 1.9f,
            layers = new[]
            {
                Layer(HorizonKind.Clouds, 0.00015f, "#FFD2C8", "#D9679C", "#000000"),
                Layer(HorizonKind.SeaBand, 0f, "#2FA8B8", "#8BE8EE", "#FFD08A"),
                Layer(HorizonKind.Islands, 0.0003f, "#6A3A7A", "#8A5A9A", "#000000"),
                Layer(HorizonKind.PalmRow, 0.0007f, "#2B1546", "#000000", "#000000")
            },
            layout = new[]
            {
                new Vector2(0, -20), new Vector2(25, -20), new Vector2(40, -12), new Vector2(42, 5), new Vector2(33, 15),
                new Vector2(21, 8), new Vector2(9, 15), new Vector2(10, 28), new Vector2(-5, 34), new Vector2(-22, 28),
                new Vector2(-30, 12), new Vector2(-26, -6), new Vector2(-15, -18)
            },
            segments = 2800, curveStrength = 8f,
            hills = new[]
            {
                new RoadTrack.Hill { amplitude = 3200, waves = 5, phase = 0.5f },
                new RoadTrack.Hill { amplitude = 900, waves = 11, phase = 2f }
            },
            rules = new[]
            {
                Rule(5, 3f, 1.8f, 4.5f, 0.9f, 1.4f), Rule(6, 3f, 1.8f, 4.5f, 0.9f, 1.4f),
                Rule(7, 1.2f, 1.7f, 3.2f), Rule(8, 1.2f, 1.7f, 3.2f), Rule(9, 0.8f, 1.7f, 6f), Rule(10, 1.2f, 1.6f, 6f)
            },
            signStart = 1
        };

        // ---------------- Golden Dunes ----------------
        static LevelTheme Sand() => new LevelTheme
        {
            id = LevelId.Sand,
            name = "GOLDEN DUNES",
            palette = new ThemePalette
            {
                curbA = H("#E4572E"), curbB = H("#FFF1D6"), laneLine = H("#FFD166"),
                flame = H("#FFD166"), uiText = H("#FFF8E8"), skid = new Color(0.12f, 0.07f, 0.04f, 0.5f)
            },
            road = new RoadStyle
            {
                grassLight = H("#E2B15C"), grassDark = H("#D8A650"),
                roadLight = H("#5E4C48"), roadDark = H("#574541"),
                rumbleA = H("#E4572E"), rumbleB = H("#FFF1D6"), lane = H("#FFD166"),
                wallLight = H("#C98A52"), wallDark = H("#B0733F"), wallTop = H("#F0CE9A"),
                fog = H("#F6D9A6"), fogDensity = 4f,
                tunnelWallA = H("#9C5B34"), tunnelWallB = H("#8A4D2B"), tunnelCeil = H("#6E3B20"), tunnelLamp = H("#FFE2A0"), tunnelFog = H("#1E0F08")
            },
            skyTop = H("#3F8FE2"), skyMid = H("#8EC9F2"), skyHorizon = H("#FBE5B8"),
            sun = SunStyle.HighSun, sunTop = H("#FFFBE0"), sunBottom = H("#FFE9A0"), sunGlow = H("#FFF3C0"),
            sunPos = new Vector2(-3.2f, 3.0f), sunRadius = 0.95f,
            layers = new[]
            {
                Layer(HorizonKind.Clouds, 0.00015f, "#FFFFFF", "#CFE6F7", "#000000", 0.4f),
                Layer(HorizonKind.Mesas, 0.0003f, "#EDAF78", "#C98254", "#F7C99A"),
                Layer(HorizonKind.Mesas, 0.0006f, "#C96B3E", "#8F4126", "#DE8A5A"),
                Layer(HorizonKind.Dunes, 0.001f, "#E8B65A", "#C58A3A", "#000000")
            },
            layout = new[]
            {
                new Vector2(0, -24), new Vector2(30, -24), new Vector2(52, -10), new Vector2(50, 12), new Vector2(34, 20),
                new Vector2(20, 10), new Vector2(14, 28), new Vector2(26, 44), new Vector2(6, 52), new Vector2(-20, 46),
                new Vector2(-34, 28), new Vector2(-28, 6), new Vector2(-40, -8), new Vector2(-26, -22)
            },
            segments = 3200, curveStrength = 8.5f,
            tunnels = new[] { new SegRange(620, 260), new SegRange(2150, 170) },
            hills = new[]
            {
                new RoadTrack.Hill { amplitude = 4200, waves = 6, phase = 1.2f },
                new RoadTrack.Hill { amplitude = 1200, waves = 13, phase = 0.3f }
            },
            rules = new[]
            {
                Rule(5, 2.2f, 1.7f, 6f), Rule(6, 1.6f, 1.7f, 6f),
                Rule(7, 0.9f, 3.5f, 9f, 1.0f, 1.8f), Rule(8, 0.8f, 3.5f, 9f, 1.0f, 1.8f),
                Rule(9, 1.2f, 1.6f, 5f), Rule(10, 1f, 1.6f, 5f)
            },
            signStart = 1
        };

        // ---------------- Endless Castle ----------------
        static LevelTheme Castle() => new LevelTheme
        {
            id = LevelId.Castle,
            name = "ENDLESS CASTLE",
            palette = new ThemePalette
            {
                curbA = H("#C1272D"), curbB = H("#E9D8B4"), laneLine = H("#F2B544"),
                flame = H("#FF9E3D"), uiText = H("#F6E7CB"), skid = new Color(0f, 0f, 0f, 0.6f)
            },
            road = new RoadStyle
            {
                grassLight = H("#2E1018"), grassDark = H("#260C14"),
                roadLight = H("#3E2833"), roadDark = H("#36222C"),
                rumbleA = H("#C1272D"), rumbleB = H("#E9D8B4"), lane = H("#F2B544"),
                wallLight = H("#5E2029"), wallDark = H("#4A1820"), wallTop = H("#A34838"),
                fog = H("#3A0A16"), fogDensity = 5f,
                tunnelWallA = H("#4B2A36"), tunnelWallB = H("#3C202B"), tunnelCeil = H("#2A121C"), tunnelLamp = H("#FFB454"), tunnelFog = H("#0A0206")
            },
            skyTop = H("#05010A"), skyMid = H("#240510"), skyHorizon = H("#5E0E1E"),
            sun = SunStyle.BloodMoon, sunTop = H("#F0505C"), sunBottom = H("#8F1B2C"), sunGlow = H("#E63946"),
            sunPos = new Vector2(-3.0f, 2.8f), sunRadius = 1.45f,
            layers = new[]
            {
                Layer(HorizonKind.Stars, 0.0001f, "#FFE9D0", "#FFB454", "#000000"),
                Layer(HorizonKind.CastleFar, 0.0003f, "#3A0D1A", "#5C1426", "#FFB454"),
                Layer(HorizonKind.CastleNear, 0.0007f, "#14030B", "#240713", "#FF5A36")
            },
            // Not a loop: one long run up through the castle grounds, a tunnel under the keep, and a big jump near the end
            layout = new[]
            {
                new Vector2(0, -60), new Vector2(2, -40), new Vector2(20, -30), new Vector2(34, -12), new Vector2(22, 4),
                new Vector2(2, 6), new Vector2(-18, 16), new Vector2(-30, 34), new Vector2(-14, 50), new Vector2(10, 56),
                new Vector2(32, 66), new Vector2(40, 86), new Vector2(22, 100), new Vector2(0, 104), new Vector2(-14, 118),
                new Vector2(-12, 140)
            },
            pointToPoint = true, finaleJump = true,
            tunnels = new[] { new SegRange(2200, 300) },
            segments = 4800, curveStrength = 9f,
            hills = new[]
            {
                new RoadTrack.Hill { amplitude = 4600, waves = 11, phase = 0.9f },
                new RoadTrack.Hill { amplitude = 1500, waves = 24, phase = 2.4f }
            },
            rules = new[]
            {
                Rule(5, 2.4f, 1.7f, 2.4f, 0.9f, 1.1f), Rule(10, 1.4f, 1.7f, 2.4f, 0.9f, 1.1f),
                Rule(6, 1.2f, 2.2f, 5f), Rule(7, 1.6f, 1.7f, 2.6f), Rule(8, 0.5f, 2.6f, 5f, 1f, 1.4f),
                Rule(9, 0.5f, 3f, 6f)
            },
            signStart = 1
        };
    }

    /// <summary>A billboard ready to draw: its sprite and the world size (in road units) it stands for.</summary>
    public class Billboard
    {
        public Sprite sprite;
        public PixelCanvas canvas;   // kept so previews and tools can read the pixels
        public float world;
    }

    public static class LevelKit
    {
        // Index map shared by all levels: 0 start arch, 1 sign (left bend), 2 sign (right bend),
        // 3 road-works sign, 4 and 11 lane-closed signs, 5-10 scenery
        public const int Arch = 0, SignLeft = 1, SignRight = 2, RoadWorksSign = 3, MergeLeft = 4, MergeRight = 11, JumpSign = 12;
        /// <summary>The venue at the start and finish: a grandstand in two frames (the crowd cheers by swapping them) and a floodlight tower.</summary>
        public const int StandA = 13, StandB = 14, Tower = 15;
        public const int KitSize = 16;

        public static Billboard[] Build(LevelTheme t, int seed)
        {
            var rng = new System.Random(seed);
            var kit = new Billboard[KitSize];
            Billboard B(PixelCanvas c, float world) => new Billboard { sprite = BillboardSprites.ToSprite(c), canvas = c, world = world };
            Color H(string s) => ThemePalette.Hex(s);

            switch (t.id)
            {
                case LevelId.Sand:
                    kit[Arch] = B(BillboardSprites.StartArch(H("#6B4A32"), H("#E4572E"), H("#2A1A14")), 4200f);
                    kit[SignLeft] = B(BillboardSprites.ArrowSign(-1, H("#FFD166"), H("#2A1A14")), 800f);
                    kit[SignRight] = B(BillboardSprites.ArrowSign(1, H("#FFD166"), H("#2A1A14")), 800f);
                    kit[5] = B(BillboardSprites.Cactus(H("#5C8A4A"), H("#F28CB1"), false), 1500f);
                    kit[6] = B(BillboardSprites.Cactus(H("#6A9A52"), H("#FFD166"), true), 1500f);
                    kit[7] = B(BillboardSprites.MesaPillar(H("#F0A468"), H("#D9794A"), H("#B5562E"), rng), 3000f);
                    kit[8] = B(BillboardSprites.MesaPillar(H("#E8975A"), H("#C96B3E"), H("#9E4A28"), rng), 3600f);
                    kit[9] = B(BillboardSprites.Boulder(H("#B08560"), rng), 900f);
                    kit[10] = B(BillboardSprites.Shrub(H("#9AA655"), rng), 700f);
                    break;
                case LevelId.Castle:
                    kit[Arch] = B(BillboardSprites.StartArch(H("#5A1A22"), H("#C1272D"), H("#14030B")), 4200f);
                    kit[SignLeft] = B(BillboardSprites.ArrowSign(-1, H("#F2B544"), H("#14030B")), 800f);
                    kit[SignRight] = B(BillboardSprites.ArrowSign(1, H("#F2B544"), H("#14030B")), 800f);
                    kit[5] = B(BillboardSprites.StoneLantern(H("#FF7A3C"), H("#8C8496")), 1000f);
                    kit[6] = B(BillboardSprites.ShojiScreen(H("#E8D5B0"), H("#4A2218"), H("#FFB454")), 1700f);
                    kit[7] = B(BillboardSprites.LanternPole(H("#E63946"), H("#4A2218")), 1400f);
                    kit[8] = B(BillboardSprites.Torii(H("#C1272D"), H("#14030B")), 2600f);
                    kit[9] = B(BillboardSprites.StoneLantern(H("#FFB454"), H("#756E80")), 1000f);
                    kit[10] = B(BillboardSprites.LanternPole(H("#FFB454"), H("#3A1A14")), 1400f);
                    break;
                default:
                    kit[Arch] = B(BillboardSprites.StartArch(H("#F2F2F7"), H("#FF6B6B"), H("#1E2238")), 4200f);
                    kit[SignLeft] = B(BillboardSprites.ArrowSign(-1, H("#FFD166"), H("#1E2238")), 800f);
                    kit[SignRight] = B(BillboardSprites.ArrowSign(1, H("#FFD166"), H("#1E2238")), 800f);
                    kit[5] = B(BillboardSprites.Palm(H("#2FBF71"), 5f, rng), 2000f);
                    kit[6] = B(BillboardSprites.Palm(H("#37C98A"), -6f, rng), 2200f);
                    kit[7] = B(BillboardSprites.Umbrella(H("#FF6B6B"), H("#FFF1E0")), 1200f);
                    kit[8] = B(BillboardSprites.Umbrella(H("#4CC9F0"), H("#FFF1E0")), 1200f);
                    kit[9] = B(BillboardSprites.Boulder(H("#B9A07A"), rng), 900f);
                    kit[10] = B(BillboardSprites.Shrub(H("#3DAA6A"), rng), 700f);
                    break;
            }
            kit[RoadWorksSign] = B(PickupSprites.RoadWorksSign(), 900f);
            kit[MergeLeft] = B(PickupSprites.MergeSign(-1), 900f);
            kit[MergeRight] = B(PickupSprites.MergeSign(1), 900f);
            kit[JumpSign] = B(PickupSprites.JumpSign(), 1000f);
            // the venue, dressed for each level
            Color roofC, trimC, wallC, glowC, steelC = H("#5A6283");
            switch (t.id)
            {
                case LevelId.Sand: roofC = H("#B5562E"); trimC = H("#FFD166"); wallC = H("#6B4A32"); glowC = H("#FFC878"); break;
                case LevelId.Castle: roofC = H("#7A1E28"); trimC = H("#F2B544"); wallC = H("#3A1A14"); glowC = H("#FFB454"); break;
                default: roofC = H("#FF6B6B"); trimC = H("#4CC9F0"); wallC = H("#2A3A5A"); glowC = H("#FFF1B0"); break;
            }
            kit[StandA] = B(BillboardSprites.Grandstand(roofC, trimC, wallC, 0, seed + 5), 1900f);
            kit[StandB] = B(BillboardSprites.Grandstand(roofC, trimC, wallC, 1, seed + 5), 1900f);
            kit[Tower] = B(BillboardSprites.FloodTower(glowC, steelC), 2200f);
            return kit;
        }

        /// <summary>The road itself plus its signs and roadside scenery.</summary>
        public static RoadTrack BuildTrack(LevelTheme t, int seed)
        {
            var track = RoadTrack.FromLayout(t.layout, t.segments, t.curveStrength, t.hills, t.pointToPoint);
            var rng = new System.Random(seed * 17 + 3);
            float R() => (float)rng.NextDouble();
            int N = track.Count;

            if (t.tunnels != null)
                foreach (var tn in t.tunnels) track.AddTunnel(tn.start, tn.length);
            const int rampSegs = 9;
            int lip = N - 190;
            if (t.finaleJump && t.pointToPoint)
            {
                track.AddJump(lip, rampSegs, 1100f);
                // Warning signs on both sides, then chevrons at the foot of the ramp
                foreach (int back in new[] { 70, 45, 22 })
                    foreach (float side in new[] { -1.75f, 1.75f })
                        track.AddScenery(lip - rampSegs - back, new SceneryItem { sprite = JumpSign, offset = side, scale = 1f });
            }

            track.AddScenery(0, new SceneryItem { sprite = Arch, offset = 0f, scale = 1f });
            if (t.pointToPoint) track.AddScenery(N - 4, new SceneryItem { sprite = Arch, offset = 0f, scale = 1f });      // a finish arch at the end of a one-way run

            // The venue: grandstands full of spectators and floodlight towers on both sides of the start, and of the finish line
            void Venue(int first, int last)
            {
                for (int i = first; i <= last; i += 4)
                {
                    if (track.IsTunnel(track.Wrap(i))) continue;
                    foreach (float side in new[] { -1f, 1f })
                        track.AddScenery(i, new SceneryItem { sprite = StandA, offset = side * 2.6f, scale = 1f });
                }
                foreach (int i in new[] { first, last })
                    foreach (float side in new[] { -1f, 1f })
                        track.AddScenery(i, new SceneryItem { sprite = Tower, offset = side * 1.35f, scale = 1f });
            }
            if (t.pointToPoint) { Venue(8, 32); Venue(N - 33, N - 5); }
            else { Venue(6, 32); Venue(N - 32, N - 6); }                                           // the start and finish line are the same line: stands both before and after it

            // Bend warning signs: a short run of three on the outside of each sharp bend
            int cooldown = 0;
            for (int i = 20; i < N - 20; i++)
            {
                if (cooldown > 0) { cooldown--; continue; }
                if (track.IsTunnel(track.Wrap(i - 38)) || track.IsTunnel(i)) continue;
                float c = track.Curve[i];
                if (Mathf.Abs(c) > 4.5f && Mathf.Abs(track.Curve[Mathf.Max(0, i - 25)]) < 2.5f)
                {
                    int dir = c > 0 ? 1 : -1;     // right bend = positive
                    for (int k = 0; k < 3; k++)
                        track.AddScenery(i - 38 + k * 9, new SceneryItem { sprite = dir > 0 ? SignRightIdx : SignLeftIdx, offset = -dir * 1.75f, scale = 1f });
                    cooldown = 120;
                }
            }

            float total = 0f;
            foreach (var rule in t.rules) total += rule.weight;
            for (int i = 4; i < N - 4; i += 1 + rng.Next(3, 8))
                foreach (float side in new[] { -1f, 1f })
                {
                    if (R() < 0.15f) continue;
                    if (track.IsTunnel(i)) continue;
                    float pick = R() * total;
                    SceneryRule rule = t.rules[t.rules.Length - 1];
                    foreach (var r in t.rules) { pick -= r.weight; if (pick <= 0f) { rule = r; break; } }
                    track.AddScenery(i + rng.Next(0, 3), new SceneryItem
                    {
                        sprite = rule.sprite,
                        offset = side * Mathf.Lerp(rule.minOffset, rule.maxOffset, R()),
                        scale = Mathf.Lerp(rule.minScale, rule.maxScale, R())
                    });
                }
            return track;
        }

        const int SignLeftIdx = SignLeft, SignRightIdx = SignRight;
    }
}
