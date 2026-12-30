using NUnit.Framework;
using Technomancer.Core;

namespace Technomancer.Tests
{
    public class UpgradeTests
    {
        private static GameSession Rich(out Tower t, TowerType type = TowerType.Railgun)
        {
            var cfg = DefaultGameConfig.Create();
            cfg.economy.startingCredits = 5000;
            var s = new GameSession(cfg, 9);
            t = TestUtil.BuildNear(s, type, (s.Map.EntranceDistance + s.Map.ExitDistance) / 2f, out _);
            return s;
        }

        // The DPS table of the balance script: level 1, level 2, path A and path B against one unarmored enemy.
        // Sniper cycles are half a second shorter than in the script, which counts a pause after the last shot too.
        [TestCase(TowerType.Autocannon, 16f, 32f, 40f, 40f)]
        [TestCase(TowerType.Burst, 20.25f, 40.5f, 14f, 50f)]
        [TestCase(TowerType.Thumper, 0f, 0f, 45f, 0f)]
        [TestCase(TowerType.Railgun, 15f, 18.75f, 18.75f, 48.75f)]
        [TestCase(TowerType.Laser, 8.235f, 16.47f, 16.47f, 22.703f)]
        [TestCase(TowerType.Sniper, 22.857f, 45.714f, 53.333f, 64f)]
        public void DamagePerSecondMatchesTheDesign(TowerType type, float l1, float l2, float a, float b)
        {
            var def = DefaultGameConfig.Create().Tower(type);
            float Dps(int level, Specialization path) => UpgradeManager.ComputeStats(def, level, path).EstimatedDps(def.attackMode);
            Assert.AreEqual(l1, Dps(1, Specialization.None), 0.01f);
            Assert.AreEqual(l2, Dps(2, Specialization.None), 0.01f);
            Assert.AreEqual(a, Dps(3, Specialization.PathA), 0.01f);
            Assert.AreEqual(b, Dps(3, Specialization.PathB), 0.01f);
        }

        [Test]
        public void EveryUpgradeChangesTheTower()
        {
            var cfg = DefaultGameConfig.Create();
            Assert.IsEmpty(cfg.Validate());
            foreach (var def in cfg.towers)
            {
                Assert.AreNotEqual(def.pathA.name, def.pathB.name);
                Assert.AreNotEqual(def.stats, def.level2.stats, def.displayName);
                Assert.AreNotEqual(def.level2.stats, def.pathA.stats, def.displayName);
                Assert.AreNotEqual(def.level2.stats, def.pathB.stats, def.displayName);
                Assert.AreNotEqual(def.pathA.stats, def.pathB.stats, def.displayName);
            }
        }

        [Test]
        public void ValidationRejectsUpgradesWithoutStats()
        {
            var cfg = DefaultGameConfig.Create();
            cfg.Tower(TowerType.Laser).pathB = new UpgradeLevel();
            Assert.IsNotEmpty(cfg.Validate(), "config assets from before the level 2 rework must not load");
        }

        [Test]
        public void TowerTypesByCostListsEveryTowerCheapestFirst()
        {
            var cfg = DefaultGameConfig.Create();
            CollectionAssert.AreEqual(new[]
            {
                TowerType.Autocannon, TowerType.Burst, TowerType.Thumper,
                TowerType.Railgun, TowerType.Laser, TowerType.Sniper,
            }, cfg.TowerTypesByCost());

            // Follows the configured costs, and equal costs keep the enum order.
            foreach (var def in cfg.towers) def.cost = 50;
            cfg.Tower(TowerType.Sniper).cost = 10;
            CollectionAssert.AreEqual(new[]
            {
                TowerType.Sniper, TowerType.Railgun, TowerType.Autocannon,
                TowerType.Burst, TowerType.Thumper, TowerType.Laser,
            }, cfg.TowerTypesByCost());
        }

        [Test]
        public void OnlyTheFinalUpgradeHasOptionsAndTheChoiceIsPermanent()
        {
            var s = Rich(out var t);
            Assert.AreEqual(UpgradeResult.InvalidPath, s.TryUpgradeTower(t, Specialization.PathA), "nothing to choose at level 2");
            Assert.AreEqual(UpgradeResult.Success, s.TryUpgradeTower(t, Specialization.None));
            Assert.AreEqual(2, t.Level);
            Assert.AreEqual(Specialization.None, t.Specialization);
            Assert.AreEqual(UpgradeResult.InvalidPath, s.TryUpgradeTower(t, Specialization.None), "level 3 needs a choice");
            Assert.AreEqual(UpgradeResult.Success, s.TryUpgradeTower(t, Specialization.PathB));
            Assert.AreEqual(3, t.Level);
            Assert.AreEqual(Specialization.PathB, t.Specialization);
            Assert.AreEqual(UpgradeResult.MaxLevel, s.TryUpgradeTower(t, Specialization.PathA));
        }

        [Test]
        public void UpgradesCostCreditsAndApplyImmediately()
        {
            var s = Rich(out var t, TowerType.Autocannon);
            int before = s.Economy.Credits;
            var buffer = new UpgradeOption[2];
            Assert.AreEqual(1, s.Upgrades.GetOptions(t, buffer));
            Assert.AreEqual(2, buffer[0].targetLevel);
            Assert.Greater(buffer[0].upgradedStats.damage, buffer[0].currentStats.damage, "preview shows the effect");
            Assert.AreEqual(UpgradeResult.Success, s.TryUpgradeTower(t, buffer[0].path));
            Assert.AreEqual(before - buffer[0].cost, s.Economy.Credits);
            Assert.AreEqual(buffer[0].upgradedStats, t.Stats);
            Assert.AreEqual(2, s.Upgrades.GetOptions(t, buffer), "inspect both specialisations before buying");
            Assert.AreEqual(Specialization.PathA, buffer[0].path);
            Assert.AreEqual(Specialization.PathB, buffer[1].path);
            Assert.AreEqual(3, buffer[1].targetLevel);
            before = s.Economy.Credits;
            Assert.AreEqual(UpgradeResult.Success, s.TryUpgradeTower(t, buffer[1].path));
            Assert.AreEqual(before - buffer[1].cost, s.Economy.Credits);
            Assert.AreEqual(buffer[1].upgradedStats, t.Stats);
            Assert.AreEqual(0, s.Upgrades.GetOptions(t, buffer));
        }

        [Test]
        public void UpgradeFailsWithoutCredits()
        {
            var cfg = DefaultGameConfig.Create();
            var s = new GameSession(cfg, 9);
            var t = TestUtil.BuildNear(s, TowerType.Railgun, (s.Map.EntranceDistance + s.Map.ExitDistance) / 2f, out _);
            while (s.Economy.Credits >= cfg.Tower(TowerType.Railgun).level2.cost)
                s.Economy.TrySpend(1, CreditSink.TowerConstruction);
            int credits = s.Economy.Credits;
            Assert.AreEqual(UpgradeResult.InsufficientCredits, s.TryUpgradeTower(t, Specialization.None));
            Assert.AreEqual(1, t.Level);
            Assert.AreEqual(credits, s.Economy.Credits);
        }

        [Test]
        public void SellingRefundsSeventyPercentOfTotalInvestment()
        {
            var s = Rich(out var t, TowerType.Sniper);
            TestUtil.UpgradeTo(s, t, 3);
            var d = s.Config.Tower(TowerType.Sniper);
            int invested = d.cost + d.level2.cost + d.pathA.cost;
            Assert.AreEqual(invested, t.Invested);
            int before = s.Economy.Credits;
            int refund = s.SellTower(t);
            Assert.AreEqual((int)System.Math.Floor(invested * 0.7f), refund);
            Assert.AreEqual(before + refund, s.Economy.Credits);
            Assert.AreEqual(0, s.Towers.Count);
            Assert.AreEqual(0, s.SellTower(t), "cannot sell twice");
            Assert.IsTrue(s.Economy.IsConsistent);
        }
    }
}
