using System;

namespace Technomancer.Core
{
    /// <summary>Engine-independent RGBA colour (0..1).</summary>
    [Serializable]
    public struct Rgba
    {
        public float r, g, b, a;

        public Rgba(float r, float g, float b, float a = 1f)
        {
            this.r = r; this.g = g; this.b = b; this.a = a;
        }

        public static Rgba Hex(uint rgb, float a = 1f) =>
            new Rgba(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, a);

        public Rgba WithAlpha(float alpha) => new Rgba(r, g, b, alpha);

        public static Rgba Lerp(Rgba x, Rgba y, float t) =>
            new Rgba(x.r + (y.r - x.r) * t, x.g + (y.g - x.g) * t, x.b + (y.b - x.b) * t, x.a + (y.a - x.a) * t);
    }

    /// <summary>
    /// The single source of truth for game colours. Used by gameplay visuals, icons, menus and effects
    /// so every element of a type keeps the same colour everywhere.
    /// </summary>
    public static class Palette
    {
        // Backgrounds
        public static readonly Rgba NearBlackNavy = Rgba.Hex(0x070A1A);
        public static readonly Rgba DarkPurple = Rgba.Hex(0x170C2E);
        public static readonly Rgba VeryDarkBlue = Rgba.Hex(0x050C24);

        // Towers
        public static readonly Rgba Railgun = Rgba.Hex(0xFFAE1A);      // yellow-orange
        public static readonly Rgba Autocannon = Rgba.Hex(0xB4FF2A);   // lime
        public static readonly Rgba Burst = Rgba.Hex(0x4D5BFF);        // cobalt
        public static readonly Rgba Thumper = Rgba.Hex(0x00AA8C);      // teal
        public static readonly Rgba Laser = Rgba.Hex(0x2E9BFF);        // electric blue
        public static readonly Rgba Sniper = Rgba.Hex(0xB45CFF);       // violet

        // Attacks
        public static readonly Rgba AutocannonAmmo = Rgba.Hex(0x1FFF4A); // green
        public static readonly Rgba Burn = Rgba.Hex(0xFF6A14);           // orange
        public static readonly Rgba Slowed = Rgba.Hex(0x2F6BFF);         // blue
        public static readonly Rgba Earthquake = Rgba.Hex(0x96561F);     // brown
        /// <summary>Darker than <see cref="Earthquake"/>, because a pulse's glow adds light to what is behind it.</summary>
        public static readonly Rgba EarthquakePulse = Rgba.Hex(0x7A4208);
        public static readonly Rgba Lightning = Rgba.Hex(0x2E78FF);      // blue
        public static readonly Rgba LaserDark = Rgba.Hex(0x0A38FF);      // dark blue
        public static readonly Rgba LaserLight = Rgba.Hex(0x3FA9FF);     // light blue

        // Enemies
        public static readonly Rgba Standard = Rgba.Hex(0xFFE53B);     // yellow
        public static readonly Rgba Scout = Rgba.Hex(0xFF2BD6);        // magenta
        public static readonly Rgba Tank = Rgba.Hex(0xFF1F4B);         // crimson
        public static readonly Rgba Armored = Rgba.Hex(0xFF8A1F);      // orange

        // Explosions
        public static readonly Rgba EnemySparks = Rgba.Hex(0x1FE0FF);  // bright cyan blue
        public static readonly Rgba CoreSparks = Rgba.Hex(0xFF2A2A);   // red

        // Interface
        public static readonly Rgba Lives = Rgba.Hex(0xFF7A85);        // light red
        public static readonly Rgba Credits = Rgba.Hex(0xFFC93C);      // gold
        public static readonly Rgba Wave = Rgba.Hex(0x00F6FF);         // cyan
        public static readonly Rgba White = Rgba.Hex(0xF4F7FF);        // bright white
        public static readonly Rgba Dim = Rgba.Hex(0x8A93B8);
        public static readonly Rgba Valid = Rgba.Hex(0xF4F7FF);
        public static readonly Rgba Invalid = Rgba.Hex(0xFF4A5E);
        public static readonly Rgba Road = Rgba.Hex(0x7A5CFF);
        public static readonly Rgba RoadFill = Rgba.Hex(0x1A0F38);

        public static Rgba ForTower(TowerType t)
        {
            switch (t)
            {
                case TowerType.Railgun: return Railgun;
                case TowerType.Autocannon: return Autocannon;
                case TowerType.Burst: return Burst;
                case TowerType.Thumper: return Thumper;
                case TowerType.Laser: return Laser;
                default: return Sniper;
            }
        }

        /// <summary>Colour of a tower's shots, muzzle flashes and impacts.</summary>
        public static Rgba ForShot(TowerType t) => t == TowerType.Autocannon ? AutocannonAmmo : ForTower(t);

        /// <summary>Colour of a Thumper's pulse. The tower itself stays teal.</summary>
        public static Rgba ForPulse(Specialization s) => s == Specialization.PathA ? EarthquakePulse : Thumper;

        /// <summary>
        /// Colour of an enemy right now: brown in an Earthquake, blue when slowed by a Thumper without a specialization,
        /// otherwise the colour of its type. A Tesla Tower's lightning is drawn on top instead.
        /// </summary>
        public static Rgba ForEnemy(Enemy e)
        {
            bool slowed = false;
            for (int i = 0; i < e.SlowCount; i++)
            {
                var path = e.SlowSource(i)?.Specialization ?? Specialization.None;
                if (path == Specialization.PathA) return Earthquake;
                if (path == Specialization.None) slowed = true;
            }
            return slowed ? Slowed : ForEnemy(e.Type);
        }

        public static Rgba ForEnemy(EnemyType t)
        {
            switch (t)
            {
                case EnemyType.Standard: return Standard;
                case EnemyType.Scout: return Scout;
                case EnemyType.Tank: return Tank;
                default: return Armored;
            }
        }
    }
}
