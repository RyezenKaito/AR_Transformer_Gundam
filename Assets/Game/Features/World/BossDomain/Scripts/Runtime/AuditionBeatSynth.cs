using UnityEngine;

namespace GundamGame.BossDomain
{
    /// <summary>
    /// Synthesizes crisp offline PCM AudioClips for the 124 BPM Audition Domain beat loop
    /// and tactile crystal-shatter / glass-crack / finish-move SFX (zero external MP3 dependencies).
    /// </summary>
    public static class AuditionBeatSynth
    {
        const int SampleRate = 44100;

        public static AudioClip CreateBeatLoop(float bpm = 100f, int bars = 4)
        {
            float beatSec = 60f / Mathf.Clamp(bpm, 60f, 160f);
            float barSec = beatSec * 4f;
            float totalSec = barSec * bars;
            int totalSamples = Mathf.CeilToInt(totalSec * SampleRate);
            var data = new float[totalSamples];

            // Minor cyber-dance bassline frequencies (A minor: A2, F2, G2, E2)
            float[] bassRoots = { 110.0f, 87.31f, 98.0f, 82.41f };
            float[] arpNotes = { 440f, 523.25f, 659.25f, 587.33f, 659.25f, 783.99f, 659.25f, 523.25f };
            uint rng = 0x13579BDFu;

            for (int i = 0; i < totalSamples; i++)
            {
                float t = i / (float)SampleRate;
                int barIdx = Mathf.Min(bars - 1, (int)(t / barSec));
                float tInBar = t - barIdx * barSec;
                int beatIdx = (int)(tInBar / beatSec);
                float tInBeat = tInBar - beatIdx * beatSec;
                float sixteenthSec = beatSec * 0.25f;
                int step16 = (int)(tInBar / sixteenthSec);
                float tIn16 = tInBar - step16 * sixteenthSec;

                float sample = 0f;

                // 1. Punchy Four-on-the-Floor Kick on every beat (stronger on Beat 1 & Beat 4 Sweet Spot!)
                if (tInBeat < 0.16f)
                {
                    float kEnv = Mathf.Exp(-tInBeat * 24f);
                    float kFreq = 48f + 135f * Mathf.Exp(-tInBeat * 38f);
                    float accent = (beatIdx == 3) ? 1.18f : (beatIdx == 0 ? 1.08f : 0.92f);
                    sample += Mathf.Sin(2f * Mathf.PI * kFreq * tInBeat) * kEnv * 0.56f * accent;
                }

                // 2. Crisp Clap/Snare on beats 2 & 4 (beatIdx == 1 or 3)
                if ((beatIdx == 1 || beatIdx == 3) && tInBeat < 0.11f)
                {
                    rng = rng * 1664525u + 1013904223u;
                    float noise = ((rng & 0xFFFF) / 32768f) - 1f;
                    float sEnv = Mathf.Exp(-tInBeat * 34f);
                    sample += noise * sEnv * (beatIdx == 3 ? 0.34f : 0.22f);
                    // Distinct bright Audition Beat-4 chime marker so player FEELS the Spacebar beat!
                    if (beatIdx == 3 && tInBeat < 0.09f)
                        sample += Mathf.Sin(2f * Mathf.PI * 1318.5f * tInBeat) * Mathf.Exp(-tInBeat * 32f) * 0.22f;
                }

                // 3. Off-beat Hi-Hat
                if (step16 % 2 == 1 && tIn16 < 0.04f)
                {
                    rng = rng * 1664525u + 1013904223u;
                    float noise = ((rng & 0xFFFF) / 32768f) - 1f;
                    sample += noise * Mathf.Exp(-tIn16 * 85f) * 0.11f;
                }

                // 4. Driving Synth Bass (octave pumping on 8th notes)
                float bassF = bassRoots[barIdx] * ((step16 % 4 == 2) ? 2f : 1f);
                float bassEnv = Mathf.Exp(-tIn16 * 11f);
                float saw = 2f * ((t * bassF) - Mathf.Floor(0.5f + t * bassF));
                sample += saw * bassEnv * 0.17f;

                // 5. Cyber Synth Arpeggio
                float arpF = arpNotes[(step16 + barIdx * 2) % arpNotes.Length];
                float arpEnv = Mathf.Exp(-tIn16 * 16f);
                sample += Mathf.Sin(2f * Mathf.PI * arpF * t) * arpEnv * 0.10f;

                data[i] = Mathf.Clamp(sample * 0.85f, -0.95f, 0.95f);
            }

            var clip = AudioClip.Create("AuditionBeatLoop_124BPM", totalSamples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        public static AudioClip CreateTone(string name, float freqStart, float freqEnd, float duration, float gain = 0.45f, bool noiseBurst = false)
        {
            int samples = Mathf.Max(256, Mathf.CeilToInt(duration * SampleRate));
            var data = new float[samples];
            float phase = 0f;
            uint rng = 0x2468ACE1u;

            for (int i = 0; i < samples; i++)
            {
                float u = i / (float)samples;
                float f = Mathf.Lerp(freqStart, freqEnd, u);
                phase += 2f * Mathf.PI * f / SampleRate;
                float env = Mathf.Sin(Mathf.Min(1f, u * 12f) * Mathf.PI * 0.5f) * Mathf.Exp(-u * 4.5f);
                float val = Mathf.Sin(phase) + 0.35f * Mathf.Sin(phase * 2f);
                if (noiseBurst)
                {
                    rng = rng * 1664525u + 1013904223u;
                    val = val * 0.45f + ((((rng & 0xFFFF) / 32768f) - 1f) * 0.55f);
                }
                data[i] = Mathf.Clamp(val * env * gain, -0.95f, 0.95f);
            }

            var clip = AudioClip.Create(name, samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>Tactile crystalline glass-shell shatter chime when hitting a correct Audition arrow!</summary>
        public static AudioClip CreateCrystalShatterHit()
        {
            float duration = 0.125f;
            int samples = Mathf.CeilToInt(duration * SampleRate);
            var data = new float[samples];
            uint rng = 0x77119933u;
            float[] bells = { 880f, 1318.5f, 2093f, 3136f };

            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)SampleRate;
                float punch = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(980f, 620f, t / duration) * t) * Mathf.Exp(-t * 36f) * 0.42f;
                float chime = 0f;
                for (int b = 0; b < bells.Length; b++)
                    chime += Mathf.Sin(2f * Mathf.PI * bells[b] * t) * Mathf.Exp(-t * (22f + b * 11f)) * (0.18f / (b + 1));

                // High crispy glass tinkle burst in first 35ms
                rng = rng * 1664525u + 1013904223u;
                float noise = ((rng & 0xFFFF) / 32768f) - 1f;
                float sparkle = noise * Mathf.Sin(2f * Mathf.PI * 4200f * t) * Mathf.Exp(-t * 70f) * 0.28f;

                data[i] = Mathf.Clamp((punch + chime + sparkle) * 0.88f, -0.95f, 0.95f);
            }
            var clip = AudioClip.Create("AuditionCrystalHit", samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>Sharp glass-crack + metallic dissonant buzz when pressing a wrong key or missing!</summary>
        public static AudioClip CreateGlassCrackMiss()
        {
            float duration = 0.28f;
            int samples = Mathf.CeilToInt(duration * SampleRate);
            var data = new float[samples];
            uint rng = 0xDEADBEEFu;

            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)SampleRate;
                float u = t / duration;
                // Dissonant low tritone buzz (165Hz & 116Hz dropping down)
                float f1 = Mathf.Lerp(175f, 82f, u);
                float f2 = Mathf.Lerp(248f, 118f, u);
                float buzz = (Mathf.Sign(Mathf.Sin(2f * Mathf.PI * f1 * t)) * 0.22f +
                              Mathf.Sin(2f * Mathf.PI * f2 * t) * 0.25f) * Mathf.Exp(-t * 9.5f);

                // Multi-shard jagged crackle transients at t=0ms, 28ms, 62ms
                rng = rng * 1664525u + 1013904223u;
                float n = ((rng & 0xFFFF) / 32768f) - 1f;
                float c0 = Mathf.Exp(-t * 58f);
                float c1 = t > 0.028f ? Mathf.Exp(-(t - 0.028f) * 64f) * 0.72f : 0f;
                float c2 = t > 0.062f ? Mathf.Exp(-(t - 0.062f) * 52f) * 0.48f : 0f;
                float crack = n * (c0 + c1 + c2) * 0.56f;

                // High broken-glass ping overtone
                float glassRing = Mathf.Sin(2f * Mathf.PI * 2740f * t) * Mathf.Exp(-t * 34f) * 0.14f;

                data[i] = Mathf.Clamp((buzz + crack + glassRing) * 0.92f, -0.95f, 0.95f);
            }
            var clip = AudioClip.Create("AuditionGlassCrackMiss", samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        public static AudioClip CreatePerfectChord()
        {
            float duration = 0.36f;
            int samples = Mathf.CeilToInt(duration * SampleRate);
            var data = new float[samples];
            float[] notes = { 523.25f, 659.25f, 783.99f, 1046.5f, 1567.98f };
            uint rng = 0x55AA1234u;
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)SampleRate;
                float env = Mathf.Exp(-t * 8.5f);
                float s = 0f;
                for (int n = 0; n < notes.Length; n++)
                {
                    float stagger = Mathf.Max(0f, t - n * 0.012f);
                    if (t >= n * 0.012f)
                        s += Mathf.Sin(2f * Mathf.PI * notes[n] * stagger) * Mathf.Exp(-stagger * (8f + n * 2.2f)) * (0.24f / (1f + n * 0.25f));
                }
                rng = rng * 1664525u + 1013904223u;
                float nSpark = (((rng & 0xFFFF) / 32768f) - 1f) * Mathf.Exp(-t * 28f) * 0.16f;
                data[i] = Mathf.Clamp((s + nSpark) * (0.85f + 0.15f * env), -0.95f, 0.95f);
            }
            var clip = AudioClip.Create("AuditionPerfectChord", samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
