using NUnit.Framework;
using Technomancer.Core;

namespace Technomancer.Tests
{
    public class SummoningCircleTests
    {
        [TestCase(ShapeId.SummonRunes)]
        [TestCase(ShapeId.SummonKana)]
        [TestCase(ShapeId.SummonStar)]
        [TestCase(ShapeId.SummonCore)]
        public void EveryLayerIsDetailedAndStaysInsideTheCircle(ShapeId id)
        {
            var def = ShapeLibrary.Get(id);
            Assert.Greater(def.strokes.Count, 10);
            foreach (var stroke in def.strokes)
            {
                Assert.GreaterOrEqual(stroke.points.Count, 2);
                foreach (var p in stroke.points)
                {
                    Assert.IsFalse(float.IsNaN(p.x) || float.IsNaN(p.y));
                    Assert.LessOrEqual(p.Magnitude, 1.001f);
                }
            }
        }
    }
}
