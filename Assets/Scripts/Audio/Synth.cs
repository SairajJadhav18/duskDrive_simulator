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
            float lp = 0f;
            for (int i = 0; i < count && s + i < buf.Length; i++)
            {
                float t = i / (float)Rate;
                float nz = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += (nz - lp) * 0.08f;
                buf[s + i] += (nz - lp) * Mathf.Exp(-t * 4f) * amp;
            }
        }

        /// <summary>
        /// A car rushing past: noise whose brightness sweeps up and back down ("wizh"), with a tone gliding up then down
        /// like a Doppler shift. Used as seasoning between sections.
        /// </summary>
        static void AddWhoosh(float[] buf, float startSec, float lenSec, float amp, System.Random rng)
        {
            int s0 = Mathf.RoundToInt(startSec * Rate);
            int count = Mathf.RoundToInt(lenSec * Rate);
            float lp = 0f, lp2 = 0f, ph = 0f;
            for (int i = 0; i < count && s0 + i < buf.Length; i++)
            {
                float u = i / (float)count;
                float arc = Mathf.Sin(Mathf.PI * u);                       // 0 -> 1 -> 0
                float nz = (float)(rng.NextDouble() * 2.0 - 1.0);
                float k = 0.02f + 0.5f * arc * arc;                         // filter opens then closes
                lp += (nz - lp) * k;
                lp2 += (lp - lp2) * (0.02f + 0.2f * arc);                   // band-pass feel: bright minus dull
                ph += TwoPi * (500f + 900f * u - 500f * u * u) / Rate;
                float env = arc * arc * (u < 0.55f ? 1f : 0.85f);
                buf[s0 + i] += ((lp - lp2) * 1.8f + Mathf.Sin(ph) * 0.05f) * env * amp;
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
                float k = 0.03f + 0.6f * u * u;
                lp += (nz - lp) * k;
                ph += TwoPi * (200f + 1800f * u * u) / Rate;
                buf[s + i] += (lp * 0.8f + Mathf.Sin(ph) * 0.25f * u) * (0.15f + 0.85f * u * u) * amp;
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

        /// <summary>
        /// One tune as two clips. The intro is short and soft (2 bars) and plays once. The loop is 8 bars at full energy:
        /// kick, claps, rolling bass, pumping jazz chords (7ths and 9ths), a swung electric-piano comp, and a sax riff that
        /// answers itself. It ends on a snare fill that leads straight back to its first beat.
        /// </summary>
        public static float[][] MusicParts(Style st)
        {
            return new[] { Render(st, true, 2), Render(st, false, 8) };
        }

        public static float[] Music(Style st, int bars = 8) => Render(st, false, bars);

        static float[] Render(Style st, bool intro, int bars)
        {
            float beat = 60f / st.bpm, bar = beat * 4f, six = beat / 4f;
            int n = Mathf.RoundToInt(bar * bars * Rate);
            var buf = new float[n];
            var pad = new float[n];
            var duck = new float[n];
            for (int i = 0; i < n; i++) duck[i] = 1f;
            var rng = new System.Random(st.seed + (intro ? 500 : 0));
            var noiseRng = new System.Random(st.seed + 1);
            float dg = st.drumGain;

            for (int b = 0; b < bars; b++)
            {
                var chord = st.chords[(intro ? b + st.chords.Length - bars : b) % st.chords.Length];
                float t0 = b * bar;
                float root = st.rootMidi + chord[0];
                bool lastBar = b == bars - 1;
                // the intro fades up from soft to nearly full by its end
                float lvl = intro ? 0.3f + 0.5f * (b * 4f) / (bars * 4f) : 1f;

                // pad: the full jazz chord, pumping
                for (int c = 0; c < chord.Length; c++) AddNote(pad, t0, bar * 0.98f, st.rootMidi + chord[c] + 12, (intro ? 0.06f : 0.085f) * st.padGain * lvl, 1);

                // electric piano comp on swung off-beats (always present, the jazz colour)
                int[] comp = { 0, 6, 10, 14 };
                foreach (int p in comp)
                    for (int c = 0; c < chord.Length; c++)
                        AddNote(buf, Swung(t0, p, beat), beat * 0.6f, st.rootMidi + chord[c] + 24 - (c > 2 ? 12 : 0), 0.05f * lvl * st.padGain, 6);

                if (!intro)
                {
                    // rolling bass with a walking approach note into the next chord
                    for (int i = 0; i < 16; i++)
                    {
                        if (i % 4 == 0) continue;
                        float m = root - 12 + (i % 8 == 6 ? 12 : 0);
                        if (i == 15) m = st.rootMidi + st.chords[(b + 1) % st.chords.Length][0] - 12 - 1;     // chromatic approach
                        AddNote(buf, t0 + i * six, six * 0.9f, m, 0.27f * st.bassGain, 0);
                    }
                    AddNote(buf, t0, six * 1.6f, root - 24, 0.3f * st.bassGain, 0);

                    // the sax riff: the shared two-bar line, with a different answer in the second half of the loop
                    int half = b % 2;
                    foreach (var r in Riff)
                    {
                        if (r[0] / 16 != half) continue;
                        int pos = r[0] % 16;
                        float m = RiffNote(st, r[1]) + (b >= bars / 2 && r[0] >= 28 ? 5 : 0);
                        AddNote(buf, Swung(t0, pos, beat), r[2] * six * 0.92f, m, 0.10f * st.leadGain, 5);
                        if (b >= bars / 2) AddNote(buf, Swung(t0, pos, beat), r[2] * six * 0.92f, m + 12, 0.04f * st.leadGain, 3);   // octave doubling on the repeat
                    }
                }
                else
                {
                    // soft version of the riff's first notes so the ear already knows the hook
                    foreach (var r in Riff)
                    {
                        if (r[0] / 16 != b % 2 || r[0] % 16 >= 8 + 4 * b) continue;
                        AddNote(buf, Swung(t0, r[0] % 16, beat), r[2] * six * 0.9f, RiffNote(st, r[1]), 0.07f * lvl * st.leadGain, 5);
                    }
                }

                // drums
                for (int q = 0; q < 4; q++)
                {
                    float tb = t0 + q * beat;
                    if (!intro)
                    {
                        bool gap = lastBar && q == 3;
                        if (st.drums != 0 && !gap) { AddKick(buf, tb, 0.6f * dg); MarkDuck(duck, tb, beat); }
                        if (q == 1 || q == 3)
                        {
                            AddNoiseHit(buf, tb, 0.18f, 0.26f * dg, 0.5f, noiseRng);
                            AddClap(buf, tb, 0.24f * dg, noiseRng);
                        }
                        AddNoiseHit(buf, tb, 0.03f, 0.06f * dg, 0.85f, noiseRng);
                    }
                    // swung hats: closed on the beat, open on the late off-beat, a ghost on the 16th
                    AddNoiseHit(buf, tb + beat * (0.5f + 0.09f), intro ? 0.05f : 0.14f, (intro ? 0.08f : 0.15f) * dg * lvl, 0.85f, noiseRng);
                    AddNoiseHit(buf, tb + beat * 0.75f, 0.025f, (intro ? 0.03f : 0.05f) * dg * lvl, 0.85f, noiseRng);
                }
                if (!intro && b == 0) AddCrash(buf, t0, 0.2f * dg, noiseRng, 1.0f);
                // "wizh" passes: into the loop, halfway through it, and into the next pass; in the intro, right before it ends
                if (!intro && (b == bars / 2)) AddWhoosh(buf, t0 - beat * 0.5f, beat * 2.2f, 0.4f * dg, noiseRng);
                if (!intro && lastBar) AddWhoosh(buf, t0 + bar - beat * 1.6f, beat * 1.6f, 0.45f * dg, noiseRng);
                if (intro && lastBar) AddWhoosh(buf, t0 + bar - beat * 2.4f, beat * 2.4f, 0.4f * dg, noiseRng);
                if (intro && b == 0) AddWhoosh(buf, t0 + beat * 1.5f, beat * 1.8f, 0.2f * dg, noiseRng);
                if (lastBar)
                {
                    // fill: 16ths that get louder (and a riser in the intro) so the next pass starts with a bang
                    int hits = intro ? 8 : 12;
                    float span = intro ? beat * 2f : beat * 3f;
                    for (int i = 0; i < hits; i++)
                        AddNoiseHit(buf, t0 + bar - span + i * span / hits, 0.08f, (0.1f + 0.3f * i / hits) * dg * (intro ? 0.7f : 1f), 0.5f, noiseRng);
                    if (intro) AddRiser(buf, t0 + bar - beat * 2f, beat * 2f, 0.1f, noiseRng);
                }
            }

            var mix = new float[n];
            for (int i = 0; i < n; i++) mix[i] = buf[i] + pad[i] * duck[i];
            // a short echo; in the loop it wraps so the tail meets the head
            int delay = Mathf.RoundToInt(beat * 0.75f * Rate);
            var echoed = new float[n];
            for (int i = 0; i < n; i++)
            {
                int j = i - delay;
                float tail = j >= 0 ? mix[j] : (intro ? 0f : mix[j + n]);
                echoed[i] = mix[i] + 0.18f * tail;
            }
            for (int i = 0; i < n; i++) echoed[i] = (float)Math.Tanh(echoed[i] * 1.7f) * 0.85f;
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
                duck[s + i] = Mathf.Min(duck[s + i], 0.12f + 0.88f * u * u);
            }
        }

        // Intro and menus: bright, fast, hopeful (C major). Cmaj7 - G9 - Am9 - Fmaj7
        public static readonly Style MenuStyle = new Style
        {
            name = "menu", bpm = 136, rootMidi = 48,
            chords = new[] { new[] { 0, 4, 7, 11 }, new[] { 7, 11, 14, 17, 21 }, new[] { 9, 12, 16, 19, 23 }, new[] { 5, 9, 12, 16 } },
            drums = 1, bassPattern = 0, leadGain = 1.1f, seed = 41
        };

        // Sunset Beach: sunny, A major. Amaj7 - F#m9 - Bm9 - E9
        public static readonly Style BeachStyle = new Style
        {
            name = "beach", bpm = 142, rootMidi = 45,
            chords = new[] { new[] { 0, 4, 7, 11 }, new[] { 9, 12, 16, 19, 23 }, new[] { 2, 5, 9, 12, 16 }, new[] { 7, 11, 14, 17, 21 } },
            drums = 1, bassPattern = 0, seed = 7
        };

        // Golden Dunes: hot and bouncy, D dorian. Dm9 - G9 - Cmaj7 - Am7
        public static readonly Style DunesStyle = new Style
        {
            name = "dunes", bpm = 138, rootMidi = 50,
            chords = new[] { new[] { 0, 3, 7, 10, 14 }, new[] { 5, 9, 12, 15, 19 }, new[] { 10, 14, 17, 21 }, new[] { 7, 10, 14, 17 } },
            drums = 1, bassPattern = 1, leadGain = 1.1f, minor3 = true, flat7 = true, seed = 23
        };

        // Endless Castle: the big finale, E minor. Em9 - Cmaj7 - Am9 - B7
        public static readonly Style CastleStyle = new Style
        {
            name = "castle", bpm = 150, rootMidi = 40,
            chords = new[] { new[] { 0, 3, 7, 10, 14 }, new[] { 8, 12, 15, 19 }, new[] { 5, 8, 12, 15, 19 }, new[] { 7, 11, 14, 18 } },
            drums = 1, bassPattern = 2, bassGain = 1.05f, leadGain = 1.1f, minor3 = true, flat6 = true, flat7 = true, seed = 61
        };
    }
}
