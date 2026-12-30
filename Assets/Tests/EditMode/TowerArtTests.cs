using System;
using System.Linq;
using NUnit.Framework;
using Technomancer.Core;

namespace Technomancer.Tests
{
    public class TowerArtTests
    {
        private static readonly TowerType[] Types = (TowerType[])Enum.GetValues(typeof(TowerType));

        [Test]
        public void EveryLevelAddsStars([ValueSource(nameof(Types))] TowerType type)
        {
            int previous = 0;
            for (int level = 1; level <= 3; level++)
            {
                int stars = ShapeLibrary.Get(ShapeLibrary.HeadFor(type, level)).stars.Count;
                Assert.Greater(stars, previous, "level " + level);
                previous = stars;
            }
        }

        [Test]
        public void EachTowerAndLevelHasItsOwnHead()
        {
            var ids = Types.SelectMany(t => Enumerable.Range(1, 3).Select(l => ShapeLibrary.HeadFor(t, l))).ToList();
            Assert.AreEqual(Types.Length * 3, ids.Distinct().Count());
            foreach (var type in Types)
                for (int level = 1; level <= 3; level++)
                    Assert.AreEqual("Head" + type + level, ShapeLibrary.HeadFor(type, level).ToString());
        }

        [Test]
        public void AutocannonHasOneBarrelPerLevel()
        {
            for (int level = 1; level <= 3; level++)
            {
                var def = ShapeLibrary.Get(ShapeLibrary.HeadFor(TowerType.Autocannon, level));
                Assert.AreEqual(level, def.stars.Count(s => s.center.x > 0.8f));
            }
        }

        [Test]
        public void ThumperUsesTheChosenColor()
        {
            Rgba c = Palette.ForTower(TowerType.Thumper);
            Assert.AreEqual(0, (int)Math.Round(c.r * 255));
            Assert.AreEqual(170, (int)Math.Round(c.g * 255));
            Assert.AreEqual(140, (int)Math.Round(c.b * 255));
        }
    }
}
