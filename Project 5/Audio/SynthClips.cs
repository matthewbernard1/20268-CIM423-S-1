using System;
using UnityEngine;

namespace LateNightStudying
{
    /// <summary>
    /// Every sound in the game is synthesised here from sine waves and filtered noise,
    /// so the project ships with zero audio files. Each method returns raw samples (mono, -1..1);
    /// GameAudio turns them into AudioClips. Pure math, so the long music track can be built
    /// on a background thread without hitching the headset.
    /// </summary>
    public static class SynthClips
    {
        public const int SfxRate = 44100;
        public const int MusicRate = 22050;
        const double TwoPi = Math.PI * 2.0;

        // ---------- helpers ----------

        static float[] Buffer(float seconds, int rate) => new float[Mathf.CeilToInt(seconds * rate)];

        static float Attack(double t, double time) => t >= time ? 1f : (float)(t / time);

        static double Midi(int note) => 440.0 * Math.Pow(2.0, (note - 69) / 12.0);

        sealed class Noise
        {
            readonly System.Random rng;
            public Noise(int seed) { rng = new System.Random(seed); }
            public float Next() => (float)(rng.NextDouble() * 2.0 - 1.0);
            public double Value() => rng.NextDouble();
        }

        static void Normalize(float[] d, float peak)
        {
            float max = 0f;
            foreach (var s in d) max = Math.Max(max, Math.Abs(s));
            if (max < 1e-5f) return;
            float k = peak / max;
            for (int i = 0; i < d.Length; i++) d[i] *= k;
        }

        // ---------- UI / interaction sounds ----------

        /// <summary>Short tactile click for switches and buttons.</summary>
        public static float[] Click()
        {
            var d = Buffer(0.06f, SfxRate); var n = new Noise(1);
            for (int i = 0; i < d.Length; i++)
            {
                double t = (double)i / SfxRate;
                d[i] = n.Next() * (float)Math.Exp(-t * 420) * 0.5f
                     + (float)(Math.Sin(TwoPi * 1750 * t) * Math.Exp(-t * 95)) * 0.4f;
            }
            Normalize(d, 0.7f); return d;
        }

        /// <summary>Very soft blip when a ray or finger hovers something usable.</summary>
        public static float[] Hover()
        {
            var d = Buffer(0.05f, SfxRate);
            for (int i = 0; i < d.Length; i++)
            {
                double t = (double)i / SfxRate;
                d[i] = (float)(Math.Sin(TwoPi * 1250 * t) * Math.Exp(-t * 70)) * Attack(t, 0.004);
            }
            Normalize(d, 0.25f); return d;
        }

        /// <summary>Rising "bloop" for neutral info popups.</summary>
        public static float[] Pop()
        {
            var d = Buffer(0.14f, SfxRate); double phase = 0;
            for (int i = 0; i < d.Length; i++)
            {
                double t = (double)i / SfxRate;
                phase += TwoPi * (480 + 520 * (t / 0.14)) / SfxRate;
                d[i] = (float)(Math.Sin(phase) * Math.Exp(-t * 26)) * Attack(t, 0.005);
            }
            Normalize(d, 0.45f); return d;
        }

        /// <summary>Two-note bell chime for a completed task.</summary>
        public static float[] Success()
        {
            var d = Buffer(1.1f, SfxRate);
            AddBell(d, 1318.5, 0.00, 0.55f);  // E6
            AddBell(d, 1975.5, 0.10, 0.45f);  // B6
            Normalize(d, 0.5f); return d;
        }

        static void AddBell(float[] d, double f, double start, float amp)
        {
            int s0 = (int)(start * SfxRate);
            for (int i = s0; i < d.Length; i++)
            {
                double t = (double)(i - s0) / SfxRate;
                double v = Math.Sin(TwoPi * f * t) + 0.35 * Math.Sin(TwoPi * f * 2.76 * t) * Math.Exp(-t * 14);
                d[i] += (float)(v * Math.Exp(-t * 4.5)) * amp * Attack(t, 0.003);
            }
        }

        /// <summary>Soft descending "uh-oh" for a wrong choice. Gentle on purpose: no harsh buzzers in VR.</summary>
        public static float[] Error()
        {
            var d = Buffer(0.42f, SfxRate); float lp = 0;
            for (int i = 0; i < d.Length; i++)
            {
                double t = (double)i / SfxRate;
                bool second = t >= 0.17;
                double f = second ? 185 : 233;
                double lt = second ? t - 0.17 : t;
                double x = TwoPi * f * t;
                double v = Math.Sin(x) + 0.3 * Math.Sin(3 * x) + 0.12 * Math.Sin(5 * x); // rounded square
                float s = (float)(v * Math.Exp(-lt * (second ? 7 : 14))) * Attack(lt, 0.006);
                lp += 0.25f * (s - lp);
                d[i] = lp;
            }
            Normalize(d, 0.42f); return d;
        }

        /// <summary>The paper "thwap" of a post-it being slapped onto a surface.</summary>
        public static float[] Stick(int seed = 7)
        {
            var d = Buffer(0.14f, SfxRate); var n = new Noise(seed); float lp = 0;
            for (int i = 0; i < d.Length; i++)
            {
                double t = (double)i / SfxRate;
                lp += 0.3f * (n.Next() - lp);
                d[i] = lp * (float)Math.Exp(-t * 55) * 1.6f
                     + (float)(Math.Sin(TwoPi * 135 * t) * Math.Exp(-t * 40)) * 0.55f;
            }
            Normalize(d, 0.8f); return d;
        }

        /// <summary>Crinkly paper rustle (tapping or peeling a note).</summary>
        public static float[] Rustle()
        {
            const float len = 0.28f;
            var d = Buffer(len, SfxRate); var n = new Noise(11); float prev = 0, crackle = 0;
            for (int i = 0; i < d.Length; i++)
            {
                double t = (double)i / SfxRate;
                float w = n.Next();
                float hp = w - prev; prev = w; // crude high-pass: paper is bright
                if (n.Value() < 0.004) crackle = 1f;
                crackle *= 0.985f;
                float env = (float)Math.Sin(Math.PI * t / len);
                float flutter = 0.55f + 0.45f * (float)Math.Sin(TwoPi * 21 * t);
                d[i] = hp * env * flutter * 0.4f + crackle * n.Next() * 0.5f;
            }
            Normalize(d, 0.35f); return d;
        }

        /// <summary>Two quick marker strokes: the check mark being drawn on a note.</summary>
        public static float[] Pen()
        {
            var d = Buffer(0.36f, SfxRate); var n = new Noise(23); float prev = 0, lp = 0;
            for (int i = 0; i < d.Length; i++)
            {
                double t = (double)i / SfxRate;
                float env = 0f;
                if (t < 0.1) env = (float)Math.Sin(Math.PI * t / 0.1);
                else if (t > 0.13 && t < 0.34) env = (float)Math.Sin(Math.PI * (t - 0.13) / 0.21);
                float w = n.Next();
                float hp = w - prev; prev = w;
                lp += 0.45f * (hp - lp); // band-passed scratch
                float squeak = (float)Math.Sin(TwoPi * (2600 + 400 * Math.Sin(TwoPi * 9 * t)) * t) * 0.08f;
                d[i] = (lp + squeak) * env;
            }
            Normalize(d, 0.4f); return d;
        }

        /// <summary>Airy whoosh for the intro card flying away.</summary>
        public static float[] Whoosh()
        {
            const float len = 0.65f;
            var d = Buffer(len, SfxRate); var n = new Noise(5); float lp = 0;
            for (int i = 0; i < d.Length; i++)
            {
                double t = (double)i / SfxRate;
                float k = (float)Math.Sin(Math.PI * t / len);
                lp += (0.015f + 0.35f * k * k) * (n.Next() - lp); // filter opens then closes
                d[i] = lp * k * k;
            }
            Normalize(d, 0.5f); return d;
        }

        /// <summary>Old-TV warm-up: static burst plus a rising hum.</summary>
        public static float[] TvOn()
        {
            var d = Buffer(0.8f, SfxRate); var n = new Noise(31); float lp = 0;
            for (int i = 0; i < d.Length; i++)
            {
                double t = (double)i / SfxRate;
                lp += 0.5f * (n.Next() - lp);
                float hum = (float)(Math.Sin(TwoPi * (60 + 60 * Math.Min(1, t * 3)) * t)) * 0.25f * Attack(t, 0.1);
                d[i] = lp * (float)Math.Exp(-t * 4.5) * 0.6f + hum * (float)Math.Exp(-t * 2.5);
            }
            Normalize(d, 0.45f); return d;
        }

        /// <summary>Slow, hazy swell for "It must have been a dream...".</summary>
        public static float[] DreamPad()
        {
            const float len = 7f;
            var d = Buffer(len, MusicRate);
            int[] notes = { 53, 60, 64, 67, 72, 76 }; // F, C, E, G, C, E: Fmaj9 without the third in the bass
            for (int v = 0; v < notes.Length; v++)
            {
                double f = Midi(notes[v]);
                for (int i = 0; i < d.Length; i++)
                {
                    double t = (double)i / MusicRate;
                    double env = Math.Sin(Math.PI * Math.Min(1.0, t / len)); // swell in and out
                    double trem = 0.85 + 0.15 * Math.Sin(TwoPi * (0.3 + v * 0.07) * t);
                    double detune = 1.0 + 0.002 * Math.Sin(TwoPi * 0.2 * t + v);
                    d[i] += (float)(Math.Sin(TwoPi * f * detune * t) * env * trem / notes.Length);
                }
            }
            Normalize(d, 0.5f); return d;
        }

        // ---------- loops ----------

        /// <summary>Quiet room tone with a slow ticking clock. Seamless 8 s loop.</summary>
        public static float[] RoomTone()
        {
            const int seconds = 8;
            int len = seconds * MusicRate, fade = MusicRate / 2;
            var raw = new float[len + fade];
            var n = new Noise(41); float brown = 0;
            for (int i = 0; i < raw.Length; i++)
            {
                brown = (brown + n.Next() * 0.02f) * 0.995f;
                raw[i] = brown * 0.5f;
            }
            // Crossfade the extra tail into the head so the loop point is invisible.
            var d = new float[len];
            for (int i = 0; i < len; i++) d[i] = raw[i];
            for (int i = 0; i < fade; i++)
            {
                float k = (float)i / fade;
                d[i] = raw[len + i] * (1 - k) + raw[i] * k;
            }
            // Tick ... tock, once a second.
            for (int s = 0; s < seconds; s++)
            {
                double f = s % 2 == 0 ? 2600 : 2100;
                int s0 = s * MusicRate;
                for (int i = 0; i < MusicRate / 25; i++)
                {
                    double t = (double)i / MusicRate;
                    d[s0 + i] += (float)(Math.Sin(TwoPi * f * t) * Math.Exp(-t * 260)) * 0.18f
                               + n.Next() * (float)Math.Exp(-t * 600) * 0.08f;
                }
            }
            Normalize(d, 0.35f); return d;
        }

        /// <summary>
        /// A quiet lo-fi loop (~27 s, 70 BPM): soft electric-piano chords, a round sine bass,
        /// a few sparse pentatonic melody notes and vinyl crackle. Seeded, so it is the same every run.
        /// Voices that ring past the end wrap around to the start, so the loop is seamless.
        /// </summary>
        public static float[] LofiLoop()
        {
            const double bpm = 70, beat = 60.0 / bpm, bar = beat * 4;
            int[][] chords =
            {
                new[] { 53, 57, 60, 64 }, // Fmaj7
                new[] { 52, 55, 59, 62 }, // Em7
                new[] { 50, 53, 57, 60 }, // Dm7
                new[] { 48, 52, 55, 59 }, // Cmaj7
                new[] { 53, 57, 60, 64 }, // Fmaj7
                new[] { 52, 55, 59, 62 }, // Em7
                new[] { 57, 60, 64, 67 }, // Am7
                new[] { 55, 59, 62, 64 }, // G6
            };
            int[] bass = { 41, 40, 38, 36, 41, 40, 45, 43 };
            int[] penta = { 72, 74, 76, 79, 81, 84 };

            int len = (int)(bar * chords.Length * MusicRate);
            var d = new float[len];
            var n = new Noise(1234);

            for (int c = 0; c < chords.Length; c++)
            {
                double barStart = c * bar;
                // Chord on beat 1 (slight strum), a softer upper voicing on the "and" of beat 3.
                for (int v = 0; v < chords[c].Length; v++)
                    AddKeys(d, len, Midi(chords[c][v]), barStart + v * 0.018, 3.6, 0.11f);
                for (int v = 1; v < chords[c].Length; v++)
                    AddKeys(d, len, Midi(chords[c][v]), barStart + beat * 2.5 + v * 0.012, 2.0, 0.06f);

                AddBass(d, len, Midi(bass[c]), barStart, 2.6, 0.28f);
                AddBass(d, len, Midi(bass[c]), barStart + beat * 3, 0.8, 0.14f);

                // Sparse melody on eighth notes.
                for (int e = 0; e < 8; e++)
                {
                    if (n.Value() > 0.24) continue;
                    int note = penta[(int)(n.Value() * penta.Length)];
                    AddLead(d, len, Midi(note), barStart + e * beat * 0.5, 1.4, 0.05f);
                }
            }

            // Vinyl: faint hiss and the odd crackle.
            float hissLp = 0;
            for (int i = 0; i < len; i++)
            {
                hissLp += 0.2f * (n.Next() - hissLp);
                float crackle = n.Value() < 0.00035 ? n.Next() * 0.25f : 0f;
                d[i] += hissLp * 0.01f + crackle;
            }

            // Warm low-pass. Run twice so the filter state at the loop point is already settled.
            float lp = 0;
            for (int pass = 0; pass < 2; pass++)
                for (int i = 0; i < len; i++) { lp += 0.32f * (d[i] - lp); if (pass == 1) d[i] = lp; }

            Normalize(d, 0.6f);
            return d;
        }

        static void AddKeys(float[] d, int len, double f, double start, double dur, float amp)
        {
            int s0 = (int)(start * MusicRate), count = (int)(dur * MusicRate);
            for (int i = 0; i < count; i++)
            {
                double t = (double)i / MusicRate;
                // A little FM gives the bell-like "tine" of an electric piano that fades into a pure tone.
                double mod = 0.8 * Math.Exp(-t * 4) * Math.Sin(TwoPi * f * t);
                double v = Math.Sin(TwoPi * f * t + mod) * Math.Exp(-t * 1.1) * Attack(t, 0.008);
                v *= Math.Min(1.0, (dur - t) / 0.2); // release
                d[(s0 + i) % len] += (float)v * amp;
            }
        }

        static void AddBass(float[] d, int len, double f, double start, double dur, float amp)
        {
            int s0 = (int)(start * MusicRate), count = (int)(dur * MusicRate);
            for (int i = 0; i < count; i++)
            {
                double t = (double)i / MusicRate;
                double v = (Math.Sin(TwoPi * f * t) + 0.2 * Math.Sin(TwoPi * f * 2 * t)) * Math.Exp(-t * 1.4) * Attack(t, 0.02);
                v *= Math.Min(1.0, (dur - t) / 0.15);
                d[(s0 + i) % len] += (float)v * amp;
            }
        }

        static void AddLead(float[] d, int len, double f, double start, double dur, float amp)
        {
            int s0 = (int)(start * MusicRate), count = (int)(dur * MusicRate);
            for (int i = 0; i < count; i++)
            {
                double t = (double)i / MusicRate;
                double vib = 1.0 + 0.004 * Math.Sin(TwoPi * 5 * t) * Math.Min(1, t * 2);
                double v = Math.Sin(TwoPi * f * vib * t) * Math.Exp(-t * 2.6) * Attack(t, 0.02);
                v *= Math.Min(1.0, (dur - t) / 0.2);
                d[(s0 + i) % len] += (float)v * amp;
            }
        }

        public static AudioClip ToClip(string name, float[] data, int rate)
        {
            var clip = AudioClip.Create(name, data.Length, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
