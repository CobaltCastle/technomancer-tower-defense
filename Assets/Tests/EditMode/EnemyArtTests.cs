using System;
using System.Linq;
using NUnit.Framework;
using Technomancer.Core;

namespace Technomancer.Tests
{
    public class EnemyArtTests
    {
        private static readonly EnemyType[] Types = (EnemyType[])Enum.GetValues(typeof(EnemyType));

        private static Vec2[] Points(EnemyType type, int frame) => EnemyScribbles.Frame(type, frame).strokes.SelectMany(s => s.points).ToArray();

        private static float LargestStep(Vec2[] a, Vec2[] b) => a.Zip(b, Vec2.Distance).Max();

        [Test]
        public void ScribblesKeepMovingInASeamlessLoop([ValueSource(nameof(Types))] EnemyType type)
        {
            const int last = EnemyScribbles.FrameCount - 1;
            for (int f = 0; f < last; f++)
            {
                float step = LargestStep(Points(type, f), Points(type, f + 1));
                Assert.Greater(step, 0.005f, "frame " + f + " stands still");
                Assert.Less(step, 0.35f, "frame " + f + " jumps");
            }
            Assert.Less(LargestStep(Points(type, last), Points(type, 0)), 0.35f, "the loop jumps when it restarts");
        }

        [Test]
        public void ScribblesFillTheEnemysCircle([ValueSource(nameof(Types))] EnemyType type)
        {
            for (int f = 0; f < EnemyScribbles.FrameCount; f++)
            {
                float reach = Points(type, f).Max(p => p.Magnitude);
                Assert.That(reach, Is.InRange(0.9f, 1.5f), "frame " + f);
            }
        }

        [Test]
        public void ScribblesHaveNoSymmetry([ValueSource(nameof(Types))] EnemyType type)
        {
            // Share of the outline's reach that differs between the shape and its turned or mirrored copy.
            float[] reach = Outline(Points(type, 0));
            int n = reach.Length;
            for (int turn = 1; turn < n; turn++)
                Assert.Greater(Difference(reach, i => reach[(i + turn) % n]), 0.03f, "turned by " + turn * 360 / n);
            for (int axis = 0; axis < n; axis++)
                Assert.Greater(Difference(reach, i => reach[(axis - i + 2 * n) % n]), 0.03f, "mirrored at " + axis);
        }

        private static float[] Outline(Vec2[] points)
        {
            var reach = new float[24];
            foreach (var p in points)
            {
                int i = (int)((p.AngleDegrees + 360f) / 15f) % 24;
                reach[i] = Math.Max(reach[i], p.Magnitude);
            }
            return reach;
        }

        private static float Difference(float[] a, Func<int, float> b) => a.Select((v, i) => Math.Abs(v - b(i))).Sum() / a.Sum();
    }
}
