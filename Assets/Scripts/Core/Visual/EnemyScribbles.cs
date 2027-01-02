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
            // The Standard's ball looks best with the seed it had when it was the Tank's.
            var rng = Rng.Derive(71, type == EnemyType.Standard ? (int)EnemyType.Tank : (int)type);
            // Standards are small, so a thinner line keeps the ball from filling up.
            var line = new ShapeStroke { closed = true, width = type == EnemyType.Standard ? 0.3f : 0.38f };
            switch (type)
            {
                case EnemyType.Scout: Spikes(line.points, rng, time); break;
                case EnemyType.Tank: Thorns(line.points, rng, time); break;
                case EnemyType.Armored: Blocks(line.points, rng, time); break;
                default: YarnBall(line.points, rng, time); break;
            }
            var def = new ShapeDef();
            def.strokes.Add(line);
            return def;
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

        /// <summary>A ball of wound thread, lumpy and with a few loops coming loose.</summary>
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

        /// <summary>
        /// A heavy, jagged scrawl: bowed strokes dashed back and forth across the body, with a sharp corner at each end.
        /// The corners are wide where a Scout's needles are thin.
        /// </summary>
        private static void Thorns(List<Vec2> points, Rng rng, float time)
        {
            const int corners = 46, steps = 7;
            Noise reach = new Noise(rng, 5, 19), sway = new Noise(rng, 3, 13), bow = new Noise(rng, 4, 17);
            var corner = new Vec2[corners];
            float angle = 0f;
            for (int i = 0; i < corners; i++)
            {
                float u = i / (float)corners;
                // Each stroke crosses to somewhere on the far side.
                angle += rng.Range(0.3f, 0.7f) * Tau;
                float r = rng.Range(0.62f, 1f) * (1f + 0.22f * reach.At(u, time));
                float a = angle + 0.35f * sway.At(u, time);
                corner[i] = new Vec2(r * Cos(a), r * Sin(a));
            }
            for (int i = 0; i < corners; i++)
            {
                Vec2 from = corner[i], to = corner[(i + 1) % corners];
                Vec2 side = (to - from).Perp * (0.2f * bow.At(i / (float)corners, time));
                for (int k = 0; k < steps; k++)
                {
                    float t = k / (float)steps;
                    points.Add(Vec2.Lerp(from, to, t) + side * (4f * t * (1f - t)));
                }
            }
        }

        /// <summary>
        /// A boxy scrawl of nothing but straight lines: strokes that run back and forth and up and down in turn, and always
        /// meet at right angles.
        /// </summary>
        private static void Blocks(List<Vec2> points, Rng rng, float time)
        {
            const int count = 22;
            Noise slideX = new Noise(rng, 3, 10), slideY = new Noise(rng, 3, 10);
            float[] x = new float[count], y = new float[count];
            for (int i = 0; i < count; i++)
            {
                float u = i / (float)count, side = i % 2 == 0 ? 1f : -1f;
                // Each stroke crosses to the other side, and a third of them run along the edge, which keeps the outline square.
                x[i] = side * (i % 3 == 0 ? 0.84f : rng.Range(0.12f, 0.84f)) + 0.13f * slideX.At(u, time);
                y[i] = side * (i % 3 == 1 ? 0.84f : rng.Range(0.12f, 0.84f)) + 0.13f * slideY.At(u, time);
            }
            for (int i = 0; i < count; i++)
            {
                points.Add(new Vec2(x[i], y[i]));
                points.Add(new Vec2(x[(i + 1) % count], y[i]));
            }
        }

        private static float Sin(float v) => (float)Math.Sin(v);
        private static float Cos(float v) => (float)Math.Cos(v);
    }
}
