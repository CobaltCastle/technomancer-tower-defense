using System;

namespace Technomancer.Core
{
    [Serializable]
    public class MapSettings
    {
        public float fieldWidth = 10f;
        public float fieldHeight = 15f;
        /// <summary>Three quarters of the width of a tower.</summary>
        public float roadWidth = 0.632f;
        /// <summary>Extra no-build boundary around the road edge. At 0, towers may touch the road but not overlap it.</summary>
        public float placementMargin = 0f;
        public float towerRadius = 0.4215f;
        /// <summary>Distance between the field border and the outermost road centre line.</summary>
        public float edgeMargin = 0.6f;
        public float minRoadLength = 22f;
        public float maxRoadLength = 85f;
        /// <summary>Allowed number of corners. They share one angle (15 to 90 degrees). Hand-designed shapes are exempt.</summary>
        public int minTurns = 6;
        public int maxTurns = 12;
        /// <summary>Shortest straight leg between two corners. At least minSectionSeparation, so U-turns stay open.</summary>
        public float minLegLength = 1.95f;
        /// <summary>Shortest leg on maps with 15 or 30 degree turns, whose bends stay wide with shorter legs.</summary>
        public float minShallowLegLength = 0.8f;
        /// <summary>
        /// Minimum centre-line distance between road sections that do not cross. At least roadWidth + 2 * towerRadius,
        /// so a tower fits between parallel sections.
        /// </summary>
        public float minSectionSeparation = 1.95f;
        /// <summary>How often a road may cross itself, and the smallest angle at which it may do so.</summary>
        public int maxCrossings = 3;
        public float minCrossingAngle = 45f;
        /// <summary>The same limit for hand-designed shapes, where three sections may meet in one point (three crossings).</summary>
        public int maxShapeCrossings = 15;
        /// <summary>The sharpest corner of a hand-designed shape, in degrees. The road must never double back on itself (180).</summary>
        public float maxShapeTurn = 150f;
        /// <summary>Minimum fraction of the field where a tower centre can legally be placed.</summary>
        public float minBuildableFraction = 0.20f;
        /// <summary>Minimum number of tower-sized build spots within strike range of the road.</summary>
        public int minUsefulBuildSpots = 28;
        public float portalRadius = 0.5925f;
        public int maxGenerationAttempts = 800;
        /// <summary>
        /// Good maps have at least this much road, and a tower spot with at least this much road within
        /// bestSpotRange. Valid maps that fall short are plain: only this fraction of them is kept.
        /// </summary>
        public float goodRoadLength = 30f;
        public float goodSpotCoverage = 11.5f;
        public float bestSpotRange = 2.7f;
        public float plainMapChance = 0.05f;
    }

    [Serializable]
    public class WaveSettings
    {
        public float baseBudget = 9f;
        public float budgetPerWave = 4.5f;
        /// <summary>Additional budget growth: budgetCurve * (wave-1)^budgetExponent.</summary>
        public float budgetCurve = 0.85f;
        public float budgetExponent = 1.72f;

        /// <summary>Health multiplier growth per wave (linear, dominates the first waves).</summary>
        public float healthGrowthPerWave = 0.1f;
        /// <summary>Additional quadratic health growth, which decides how long an average run lasts.</summary>
        public float healthGrowthQuadratic = 0.03f;
        public float speedGrowthPerWave = 0.006f;
        public float maxSpeedMultiplier = 1.35f;
        /// <summary>Every N waves enemies with armorGrowth gain that much armor.</summary>
        public int armorGrowthInterval = 10;

        public int minGroupSize = 3;
        public int maxGroupSize = 7;
        /// <summary>Group size grows by one every N waves.</summary>
        public int groupSizeGrowthInterval = 6;
        public float minGroupGap = 1.4f;
        public float maxGroupGap = 2.8f;
        /// <summary>Spawn spacing multiplier floor reached at high waves.</summary>
        public float minSpacingMultiplier = 0.65f;

        /// <summary>Kill rewards are divided by (1 + rewardDecayPerWave * (wave-1)) to keep the economy in check.</summary>
        public float rewardDecayPerWave = 0.06f;

        public float intermissionDuration = 15f;
    }

    [Serializable]
    public class EconomySettings
    {
        public int startingLives = 20;
        public int startingCredits = 180;
        public int waveCompletionBase = 25;
        public int waveCompletionPerWave = 3;
        /// <summary>Credits per remaining intermission second when starting a wave early.</summary>
        public float earlyStartCreditsPerSecond = 1.5f;
        public float sellRefundFraction = 0.7f;
    }

    [Serializable]
    public class ScoringSettings
    {
        public int waveCompletionPointsPerWave = 100;
        /// <summary>Points per remaining life awarded at each wave completion.</summary>
        public int livesBonusPerLife = 10;
        public int earlyStartPointsPerSecond = 15;
        public int highScoreTableSize = 10;
    }

    [Serializable]
    public class SimulationSettings
    {
        public float fixedTimeStep = 1f / 60f;
        public int maxStepsPerFrame = 12;
        public float retargetInterval = 0.15f;
        public float spatialCellSize = 1f;
        public float[] gameSpeeds = { 1f, 2f, 3f };
    }
}
