using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace DuskDrift
{
    /// <summary>
    /// A recorded run: the player's car sampled 30 times a second (distance, lane position, lean, height, a few flags).
    /// Replayed by writing the samples back onto a ghost Racer. Plain data, saved as a small binary file
    /// per track, car and lap count under Application.persistentDataPath.
    /// </summary>
    public class GhostRun
    {
        public const float Hz = 30f;
        const int Magic = 0x44474831;   // "DGH1"
        const int Version = 1;

        public struct Sample
        {
            public float Distance, X, Lean, Air, Bump, SpinAngle;
            public byte Flags;      // 1 drifting, 2 drifting left, 4 boosting, 8 spinning
        }

        public const byte Drifting = 1, DriftLeft = 2, Boosting = 4, Spinning = 8;

        public int Laps;
        public float FinishTime;
        public readonly List<float> LapTimes = new List<float>();
        public readonly List<Sample> Samples = new List<Sample>(4096);

        float[] mono;    // running max of Distance, so "when was the ghost at distance d" is a binary search

        public int Count => Samples.Count;

        public void Add(Racer r)
        {
            var f = (byte)((r.Drifting ? Drifting : 0) | (r.Drifting && r.DriftDir < 0 ? DriftLeft : 0) | (r.IsBoosting ? Boosting : 0) | (r.SpinTime > 0f ? Spinning : 0));
            Samples.Add(new Sample { Distance = r.Distance, X = r.X, Lean = r.Lean, Air = r.Air, Bump = r.BumpTime, SpinAngle = r.SpinAngle, Flags = f });
            mono = null;
        }

        /// <summary>Write the car's state at race time t onto the ghost. Returns false once the ghost has finished (and before there is anything to show).</summary>
        public bool Apply(float t, Racer ghost, RoadTrack track)
        {
            if (Samples.Count < 2) return false;
            float f = Mathf.Max(0f, t) * Hz;
            int i = Mathf.Min((int)f, Samples.Count - 2);
            float u = Mathf.Clamp01(f - i);
            Sample a = Samples[i], b = Samples[i + 1];
            ghost.Distance = Mathf.Lerp(a.Distance, b.Distance, u);
            ghost.Z = track.WrapZ(ghost.Distance);
            ghost.X = Mathf.Lerp(a.X, b.X, u);
            ghost.Lean = Mathf.Lerp(a.Lean, b.Lean, u);
            ghost.Air = Mathf.Lerp(a.Air, b.Air, u);
            ghost.BumpTime = a.Bump;
            ghost.SpinAngle = a.SpinAngle;
            byte fl = a.Flags;
            ghost.Drifting = (fl & Drifting) != 0;
            ghost.DriftDir = (fl & DriftLeft) != 0 ? -1 : 1;
            ghost.IsBoosting = (fl & Boosting) != 0;
            ghost.SpinTime = (fl & Spinning) != 0 ? 1f : 0f;
            return t <= FinishTime;
        }

        /// <summary>Race time at which the ghost was at this distance, or -1 if it never got that far (or has not started).</summary>
        public float TimeAtDistance(float d)
        {
            int n = Samples.Count;
            if (n < 2) return -1f;
            if (mono == null)
            {
                mono = new float[n];
                float m = float.MinValue;
                for (int i = 0; i < n; i++) { m = Mathf.Max(m, Samples[i].Distance); mono[i] = m; }
            }
            if (d < mono[0] || d > mono[n - 1]) return -1f;
            int lo = 0, hi = n - 1;
            while (hi - lo > 1)
            {
                int mid = (lo + hi) / 2;
                if (mono[mid] <= d) lo = mid; else hi = mid;
            }
            float span = mono[hi] - mono[lo];
            float u = span > 0.001f ? Mathf.Clamp01((d - mono[lo]) / span) : 0f;
            return (lo + u) / Hz;
        }

        // ---------------- saving ----------------

        public static string PathFor(LevelId level, CarModel car, int laps)
        {
            return Path.Combine(Application.persistentDataPath, $"DuskDrift_Ghost_{level}_{car}_{laps}.bin");
        }

        public void Save(string path)
        {
            try
            {
                using (var w = new BinaryWriter(File.Create(path)))
                {
                    w.Write(Magic); w.Write(Version);
                    w.Write(Laps); w.Write(FinishTime);
                    w.Write(LapTimes.Count);
                    foreach (var l in LapTimes) w.Write(l);
                    w.Write(Samples.Count);
                    foreach (var s in Samples)
                    {
                        w.Write(s.Distance); w.Write(s.X); w.Write(s.Lean); w.Write(s.Air); w.Write(s.Bump); w.Write(s.SpinAngle); w.Write(s.Flags);
                    }
                }
            }
            catch (Exception e) { Debug.LogWarning("DuskDrift: could not save ghost: " + e.Message); }
        }

        public static GhostRun Load(string path)
        {
            try
            {
                if (!File.Exists(path)) return null;
                using (var r = new BinaryReader(File.OpenRead(path)))
                {
                    if (r.ReadInt32() != Magic || r.ReadInt32() != Version) return null;
                    var run = new GhostRun { Laps = r.ReadInt32(), FinishTime = r.ReadSingle() };
                    int laps = r.ReadInt32();
                    if (laps < 0 || laps > 100) return null;
                    for (int i = 0; i < laps; i++) run.LapTimes.Add(r.ReadSingle());
                    int n = r.ReadInt32();
                    if (n < 2 || n > 1000000) return null;
                    for (int i = 0; i < n; i++)
                        run.Samples.Add(new Sample
                        {
                            Distance = r.ReadSingle(), X = r.ReadSingle(), Lean = r.ReadSingle(), Air = r.ReadSingle(),
                            Bump = r.ReadSingle(), SpinAngle = r.ReadSingle(), Flags = r.ReadByte()
                        });
                    return run;
                }
            }
            catch (Exception e) { Debug.LogWarning("DuskDrift: could not load ghost: " + e.Message); return null; }
        }
    }
}
