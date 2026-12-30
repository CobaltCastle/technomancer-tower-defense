namespace Technomancer.Core
{
    /// <summary>A purchasable upgrade, used to inspect an upgrade before buying it.</summary>
    public struct UpgradeOption
    {
        public Specialization path;
        public int targetLevel;
        public int cost;
        public string pathName;
        public string summary;
        public TowerStats currentStats;
        public TowerStats upgradedStats;
        public bool affordable;
    }

    public enum UpgradeResult
    {
        Success = 0,
        MaxLevel = 1,
        InsufficientCredits = 2,
        InvalidPath = 3,
    }

    /// <summary>
    /// Tower levels and specialisations. Level 1 is the base tower, level 2 is a plain
    /// upgrade, and level 3 chooses one of two mutually exclusive specialisations. No resets during a run.
    /// </summary>
    public sealed class UpgradeManager
    {
        public const int MaxLevel = 3;
        private readonly EconomyManager _economy;

        public UpgradeManager(EconomyManager economy)
        {
            _economy = economy;
        }

        private static UpgradeLevel UpgradeFor(TowerDefinition def, int level, Specialization spec) =>
            level >= 3 ? def.GetPath(spec) : def.level2;

        /// <summary>Stats at a level. <paramref name="spec"/> only matters at level 3.</summary>
        public static TowerStats ComputeStats(TowerDefinition def, int level, Specialization spec) =>
            level <= 1 ? def.stats : UpgradeFor(def, level, spec).stats;

        /// <summary>Number of options (0, 1 or 2) available for the tower's next level.</summary>
        public int GetOptions(Tower tower, UpgradeOption[] buffer)
        {
            if (tower.Level >= MaxLevel) return 0;
            if (tower.Level < MaxLevel - 1)
            {
                buffer[0] = MakeOption(tower, Specialization.None);
                return 1;
            }
            buffer[0] = MakeOption(tower, Specialization.PathA);
            buffer[1] = MakeOption(tower, Specialization.PathB);
            return 2;
        }

        private UpgradeOption MakeOption(Tower tower, Specialization path)
        {
            int targetLevel = tower.Level + 1;
            var lvl = UpgradeFor(tower.Definition, targetLevel, path);
            return new UpgradeOption
            {
                path = path,
                targetLevel = targetLevel,
                cost = lvl.cost,
                pathName = lvl.name,
                summary = lvl.summary,
                currentStats = tower.Stats,
                upgradedStats = lvl.stats,
                affordable = _economy.CanAfford(lvl.cost),
            };
        }

        /// <summary>The final level needs a specialisation; the level before it has none to choose.</summary>
        public UpgradeResult Validate(Tower tower, Specialization path)
        {
            if (tower.Level >= MaxLevel) return UpgradeResult.MaxLevel;
            bool choosesPath = tower.Level == MaxLevel - 1;
            if (choosesPath != (path != Specialization.None)) return UpgradeResult.InvalidPath;
            int cost = UpgradeFor(tower.Definition, tower.Level + 1, path).cost;
            return _economy.CanAfford(cost) ? UpgradeResult.Success : UpgradeResult.InsufficientCredits;
        }

        public UpgradeResult TryUpgrade(Tower tower, Specialization path)
        {
            var v = Validate(tower, path);
            if (v != UpgradeResult.Success) return v;
            var upgrade = UpgradeFor(tower.Definition, tower.Level + 1, path);
            if (!_economy.TrySpend(upgrade.cost, CreditSink.TowerUpgrade)) return UpgradeResult.InsufficientCredits;
            tower.Level += 1;
            tower.Specialization = path;
            tower.Invested += upgrade.cost;
            tower.Stats = upgrade.stats;
            return UpgradeResult.Success;
        }
    }
}
