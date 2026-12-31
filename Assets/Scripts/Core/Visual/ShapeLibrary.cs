using System;
using System.Collections.Generic;

namespace Technomancer.Core
{
    /// <summary>A polyline in local shape space.</summary>
    public sealed class ShapeStroke
    {
        public readonly List<Vec2> points = new List<Vec2>();
        public bool closed;
        /// <summary>Relative line width multiplier.</summary>
        public float width = 1f;
        /// <summary>Blend toward white for highlight strokes (0..1).</summary>
        public float whiteness;
        /// <summary>Opacity of the filled interior (0 = outline only).</summary>
        public float fill;
    }

    /// <summary>A filled disc (glowing core).</summary>
    public struct ShapeDisc
    {
        public Vec2 center;
        public float radius;
        public float alpha;
    }

    /// <summary>A star of a constellation: a bright core with four fading rays.</summary>
    public struct ShapeStar
    {
        public Vec2 center;
        public float radius;
    }

    /// <summary>Vector artwork described as strokes, glowing discs and stars.</summary>
    public sealed class ShapeDef
    {
        public readonly List<ShapeStroke> strokes = new List<ShapeStroke>();
        public readonly List<ShapeDisc> discs = new List<ShapeDisc>();
        public readonly List<ShapeStar> stars = new List<ShapeStar>();

        public ShapeDef Polygon(int sides, float radius, float rotationDeg = 0f, float width = 1f, float whiteness = 0f, Vec2 offset = default(Vec2))
        {
            var s = new ShapeStroke { closed = true, width = width, whiteness = whiteness };
            for (int i = 0; i < sides; i++)
                s.points.Add(offset + Vec2.FromAngleDegrees(rotationDeg + 360f * i / sides) * radius);
            strokes.Add(s);
            return this;
        }

        public ShapeDef Circle(float radius, float width = 1f, float whiteness = 0f, int segments = 40, Vec2 offset = default(Vec2))
            => Polygon(segments, radius, 0f, width, whiteness, offset);

        public ShapeDef Line(Vec2 a, Vec2 b, float width = 1f, float whiteness = 0f)
        {
            var s = new ShapeStroke { closed = false, width = width, whiteness = whiteness };
            s.points.Add(a);
            s.points.Add(b);
            strokes.Add(s);
            return this;
        }

        public ShapeDef Path(bool closed, float width, float whiteness, params Vec2[] pts)
        {
            var s = new ShapeStroke { closed = closed, width = width, whiteness = whiteness };
            s.points.AddRange(pts);
            strokes.Add(s);
            return this;
        }

        public ShapeDef Disc(float radius, float alpha = 0.9f, Vec2 center = default(Vec2))
        {
            discs.Add(new ShapeDisc { center = center, radius = radius, alpha = alpha });
            return this;
        }

        /// <summary>A star of a constellation.</summary>
        public ShapeDef Star(Vec2 center, float radius = 0.09f)
        {
            stars.Add(new ShapeStar { center = center, radius = radius });
            return this;
        }

        /// <summary>Fills the last stroke. The outline must be visible in full from the average of its points.</summary>
        public ShapeDef Filled(float alpha)
        {
            strokes[strokes.Count - 1].fill = alpha;
            return this;
        }

        /// <summary>Ring of small tick marks / glyph dashes (summoning circle detail).</summary>
        public ShapeDef Ticks(int count, float inner, float outer, float width = 0.7f, float rotationDeg = 0f)
        {
            for (int i = 0; i < count; i++)
            {
                Vec2 d = Vec2.FromAngleDegrees(rotationDeg + 360f * i / count);
                Line(d * inner, d * outer, width);
            }
            return this;
        }
    }

    public enum ShapeId
    {
        // Enemies
        EnemyStandard, EnemyScout, EnemyTank, EnemyArmored,
        // Tower bases and heads
        TowerBase, TowerGlyphRing,
        HeadRailgun1, HeadRailgun2, HeadRailgun3,
        HeadAutocannon1, HeadAutocannon2, HeadAutocannon3,
        HeadBurst1, HeadBurst2, HeadBurst3,
        HeadThumper1, HeadThumper2, HeadThumper3,
        HeadLaser1, HeadLaser2, HeadLaser3,
        HeadSniper1, HeadSniper2, HeadSniper3,
        // Specialisation emblems (orbiting markers)
        EmblemPathA, EmblemPathB,
        // Projectiles
        ProjRailgun, ProjAutocannon, ProjBurst, ProjSniper,
        // World
        PortalEntrance, PortalExit, Chevron, Ring, RingThin, Disc, Hexagram, Square,
        // Icons
        IconLives, IconCredits, IconWave, IconPause, IconPlay, IconSpeed, IconClose, IconCheck, IconSell, IconTarget,
    }

    /// <summary>
    /// All vector artwork of the game, defined procedurally (unit-ish scale, +X = forward).
    /// The Unity layer converts these into neon meshes.
    /// </summary>
    public static class ShapeLibrary
    {
        private static readonly Dictionary<ShapeId, ShapeDef> Cache = new Dictionary<ShapeId, ShapeDef>();

        public static ShapeDef Get(ShapeId id)
        {
            if (!Cache.TryGetValue(id, out var def))
            {
                def = Build(id);
                Cache[id] = def;
            }
            return def;
        }

        public static ShapeId ForEnemy(EnemyType t)
        {
            switch (t)
            {
                case EnemyType.Standard: return ShapeId.EnemyStandard;
                case EnemyType.Scout: return ShapeId.EnemyScout;
                case EnemyType.Tank: return ShapeId.EnemyTank;
                default: return ShapeId.EnemyArmored;
            }
        }

        /// <summary>The constellation of a tower at a level (1 to 3).</summary>
        public static ShapeId HeadFor(TowerType t, int level = 1)
        {
            int step = Math.Max(1, Math.Min(3, level)) - 1;
            return FirstHead(t) + step;
        }

        private static ShapeId FirstHead(TowerType t)
        {
            switch (t)
            {
                case TowerType.Railgun: return ShapeId.HeadRailgun1;
                case TowerType.Autocannon: return ShapeId.HeadAutocannon1;
                case TowerType.Burst: return ShapeId.HeadBurst1;
                case TowerType.Thumper: return ShapeId.HeadThumper1;
                case TowerType.Laser: return ShapeId.HeadLaser1;
                default: return ShapeId.HeadSniper1;
            }
        }

        public static ShapeId ProjectileFor(TowerType t)
        {
            switch (t)
            {
                case TowerType.Railgun: return ShapeId.ProjRailgun;
                case TowerType.Burst: return ShapeId.ProjBurst;
                case TowerType.Sniper: return ShapeId.ProjSniper;
                default: return ShapeId.ProjAutocannon;
            }
        }

        private static Vec2 V(float x, float y) => new Vec2(x, y);

        private static ShapeDef Build(ShapeId id)
        {
            var d = new ShapeDef();
            switch (id)
            {
                // ---------------------------------------------------------- Enemies (radius ~1)
                case ShapeId.EnemyStandard: // square drone with inner square
                    d.Polygon(4, 1f, 45f, 1.2f);
                    d.Polygon(4, 0.5f, 0f, 0.8f, 0.3f);
                    d.Disc(0.28f, 0.8f);
                    break;
                case ShapeId.EnemyScout: // forward-pointing dart
                    d.Path(true, 1.2f, 0f, V(1.1f, 0f), V(-0.8f, 0.75f), V(-0.35f, 0f), V(-0.8f, -0.75f));
                    d.Line(V(-0.2f, 0f), V(0.55f, 0f), 0.8f, 0.4f);
                    d.Disc(0.18f, 0.8f, V(0.2f, 0f));
                    break;
                case ShapeId.EnemyTank: // heavy double hexagon
                    d.Polygon(6, 1f, 0f, 1.5f);
                    d.Polygon(6, 0.7f, 30f, 1f);
                    d.Polygon(6, 0.35f, 0f, 0.8f, 0.3f);
                    d.Disc(0.25f, 0.85f);
                    break;
                case ShapeId.EnemyArmored: // octagon shell with armour plates
                    d.Polygon(8, 1f, 22.5f, 1.4f);
                    d.Polygon(8, 0.8f, 22.5f, 0.8f);
                    for (int i = 0; i < 4; i++)
                    {
                        Vec2 dir = Vec2.FromAngleDegrees(45f + i * 90f);
                        Vec2 side = dir.Perp;
                        d.Line(dir * 0.45f + side * 0.22f, dir * 0.45f - side * 0.22f, 1.1f, 0.2f);
                    }
                    d.Disc(0.2f, 0.85f);
                    break;

                // ---------------------------------------------------------- Towers (radius ~1 = tower radius)
                case ShapeId.TowerBase:
                    d.Circle(1f, 1.1f);
                    d.Circle(0.82f, 0.5f);
                    d.Ticks(12, 0.84f, 0.95f, 0.5f);
                    break;
                case ShapeId.TowerGlyphRing: // rotating summoning glyph
                    d.Polygon(3, 0.72f, 90f, 0.55f);
                    d.Polygon(3, 0.72f, 270f, 0.55f);
                    d.Circle(0.62f, 0.4f, 0f, 32);
                    break;
                case ShapeId.HeadRailgun1: Railgun(d, 1); break;
                case ShapeId.HeadRailgun2: Railgun(d, 2); break;
                case ShapeId.HeadRailgun3: Railgun(d, 3); break;
                case ShapeId.HeadAutocannon1: Autocannon(d, 1); break;
                case ShapeId.HeadAutocannon2: Autocannon(d, 2); break;
                case ShapeId.HeadAutocannon3: Autocannon(d, 3); break;
                case ShapeId.HeadBurst1: Burst(d, 1); break;
                case ShapeId.HeadBurst2: Burst(d, 2); break;
                case ShapeId.HeadBurst3: Burst(d, 3); break;
                case ShapeId.HeadThumper1: Thumper(d, 1); break;
                case ShapeId.HeadThumper2: Thumper(d, 2); break;
                case ShapeId.HeadThumper3: Thumper(d, 3); break;
                case ShapeId.HeadLaser1: Laser(d, 1); break;
                case ShapeId.HeadLaser2: Laser(d, 2); break;
                case ShapeId.HeadLaser3: Laser(d, 3); break;
                case ShapeId.HeadSniper1: Sniper(d, 1); break;
                case ShapeId.HeadSniper2: Sniper(d, 2); break;
                case ShapeId.HeadSniper3: Sniper(d, 3); break;
                case ShapeId.EmblemPathA: // orbiting triangles
                    for (int i = 0; i < 3; i++)
                        d.Polygon(3, 0.2f, i * 120f, 0.8f, 0.4f, Vec2.FromAngleDegrees(i * 120f) * 1.22f);
                    break;
                case ShapeId.EmblemPathB: // orbiting diamonds
                    for (int i = 0; i < 4; i++)
                        d.Polygon(4, 0.16f, i * 90f, 0.8f, 0.4f, Vec2.FromAngleDegrees(i * 90f + 45f) * 1.22f);
                    break;

                // ---------------------------------------------------------- Projectiles (length ~1)
                case ShapeId.ProjRailgun: // arrowhead with a notched back
                    d.Path(true, 0.8f, 0.4f, V(0.6f, 0f), V(-0.45f, 0.42f), V(-0.2f, 0f), V(-0.45f, -0.42f)).Filled(0.75f);
                    break;
                case ShapeId.ProjAutocannon: // sphere
                    d.Circle(0.3f, 0.6f, 0f, 16);
                    d.Disc(0.3f, 1f);
                    break;
                case ShapeId.ProjBurst: // missile: pointed body, two swept fins, exhaust
                    d.Path(true, 0.8f, 0.3f, V(0.55f, 0f), V(0.3f, 0.14f), V(-0.35f, 0.14f), V(-0.35f, -0.14f), V(0.3f, -0.14f)).Filled(0.7f);
                    d.Path(false, 0.7f, 0.1f, V(-0.05f, 0.14f), V(-0.45f, 0.32f), V(-0.35f, 0.14f));
                    d.Path(false, 0.7f, 0.1f, V(-0.05f, -0.14f), V(-0.45f, -0.32f), V(-0.35f, -0.14f));
                    d.Disc(0.1f, 0.9f, V(-0.5f, 0f));
                    break;
                case ShapeId.ProjSniper: // tear drop: round front, tail trailing behind
                    Teardrop(d);
                    break;

                // ---------------------------------------------------------- World
                case ShapeId.PortalEntrance:
                    d.Circle(1f, 1f);
                    d.Circle(0.72f, 0.6f);
                    d.Polygon(4, 0.72f, 0f, 0.6f);
                    d.Polygon(4, 0.72f, 45f, 0.6f);
                    d.Ticks(16, 1.05f, 1.2f, 0.5f);
                    break;
                case ShapeId.PortalExit:
                    d.Circle(1f, 1.2f);
                    d.Polygon(6, 0.85f, 0f, 0.7f);
                    d.Polygon(3, 0.85f, 90f, 0.8f);
                    d.Polygon(3, 0.85f, 270f, 0.8f);
                    d.Disc(0.35f, 0.9f);
                    break;
                case ShapeId.Chevron:
                    d.Path(false, 1f, 0f, V(-0.5f, 0.6f), V(0.3f, 0f), V(-0.5f, -0.6f));
                    break;
                case ShapeId.Ring:
                    d.Circle(1f, 1f, 0f, 64);
                    break;
                case ShapeId.RingThin:
                    d.Circle(1f, 0.5f, 0f, 64);
                    break;
                case ShapeId.Disc:
                    d.Disc(1f, 1f);
                    break;
                case ShapeId.Hexagram:
                    d.Polygon(3, 1f, 90f, 1f);
                    d.Polygon(3, 1f, 270f, 1f);
                    d.Circle(1f, 0.8f, 0f, 64);
                    d.Circle(0.5f, 0.6f, 0f, 48);
                    break;
                case ShapeId.Square:
                    d.Polygon(4, 1f, 45f, 1f);
                    break;

                // ---------------------------------------------------------- Icons (radius ~1)
                case ShapeId.IconLives: // heart
                    d.Path(true, 1.2f, 0f, Heart(1f, 10));
                    d.Disc(0.24f, 0.9f, V(0f, -0.12f));
                    break;
                case ShapeId.IconCredits: // hex coin
                    d.Polygon(6, 0.95f, 30f, 1.2f);
                    d.Polygon(6, 0.5f, 30f, 0.9f, 0.3f);
                    break;
                case ShapeId.IconWave: // stacked chevrons
                    d.Path(false, 1.2f, 0f, V(-0.8f, 0.55f), V(0f, -0.15f), V(0.8f, 0.55f));
                    d.Path(false, 1.2f, 0f, V(-0.8f, 0.05f), V(0f, -0.65f), V(0.8f, 0.05f));
                    break;
                case ShapeId.IconPause:
                    d.Line(V(-0.35f, -0.7f), V(-0.35f, 0.7f), 1.6f);
                    d.Line(V(0.35f, -0.7f), V(0.35f, 0.7f), 1.6f);
                    break;
                case ShapeId.IconPlay:
                    d.Path(true, 1.4f, 0f, V(-0.5f, 0.75f), V(0.75f, 0f), V(-0.5f, -0.75f));
                    break;
                case ShapeId.IconSpeed:
                    d.Path(false, 1.3f, 0f, V(-0.9f, 0.6f), V(-0.2f, 0f), V(-0.9f, -0.6f));
                    d.Path(false, 1.3f, 0f, V(-0.1f, 0.6f), V(0.6f, 0f), V(-0.1f, -0.6f));
                    break;
                case ShapeId.IconClose:
                    d.Line(V(-0.65f, -0.65f), V(0.65f, 0.65f), 1.4f);
                    d.Line(V(-0.65f, 0.65f), V(0.65f, -0.65f), 1.4f);
                    break;
                case ShapeId.IconCheck:
                    d.Path(false, 1.5f, 0f, V(-0.75f, 0f), V(-0.2f, -0.6f), V(0.8f, 0.6f));
                    break;
                case ShapeId.IconSell:
                    d.Polygon(6, 0.9f, 30f, 1f);
                    d.Line(V(-0.45f, 0f), V(0.45f, 0f), 1.4f);
                    break;
                case ShapeId.IconTarget:
                    d.Circle(0.75f, 1f, 0f, 32);
                    d.Line(V(-1f, 0f), V(-0.4f, 0f), 1f);
                    d.Line(V(1f, 0f), V(0.4f, 0f), 1f);
                    d.Line(V(0f, -1f), V(0f, -0.4f), 1f);
                    d.Line(V(0f, 1f), V(0f, 0.4f), 1f);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(id));
            }
            return d;
        }

        /// <summary>Heart outline with the point at the bottom. The two corners stay sharp because no curve point is close to them.</summary>
        private static Vec2[] Heart(float radius, int pointsPerSide)
        {
            const float from = 0.85f, to = 2.25f;
            var pts = new Vec2[2 * pointsPerSide + 2];
            pts[0] = V(0f, 0.5f * radius);
            pts[pointsPerSide + 1] = V(0f, -0.95f * radius);
            for (int i = 0; i < pointsPerSide; i++)
            {
                double a = from + (to - from) * i / (pointsPerSide - 1), s = Math.Sin(a);
                double y = 13.0 * Math.Cos(a) - 5.0 * Math.Cos(2 * a) - 2.0 * Math.Cos(3 * a) - Math.Cos(4 * a);
                float px = (float)(s * s * s) * radius, py = (float)((y + 2.5) / 16.0) * radius;
                pts[1 + i] = V(px, py);
                pts[pts.Length - 1 - i] = V(-px, py);
            }
            return pts;
        }

        private static void Teardrop(ShapeDef d)
        {
            const float radius = 0.3f, tail = 0.95f;
            // The straight sides leave the tail and touch the round front at a tangent.
            float open = (float)(Math.Acos(radius / tail) * 180.0 / Math.PI);
            const int segments = 16;
            var pts = new Vec2[segments + 2];
            pts[0] = V(-tail, 0f);
            for (int i = 0; i <= segments; i++)
                pts[i + 1] = Vec2.FromAngleDegrees(180f + open + (360f - 2f * open) * i / segments) * radius;
            d.Path(true, 0.7f, 0.4f, pts).Filled(0.75f);
        }

        // ------------------------------------------------------------------ Tower constellations
        // Each tower head is a constellation: stars joined by thin links. Every level adds stars.

        private const float LinkWidth = 0.6f;
        /// <summary>Distance between Autocannon barrels, relative to the tower radius.</summary>
        public const float AutocannonBarrelSpacing = 0.42f;

        /// <summary>Autocannon: one barrel per level, fanned out from a single breech star.</summary>
        private static void Autocannon(ShapeDef d, int level)
        {
            Vec2 breech = V(-0.45f, 0f);
            for (int i = 0; i < level; i++)
            {
                float y = (i - (level - 1) * 0.5f) * AutocannonBarrelSpacing;
                bool middle = level == 3 && i == 1;
                Vec2 back = V(-0.02f, y), muzzle = V(middle ? 1f : 0.85f, y);
                d.Path(false, LinkWidth, 0f, breech, back);
                d.Line(back, muzzle, 1.5f, 0.1f);
                d.Star(back).Star(muzzle);
            }
            d.Star(breech, 0.12f);
        }

        /// <summary>Burst: a cut gem that grows side facets, then a crown.</summary>
        private static void Burst(ShapeDef d, int level)
        {
            Vec2 tail = V(-0.45f, 0f);
            d.Path(true, LinkWidth, 0f, tail, V(0.2f, 0.36f), V(0.75f, 0.24f), V(0.75f, -0.24f), V(0.2f, -0.36f));
            d.Line(V(0.2f, 0.36f), V(0.2f, -0.36f), LinkWidth);
            d.Star(tail);
            for (int side = -1; side <= 1; side += 2)
            {
                Vec2 shoulder = V(0.2f, side * 0.36f), front = V(0.75f, side * 0.24f);
                Vec2 wing = V(-0.12f, side * 0.68f), crown = V(0.6f, side * 0.68f);
                d.Star(shoulder).Star(front);
                if (level >= 2)
                {
                    d.Path(false, LinkWidth, 0f, tail, wing, shoulder);
                    d.Star(wing);
                }
                if (level >= 3)
                {
                    d.Path(false, LinkWidth, 0f, wing, crown, front);
                    d.Star(crown);
                }
            }
            if (level >= 3) d.Star(V(0.2f, 0f), 0.12f);
        }

        /// <summary>Thumper: a hub inside rings of stars that spread outward like a shockwave.</summary>
        private static void Thumper(ShapeDef d, int level)
        {
            const int n = 5;
            d.Star(default(Vec2), 0.14f);
            d.Polygon(n, 0.36f, 0f, LinkWidth);
            for (int i = 0; i < n; i++)
            {
                Vec2 inner = Vec2.FromAngleDegrees(i * 72f) * 0.36f, next = Vec2.FromAngleDegrees(i * 72f + 72f) * 0.36f;
                Vec2 point = Vec2.FromAngleDegrees(i * 72f + 36f) * 0.74f;
                Vec2 outer = Vec2.FromAngleDegrees(i * 72f) * 0.94f, outerNext = Vec2.FromAngleDegrees(i * 72f + 72f) * 0.94f;
                d.Star(inner);
                if (level >= 2)
                {
                    d.Path(false, LinkWidth, 0f, inner, point, next);
                    d.Star(point);
                }
                if (level >= 3)
                {
                    d.Path(false, LinkWidth, 0f, outer, point, outerNext);
                    d.Star(outer);
                }
            }
        }

        /// <summary>Railgun: a diamond core with two wide rails; each level adds a coil between them.</summary>
        private static void Railgun(ShapeDef d, int level)
        {
            const float y = 0.36f;
            float tip = 0.8f + 0.1f * level;
            d.Path(true, LinkWidth, 0f, V(-0.5f, 0f), V(-0.12f, y), V(0.2f, 0f), V(-0.12f, -y));
            d.Star(V(-0.5f, 0f)).Star(V(0.2f, 0f));
            for (int side = -1; side <= 1; side += 2)
            {
                d.Line(V(-0.12f, side * y), V(tip, side * y), 0.9f, 0.1f);
                d.Star(V(-0.12f, side * y)).Star(V(tip, side * y));
            }
            for (int i = 0; i < level - 1; i++)
            {
                float x = 0.3f + i * 0.4f;
                Vec2 coil = V(x + 0.22f, 0f);
                d.Path(false, LinkWidth, 0f, V(x, y), coil, V(x, -y));
                d.Star(V(x, y)).Star(coil).Star(V(x, -y));
            }
        }

        /// <summary>Laser: a mirror arc of stars whose rays all converge on one focus star.</summary>
        private static void Laser(ShapeDef d, int level)
        {
            Vec2 focus = V(0.95f, 0f);
            int count = 1 + 2 * level;
            float spread = level == 1 ? 55f : (level == 2 ? 80f : 105f);
            var arc = new Vec2[count];
            for (int i = 0; i < count; i++)
            {
                arc[i] = Vec2.FromAngleDegrees(180f + spread * (2f * i / (count - 1) - 1f)) * 0.62f;
                d.Line(arc[i], focus, LinkWidth * 0.7f);
                d.Star(arc[i]);
            }
            d.Path(false, LinkWidth, 0f, arc);
            d.Star(focus, 0.14f);
        }

        /// <summary>Sniper: a long barrel crossed by a sight; adds a stock, then a full scope and front sight.</summary>
        private static void Sniper(ShapeDef d, int level)
        {
            Vec2 stock = V(-0.4f, 0f), muzzle = V(1.25f, 0f);
            d.Line(stock, muzzle, 0.9f, 0.1f);
            d.Line(V(0f, 0.4f), V(0f, -0.4f), LinkWidth);
            d.Star(stock).Star(V(0f, 0f)).Star(V(0f, 0.4f)).Star(V(0f, -0.4f)).Star(muzzle, 0.12f);
            for (int side = -1; side <= 1; side += 2)
            {
                if (level >= 2)
                {
                    d.Line(stock, V(-0.72f, side * 0.3f), LinkWidth);
                    d.Star(V(-0.72f, side * 0.3f));
                }
                if (level >= 3)
                {
                    d.Path(false, LinkWidth, 0f, stock, V(0f, side * 0.4f), V(0.4f, 0f));
                    d.Line(V(0.8f, 0f), V(0.62f, side * 0.3f), LinkWidth);
                    d.Star(V(0.62f, side * 0.3f));
                }
            }
            if (level >= 3) d.Star(V(0.4f, 0f)).Star(V(0.8f, 0f));
        }
    }
}
