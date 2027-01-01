#nullable disable
using V = System.Numerics.Vector3;
using System.Collections.Generic;
using Worldloom.Core.Skin;
namespace Worldloom.Features.Creatures.Data;

/// <summary>
/// Nacidas de su lugar (`criaturas.md` §21): una parte enorme hecha de lo que hay
/// en su bioma, y encima lo que crece ahí. Etapa 1: la cornamenta de tronco vivo.
/// </summary>
public partial class CreatureMesh
{
    /// <summary>Las especies que ya la llevan, por número del Códice.</summary>
    static readonly HashSet<long> Grown = [79L];
    /// <summary>Lo que puede gastar una especie en triángulos: las nacidas de su lugar, 9000 (§21).</summary>
    public static long Budget(long number) => Grown.Contains(number) ? 9000L : 7000L;
    bool _grown => Grown.Contains(Genome.Species.Number);

    /// <summary>El pelaje de las que llevan algo enorme: limpio y cálido, sin marcas, para que mande lo que crece.</summary>
    Vector3 _quietCoat() => Vector3.Create(_base.X * 1.75, _base.Y * 1.35, _base.Z * 0.85);

    /// <summary>Lomo hondo y vientre claro según hacia dónde mira la piel (por vértebra salía a cuadros).</summary>
    V _coatShade(V c, float up) =>
        V.Lerp(V.Lerp(c, N(_belly), 0.55f * Smooth(0.1f, -0.85f, up)), c * new V(0.60f, 0.55f, 0.58f), 0.8f * Smooth(0.3f, 0.95f, up));

    /// <summary>La luz de lo que crece: ámbar y a media fuerza (a pleno se veía blanca de día).</summary>
    public static Vector3 GrownGlow(CreatureGenome genome, Vector3 glow) =>
        Grown.Contains(genome.Species.Number) ? G(V.Lerp(N(glow), new V(1.0f, 0.42f, 0.08f), 0.8f) * 0.5f) : glow;

    /// <summary>Un tronco redondo por [line]: [paint] da el color según el largo y cuánto mira arriba.</summary>
    void _bough(List<V> line, List<float> wide, System.Func<float, float, float, V> paint, BoneMix m, int sides)
    {
        V u = default;
        var ring = new (V P, V N)[line.Count, sides];
        for (var i = 0; i < line.Count; i++)
        {
            var along = V.Normalize(line[System.Math.Min(i + 1, line.Count - 1)] - line[System.Math.Max(i - 1, 0)]);
            if (i == 0) u = V.Cross(along, System.Math.Abs(along.Y) > 0.9f ? V.UnitX : V.UnitY);
            u = V.Normalize(u - along * V.Dot(u, along));
            var v = V.Cross(u, along);
            for (var k = 0; k < sides; k++)
            {
                var a = 2 * System.MathF.PI * k / sides;
                var n = u * System.MathF.Cos(a) + v * System.MathF.Sin(a);
                // Corteza: cordones que giran a lo largo.
                var bark = 1 + 0.13f * System.MathF.Sin(a * 3 + i * 0.55f) + 0.07f * System.MathF.Sin(a * 5 - i * 0.9f);
                ring[i, k] = (line[i] + n * (wide[i] * bark), n);
            }
        }
        for (var i = 0; i + 1 < line.Count; i++)
            for (var k = 0; k < sides; k++)
            {
                var k1 = (k + 1) % sides;
                One(ring[i, k], ring[i + 1, k], ring[i + 1, k1], i, k);
                One(ring[i, k], ring[i + 1, k1], ring[i, k1], i, k);
            }
        void One((V P, V N) a, (V P, V N) b, (V P, V N) c, int i, int k)
        {
            var f = V.Cross(b.P - a.P, c.P - a.P);
            if (f.LengthSquared() < 1e-18f) return;
            f = V.Normalize(f);
            if (V.Dot(f, a.N + b.N + c.N) < 0) { (b, c) = (c, b); f = -f; }
            var col = paint((float)i / (line.Count - 1), f.Y, k);
            Main.Skinned(a.P, V.Normalize(f + (a.N - f) * Softness), col, m);
            Main.Skinned(b.P, V.Normalize(f + (b.N - f) * Softness), col, m);
            Main.Skinned(c.P, V.Normalize(f + (c.N - f) * Softness), col, m);
        }
    }

    /// <summary>Una hoja ancha con quiebre al medio, por las dos caras.</summary>
    void _blade(V from, V way, V face, float len, float half, V near, V far, BoneMix m)
    {
        way = V.Normalize(way);
        var s = V.Normalize(V.Cross(way, face));
        var up = V.Cross(s, way);
        V mid = from + way * (len * 0.56f) + up * (len * 0.1f), end = from + way * len - up * (len * 0.12f);
        V l = mid - s * half + up * (half * 0.25f), r = mid + s * half + up * (half * 0.25f);
        Two(from, l, mid, near, far); Two(from, mid, r, near * 0.9f, far * 0.92f); Two(l, end, mid, far, far); Two(mid, end, r, far * 0.92f, far * 0.92f);
        // El revés, plano: con dos caras alcanza.
        Two(from, end, l, near * 0.8f, far * 0.8f, -1); Two(from, r, end, near * 0.8f, far * 0.8f, -1);
        void Two(V a, V b, V c, V ca, V cb, int face = 1)
        {
            var n = V.Cross(b - a, c - a);
            if (n.LengthSquared() < 1e-18f) return;
            n = V.Normalize(n);
            if (V.Dot(n, up) * face < 0) { (b, c) = (c, b); n = -n; }
            Main.Skinned(a, n, ca, m); Main.Skinned(b, n, cb, m); Main.Skinned(c, n, cb, m);
            // Cuánto la mueve el viento: nada donde nace.
            var v = Main.VertexCount - 3;
            Main.Loose[v] = Loose(a); Main.Loose[v + 1] = Loose(b); Main.Loose[v + 2] = Loose(c);
        }
        float Loose(V q) => 0.25f + 0.75f * System.Math.Clamp(V.Dot(q - from, way) / len, 0, 1);
    }

    /// <summary>Un hongo: tallo y sombrero redondo; el sombrero brilla si va a [Glow].</summary>
    void _shroom(V at, V up, float tall, float cap, V stem, V top, BoneMix m, bool lit)
    {
        up = V.Normalize(up);
        V a = V.Normalize(V.Cross(up, System.Math.Abs(up.X) > 0.8f ? V.UnitZ : V.UnitX)), b = V.Cross(a, up), head = at + up * tall;
        const int n = 5;
        V Dir(int k) => a * System.MathF.Cos(2 * System.MathF.PI * k / n) + b * System.MathF.Sin(2 * System.MathF.PI * k / n);
        void Put(SkinnedArrays into, V p, V q, V r, V mid, V c)
        {
            var f = V.Cross(q - p, r - p);
            if (f.LengthSquared() < 1e-18f) return;
            f = V.Normalize(f);
            if (V.Dot(f, (p + q + r) / 3 - mid) < 0) { (q, r) = (r, q); f = -f; }
            into.Skinned(p, f, c, m); into.Skinned(q, f, c, m); into.Skinned(r, f, c, m);
        }
        var hat = lit ? Glow : Main;
        for (var k = 0; k < n; k++)
        {
            V d = Dir(k), e = Dir(k + 1);
            Put(Main, at + d * (cap * 0.22f), head + d * (cap * 0.16f), head + e * (cap * 0.16f), at, stem);
            Put(Main, at + d * (cap * 0.22f), head + e * (cap * 0.16f), at + e * (cap * 0.22f), at, stem);
            V low = head - up * (cap * 0.12f), mid = head + up * (cap * 0.38f), tip = head + up * (cap * 0.62f);
            Put(hat, low + d * cap, mid + d * (cap * 0.72f), mid + e * (cap * 0.72f), low, top);
            Put(hat, low + d * cap, mid + e * (cap * 0.72f), low + e * cap, low, top);
            Put(hat, mid + d * (cap * 0.72f), tip, mid + e * (cap * 0.72f), low, top * 1.1f);
            Put(Main, low + d * cap, head, low + e * cap, tip, stem * 0.85f);
        }
    }

    /// <summary>La cornamenta de tronco vivo: dos ramas que se abren a los lados, con su bosque encima.</summary>
    void _livingAntlers(int j)
    {
        float r = (float)Body.HeadRadius;
        long seed = Genome.Seed;
        float Dice(int a, int b) => _dice(new V(a, b, seed % 977), 11);
        var m = BoneMix.One(j);
        V P(float x, float y, float z) => N(_local(j, x * r, y * r, z * r));
        V up = V.Normalize(P(0, 1, 0) - P(0, 0, 0));
        V bark = new(0.30f, 0.20f, 0.12f), pale = new(0.50f, 0.37f, 0.23f), moss = new(0.25f, 0.38f, 0.10f), lime = new(0.47f, 0.60f, 0.16f);
        V Bark(float t, float y, float k)
        {
            var c = V.Lerp(bark, pale, 0.25f + 0.45f * t + 0.22f * (k % 3 - 1));
            return V.Lerp(c, V.Lerp(moss, lime, 0.4f * (k % 2)), Smooth(0.25f, 0.75f, y) * (1 - 0.5f * t));
        }
        int sides = Reduced ? 5 : 8, steps = Reduced ? 6 : 13;
        foreach (var x in new[] { -1f, 1f })
        {
            var s = x > 0 ? 1 : 0;
            // La rama madre: sube apenas, se abre casi horizontal y remonta en la punta.
            V Beam(float t)
            {
                float wave = System.MathF.Sin(t * 7 + s * 1.7f) * 0.16f * t;
                return P(x * (0.32f + 5.1f * System.MathF.Pow(t, 1.1f)), 0.62f + 1.5f * Smooth(0, 0.42f, t) + 1.15f * t * t * t + wave, 0.1f - 1.5f * t + 0.9f * t * t + wave);
            }
            float Girth(float t) => r * (0.46f * System.MathF.Pow(1 - t, 0.75f) + 0.05f);
            List<V> line = []; List<float> wide = [];
            for (var q = 0; q <= steps; q++) { var t = (float)q / steps; line.Add(Beam(t)); wide.Add(Girth(t)); }
            _bough(line, wide, Bark, m, sides);
            // Ramas: se curvan hacia la luz, cada una con una horqueta y una copa en cada punta.
            V Turn(float a, float h) => V.Normalize((P(System.MathF.Cos(a), h, System.MathF.Sin(a)) - P(0, 0, 0)) / r);
            void Crown(V at, float size, int q, int leaves)
            {
                for (var k = 0; k < leaves; k++)
                {
                    float h = 1 - 1.55f * (k + 0.5f) / leaves, a = k * 2.399f + q, die = Dice(k, 20 + q);
                    var o = Turn(a, 0) * System.MathF.Sqrt(System.Math.Max(0, 1 - h * h)) + up * h;
                    var tone = V.Lerp(V.Lerp(moss, lime, 0.25f + 0.55f * Smooth(-0.5f, 0.9f, h)), new V(0.80f, 0.66f, 0.18f), 0.5f * die * die);
                    _blade(at + (o - up * (0.35f * o.Y)) * (size * 0.5f), V.Normalize(o + up * 0.15f + Turn(a + 1.6f, 0) * 0.5f), V.Normalize(o + up * 0.6f), size * (0.66f + 0.3f * die), size * 0.37f, tone * 0.72f, tone, m);
                }
            }
            int branches = Reduced ? 4 : 5;
            for (var q = 0; q < branches; q++)
            {
                float t = 0.2f + 0.72f * q / (branches - 1), tall = r * (1.75f - 0.2f * q) * (0.75f + 0.5f * Dice(q, 1 + s));
                V from = Beam(t), lean = V.Normalize(up * 0.75f + V.Normalize(Beam(t + 0.05f) - from) * (0.35f + 0.5f * Dice(q, 3 + s)) + Turn(System.MathF.PI / 2, 0) * (1.1f * Dice(q, 5 + s) - 0.65f));
                int bits = Reduced ? 2 : 5;
                List<V> Limb(V start, V way, float len, float fat, int n, int around)
                {
                    List<V> twig = []; List<float> thin = [];
                    for (var k = 0; k <= n; k++)
                    {
                        var f = (float)k / n;
                        twig.Add(start + way * (len * f) + up * (len * 0.35f * f * f) + Turn(q * 2.1f, 0) * (len * 0.09f * System.MathF.Sin(f * 5)));
                        thin.Add(fat * (1 - 0.8f * f));
                    }
                    _bough(twig, thin, Bark, m, around);
                    return twig;
                }
                var main = Limb(from, lean, tall, Girth(t) * 0.55f + r * 0.03f, bits, Reduced ? 3 : 5);
                Crown(main[^1], r * (0.72f + 0.2f * Dice(q, 7 + s)), q, Reduced ? 9 : 18);
                if (Reduced) continue;
                var fork = Limb(main[2], V.Normalize(lean + Turn(q * 2.4f + s, 0) * 0.95f), tall * 0.5f, Girth(t) * 0.3f + r * 0.02f, 3, 5);
                Crown(fork[^1], r * 0.52f, q + 9, 10);
                // Flores sobre una copa sí y otra no.
                if (q % 2 == s) for (var z = 0; z < 2; z++)
                {
                    var spot = main[^1] + up * (r * 0.55f) + Turn(z * 2.1f + q, 0) * (r * 0.42f);
                    for (var k = 0; k < 5; k++)
                        _blade(spot, V.Normalize(up * 0.5f + Turn(k * 1.257f, 0)), up, r * 0.26f, r * 0.12f, new V(0.93f, 0.60f, 0.22f), new V(0.98f, 0.91f, 0.78f), m);
                }
            }
            if (Reduced) continue;
            // Hongos que brillan, en racimos de tres sobre la rama.
            var lit = N(GrownGlow(Genome, _glowCol));
            for (var q = 0; q < 5; q++)
            {
                var t = 0.13f + q * 0.17f;
                for (var k = 0; k < 3; k++)
                {
                    var tk = t + (k - 1) * 0.022f; V c = Beam(tk);
                    var lean = V.Normalize(up + (P(0, 0, 1) - P(0, 0, 0)) / r * ((k - 1) * 0.55f + 0.35f));
                    var size = r * (0.16f + 0.13f * Dice(q * 3 + k, 40 + s));
                    _shroom(c + lean * (Girth(tk) * 0.85f), lean, size * 1.5f, size, new V(0.80f, 0.74f, 0.58f), lit, m, true);
                }
            }
            // Musgo que cuelga: hebras finas, más largas hacia el medio.
            for (var q = 0; q < 30; q++)
            {
                // Seis matas de cinco hebras, no un peine.
                float clump = 0.16f + 0.13f * (q / 5 + Dice(q / 5, 60 + s) * 0.8f), t = System.Math.Min(0.95f, clump + 0.016f * (q % 5 - 2));
                float len = r * (0.5f + 1.3f * Dice(q / 5, 62 + s)) * (1 - 0.18f * System.Math.Abs(q % 5 - 2)) * (0.8f + 0.4f * Dice(q, 63));
                V c = Beam(t) - up * (Girth(t) * 0.7f) + Turn(System.MathF.PI / 2, 0) * (Girth(t) * (Dice(q, 64 + s) - 0.5f));
                var born = Main.VertexCount;
                _tuft(c, V.Normalize(-up + Turn(q * 1.3f, 0) * 0.07f), Turn(System.MathF.PI / 2, 0) * (q % 2 == 0 ? 1 : -1), len, r * 0.075f, V.Lerp(moss, lime, 0.15f + 0.5f * Dice(q, 66)), 1.25f, m);
                for (var v = born; v < Main.VertexCount; v++)
                    Main.Loose[v] = 1.6f * System.Math.Clamp(V.Dot(new V((float)Main.Positions[v * 3], (float)Main.Positions[v * 3 + 1], (float)Main.Positions[v * 3 + 2]) - c, -up) / len, 0, 1);
            }
        }
    }

    /// <summary>La melena de hojas: del cuello al pecho, montadas como tejas.</summary>
    void _leafMane(OneSkin skin, long n)
    {
        float r = (float)Body.HeadRadius;
        V deep = new(0.24f, 0.33f, 0.09f), gold = new(0.72f, 0.56f, 0.16f);
        int rows = Reduced ? 3 : 8, around = Reduced ? 6 : 11;
        for (var q = 0; q < rows; q++)
        {
            var s = 0.15f + 1.35f * q / (rows - 1);
            int i = System.Math.Min((int)s, (int)n - 2); var f = s - i;
            V c = N(_framePos(i)) * (1 - f) + N(_framePos(i + 1)) * f, back = V.Normalize(N(_framePos(i + 1)) - N(_framePos(i)));
            V up = V.Normalize(N(_local(i, 0, 1, 0)) - N(_framePos(i))), side = V.Normalize(N(_local(i, 1, 0, 0)) - N(_framePos(i)));
            for (var k = 0; k < around; k++)
            {
                float a = 2 * System.MathF.PI * (k + 0.5f * (q % 2)) / around, die = _dice(new V(q, k, 3), 5);
                var o = up * System.MathF.Cos(a) + side * System.MathF.Sin(a);
                o = V.Normalize(o + side * (0.3f * (die - 0.5f)));
                var p = c + o * ((float)Body.Spine.Radii[i] * 2);
                for (var z = 0; z < 7; z++) p -= o * (_trunk.Distance(p, out _) * 0.9f);
                // Abajo cuelgan más largas: la pechera.
                var low = Smooth(0.1f, -0.9f, o.Y);
                _blade(p - o * (r * 0.04f), V.Normalize(back * 0.9f + o * (0.3f + 0.65f * die) - V.UnitY * (0.45f + 0.9f * low) + side * (0.5f * (_dice(new V(k, q, 1), 8) - 0.5f))), o, r * (0.62f + 0.55f * die + 0.6f * low), r * (0.15f + 0.09f * die), deep, V.Lerp(deep * 1.5f, gold, die), _trunk.BonesAt(p));
            }
        }
    }
}
