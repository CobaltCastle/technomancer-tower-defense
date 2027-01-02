using System;
using System.Collections.Generic;

namespace Technomancer.Core
{
    public enum RunPhase
    {
        /// <summary>Before the first wave: build freely, start when ready.</summary>
        Preparing = 0,
        WaveActive = 1,
        Intermission = 2,
        Over = 3,
    }

    public enum BuildResult
    {
        Success = 0,
        InvalidPlacement = 1,
        InsufficientCredits = 2,
        RunOver = 3,
    }

    /// <summary>
    /// One complete run: map, enemies, towers, projectiles, waves, economy and score.
    /// Pure simulation advanced with fixed time steps; contains no engine or UI code.
    /// </summary>
    public sealed class GameSession
    {
        public GameConfig Config { get; }
        public MapData Map { get; }
        public PlacementRules Placement { get; }
        public EconomyManager Economy { get; }
        public UpgradeManager Upgrades { get; }
        public ScoreManager Score { get; }
        public WaveManager Waves { get; }
        public GameEvents Events { get; } = new GameEvents();

        public int Seed => Map.Seed;
        public int Lives { get; private set; }
        public RunPhase Phase { get; private set; } = RunPhase.Preparing;
        public float IntermissionRemaining { get; private set; }
        /// <summary>Simulated seconds since the run started.</summary>
        public float SimTime { get; private set; }
        public int WaveNumber => Waves.CurrentWave;
        public int EscapedCount { get; private set; }

        public readonly int[] TowersBuiltByType = new int[EnumMeta.TowerTypeCount];
        public readonly int[] UpgradesByType = new int[EnumMeta.TowerTypeCount];
        public int TowersBuilt { get; private set; }

        private readonly List<Enemy> _enemies = new List<Enemy>(256);
        private readonly List<Tower> _towers = new List<Tower>(64);
        private readonly List<Projectile> _projectiles = new List<Projectile>(256);
        private readonly ObjectPool<Enemy> _enemyPool = new ObjectPool<Enemy>(() => new Enemy(), 64);
        private readonly ObjectPool<Projectile> _projectilePool = new ObjectPool<Projectile>(() => new Projectile(), 128);
        private readonly EnemyGrid _grid;
        private readonly List<Enemy> _scratch = new List<Enemy>(64);
        private readonly List<Enemy> _scratch2 = new List<Enemy>(64);
        private readonly List<Enemy> _beamHits = new List<Enemy>(64);
        private readonly Action<EnemyType, WavePlan> _spawnAction;
        private int _nextEnemyId = 1, _nextTowerId = 1, _nextProjectileId = 1;

        public IReadOnlyList<Enemy> Enemies => _enemies;
        public IReadOnlyList<Tower> Towers => _towers;
        public IReadOnlyList<Projectile> Projectiles => _projectiles;
        public int EnemyPoolCreated => _enemyPool.CreatedCount;
        public int ProjectilePoolCreated => _projectilePool.CreatedCount;

        public GameSession(GameConfig config, int seed) : this(config, new MapGenerator(config.map).Generate(seed)) { }

        public GameSession(GameConfig config, MapData map)
        {
            Config = config ?? throw new ArgumentNullException(nameof(config));
            Map = map ?? throw new ArgumentNullException(nameof(map));
            Placement = new PlacementRules(map, config.map);
            Economy = new EconomyManager(config.economy.startingCredits);
            Upgrades = new UpgradeManager(Economy);
            Score = new ScoreManager(config.scoring);
            Waves = new WaveManager(new WaveGenerator(config, map.Seed));
            Lives = config.economy.startingLives;
            _grid = new EnemyGrid(map.Field, config.simulation.spatialCellSize);
            _spawnAction = SpawnEnemy;
        }

        // ================================================================== Simulation

        public void Tick(float dt)
        {
            if (Phase == RunPhase.Over || dt <= 0f) return;
            SimTime += dt;

            if (Phase == RunPhase.Intermission)
            {
                IntermissionRemaining -= dt;
                if (IntermissionRemaining <= 0f) BeginWave();
            }
            if (Phase == RunPhase.WaveActive) Waves.Update(dt, _spawnAction);

            UpdateEnemies(dt);
            UpdateBurns(dt);
            if (Phase != RunPhase.Over)
            {
                _grid.Rebuild(_enemies);
                UpdateTowers(dt);
                UpdateProjectiles(dt);
            }
            Cleanup();

            if (Phase == RunPhase.WaveActive && Waves.AllSpawned && _enemies.Count == 0) CompleteWave();
        }

        /// <summary>Starts the first wave, or the next wave early (with bonus) during an intermission.</summary>
        public bool StartNextWave()
        {
            if (Phase == RunPhase.Preparing)
            {
                BeginWave();
                return true;
            }
            if (Phase == RunPhase.Intermission)
            {
                float seconds = Math.Max(0f, IntermissionRemaining);
                int credits = (int)Math.Round(seconds * Config.economy.earlyStartCreditsPerSecond);
                if (credits > 0) Economy.Earn(credits, CreditSource.EarlyWaveStart);
                Score.AddEarlyStart(seconds);
                Events.RaiseEarlyStartBonus(credits, seconds);
                BeginWave();
                return true;
            }
            return false;
        }

        /// <summary>Credits the player would receive for starting the next wave right now.</summary>
        public int EarlyStartBonusPreview => Phase == RunPhase.Intermission
            ? (int)Math.Round(Math.Max(0f, IntermissionRemaining) * Config.economy.earlyStartCreditsPerSecond)
            : 0;

        private void BeginWave()
        {
            var plan = Waves.BeginNextWave();
            Phase = RunPhase.WaveActive;
            IntermissionRemaining = 0f;
            Events.RaiseWaveStarted(plan);
        }

        private void CompleteWave()
        {
            int wave = Waves.CurrentWave;
            Waves.MarkWaveComplete();
            int reward = Config.economy.waveCompletionBase + Config.economy.waveCompletionPerWave * wave;
            Economy.Earn(reward, CreditSource.WaveCompletion);
            Score.AddWaveCompleted(wave, Lives);
            Phase = RunPhase.Intermission;
            IntermissionRemaining = Config.waves.intermissionDuration;
            Events.RaiseWaveCompleted(wave, reward);
        }

        /// <summary>Ends the run immediately (lives exhausted).</summary>
        private void EndRun()
        {
            if (Phase == RunPhase.Over) return;
            Phase = RunPhase.Over;
            Waves.Stop();
            for (int i = 0; i < _towers.Count; i++)
                if (_towers[i].BeamActive) StopBeam(_towers[i]);
            Events.RaiseRunEnded();
        }

        // ================================================================== Enemies

        private void SpawnEnemy(EnemyType type, WavePlan plan)
        {
            if (Phase == RunPhase.Over) return;
            var def = Config.Enemy(type);
            var e = _enemyPool.Get();
            e.Init(_nextEnemyId++, def, plan.HealthMultiplier, plan.SpeedMultiplier, plan.ArmorBonus[(int)type], plan.Number, plan.RewardMultiplier);
            e.Position = Map.Road.Sample(e.Distance, ref e.SegmentHint, out var dir);
            e.Direction = dir;
            _enemies.Add(e);
            Events.RaiseEnemySpawned(e);
        }

        /// <summary>Test/debug helper: spawns an enemy with explicit scaling at a road distance.</summary>
        public Enemy DebugSpawn(EnemyType type, float distance = 0f, float healthMultiplier = 1f)
        {
            var def = Config.Enemy(type);
            var e = _enemyPool.Get();
            e.Init(_nextEnemyId++, def, healthMultiplier, 1f, 0f, Math.Max(1, WaveNumber));
            e.Distance = distance;
            e.Position = Map.Road.Sample(distance, ref e.SegmentHint, out var dir);
            e.Direction = dir;
            _enemies.Add(e);
            Events.RaiseEnemySpawned(e);
            _grid.Rebuild(_enemies);
            return e;
        }

        private void UpdateEnemies(float dt)
        {
            RoadPath road = Map.Road;
            for (int i = 0; i < _enemies.Count; i++)
            {
                var e = _enemies[i];
                if (!e.IsAlive) continue;
                e.Age += dt;
                e.Distance += e.CurrentSpeed * dt;
                e.Position = road.Sample(e.Distance, ref e.SegmentHint, out var dir);
                e.Direction = dir;
                e.UpdateSlows(dt);
                if (e.Distance >= road.Length)
                {
                    e.IsAlive = false;
                    e.ReachedExit = true;
                    EscapedCount++;
                    Lives = Math.Max(0, Lives - 1);
                    Events.RaiseEnemyEscaped(e);
                    Events.RaiseLivesChanged(Lives);
                    if (Lives <= 0) EndRun();
                }
            }
        }

        private const float BurnTickInterval = 0.5f;

        /// <summary>Burns deal their damage in ticks. They ignore armor, which already applied to the hit that lit them.</summary>
        private void UpdateBurns(float dt)
        {
            if (Phase == RunPhase.Over) return;
            for (int i = 0; i < _enemies.Count; i++)
            {
                var e = _enemies[i];
                if (!e.IsAlive || !e.IsBurning) continue;
                e.BurnTickTimer += dt;
                if (e.BurnTickTimer < BurnTickInterval) continue;
                float elapsed = e.BurnTickTimer;
                e.BurnTickTimer = 0f;
                for (int k = e.Burns.Count - 1; k >= 0 && e.IsAlive; k--)
                {
                    var burn = e.Burns[k];
                    var info = DamageInfo.Simple(burn.damagePerSecond * Math.Min(elapsed, burn.timeLeft));
                    info.armorPierce = TowerStats.IgnoresArmor;
                    info.source = burn.source;
                    burn.timeLeft -= elapsed;
                    if (burn.timeLeft > 1e-4f) e.Burns[k] = burn;
                    else e.Burns.RemoveAt(k);
                    ApplyDamage(e, info);
                }
            }
        }

        /// <summary>Whether an enemy is on the visible field and may be targeted.</summary>
        public bool IsTargetable(Enemy e) =>
            e.IsAlive && e.Distance >= Map.EntranceDistance - e.Radius;

        /// <summary>
        /// The single entry point for damage. Applies the central damage formula, attributes kills,
        /// awards credits and score exactly once per enemy death.
        /// </summary>
        public float ApplyDamage(Enemy e, in DamageInfo info)
        {
            if (e == null || !e.IsAlive) return 0f;
            if (info.slowAmount > 0f) e.ApplySlow(info.slowAmount, info.slowDuration, info.source);
            float dmg = DamageCalculator.Compute(info, e);
            if (dmg <= 0f) return 0f;
            float applied = Math.Min(dmg, e.Health);
            e.Health -= dmg;
            if (info.burnDamagePerSecond > 0f && info.burnDuration > 0f)
            {
                if (!e.IsBurning) e.BurnTickTimer = 0f;
                e.Burns.Add(new Enemy.Burn { damagePerSecond = info.burnDamagePerSecond, timeLeft = info.burnDuration, source = info.source });
            }
            if (info.source != null) info.source.DamageDealt += applied;
            Events.RaiseEnemyDamaged(e, applied);
            if (e.Health <= 0f)
            {
                e.Health = 0f;
                e.IsAlive = false;
                Economy.Earn(e.CreditReward, CreditSource.EnemyKill);
                Score.AddKill(e);
                if (info.source != null) info.source.Kills++;
                Events.RaiseEnemyKilled(e, info.source);
            }
            return applied;
        }

        // ================================================================== Towers

        public PlacementResult CheckPlacement(Vec2 position) => Placement.Check(position, _towers);

        public BuildResult TryBuildTower(TowerType type, Vec2 position, out Tower tower)
        {
            tower = null;
            if (Phase == RunPhase.Over) return BuildResult.RunOver;
            if (CheckPlacement(position) != PlacementResult.Valid) return BuildResult.InvalidPlacement;
            var def = Config.Tower(type);
            if (!Economy.TrySpend(def.cost, CreditSink.TowerConstruction)) return BuildResult.InsufficientCredits;
            tower = new Tower
            {
                Id = _nextTowerId++,
                Definition = def,
                Position = position,
                Level = 1,
                Specialization = Specialization.None,
                Invested = def.cost,
                BuildTime = SimTime,
                AimAngle = 90f,
            };
            tower.Stats = UpgradeManager.ComputeStats(def, 1, Specialization.None);
            // Stagger retarget checks so towers don't all search on the same frame.
            tower.RetargetTimer = (tower.Id % 7) * 0.02f;
            _towers.Add(tower);
            TowersBuilt++;
            TowersBuiltByType[(int)type]++;
            Events.RaiseTowerBuilt(tower);
            return BuildResult.Success;
        }

        public UpgradeResult TryUpgradeTower(Tower tower, Specialization path)
        {
            if (tower == null || !_towers.Contains(tower) || Phase == RunPhase.Over) return UpgradeResult.InvalidPath;
            var r = Upgrades.TryUpgrade(tower, path);
            if (r == UpgradeResult.Success)
            {
                UpgradesByType[(int)tower.Type]++;
                Events.RaiseTowerUpgraded(tower);
            }
            return r;
        }

        public int SellValue(Tower tower) => (int)Math.Floor(tower.Invested * Config.economy.sellRefundFraction);

        public int SellTower(Tower tower)
        {
            if (tower == null || Phase == RunPhase.Over || !_towers.Remove(tower)) return 0;
            if (tower.BeamActive) StopBeam(tower);
            for (int i = 0; i < _enemies.Count; i++) _enemies[i].RemoveSlowsFrom(tower);
            int refund = SellValue(tower);
            Economy.Earn(refund, CreditSource.TowerSale);
            Events.RaiseTowerSold(tower, refund);
            return refund;
        }

        public Tower TowerAt(Vec2 p, float extraRadius = 0.15f)
        {
            float r = Config.map.towerRadius + extraRadius;
            Tower best = null;
            float bestD = r * r;
            for (int i = 0; i < _towers.Count; i++)
            {
                float d = Vec2.SqrDistance(_towers[i].Position, p);
                if (d <= bestD) { bestD = d; best = _towers[i]; }
            }
            return best;
        }

        private void UpdateTowers(float dt)
        {
            float retarget = Config.simulation.retargetInterval;
            for (int i = 0; i < _towers.Count; i++)
            {
                var t = _towers[i];
                t.TimeSinceFire += dt;
                if (t.CooldownTimer > 0f) t.CooldownTimer -= dt;
                TowerStats s = t.Stats;

                if (t.Mode == AttackMode.Pulse)
                {
                    UpdatePulse(t, s);
                    continue;
                }

                // Target maintenance: re-evaluated on an interval, or immediately when lost.
                t.RetargetTimer -= dt;
                bool valid = t.HasValidTarget && IsTargetable(t.Target) && Targeting.InRange(t.Position, s.range, t.Target);
                if (!valid || t.RetargetTimer <= 0f)
                {
                    AcquireTarget(t, s.range);
                    t.RetargetTimer = retarget;
                    valid = t.Target != null;
                }

                if (t.Mode == AttackMode.Beam) UpdateBeam(t, s, dt, valid);
                else UpdateProjectileTower(t, s, dt, valid);
            }
        }

        private void AcquireTarget(Tower t, float range)
        {
            _scratch.Clear();
            _grid.QueryCircle(t.Position, range, _scratch);
            for (int k = _scratch.Count - 1; k >= 0; k--)
                if (!IsTargetable(_scratch[k])) _scratch.RemoveAt(k);
            var target = Targeting.Select(t.Priority, t.Position, range, _scratch);
            t.Target = target;
            t.TargetId = target != null ? target.Id : 0;
        }

        private float MuzzleDistance => Config.map.towerRadius * 0.8f;

        /// <summary>How far a shot flies to a target at the aim point. Paced shots are timed to the moment they touch its edge.</summary>
        private float FlightDistance(Tower t, TowerStats s, Vec2 aimPoint)
        {
            float d = Vec2.Distance(t.Position, aimPoint) - MuzzleDistance;
            if (s.pacedShots && t.Target != null) d -= t.Target.Radius + s.projectileRadius;
            return Math.Max(0f, d);
        }

        private Vec2 PredictPosition(Enemy e, float seconds)
        {
            return Map.Road.Sample(e.Distance + e.CurrentSpeed * seconds);
        }

        private bool AimAt(Tower t, TowerStats s, Vec2 point, float dt)
        {
            float desired = (point - t.Position).AngleDegrees;
            t.AimAngle = s.turnSpeed <= 0f ? desired : MathUtil.MoveTowardsAngle(t.AimAngle, desired, s.turnSpeed * dt);
            return Math.Abs(MathUtil.DeltaAngle(t.AimAngle, desired)) <= s.aimTolerance;
        }

        private void UpdateProjectileTower(Tower t, TowerStats s, float dt, bool valid)
        {
            bool aimed = false;
            Vec2 aimPoint = Vec2.Zero;
            if (valid)
            {
                // Each pass uses the flight time to the previous estimate, so slow shots still lead fast enemies.
                aimPoint = t.Target.Position;
                for (int k = 0; k < 3; k++)
                {
                    float flight = FlightDistance(t, s, aimPoint);
                    aimPoint = PredictPosition(t.Target, flight / Math.Max(1f, s.ShotSpeed(flight)));
                }
                aimed = AimAt(t, s, aimPoint, dt);
            }

            if (t.ShotsRemaining > 0)
            {
                t.ShotTimer -= dt;
                if (t.ShotTimer <= 0f && valid && aimed) FireShot(t, s, aimPoint);
            }
            else if (t.CooldownTimer <= 0f && valid && aimed)
            {
                t.ShotsRemaining = Math.Max(1, s.shotsPerBurst);
                FireShot(t, s, aimPoint);
            }
        }

        private void FireShot(Tower t, TowerStats s, Vec2 aimPoint)
        {
            Vec2 dir = (aimPoint - t.Position).Normalized;
            if (dir.SqrMagnitude < 0.5f) dir = Vec2.FromAngleDegrees(t.AimAngle);
            var p = _projectilePool.Get();
            p.Id = _nextProjectileId++;
            p.Source = t;
            p.SourceType = t.Type;
            p.SourceSpecialization = t.Specialization;
            p.SourceLevel = t.Level;
            p.Lanes = t.ShotLanes;
            p.TurnSpeed = s.homingTurnSpeed;
            p.LockTimer = s.launchTime;
            p.Target = p.IsHoming ? t.Target : null;
            p.TargetId = p.IsHoming ? t.TargetId : 0;
            if (p.IsHoming)
            {
                // Missiles leave on alternating sides. The third of a volley swings wider than the first, on the same side.
                int pair = (Math.Max(1, s.shotsPerBurst) - t.ShotsRemaining) / 2;
                dir = Vec2.FromAngleDegrees(dir.AngleDegrees + t.LaunchSide * (s.launchAngle + 30f * pair));
                t.LaunchSide = -t.LaunchSide;
            }
            p.Position = t.Position + dir * MuzzleDistance;
            float speed = s.ShotSpeed(FlightDistance(t, s, aimPoint));
            p.Velocity = dir * speed;
            p.Radius = s.projectileRadius;
            p.AoeRadius = s.aoeRadius;
            p.SplashDamage = s.splashDamage;
            p.PierceRemaining = s.pierce;
            p.PierceFalloff = s.pierceFalloff;
            p.Lifetime = (s.range * 1.3f + 0.6f) / Math.Max(0.1f, speed);
            if (p.IsHoming) p.Lifetime += s.launchTime + HomingExtraLifetime;
            p.IsAlive = true;
            p.HitCount = 0;
            p.Damage = new DamageInfo
            {
                amount = s.damage,
                armorPierce = s.armorPierce,
                armorScale = 1f,
                executeThreshold = s.executeThreshold,
                executeMultiplier = s.executeMultiplier,
                slowAmount = s.slowAmount,
                slowDuration = s.slowDuration,
                burnDamagePerSecond = s.burnDamagePerSecond,
                burnDuration = s.burnDuration,
                source = t,
            };
            _projectiles.Add(p);
            Events.RaiseProjectileSpawned(p);

            t.ShotsRemaining--;
            t.TimeSinceFire = 0f;
            if (t.ShotsRemaining > 0)
            {
                t.ShotTimer = s.shotInterval;
            }
            else
            {
                // Carry over a sub-frame remainder so high fire rates stay accurate, without bursting after idling.
                float carry = Math.Max(t.CooldownTimer, -Config.simulation.fixedTimeStep);
                t.CooldownTimer = s.cooldown + Math.Min(0f, carry);
            }
            Events.RaiseTowerFired(t);
        }

        private void UpdatePulse(Tower t, TowerStats s)
        {
            if (t.CooldownTimer > 0f) return;
            _scratch.Clear();
            _grid.QueryCircle(t.Position, s.range, _scratch);
            int hits = 0;
            for (int k = 0; k < _scratch.Count; k++)
            {
                var e = _scratch[k];
                if (!IsTargetable(e)) continue;
                hits++;
            }
            if (hits == 0) return;
            var info = new DamageInfo
            {
                amount = s.damage,
                armorPierce = s.armorPierce,
                armorScale = 1f,
                executeMultiplier = 1f,
                slowAmount = s.slowAmount,
                slowDuration = s.slowDuration,
                source = t,
            };
            for (int k = 0; k < _scratch.Count; k++)
            {
                var e = _scratch[k];
                if (IsTargetable(e)) ApplyDamage(e, info);
            }
            float carry = Math.Max(t.CooldownTimer, -Config.simulation.fixedTimeStep);
            t.CooldownTimer = s.cooldown + Math.Min(0f, carry);
            t.TimeSinceFire = 0f;
            Events.RaiseTowerPulsed(t, s.range);
            Events.RaiseTowerFired(t);
        }

        /// <summary>
        /// Beams have no visible end: they run past the edge of the screen and damage everything they cross.
        /// The tower's range only limits which enemies it aims at.
        /// </summary>
        private float BeamLength => 2f * (Map.Field.Width + Map.Field.Height);

        private void TraceBeam(Tower t, TowerStats s) =>
            t.BeamPointCount = BeamPath.Trace(Map.Field, t.Position, Vec2.FromAngleDegrees(t.AimAngle), s.beamReflections, BeamLength, t.BeamPoints);

        private void UpdateBeam(Tower t, TowerStats s, float dt, bool valid)
        {
            if (t.BeamActive)
            {
                t.BeamTimer -= dt;
                if (valid)
                {
                    AimAt(t, s, t.Target.Position, dt);
                    t.BeamIdleTimer = 0f;
                }
                else t.BeamIdleTimer += dt;

                TraceBeam(t, s);
                t.BeamTickTimer -= dt;
                int guard = 0;
                while (t.BeamTickTimer <= 0f && guard++ < 8)
                {
                    BeamTick(t, s);
                    t.BeamTickTimer += s.beamTickInterval;
                }
                if (t.BeamTimer <= 0f || t.BeamIdleTimer > 0.6f) StopBeam(t);
                return;
            }

            if (!valid) return;
            bool aimed = AimAt(t, s, t.Target.Position, dt);
            if (t.CooldownTimer <= 0f && aimed)
            {
                t.BeamActive = true;
                t.BeamTimer = s.beamDuration;
                t.BeamTickTimer = 0f;
                t.BeamIdleTimer = 0f;
                TraceBeam(t, s);
                t.TimeSinceFire = 0f;
                Events.RaiseBeamStarted(t);
                Events.RaiseTowerFired(t);
            }
        }

        private void BeamTick(Tower t, TowerStats s)
        {
            float halfWidth = s.beamWidth * 0.5f;
            var info = new DamageInfo
            {
                amount = s.damage * s.beamTickInterval,
                armorPierce = s.armorPierce,
                armorScale = s.beamTickInterval,
                executeMultiplier = 1f,
                source = t,
            };
            // Collect first, so that an enemy near a bounce or on two legs of the beam is hit once.
            _beamHits.Clear();
            for (int leg = 1; leg < t.BeamPointCount; leg++)
            {
                Vec2 a = t.BeamPoints[leg - 1], b = t.BeamPoints[leg];
                _scratch2.Clear();
                _grid.QueryBox(a, b, halfWidth, _scratch2);
                for (int k = 0; k < _scratch2.Count; k++)
                {
                    var e = _scratch2[k];
                    if (!IsTargetable(e) || _beamHits.Contains(e)) continue;
                    if (MathUtil.DistancePointSegment(e.Position, a, b) <= halfWidth + e.Radius) _beamHits.Add(e);
                }
            }
            for (int k = 0; k < _beamHits.Count; k++) ApplyDamage(_beamHits[k], info);
        }

        private void StopBeam(Tower t)
        {
            if (!t.BeamActive) return;
            t.BeamActive = false;
            t.CooldownTimer = t.Stats.cooldown;
            Events.RaiseBeamEnded(t);
        }

        // ================================================================== Projectiles

        /// <summary>Extra seconds a homing missile may fly, for its curved path.</summary>
        private const float HomingExtraLifetime = 1.5f;
        /// <summary>A missile whose target is gone locks onto the closest enemy within this distance of itself.</summary>
        private const float RelockRadius = 3f;
        /// <summary>How fast the turn tightens after locking on (per second), so that missiles never circle their target.</summary>
        private const float TurnTightening = 5f;

        private void SteerMissile(Projectile p, float dt)
        {
            p.LockTimer -= dt;
            if (p.LockTimer > 0f) return;
            if (!p.HasValidTarget)
            {
                _scratch.Clear();
                _grid.QueryCircle(p.Position, RelockRadius, _scratch);
                for (int k = _scratch.Count - 1; k >= 0; k--)
                    if (!IsTargetable(_scratch[k])) _scratch.RemoveAt(k);
                p.Target = Targeting.Select(TargetPriority.Closest, p.Position, RelockRadius, _scratch);
                p.TargetId = p.Target != null ? p.Target.Id : 0;
                if (p.Target == null) return;
            }
            float turn = p.TurnSpeed * (1f - p.LockTimer * TurnTightening) * dt;
            float heading = MathUtil.MoveTowardsAngle(p.Velocity.AngleDegrees, (p.Target.Position - p.Position).AngleDegrees, turn);
            p.Velocity = Vec2.FromAngleDegrees(heading) * p.Velocity.Magnitude;
        }

        private void UpdateProjectiles(float dt)
        {
            Rect2 bounds = Map.Field.Inset(-1f);
            for (int i = 0; i < _projectiles.Count; i++)
            {
                var p = _projectiles[i];
                if (!p.IsAlive) continue;
                p.Lifetime -= dt;
                if (p.Lifetime <= 0f) { p.IsAlive = false; continue; }

                if (p.IsHoming) SteerMissile(p, dt);
                Vec2 a = p.Position;
                Vec2 b = a + p.Velocity * dt;
                _scratch.Clear();
                _grid.QueryBox(a, b, p.Radius, _scratch);

                // Process hits along the swept segment in order (supports piercing).
                while (p.IsAlive)
                {
                    Enemy hit = null;
                    float bestT = 2f;
                    for (int k = 0; k < _scratch.Count; k++)
                    {
                        var e = _scratch[k];
                        if (!IsTargetable(e) || p.AlreadyHit(e.Id)) continue;
                        if (p.IsHoming && (e != p.Target || e.Id != p.TargetId)) continue;
                        float tHit = MathUtil.SegmentCircleHit(a, b, e.Position, e.Radius + p.Radius);
                        if (tHit >= 0f && tHit < bestT) { bestT = tHit; hit = e; }
                    }
                    if (hit == null) break;

                    Vec2 impact = Vec2.Lerp(a, b, bestT);
                    if (p.AoeRadius > 0f)
                    {
                        Explode(p, hit, impact);
                        p.IsAlive = false;
                        break;
                    }
                    var damage = p.NextHitDamage();
                    p.RecordHit(hit.Id);
                    ApplyDamage(hit, damage);
                    Events.RaiseProjectileImpact(impact, 0f, p.SourceType);
                    if (p.PierceRemaining > 0) p.PierceRemaining--;
                    else { p.IsAlive = false; p.Position = impact; }
                }

                if (p.IsAlive)
                {
                    p.Position = b;
                    // Missiles fired from the edge of the field may swing out of it before they turn back.
                    if (!p.IsHoming && !bounds.Contains(b)) p.IsAlive = false;
                }
            }
        }

        private void Explode(Projectile p, Enemy direct, Vec2 at)
        {
            p.Position = at;
            var hit = p.Damage;
            hit.amount += p.SplashDamage;
            ApplyDamage(direct, hit);
            _scratch2.Clear();
            _grid.QueryCircle(at, p.AoeRadius, _scratch2);
            var splash = p.Damage;
            splash.amount = p.SplashDamage;
            for (int k = 0; k < _scratch2.Count; k++)
            {
                var e = _scratch2[k];
                if (e == direct || !IsTargetable(e)) continue;
                ApplyDamage(e, splash);
            }
            Events.RaiseProjectileImpact(at, p.AoeRadius, p.SourceType);
        }

        // ================================================================== Cleanup

        private void Cleanup()
        {
            for (int i = _enemies.Count - 1; i >= 0; i--)
            {
                var e = _enemies[i];
                if (e.IsAlive) continue;
                _enemies.RemoveAt(i);
                _enemyPool.Release(e);
            }
            for (int i = _projectiles.Count - 1; i >= 0; i--)
            {
                var p = _projectiles[i];
                if (p.IsAlive) continue;
                _projectiles.RemoveAt(i);
                Events.RaiseProjectileDespawned(p);
                p.Source = null;
                p.Target = null;
                _projectilePool.Release(p);
            }
        }
    }
}
