using System.Collections.Generic;
using NUnit.Framework;
using Technomancer.Core;

namespace Technomancer.Tests
{
    public class TowerCombatTests
    {
        private static List<float> RecordFireTimes(GameSession s, Tower t)
        {
            var times = new List<float>();
            s.Events.TowerFired += tw => { if (tw == t) times.Add(s.SimTime); };
            return times;
        }

        private static float RoadDistanceNear(GameSession s, Vec2 p)
        {
            float best = 0f, bestD = float.MaxValue;
            for (int i = 0; i < s.Map.Road.PointCount; i++)
            {
                float d = Vec2.Distance(s.Map.Road.Point(i), p);
                if (d < bestD) { bestD = d; best = s.Map.Road.DistanceAt(i); }
            }
            return best;
        }

        private static GameSession Setup(TowerType type, out Tower tower, out float targetDistance)
        {
            var s = new GameSession(TestUtil.StationaryEnemies(), 21);
            float mid = (s.Map.EntranceDistance + s.Map.ExitDistance) * 0.5f;
            tower = TestUtil.BuildNear(s, type, mid, out var roadPoint);
            targetDistance = RoadDistanceNear(s, roadPoint);
            return s;
        }

        [TestCase(TowerType.Railgun)]
        [TestCase(TowerType.Autocannon)]
        [TestCase(TowerType.Burst)]
        [TestCase(TowerType.Laser)]
        [TestCase(TowerType.Sniper)]
        public void EveryDamageTowerKillsEnemiesInRange(TowerType type)
        {
            var cfg = DefaultGameConfig.Create();
            foreach (var e in cfg.enemies) e.speed = 0.0001f;
            cfg.economy.startingCredits = 10000;
            var s = new GameSession(cfg, 21);
            float mid = (s.Map.EntranceDistance + s.Map.ExitDistance) * 0.5f;
            var tower = TestUtil.BuildNear(s, type, mid, out var rp);
            var e1 = s.DebugSpawn(EnemyType.Standard, RoadDistanceNear(s, rp));
            int kills = 0;
            s.Events.EnemyKilled += (e, t) => { if (t == tower) kills++; };
            TestUtil.Run(s, 25f);
            Assert.AreEqual(1, kills, type + " should kill a standard enemy in range");
            Assert.AreEqual(1, tower.Kills);
            Assert.Greater(tower.DamageDealt, 0f);
        }

        [Test]
        public void RailgunFiresOnceEveryTwoSeconds()
        {
            var s = Setup(TowerType.Railgun, out var t, out float d);
            s.DebugSpawn(EnemyType.Tank, d);
            var times = RecordFireTimes(s, t);
            TestUtil.Run(s, 30.5f);
            Assert.That(times.Count, Is.InRange(15, 16));
            for (int i = 1; i < times.Count; i++) Assert.AreEqual(2f, times[i] - times[i - 1], 0.05f);
        }

        [TestCase(1, Specialization.None, 15f)]
        [TestCase(2, Specialization.None, 18.75f)]
        [TestCase(3, Specialization.PathA, 18.75f)]
        [TestCase(3, Specialization.PathB, 48.75f)]
        public void SlowerRailgunKeepsItsDamagePerSecond(int level, Specialization path, float dps)
        {
            var s = Setup(TowerType.Railgun, out var t, out _);
            TestUtil.UpgradeTo(s, t, level, path);
            Assert.AreEqual(dps, t.Stats.EstimatedDps(t.Mode), 0.01f);
        }

        [TestCase(1, Specialization.None)]
        [TestCase(2, Specialization.None)]
        [TestCase(3, Specialization.PathA)]
        [TestCase(3, Specialization.PathB)]
        public void ThumperChangesTheColorOfSlowedEnemies(int level, Specialization path)
        {
            var s = Setup(TowerType.Thumper, out var t, out float d);
            TestUtil.UpgradeTo(s, t, level, path);
            var e = s.DebugSpawn(EnemyType.Tank, d);
            Assert.AreEqual(Palette.Tank, Palette.ForEnemy(e));
            TestUtil.Run(s, 1f);
            Assert.IsTrue(e.IsSlowed);
            Assert.AreSame(t, e.SlowSource(0));
            // The Tesla Tower zaps enemies with lightning instead of coloring them.
            Rgba expected = path == Specialization.PathA ? Palette.Earthquake : path == Specialization.PathB ? Palette.Tank : Palette.Slowed;
            Assert.AreEqual(expected, Palette.ForEnemy(e));
            s.SellTower(t);
            Assert.AreEqual(Palette.Tank, Palette.ForEnemy(e), "back to its own color");
        }

        [Test]
        public void AutocannonFiresFourShotsPerSecond()
        {
            var s = Setup(TowerType.Autocannon, out var t, out float d);
            s.DebugSpawn(EnemyType.Tank, d);
            var times = RecordFireTimes(s, t);
            TestUtil.Run(s, 10f);
            float rate = (times.Count - 1) / (times[times.Count - 1] - times[0]);
            Assert.AreEqual(4f, rate, 0.05f);
        }

        [TestCase(1, Specialization.None, 4f)]
        [TestCase(2, Specialization.None, 4f)]
        [TestCase(3, Specialization.PathA, 5f)]
        [TestCase(3, Specialization.PathB, 4f)]
        public void AutocannonBulletsTakeOneShotIntervalToReachTheirTarget(int level, Specialization path, float shotsPerSecond)
        {
            var s = Setup(TowerType.Autocannon, out var t, out float d);
            TestUtil.UpgradeTo(s, t, level, path);
            while (Vec2.Distance(s.Map.Road.Sample(d), t.Position) < 1.5f) d += 0.05f;
            s.DebugSpawn(EnemyType.Standard, d).Health = 1e6f;
            var launches = new List<float>();
            var impacts = new List<float>();
            int mostInFlight = 0;
            s.Events.ProjectileSpawned += _ => launches.Add(s.SimTime);
            s.Events.ProjectileImpact += (at, radius, type) => impacts.Add(s.SimTime);
            for (int i = 0; i < 180; i++)
            {
                TestUtil.Run(s, 1f / 60f);
                mostInFlight = System.Math.Max(mostInFlight, s.Projectiles.Count);
            }
            Assert.Greater(impacts.Count, 2f * shotsPerSecond);
            for (int i = 0; i < impacts.Count; i++) Assert.AreEqual(1f / shotsPerSecond, impacts[i] - launches[i], 0.035f);
            Assert.LessOrEqual(mostInFlight, 2, "the next bullet leaves as the last one lands");
        }

        [TestCase(TowerType.Autocannon, true)]
        [TestCase(TowerType.Burst, false)]
        [TestCase(TowerType.Laser, true)]
        [TestCase(TowerType.Railgun, false)]
        [TestCase(TowerType.Sniper, false)]
        public void AttacksGainOneLanePerLevelWithoutExtraProjectiles(TowerType type, bool gainsLanes)
        {
            var s = Setup(type, out var t, out float d);
            s.DebugSpawn(EnemyType.Tank, d);
            int fired = 0, spawned = 0;
            s.Events.TowerFired += _ => fired++;
            s.Events.ProjectileSpawned += p =>
            {
                spawned++;
                Assert.AreEqual(t.Level, p.SourceLevel);
                Assert.AreEqual(t.ShotLanes, p.Lanes);
            };
            for (int level = 1; level <= 3; level++)
            {
                Assert.AreEqual(gainsLanes ? level : 1, t.ShotLanes);
                TestUtil.Run(s, 12f);
                if (level < 3) TestUtil.UpgradeTo(s, t, level + 1);
            }
            Assert.Greater(fired, 0);
            Assert.AreEqual(t.Mode == AttackMode.Beam ? 0 : fired, spawned, "the lanes of a shot are one projectile");
        }

        [Test]
        public void AmplifierDrawsOneLargeBeamWithoutChangingTheDamagingWidth()
        {
            foreach (var path in new[] { Specialization.PathA, Specialization.PathB })
            {
                var s = Setup(TowerType.Laser, out var t, out _);
                float width = t.Stats.beamWidth;
                TestUtil.UpgradeTo(s, t, 3, path);
                Assert.AreEqual(path == Specialization.PathB, t.HasLargeBeam);
                Assert.AreEqual(path == Specialization.PathB ? 1 : 3, t.ShotLanes);
                Assert.AreEqual(width, t.Stats.beamWidth);
            }
        }

        [Test]
        public void BurstMissilesSwingOutwardsOnAlternateSidesThenHitTheirTarget()
        {
            for (int seed = 1; seed <= 12; seed++)
            {
                var s = new GameSession(TestUtil.StationaryEnemies(), seed);
                var t = TestUtil.BuildNear(s, TowerType.Burst, (s.Map.EntranceDistance + s.Map.ExitDistance) * 0.5f, out var roadPoint);
                TestUtil.UpgradeTo(s, t, 3, Specialization.PathB);
                float d = RoadDistanceNear(s, roadPoint);
                var target = s.DebugSpawn(EnemyType.Standard, d);
                var other = s.DebugSpawn(EnemyType.Standard, d - 0.1f); // overlaps the target, which is further along the road
                var sides = new List<float>();
                int hits = 0;
                s.Events.ProjectileSpawned += p =>
                {
                    Assert.IsTrue(p.IsHoming);
                    Assert.AreEqual(target, p.Target);
                    sides.Add(MathUtil.DeltaAngle((target.Position - t.Position).AngleDegrees, p.Velocity.AngleDegrees));
                };
                s.Events.ProjectileImpact += (at, r, source) => hits++;
                TestUtil.Run(s, 3.5f);
                Assert.AreEqual(3, sides.Count);
                Assert.AreEqual(3, hits, "seed " + seed);
                foreach (float side in sides) Assert.Greater(System.Math.Abs(side), 45f);
                Assert.Less(sides[0] * sides[1], 0f);
                Assert.Less(sides[1] * sides[2], 0f);
                Assert.AreEqual(200f, target.MaxHealth - target.Health, 0.1f);
                Assert.AreEqual(other.MaxHealth, other.Health, "missiles fly over enemies they are not locked onto");
            }
        }

        [Test]
        public void BurstMissilesLockOntoAnotherEnemyWhenTheirTargetDies()
        {
            var s = Setup(TowerType.Burst, out _, out float d);
            var target = s.DebugSpawn(EnemyType.Standard, d);
            var other = s.DebugSpawn(EnemyType.Standard, d - 1f);
            s.Events.ProjectileSpawned += p => { if (target.IsAlive) s.ApplyDamage(target, DamageInfo.Simple(1e9f)); };
            TestUtil.Run(s, 2.5f);
            Assert.AreEqual(81f, other.MaxHealth - other.Health, 0.1f);
        }

        [Test]
        public void LaserBeamDamagesEnemiesBeyondItsRange()
        {
            int checkedMaps = 0;
            for (int seed = 1; seed <= 20; seed++)
            {
                var s = new GameSession(TestUtil.StationaryEnemies(), seed);
                var t = TestUtil.BuildNear(s, TowerType.Laser, (s.Map.EntranceDistance + s.Map.ExitDistance) * 0.5f, out var roadPoint);
                s.DebugSpawn(EnemyType.Tank, RoadDistanceNear(s, roadPoint));
                for (int i = 0; i < 300 && !t.BeamActive; i++) TestUtil.Run(s, TestUtil.Dt);
                TestUtil.Run(s, 0.3f); // it fires within its aim tolerance, then finishes turning
                Assert.IsTrue(t.BeamActive);
                Assert.AreEqual(2, t.BeamPointCount, "no reflections");
                Vec2 beamEnd = t.BeamPoints[1];
                Assert.IsFalse(s.Map.Field.Contains(beamEnd), "the beam ends off the field");
                // Look for road that the beam crosses outside the tower's range.
                for (float x = s.Map.EntranceDistance; x < s.Map.ExitDistance; x += 0.05f)
                {
                    Vec2 p = s.Map.Road.Sample(x);
                    if (Vec2.Distance(p, t.Position) < t.Stats.range + 0.5f) continue;
                    if (MathUtil.DistancePointSegment(p, t.Position, beamEnd) > 0.05f) continue;
                    var far = s.DebugSpawn(EnemyType.Tank, x);
                    TestUtil.Run(s, 0.5f);
                    Assert.Less(far.Health, far.MaxHealth, "seed " + seed);
                    checkedMaps++;
                    break;
                }
            }
            Assert.Greater(checkedMaps, 0);
        }

        [TestCase(TowerType.Railgun)]
        [TestCase(TowerType.Sniper)]
        [TestCase(TowerType.Autocannon)]
        [TestCase(TowerType.Burst)]
        public void SlowShotsStillHitTheFastestEnemies(TowerType type)
        {
            int shots = 0, hits = 0;
            for (int seed = 1; seed <= 12; seed++)
            {
                var cfg = DefaultGameConfig.Create();
                cfg.economy.startingCredits = 100000;
                cfg.economy.startingLives = 100000;
                cfg.Enemy(EnemyType.Scout).maxHealth = 1e6f;
                var s = new GameSession(cfg, seed);
                TestUtil.BuildNear(s, type, (s.Map.EntranceDistance + s.Map.ExitDistance) * 0.5f, out _);
                s.Events.ProjectileSpawned += _ => shots++;
                s.Events.ProjectileImpact += (at, r, source) => hits++;
                s.DebugSpawn(EnemyType.Scout, s.Map.EntranceDistance);
                TestUtil.Run(s, 40f);
            }
            TestContext.WriteLine(type + ": " + hits + " of " + shots);
            Assert.Greater(shots, 20);
            Assert.GreaterOrEqual(hits, shots * 0.95f);
        }

        [TestCase(1, Specialization.None, 81f, 6f)]
        [TestCase(2, Specialization.None, 162f, 12f)]
        [TestCase(3, Specialization.PathA, 56f, 56f)]
        [TestCase(3, Specialization.PathB, 200f, 0f)]
        public void BurstSharesTheVolleyDamageAmongOneMissilePerLevel(int level, Specialization path, float direct, float splash)
        {
            var s = Setup(TowerType.Burst, out var t, out float d);
            TestUtil.UpgradeTo(s, t, level, path);
            var target = s.DebugSpawn(EnemyType.Standard, d);
            var near = s.DebugSpawn(EnemyType.Standard, d - 0.3f); // inside the smallest blast, too far for a direct hit
            var times = RecordFireTimes(s, t);
            TestUtil.Run(s, 3.5f);
            Assert.AreEqual(level, times.Count);
            Assert.AreEqual(direct, target.MaxHealth - target.Health, 0.1f);
            Assert.AreEqual(splash, near.MaxHealth - near.Health, 0.1f);
            TestUtil.Run(s, 1.5f);
            Assert.AreEqual(4f, times[level] - times[0], 0.05f, "one volley every 4 s");
        }

        [Test]
        public void BurstProjectilesDealAreaDamage()
        {
            var s = Setup(TowerType.Burst, out var t, out float d);
            var a = s.DebugSpawn(EnemyType.Standard, d);
            var b = s.DebugSpawn(EnemyType.Standard, d + 0.3f);  // inside the blast
            var far = s.DebugSpawn(EnemyType.Standard, d - 4f); // outside AOE, and never the first target
            float farHealth = far.Health;
            TestUtil.Run(s, 1.2f);
            Assert.Less(a.Health, a.MaxHealth);
            Assert.Less(b.Health, b.MaxHealth);
            if (!Targeting.InRange(t.Position, t.Stats.range, far))
                Assert.AreEqual(farHealth, far.Health, "enemy outside the blast and range is untouched");
        }

        [Test]
        public void ThumperSlowEndsWhenTheEnemyLeavesItsRange()
        {
            var cfg = DefaultGameConfig.Create();
            cfg.economy.startingCredits = 100000;
            var s = new GameSession(cfg, 21);
            float mid = (s.Map.EntranceDistance + s.Map.ExitDistance) * 0.5f;
            var t = TestUtil.BuildNear(s, TowerType.Thumper, mid, out _);
            TestUtil.UpgradeTo(s, t, 3, Specialization.PathB);
            var e = s.DebugSpawn(EnemyType.Standard, s.Map.EntranceDistance);
            int slowedTicks = 0, exits = 0;
            bool wasSlowed = false;
            while (e.IsAlive)
            {
                s.Tick(TestUtil.Dt);
                bool inRange = Targeting.InRange(t.Position, t.Stats.range, e);
                if (!inRange) Assert.AreEqual(e.BaseSpeed, e.CurrentSpeed, 1e-4f, "full speed as soon as it is out of range");
                if (wasSlowed && !inRange) exits++;
                wasSlowed = e.IsSlowed;
                if (wasSlowed) slowedTicks++;
            }
            Assert.Greater(slowedTicks, 0);
            Assert.Greater(exits, 0, "the enemy left the range while slowed");
        }

        [Test]
        public void SlowsFromSeveralThumpersDoNotStack()
        {
            var s = Setup(TowerType.Thumper, out var strong, out float d);
            TestUtil.UpgradeTo(s, strong, 3, Specialization.PathA);
            var weak = TestUtil.BuildNear(s, TowerType.Thumper, d, out _);
            var twin = TestUtil.BuildNear(s, TowerType.Thumper, d, out _);
            TestUtil.UpgradeTo(s, weak, 2);
            TestUtil.UpgradeTo(s, twin, 2);
            Enemy e = null;
            for (float at = d - 4f; at <= d + 4f && e == null; at += 0.1f)
            {
                Vec2 p = s.Map.Road.Sample(at);
                bool Reaches(Tower t) => Vec2.Distance(t.Position, p) < t.Stats.range;
                if (Reaches(strong) && Reaches(weak) && Reaches(twin)) e = s.DebugSpawn(EnemyType.Standard, at);
            }
            Assert.IsNotNull(e, "needs a road point that all three towers reach");
            TestUtil.Run(s, 1f);
            for (int i = 0; i < 120; i++)
            {
                TestUtil.Run(s, TestUtil.Dt);
                Assert.AreEqual(0.25f, e.SlowAmount, 1e-4f, "only the strongest slow counts");
            }
            s.SellTower(strong);
            Assert.AreEqual(0.1f, e.SlowAmount, 1e-4f, "the weaker towers take over, and equal slows do not add up");
            s.SellTower(weak);
            s.SellTower(twin);
            Assert.AreEqual(0f, e.SlowAmount, "a sold tower stops slowing");
        }

        [TestCase(1, Specialization.None, 0f, 0.05f)]
        [TestCase(2, Specialization.None, 0f, 0.1f)]
        [TestCase(3, Specialization.PathA, 30f, 0.25f)]
        [TestCase(3, Specialization.PathB, 0f, 0.5f)]
        public void ThumperSlowsAllEnemiesInRangeAndOnlyEarthquakeDealsDamage(int level, Specialization path, float damage, float slow)
        {
            var s = Setup(TowerType.Thumper, out var t, out float d);
            TestUtil.UpgradeTo(s, t, level, path);
            for (int i = -2; i <= 2; i++) s.DebugSpawn(EnemyType.Standard, d + i * 0.25f);
            s.DebugSpawn(EnemyType.Standard, d + 12f);
            var times = RecordFireTimes(s, t);
            int inside = 0;
            for (int step = 0; step < 50; step++)
            {
                TestUtil.Run(s, 0.1f);
                foreach (var e in s.Enemies)
                {
                    bool inRange = Targeting.InRange(t.Position, t.Stats.range, e);
                    Assert.AreEqual(inRange ? slow : 0f, e.SlowAmount, 1e-4f, "the slow holds between pulses");
                    Assert.AreEqual(inRange ? damage * times.Count : 0f, e.MaxHealth - e.Health, 0.5f);
                    if (inRange) inside++;
                }
            }
            Assert.Greater(inside, 0);
            Assert.AreEqual(1.5f, (times.Count - 1) / (times[times.Count - 1] - times[0]), 0.05f);
        }

        [Test]
        public void LaserPiercesMultipleEnemiesAndCoolsDown()
        {
            var s = Setup(TowerType.Laser, out var t, out float d);
            var group = new List<Enemy>();
            // Close together, so that the beam covers several of them even where it runs straight across the road.
            for (int i = 0; i < 4; i++) group.Add(s.DebugSpawn(EnemyType.Standard, d + i * 0.1f));
            int starts = 0, ends = 0;
            float startTime = -1, endTime = -1, secondStart = -1;
            s.Events.BeamStarted += tw => { starts++; if (starts == 1) startTime = s.SimTime; else if (starts == 2) secondStart = s.SimTime; };
            s.Events.BeamEnded += tw => { ends++; if (ends == 1) endTime = s.SimTime; };
            TestUtil.Run(s, 16f);
            int damaged = 0;
            foreach (var e in group) if (e.Health < e.MaxHealth) damaged++;
            Assert.GreaterOrEqual(damaged, 2, "beam must damage multiple enemies along its length");
            Assert.AreEqual(t.Stats.beamDuration, endTime - startTime, 0.1f);
            Assert.AreEqual(5f, secondStart - endTime, 0.1f);
        }

        [TestCase(2, Specialization.None, 8, 0.5f)]
        [TestCase(3, Specialization.PathA, 12, 0.5f)]
        [TestCase(3, Specialization.PathB, 8, 0.75f)]
        public void SniperEmptiesItsMagazineThenReloads(int level, Specialization path, int magazine, float interval)
        {
            var s = Setup(TowerType.Sniper, out var t, out float d);
            TestUtil.UpgradeTo(s, t, level, path);
            s.DebugSpawn(EnemyType.Tank, d);
            var times = RecordFireTimes(s, t);
            TestUtil.Run(s, 14f);
            for (int i = 1; i < magazine; i++) Assert.AreEqual(interval, times[i] - times[i - 1], 0.04f);
            Assert.AreEqual(3.5f, times[magazine] - times[magazine - 1], 0.05f);
        }

        [Test]
        public void TowersStopWhenNoTargetsAndResumeAutomatically()
        {
            var s = Setup(TowerType.Autocannon, out var t, out float d);
            var times = RecordFireTimes(s, t);
            TestUtil.Run(s, 2f);
            Assert.AreEqual(0, times.Count, "no target, no fire");
            var e = s.DebugSpawn(EnemyType.Standard, d);
            TestUtil.Run(s, 1f);
            int fired = times.Count;
            Assert.Greater(fired, 0);
            s.ApplyDamage(e, DamageInfo.Simple(1e9f));
            TestUtil.Run(s, 0.5f); // in-flight shots may land, but no new ones
            int afterDeath = times.Count;
            TestUtil.Run(s, 2f);
            Assert.AreEqual(afterDeath, times.Count, "stops firing when target dies");
            s.DebugSpawn(EnemyType.Standard, d);
            TestUtil.Run(s, 1f);
            Assert.Greater(times.Count, afterDeath, "resumes with a new target");
        }

        [Test]
        public void TowerDoesNotFireAtEnemiesOutOfRange()
        {
            var s = Setup(TowerType.Burst, out var t, out float d);
            var e = s.DebugSpawn(EnemyType.Standard, d + 15f);
            if (Targeting.InRange(t.Position, t.Stats.range, e)) Assert.Ignore("map geometry put the far enemy in range");
            var times = RecordFireTimes(s, t);
            TestUtil.Run(s, 3f);
            Assert.AreEqual(0, times.Count);
        }

        [Test]
        public void TargetPrioritiesSelectExpectedEnemy()
        {
            var s = new GameSession(TestUtil.StationaryEnemies(100f), 21);
            var a = s.DebugSpawn(EnemyType.Standard, 10f); a.Health = 50f;
            var b = s.DebugSpawn(EnemyType.Standard, 12f); b.Health = 90f;
            var c = s.DebugSpawn(EnemyType.Standard, 11f); c.Health = 10f;
            var list = new List<Enemy> { a, b, c };
            Vec2 towerPos = a.Position;
            Assert.AreSame(b, Targeting.Select(TargetPriority.First, towerPos, 100f, list));
            Assert.AreSame(a, Targeting.Select(TargetPriority.Last, towerPos, 100f, list));
            Assert.AreSame(b, Targeting.Select(TargetPriority.Strongest, towerPos, 100f, list));
            Assert.AreSame(c, Targeting.Select(TargetPriority.Weakest, towerPos, 100f, list));
            Assert.AreSame(a, Targeting.Select(TargetPriority.Closest, towerPos, 100f, list));
            Assert.IsNull(Targeting.Select(TargetPriority.First, towerPos + new Vec2(500f, 0f), 1f, list));
        }

        [Test]
        public void TowerUsesItsPriorityInCombat()
        {
            var s = Setup(TowerType.Sniper, out var t, out float d);
            var near = s.DebugSpawn(EnemyType.Standard, d - 0.4f);
            var far = s.DebugSpawn(EnemyType.Standard, d + 0.4f);
            t.Priority = TargetPriority.Last;
            TestUtil.Run(s, 0.3f);
            Assert.AreSame(near, t.Target);
            t.Priority = TargetPriority.First;
            TestUtil.Run(s, 0.3f);
            Assert.AreSame(far, t.Target);
        }

        [Test]
        public void ArmorPiercingRoundsHitThreeEnemiesForLessEachTime()
        {
            var s = new GameSession(TestUtil.StationaryEnemies(1000f), 21);
            var t = TestUtil.BuildNear(s, TowerType.Railgun, 20f, out var rp);
            TestUtil.UpgradeTo(s, t, 3, Specialization.PathA);
            float d = RoadDistanceNear(s, rp);
            var enemies = new List<Enemy>();
            for (int i = 0; i < 4; i++) enemies.Add(s.DebugSpawn(EnemyType.Armored, d)); // stacked, armor 4 and 20% resistance
            int shots = 0;
            s.Events.TowerFired += _ => shots++;
            for (int i = 0; i < 300 && shots == 0; i++) TestUtil.Run(s, TestUtil.Dt);
            TestUtil.Run(s, 0.6f);
            Assert.AreEqual(1, shots);
            var taken = enemies.ConvertAll(e => e.MaxHealth - e.Health);
            taken.Sort();
            float full = 37.5f * 0.8f;
            Assert.AreEqual(0f, taken[0], 1e-3f);
            Assert.AreEqual(full * 0.5f, taken[1], 1e-3f);
            Assert.AreEqual(full * 0.7f, taken[2], 1e-3f);
            Assert.AreEqual(full, taken[3], 1e-3f);
        }

        [Test]
        public void PlasmaBurnsStackAndKeepBurningAfterTheShot()
        {
            var s = Setup(TowerType.Railgun, out var t, out float d);
            TestUtil.UpgradeTo(s, t, 3, Specialization.PathB);
            var e = s.DebugSpawn(EnemyType.Standard, d);
            var times = RecordFireTimes(s, t);
            TestUtil.Run(s, 3.4f);
            int shots = times.Count;
            Assert.Greater(shots, 1);
            s.SellTower(t);
            TestUtil.Run(s, 12f);
            Assert.AreEqual(shots * (37.5f + 60f), e.MaxHealth - e.Health, 0.1f);
            Assert.IsFalse(e.IsBurning);
        }

        [Test]
        public void PlasmaReachesItsStackedDamagePerSecond()
        {
            var s = Setup(TowerType.Railgun, out var t, out float d);
            TestUtil.UpgradeTo(s, t, 3, Specialization.PathB);
            var e = s.DebugSpawn(EnemyType.Standard, d);
            TestUtil.Run(s, 15f);
            float before = e.Health;
            TestUtil.Run(s, 20f);
            Assert.AreEqual(48.75f, (before - e.Health) / 20f, 1.5f);
            Assert.AreEqual(48.75f, t.Stats.EstimatedDps(t.Mode), 0.01f);
        }

        [Test]
        public void BeamPathReflectsOffTheEdges()
        {
            var points = new Vec2[BeamPath.MaxPoints];
            var field = new Rect2(0f, 0f, 10f, 15f);
            Assert.AreEqual(4, BeamPath.Trace(field, new Vec2(5f, 5f), new Vec2(0.6f, 0.8f), 2, 50f, points));
            Assert.AreEqual(10f, points[1].x, 1e-3f);
            Assert.AreEqual(5f + 5f / 0.6f * 0.8f, points[1].y, 1e-3f);
            Assert.AreEqual(15f, points[2].y, 1e-3f);
            Assert.Less(points[2].x, 10f);
            Assert.Less(points[3].y, 0f, "the last leg leaves the field");
            // Into a corner: straight back out.
            BeamPath.Trace(field, new Vec2(5f, 10f), new Vec2(1f, 1f).Normalized, 1, 50f, points);
            Assert.Less(points[2].x, 0f);
            Assert.AreEqual(points[2].x + 5f, points[2].y, 1e-2f);
        }

        [Test]
        public void RefractionHitsEnemiesOnTheReflectedBeamOnce()
        {
            int reached = 0;
            for (int seed = 1; seed <= 20; seed++)
            {
                var s = new GameSession(TestUtil.StationaryEnemies(), seed);
                var t = TestUtil.BuildNear(s, TowerType.Laser, (s.Map.EntranceDistance + s.Map.ExitDistance) * 0.5f, out var roadPoint);
                TestUtil.UpgradeTo(s, t, 3, Specialization.PathA);
                s.DebugSpawn(EnemyType.Standard, RoadDistanceNear(s, roadPoint));
                for (int i = 0; i < 300 && !t.BeamActive; i++) TestUtil.Run(s, TestUtil.Dt);
                TestUtil.Run(s, 0.3f);
                Assert.AreEqual(4, t.BeamPointCount);
                for (float x = s.Map.EntranceDistance; x < s.Map.ExitDistance; x += 0.05f)
                {
                    Vec2 p = s.Map.Road.Sample(x);
                    if (Vec2.Distance(p, t.Position) < t.Stats.range + 0.5f) continue;
                    if (MathUtil.DistancePointSegment(p, t.BeamPoints[0], t.BeamPoints[1]) < 0.6f) continue;
                    if (MathUtil.DistancePointSegment(p, t.BeamPoints[1], t.BeamPoints[2]) > 0.05f) continue;
                    var far = s.DebugSpawn(EnemyType.Standard, x);
                    TestUtil.Run(s, 1f);
                    Assert.AreEqual(40f, far.MaxHealth - far.Health, 4.1f, "seed " + seed);
                    reached++;
                    break;
                }
            }
            Assert.Greater(reached, 0);
        }

        [Test]
        public void FastProjectilesDoNotTunnelThroughEnemies()
        {
            Vec2 a = new Vec2(0f, 0f), b = new Vec2(10f, 0f);
            Assert.GreaterOrEqual(MathUtil.SegmentCircleHit(a, b, new Vec2(5f, 0.1f), 0.2f), 0f);
            Assert.Less(MathUtil.SegmentCircleHit(a, b, new Vec2(5f, 1f), 0.2f), 0f);
            Assert.Less(MathUtil.SegmentCircleHit(a, b, new Vec2(12f, 0f), 0.2f), 0f);
        }

        [Test]
        public void ProjectilesArePooledAndCleanedUp()
        {
            var s = Setup(TowerType.Autocannon, out var t, out float d);
            s.DebugSpawn(EnemyType.Tank, d);
            TestUtil.Run(s, 20f);
            int created = s.ProjectilePoolCreated;
            TestUtil.Run(s, 20f);
            Assert.AreEqual(created, s.ProjectilePoolCreated, "steady-state firing allocates no new projectiles");
            Assert.Less(s.Projectiles.Count, 20);
        }

        [Test]
        public void AllTowersHaveDistinctBehaviourProfiles()
        {
            var c = DefaultGameConfig.Create();
            var rail = c.Tower(TowerType.Railgun); var auto = c.Tower(TowerType.Autocannon); var burst = c.Tower(TowerType.Burst);
            var thump = c.Tower(TowerType.Thumper); var laser = c.Tower(TowerType.Laser); var sniper = c.Tower(TowerType.Sniper);
            Assert.Greater(burst.stats.damage, sniper.stats.damage);
            Assert.Greater(rail.stats.damage, sniper.stats.damage);
            Assert.Greater(sniper.stats.damage, auto.stats.damage);
            Assert.AreEqual(0f, thump.stats.damage);
            Assert.Greater(sniper.stats.range, laser.stats.range);
            Assert.AreEqual(rail.stats.range, laser.stats.range);
            Assert.Greater(rail.stats.range, burst.stats.range);
            Assert.Greater(burst.stats.range, auto.stats.range);
            Assert.Greater(auto.stats.range, thump.stats.range);
            Assert.AreEqual(AttackMode.Pulse, thump.attackMode);
            Assert.AreEqual(AttackMode.Beam, laser.attackMode);
            Assert.Greater(burst.stats.aoeRadius, 0f);
        }
    }
}
