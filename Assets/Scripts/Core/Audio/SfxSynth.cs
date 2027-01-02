using System;

namespace Technomancer.Core
{
    /// <summary>
    /// Procedural sound-effect synthesiser. Every effect is generated from oscillators, noise and
    /// envelopes. The tower upgrade is the exception in the game: a recording in Resources/Sounds replaces it.
    /// </summary>
    public static class SfxSynth
    {
        private const float TwoPi = (float)(Math.PI * 2.0);

        public static float[] Render(SoundId id, int sampleRate)
        {
            switch (id)
            {
                // The noise seeds are part of each sound: another seed changes how it sounds.
                case SoundId.StandardDestroyed: return Shatter(sampleRate, new Rng(1006), 1f, 1f);
                case SoundId.ScoutDestroyed: return GlassBreak(sampleRate, new Rng(1017));
                case SoundId.TankDestroyed: return Shatter(sampleRate, new Rng(1018), 0.4f, 0.12f);
                case SoundId.ArmoredDestroyed: return MetalHit(sampleRate, new Rng(1019));
                case SoundId.TowerBuilt: return PowerUp(sampleRate);
                case SoundId.TowerUpgraded: return Arpeggio(sampleRate, new[] { 0, 4, 7, 12, 16 }, 0.065f, 587.33f, 0.45f, true);
                case SoundId.EnemyEscaped: return Alarm(sampleRate);
                case SoundId.WaveStart: return Swell(sampleRate, new Rng(1010));
                case SoundId.WaveComplete: return Arpeggio(sampleRate, new[] { 0, 3, 7, 10, 12 }, 0.09f, 440f, 0.4f, true);
                case SoundId.GameOver: return PowerDown(sampleRate, new Rng(1011));
                case SoundId.UiClick: return Blip(sampleRate, 1320f, 0.035f);
                case SoundId.TowerSold: return Arpeggio(sampleRate, new[] { 12, 7, 0 }, 0.06f, 440f, 0.4f, false);
                case SoundId.Invalid: return Buzz(sampleRate);
                default: return new float[1];
            }
        }

        private static float[] Buffer(int sr, float seconds) => new float[Math.Max(1, (int)(sr * seconds))];

        private static float Env(float t, float attack, float decay)
        {
            if (t < attack) return t / attack;
            return (float)Math.Exp(-(t - attack) / decay);
        }

        private static float Saw(float phase) => 2f * (phase - (float)Math.Floor(phase + 0.5f));
        private static float Square(float phase, float duty = 0.5f) => (phase - (float)Math.Floor(phase)) < duty ? 1f : -1f;
        private static float Tri(float phase) => 1f - 4f * Math.Abs((phase - (float)Math.Floor(phase)) - 0.5f);

        private static void Normalize(float[] b, float peak)
        {
            float max = 1e-6f;
            for (int i = 0; i < b.Length; i++) max = Math.Max(max, Math.Abs(b[i]));
            float g = peak / max;
            for (int i = 0; i < b.Length; i++) b[i] *= g;
            // Tiny fades to avoid clicks.
            int fade = Math.Min(b.Length / 4, 64);
            for (int i = 0; i < fade; i++)
            {
                float k = i / (float)fade;
                b[i] *= k;
                b[b.Length - 1 - i] *= k;
            }
        }

        /// <summary>Rounds off the sharpest peaks, so a sound with a hard attack is as loud as the others.</summary>
        private static void Saturate(float[] b, float drive)
        {
            Normalize(b, drive);
            for (int i = 0; i < b.Length; i++) b[i] = (float)Math.Tanh(b[i]);
        }

        /// <summary>Fades the end of a sound that would otherwise still be ringing when it stops.</summary>
        private static void FadeOut(float[] b, int sr, float seconds)
        {
            int count = Math.Min(b.Length, (int)(sr * seconds));
            for (int i = 0; i < count; i++) b[b.Length - 1 - i] *= i / (float)count;
        }

        /// <summary>Length of every enemy death sound.</summary>
        private const float DeathSeconds = 0.3f;

        /// <summary>
        /// Three falling chimes over a burst of noise. <paramref name="pitch"/> scales the chimes, and
        /// <paramref name="noiseTone"/> darkens the noise (1 leaves it white).
        /// </summary>
        private static float[] Shatter(int sr, Rng n, float pitch, float noiseTone)
        {
            var b = Buffer(sr, DeathSeconds);
            float[] freqs = { 1760f * pitch, 1320f * pitch, 990f * pitch };
            float lp = 0f;
            float noiseGain = 0.5f / (float)Math.Sqrt(noiseTone);
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)sr;
                float v = 0f;
                for (int k = 0; k < freqs.Length; k++)
                {
                    float start = k * 0.035f;
                    if (t < start) continue;
                    float tt = t - start;
                    v += (float)Math.Sin(TwoPi * freqs[k] * tt) * Env(tt, 0.001f, 0.05f) * 0.5f;
                }
                lp += (n.Range(-1f, 1f) - lp) * noiseTone;
                v += lp * Env(t, 0.001f, 0.035f) * noiseGain;
                b[i] = v;
            }
            Normalize(b, 0.7f);
            return b;
        }

        /// <summary>A sharp crack, then a scatter of small high shards that ring out of tune with each other.</summary>
        private static float[] GlassBreak(int sr, Rng n)
        {
            var b = Buffer(sr, DeathSeconds);
            float hp = 0f, prev = 0f;
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)sr;
                float x = n.Range(-1f, 1f);
                hp = 0.6f * (hp + x - prev);
                prev = x;
                b[i] = hp * (Env(t, 0.0005f, 0.012f) * 1.2f + Env(t, 0.002f, 0.06f) * 0.2f);
            }
            const int shards = 22;
            for (int k = 0; k < shards; k++)
            {
                // The first few ring at the moment of the break. The rest fall after it, ever more quietly.
                float at = k < 5 ? k * 0.002f : n.Range(0.015f, 0.2f);
                float f = n.Range(2600f, 7800f);
                float ring = n.Range(0.012f, 0.04f);
                float gain = n.Range(0.2f, 0.45f) * (float)Math.Exp(-at * 6f);
                int start = (int)(at * sr);
                for (int i = start; i < b.Length; i++)
                {
                    float t = (i - start) / (float)sr;
                    float tone = (float)Math.Sin(TwoPi * f * t) + 0.4f * (float)Math.Sin(TwoPi * f * 1.37f * t);
                    b[i] += tone * Env(t, 0.0005f, ring) * gain;
                }
            }
            FadeOut(b, sr, 0.05f);
            Saturate(b, 2.5f);
            Normalize(b, 0.8f);
            return b;
        }

        /// <summary>A short whoosh into a struck metal plate: a clank, a few clashing ringing tones and a low body.</summary>
        private static float[] MetalHit(int sr, Rng n)
        {
            const float hit = 0.04f;
            var b = Buffer(sr, DeathSeconds);
            float[] freqs = { 184f, 434f, 584f, 1375f, 1647f, 2294f, 4119f };
            float[] gains = { 0.5f, 0.35f, 0.5f, 0.4f, 0.3f, 0.4f, 0.55f };
            float[] rings = { 0.09f, 0.05f, 0.08f, 0.07f, 0.05f, 0.08f, 0.09f };
            float low = 0f, band = 0f;
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)sr;
                float x = n.Range(-1f, 1f);
                // Band of noise around 550 Hz that swells up to the hit.
                float w = TwoPi * 550f / sr;
                band += w * (x - low - 0.7f * band);
                low += w * band;
                float v = band * 1.6f * (t < hit ? (t / hit) * (t / hit) : (float)Math.Exp(-(t - hit) / 0.02f));
                if (t >= hit)
                {
                    float tt = t - hit;
                    v += x * Env(tt, 0.0005f, 0.008f) * 0.9f;
                    for (int k = 0; k < freqs.Length; k++)
                        v += (float)Math.Sin(TwoPi * freqs[k] * tt) * Env(tt, 0.0005f, rings[k]) * gains[k];
                }
                b[i] = v;
            }
            FadeOut(b, sr, 0.06f);
            Saturate(b, 2.5f);
            Normalize(b, 0.8f);
            return b;
        }

        /// <summary>A machine coming online: a hum that spins up and brightens, then locks onto a steady bright tone.</summary>
        private static float[] PowerUp(int sr)
        {
            const float length = 0.9f, rise = 0.55f;
            var b = Buffer(sr, length);
            float p1 = 0f, p2 = 0f, chime = 0f, lp = 0f;
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)sr;
                float k = Math.Min(1f, t / rise);
                float eased = k * k * (3f - 2f * k);
                float f = 110f * (float)Math.Pow(2.0, 2.0 * eased); // 110 Hz up two octaves to 440 Hz
                p1 += f / sr;
                p2 += f * 1.498f / sr;
                float raw = Saw(p1) * 0.5f + Saw(p2) * 0.3f + Tri(p1 * 0.5f) * 0.3f;
                lp += (raw - lp) * (0.06f + 0.34f * eased);
                float throb = 1f - 0.3f * (1f - eased) * (0.5f + 0.5f * (float)Math.Sin(TwoPi * 18f * t));
                float env = Math.Min(1f, t / 0.04f) * (0.45f + 0.55f * eased);
                if (t > rise) env *= (float)Math.Exp(-(t - rise) / 0.13f);
                float v = lp * throb * env;
                if (t > rise)
                {
                    chime += 880f / sr;
                    v += ((float)Math.Sin(chime * TwoPi) + 0.5f * (float)Math.Sin(chime * 1.5f * TwoPi)) * Env(t - rise, 0.006f, 0.11f) * 0.3f;
                }
                b[i] = v;
            }
            FadeOut(b, sr, 0.1f);
            Normalize(b, 0.6f);
            return b;
        }

        /// <summary>
        /// A machine losing power: a steady hum of clashing low tones that winds down ever faster, then dies away.
        /// </summary>
        private static float[] PowerDown(int sr, Rng n)
        {
            const float length = 3f;
            var b = Buffer(sr, length);
            // Ratios to the lowest tone. The upper ones keep the hum audible on a phone's small speaker.
            float[] ratios = { 1f, 1.95f, 2.45f, 3f, 5.8f };
            float[] gains = { 0.9f, 0.4f, 0.6f, 0.4f, 0.2f };
            var phases = new float[ratios.Length];
            float lp = 0f, air = 0f;
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)sr;
                float k = t / length;
                float drop = (float)Math.Pow(2.0, -2.3 * Math.Pow(k, 1.5)); // falls a little over two octaves
                float v = 0f;
                for (int h = 0; h < ratios.Length; h++)
                {
                    phases[h] += 120f * ratios[h] * drop / sr;
                    v += (Saw(phases[h]) * 0.5f + (float)Math.Sin(phases[h] * TwoPi) * 0.5f) * gains[h];
                }
                lp += (v - lp) * (0.03f + 0.2f * drop);
                air += (n.Range(-1f, 1f) - air) * 0.08f * drop;
                float env = Math.Min(1f, t / 0.02f) * (k < 0.55f ? 1f : (float)Math.Cos((k - 0.55f) / 0.45f * Math.PI * 0.5));
                b[i] = (lp + air * 0.4f) * env;
            }
            Normalize(b, 0.8f);
            return b;
        }

        private static float[] Arpeggio(int sr, int[] semitones, float noteLength, float root, float decay, bool shimmer)
        {
            float total = semitones.Length * noteLength + decay;
            var b = Buffer(sr, total);
            for (int k = 0; k < semitones.Length; k++)
            {
                float f = root * (float)Math.Pow(2.0, semitones[k] / 12.0);
                int start = (int)(k * noteLength * sr);
                float phase = 0f, phase2 = 0f;
                for (int i = start; i < b.Length; i++)
                {
                    float t = (i - start) / (float)sr;
                    phase += f / sr;
                    phase2 += f * 2.005f / sr;
                    float v = Square(phase, 0.25f) * 0.35f + Tri(phase) * 0.5f;
                    if (shimmer) v += (float)Math.Sin(phase2 * TwoPi) * 0.25f;
                    b[i] += v * Env(t, 0.003f, decay * 0.35f);
                }
            }
            Normalize(b, 0.6f);
            return b;
        }

        private static float[] Alarm(int sr)
        {
            var b = Buffer(sr, 0.45f);
            float phase = 0f, lp = 0f;
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)sr;
                float f = t < 0.18f ? 392f : 261.6f;
                phase += f / sr;
                lp += (Saw(phase) - lp) * 0.2f;
                float env = (t < 0.18f ? Env(t, 0.005f, 0.12f) : Env(t - 0.18f, 0.005f, 0.15f));
                b[i] = lp * env;
            }
            Normalize(b, 0.7f);
            return b;
        }

        private static float[] Swell(int sr, Rng n)
        {
            var b = Buffer(sr, 1.0f);
            float[] chord = { 220f, 261.63f, 329.63f, 440f };
            var phases = new float[chord.Length * 2];
            float lp = 0f;
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)sr;
                float v = 0f;
                for (int k = 0; k < chord.Length; k++)
                {
                    phases[k * 2] += chord[k] * 1.003f / sr;
                    phases[k * 2 + 1] += chord[k] * 0.997f / sr;
                    v += Saw(phases[k * 2]) + Saw(phases[k * 2 + 1]);
                }
                float cutoff = 0.02f + 0.25f * MathUtil.Clamp01(t / 0.6f);
                lp += (v * 0.12f - lp) * cutoff;
                float env = t < 0.55f ? t / 0.55f : Math.Max(0f, 1f - (t - 0.55f) / 0.45f);
                b[i] = lp * env;
            }
            Normalize(b, 0.6f);
            return b;
        }

        private static float[] Blip(int sr, float f, float length)
        {
            var b = Buffer(sr, length);
            float phase = 0f;
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)sr;
                phase += f / sr;
                b[i] = Tri(phase) * Env(t, 0.001f, length * 0.35f);
            }
            Normalize(b, 0.5f);
            return b;
        }

        private static float[] Buzz(int sr)
        {
            var b = Buffer(sr, 0.14f);
            float phase = 0f;
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)sr;
                phase += 110f / sr;
                b[i] = Square(phase) * 0.5f * Env(t, 0.002f, 0.06f);
            }
            Normalize(b, 0.45f);
            return b;
        }
    }
}
