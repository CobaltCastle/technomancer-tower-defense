namespace Technomancer.Core
{
    /// <summary>
    /// The shipped balance values. The Unity editor generates ScriptableObject assets from these
    /// so designers can tune them in the inspector; tests use them directly.
    ///
    /// Relative design targets (1-10 scale from the design brief) map to world values here.
    /// The battlefield is 10 x 15 world units.
    /// </summary>
    public static class DefaultGameConfig
    {
        public static GameConfig Create()
        {
            var c = new GameConfig();
            c.enemies[(int)EnemyType.Standard] = Standard();
            c.enemies[(int)EnemyType.Scout] = Scout();
            c.enemies[(int)EnemyType.Tank] = Tank();
            c.enemies[(int)EnemyType.Armored] = Armored();

            c.towers[(int)TowerType.Railgun] = Railgun();
            c.towers[(int)TowerType.Autocannon] = Autocannon();
            c.towers[(int)TowerType.Burst] = Burst();
            c.towers[(int)TowerType.Thumper] = Thumper();
            c.towers[(int)TowerType.Laser] = Laser();
            c.towers[(int)TowerType.Sniper] = Sniper();
            return c;
        }

        // ------------------------------------------------------------------ Enemies

        public static EnemyDefinition Standard() => new EnemyDefinition
        {
            type = EnemyType.Standard, displayName = "Standard",
            maxHealth = 45f, speed = 1.25f, armor = 0f, damageResistance = 0f, radius = 0.253f,
            creditReward = 3, scorePoints = 20, waveCost = 2, firstWave = 1,
            selectionWeight = 1.0f, lateWaveWeightGrowth = 0f, spawnSpacing = 0.65f, armorGrowth = 0f,
        };

        public static EnemyDefinition Scout() => new EnemyDefinition
        {
            type = EnemyType.Scout, displayName = "Scout",
            maxHealth = 19.5f, speed = 2.3f, armor = 0f, damageResistance = 0f, radius = 0.211f,
            creditReward = 2, scorePoints = 10, waveCost = 1, firstWave = 1,
            selectionWeight = 0.8f, lateWaveWeightGrowth = 0f, spawnSpacing = 0.38f, armorGrowth = 0f,
        };

        public static EnemyDefinition Tank() => new EnemyDefinition
        {
            type = EnemyType.Tank, displayName = "Tank",
            maxHealth = 225f, speed = 0.7f, armor = 1f, damageResistance = 0.1f, radius = 0.359f,
            creditReward = 9, scorePoints = 100, waveCost = 5, firstWave = 4,
            selectionWeight = 0.55f, lateWaveWeightGrowth = 0.25f, spawnSpacing = 1.1f, armorGrowth = 0.5f,
        };

        public static EnemyDefinition Armored() => new EnemyDefinition
        {
            type = EnemyType.Armored, displayName = "Armored",
            maxHealth = 82.5f, speed = 1.05f, armor = 4f, damageResistance = 0.2f, radius = 0.285f,
            creditReward = 8, scorePoints = 50, waveCost = 8, firstWave = 8,
            selectionWeight = 0.45f, lateWaveWeightGrowth = 0.35f, spawnSpacing = 0.85f, armorGrowth = 1f,
        };

        // ------------------------------------------------------------------ Towers

        private delegate void Change(ref TowerStats s);

        /// <summary>An upgrade described by what changes from the level before it.</summary>
        private static UpgradeLevel Upgrade(TowerStats from, string name, int cost, string summary, Change change)
        {
            var stats = from.Clone();
            change(ref stats);
            return new UpgradeLevel { name = name, cost = cost, summary = summary, stats = stats };
        }

        private const string Level2 = "Level 2";

        public static TowerDefinition Railgun()
        {
            var l1 = new TowerStats
            {
                damage = 15f, range = 4f, cooldown = 1f, shotsPerBurst = 1,
                projectileSpeed = 9.75f, projectileRadius = 0.08f, armorPierce = 2f,
                executeMultiplier = 1f, turnSpeed = 300f, aimTolerance = 4f,
            };
            var l2 = Upgrade(l1, Level2, 60, "+25% damage", (ref TowerStats s) => s.damage = 18.75f);
            return new TowerDefinition
            {
                type = TowerType.Railgun, displayName = "Railgun", role = "Precise shots",
                attackMode = AttackMode.Projectile, cost = 70, stats = l1, level2 = l2,
                pathA = Upgrade(l2.stats, "Armor Piercing Rounds", 110, "Ignores armor and hits 3 enemies for 100%, 70% and 50% damage",
                    (ref TowerStats s) =>
                    {
                        s.pierce = 2;
                        s.pierceFalloff = new[] { 0.7f, 0.5f };
                        s.armorPierce = TowerStats.IgnoresArmor;
                    }),
                pathB = Upgrade(l2.stats, "Plasma Rounds", 120, "Each hit burns for 3 damage per second over 10 s, and burns stack",
                    (ref TowerStats s) => { s.burnDamagePerSecond = 3f; s.burnDuration = 10f; }),
            };
        }

        public static TowerDefinition Autocannon()
        {
            var l1 = new TowerStats
            {
                damage = 4f, range = 2.5f, cooldown = 1f / 4f, shotsPerBurst = 1,
                projectileSpeed = 11.25f, projectileRadius = 0.05f,
                executeMultiplier = 1f, turnSpeed = 720f, aimTolerance = 10f,
            };
            var l2 = Upgrade(l1, Level2, 45, "Double damage", (ref TowerStats s) => s.damage = 8f);
            return new TowerDefinition
            {
                type = TowerType.Autocannon, displayName = "Autocannon", role = "Rapid sustained fire",
                attackMode = AttackMode.Projectile, cost = 45, stats = l1, level2 = l2,
                pathA = Upgrade(l2.stats, "Accelerator", 85, "Fires 5 shots per second instead of 4", (ref TowerStats s) => s.cooldown = 1f / 5f),
                pathB = Upgrade(l2.stats, "Overcharger", 90, "+25% damage", (ref TowerStats s) => s.damage = 10f),
            };
        }

        /// <summary>Seconds from one Burst volley to the next, and between the missiles of a volley.</summary>
        private const float BurstCycle = 4f, BurstMissileInterval = 0.2f;

        /// <summary>A Burst volley fires one missile per level, which share the volley's damage equally.</summary>
        private static void Volley(ref TowerStats s, int missiles, float direct, float splash, float splashDiameter)
        {
            s.shotsPerBurst = missiles;
            s.cooldown = BurstCycle - BurstMissileInterval * (missiles - 1);
            s.damage = direct / missiles;
            s.splashDamage = splash / missiles;
            s.aoeRadius = splashDiameter * 0.5f;
        }

        public static TowerDefinition Burst()
        {
            var l1 = new TowerStats
            {
                range = 3f, shotInterval = BurstMissileInterval, projectileSpeed = 8.25f, projectileRadius = 0.07f,
                launchAngle = 65f, launchTime = 0.13f, homingTurnSpeed = 540f,
                executeMultiplier = 1f, turnSpeed = 540f, aimTolerance = 12f,
            };
            Volley(ref l1, 1, 75f, 6f, 1f);
            var l2 = Upgrade(l1, Level2, 50, "Fires 2 missiles for double damage", (ref TowerStats s) => Volley(ref s, 2, 150f, 12f, 1f));
            return new TowerDefinition
            {
                type = TowerType.Burst, displayName = "Burst", role = "Heavy missiles, slow reload",
                attackMode = AttackMode.Projectile, cost = 55, stats = l1, level2 = l2,
                pathA = Upgrade(l2.stats, "Clusterbomb", 95, "3 missiles with 3.5x wider blasts of 56 total damage, but no direct damage",
                    (ref TowerStats s) => Volley(ref s, 3, 0f, 56f, 3.5f)),
                pathB = Upgrade(l2.stats, "Tactical Strike", 100, "3 missiles for 200 total damage to one target, but no splash",
                    (ref TowerStats s) => Volley(ref s, 3, 200f, 0f, 0f)),
            };
        }

        public static TowerDefinition Thumper()
        {
            var l1 = new TowerStats
            {
                // The slow outlasts the gap between pulses, so it holds while an enemy stays in range. It ends when the enemy leaves.
                range = 1.5f, cooldown = 1f / 1.5f, shotsPerBurst = 1, slowAmount = 0.05f, slowDuration = 0.8f,
                executeMultiplier = 1f, aimTolerance = 180f,
            };
            var l2 = Upgrade(l1, Level2, 55, "Slows by 10% and reaches further", (ref TowerStats s) => { s.slowAmount = 0.1f; s.range = 2.5f; });
            return new TowerDefinition
            {
                type = TowerType.Thumper, displayName = "Thumper", role = "Slows all enemies in range",
                attackMode = AttackMode.Pulse, cost = 60, stats = l1, level2 = l2,
                pathA = Upgrade(l2.stats, "Earthquake", 100, "Pulses deal 30 damage, slow by 25% and reach further",
                    (ref TowerStats s) => { s.damage = 30f; s.slowAmount = 0.25f; s.range = 3f; }),
                pathB = Upgrade(l2.stats, "Tesla Tower", 100, "Slows by 50%, but reaches less far",
                    (ref TowerStats s) => { s.slowAmount = 0.5f; s.range = 2f; }),
            };
        }

        public static TowerDefinition Laser()
        {
            var l1 = new TowerStats
            {
                damage = 20f, range = 5f, cooldown = 5f, shotsPerBurst = 1, armorPierce = 1f,
                beamDuration = 3.5f, beamWidth = 0.16f, beamTickInterval = 0.1f,
                executeMultiplier = 1f, turnSpeed = 120f, aimTolerance = 8f,
            };
            var l2 = Upgrade(l1, Level2, 70, "Double beam damage", (ref TowerStats s) => s.damage = 40f);
            return new TowerDefinition
            {
                type = TowerType.Laser, displayName = "Laser", role = "Sustained piercing beam",
                attackMode = AttackMode.Beam, cost = 85, stats = l1, level2 = l2,
                pathA = Upgrade(l2.stats, "Refraction", 125, "The beam bounces off the edges of the battlefield twice",
                    (ref TowerStats s) => s.beamReflections = 2),
                pathB = Upgrade(l2.stats, "Amplifier", 130, "Triple beam damage, but triple cooldown",
                    (ref TowerStats s) => { s.damage = 120f; s.cooldown = 15f; }),
            };
        }

        public static TowerDefinition Sniper()
        {
            var l1 = new TowerStats
            {
                damage = 20f, range = 8f, cooldown = 3.5f, shotsPerBurst = 8, shotInterval = 0.5f,
                projectileSpeed = 10.5f, projectileRadius = 0.06f, armorPierce = 2f,
                executeMultiplier = 1f, turnSpeed = 360f, aimTolerance = 5f,
            };
            var l2 = Upgrade(l1, Level2, 75, "Double damage", (ref TowerStats s) => s.damage = 40f);
            return new TowerDefinition
            {
                type = TowerType.Sniper, displayName = "Sniper", role = "Long-range magazine fire",
                attackMode = AttackMode.Projectile, cost = 95, stats = l1, level2 = l2,
                pathA = Upgrade(l2.stats, "Extended Mag", 140, "Fires 12 shots before reloading instead of 8", (ref TowerStats s) => s.shotsPerBurst = 12),
                pathB = Upgrade(l2.stats, "Sharpshooter", 135, "+75% damage, but 50% longer between shots",
                    (ref TowerStats s) => { s.damage = 70f; s.shotInterval = 0.75f; }),
            };
        }
    }
}
