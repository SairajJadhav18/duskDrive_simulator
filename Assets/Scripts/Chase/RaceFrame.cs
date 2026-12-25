using System.Collections.Generic;
using UnityEngine;

namespace DuskDrift
{
    /// <summary>A rival's name above its car, in screen units (for the HUD).</summary>
    public struct NameTag
    {
        public Racer racer;
        public float x, y, alpha;
    }

    /// <summary>
    /// Builds one frame of the chase view as a single list of quads: the road, then barriers, scenery,
    /// hazards, pickups, traffic, racers and effects painted far to near. Pure C#, so the same code feeds
    /// the Unity mesh and the offline preview tool.
    /// </summary>
    public partial class RaceFrame
    {
        public readonly QuadBuffer Q = new QuadBuffer();
        public readonly RoadView View;
        public readonly RaceWorld World;
        public readonly SpriteAtlas Atlas = new SpriteAtlas(4096);
        public readonly List<NameTag> Tags = new List<NameTag>();
        public float[] LayerOffset;
        public float CameraX;
        public float ShakeX, ShakeY;
        /// <summary>Extra camera roll in degrees from shake; added on top of Roll by the renderer.</summary>
        public float ShakeRoll;
        /// <summary>0..1 how hard the nitro is burning (eased in and out), for the HUD screen effects.</summary>
        public float Nitro01 => boostVis;
        public float BaseCameraDepth = 0.86f;
        /// <summary>Camera roll in degrees: the view banks into steering, bends and drifts.</summary>
        public float Roll;
        /// <summary>0..1 how strong the speed lines are this frame.</summary>
        public float SpeedLines01;

        struct Streak { public float angle, r, speed, len; }
        readonly Streak[] streaks = new Streak[36];
        bool streaksReady;

        readonly Billboard[] kit;
        readonly int[] kitIds;
        readonly Dictionary<string, int[]> carFrames = new Dictionary<string, int[]>();   // art id -> atlas id per race yaw
        readonly Dictionary<Racer, float[]> visYaw = new Dictionary<Racer, float[]>();   // per racer: eased on-screen yaw, its velocity
        float frameDt = 1f / 60f;
        // The player's own car has finely spaced steering frames (every 2 degrees up to 42); beyond that it uses the ordinary sheet (outer frames only)
        readonly Dictionary<Racer, int[]> fineFrames = new Dictionary<Racer, int[]>(), outerFrames = new Dictionary<Racer, int[]>();
        const int FineMax = 42, FineStep = 2;
        readonly Dictionary<Racer, CarArt> racerArt = new Dictionary<Racer, CarArt>();
        CarArt[] smallArt, bigArt;
        int[] smallIds, bigIds;
        int coinId, boxId, orbId, oilId, potholeId, coneId, barrierL, barrierR, smokeId, skidId, sparkId, flameId, bubbleId;

        struct Spr
        {
            public float dist;
            public Vector4 uv;
            public Color col;
            public float x0, y0, x1, y1, x2, y2, x3, y3;   // corners (bl, br, tr, tl)
        }

        readonly List<Spr>[] buckets;
        float lastDistance;
        float camY;          // the road height the camera is hung from (follows the car through jumps)
        bool camHeld;
        float time;
        float boostVis;
        readonly System.Random fx = new System.Random(3);

        public RaceFrame(RaceWorld world, Billboard[] kit, RoadView view)
        {
            World = world;
            View = view;
            this.kit = kit;
            buckets = new List<Spr>[view.DrawDistance];
            for (int i = 0; i < buckets.Length; i++) buckets[i] = new List<Spr>(8);
            LayerOffset = new float[world.Theme.layers.Length];

            kitIds = new int[kit.Length];
            for (int i = 0; i < kit.Length; i++) kitIds[i] = kit[i] != null ? Atlas.Add(kit[i].canvas) : -1;

            int px = CarArtCatalog.RacePx;
            var withGhost = new List<Racer>(world.Racers);
            if (world.Ghost != null) withGhost.Add(world.Ghost);
            foreach (var r in withGhost)
            {
                var art = CarArtCatalog.Resolve(r.Spec.model, r.ArtId);
                racerArt[r] = art;
                if (r.IsPlayer && r != world.Ghost && TryFineFrames(r, art, px)) continue;
                if (carFrames.ContainsKey(art.Id)) continue;
                var ids = new int[CarArtCatalog.RaceYaws.Length];
                for (int f = 0; f < ids.Length; f++) ids[f] = Atlas.Add(CarSpriteBank.RaceFrame(art.Id, f), px, px);
                carFrames[art.Id] = ids;
            }
            smallArt = new CarArt[CarArtCatalog.SmallTraffic.Length];
            smallIds = new int[smallArt.Length];
            for (int i = 0; i < smallArt.Length; i++)
            {
                smallArt[i] = CarArtCatalog.Find(CarArtCatalog.SmallTraffic[i]);
                smallIds[i] = Atlas.Add(CarSpriteBank.RaceFrame(smallArt[i].Id, 0), px, px);
            }
            bigArt = new CarArt[CarArtCatalog.BigTraffic.Length];
            bigIds = new int[bigArt.Length];
            for (int i = 0; i < bigArt.Length; i++)
            {
                bigArt[i] = CarArtCatalog.Find(CarArtCatalog.BigTraffic[i]);
                bigIds[i] = Atlas.Add(CarSpriteBank.RaceFrame(bigArt[i].Id, 0), px, px);
            }
            var rng = new System.Random(11);
            coinId = Atlas.Add(PickupSprites.Coin());
            boxId = Atlas.Add(PickupSprites.ItemBox());
            orbId = Atlas.Add(PickupSprites.ShieldOrb());
            oilId = Atlas.Add(PickupSprites.Oil(rng));
            potholeId = Atlas.Add(PickupSprites.Pothole(world.Theme.road.roadDark, rng));
            coneId = Atlas.Add(PickupSprites.Cone());
            barrierL = Atlas.Add(PickupSprites.Barrier(-1));
            barrierR = Atlas.Add(PickupSprites.Barrier(1));
            smokeId = Atlas.Add(PickupSprites.Smoke());
            skidId = Atlas.Add(PickupSprites.Skid());
            sparkId = Atlas.Add(PickupSprites.Spark());
            flameId = Atlas.Add(PickupSprites.Flame());
            bubbleId = Atlas.Add(PickupSprites.ShieldBubble());
            InitSwingArt();
            Atlas.Build();
            Q.WhiteUV = Atlas.WhiteUV;
            if (world.Player != null) { lastDistance = world.Player.Distance; CameraX = world.Player.X; }
        }

        // ---------------- building ----------------

        /// <summary>Loads the fine steering sheet of the player's car; false (and the ordinary frames are used) if it isn't there.</summary>
        bool TryFineFrames(Racer r, CarArt art, int px)
        {
            var sheet = CarSpriteBank.Get(art.Id + "_steer");
            int n = FineMax * 2 / FineStep + 1;
            if (!sheet.Valid || sheet.W / px != n) return false;
            var fine = new int[n];
            for (int i = 0; i < n; i++) fine[i] = Atlas.Add(CarSpriteBank.Frame(sheet, i, 0, px), px, px);
            var outer = new int[CarArtCatalog.RaceYaws.Length];
            for (int f = 0; f < outer.Length; f++)
                outer[f] = Mathf.Abs(CarArtCatalog.RaceYaws[f]) >= 40f ? Atlas.Add(CarSpriteBank.RaceFrame(art.Id, f), px, px) : -1;
            fineFrames[r] = fine; outerFrames[r] = outer;
            return true;
        }

        int FrameFor(Racer r, string artId, float yaw)
        {
            if (fineFrames.TryGetValue(r, out var fine))
            {
                float a = Mathf.DeltaAngle(0f, yaw);
                if (Mathf.Abs(a) <= FineMax + 1f) return fine[Mathf.Clamp(Mathf.RoundToInt((a + FineMax) / FineStep), 0, fine.Length - 1)];
                int o = outerFrames[r][CarArtCatalog.RaceFrame(yaw)];
                return o >= 0 ? o : fine[a < 0f ? 0 : fine.Length - 1];
            }
            return carFrames[artId][CarArtCatalog.RaceFrame(yaw)];
        }

        public void Build(float viewW, float dt)
        {
            var w = World;
            var p = w.Player;
            var v = View;
            var style = w.Theme.road;
            time += dt;
            frameDt = Mathf.Clamp(dt, 0.0005f, 0.1f);
            v.ViewW = viewW;

            // Camera: trails the player sideways (and swings out in drifts), widens the lens with speed,
            // boost and near-miss punches, and banks into steering and bends
            float speed01 = Mathf.Clamp01(p.Speed / CarSpec.ReferenceSpeed);
            float sway = p.Drifting ? -p.DriftDir * 0.07f : 0f;
            CameraX += (p.X + sway - CameraX) * (1f - Mathf.Exp(-dt * 9f));
            boostVis = Mathf.MoveTowards(boostVis, p.IsBoosting ? 1f : 0f, dt * 2.5f);
            v.CameraDepth = BaseCameraDepth - 0.05f * speed01 * speed01 - 0.07f * boostVis - 0.05f * w.Punch - 0.06f * w.NitroKick;
            float bendNow = w.Track.CurveAt(p.Z + v.PlayerDistance) / 6f;
            float rollTarget = -(p.Lean * 1.6f + bendNow * 1.4f * speed01 + (p.Drifting ? p.DriftDir * 0.9f : 0f));
            if (p.SpinTime > 0f) rollTarget += Mathf.Sin(time * 22f) * 1.5f;
            rollTarget = Mathf.Clamp(rollTarget, -3.5f, 3.5f);
            Roll += (rollTarget - Roll) * (1f - Mathf.Exp(-dt * 5f));
            float bump = p.BumpTime > 0f ? Mathf.Sin(p.BumpTime * 40f) * 60f * p.BumpTime : 0f;
            // In the air the camera follows the car up and down, a little behind it, instead of the road under it
            float groundY = w.Track.YAt(p.Z - p.Length * 0.5f);
            float aim = p.Airborne ? p.WorldY - 150f : groundY;
            if (!camHeld && !p.Airborne) camY = groundY;
            else
            {
                camHeld = true;
                float rate = p.Airborne && p.VY > 0f ? 14f : 24f;
                camY += (aim - camY) * (1f - Mathf.Exp(-dt * rate));
                if (!p.Airborne && Mathf.Abs(camY - groundY) < 25f) camHeld = false;
            }
            v.Update(p.Z - p.Length * 0.5f - v.PlayerDistance, CameraX, bump, camY);

            // Shake: impacts (w.Shake, decaying) plus a steady rumble from the nitro, rough ground and top speed.
            // Smooth noise rather than white noise, so it shudders instead of flickering.
            float rumble = 0.14f * boostVis + (p.OffRoad ? 0.18f * speed01 : 0f) + 0.03f * speed01 * speed01;
            if (p.SpinTime > 0f) rumble += 0.1f;
            if (w.CurrentPhase == RaceWorld.Phase.Countdown || p.Airborne) rumble = 0f;
            float shake = Mathf.Min(1.2f, w.Shake + rumble);
            float t = time * 38f;
            ShakeX = (Mathf.PerlinNoise(t, 3.7f) - 0.5f) * 0.5f * shake;
            ShakeY = (Mathf.PerlinNoise(9.1f, t) - 0.5f) * 0.5f * shake;
            ShakeRoll = (Mathf.PerlinNoise(t * 0.7f, 21.3f) - 0.5f) * 2.4f * Mathf.Max(0f, w.Shake - 0.1f);

            // Horizon layers slide sideways through bends
            float moved = p.Distance - lastDistance;
            lastDistance = p.Distance;
            float curve = w.Track.CurveAt(p.Z);
            for (int i = 0; i < LayerOffset.Length; i++)
                LayerOffset[i] = Mathf.Repeat(LayerOffset[i] + w.Theme.layers[i].speed * curve * moved / RoadTrack.SegLen * 0.25f, 1f);

            Q.Clear();
            // ground colour under the bottom edge, so the banked camera never shows an empty corner
            float hw = viewW / 2f + 4f, bot = -v.ViewH / 2f;
            Q.Quad(-hw, bot - 4f, hw, bot - 4f, hw, bot + 0.02f, -hw, bot + 0.02f, Color.Lerp(style.grassLight, style.grassDark, 0.5f));
            v.BuildGround(Q, style);
            foreach (var b in buckets) b.Clear();
            Tags.Clear();

            Scenery();
            Hazards();
            SwingLayer();
            Pickups();
            Traffic();
            Racers();
            Particles();
            Skids();

            for (int n = v.DrawDistance - 1; n >= 0; n--)
            {
                v.BuildBarrier(Q, style, n);
                var list = buckets[n];
                if (list.Count == 0) continue;
                if (list.Count > 1) list.Sort((a, b) => b.dist.CompareTo(a.dist));
                foreach (var s in list) Q.Tex(s.x0, s.y0, s.x1, s.y1, s.x2, s.y2, s.x3, s.y3, s.uv, s.col);
            }
            SpeedLines(dt, speed01, viewW);
            // name tags are drawn on screen by the HUD, so turn them with the banked camera
            if (Mathf.Abs(Roll) > 0.001f)
            {
                float rr = -Roll * Mathf.Deg2Rad, cr = Mathf.Cos(rr), sr = Mathf.Sin(rr);
                for (int i = 0; i < Tags.Count; i++)
                {
                    var tg = Tags[i];
                    float tx = tg.x * cr - tg.y * sr, ty = tg.x * sr + tg.y * cr;
                    tg.x = tx; tg.y = ty;
                    Tags[i] = tg;
                }
            }
        }

        /// <summary>Thin streaks rushing out from the vanishing point at high speed, while boosting and after near misses.</summary>
        void SpeedLines(float dt, float speed01, float viewW)
        {
            var w = World;
            float target = Mathf.Clamp01((speed01 - 0.78f) / 0.2f) * 0.5f + boostVis * 0.6f + w.Punch * 0.8f;
            if (w.CurrentPhase == RaceWorld.Phase.Countdown) target = 0f;
            SpeedLines01 = Mathf.MoveTowards(SpeedLines01, Mathf.Clamp01(target), dt * 3f);
            if (!streaksReady)
            {
                for (int i = 0; i < streaks.Length; i++) streaks[i] = NewStreak(true);
                streaksReady = true;
            }
            float cx = 0f, cy = View.HorizonShift - 0.6f;
            float reach = Mathf.Sqrt(viewW * viewW + View.ViewH * View.ViewH) * 0.6f;
            for (int i = 0; i < streaks.Length; i++)
            {
                var st = streaks[i];
                st.r += st.speed * dt * (0.6f + speed01 + boostVis);
                if (st.r > 1.25f) st = NewStreak(false);
                streaks[i] = st;
                if (SpeedLines01 <= 0.01f) continue;
                float r0 = st.r * reach, r1 = r0 + st.len * reach * (0.6f + SpeedLines01);
                if (r0 < reach * 0.45f) continue;   // keep the middle of the screen clear
                float ca = Mathf.Cos(st.angle), sa = Mathf.Sin(st.angle);
                float th0 = 0.008f + 0.016f * st.r, th1 = th0 * 2.4f;
                float nx = -sa, ny = ca;
                float a = SpeedLines01 * 0.5f * Mathf.Clamp01((st.r - 0.45f) * 4f);
                var c = new Color(1f, 1f, 1f, a);
                float x0 = cx + ca * r0, y0 = cy + sa * r0, x1 = cx + ca * r1, y1 = cy + sa * r1;
                Q.Quad(x0 - nx * th0, y0 - ny * th0, x0 + nx * th0, y0 + ny * th0, x1 + nx * th1, y1 + ny * th1, x1 - nx * th1, y1 - ny * th1, c);
            }
        }

        Streak NewStreak(bool anywhere)
        {
            return new Streak
            {
                angle = (float)fx.NextDouble() * Mathf.PI * 2f,
                r = anywhere ? (float)fx.NextDouble() * 1.2f : 0.3f + (float)fx.NextDouble() * 0.2f,
                speed = 1.2f + (float)fx.NextDouble() * 1.4f,
                len = 0.08f + (float)fx.NextDouble() * 0.14f
            };
        }

        float Dist(float z)
        {
            float d = World.Track.DeltaZ(View.CameraZ, z);
            return d < 0f ? d + World.Track.Length : d;
        }

        Color FogTint(int slot, float alpha = 1f)
        {
            float f = View.FogAmount(slot, World.Theme.road);
            float ta = World.Track.TunnelLight(View.SegIndex[slot]);
            Color c = Color.Lerp(Color.white, Color.Lerp(World.Theme.road.fog, World.Theme.road.tunnelFog, ta), f * 0.6f);
            { float k = Mathf.Lerp(1f, 0.7f, ta); c = new Color(c.r * k, c.g * k, c.b * k, 1f); }
            c.a = alpha * (1f - 0.35f * f * f);
            return c;
        }

        /// <summary>A standing sprite with its bottom centre at (z, x), raised by height world units.</summary>
        bool Stand(int id, float z, float x, float worldWidth, float height, Color tint, float skew = 0f, bool flipX = false, float squashY = 1f, float rot = 0f, float sink = 0f, float pivot = 0.5f)
        {
            if (id < 0) return false;
            if (!View.Place(z, x, out float sx, out float sy, out float sc, out int slot, out float clip)) return false;
            float k = View.Unit;
            float wdt = worldWidth * sc * k;
            if (wdt < 0.01f || wdt > 40f) return false;
            float h = wdt * squashY;
            sy += height * sc * k;
            clip -= sink * sc * k;   // a sprite whose ground point sits above its bottom edge may hang below the crest by that much
            if (sy + h <= clip) return false;
            var uv = Atlas.UV(id);
            if (flipX) { float t = uv.x; uv.x = uv.z; uv.z = t; }
            float y0 = sy;
            if (rot == 0f && sy < clip && height <= sink)
            {
                uv.y += (clip - sy) / h * (uv.w - uv.y);
                y0 = clip;
            }
            Color c = tint * FogTint(slot);
            float l = sx - wdt / 2f, r = sx + wdt / 2f, top = sy + h, sk = skew * wdt;
            var s = new Spr { dist = Dist(z), uv = uv, col = c };
            if (rot != 0f)
            {
                float cx = sx, cy = sy + h * pivot, cs = Mathf.Cos(rot), sn = Mathf.Sin(rot), hw = wdt / 2f, lo = -h * pivot, hi = h * (1f - pivot);
                s.x0 = cx + (-hw) * cs - lo * sn; s.y0 = cy + (-hw) * sn + lo * cs;
                s.x1 = cx + hw * cs - lo * sn; s.y1 = cy + hw * sn + lo * cs;
                s.x2 = cx + hw * cs - hi * sn; s.y2 = cy + hw * sn + hi * cs;
                s.x3 = cx + (-hw) * cs - hi * sn; s.y3 = cy + (-hw) * sn + hi * cs;
            }
            else
            {
                s.x0 = l; s.y0 = y0; s.x1 = r; s.y1 = y0; s.x2 = r + sk; s.y2 = top; s.x3 = l + sk; s.y3 = top;
            }
            buckets[slot].Add(s);
            lastX = sx; lastY = top; lastW = wdt;
            return true;
        }

        float lastX, lastY, lastW;

        /// <summary>A decal lying flat on the road (oil, potholes): its near and far edges are projected separately.</summary>
        void Flat(int id, float z, float x, float worldWidth, float worldLength, Color tint)
        {
            if (!View.Place(z - worldLength / 2f, x, out float nx, out float ny, out float ns, out int slot, out float clip)) return;
            if (!View.Place(z + worldLength / 2f, x, out float fx2, out float fy, out float fs, out _, out _)) return;
            if (fy <= clip || fy <= ny) return;
            float k = View.Unit;
            float nw = worldWidth * ns * k / 2f, fw = worldWidth * fs * k / 2f;
            var uv = Atlas.UV(id);
            if (ny < clip)
            {
                float u = (clip - ny) / (fy - ny);
                nx = Mathf.Lerp(nx, fx2, u); nw = Mathf.Lerp(nw, fw, u); ny = clip;
                uv.y += u * (uv.w - uv.y);
            }
            buckets[slot].Add(new Spr
            {
                dist = Dist(z) + worldLength, uv = uv, col = tint * FogTint(slot),
                x0 = nx - nw, y0 = ny, x1 = nx + nw, y1 = ny, x2 = fx2 + fw, y2 = fy, x3 = fx2 - fw, y3 = fy
            });
        }

        // ---------------- layers of things ----------------

        void Scenery()
        {
            var v = View;
            var t = World.Track;
            for (int n = 1; n < v.DrawDistance - 1; n++)
            {
                var list = t.Scenery[v.SegIndex[n]];
                if (list == null || t.IsTunnel(v.SegIndex[n])) continue;
                float z = v.SegIndex[n] * RoadTrack.SegLen + RoadTrack.SegLen * 0.5f;
                foreach (var it in list)
                {
                    var b = kit[it.sprite];
                    if (b == null) continue;
                    int sp = it.sprite;
                    if (sp == LevelKit.StandA && (((int)(Time.unscaledTime * 5f + v.SegIndex[n] * 0.9f)) & 1) == 1) sp = LevelKit.StandB;      // the crowd cheers
                    Stand(kitIds[sp], z, it.offset, b.world * it.scale, 0f, Color.white);
                }
            }
        }

        void Hazards()
        {
            foreach (var h in World.Hazards)
            {
                if (Dist(h.Z) > View.DrawDistance * RoadTrack.SegLen) continue;
                switch (h.Kind)
                {
                    case HazardKind.Pothole: Flat(potholeId, h.Z, h.X, 300f, 260f, Color.white); break;
                    case HazardKind.Oil:
                        Color oc = Color.white; if (h.Life >= 0f && h.Life < 2f) oc.a = h.Life / 2f;
                        Flat(oilId, h.Z, h.X, 380f, 340f, oc); break;
                    case HazardKind.Cone:
                    case HazardKind.Barrier:
                        bool cone = h.Kind == HazardKind.Cone;
                        int id = cone ? coneId : (h.Dir >= 0 ? barrierR : barrierL);
                        float size = cone ? 150f : 400f;
                        if (!h.Down) Stand(id, h.Z, h.X, size, 0f, Color.white);
                        else
                        {
                            bool flying = h.FlyH > 0f;
                            float rot = flying ? h.DownTime * 12f * Mathf.Sign(h.FlyVX) : Mathf.Sign(h.FlyVX) * 1.5708f;
                            if (h.DownTime > 11f) break;   // about to pop back up
                            Stand(id, h.Z, h.X + h.FlyX, size, h.FlyH + (flying ? 0f : size * 0.1f), Color.white, 0f, false, 1f, rot);
                        }
                        break;
                }
            }
        }

        void Pickups()
        {
            float range = View.DrawDistance * RoadTrack.SegLen;
            foreach (var pk in World.Pickups)
            {
                if (!pk.Active || Dist(pk.Z) > range) continue;
                float bob = Mathf.Sin(time * 4f + pk.Z * 0.01f) * 25f;
                switch (pk.Kind)
                {
                    case PickupKind.Coin:
                        float spin = Mathf.Abs(Mathf.Cos(time * 5f + pk.Z * 0.003f));
                        if (View.Place(pk.Z, pk.X, out float sx, out float sy, out float sc, out int slot, out float clip))
                        {
                            float wdt = 150f * sc * View.Unit, h = wdt;
                            sy += (60f + bob) * sc * View.Unit;
                            if (sy + h <= clip) break;
                            float half = wdt / 2f * Mathf.Max(0.15f, spin);
                            buckets[slot].Add(new Spr
                            {
                                dist = Dist(pk.Z), uv = Atlas.UV(coinId), col = FogTint(slot),
                                x0 = sx - half, y0 = sy, x1 = sx + half, y1 = sy, x2 = sx + half, y2 = sy + h, x3 = sx - half, y3 = sy + h
                            });
                        }
                        break;
                    case PickupKind.ItemBox: Stand(boxId, pk.Z, pk.X, 230f, 70f + bob, Color.white, 0f, false, 1f, Mathf.Sin(time * 2f) * 0.25f); break;
                    case PickupKind.ShieldOrb: Stand(orbId, pk.Z, pk.X, 210f, 90f + bob, Color.white); break;
                }
            }
        }

        void Traffic()
        {
            float range = View.DrawDistance * RoadTrack.SegLen;
            foreach (var c in World.Traffic)
            {
                if (Dist(c.Z) > range) continue;
                bool truck = c.Kind == TrafficKind.BoxTruck;
                int nv = truck ? bigArt.Length : smallArt.Length, v = ((c.Variant % nv) + nv) % nv;
                var art = truck ? bigArt[v] : smallArt[v];
                float perM = c.Width * RoadTrack.HalfWidth / art.Width;
                float wdt = CarArtCatalog.RaceMeters * perM;
                float wob = c.Spin > 0f ? Mathf.Sin(time * 30f) * 0.08f * c.Spin : 0f;
                Stand(truck ? bigIds[v] : smallIds[v], CarZ(c.Z, c.Length), c.X, wdt, -CarArtCatalog.RaceAnchor * wdt, Color.white, wob, false, 1f, 0f, CarArtCatalog.RaceAnchor * wdt);
            }
        }

        /// <summary>The baked sprites are anchored at the car's centre, so stand them a little behind it (the camera sees the tail first).</summary>
        static float CarZ(float z, float length) => z - length * 0.25f;

        void Racers()
        {
            float range = View.DrawDistance * RoadTrack.SegLen;
            var all = World.Racers;
            if (World.Ghost != null && World.GhostVisible) { all = new List<Racer>(all); all.Add(World.Ghost); }
            foreach (var r in all)
            {
                bool ghost = r == World.Ghost;
                float d = Dist(r.Z);
                if (d > range) continue;
                var art = racerArt[r];
                float bodyW = r.Spec.Width * RoadTrack.HalfWidth;
                float wdt = CarArtCatalog.RaceMeters * bodyW / art.Width;
                float bounce = r.BumpTime > 0f ? Mathf.Abs(Mathf.Sin(r.BumpTime * 25f)) * 90f * r.BumpTime : 0f;
                // Steering and drifting turn the nose; a spin-out runs through every frame
                // The turn is eased on screen (a critically damped spring) so the nose swings in and settles out instead of stepping, and A to D flows through the middle
                float yaw;
                if (!visYaw.TryGetValue(r, out var vy)) { vy = new float[2]; visYaw[r] = vy; }
                if (r.SpinTime > 0f) { yaw = r.SpinAngle; vy[0] = 0f; vy[1] = 0f; }
                else
                {
                    float target = r.Lean * 22f + (r.Drifting ? r.DriftDir * 14f : 0f);
                    vy[0] = Mathf.SmoothDamp(vy[0], target, ref vy[1], 0.12f, Mathf.Infinity, frameDt);
                    yaw = vy[0];
                }
                float easedYaw = yaw;
                // Air tricks: spin runs through every yaw frame, the barrel roll turns the sprite a full circle, the tilt leans it over and back
                float trickRot = 0f;
                if (r.Airborne && r.TrickKind != Racer.Trick.None)
                {
                    float t = r.TrickT, e = t * t * (3f - 2f * t);
                    switch (r.TrickKind)
                    {
                        case Racer.Trick.Spin: yaw += r.TrickDir * 360f * e; break;
                        case Racer.Trick.Roll: trickRot = -r.TrickDir * Mathf.PI * 2f * e; break;
                        case Racer.Trick.Tilt:
                            float lean = Mathf.Sin(Mathf.PI * t); lean = lean * lean * (3f - 2f * lean);
                            trickRot = -r.TrickDir * 0.42f * lean; yaw += r.TrickDir * 10f * lean; break;
                    }
                }
                // body roll: the car leans out of the turn a touch (the player only; far cars are cropped by the road crest)
                if (r.IsPlayer && r.SpinTime <= 0f) trickRot += easedYaw * 0.0024f;
                int id = FrameFor(r, art.Id, yaw);
                Color tint = r.HitFlash > 0f ? new Color(1f, 0.75f, 0.75f) : Color.white;
                if (ghost) tint = new Color(0.65f, 0.9f, 1f, 0.45f);
                float z = CarZ(r.Z, r.Length);
                if (r.Air > 20f && !ghost)
                {
                    float fade = Mathf.Clamp01(1f - r.Air / 5000f);
                    Flat(smokeId, z, r.X, bodyW * 1.5f, 420f, new Color(0f, 0f, 0f, 0.55f * fade));    // shadow on the road below, only while it is in the air
                }
                float lift = r.Air;
                if (!Stand(id, z, r.X, wdt, bounce + lift - CarArtCatalog.RaceAnchor * wdt, tint, 0f, false, 1f, trickRot, CarArtCatalog.RaceAnchor * wdt, 0.35f)) continue;
                float carX = lastX, carW = lastW, carTop = lastY - carW * (1f - CarArtCatalog.RaceAnchor) + carW * (art.Height / CarArtCatalog.RaceMeters) * 1.25f;
                z = r.Z - r.Length * 0.5f;

                if (ghost) continue;
                if (r.IsBoosting)
                    for (int s = -1; s <= 1; s += 2)
                    {
                        float flick = 0.85f + 0.3f * (float)fx.NextDouble();
                        Stand(flameId, z - 20f, r.X + s * r.Spec.Width * 0.22f, 120f * flick, 40f + bounce + r.Air, new Color(1f, 1f, 1f, 0.95f));
                    }
                if (r.ShieldActive)
                {
                    float pulse = 0.75f + 0.25f * Mathf.Sin(time * 10f);
                    float fade = r.ShieldTime < 1f ? (Mathf.Repeat(time * 8f, 1f) < 0.5f ? 0.3f : 1f) : 1f;
                    Stand(bubbleId, z - 30f, r.X, bodyW * 1.7f, -20f + r.Air, new Color(1f, 1f, 1f, pulse * fade));
                }
                if (!r.IsPlayer && d < 80 * RoadTrack.SegLen)
                    Tags.Add(new NameTag { racer = r, x = carX, y = carTop + carW * 0.05f, alpha = Mathf.Clamp01(1.4f - d / (60f * RoadTrack.SegLen)) });
            }
        }

        /// <summary>Tyre marks lying on the road behind drifting cars; they fade out over RaceWorld.SkidLife.</summary>
        void Skids()
        {
            float range = 90f * RoadTrack.SegLen;
            foreach (var m in World.Skids)
            {
                if (Dist(m.Z) > range) continue;
                float a = 0.55f * Mathf.Clamp01(1f - m.Age / RaceWorld.SkidLife) * Mathf.Clamp01(m.Age * 12f + 0.3f);
                Flat(skidId, m.Z, m.X, m.Width, m.Length, new Color(1f, 1f, 1f, a));
            }
        }

        void Particles()
        {
            float range = 120f * RoadTrack.SegLen;
            Color dust = World.Theme.road.grassDark;
            foreach (var p in World.Particles)
            {
                if (Dist(p.Z) > range) continue;
                float life = p.Life / p.MaxLife;
                switch (p.Kind)
                {
                    case ParticleKind.Smoke: Stand(smokeId, p.Z, p.X, p.Size, p.H, new Color(0.92f, 0.92f, 0.95f, 0.6f * life)); break;
                    case ParticleKind.Dust: Stand(smokeId, p.Z, p.X, p.Size, p.H, new Color(dust.r, dust.g, dust.b, 0.7f * life)); break;
                    case ParticleKind.Spark: Stand(sparkId, p.Z, p.X, p.Size, p.H, new Color(1f, 1f, 1f, life)); break;
                }
            }
        }
    }
}
