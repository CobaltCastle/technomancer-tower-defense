using System.Collections.Generic;

namespace Technomancer.Core
{
    /// <summary>
    /// The summoning circle of the main menu, as four layers of radius ~1 that share a centre and turn at their own speeds:
    /// a band of runes, a band of hiragana, a hexagram with sigils on its points and a geometric core.
    /// </summary>
    public static class SummoningCircle
    {
        /// <summary>The 24 runes of the Elder Futhark in order, on a 100 x 100 grid with y down. '/' separates strokes, 'o' closes one.</summary>
        private static readonly string[] Runes =
        {
            "30,0 30,100/30,40 74,8/30,66 74,34",              // fehu
            "25,100 25,0 75,35 75,100",                        // uruz
            "30,0 30,100/30,24 74,50 30,76",                   // thurisaz
            "30,0 30,100/30,2 74,30/30,32 74,60",              // ansuz
            "28,0 28,100/28,0 74,25 28,50 74,100",             // raido
            "70,10 28,50 70,90",                               // kaunan
            "20,5 80,95/80,5 20,95",                           // gebo
            "30,0 30,100/30,0 74,25 30,50",                    // wunjo
            "22,0 22,100/78,0 78,100/22,35 78,65",             // hagalaz
            "50,0 50,100/24,35 76,65",                         // naudiz
            "50,0 50,100",                                     // isaz
            "48,8 24,34 48,60/52,40 76,66 52,92",              // jera
            "50,0 50,100/50,0 76,26/50,100 24,74",             // eihwaz
            "25,0 25,100/25,0 52,28 78,5/25,100 52,72 78,95",  // perthro
            "50,0 50,100/18,6 50,46 82,6",                     // algiz
            "70,0 30,35 70,62 30,100",                         // sowilo
            "50,0 50,100/18,32 50,0 82,32",                    // tiwaz
            "28,0 28,100/28,0 74,25 28,50 74,75 28,100",       // berkanan
            "22,100 22,0 50,30 78,0 78,100",                   // ehwaz
            "22,100 22,0 78,45/78,100 78,0 22,45",             // mannaz
            "35,0 35,100/35,0 74,34",                          // laguz
            "o50,12 80,50 50,88 20,50",                        // ingwaz
            "20,100 20,0/80,0 80,100/20,0 80,100/80,0 20,100",                       // dagaz
            "22,100 74,42 50,8 26,42 78,100",                  // othala
        };

        /// <summary>Hiragana on the same grid. Strokes are smooth curves through their points; '/' starts a new stroke.</summary>
        private static readonly Dictionary<char, string> Kana = new Dictionary<char, string>
        {
            { 'て', "12,24 50,20 88,14/88,14 60,30 44,50 44,70 56,84 76,88" },
            { 'つ', "8,38 40,26 68,24 88,40 84,64 62,80 36,84" },
            { 'の', "54,22 47,50 33,76 18,76 10,56 20,33 46,18 72,22 88,42 84,68 60,87" },
            { 'ま', "18,24 82,22/22,44 78,42/52,8 52,40 53,68 42,86 26,86 20,76 32,67 54,71 82,88" },
            { 'も', "46,8 40,40 38,68 50,88 70,88 84,72 80,54/18,32 68,34/16,56 66,56" },
            { 'り', "28,12 24,36 28,56 36,46/68,10 74,36 68,66 44,92" },
            { 'を', "18,22 80,20/48,6 36,32 14,58/14,58 36,42 50,44 54,68/86,38 50,56 36,74 48,88 82,90" },
            { 'こ', "24,20 50,23 76,20 66,33/20,64 30,82 54,88 84,82" },
            { 'に', "20,12 14,44 20,86 28,68/46,28 66,30 84,26/44,64 54,80 88,78" },
            { 'ひ', "10,24 36,20/36,20 18,44 18,70 36,88 58,78 70,48 70,18/70,18 76,40 92,56" },
            { 'か', "10,36 44,29 62,36 58,64 46,88 34,78/38,8 28,50 10,86/76,22 88,36 94,54" },
            { 'よ', "53,30 82,26/52,8 52,40 53,68 42,86 26,86 20,76 32,67 54,71 82,88" },
            { 'ど', "30,10 34,30 42,48/76,28 46,46 24,66 30,84 54,90 82,86/76,4 84,16/90,0 98,12" },
            { 'え', "42,4 60,12/24,36 72,32/72,32 46,60 14,90/14,90 40,64 52,66 56,84 70,90 90,86" },
        };

        /// <summary>"Protection of iron, come here. Light, gather." A space becomes a small diamond.</summary>
        private const string Incantation = "てつのまもりをここに ひかりよつどえ ";

        /// <summary>Outer band: runes between ruled circles, with a fine scale around the edge.</summary>
        public static void RuneBand(ShapeDef d)
        {
            d.Circle(1f, 1.3f, 0f, 120);
            d.Circle(0.965f, 0.5f, 0f, 120);
            d.Circle(0.815f, 0.9f, 0f, 120);
            for (int i = 0; i < 120; i++)
                if (i % 5 != 0) d.Ticks(1, 0.965f, 0.982f, 0.5f, i * 3f);
            d.Ticks(24, 0.965f, 1f, 0.8f);
            for (int i = 0; i < Runes.Length; i++)
            {
                float angle = 90f - (i + 0.5f) * 360f / Runes.Length;
                Glyph(d, Runes[i], angle, 0.89f, 0.095f, 1.1f, false);
                d.Disc(0.007f, 0.9f, At(angle + 180f / Runes.Length, 0.89f));
            }
        }

        /// <summary>A double hexagram whose points carry small circles, each with its own sigil.</summary>
        public static void StarBand(ShapeDef d)
        {
            const float node = 0.085f, reach = 0.49f;
            d.Circle(0.58f, 0.8f, 0f, 96);
            // The hexagram's lines stop at the small circles, so that the sigils stay clear.
            for (int i = 0; i < 6; i++)
            {
                Vec2 a = At(90f + i * 60f, reach), b = At(210f + i * 60f, reach);
                Vec2 dir = (b - a).Normalized;
                d.Line(a + dir * node, b - dir * node, 1.1f);
                Vec2 inset = dir.Perp * 0.024f; // towards the centre
                d.Line(a + dir * (node + 0.012f) + inset, b - dir * (node + 0.012f) + inset, 0.5f);

                Vec2 c = At(90f + i * 60f, reach);
                d.Circle(node, 1f, 0f, 32, c);
                d.Circle(node * 0.8f, 0.4f, 0f, 32, c);
                Sigil(d, i, c, node * 0.56f, 90f + i * 60f);

                // Between the points: an arc of dots, with a diamond in the middle.
                float gap = 120f + i * 60f;
                d.Polygon(4, 0.035f, gap, 0.7f, 0.2f, At(gap, 0.5f));
                d.Disc(0.01f, 0.9f, At(gap, 0.5f));
                for (int k = 1; k <= 3; k++)
                {
                    d.Disc(0.008f, 0.8f, At(gap - 3f - k * 4.5f, 0.5f));
                    d.Disc(0.008f, 0.8f, At(gap + 3f + k * 4.5f, 0.5f));
                }
            }
        }

        /// <summary>Second band: a hiragana incantation between two circles.</summary>
        public static void KanaBand(ShapeDef d)
        {
            d.Circle(0.79f, 0.5f, 0f, 120);
            d.Circle(0.61f, 1f, 0f, 96);
            for (int i = 0; i < Incantation.Length; i++)
            {
                float angle = 90f - i * 360f / Incantation.Length;
                if (Kana.TryGetValue(Incantation[i], out string strokes)) Glyph(d, strokes, angle, 0.7f, 0.125f, 1.3f, true);
                else d.Polygon(4, 0.04f, angle, 0.8f, 0.3f, At(angle, 0.7f));
            }
        }

        /// <summary>Core: a twelve-pointed star over the overlapping circles of a seed of life.</summary>
        public static void Core(ShapeDef d)
        {
            d.Circle(0.36f, 0.6f, 0f, 72);
            d.Ticks(36, 0.36f, 0.376f, 0.5f);
            for (int i = 0; i < 4; i++) d.Polygon(3, 0.36f, i * 30f, 0.5f);
            for (int i = 0; i < 6; i++) d.Circle(0.1f, 0.5f, 0f, 36, At(i * 60f, 0.1f));
            d.Circle(0.1f, 0.5f, 0f, 36);
            d.Circle(0.2f, 0.6f, 0f, 48);
        }

        /// <summary>One small emblem for each point of the hexagram.</summary>
        private static void Sigil(ShapeDef d, int index, Vec2 c, float r, float rotation)
        {
            const float w = 0.8f, white = 0.2f;
            switch (index)
            {
                case 0: // triangle around a dot
                    d.Polygon(3, r, rotation, w, white, c);
                    d.Disc(r * 0.16f, 0.9f, c);
                    break;
                case 1: // sun
                    d.Circle(r * 0.5f, w, white, 20, c);
                    for (int i = 0; i < 8; i++)
                        d.Line(c + At(rotation + i * 45f, r * 0.7f), c + At(rotation + i * 45f, r), w, white);
                    break;
                case 2: // square in a square
                    d.Polygon(4, r, rotation, w, white, c);
                    d.Polygon(4, r * 0.6f, rotation + 45f, w, white, c);
                    break;
                case 3: // inverted triangle, crossed
                    d.Polygon(3, r, rotation + 180f, w, white, c);
                    d.Line(c + At(rotation + 90f, r * 0.75f), c + At(rotation - 90f, r * 0.75f), w, white);
                    break;
                case 4: // crescent moon
                    var moon = new List<Vec2>();
                    for (int i = 0; i <= 14; i++) moon.Add(c + At(rotation + 50f + i * 260f / 14f, r * 0.9f));
                    Vec2 centre = c + At(rotation, r * 0.45f), from = moon[14] - centre, to = moon[0] - centre;
                    float start = from.AngleDegrees, sweep = to.AngleDegrees - start;
                    while (sweep > 0f) sweep -= 360f;
                    for (int i = 1; i < 10; i++) moon.Add(centre + At(start + sweep * i / 10f, from.Magnitude));
                    d.Path(true, w, white, moon.ToArray());
                    break;
                default: // pentagram
                    var star = new Vec2[5];
                    for (int i = 0; i < 5; i++) star[i] = c + At(rotation + i * 144f, r);
                    d.Path(true, w, white, star);
                    break;
            }
        }

        private static Vec2 At(float degrees, float radius) => Vec2.FromAngleDegrees(degrees) * radius;

        /// <summary>Draws a glyph with its top pointing away from the centre.</summary>
        private static void Glyph(ShapeDef d, string strokes, float angle, float radius, float height, float width, bool smooth)
        {
            Vec2 up = Vec2.FromAngleDegrees(angle), right = -up.Perp;
            foreach (string part in strokes.Split('/'))
            {
                bool closed = part[0] == 'o';
                var pts = new List<Vec2>();
                foreach (string pair in (closed ? part.Substring(1) : part).Split(' '))
                {
                    int comma = pair.IndexOf(',');
                    float x = int.Parse(pair.Substring(0, comma)) / 100f - 0.5f, y = 0.5f - int.Parse(pair.Substring(comma + 1)) / 100f;
                    pts.Add(up * (radius + y * height) + right * (x * height));
                }
                d.Path(closed, width, 0.25f, (smooth ? Smooth(pts) : pts).ToArray());
                d.strokes[d.strokes.Count - 1].glow = 0.45f;
            }
        }

        /// <summary>A Catmull-Rom curve through the points.</summary>
        private static List<Vec2> Smooth(List<Vec2> p)
        {
            if (p.Count < 3) return p;
            const int steps = 5;
            var result = new List<Vec2>();
            for (int i = 0; i < p.Count - 1; i++)
            {
                Vec2 a = p[i > 0 ? i - 1 : 0], b = p[i], c = p[i + 1], e = p[i + 2 < p.Count ? i + 2 : i + 1];
                for (int k = 0; k < steps; k++)
                {
                    float t = k / (float)steps;
                    result.Add(0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - e) * (t * t) + (3f * b - a - 3f * c + e) * (t * t * t)));
                }
            }
            result.Add(p[p.Count - 1]);
            return result;
        }
    }
}
