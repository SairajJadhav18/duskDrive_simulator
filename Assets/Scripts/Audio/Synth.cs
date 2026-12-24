using System;
using System.Collections.Generic;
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
            public int[] extraA, extraB, snareB, ghost;   // extra kicks (on top of four-on-the-floor), the second-bar snare pattern, ghost snares
            public bool minor3, flat6, flat7;     // bends the shared riff to this tune's mode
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
            int count = Mathf.RoundToInt((lenSec + (kind == 6 ? 0.5f : 0.1f)) * Rate);
            int harm = Mathf.Max(2, Mathf.Min(kind == 1 || kind == 4 ? 5 : 8, Mathf.FloorToInt(9000f / f)));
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
                    case 5:     // sax: breathy attack, late vibrato, warm saw with few highs
                        {
                            e = Mathf.Clamp01(t / 0.03f) * Mathf.Clamp01((lenSec + 0.04f - t) / 0.06f) * (0.8f + 0.2f * Mathf.Exp(-t * 6f));
                            float vib = 1f + 0.006f * Mathf.Sin(TwoPi * 5.2f * t) * Mathf.Clamp01((t - 0.12f) / 0.25f);
                            float breath = Mathf.Sin(i * 12.9898f) * 43758.5453f; breath -= Mathf.Floor(breath);
                            v = Saw(TwoPi * f * vib * t, Mathf.Min(harm, 6)) * 0.9f + (breath - 0.5f) * 0.12f * Mathf.Exp(-t * 9f);
                        }
                        break;
                    case 6:     // electric piano: a bell-like FM tone that decays
                        {
                            float ph = TwoPi * f * t;
                            e = Mathf.Clamp01(t / 0.003f) * Mathf.Exp(-t * 3.2f) * Mathf.Clamp01((lenSec + 0.25f - t) / 0.1f);
                            v = Mathf.Sin(ph + 2.2f * Mathf.Exp(-t * 6f) * Mathf.Sin(ph)) + 0.15f * Mathf.Sin(ph * 14f) * Mathf.Exp(-t * 30f);
                        }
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
                ph += TwoPi * (44f + 170f * Mathf.Exp(-t * 30f)) / Rate;
                buf[s + i] += (Mathf.Sin(ph) * Mathf.Exp(-t * 9f) + 0.35f * Mathf.Exp(-t * 90f) * Mathf.Sin(ph * 4f)) * amp;
            }
        }

        static void AddNoiseHit(float[] buf, float startSec, float len, float amp, float bright, System.Random rng)
        {
            // bright above 0.6 = hi-hat (noise with the lows removed); below = snare/clap (noise plus a short body tone)
            int s = Mathf.RoundToInt(startSec * Rate);
            int count = Mathf.RoundToInt(len * Rate);
            float lp = 0f, hi = 0f;
            for (int i = 0; i < count && s + i < buf.Length; i++)
            {
                float t = i / (float)Rate;
                float nz = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += (nz - lp) * 0.12f;
                hi += (nz - hi) * 0.38f;                         // roll the very top off so hats never pierce
                float v = bright > 0.6f ? (hi - lp) * 0.8f : nz * 0.6f + Mathf.Sin(TwoPi * 200f * t) * 0.5f;
                buf[s + i] += v * Mathf.Exp(-t * (6f / len)) * amp;
            }
        }

        static void AddTom(float[] buf, float startSec, float freq, float amp)
        {
            int s0 = Mathf.RoundToInt(startSec * Rate);
            float ph = 0f;
            for (int i = 0; i < Rate / 3 && s0 + i < buf.Length; i++)
            {
                float t = i / (float)Rate;
                ph += TwoPi * (freq * (1f + 0.5f * Mathf.Exp(-t * 25f))) / Rate;
                buf[s0 + i] += Mathf.Sin(ph) * Mathf.Exp(-t * 11f) * amp;
            }
        }

        static void AddClap(float[] buf, float startSec, float amp, System.Random rng)
        {
            // three quick noise bursts then a short tail: the layered clap on 2 and 4
            AddNoiseHit(buf, startSec, 0.02f, amp * 0.8f, 0.5f, rng);
            AddNoiseHit(buf, startSec + 0.011f, 0.02f, amp * 0.8f, 0.5f, rng);
            AddNoiseHit(buf, startSec + 0.024f, 0.18f, amp, 0.5f, rng);
        }

        static void AddCrash(float[] buf, float startSec, float amp, System.Random rng, float len = 1.2f)
        {
            int s = Mathf.RoundToInt(startSec * Rate);
            int count = Mathf.RoundToInt(len * Rate);
            float lp = 0f, hiC = 0f;
            for (int i = 0; i < count && s + i < buf.Length; i++)
            {
                float t = i / (float)Rate;
                float nz = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += (nz - lp) * 0.08f;
                hiC += (nz - hiC) * 0.4f;
                buf[s + i] += (hiC - lp) * Mathf.Exp(-t * 5f) * amp;
            }
        }

        /// <summary>A rising noise sweep (the build-up riser): louder and brighter towards the end.</summary>
        static void AddRiser(float[] buf, float startSec, float lenSec, float amp, System.Random rng)
        {
            int s = Mathf.RoundToInt(startSec * Rate);
            int count = Mathf.RoundToInt(lenSec * Rate);
            float lp = 0f, ph = 0f;
            for (int i = 0; i < count && s + i < buf.Length; i++)
            {
                float u = i / (float)count;
                float nz = (float)(rng.NextDouble() * 2.0 - 1.0);
                float k = 0.03f + 0.22f * u * u;          // calmer top end: it rises, it doesn't screech
                lp += (nz - lp) * k;
                ph += TwoPi * (200f + 1800f * u * u) / Rate;
                buf[s + i] += (lp * 0.8f + Mathf.Sin(ph) * 0.12f * u) * (0.15f + 0.85f * u * u) * amp;
            }
        }

        // The shared sax riff, two bars of 16ths: {start, semitones above the key, length}. Bent to each mode by the style flags.
        static readonly int[][] Riff =
        {
            new[] { 0, 7, 2 }, new[] { 2, 9, 1 }, new[] { 3, 7, 1 }, new[] { 4, 4, 4 }, new[] { 8, 7, 2 }, new[] { 10, 12, 2 }, new[] { 12, 11, 2 }, new[] { 14, 7, 2 },
            new[] { 16, 9, 2 }, new[] { 18, 12, 1 }, new[] { 19, 9, 1 }, new[] { 20, 7, 4 }, new[] { 24, 4, 2 }, new[] { 26, 7, 2 }, new[] { 28, 2, 3 }, new[] { 31, 4, 1 },
        };

        static float RiffNote(Style st, int semis)
        {
            int oct = semis / 12, pc = semis % 12;
            if (st.minor3 && pc == 4) pc = 3;
            if (st.flat6 && pc == 9) pc = 8;
            if (st.flat7 && pc == 11) pc = 10;
            return st.rootMidi + 24 + oct * 12 + pc;
        }

        /// <summary>Time of a 16th note in a bar, with a light swing: every second eighth note lands a little late.</summary>
        static float Swung(float t0, int i16, float beat) => t0 + i16 * beat / 4f + ((i16 / 2) % 2 == 1 ? beat * 0.09f : 0f);

        static bool Has(int[] steps, int i) { if (steps == null) return false; for (int k = 0; k < steps.Length; k++) if (steps[k] == i) return true; return false; }

        /// <summary>Kick on this 16th step? Always on the beat, plus the style's syncopated extras (set A on even bars, B on odd bars).</summary>
        static bool KickAt(Style st, int bar, int i) => i % 4 == 0 || Has(bar % 2 == 0 ? st.extraA : st.extraB, i);

        /// <summary>
        /// Renders a seamless EDM loop, 16 bars by default: 4 bars of intro groove, 4 bars of build-up (snare roll
        /// that doubles in speed, riser, kick dropping out), then 8 bars of drop (huge pumping chords, rolling bass,
        /// clap layers, open hats, a big doubled lead) with a crash on the drop.
        /// </summary>
        public static float[] Music(Style st, int bars = 20)
        {
            float beat = 60f / st.bpm, bar = beat * 4f, six = beat / 4f;
            int n = Mathf.RoundToInt(bar * bars * Rate);
            var buf = new float[n];          // everything except the pads
            var pad = new float[n];
            var lead = new float[n];         // sax and electric piano: the notes that get reverb
            var duck = new float[n];         // 0..1 gain for the pads, dipping on each kick
            for (int i = 0; i < n; i++) duck[i] = 1f;
            var rng = new System.Random(st.seed);
            var noiseRng = new System.Random(st.seed + 1);
            float dg = st.drumGain;
            const int sect = 4;              // bars per section

            for (int b = 0; b < bars; b++)
            {
                var chord = st.chords[b % st.chords.Length];
                float t0 = b * bar;
                float root = st.rootMidi + chord[0];
                // layout: bars 0-3 intro, 4-7 build-up, 8-11 first drop, 12-13 the slow-motion break, 14-19 second drop
                int section = b < 4 ? 0 : b < 8 ? 1 : b < 12 ? 2 : b < 14 ? 4 : 3;
                bool brk = section == 4;
                bool drop = section == 2 || section == 3;
                int barInSection = section == 3 ? b - 14 : section == 4 ? b - 12 : b % sect;
                bool lastBar = b == bars - 1;
                bool buildLast = section == 1 && barInSection == sect - 1;

                // pads: the chord, held; thinner before the drop, full and pumping in it
                float padAmp = section == 0 ? 0.05f : section == 1 ? 0.06f + 0.03f * barInSection / (float)sect : brk ? 0.10f : 0.11f;
                for (int c = 0; c < chord.Length; c++) AddNote(pad, t0, bar * 0.98f, st.rootMidi + chord[c] + 12, padAmp * st.padGain, 1);

                // bass: the pattern in the intro and build, a rolling offbeat bass in the drop, long soft notes in the break
                if (brk)
                {
                    AddNote(buf, t0, bar * 0.48f, root - 12, 0.26f * st.bassGain, 0);
                    AddNote(buf, t0 + bar * 0.5f, bar * 0.46f, root - 12 + (b % 2 == 1 ? 7 : 0), 0.22f * st.bassGain, 0);
                }
                else if (drop)
                {
                    for (int i = 0; i < 16; i++)
                    {
                        if (KickAt(st, b, i)) continue;     // leave room for the kick
                        AddNote(buf, t0 + i * six, six * 0.9f, root - 12 + (i % 8 == 6 ? 12 : 0), 0.28f * st.bassGain, 0);
                    }
                    AddNote(buf, t0, six * 1.6f, root - 24, 0.3f * st.bassGain, 0);      // sub thump under the kick
                }
                else
                {
                    switch (st.bassPattern)
                    {
                        case 0:
                            for (int i = 0; i < 8; i++) AddNote(buf, t0 + i * beat / 2f, beat * 0.42f, root - 12 + (i % 2 == 1 ? 12 : 0), 0.24f * st.bassGain, 0);
                            break;
                        case 1:
                            {
                                int[] hits = { 0, 2, 3, 6, 8, 10, 11, 14 };
                                foreach (int h in hits) AddNote(buf, t0 + h * six, six * 1.6f, root - 12 + (h == 6 || h == 14 ? 7 : (h == 3 || h == 11 ? 12 : 0)), 0.24f * st.bassGain, 0);
                            }
                            break;
                        default:
                            for (int q = 0; q < 4; q++)
                            {
                                AddNote(buf, t0 + q * beat, six * 1.7f, root - 12, 0.24f * st.bassGain, 0);
                                AddNote(buf, t0 + q * beat + six * 2f, six * 0.9f, root - 12, 0.2f * st.bassGain, 0);
                                AddNote(buf, t0 + q * beat + six * 3f, six * 0.9f, root - 12 + (q % 2 == 1 ? 7 : 12), 0.2f * st.bassGain, 0);
                            }
                            break;
                    }
                }

                // off-beat chord stabs: always, but louder in the drop
                float stab = brk ? 0.0f : (drop ? 0.05f : 0.03f);
                for (int q = 0; q < 4; q++)
                    for (int c = 0; c < chord.Length; c++)
                        AddNote(buf, t0 + q * beat + beat * 0.5f, beat * 0.2f, st.rootMidi + chord[c] + 24, stab * st.padGain, 4);

                // jazz colour: a swung electric-piano comp on the chord's 7ths and 9ths
                float epAmp = brk ? 0.08f : (drop ? 0.055f : 0.035f);
                foreach (int p in new[] { 0, 6, 10, 14 })
                    for (int c = 0; c < chord.Length; c++)
                        AddNote(lead, Swung(t0, p, beat), beat * 0.6f, st.rootMidi + chord[c] + 24 - (c > 2 ? 12 : 0), epAmp * st.padGain, 6);

                // lead: an arpeggio through the intro, silent in the build (the riser takes over), a big hook in the drop
                if (section == 0)
                {
                    int[] shape = { 0, 1, 2, 1, 0, 2, 1, 2, 0, 1, 2, 1, 2, 1, 0, 1 };
                    for (int i = 0; i < 16; i++)
                    {
                        int ci = shape[i] % chord.Length;
                        AddNote(buf, t0 + i * six, six * 0.85f, st.rootMidi + chord[ci] + 24 + (i >= 8 && i % 4 == 0 ? 12 : 0), 0.05f * st.leadGain, 2);
                    }
                }
                else if (drop || brk)
                {
                    // the sax riff: two bars of line; the second drop doubles it an octave up and ends the phrase differently
                    int half = barInSection % 2;
                    foreach (var r in Riff)
                    {
                        if (r[0] / 16 != half) continue;
                        float m = RiffNote(st, r[1]) + (section == 3 && r[0] >= 28 ? 5 : 0);
                        AddNote(lead, Swung(t0, r[0] % 16, beat), r[2] * six * 0.92f, m, (brk ? 0.085f : 0.10f) * st.leadGain, 5);
                        AddNote(lead, Swung(t0, r[0] % 16, beat), r[2] * six * 0.92f, m + 12, section == 3 ? 0.05f * st.leadGain : 0.025f * st.leadGain, 3);
                    }
                    if (section == 3)       // second drop: a fast arpeggio shimmering above
                        for (int i = 0; i < 16; i++)
                            AddNote(buf, t0 + i * six, six * 0.8f, st.rootMidi + chord[i % chord.Length] + 36, 0.035f * st.leadGain, 2);
                }

                // ----- drums -----
                // The beat stays four-on-the-floor so it keeps its drive; in the drop each tune adds its own syncopated kicks,
                // ghost snares, a second snare pattern on odd bars, a tom fill every 4th bar and a snare roll into the loop point.
                bool fill4 = drop && barInSection % 4 == 3, fill8 = lastBar;
                for (int i = 0; i < 16; i++)
                {
                    float tt = t0 + i * six;
                    bool beatStep = i % 4 == 0;
                    float kickAmp = section == 0 ? 0.42f : (section == 1 ? 0.48f : (beatStep ? 0.62f : 0.5f));
                    bool kick = st.drums != 0 && (brk ? (b == 12 && i == 0) : (beatStep || (drop && KickAt(st, b, i))));
                    if (buildLast && i >= 12) kick = false;          // the gap just before the drop
                    if (fill8 && i >= 12) kick = false;
                    if (kick) { AddKick(buf, tt, kickAmp * dg); MarkDuck(duck, tt, beat); }
                    if (!drop) continue;
                    bool inFill = (fill8 && i >= 8) || (fill4 && i >= 12);
                    if (inFill) continue;
                    var snares = b % 2 == 0 ? new[] { 4, 12 } : (st.snareB ?? new[] { 4, 12 });
                    if (Has(snares, i))
                    {
                        AddNoiseHit(buf, tt, 0.18f, 0.28f * dg, 0.5f, noiseRng);
                        AddClap(buf, tt, 0.24f * dg, noiseRng);
                    }
                    else if (b % 2 == 1 && Has(st.ghost, i)) AddNoiseHit(buf, tt, 0.06f, 0.09f * dg, 0.5f, noiseRng);
                }
                for (int q = 0; q < 4; q++)
                {
                    float tb = t0 + q * beat;
                    // hats: soft and band-limited; open on the swung off-beat in the drop, 16ths added on odd bars
                    if (drop)
                    {
                        AddNoiseHit(buf, tb + beat * (0.5f + 0.09f), (b % 4 == 1) ? 0.14f : 0.07f, 0.11f * dg, 0.85f, noiseRng);
                        AddNoiseHit(buf, tb, 0.03f, 0.05f * dg, 0.85f, noiseRng);
                        if (b % 2 == 1)
                        {
                            AddNoiseHit(buf, tb + beat * 0.25f, 0.025f, 0.035f * dg, 0.85f, noiseRng);
                            AddNoiseHit(buf, tb + beat * 0.75f, 0.025f, 0.035f * dg, 0.85f, noiseRng);
                        }
                    }
                    else if (section == 0)
                    {
                        if (q == 1 || q == 3) AddNoiseHit(buf, tb, 0.16f, 0.22f * dg, 0.5f, noiseRng);
                        AddNoiseHit(buf, tb + beat * (0.5f + 0.09f), 0.05f, 0.09f * dg, 0.85f, noiseRng);
                        AddNoiseHit(buf, tb + beat * 0.25f, 0.025f, 0.035f * dg, 0.85f, noiseRng);
                        AddNoiseHit(buf, tb + beat * 0.75f, 0.025f, 0.035f * dg, 0.85f, noiseRng);
                    }
                }
                if (fill4 && !fill8)
                {
                    float[] toms = { 230f, 190f, 150f, 110f };
                    for (int i = 0; i < 4; i++) AddTom(buf, t0 + (12 + i) * six, toms[i], (0.3f + 0.05f * i) * dg);
                }
                if (brk && b == 13)
                    // snare roll in the second break bar: when the tape speeds back up it rushes into the drop by itself
                    for (int i = 6; i < 16; i++) AddNoiseHit(buf, t0 + i * six, 0.09f, (0.08f + 0.22f * (i - 6) / 10f) * dg, 0.5f, noiseRng);
                if (fill8)
                    for (int i = 8; i < 16; i++) AddNoiseHit(buf, t0 + i * six, 0.08f, (0.1f + 0.22f * (i - 8) / 8f) * dg, 0.5f, noiseRng);
                if (section == 1)
                {
                    // snare roll: quarter notes, then 8ths, then 16ths, then 32nds, louder each bar
                    int hitsPerBar = barInSection == 0 ? 4 : barInSection == 1 ? 8 : barInSection == 2 ? 16 : 32;
                    float ramp = 0.18f + 0.22f * (b - sect) / (float)sect;
                    for (int i = 0; i < hitsPerBar; i++)
                        AddNoiseHit(buf, t0 + i * bar / hitsPerBar, 0.09f, (ramp + 0.15f * i / hitsPerBar) * dg, 0.5f, noiseRng);
                    if (barInSection >= 2) AddRiser(buf, t0, bar, 0.12f, noiseRng);
                }
                // crash and a lead-in kick at the top of each drop; a crash at the second drop too
                if (drop && barInSection == 0)
                {
                    AddCrash(buf, t0, 0.16f * dg, noiseRng, section == 2 ? 1.4f : 1.0f);
                    MarkDuck(duck, t0, beat * 2f);
                }
            }

            var mix = new float[n];
            for (int i = 0; i < n; i++) mix[i] = buf[i] + pad[i] * duck[i] + lead[i];

            // reverb: a light room on the sax, piano and chords all the way through (its tail wraps over the loop point), and a
            // big hall in the slow-motion break that is cut as the second drop hits. Kick, bass, claps and hats stay dry.
            var send = new float[n];
            var breakSend = new float[n];
            int bk0 = bars >= 20 ? Mathf.RoundToInt(12 * bar * Rate) : n, bk1 = bars >= 20 ? Mathf.RoundToInt(14 * bar * Rate) : n;
            for (int i = 0; i < n; i++)
            {
                float x = lead[i] + pad[i] * duck[i] * 0.45f;
                if (i >= bk0 && i < bk1) breakSend[i] = x * 0.75f;
                else send[i] = x * 0.22f;
            }
            var room = Reverb(send, 0.80f, true);
            for (int i = 0; i < n; i++) mix[i] += room[i];
            if (bars >= 20)
            {
                var hall = Reverb(breakSend, 0.90f, false);
                int fade = Mathf.RoundToInt(0.22f * Rate);
                for (int i = bk1; i < n; i++)
                {
                    float g = 1f - Mathf.Clamp01((i - bk1) / (float)fade);   // the tail clears as the drop hits
                    mix[i] += hall[i] * g * g;
                }
                for (int i = 0; i < bk1; i++) mix[i] += hall[i];
            }

            // a short bright echo, wrapped so the loop tail meets the head, then a soft limiter
            int delay = Mathf.RoundToInt(beat * 0.75f * Rate);
            var echoed = new float[n];
            for (int i = 0; i < n; i++) echoed[i] = mix[i] + 0.2f * mix[(i - delay + n) % n];
            for (int i = 0; i < n; i++) echoed[i] = (float)Math.Tanh(echoed[i] * 1.7f) * 0.85f;
            return bars >= 20 ? SlowMo(echoed, Mathf.RoundToInt(12 * bar * Rate), Mathf.RoundToInt(2 * bar * Rate)) : echoed;
        }

        /// <summary>
        /// The slow-motion twist: replaces src[start, start+len) with the same audio played like a tape machine winding down
        /// (pitch and tempo fall together to well under half speed), holding there dreamily with the highs rolled off, then
        /// winding back up to full speed exactly as the next section begins. No sweeps or noise are added: it is pure
        /// time-stretching of the music, so it stays smooth.
        /// </summary>
        static float[] SlowMo(float[] src, int start, int len)
        {
            var warped = new List<float>(len * 3);
            double pos = 0;
            float lp = 0f;
            long outIndex = 0;
            while (pos < len - 1)
            {
                float p = (float)(pos / len);
                float r;
                if (p < 0.3f) r = Mathf.Lerp(1f, 0.4f, Ease(p / 0.3f));
                else if (p < 0.68f) r = 0.4f * (1f + 0.025f * Mathf.Sin(outIndex / (float)Rate * 6.2831853f * 0.7f));   // gentle tape wobble
                else r = Mathf.Lerp(0.4f, 1f, Ease((p - 0.68f) / 0.32f));
                int i0 = (int)pos;
                float fr = (float)(pos - i0);
                float x = src[start + i0] * (1f - fr) + src[Mathf.Min(start + i0 + 1, src.Length - 1)] * fr;
                float k = Mathf.Lerp(0.16f, 1f, Mathf.Clamp01((r - 0.4f) / 0.6f));      // dreamier (duller) the slower it gets
                lp += (x - lp) * k;
                warped.Add(lp);
                pos += r;
                outIndex++;
            }
            var o = new float[src.Length - len + warped.Count];
            Array.Copy(src, 0, o, 0, start);
            for (int i = 0; i < warped.Count; i++) o[start + i] = warped[i];
            Array.Copy(src, start + len, o, start + warped.Count, src.Length - start - len);
            return o;
        }

        /// <summary>
        /// A small Freeverb-style reverb: four damped comb filters into two all-passes. Mono in, mono out (wet only).
        /// With wrap the input is run through twice and the second pass kept, so the tail carries over the loop point.
        /// </summary>
        static float[] Reverb(float[] input, float feedback, bool wrap)
        {
            int n = input.Length;
            int[] combLen = { 1557, 1617, 1491, 1422 };
            int[] apLen = { 556, 441 };
            var comb = new float[4][];
            var combPos = new int[4];
            var damp = new float[4];
            for (int c = 0; c < 4; c++) comb[c] = new float[combLen[c]];
            var ap = new float[2][];
            var apPos = new int[2];
            for (int a = 0; a < 2; a++) ap[a] = new float[apLen[a]];
            var o = new float[n];
            int passes = wrap ? 2 : 1;
            for (int pass = 0; pass < passes; pass++)
            {
                for (int i = 0; i < n; i++)
                {
                    float x = input[i] * 0.3f;
                    float sum = 0f;
                    for (int c = 0; c < 4; c++)
                    {
                        float y = comb[c][combPos[c]];
                        damp[c] += (y - damp[c]) * 0.55f;                 // damping: highs die first, so the tail stays soft
                        comb[c][combPos[c]] = x + damp[c] * feedback;
                        if (++combPos[c] >= combLen[c]) combPos[c] = 0;
                        sum += y;
                    }
                    for (int a = 0; a < 2; a++)
                    {
                        float buffered = ap[a][apPos[a]];
                        float outp = -sum + buffered;
                        ap[a][apPos[a]] = sum + buffered * 0.5f;
                        if (++apPos[a] >= apLen[a]) apPos[a] = 0;
                        sum = outp;
                    }
                    if (pass == passes - 1) o[i] = sum;
                }
            }
            return o;
        }

        static float Ease(float u) { u = Mathf.Clamp01(u); return u * u * (3f - 2f * u); }

        /// <summary>Dip the pad gain right after a kick and let it swell back: the classic pumping feel.</summary>
        static void MarkDuck(float[] duck, float startSec, float spanSec)
        {
            int s = Mathf.RoundToInt(startSec * Rate);
            int len = Mathf.RoundToInt(Mathf.Min(spanSec, 0.3f) * Rate);
            for (int i = 0; i < len && s + i < duck.Length; i++)
            {
                float u = i / (float)len;
                duck[s + i] = Mathf.Min(duck[s + i], 0.12f + 0.88f * u * u);
            }
        }

        // Intro and menus: bright, fast, hopeful (C major). Cmaj7 - G9 - Am9 - Fmaj7
        public static readonly Style MenuStyle = new Style
        {
            name = "menu", bpm = 138, rootMidi = 48,
            chords = new[] { new[] { 0, 4, 7, 11 }, new[] { 7, 11, 14, 17, 21 }, new[] { 9, 12, 16, 19, 23 }, new[] { 5, 9, 12, 16 } },
            scale = new[] { 0, 2, 4, 5, 7, 9, 11, 12 }, drums = 1, bassPattern = 0, leadGain = 1.1f, seed = 41,
            extraA = new int[0], extraB = new[] { 10, 14 }, snareB = new[] { 4, 12 }, ghost = new[] { 7, 15 }
        };

        // Sunset Beach: sunny synthwave in A major, broken-beat kicks. Amaj7 - F#m9 - Bm9 - E9
        public static readonly Style BeachStyle = new Style
        {
            name = "beach", bpm = 148, rootMidi = 45,
            chords = new[] { new[] { 0, 4, 7, 11 }, new[] { 9, 12, 16, 19, 23 }, new[] { 2, 5, 9, 12, 16 }, new[] { 7, 11, 14, 17, 21 } },
            scale = new[] { 0, 2, 4, 7, 9, 11, 12, 14 }, drums = 3, bassPattern = 0, seed = 7,
            extraA = new[] { 6, 10 }, extraB = new[] { 3, 6, 14 }, snareB = new[] { 4, 12 }, ghost = new[] { 7, 9, 15 }
        };

        // Golden Dunes: hot and bouncy, D dorian, shuffled syncopation. Dm9 - G9 - Cmaj7 - Am7
        public static readonly Style DunesStyle = new Style
        {
            name = "dunes", bpm = 144, rootMidi = 50,
            chords = new[] { new[] { 0, 3, 7, 10, 14 }, new[] { 5, 9, 12, 15, 19 }, new[] { 10, 14, 17, 21 }, new[] { 7, 10, 14, 17 } },
            scale = new[] { 0, 2, 3, 5, 7, 9, 10, 12 }, drums = 2, bassPattern = 1, leadGain = 1.1f, minor3 = true, flat7 = true, seed = 23,
            extraA = new[] { 7, 10 }, extraB = new[] { 3, 7, 13 }, snareB = new[] { 4, 11, 12 }, ghost = new[] { 2, 9, 15 }
        };

        // Endless Castle: the big finale, E minor, double-kick drive. Em9 - Cmaj7 - Am9 - B7
        public static readonly Style CastleStyle = new Style
        {
            name = "castle", bpm = 158, rootMidi = 40,
            chords = new[] { new[] { 0, 3, 7, 10, 14 }, new[] { 8, 12, 15, 19 }, new[] { 5, 8, 12, 15, 19 }, new[] { 7, 11, 14, 18 } },
            scale = new[] { 0, 2, 3, 5, 7, 8, 10, 12 }, drums = 3, bassPattern = 2, bassGain = 1.05f, leadGain = 1.1f, minor3 = true, flat6 = true, flat7 = true, seed = 61,
            extraA = new[] { 2, 10 }, extraB = new[] { 6, 14 }, snareB = new[] { 4, 12, 15 }, ghost = new[] { 7, 15 }
        };
    }
}
