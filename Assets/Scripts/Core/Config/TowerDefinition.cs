using System;

namespace Technomancer.Core
{
    /// <summary>One purchasable upgrade and the complete stats of the tower once it is bought.</summary>
    [Serializable]
    public class UpgradeLevel
    {
        public string name = "Upgrade";
        public int cost = 50;
        /// <summary>Short human-readable summary shown in the upgrade inspector.</summary>
        public string summary = "";
        /// <summary>The tower's full stats at this level, not changes relative to the level before.</summary>
        public TowerStats stats;

        public UpgradeLevel Clone()
        {
            var c = (UpgradeLevel)MemberwiseClone();
            c.stats = stats.Clone();
            return c;
        }
    }

    /// <summary>Data describing one tower type. Wrapped by TowerConfig ScriptableObjects in Unity.</summary>
    [Serializable]
    public class TowerDefinition
    {
        public TowerType type;
        public string displayName = "Tower";
        public string role = "";
        public AttackMode attackMode = AttackMode.Projectile;
        public int cost = 50;

        /// <summary>Stats of the tower as built (level 1).</summary>
        public TowerStats stats;
        /// <summary>Level 2: the same for every tower of this type.</summary>
        public UpgradeLevel level2 = new UpgradeLevel();
        /// <summary>Level 3: the player chooses one of these two.</summary>
        public UpgradeLevel pathA = new UpgradeLevel();
        public UpgradeLevel pathB = new UpgradeLevel();

        public UpgradeLevel GetPath(Specialization s) => s == Specialization.PathB ? pathB : pathA;

        public TowerDefinition Clone()
        {
            var c = (TowerDefinition)MemberwiseClone();
            c.stats = stats.Clone();
            c.level2 = level2.Clone();
            c.pathA = pathA.Clone();
            c.pathB = pathB.Clone();
            return c;
        }
    }
}
