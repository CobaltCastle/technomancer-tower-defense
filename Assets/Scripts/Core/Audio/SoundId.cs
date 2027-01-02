namespace Technomancer.Core
{
    public enum SoundId
    {
        StandardDestroyed = 0,
        ScoutDestroyed = 1,
        TankDestroyed = 2,
        ArmoredDestroyed = 3,
        TowerBuilt = 4,
        TowerUpgraded = 5,
        EnemyEscaped = 6,
        WaveStart = 7,
        GameOver = 8,
        UiClick = 9,
        TowerSold = 10,
        Invalid = 11,
        WaveComplete = 12,
    }

    public static class SoundInfo
    {
        public const int Count = 13;

        /// <summary>The sound an enemy makes when it is destroyed.</summary>
        public static SoundId ForEnemy(EnemyType t)
        {
            switch (t)
            {
                case EnemyType.Scout: return SoundId.ScoutDestroyed;
                case EnemyType.Tank: return SoundId.TankDestroyed;
                case EnemyType.Armored: return SoundId.ArmoredDestroyed;
                default: return SoundId.StandardDestroyed;
            }
        }

        /// <summary>True for sounds played from a recording in Resources/Sounds, named after the id, instead of <see cref="SfxSynth"/>.</summary>
        public static bool IsRecorded(SoundId id) =>
            id == SoundId.ArmoredDestroyed || id == SoundId.TowerUpgraded || id == SoundId.GameOver;

        /// <summary>Minimum seconds between two plays of the same sound (prevents clutter).</summary>
        public static float MinInterval(SoundId id)
        {
            switch (id)
            {
                case SoundId.StandardDestroyed:
                case SoundId.ScoutDestroyed:
                case SoundId.TankDestroyed:
                case SoundId.ArmoredDestroyed: return 0.05f;
                case SoundId.UiClick: return 0.03f;
                default: return 0.04f;
            }
        }

        /// <summary>Maximum simultaneous voices of the same sound.</summary>
        public static int MaxVoices(SoundId id)
        {
            switch (id)
            {
                case SoundId.StandardDestroyed: return 4;
                case SoundId.ScoutDestroyed:
                case SoundId.TankDestroyed:
                case SoundId.ArmoredDestroyed: return 3;
                case SoundId.GameOver:
                case SoundId.WaveStart:
                case SoundId.WaveComplete: return 1;
                default: return 2;
            }
        }

        public static float Volume(SoundId id)
        {
            switch (id)
            {
                case SoundId.StandardDestroyed:
                case SoundId.ScoutDestroyed:
                case SoundId.TankDestroyed:
                case SoundId.ArmoredDestroyed: return 0.5f;
                case SoundId.UiClick: return 0.45f;
                default: return 0.75f;
            }
        }
    }
}
