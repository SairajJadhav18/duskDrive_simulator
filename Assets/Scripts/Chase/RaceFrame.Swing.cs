using UnityEngine;

namespace DuskDrift
{
    /// <summary>Draws the swinging hazards: wrecking ball gantries (castle) and bomber planes with their bombs (beach).</summary>
    public partial class RaceFrame
    {
        int ballId, chainId, pylonId, beamId, warnId, planeId, planeShadowId, bombId, reticleId, blastId, scorchId, shadowId;

        void InitSwingArt()
        {
            if (World.Swing == null || !World.Swing.Any) return;
            var rng = new System.Random(23);
            shadowId = Atlas.Add(SwingSprites.Shadow());
            if (World.Swing.Balls.Count > 0)
            {
                ballId = Atlas.Add(SwingSprites.Ball());
                chainId = Atlas.Add(SwingSprites.Chain());
                pylonId = Atlas.Add(SwingSprites.Pylon());
                beamId = Atlas.Add(SwingSprites.Beam());
                warnId = Atlas.Add(SwingSprites.WarnStrip());
            }
            if (World.Swing.Runs.Count > 0)
            {
                planeId = Atlas.Add(SwingSprites.Plane());
                planeShadowId = Atlas.Add(SwingSprites.PlaneShadow());
                bombId = Atlas.Add(SwingSprites.Bomb());
                reticleId = Atlas.Add(SwingSprites.Reticle());
                blastId = Atlas.Add(SwingSprites.Blast());
                scorchId = Atlas.Add(SwingSprites.Scorch(rng));
            }
        }

        void SwingLayer()
        {
            var sw = World.Swing;
            if (sw == null || !sw.Any) return;
            float range = View.DrawDistance * RoadTrack.SegLen;

            foreach (var b in sw.Balls)
            {
                if (Dist(b.Z) > range) continue;
                const float postX = 1.28f, postW = 170f;
                // gantry: two posts and a striped beam across the road
                foreach (float side in new[] { -1f, 1f })
                    Stand(pylonId, b.Z, side * postX, postW, 0f, Color.white, 0f, false, (SwingHazards.BallPivotHeight + 60f) / postW);
                float beamW = postX * 2f * RoadTrack.HalfWidth + postW;
                Stand(beamId, b.Z, 0f, beamW, SwingHazards.BallPivotHeight, Color.white, 0f, false, 120f / beamW);

                // warning strip across the whole road under the gantry; it pulses faster while the ball is low
                float low = Mathf.Clamp01(1f - b.Height / 1200f);
                float pulse = b.Dangerous ? 0.65f + 0.35f * Mathf.Sin(time * 18f) : 0.4f;
                Flat(warnId, b.Z, 0f, RoadTrack.HalfWidth * 2f, 90f, new Color(1f, 1f, 1f, pulse));

                // the shadow sweeps the road and darkens as the ball comes low
                Flat(shadowId, b.Z, b.X, 520f, 460f, new Color(1f, 1f, 1f, 0.45f + 0.55f * low));

                // chain from the pivot to the ball, and the ball itself (red glow while it is low enough to hit)
                float len = SwingHazards.BallChain, thick = 64f, s = Mathf.Sin(b.Angle), c = Mathf.Cos(b.Angle);
                float midX = s * len * 0.5f / RoadTrack.HalfWidth, midH = SwingHazards.BallPivotHeight - c * len * 0.5f;
                Stand(chainId, b.Z - 10f, midX, thick, midH - len * 0.5f, Color.white, 0f, false, len / thick, b.Angle);
                float r = SwingHazards.BallRadius * 1.2f;
                Stand(ballId, b.Z - 20f, b.X, r * 2f, b.Height - r, b.Dangerous ? new Color(1f, 0.7f, 0.7f, 1f) : Color.white, 0f, false, 1f, b.Angle * 0.5f);
            }

            foreach (var run in sw.Runs)
            {
                if (!run.Active || Dist(run.Z) > range) continue;
                Flat(planeShadowId, run.Z, run.PlaneX, 1000f, 800f, Color.white);
                Stand(planeId, run.Z, run.PlaneX, 1150f, SwingHazards.PlaneHeight, Color.white, 0f, run.Dir < 0f);
            }

            foreach (var b in sw.Bombs)
            {
                if (Dist(b.Z) > range) continue;
                switch (b.State)
                {
                    case BombState.Falling:
                        float f = Mathf.Clamp01(b.Age / SwingHazards.FallTime);
                        float blink = 0.55f + 0.45f * Mathf.Sin(time * 22f);
                        Flat(reticleId, b.Z, b.X, 640f, 560f, new Color(1f, 1f, 1f, blink));
                        Flat(shadowId, b.Z, b.X, 120f + 260f * f, 120f + 220f * f, new Color(1f, 1f, 1f, 0.3f + 0.7f * f));
                        float h = SwingHazards.PlaneHeight * (1f - f * f);
                        Stand(bombId, b.Z - 10f, b.X, 150f, h, Color.white, 0f, false, 1f, Mathf.Sin(b.Age * 9f) * 0.12f);
                        break;
                    case BombState.Blast:
                        float g = Mathf.Clamp01(b.Age / SwingHazards.BlastTime);
                        Flat(scorchId, b.Z, b.X, 560f, 500f, Color.white);
                        float bw = 350f + 700f * Mathf.Sqrt(g);
                        Stand(blastId, b.Z - 10f, b.X, bw, 0f, new Color(1f, 1f, 1f, 1f - g * g), 0f, false, 1f, 0f, 0f);
                        break;
                    case BombState.Crater:
                        float fade = Mathf.Clamp01((SwingHazards.CraterTime - b.Age) / 1.2f);
                        Flat(scorchId, b.Z, b.X, 560f, 500f, new Color(1f, 1f, 1f, fade));
                        break;
                }
            }
        }
    }
}
