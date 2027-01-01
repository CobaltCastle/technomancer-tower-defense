using System;
using System.Collections.Generic;

namespace Technomancer.Core
{
    /// <summary>One tongue of a fire: a tapered flame along a swaying spine, from its base to its tip (+Y = up).</summary>
    public sealed class FlameTongue
    {
        public readonly Vec2[] spine = new Vec2[FlameSteps];
        /// <summary>Half the width of the flame at each point of the spine.</summary>
        public readonly float[] halfWidth = new float[FlameSteps];
        /// <summary>0 when the flame flares up or dies, 1 at its height.</summary>
        public float strength;
        /// <summary>Where the flame stands: 1 is closest to the viewer, 0 beside the enemy, -1 right behind it.</summary>
        public float depth;

        public const int FlameSteps = 9;
    }

    /// <summary>
    /// Artwork of the effects that towers have on enemies (radius about 1 = the enemy's radius), and the rhythm of the
    /// Railgun's charge. Like the scribbles, everything comes in a fixed number of frames that the Unity layer builds once.
    /// </summary>
    public static class StatusEffects
    {
        private const float Tau = (float)(Math.PI * 2.0);

        // ------------------------------------------------------------------ Railgun charge

        /// <summary>
        /// Brightness (0 to 1) of a charging Railgun. It flashes slowly after a shot, then faster and faster, and peaks
        /// when the tower is ready to fire.
        /// </summary>
        public static float ChargeFlash(float readiness)
        {
            float p = MathUtil.Clamp01(readiness);
            return 0.5f - 0.5f * (float)Math.Cos(Tau * (p + 5.5f * p * p));
        }

        // ------------------------------------------------------------------ Lightning

        public const int LightningVariants = 12;

        /// <summary>A jagged bolt from (0, 0) to (1, 0), with two short forks.</summary>
        public static ShapeDef Bolt(int variant)
        {
            var rng = Rng.Derive(907, variant);
            var def = new ShapeDef();
            var main = Jagged(rng, new Vec2(0f, 0f), new Vec2(1f, 0f), 9, 0.075f);
            def.Path(false, 1f, 0.2f, main);
            for (int i = 0; i < 2; i++)
            {
                Vec2 from = main[rng.Range(2, 7)];
                float side = i == 0 ? 1f : -1f;
                def.Path(false, 0.5f, 0.05f, Jagged(rng, from, from + new Vec2(rng.Range(0.12f, 0.22f), side * rng.Range(0.08f, 0.15f)), 3, 0.03f));
            }
            return def;
        }

        /// <summary>Current coursing through an enemy: jagged arcs that cross its body and leap out of it.</summary>
        public static ShapeDef Shock(int variant)
        {
            var rng = Rng.Derive(911, variant);
            var def = new ShapeDef();
            float turn = rng.Range(0f, 360f);
            for (int i = 0; i < 3; i++)
            {
                float angle = turn + i * 120f + rng.Range(-30f, 30f);
                Vec2 from = Vec2.FromAngleDegrees(angle) * rng.Range(1.1f, 1.5f);
                Vec2 to = Vec2.FromAngleDegrees(angle + 180f + rng.Range(-65f, 65f)) * rng.Range(0.7f, 1.3f);
                var arc = Jagged(rng, from, to, 8, 0.2f);
                def.Path(false, 1f, 0.15f, arc);
                Vec2 fork = arc[rng.Range(2, 6)];
                def.Path(false, 0.55f, 0.05f, Jagged(rng, fork, fork + Vec2.FromAngleDegrees(rng.Range(0f, 360f)) * rng.Range(0.5f, 0.8f), 4, 0.1f));
            }
            return def;
        }

        /// <summary>A line whose inner points are thrown to alternating sides.</summary>
        private static Vec2[] Jagged(Rng rng, Vec2 from, Vec2 to, int steps, float throwBy)
        {
            var points = new Vec2[steps + 1];
            Vec2 side = (to - from).Normalized.Perp;
            float sign = rng.Chance(0.5f) ? 1f : -1f;
            for (int i = 0; i <= steps; i++)
            {
                bool end = i == 0 || i == steps;
                float t = end ? i / (float)steps : (i + rng.Range(-0.3f, 0.3f)) / steps;
                points[i] = Vec2.Lerp(from, to, t) + side * (end ? 0f : sign * throwBy * rng.Range(0.25f, 1f));
                sign = -sign;
            }
            return points;
        }

        // ------------------------------------------------------------------ Fire

        public const int FireFrames = 30;
        public const float FireLoopSeconds = 1f;
        private const int Tongues = 16;

        /// <summary>
        /// A fire that engulfs an enemy, at one frame of a seamless loop, sorted from back to front. The flames stand in a ring
        /// around the enemy, seen slightly from above, and circle it while they flare up, lick upwards and die.
        /// </summary>
        public static FlameTongue[] Fire(int frame)
        {
            float time = (frame % FireFrames) / (float)FireFrames;
            var rng = new Rng(419);
            var tongues = new FlameTongue[Tongues];
            for (int i = 0; i < Tongues; i++)
            {
                float life = time + i * 0.382f + rng.Range(0f, 0.1f);
                life -= (float)Math.Floor(life);
                float swayPhase = rng.Range(0f, Tau), size = rng.Range(0.8f, 1.2f);
                // The middle of a flame's walk decides whether it is in front, so that none of them passes through the enemy.
                float angle = Tau * (i + 0.5f) / Tongues, walk = angle + 0.5f * (life - 0.5f);
                var flame = new FlameTongue { strength = (float)Math.Sin(Math.PI * life), depth = -(float)Math.Sin(angle) };
                float near = 1f + 0.18f * flame.depth; // closer flames look bigger
                float height = near * size * 1.6f * (0.35f + 0.65f * flame.strength);
                float width = near * size * 0.3f * (0.5f + 0.5f * flame.strength);
                float across = (float)Math.Cos(walk);
                var root = new Vec2(across * 0.88f, 0.5f * (float)Math.Sin(walk) - 0.35f + 0.3f * life);
                for (int k = 0; k < FlameTongue.FlameSteps; k++)
                {
                    float t = k / (float)(FlameTongue.FlameSteps - 1);
                    float sway = 0.18f * t * (float)Math.Sin(Tau * (2f * time - 0.9f * t) + swayPhase);
                    // Flames lean towards the middle as they rise, like the sides of a cone.
                    flame.spine[k] = root + new Vec2(sway - 0.5f * across * t * t, height * t);
                    // Round at the base, widest a quarter of the way up, pointed at the tip.
                    flame.halfWidth[k] = width * (t < 0.25f ? (float)Math.Sqrt(1f - (1f - 4f * t) * (1f - 4f * t)) : (float)Math.Pow((1f - t) / 0.75f, 1.2));
                }
                tongues[i] = flame;
            }
            Array.Sort(tongues, (a, b) => a.depth.CompareTo(b.depth));
            return tongues;
        }
    }
}
