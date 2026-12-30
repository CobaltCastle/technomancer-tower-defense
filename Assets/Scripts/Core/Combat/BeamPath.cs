using System;

namespace Technomancer.Core
{
    /// <summary>Traces a beam that bounces off the edges of the battlefield like a mirror.</summary>
    public static class BeamPath
    {
        public const int MaxReflections = 4;
        /// <summary>Points needed for the longest path: the start, every bounce and the end.</summary>
        public const int MaxPoints = MaxReflections + 2;

        /// <summary>
        /// Writes the corners of the beam into <paramref name="points"/> and returns how many there are.
        /// The last leg has no visible end: it is <paramref name="lastLeg"/> long, which should reach past the screen.
        /// </summary>
        public static int Trace(Rect2 field, Vec2 start, Vec2 dir, int reflections, float lastLeg, Vec2[] points)
        {
            int n = 0;
            Vec2 at = start;
            points[n++] = at;
            for (int i = 0; i < reflections; i++)
            {
                float tx = ExitTime(at.x, dir.x, field.xMin, field.xMax);
                float ty = ExitTime(at.y, dir.y, field.yMin, field.yMax);
                float t = Math.Min(tx, ty);
                at += dir * t;
                points[n++] = at;
                // In an exact corner both directions flip.
                if (tx <= t + 1e-5f) dir.x = -dir.x;
                if (ty <= t + 1e-5f) dir.y = -dir.y;
            }
            points[n++] = at + dir * lastLeg;
            return n;
        }

        private static float ExitTime(float p, float d, float min, float max)
        {
            if (Math.Abs(d) < 1e-6f) return float.PositiveInfinity;
            return Math.Max(0f, ((d > 0f ? max : min) - p) / d);
        }
    }
}
