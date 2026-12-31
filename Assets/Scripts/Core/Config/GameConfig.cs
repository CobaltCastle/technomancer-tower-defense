using System;
using System.Collections.Generic;

namespace Technomancer.Core
{
    /// <summary>
    /// Complete set of gameplay data for a run. Built either from ScriptableObjects (Unity)
    /// or from <see cref="DefaultGameConfig"/> (tests / fallback).
    /// </summary>
    public sealed class GameConfig
    {
        public readonly TowerDefinition[] towers = new TowerDefinition[EnumMeta.TowerTypeCount];
        public readonly EnemyDefinition[] enemies = new EnemyDefinition[EnumMeta.EnemyTypeCount];
        public MapSettings map = new MapSettings();
        public WaveSettings waves = new WaveSettings();
        public EconomySettings economy = new EconomySettings();
        public ScoringSettings scoring = new ScoringSettings();
        public SimulationSettings simulation = new SimulationSettings();

        public TowerDefinition Tower(TowerType t) => towers[(int)t];
        public EnemyDefinition Enemy(EnemyType t) => enemies[(int)t];

        /// <summary>All tower types from cheapest to most expensive; equal costs keep the enum order.</summary>
        public TowerType[] TowerTypesByCost()
        {
            var types = new TowerType[towers.Length];
            for (int i = 0; i < types.Length; i++) types[i] = (TowerType)i;
            Array.Sort(types, (a, b) =>
            {
                int byCost = Tower(a).cost.CompareTo(Tower(b).cost);
                return byCost != 0 ? byCost : a.CompareTo(b);
            });
            return types;
        }

        /// <summary>Returns a list of configuration problems; empty when the config is usable.</summary>
        public List<string> Validate()
        {
            var errors = new List<string>();
            for (int i = 0; i < towers.Length; i++)
            {
                var t = towers[i];
                if (t == null) { errors.Add("Missing tower definition " + (TowerType)i); continue; }
                if ((int)t.type != i) errors.Add("Tower slot " + i + " holds " + t.type);
                if (t.cost <= 0) errors.Add(t.displayName + ": cost must be positive");
                if (t.level2.cost <= 0 || t.pathA.cost <= 0 || t.pathB.cost <= 0) errors.Add(t.displayName + ": upgrade costs must be positive");
                ValidateStats(errors, t.displayName, t.attackMode, t.stats);
                ValidateStats(errors, t.displayName + " level 2", t.attackMode, t.level2.stats);
                ValidateStats(errors, t.displayName + " " + t.pathA.name, t.attackMode, t.pathA.stats);
                ValidateStats(errors, t.displayName + " " + t.pathB.name, t.attackMode, t.pathB.stats);
            }
            for (int i = 0; i < enemies.Length; i++)
            {
                var e = enemies[i];
                if (e == null) { errors.Add("Missing enemy definition " + (EnemyType)i); continue; }
                if ((int)e.type != i) errors.Add("Enemy slot " + i + " holds " + e.type);
                if (e.maxHealth <= 0) errors.Add(e.displayName + ": health must be positive");
                if (e.speed <= 0) errors.Add(e.displayName + ": speed must be positive");
                if (e.waveCost <= 0) errors.Add(e.displayName + ": wave cost must be positive");
                if (e.damageResistance < 0 || e.damageResistance > 0.9f) errors.Add(e.displayName + ": resistance must be in [0, 0.9]");
            }
            if (map.minTurns < 1 || map.maxTurns < map.minTurns) errors.Add("Map turns must satisfy 1 <= minTurns <= maxTurns");
            if (map.minLegLength < map.minSectionSeparation) errors.Add("Map minLegLength must be at least minSectionSeparation");
            if (economy.startingLives <= 0) errors.Add("Starting lives must be positive");
            if (economy.sellRefundFraction < 0 || economy.sellRefundFraction > 1) errors.Add("Sell refund must be within [0,1]");
            if (simulation.fixedTimeStep <= 0) errors.Add("Fixed time step must be positive");
            if (simulation.gameSpeeds == null || simulation.gameSpeeds.Length == 0) errors.Add("At least one game speed required");
            return errors;
        }

        private static void ValidateStats(List<string> errors, string name, AttackMode mode, in TowerStats s)
        {
            if (s.range <= 0) errors.Add(name + ": range must be positive");
            if (s.cooldown <= 0) errors.Add(name + ": cooldown must be positive");
            if (s.damage < 0 || s.splashDamage < 0 || s.burnDamagePerSecond < 0) errors.Add(name + ": damage cannot be negative");
            if (s.damage <= 0 && s.splashDamage <= 0 && s.slowAmount <= 0) errors.Add(name + ": must deal damage or slow");
            if (s.slowAmount > 0 && s.slowDuration <= 0) errors.Add(name + ": slow duration must be positive");
            if (mode == AttackMode.Projectile && s.shotsPerBurst < 1) errors.Add(name + ": shotsPerBurst must be >= 1");
            if (mode == AttackMode.Projectile && s.projectileSpeed <= 0) errors.Add(name + ": projectile speed must be positive");
            if (s.launchTime < 0 || s.homingTurnSpeed < 0) errors.Add(name + ": launch time and homing turn speed cannot be negative");
            if (mode == AttackMode.Beam && (s.beamDuration <= 0 || s.beamTickInterval <= 0)) errors.Add(name + ": invalid beam timings");
            if (s.beamReflections < 0 || s.beamReflections > BeamPath.MaxReflections) errors.Add(name + ": beam reflections must be in [0, " + BeamPath.MaxReflections + "]");
        }
    }
}
