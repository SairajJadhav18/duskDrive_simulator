using System;
using UnityEngine;

namespace DuskDrift
{
    /// <summary>
    /// Builds every sound from maths at start-up, so the game needs no audio files and has no licence to worry about.
    /// Loops (engine, tyre squeal, gravel, boost) are made to join seamlessly; the music is a small step sequencer.
    /// Everything is mono at 22 kHz, which suits the chunky retro sound and keeps memory small.
    /// </summary>
    public static class Synth
    {
        public const int Rate = 22050;

        static float Midi(float note) => 440f * Mathf.Pow(2f, (note - 69f) / 12f);
        const float TwoPi = 6.2831853f;

        public static AudioClip ToClip(string name, float[] data, bool normalize = true, float peak = 0.9f)
        {
            if (normalize)
            {
                float m = 0.0001f;
                for (int i = 0; i < data.Length; i++) m = Mathf.Max(m, Mathf.Abs(data[i]));
                float g = peak / m;
                for (int i = 0; i < data.Length; i++) data[i] *= g;
            }
            var clip = AudioClip.Create(name, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        // ------------------------------------------------------------------ loops

        /// <summary>Engine: a stack of harmonics of a 60 Hz note, one second long, so it loops cleanly at any pitch.</summary>
        public static float[] EngineLoop()
        {
            int n = Rate;
            var d = new float[n];
            var rng = new System.Random(11);
            const int harmonics = 26;
            for (int h = 1; h <= harmonics; h++)
            {
                float amp = 1f / Mathf.Pow(h, 0.85f) * (0.55f + 0.45f * (float)rng.NextDouble());
                if (h % 2 == 0) amp *= 1.15f;                       // a burbly, firing-order feel
                if (h > 14) amp *= 0.6f;
                float ph = (float)rng.NextDouble() * TwoPi;
                float w = TwoPi * 60f * h / Rate;
                for (int i = 0; i < n; i++) d[i] += amp * Mathf.Sin(w * i + ph);
            }
            // a slow cylinder-pulse wobble (15 Hz divides the loop exactly) and some grit
            for (int i = 0; i < n; i++)
            {
                float pulse = 0.75f + 0.25f * Mathf.Sin(TwoPi * 15f * i / n * (n / (float)Rate));
                float x = d[i] * pulse * 0.22f;
                d[i] = (float)Math.Tanh(x * 2.4f);
            }
            return d;
        }

        /// <summary>Filtered noise that loops: filter it twice round the buffer so the end meets the start.</summary>
        static float[] NoiseLoop(int n, int seed, float lowpass, float highpass)
        {
            var rng = new System.Random(seed);
            var d = new float[n];
            for (int i = 0; i < n; i++) d[i] = (float)(rng.NextDouble() * 2.0 - 1.0);
            float lp = 0f, hp = 0f;
            for (int pass = 0; pass < 2; pass++)
                for (int i = 0; i < n; i++)
                {
                    lp += (d[i] - lp) * lowpass;
                    hp += (lp - hp) * highpass;
                    d[i] = lp - hp;
                }
            return d;
        }

        /// <summary>Tyre squeal: a few sliding whistles plus a band of noise.</summary>
        public static float[] SquealLoop()
        {
            int n = Rate;
            var d = NoiseLoop(n, 5, 0.55f, 0.18f);
            float[] freqs = { 1480f, 1873f, 2310f, 3050f };
            float[] amps = { 0.5f, 0.45f, 0.3f, 0.18f };
            for (int f = 0; f < freqs.Length; f++)
                for (int i = 0; i < n; i++)
                {
                    // slow integer-cycle wobble keeps it seamless
                    float wob = 1f + 0.015f * Mathf.Sin(TwoPi * (f + 2) * i / n);
                    d[i] += amps[f] * Mathf.Sin(TwoPi * freqs[f] * wob * i / Rate) * (0.7f + 0.3f * Mathf.Sin(TwoPi * (f + 1) * i / n));
                }
            return Seamless(d, 1500);
        }

        /// <summary>Make a loop join cleanly: blend the last fade samples into the start and drop them from the end.</summary>
        static float[] Seamless(float[] d, int fade)
        {
            int n = d.Length - fade;
            var o = new float[n];
            Array.Copy(d, o, n);
            for (int i = 0; i < fade; i++)
            {
                float u = i / (float)fade;
                o[i] = d[n + i] * (1f - u) + d[i] * u;
            }
            return o;
        }

        public static float[] GravelLoop() => NoiseLoop(Rate, 9, 0.22f, 0.02f);

        public static float[] WhooshLoop()
        {
            int n = Rate;
            var d = NoiseLoop(n, 21, 0.12f, 0.01f);
            for (int i = 0; i < n; i++) d[i] *= 0.8f + 0.2f * Mathf.Sin(TwoPi * 7f * i / n);
            return d;
        }

        // ------------------------------------------------------------------ one-shots

        static float Env(float t, float len, float attack = 0.004f)
        {
            if (t < 0f || t > len) return 0f;
            float a = Mathf.Clamp01(t / attack);
            float r = 1f - t / len;
            return a * r * r;
        }

        static float Square(float phase) => Mathf.Sin(phase) + 0.33f * Mathf.Sin(3f * phase) + 0.2f * Mathf.Sin(5f * phase) + 0.14f * Mathf.Sin(7f * phase);

        /// <summary>One or more notes in a row; each plays len seconds with a plucked decay.</summary>
        public static float[] Notes(float[] midi, float step, float len, float tail = 0.1f, bool square = true)
        {
            int n = Mathf.CeilToInt((step * (midi.Length - 1) + len + tail) * Rate);
            var d = new float[n];
            for (int k = 0; k < midi.Length; k++)
            {
                float f = Midi(midi[k]);
                int start = Mathf.RoundToInt(k * step * Rate);
                for (int i = 0; start + i < n; i++)
                {
                    float t = i / (float)Rate;
                    float e = Env(t, len + tail);
                    if (t > len + tail) break;
                    float ph = TwoPi * f * t;
                    d[start + i] += (square ? Square(ph) * 0.35f : Mathf.Sin(ph)) * e;
                }
            }
            return d;
        }

        public static float[] Beep(float freq, float len)
        {
            int n = Mathf.CeilToInt(len * Rate);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float fade = Mathf.Clamp01(t / 0.004f) * Mathf.Clamp01((len - t) / 0.03f);
                d[i] = Mathf.Sin(TwoPi * freq * t) * fade + 0.25f * Mathf.Sin(TwoPi * freq * 2f * t) * fade;
            }
            return d;
        }

        public static float[] Thud()
        {
            int n = Mathf.CeilToInt(0.45f * Rate);
            var d = new float[n];
            var rng = new System.Random(3);
            float ph = 0f, lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float f = 38f + 110f * Mathf.Exp(-t * 16f);
                ph += TwoPi * f / Rate;
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += (noise - lp) * 0.3f;
                d[i] = (Mathf.Sin(ph) * Mathf.Exp(-t * 7f) + lp * 0.5f * Mathf.Exp(-t * 22f)) * Mathf.Clamp01(t / 0.002f);
            }
            return d;
        }

        public static float[] Sweep(float from, float to, float len, float noise = 0f, float vibrato = 0f)
        {
            int n = Mathf.CeilToInt(len * Rate);
            var d = new float[n];
            var rng = new System.Random(8);
            float ph = 0f, lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate, u = t / len;
                float f = Mathf.Lerp(from, to, u * u * (3f - 2f * u)) * (1f + vibrato * Mathf.Sin(TwoPi * 30f * t));
                ph += TwoPi * f / Rate;
                float nz = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += (nz - lp) * 0.25f;
                float e = Mathf.Clamp01(t / 0.02f) * Mathf.Clamp01((len - t) / (len * 0.4f));
                d[i] = (Square(ph) * 0.3f + lp * noise) * e;
            }
            return d;
        }

        public static float[] Skid()
        {
            var d = SquealLoop();
            int n = Mathf.CeilToInt(0.7f * Rate);
            var o = new float[n];
            for (int i = 0; i < n; i++) o[i] = d[i] * Mathf.Clamp01(i / (0.02f * Rate)) * Mathf.Clamp01((n - i) / (0.35f * Rate));
            return o;
        }

        public static float[] Deny()
        {
            int n = Mathf.CeilToInt(0.22f * Rate);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float f = t < 0.1f ? 160f : 120f;
                d[i] = Square(TwoPi * f * t) * 0.35f * Mathf.Clamp01((0.22f - t) / 0.05f);
            }
            return d;
        }

        // ------------------------------------------------------------------ music

        /// <summary>
        /// One tune. Everything is fast and major-leaning: four-on-the-floor kick, offbeat hats, snare on 2 and 4,
        /// an octave-pumping bass, bright detuned-saw chords that duck on every kick, and a lead on top.
        /// </summary>
        public class Style
        {
            public string name;
            public float bpm;
            public float rootMidi;            // key centre (bass sits an octave or two below)
            public int[][] chords;            // semitones above root, one chord per bar
            public int[] scale;               // for melodies
            public int drums;                 // 0 light (hats only), 1 four-on-floor, 2 breakbeat-ish, 3 full drive with extra hats
            public int bassPattern;           // 0 octave pump 8ths, 1 syncopated 16ths, 2 gallop, 3 root 8ths
            public int leadPattern;           // 0 arpeggio 16ths, 1 melody, 2 hook (call and answer)
            public float leadGain = 1f, padGain = 1f, bassGain = 1f, drumGain = 1f;
            public int seed;
        }

        static float Saw(float phase, int harmonics)
        {
            float v = 0f;
            for (int h = 1; h <= harmonics; h++) v += Mathf.Sin(phase * h) / h;
            return v * 0.6f;
        }

        // kinds: 0 bass (saw, quick decay), 1 pad (detuned saws), 2 lead pluck (pulse), 3 lead sustained (saw, vibrato), 4 stab
        static void AddNote(float[] buf, float startSec, float lenSec, float midi, float amp, int kind)
        {
            float f = Midi(midi);
            int s = Mathf.RoundToInt(startSec * Rate);
            int count = Mathf.RoundToInt((lenSec + 0.1f) * Rate);
            int harm = Mathf.Max(2, Mathf.Min(9, Mathf.FloorToInt(9000f / f)));
            for (int i = 0; i < count; i++)
            {
                int bi = s + i;
                if (bi >= buf.Length || bi < 0) continue;
                float t = i / (float)Rate;
                float e, v;
                switch (kind)
                {
                    case 0:
                        e = Mathf.Clamp01(t / 0.003f) * (0.55f + 0.45f * Mathf.Exp(-t * 9f)) * Mathf.Clamp01((lenSec + 0.03f - t) / 0.03f);
                        v = Saw(TwoPi * f * t, Mathf.Min(harm, 5)) + 0.5f * Mathf.Sin(TwoPi * f * 0.5f * t);
                        break;
                    case 1:
                        e = Mathf.Clamp01(t / 0.03f) * Mathf.Clamp01((lenSec + 0.06f - t) / 0.08f);
                        v = Saw(TwoPi * f * 0.997f * t, harm) + Saw(TwoPi * f * 1.003f * t + 1.3f, harm) + Saw(TwoPi * f * t + 2.1f, harm);
                        v *= 0.4f;
                        break;
                    case 2:
                        e = Mathf.Clamp01(t / 0.002f) * Mathf.Exp(-t * 8f);
                        v = Square(TwoPi * f * t) * 0.8f;
                        break;
                    case 3:
                        e = Mathf.Clamp01(t / 0.015f) * Mathf.Clamp01((lenSec + 0.05f - t) / 0.06f);
                        v = Saw(TwoPi * f * (1f + 0.003f * Mathf.Sin(TwoPi * 6f * t) * Mathf.Clamp01(t / 0.2f)) * t, harm) + 0.5f * Saw(TwoPi * f * 1.004f * t, harm);
                        break;
                    default:
                        e = Mathf.Clamp01(t / 0.002f) * Mathf.Exp(-t * 14f);
                        v = Saw(TwoPi * f * t, harm) + Saw(TwoPi * f * 1.005f * t, harm);
                        break;
                }
                buf[bi] += v * e * amp;
            }
        }

        static void AddKick(float[] buf, float startSec, float amp)
        {
            int s = Mathf.RoundToInt(startSec * Rate);
            float ph = 0f;
            for (int i = 0; i < Rate / 4 && s + i < buf.Length; i++)
            {
                float t = i / (float)Rate;
                ph += TwoPi * (46f + 150f * Mathf.Exp(-t * 32f)) / Rate;
                buf[s + i] += (Mathf.Sin(ph) * Mathf.Exp(-t * 12f) + 0.35f * Mathf.Exp(-t * 90f) * Mathf.Sin(ph * 4f)) * amp;
            }
        }

        static void AddNoiseHit(float[] buf, float startSec, float len, float amp, float bright, System.Random rng)
        {
            // bright above 0.6 = hi-hat (noise with the lows removed); below = snare/clap (noise plus a short body tone)
            int s = Mathf.RoundToInt(startSec * Rate);
            int count = Mathf.RoundToInt(len * Rate);
            float lp = 0f;
            for (int i = 0; i < count && s + i < buf.Length; i++)
            {
                float t = i / (float)Rate;
                float nz = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += (nz - lp) * 0.12f;
                float v = bright > 0.6f ? nz - lp : nz * 0.8f + Mathf.Sin(TwoPi * 200f * t) * 0.45f;
                buf[s + i] += v * Mathf.Exp(-t * (6f / len)) * amp;
            }
        }

        /// <summary>Renders a seamless loop of the given number of bars (the chord list repeats).</summary>
        public static float[] Music(Style st, int bars = 8)
        {
            float beat = 60f / st.bpm, bar = beat * 4f, six = beat / 4f;
            int n = Mathf.RoundToInt(bar * bars * Rate);
            var buf = new float[n];          // everything except the pads
            var pad = new float[n];
            var duck = new float[n];         // 0..1 gain for the pads, dipping on each kick
            for (int i = 0; i < n; i++) duck[i] = 1f;
            var rng = new System.Random(st.seed);
            var noiseRng = new System.Random(st.seed + 1);
            float dg = st.drumGain;

            for (int b = 0; b < bars; b++)
            {
                var chord = st.chords[b % st.chords.Length];
                float t0 = b * bar;
                float root = st.rootMidi + chord[0];
                bool lastBar = b == bars - 1;

                // pad: the chord, held, an octave up
                for (int c = 0; c < chord.Length; c++) AddNote(pad, t0, bar * 0.98f, st.rootMidi + chord[c] + 12, 0.075f * st.padGain, 1);

                // bass
                switch (st.bassPattern)
                {
                    case 0:     // octave pump: low, high, low, high...
                        for (int i = 0; i < 8; i++) AddNote(buf, t0 + i * beat / 2f, beat * 0.42f, root - 12 + (i % 2 == 1 ? 12 : 0), 0.26f * st.bassGain, 0);
                        break;
                    case 1:     // syncopated 16ths
                        {
                            int[] hits = { 0, 2, 3, 6, 8, 10, 11, 14 };
                            foreach (int h in hits) AddNote(buf, t0 + h * six, six * 1.6f, root - 12 + (h == 6 || h == 14 ? 7 : (h == 3 || h == 11 ? 12 : 0)), 0.26f * st.bassGain, 0);
                        }
                        break;
                    case 2:     // gallop
                        for (int q = 0; q < 4; q++)
                        {
                            AddNote(buf, t0 + q * beat, six * 1.7f, root - 12, 0.26f * st.bassGain, 0);
                            AddNote(buf, t0 + q * beat + six * 2f, six * 0.9f, root - 12, 0.22f * st.bassGain, 0);
                            AddNote(buf, t0 + q * beat + six * 3f, six * 0.9f, root - 12 + (q % 2 == 1 ? 7 : 12), 0.22f * st.bassGain, 0);
                        }
                        break;
                    default:
                        for (int i = 0; i < 8; i++) AddNote(buf, t0 + i * beat / 2f, beat * 0.4f, root - 12, 0.27f * st.bassGain, 0);
                        break;
                }

                // chord stabs on the off-beats give the push forward
                if (st.drums >= 1)
                    for (int q = 0; q < 4; q++)
                        for (int c = 0; c < chord.Length; c++)
                            AddNote(buf, t0 + q * beat + beat * 0.5f, beat * 0.18f, st.rootMidi + chord[c] + 24, 0.035f * st.padGain, 4);

                // lead
                switch (st.leadPattern)
                {
                    case 0:
                        {
                            int[] shape = { 0, 1, 2, 1, 0, 2, 1, 2, 0, 1, 2, 1, 2, 1, 0, 1 };
                            for (int i = 0; i < 16; i++)
                            {
                                int ci = shape[i] % chord.Length;
                                float m = st.rootMidi + chord[ci] + 24 + (i >= 8 && i % 4 == 0 ? 12 : 0);
                                AddNote(buf, t0 + i * six, six * 0.85f, m, 0.07f * st.leadGain, 2);
                            }
                        }
                        break;
                    case 1:
                        {
                            float tt = 0f;
                            while (tt < 3.99f)
                            {
                                float[] lens = { 0.5f, 0.5f, 0.75f, 0.25f, 1f };
                                float l = lens[rng.Next(lens.Length)];
                                if (rng.NextDouble() < 0.12) { tt += l; continue; }
                                int deg = rng.Next(st.scale.Length);
                                float m = st.rootMidi + st.scale[deg] + 24;
                                AddNote(buf, t0 + tt * beat, Mathf.Min(l, 4f - tt) * beat * 0.85f, m, 0.085f * st.leadGain, 3);
                                tt += l;
                            }
                        }
                        break;
                    default:    // a hook: a short phrase in bar 1 of every two, answered a step up
                        {
                            int[] steps = { 0, 2, 4, 2, 5, 4, 2, 0 };
                            int shift = b % 2 == 1 ? 1 : 0;
                            for (int i = 0; i < 8; i++)
                            {
                                int deg = (steps[i] + shift) % st.scale.Length;
                                float m = st.rootMidi + st.scale[deg] + 24;
                                float len = i == 3 || i == 7 ? 1.4f : 0.9f;
                                AddNote(buf, t0 + i * beat * 0.5f, beat * 0.5f * len, m, 0.085f * st.leadGain, 3);
                            }
                        }
                        break;
                }

                // drums
                for (int q = 0; q < 4; q++)
                {
                    float tb = t0 + q * beat;
                    bool kick = st.drums != 0 && (st.drums != 2 || q == 0 || q == 2 || (q == 3 && b % 2 == 1));
                    if (kick) AddKick(buf, tb, 0.5f * dg);
                    if (kick) MarkDuck(duck, tb, beat);
                    if (st.drums == 2 && q == 2) { AddKick(buf, tb + beat * 0.75f, 0.4f * dg); MarkDuck(duck, tb + beat * 0.75f, beat * 0.5f); }
                    if (st.drums != 0 && (q == 1 || q == 3)) AddNoiseHit(buf, tb, 0.16f, 0.30f * dg, 0.5f, noiseRng);
                    AddNoiseHit(buf, tb + beat * 0.5f, 0.05f, 0.15f * dg, 0.85f, noiseRng);
                    if (st.drums == 0 || st.drums == 3)
                    {
                        AddNoiseHit(buf, tb, 0.03f, 0.08f * dg, 0.85f, noiseRng);
                        AddNoiseHit(buf, tb + beat * 0.25f, 0.03f, 0.06f * dg, 0.85f, noiseRng);
                        AddNoiseHit(buf, tb + beat * 0.75f, 0.03f, 0.06f * dg, 0.85f, noiseRng);
                    }
                }
                // fill into the loop point so it keeps its energy
                if (lastBar && st.drums != 0)
                    for (int i = 0; i < 4; i++) AddNoiseHit(buf, t0 + beat * 3f + i * six, 0.08f, (0.16f + i * 0.05f) * dg, 0.5f, noiseRng);
            }

            var mix = new float[n];
            for (int i = 0; i < n; i++) mix[i] = buf[i] + pad[i] * duck[i];

            // a short bright echo, wrapped so the loop tail meets the head, then a soft limiter
            int delay = Mathf.RoundToInt(beat * 0.75f * Rate);
            var echoed = new float[n];
            for (int i = 0; i < n; i++) echoed[i] = mix[i] + 0.2f * mix[(i - delay + n) % n];
            for (int i = 0; i < n; i++) echoed[i] = (float)Math.Tanh(echoed[i] * 1.6f) * 0.85f;
            return echoed;
        }

        /// <summary>Dip the pad gain right after a kick and let it swell back: the classic pumping feel.</summary>
        static void MarkDuck(float[] duck, float startSec, float spanSec)
        {
            int s = Mathf.RoundToInt(startSec * Rate);
            int len = Mathf.RoundToInt(Mathf.Min(spanSec, 0.3f) * Rate);
            for (int i = 0; i < len && s + i < duck.Length; i++)
            {
                float u = i / (float)len;
                duck[s + i] = Mathf.Min(duck[s + i], 0.25f + 0.75f * u * u);
            }
        }

        // Intro and menus: bright, fast, hopeful (C major, I-V-vi-IV)
        public static readonly Style MenuStyle = new Style
        {
            name = "menu", bpm = 138, rootMidi = 48,
            chords = new[] { new[] { 0, 4, 7 }, new[] { 7, 11, 14 }, new[] { 9, 12, 16 }, new[] { 5, 9, 12 } },
            scale = new[] { 0, 2, 4, 5, 7, 9, 11, 12 }, drums = 1, bassPattern = 0, leadPattern = 2, leadGain = 1.1f, seed = 41
        };

        // Sunset Beach: sunny synthwave in A major
        public static readonly Style BeachStyle = new Style
        {
            name = "beach", bpm = 148, rootMidi = 45,
            chords = new[] { new[] { 0, 4, 7 }, new[] { 7, 11, 14 }, new[] { 9, 12, 16 }, new[] { 5, 9, 12 } },
            scale = new[] { 0, 2, 4, 7, 9, 11, 12, 14 }, drums = 3, bassPattern = 0, leadPattern = 0, seed = 7
        };

        // Golden Dunes: hot and bouncy, D mixolydian
        public static readonly Style DunesStyle = new Style
        {
            name = "dunes", bpm = 144, rootMidi = 50,
            chords = new[] { new[] { 0, 4, 7 }, new[] { 10, 14, 17 }, new[] { 5, 9, 12 }, new[] { 0, 4, 7 } },
            scale = new[] { 0, 2, 4, 5, 7, 9, 10, 12 }, drums = 2, bassPattern = 1, leadPattern = 1, leadGain = 1.1f, seed = 23
        };

        // Endless Castle: the big finale, relentless but heroic (E minor with a major lift)
        public static readonly Style CastleStyle = new Style
        {
            name = "castle", bpm = 158, rootMidi = 40,
            chords = new[] { new[] { 0, 3, 7 }, new[] { 8, 12, 15 }, new[] { 3, 7, 10 }, new[] { 10, 14, 17 } },
            scale = new[] { 0, 2, 3, 5, 7, 8, 10, 12 }, drums = 3, bassPattern = 2, leadPattern = 2, bassGain = 1.05f, leadGain = 1.1f, seed = 61
        };
    }
}
