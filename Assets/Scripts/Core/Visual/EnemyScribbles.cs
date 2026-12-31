using System;
using System.Collections.Generic;

namespace Technomancer.Core
{
    /// <summary>
    /// Enemy artwork: one long, chaotic line per type that keeps squirming. The motion is a seamless loop of
    /// <see cref="FrameCount"/> frames, so the Unity layer can build each frame once and share it between enemies.
    /// </summary>
    public static class EnemyScribbles
    {
        public const int FrameCount = 90;
        public const float LoopSeconds = 3f;

        private const float Tau = (float)(Math.PI * 2.0);

        /// <summary>
        /// Smooth noise along the line: a few sine waves with random phases. Whole numbers of waves along the line and of
        /// cycles per loop keep both the line and the motion closed.
        /// </summary>
        private sealed class Noise
        {
            private const int Waves = 4;
            private readonly int[] _along = new int[Waves], _cycles = new int[Waves];
            private readonly float[] _phase = new float[Waves];

            public Noise(Rng rng, int minWaves, int maxWaves)
            {
                for (int i = 0; i < Waves; i++)
                {
                    _along[i] = rng.Range(minWaves, maxWaves + 1);
                    _cycles[i] = rng.Range(1, 3) * (i % 2 == 0 ? 1 : -1);
                    _phase[i] = rng.Range(0f, Tau);
                }
            }

            /// <summary>About -1 to 1. Both arguments run from 0 to 1.</summary>
            public float At(float along, float time)
            {
                float sum = 0f;
                for (int i = 0; i < Waves; i++) sum += Sin(Tau * (_along[i] * along + _cycles[i] * time) + _phase[i]);
                return sum / (Waves * 0.6f);
            }
        }

        /// <summary>The scribble of an enemy type at one frame of its loop (radius about 1, +X = forward).</summary>
        public static ShapeDef Frame(EnemyType type, int frame)
        {
            float time = (frame % FrameCount) / (float)FrameCount;
            var rng = Rng.Derive(71, (int)type);
            var line = new ShapeStroke { closed = true, width = 0.38f };
            switch (type)
            {
                case EnemyType.Scout: Spikes(line.points, rng, time); break;
                case EnemyType.Tank: YarnBall(line.points, rng, time); break;
                case EnemyType.Armored: Curls(line.points, rng, time); break;
                default: Tangle(line.points, rng, time); break;
            }
            var def = new ShapeDef();
            def.strokes.Add(line);
            return def;
        }

        /// <summary>Loose loops of every size around a wandering centre.</summary>
        private static void Tangle(List<Vec2> points, Rng rng, float time)
        {
            const int count = 300, turns = 13;
            Noise radius = new Noise(rng, 5, 19), bend = new Noise(rng, 2, 9), x = new Noise(rng, 2, 7), y = new Noise(rng, 2, 7);
            for (int i = 0; i < count; i++)
            {
                float u = i / (float)count;
                float angle = Tau * turns * u + 1.3f * bend.At(u, time);
                float r = 0.5f + 0.36f * radius.At(u, time);
                points.Add(new Vec2(r * Cos(angle) + 0.32f * x.At(u, time), r * Sin(angle) + 0.32f * y.At(u, time)));
            }
        }

        /// <summary>Needles of uneven length that shoot in and out of a knot, longest towards the back.</summary>
        private static void Spikes(List<Vec2> points, Rng rng, float time)
        {
            const int count = 34;
            Noise length = new Noise(rng, 5, 16), sway = new Noise(rng, 3, 12);
            for (int i = 0; i < count; i++)
            {
                float u = i / (float)count;
                float angle = rng.Range(0f, Tau), reach = rng.Range(0.45f, 1f);
                float knotAngle = rng.Range(0f, Tau), knot = rng.Range(0f, 0.16f);
                angle += 0.3f * sway.At(u, time);
                float back = 0.5f - 0.5f * Cos(angle);
                float r = reach * (0.72f + 0.5f * back) * (1f + 0.35f * length.At(u, time));
                points.Add(new Vec2(0.15f + knot * Cos(knotAngle), knot * Sin(knotAngle)));
                points.Add(new Vec2(0.15f + r * Cos(angle), r * Sin(angle)));
            }
        }

        /// <summary>A heavy ball of wound thread, lumpy and with a few loops coming loose.</summary>
        private static void YarnBall(List<Vec2> points, Rng rng, float time)
        {
            const int count = 440, turns = 18;
            Noise tilt = new Noise(rng, 2, 6), squash = new Noise(rng, 3, 9), size = new Noise(rng, 7, 23), x = new Noise(rng, 2, 6), y = new Noise(rng, 2, 6);
            for (int i = 0; i < count; i++)
            {
                float u = i / (float)count;
                float angle = Tau * turns * u, axis = 1.8f * tilt.At(u, time);
                float r = 0.86f + 0.17f * size.At(u, time);
                // Each turn is a circle seen at a changing slant, as thread on a ball would be.
                var p = new Vec2(r * Cos(angle), r * Sin(angle) * (0.75f * squash.At(u, time)));
                float c = Cos(axis), s = Sin(axis);
                points.Add(new Vec2(p.x * c - p.y * s + 0.16f * x.At(u, time), p.x * s + p.y * c + 0.16f * y.At(u, time)));
            }
        }

        /// <summary>Small tight curls packed together like wire wool.</summary>
        private static void Curls(List<Vec2> points, Rng rng, float time)
        {
            const int count = 440, curls = 37;
            Noise reach = new Noise(rng, 3, 9), bend = new Noise(rng, 1, 5), curl = new Noise(rng, 6, 20);
            for (int i = 0; i < count; i++)
            {
                float u = i / (float)count;
                float around = Tau * 4f * u + 1.2f * bend.At(u, time);
                float r = 0.56f + 0.4f * reach.At(u, time);
                float angle = Tau * (curls * u + time), size = 0.23f + 0.09f * curl.At(u, time);
                points.Add(new Vec2(r * Cos(around) + size * Cos(angle), r * Sin(around) + size * Sin(angle)));
            }
        }

        private static float Sin(float v) => (float)Math.Sin(v);
        private static float Cos(float v) => (float)Math.Cos(v);
    }
}
