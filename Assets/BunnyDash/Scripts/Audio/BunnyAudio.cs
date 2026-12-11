using UnityEngine;

namespace BunnyDash
{
    /// <summary>
    /// Every sound in Bunny Dash is synthesised here at startup (square / triangle waves and noise),
    /// so the game ships with no audio files and the clips take well under a megabyte of memory.
    /// </summary>
    public sealed class BunnyAudio
    {
        public const int Rate = 22050;

        public AudioClip Jump, DoubleJump, Land, Carrot, Gold, Hit, Milestone, Start, GameOver, Music;
        public AudioClip PowerUp, PowerDown, ShieldPop, Slide, Swish, Bump, Buy, Denied;

        uint noiseState = 22222u;

        public BunnyAudio()
        {
            Jump = Make("Jump", 0.16f, JumpSample);
            DoubleJump = Make("DoubleJump", 0.15f, DoubleJumpSample);
            Land = Make("Land", 0.07f, LandSample);
            Carrot = Notes("Carrot", new[] { 988f, 1319f }, new[] { 0.055f, 0.11f }, 0.25f, 0.26f);
            Gold = Notes("Gold", new[] { 988f, 1319f, 1568f, 1976f }, new[] { 0.045f, 0.045f, 0.045f, 0.14f }, 0.25f, 0.26f);
            Milestone = Notes("Milestone", new[] { 1047f, 1319f, 1568f }, new[] { 0.07f, 0.07f, 0.16f }, 0.5f, 0.22f);
            Start = Notes("Start", new[] { 523f, 659f, 784f, 1047f }, new[] { 0.06f, 0.06f, 0.06f, 0.16f }, 0.5f, 0.2f);
            GameOver = Notes("GameOver", new[] { 784f, 659f, 523f, 392f }, new[] { 0.13f, 0.13f, 0.13f, 0.4f }, -1f, 0.34f);
            Hit = MakeHit();
            Music = MakeMusic();
            PowerUp = Notes("PowerUp", new[] { 523f, 784f, 659f, 1047f, 1319f }, new[] { 0.05f, 0.05f, 0.05f, 0.05f, 0.18f }, 0.25f, 0.24f);
            PowerDown = Notes("PowerDown", new[] { 880f, 659f, 523f }, new[] { 0.06f, 0.06f, 0.14f }, -1f, 0.3f);
            ShieldPop = Make("ShieldPop", 0.3f, ShieldSample);
            Slide = Make("Slide", 0.22f, SlideSample);
            Swish = Make("Swish", 0.09f, SwishSample);
            Bump = Make("Bump", 0.14f, BumpSample);
            Buy = Notes("Buy", new[] { 784f, 1047f, 1568f }, new[] { 0.05f, 0.05f, 0.16f }, 0.5f, 0.24f);
            Denied = Notes("Denied", new[] { 220f, 196f }, new[] { 0.08f, 0.16f }, 0.5f, 0.22f);
        }

        public void Dispose()
        {
            AudioClip[] all = { Jump, DoubleJump, Land, Carrot, Gold, Hit, Milestone, Start, GameOver, Music, PowerUp, PowerDown, ShieldPop, Slide, Swish, Bump, Buy, Denied };
            foreach (var c in all) if (c != null) Object.Destroy(c);
        }

        // ------------------------------------------------------------------ helpers
        delegate float SampleFn(float t, float duration, ref float phase);

        static AudioClip Clip(string name, float[] data)
        {
            var clip = AudioClip.Create("BunnyDash_" + name, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            clip.hideFlags = HideFlags.DontSave;
            return clip;
        }

        AudioClip Make(string name, float seconds, SampleFn fn)
        {
            int n = Mathf.CeilToInt(seconds * Rate);
            var data = new float[n];
            float phase = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float fade = Mathf.Clamp01(t / 0.003f) * Mathf.Clamp01((seconds - t) / 0.004f);   // de-click
                data[i] = fn(t, seconds, ref phase) * fade;
            }
            return Clip(name, data);
        }

        static float Square(float phase, float duty) { return (phase - Mathf.Floor(phase)) < duty ? 1f : -1f; }

        static float Triangle(float phase)
        {
            float p = phase - Mathf.Floor(phase);
            return 4f * Mathf.Abs(p - 0.5f) - 1f;
        }

        float Noise()
        {
            noiseState ^= noiseState << 13;
            noiseState ^= noiseState >> 17;
            noiseState ^= noiseState << 5;
            return (noiseState & 0xFFFF) / 32767.5f - 1f;
        }

        static float MidiHz(int note) { return 440f * Mathf.Pow(2f, (note - 69) / 12f); }

        // ------------------------------------------------------------------ effects
        float JumpSample(float t, float d, ref float phase)
        {
            float f = 320f * Mathf.Pow(2.2f, t / d);
            phase += f / Rate;
            return Square(phase, 0.5f) * Mathf.Pow(1f - t / d, 1.4f) * 0.32f;
        }

        float DoubleJumpSample(float t, float d, ref float phase)
        {
            float f = 520f * Mathf.Pow(2.1f, t / d);
            phase += f / Rate;
            return Square(phase, 0.25f) * Mathf.Pow(1f - t / d, 1.2f) * 0.3f;
        }

        float lp;
        float LandSample(float t, float d, ref float phase)
        {
            lp += (Noise() - lp) * 0.18f;
            return lp * Mathf.Pow(1f - t / d, 2f) * 0.55f;
        }

        float ShieldSample(float t, float d, ref float phase)
        {
            // bubbly pop: fast falling sine-ish triangle plus a puff of noise
            float k = t / d;
            phase += Mathf.Lerp(900f, 180f, Mathf.Sqrt(k)) / Rate;
            return (Triangle(phase) * 0.6f + Noise() * 0.25f * (1f - k)) * Mathf.Pow(1f - k, 1.5f) * 0.45f;
        }

        float slideLp;
        float SlideSample(float t, float d, ref float phase)
        {
            float k = t / d;
            slideLp += (Noise() - slideLp) * Mathf.Lerp(0.5f, 0.08f, k);
            return slideLp * Mathf.Sin(Mathf.PI * k) * 0.5f;
        }

        float swishLp;
        float SwishSample(float t, float d, ref float phase)
        {
            float k = t / d;
            float x = Noise();
            swishLp += (x - swishLp) * 0.35f;
            return (x - swishLp) * Mathf.Sin(Mathf.PI * k) * 0.22f;
        }

        float BumpSample(float t, float d, ref float phase)
        {
            float k = t / d;
            phase += Mathf.Lerp(160f, 70f, k) / Rate;
            return Square(phase, 0.5f) * Mathf.Pow(1f - k, 2f) * 0.35f;
        }

        /// <summary>A short arpeggio. duty &lt; 0 means triangle wave.</summary>
        AudioClip Notes(string name, float[] freqs, float[] lengths, float duty, float volume)
        {
            float total = 0f;
            foreach (var l in lengths) total += l;
            int n = Mathf.CeilToInt(total * Rate);
            var data = new float[n];
            int pos = 0;
            float phase = 0f;
            for (int k = 0; k < freqs.Length; k++)
            {
                int len = Mathf.Min(n - pos, Mathf.RoundToInt(lengths[k] * Rate));
                for (int i = 0; i < len; i++)
                {
                    float t = i / (float)Rate;
                    float env = Mathf.Clamp01(t / 0.004f) * Mathf.Pow(1f - i / (float)len, k == freqs.Length - 1 ? 1.6f : 0.6f);
                    phase += freqs[k] / Rate;
                    float s = duty < 0f ? Triangle(phase) : Square(phase, duty);
                    data[pos + i] = s * env * volume;
                }
                pos += len;
            }
            return Clip(name, data);
        }

        AudioClip MakeHit()
        {
            float d = 0.42f;
            int n = Mathf.CeilToInt(d * Rate);
            var data = new float[n];
            float phase = 0f, held = 0f;
            int holdCount = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float k = t / d;
                // crunchy sample-and-hold noise whose "pitch" drops over time
                if (holdCount-- <= 0) { held = Noise(); holdCount = 1 + (int)(k * 14f); }
                phase += Mathf.Lerp(190f, 45f, k) / Rate;
                float s = held * 0.55f + Square(phase, 0.5f) * 0.45f;
                data[i] = s * Mathf.Pow(1f - k, 1.3f) * Mathf.Clamp01(t / 0.002f) * 0.5f;
            }
            return Clip("Hit", data);
        }

        // ------------------------------------------------------------------ music
        // 8 bars of eighth notes: C | Am | F | G | C | Am | F G | C   (MIDI numbers, -1 = rest, 0 = hold previous)
        static readonly int[] Lead =
        {
            72, -1, 76, -1, 79, 76, 72, -1,
            72, -1, 76, -1, 81, 79, 76, -1,
            77, -1, 81, -1, 84, 81, 77, 76,
            74, -1, 79, -1, 83, -1, 79, -1,
            84,  0, 83, 81, 79,  0, 76,  0,
            81,  0, 79, 76, 72,  0, 76,  0,
            77,  0, 81,  0, 79,  0, 83,  0,
            84,  0,  0,  0, 79, -1, 72, -1,
        };
        static readonly int[] BassRoots = { 48, 45, 41, 43, 48, 45, 41, 48 };

        AudioClip MakeMusic()
        {
            const float bpm = 132f;
            float step = 60f / bpm / 2f;
            int steps = Lead.Length;
            int stepSamples = Mathf.RoundToInt(step * Rate);
            int n = steps * stepSamples;
            var data = new float[n];

            // bass line: root, octave, fifth, octave (bar 7 switches to G halfway)
            var bass = new int[steps];
            for (int bar = 0; bar < 8; bar++)
                for (int i = 0; i < 8; i++)
                {
                    int root = (bar == 6 && i >= 4) ? 43 : BassRoots[bar];
                    int m = i % 4;
                    bass[bar * 8 + i] = root + (m == 0 ? 0 : (m == 2 ? 7 : 12));
                }

            RenderVoice(data, Lead, stepSamples, 0.125f, 0.075f, 0.9f);
            RenderVoice(data, bass, stepSamples, -1f, 0.12f, 0.8f);

            // soft hi-hat on the off-beats
            for (int s = 1; s < steps; s += 2)
            {
                int start = s * stepSamples;
                int len = Mathf.RoundToInt(0.025f * Rate);
                float hp = 0f, prev = 0f;
                for (int i = 0; i < len && start + i < n; i++)
                {
                    float x = Noise();
                    hp = 0.7f * (hp + x - prev);   // crude high-pass
                    prev = x;
                    data[start + i] += hp * (1f - i / (float)len) * 0.035f;
                }
            }

            for (int i = 0; i < n; i++) data[i] = Mathf.Clamp(data[i], -1f, 1f);
            return Clip("Music", data);
        }

        void RenderVoice(float[] data, int[] notes, int stepSamples, float duty, float volume, float gate)
        {
            for (int s = 0; s < notes.Length; s++)
            {
                int note = notes[s];
                if (note <= 0) continue;
                int lenSteps = 1;
                while (s + lenSteps < notes.Length && notes[s + lenSteps] == 0) lenSteps++;
                int len = Mathf.RoundToInt(lenSteps * stepSamples * gate);
                int start = s * stepSamples;
                float f = MidiHz(note);
                float phase = 0f;
                for (int i = 0; i < len && start + i < data.Length; i++)
                {
                    float t = i / (float)Rate;
                    float attack = Mathf.Clamp01(t / 0.005f);
                    float decay = Mathf.Lerp(1f, 0.65f, Mathf.Clamp01(t / 0.09f));
                    float release = Mathf.Clamp01((len - i) / (0.02f * Rate));
                    phase += f / Rate;
                    float w = duty < 0f ? Triangle(phase) : Square(phase, duty);
                    data[start + i] += w * attack * decay * release * volume;
                }
            }
        }
    }
}
