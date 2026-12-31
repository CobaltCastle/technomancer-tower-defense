namespace Technomancer.Core
{
    /// <summary>A pooled projectile in flight.</summary>
    public sealed class Projectile
    {
        public const int MaxTrackedHits = 8;

        public int Id { get; internal set; }
        public TowerType SourceType { get; internal set; }
        public Specialization SourceSpecialization { get; internal set; }
        /// <summary>Tower level and <see cref="Tower.ShotLanes"/> when the shot was fired.</summary>
        public int SourceLevel { get; internal set; }
        public int Lanes { get; internal set; }
        public Tower Source { get; internal set; }
        public Vec2 Position { get; internal set; }
        public Vec2 Velocity { get; internal set; }
        public float Radius { get; internal set; }
        public float AoeRadius { get; internal set; }
        public float SplashDamage { get; internal set; }
        public int PierceRemaining { get; internal set; }
        public float Lifetime { get; internal set; }
        public bool IsAlive { get; internal set; }

        /// <summary>Homing missiles fly outwards first, then turn onto their target, and hit nothing else directly.</summary>
        public bool IsHoming => TurnSpeed > 0f;
        /// <summary>The enemy a homing missile is after. Null for shots that fly straight.</summary>
        public Enemy Target { get; internal set; }
        internal int TargetId;
        internal float TurnSpeed;
        /// <summary>Seconds until the missile locks on. Below zero, the time since then.</summary>
        internal float LockTimer;
        internal bool HasValidTarget => Target != null && Target.IsAlive && Target.Id == TargetId;
        internal DamageInfo Damage;
        internal float[] PierceFalloff;

        internal readonly int[] HitIds = new int[MaxTrackedHits];
        internal int HitCount;

        /// <summary>Damage for the next enemy in line, after the falloff for those already hit.</summary>
        internal DamageInfo NextHitDamage()
        {
            var d = Damage;
            int i = HitCount - 1;
            if (PierceFalloff != null && i >= 0 && i < PierceFalloff.Length) d.amount *= PierceFalloff[i];
            return d;
        }

        internal bool AlreadyHit(int enemyId)
        {
            for (int i = 0; i < HitCount; i++) if (HitIds[i] == enemyId) return true;
            return false;
        }

        internal void RecordHit(int enemyId)
        {
            if (HitCount < MaxTrackedHits) HitIds[HitCount++] = enemyId;
            else HitIds[HitCount - 1] = enemyId;
        }
    }
}
