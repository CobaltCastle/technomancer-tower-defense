using System;

namespace Technomancer.Core
{
    /// <summary>Combat statistics of a tower at one level.</summary>
    [Serializable]
    public struct TowerStats
    {
        /// <summary>Armor pierce of attacks that ignore armor completely.</summary>
        public const float IgnoresArmor = 1000f;

        /// <summary>Direct damage per projectile, per pulse, or per second for beams. 0 for towers that only slow.</summary>
        public float damage;
        /// <summary>Targeting / effect radius in world units.</summary>
        public float range;
        /// <summary>Seconds between bursts (or between shots when shotsPerBurst == 1, or between beams/pulses).</summary>
        public float cooldown;
        public int shotsPerBurst;
        /// <summary>Seconds between shots inside a burst.</summary>
        public float shotInterval;
        /// <summary>World units per second. The top speed of paced shots.</summary>
        public float projectileSpeed;
        /// <summary>
        /// Paced shots slow down so that each takes one <see cref="cooldown"/> to reach its target: one lands as the next leaves.
        /// </summary>
        public bool pacedShots;
        public float projectileRadius;
        /// <summary>Degrees between the aim direction and the direction a homing missile leaves in. Missiles alternate sides.</summary>
        public float launchAngle;
        /// <summary>Seconds a homing missile flies outwards before it locks onto its target.</summary>
        public float launchTime;
        /// <summary>Degrees per second a homing missile turns right after locking on. 0 for shots that fly straight.</summary>
        public float homingTurnSpeed;
        /// <summary>Radius of the explosion on impact. 0 for shots that do not explode.</summary>
        public float aoeRadius;
        /// <summary>Damage to every enemy in the explosion. The enemy that was hit takes it on top of the direct damage.</summary>
        public float splashDamage;
        /// <summary>Additional enemies a projectile passes through.</summary>
        public int pierce;
        /// <summary>Fraction of the damage dealt to the 2nd, 3rd... enemy in the shot's path. Enemies past the end take full damage.</summary>
        public float[] pierceFalloff;
        public float armorPierce;
        /// <summary>Each hit starts its own burn, so burns stack. Burns ignore armor.</summary>
        public float burnDamagePerSecond;
        public float burnDuration;
        public float beamDuration;
        public float beamWidth;
        public float beamTickInterval;
        /// <summary>How many times the beam bounces off the edges of the battlefield.</summary>
        public int beamReflections;
        /// <summary>Fractional movement slow applied to hit enemies (0..0.9).</summary>
        public float slowAmount;
        public float slowDuration;
        /// <summary>Enemies at or below this health fraction take executeMultiplier damage.</summary>
        public float executeThreshold;
        public float executeMultiplier;
        /// <summary>Degrees per second the turret head can rotate. 0 = instant.</summary>
        public float turnSpeed;
        /// <summary>Maximum aim error in degrees before the tower will fire.</summary>
        public float aimTolerance;

        public TowerStats Clone()
        {
            var c = this;
            c.pierceFalloff = (float[])pierceFalloff?.Clone();
            return c;
        }

        /// <summary>Slowest a paced shot flies, so that one fired at a very close enemy does not hang in the air.</summary>
        private const float MinPacedSpeed = 1.5f;

        /// <summary>Speed of a shot that has this far to fly.</summary>
        public float ShotSpeed(float distance) =>
            pacedShots && cooldown > 0f ? Math.Min(projectileSpeed, Math.Max(MinPacedSpeed, distance / cooldown)) : projectileSpeed;

        /// <summary>Rough sustained damage per second against one enemy, with burns at their full stack.</summary>
        public float EstimatedDps(AttackMode mode)
        {
            switch (mode)
            {
                case AttackMode.Beam:
                    return damage * beamDuration / (beamDuration + cooldown);
                case AttackMode.Pulse:
                    return damage / cooldown;
                default:
                    float cycle = cooldown + shotInterval * (shotsPerBurst - 1);
                    return (damage + splashDamage + burnDamagePerSecond * burnDuration) * shotsPerBurst / cycle;
            }
        }
    }

    /// <summary>Runtime state of a placed tower.</summary>
    public sealed class Tower
    {
        public int Id { get; internal set; }
        public TowerDefinition Definition { get; internal set; }
        public TowerType Type => Definition.type;
        public AttackMode Mode => Definition.attackMode;
        public Vec2 Position { get; internal set; }

        /// <summary>
        /// How many bullets or beams are drawn side by side for each attack: one per level, except for the
        /// Amplifier, which merges its beams into a single large one.
        /// Purely visual. Together they are one attack that deals <see cref="TowerStats.damage"/> once.
        /// </summary>
        public int ShotLanes =>
            (Type == TowerType.Autocannon || Type == TowerType.Laser) && !HasLargeBeam ? Level : 1;

        /// <summary>Whether the tower draws one large beam as wide as the three beams of a level 3 Laser. Purely visual.</summary>
        public bool HasLargeBeam => Type == TowerType.Laser && Specialization == Specialization.PathB;

        public int Level { get; internal set; } = 1;
        public Specialization Specialization { get; internal set; }
        public TargetPriority Priority { get; set; } = TargetPriority.First;
        public TowerStats Stats { get; internal set; }

        /// <summary>Total credits spent on construction and upgrades (basis for sell refund).</summary>
        public int Invested { get; internal set; }
        public int Kills { get; internal set; }
        public float DamageDealt { get; internal set; }
        public float BuildTime { get; internal set; }

        /// <summary>Current turret heading in degrees.</summary>
        public float AimAngle { get; internal set; } = 90f;
        public Enemy Target { get; internal set; }
        internal int TargetId;
        internal float RetargetTimer;
        internal float CooldownTimer;
        internal int ShotsRemaining;
        internal float ShotTimer;
        /// <summary>Side the next homing missile leaves on: 1 for left of the aim direction, -1 for right.</summary>
        internal int LaunchSide = 1;

        public bool BeamActive { get; internal set; }
        internal float BeamTimer;
        internal float BeamTickTimer;
        internal float BeamIdleTimer;
        /// <summary>Corners of the beam from the tower to its end, valid while <see cref="BeamActive"/>.</summary>
        public Vec2[] BeamPoints { get; } = new Vec2[BeamPath.MaxPoints];
        public int BeamPointCount { get; internal set; }

        /// <summary>Seconds since the last shot/pulse/beam start (for recoil animation).</summary>
        public float TimeSinceFire { get; internal set; } = 999f;

        /// <summary>0..1 readiness of the next attack cycle (for UI / glow).</summary>
        public float Readiness
        {
            get
            {
                if (BeamActive || ShotsRemaining > 0) return 1f;
                float cd = Stats.cooldown;
                return cd <= 0f ? 1f : MathUtil.Clamp01(1f - CooldownTimer / cd);
            }
        }

        public bool HasValidTarget => Target != null && Target.IsAlive && Target.Id == TargetId;
    }
}
