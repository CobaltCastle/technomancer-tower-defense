using System;
using System.Collections.Generic;

namespace Technomancer.Core
{
    /// <summary>Runtime state of a single enemy. Instances are pooled and reused.</summary>
    public sealed class Enemy
    {
        public int Id { get; internal set; }
        public EnemyDefinition Definition { get; private set; }
        public EnemyType Type => Definition.type;

        public float MaxHealth { get; private set; }
        public float Health { get; internal set; }
        public float BaseSpeed { get; private set; }
        public float Armor { get; private set; }
        public float DamageResistance { get; private set; }
        public float Radius { get; private set; }
        public int CreditReward { get; private set; }
        public int ScorePoints { get; private set; }

        /// <summary>Distance travelled along the road (the enemy's "road position").</summary>
        public float Distance { get; internal set; }
        public Vec2 Position { get; internal set; }
        public Vec2 Direction { get; internal set; }
        internal int SegmentHint;

        /// <summary>The strongest active slow. Slows from several towers never add up.</summary>
        public float SlowAmount { get; private set; }

        private struct Slow
        {
            public float amount, timeLeft;
            public Tower source;
        }

        private readonly List<Slow> _slows = new List<Slow>();

        internal struct Burn
        {
            public float damagePerSecond, timeLeft;
            public Tower source;
        }

        internal readonly List<Burn> Burns = new List<Burn>();
        internal float BurnTickTimer;
        public bool IsBurning => Burns.Count > 0;

        public bool IsAlive { get; internal set; }
        public bool ReachedExit { get; internal set; }
        public float Age { get; internal set; }
        public int WaveNumber { get; internal set; }

        public float HealthFraction => MaxHealth > 0f ? Health / MaxHealth : 0f;
        public float CurrentSpeed => BaseSpeed * (1f - SlowAmount);
        public bool IsSlowed => SlowAmount > 0f;

        /// <summary>Every slow on the enemy, including those a stronger one overrides. The tower is null for slows without one.</summary>
        public int SlowCount => _slows.Count;
        public Tower SlowSource(int index) => _slows[index].source;

        internal void Init(int id, EnemyDefinition def, float healthMultiplier, float speedMultiplier, float armorBonus, int wave, float rewardMultiplier = 1f)
        {
            Id = id;
            Definition = def;
            MaxHealth = def.maxHealth * healthMultiplier;
            Health = MaxHealth;
            BaseSpeed = def.speed * speedMultiplier;
            Armor = def.armor + armorBonus;
            DamageResistance = def.damageResistance;
            Radius = def.radius;
            CreditReward = Math.Max(1, (int)Math.Round(def.creditReward * rewardMultiplier));
            ScorePoints = def.scorePoints;
            Distance = 0f;
            SegmentHint = 0;
            _slows.Clear();
            SlowAmount = 0f;
            Burns.Clear();
            BurnTickTimer = 0f;
            IsAlive = true;
            ReachedExit = false;
            Age = 0f;
            WaveNumber = wave;
        }

        /// <summary>Adds a slow, or renews the one this source already applied.</summary>
        internal void ApplySlow(float amount, float duration, Tower source)
        {
            if (amount <= 0f || duration <= 0f) return;
            if (source != null) RemoveSlowsFrom(source);
            _slows.Add(new Slow { amount = MathUtil.Clamp(amount, 0f, 0.9f), timeLeft = duration, source = source });
            RefreshSlowAmount();
        }

        /// <summary>Ends slows that ran out and slows from towers whose range the enemy has left.</summary>
        internal void UpdateSlows(float dt)
        {
            if (_slows.Count == 0) return;
            for (int i = _slows.Count - 1; i >= 0; i--)
            {
                var slow = _slows[i];
                slow.timeLeft -= dt;
                bool inRange = slow.source == null || Targeting.InRange(slow.source.Position, slow.source.Stats.range, this);
                if (slow.timeLeft > 0f && inRange) _slows[i] = slow;
                else _slows.RemoveAt(i);
            }
            RefreshSlowAmount();
        }

        internal void RemoveSlowsFrom(Tower source)
        {
            for (int i = _slows.Count - 1; i >= 0; i--)
                if (_slows[i].source == source) _slows.RemoveAt(i);
            RefreshSlowAmount();
        }

        private void RefreshSlowAmount()
        {
            SlowAmount = 0f;
            for (int i = 0; i < _slows.Count; i++) SlowAmount = Math.Max(SlowAmount, _slows[i].amount);
        }
    }
}
