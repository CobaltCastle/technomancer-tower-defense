using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Technomancer.Core;

/// <summary>
/// Headless balance simulation: a bot builds and upgrades towers and plays until game over.
/// The skilled bot (mixed, single) takes the spot covering the most road and spends credits right away.
/// The casual bot tries a few random spots and only spends between waves.
/// Usage: dotnet run -- sim [runs] [strategy: mixed|casual|single:<Type>|none] [healthGrowthPerWave healthGrowthQuadratic]
/// </summary>
public static class Sim
{
    public static int Run(string[] args)
    {
        int runs = args.Length > 0 ? int.Parse(args[0]) : 10;
        string strategy = args.Length > 1 ? args[1] : "mixed";
        var waves = new int[runs];
        var scores = new long[runs];
        var logs = new string[runs];
        var sw = System.Diagnostics.Stopwatch.StartNew();
        Parallel.For(0, runs, i =>
        {
            var cfg = DefaultGameConfig.Create();
            if (args.Length > 3)
            {
                cfg.waves.healthGrowthPerWave = float.Parse(args[2]);
                cfg.waves.healthGrowthQuadratic = float.Parse(args[3]);
            }
            waves[i] = PlayOne(cfg, 1000 + i, strategy, out scores[i], out logs[i]);
        });
        for (int i = 0; i < runs; i++) Console.WriteLine($"seed {1000 + i}: wave {waves[i]} score {scores[i]} {logs[i]}");
        var sorted = waves.OrderBy(w => w).ToArray();
        Console.WriteLine($"strategy={strategy} avgWave={waves.Average():0.0} min={sorted[0]} p10={sorted[runs / 10]} median={sorted[runs / 2]} p90={sorted[runs * 9 / 10]} max={sorted[runs - 1]} avgScore={scores.Average():0} time={sw.ElapsedMilliseconds}ms");
        return 0;
    }

    static readonly TowerType[] MixedOrder =
    {
        TowerType.Autocannon, TowerType.Burst, TowerType.Autocannon, TowerType.Railgun, TowerType.Thumper,
        TowerType.Sniper, TowerType.Laser, TowerType.Burst, TowerType.Railgun, TowerType.Sniper, TowerType.Thumper, TowerType.Laser,
    };

    public static int PlayOne(GameConfig cfg, int seed, string strategy, out long score, out string log)
    {
        var s = new GameSession(cfg, seed);
        var rng = new Rng(seed);
        var spots = new List<Vec2>();
        for (float y = 0.5f; y < s.Map.Field.Height; y += 0.45f)
            for (float x = 0.5f; x < s.Map.Field.Width; x += 0.45f)
                if (s.Placement.IsTerrainBuildable(new Vec2(x, y))) spots.Add(new Vec2(x, y));
        var coverageCache = new Dictionary<float, float[]>();
        float[] Coverage(float range)
        {
            if (coverageCache.TryGetValue(range, out var c)) return c;
            c = new float[spots.Count];
            for (int i = 0; i < spots.Count; i++)
            {
                int n = 0;
                for (int k = 0; k < s.Map.Road.PointCount; k += 2)
                {
                    float d = s.Map.Road.DistanceAt(k);
                    if (d < s.Map.EntranceDistance || d > s.Map.ExitDistance) continue;
                    if (Vec2.SqrDistance(spots[i], s.Map.Road.Point(k)) <= range * range) n++;
                }
                c[i] = n;
            }
            coverageCache[range] = c;
            return c;
        }

        bool casual = strategy == "casual";
        int buildIndex = 0;
        var paths = new Dictionary<Tower, Specialization>();
        void Act()
        {
            if (strategy == "none") return;
            for (int guard = 0; guard < 20; guard++)
            {
                TowerType next = strategy.StartsWith("single:")
                    ? (TowerType)Enum.Parse(typeof(TowerType), strategy.Substring(7))
                    : MixedOrder[buildIndex % MixedOrder.Length];
                // Upgrade first when we have a decent number of towers.
                if (s.Towers.Count >= 5 && rng.Chance(0.55f))
                {
                    var candidates = s.Towers.Where(t => t.Level < 3).OrderBy(t => t.Level).ToList();
                    bool upgraded = false;
                    foreach (var t in candidates)
                    {
                        if (!paths.TryGetValue(t, out var p)) { p = rng.Chance(0.5f) ? Specialization.PathA : Specialization.PathB; paths[t] = p; }
                        if (s.TryUpgradeTower(t, t.Level == 1 ? Specialization.None : p) == UpgradeResult.Success) { upgraded = true; break; }
                    }
                    if (upgraded) continue;
                }
                var def = cfg.Tower(next);
                if (s.Economy.Credits < def.cost) return;
                var cov = Coverage(def.stats.range);
                int best = -1; float bestScore = 0;
                int tries = casual ? 3 : spots.Count;
                for (int n = 0; n < tries; n++)
                {
                    int i = casual ? rng.Range(0, spots.Count) : n;
                    if (cov[i] <= bestScore) continue;
                    if (s.CheckPlacement(spots[i]) != PlacementResult.Valid) continue;
                    best = i; bestScore = cov[i];
                }
                if (best < 0) return;
                s.TryBuildTower(next, spots[best], out _);
                buildIndex++;
            }
        }

        Act();
        s.StartNextWave();
        float actTimer = 0f;
        const float dt = 1f / 60f;
        int maxWave = 200;
        while (s.Phase != RunPhase.Over && s.WaveNumber <= maxWave)
        {
            s.Tick(dt);
            actTimer += dt;
            if (actTimer >= 1f) { actTimer = 0f; if (!casual) Act(); }
            if (s.Phase == RunPhase.Intermission && s.IntermissionRemaining < cfg.waves.intermissionDuration - 2f)
            {
                Act();
                s.StartNextWave();
            }
        }
        score = s.Score.Score;
        var levels = s.Towers.GroupBy(t => t.Level).OrderBy(g => g.Key).Select(g => $"L{g.Key}x{g.Count()}");
        log = $"towers={s.Towers.Count} [{string.Join(",", levels)}] credits={s.Economy.Credits} kills={s.Score.EnemiesDestroyed} consistent={s.Economy.IsConsistent}";
        return s.WaveNumber;
    }
}
