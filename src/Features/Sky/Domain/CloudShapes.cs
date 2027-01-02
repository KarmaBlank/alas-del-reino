#nullable disable
using V = System.Numerics.Vector3;
namespace Worldloom.Features.Sky.Domain;

/// <summary>
/// La forma de las nubes (`clouds.md` §19): columnas de masas apiladas, cubiertas
/// de bollos y de bollitos. Se calculan una vez, con volumen de verdad: en cada
/// punto, a cuánto está la orilla y hacia dónde mira. La misma nube se ve igual de
/// lejos, de cerca, desde arriba y por dentro.
/// </summary>
public static class CloudShapes
{
    /// <summary>Formas, y puntos de cada una a lo ancho, a lo alto y a lo hondo.</summary>
    public const int Shapes = 4, Nx = 112, Ny = 80, Nz = 112;
    /// <summary>Una nube va de −1 a 1 a los lados y desde [Low] hasta [Low] + [Tall] de alto.</summary>
    public const float Low = -0.08f, Tall = 1.5f;
    /// <summary>La distancia guardada no pasa de aquí: más lejos, «por lo menos esto».</summary>
    public const float Far = 0.1f;
    const float Blend = 0.013f;

    /// <summary>Un bollo: centro, radio, piso (0 masa, 1 bollo, 2 bollito) y hacia dónde mira la masa de la que sale.</summary>
    public readonly record struct Ball(V At, float R, int Level, V Mass);

    public sealed class Baked
    {
        /// <summary>Por punto: hacia dónde mira (de largo, cuánto cielo le llega) y a cuánto está la orilla.</summary>
        public System.Half[] Data;
        /// <summary>La distancia sola, para saber si algo está adentro.</summary>
        public sbyte[] Distance;
        /// <summary>Las masas grandes de cada forma: la sombra en el suelo sale de ellas.</summary>
        public Ball[][] Masses;
    }

    static readonly System.Lazy<System.Threading.Tasks.Task<Baked>> _made = new(() => Core.Workers.WorkerPool.Heavy.Run(static (object _) => Bake(), null, first: true));
    public static void Prepare() => _ = _made.Value;
    /// <summary>Las formas, o null si todavía se están calculando.</summary>
    public static Baked Ready => _made.Value.IsCompletedSuccessfully ? _made.Value.Result : null;
    public static Baked Wait() => _made.Value.Result;

    /// <summary>A cuánto de la orilla está [p] (en el espacio de la nube; negativo, adentro).</summary>
    public static float At(Baked b, int shape, V p)
    {
        float x = (p.X + 1) / 2 * Nx - .5f, y = (p.Y - Low) / Tall * Ny - .5f, z = (p.Z + 1) / 2 * Nz - .5f;
        if (x < 0 || y < 0 || z < 0 || x >= Nx - 1 || y >= Ny - 1 || z >= Nz - 1) return Far;
        int i = (int)x, j = (int)y, k = (int)z;
        float fx = x - i, fy = y - j, fz = z - k, sum = 0;
        for (var n = 0; n < 8; n++)
        {
            int a = n & 1, c = (n >> 1) & 1, e = n >> 2;
            sum += b.Distance[((shape * Nz + k + e) * Ny + j + c) * Nx + i + a] * (a == 1 ? fx : 1 - fx) * (c == 1 ? fy : 1 - fy) * (e == 1 ? fz : 1 - fz);
        }
        return sum / 400;
    }

    static List<Ball> Build(int shape, List<Ball> big)
    {
        var r = new System.Random(4001 + shape * 37);
        float U(double a, double b) => (float)(a + (b - a) * r.NextDouble());
        // Una torre, dos torres, una montaña ancha y una nube baja y alargada.
        var (tall, sides, spread, feet) = shape switch { 0 => (1.15f, 6, .68f, 26), 1 => (.95f, 8, .74f, 30), 2 => (.78f, 9, .78f, 34), _ => (.5f, 8, .8f, 30) };
        var columns = new List<(float X, float Z, float H, float R)> { (0, 0, tall, .30f) };
        if (shape == 1) columns.Add((.42f, -.16f, .8f, .26f));
        for (var i = 0; i < sides; i++)
        {
            float a = i * 2.4f + U(-.4, .4), d = U(.24, spread), flat = shape == 3 ? .6f : .85f;
            columns.Add((d * System.MathF.Cos(a), d * System.MathF.Sin(a) * flat, tall * System.Math.Max(.14f, 1 - d * 1.05f) * U(.7, 1.05), U(.2, .27)));
        }
        foreach (var (x, z, h, size) in columns)
        {
            float leanX = U(-.12, .12), leanZ = U(-.1, .1);
            for (float y = 0; y < h;)
            {
                float k = y / h, rr = size * (1 - .6f * System.MathF.Pow(k, 1.2f)) * U(.8, 1.15), off = size * (1 - .3f * k);
                big.Add(new(new(x + leanX * k + U(-.5, .5) * off, y, z + leanZ * k + U(-.5, .5) * off), rr * .93f, 0, V.Zero));
                y += rr * U(.45, .75);
            }
        }
        for (var i = 0; i < feet; i++)
        {
            float a = U(0, 2 * System.Math.PI), d = .95f * System.MathF.Sqrt(U(.05, 1)), flat = shape == 3 ? .6f : .85f;
            big.Add(new(new(d * System.MathF.Cos(a), U(0, .08), d * System.MathF.Sin(a) * flat), .17f * (1 - .5f * d) * U(.7, 1.2), 0, V.Zero));
        }
        // Toda entra en su caja.
        float wide = 0, top = 0;
        foreach (var b in big) (wide, top) = (System.Math.Max(wide, System.Math.Max(System.Math.Abs(b.At.X), System.Math.Abs(b.At.Z)) + b.R * 1.45f), System.Math.Max(top, b.At.Y + b.R * 1.45f));
        var fit = System.Math.Min(.88f / wide, (Tall + Low - .12f) / top);
        for (var i = 0; i < big.Count; i++) big[i] = big[i] with { At = big[i].At * fit, R = big[i].R * fit };

        var all = new List<Ball>(big);
        bool Buried(V at, float rr)
        {
            foreach (var b in big) if (V.Distance(at, b.At) < b.R - rr) return true;
            return false;
        }
        void Grow(Ball p, int count, float k, int level)
        {
            for (var i = 0; i < count; i++)
            {
                float a = U(0, 2 * System.Math.PI), w = U(-.35, 1), q = System.MathF.Sqrt(1 - w * w);
                var d = new V(q * System.MathF.Cos(a), w, q * System.MathF.Sin(a));
                var at = p.At + d * (p.R * .84f);
                var rr = p.R * k * (.45f + System.MathF.Pow((float)r.NextDouble(), 1.6f));
                if (rr < .012f || Buried(at, rr)) continue;
                var best = float.MaxValue; var mass = V.Zero;
                foreach (var b in big)
                {
                    var e = V.DistanceSquared(b.At, at) - b.R * b.R;
                    if (e < best) (best, mass) = (e, (at - b.At) / b.R);
                }
                var c = new Ball(at, rr, level, mass * .95f);
                all.Add(c);
                if (level < 2) Grow(c, 9, .44f, level + 1);
            }
        }
        foreach (var p in big.ToArray()) Grow(p, 20, .5f, 1);
        return all;
    }

    static Baked Bake()
    {
        var to = new Baked { Data = new System.Half[Nx * Ny * Nz * Shapes * 4], Distance = new sbyte[Nx * Ny * Nz * Shapes], Masses = new Ball[Shapes][] };
        System.Threading.Tasks.Parallel.For(0, Shapes, new() { MaxDegreeOfParallelism = System.Math.Max(1, System.Environment.ProcessorCount / 4) }, s => Fill(s, to));
        return to;
    }

    // La panza es casi plana: abajo de aquí la forma se aplasta.
    const float Waist = .17f, Squash = 2.3f;
    static float Bent(float y) => y >= Waist ? y : Waist - (Waist - y) * Squash;
    static float Straight(float y) => y >= Waist ? y : Waist - (Waist - y) / Squash;

    static void Fill(int shape, Baked to)
    {
        var big = new List<Ball>();
        var all = Build(shape, big);
        to.Masses[shape] = [.. big];
        const int count = Nx * Ny * Nz;
        float[] sum = new float[count], nx = new float[count], ny = new float[count], nz = new float[count], sky = new float[count];
        const float cx = 2f / Nx, cy = Tall / Ny, cz = 2f / Nz;
        foreach (var b in all)
        {
            float reach = b.R + Far + .01f, own = b.Level == 0 ? 1 : b.Level == 1 ? .55f : .4f;
            int i0 = System.Math.Max(0, (int)((b.At.X - reach + 1) / cx)), i1 = System.Math.Min(Nx - 1, (int)((b.At.X + reach + 1) / cx)),
                j0 = System.Math.Max(0, (int)((Straight(b.At.Y - reach) - Low) / cy)), j1 = System.Math.Min(Ny - 1, (int)((Straight(b.At.Y + reach) - Low) / cy)),
                k0 = System.Math.Max(0, (int)((b.At.Z - reach + 1) / cz)), k1 = System.Math.Min(Nz - 1, (int)((b.At.Z + reach + 1) / cz));
            for (var k = k0; k <= k1; k++)
                for (var j = j0; j <= j1; j++)
                {
                    float dz = (k + .5f) * cz - 1 - b.At.Z, dy = Bent((j + .5f) * cy + Low) - b.At.Y, rest = reach * reach - dz * dz - dy * dy;
                    if (rest <= 0) continue;
                    for (var i = i0; i <= i1; i++)
                    {
                        var dx = (i + .5f) * cx - 1 - b.At.X;
                        if (dx * dx > rest) continue;
                        float len = System.MathF.Sqrt(dx * dx + dy * dy + dz * dz), w = System.MathF.Exp(-(len - b.R) / Blend);
                        var at = (k * Ny + j) * Nx + i;
                        var low = System.Math.Clamp((dy / b.R + .55f) / 1.3f, 0, 1);
                        sum[at] += w;
                        nx[at] += w * (dx / b.R * own + b.Mass.X);
                        ny[at] += w * (dy / b.R * own + b.Mass.Y);
                        nz[at] += w * (dz / b.R * own + b.Mass.Z);
                        sky[at] += w * (b.Level > 0 ? .3f + .7f * low * low * (3 - 2 * low) : .45f);
                    }
                }
        }
        for (var i = 0; i < count; i++)
        {
            var d = sum[i] > 0 ? System.MathF.Min(Far, -Blend * System.MathF.Log(sum[i])) : Far;
            // Aplastada, la orilla de abajo está más cerca de lo que dice la cuenta.
            if (i / Nx % Ny * cy + Low < Waist) d = d > 0 ? d / Squash : d;
            var n = new V(nx[i], ny[i], nz[i]);
            n = n.LengthSquared() > 1e-12f ? V.Normalize(n) * (sum[i] > 0 ? System.Math.Clamp(sky[i] / sum[i], .1f, 1) : 1) : V.UnitY;
            var at = shape * count + i;
            to.Distance[at] = (sbyte)System.Math.Clamp(d * 400, -127, 127);
            (to.Data[at * 4], to.Data[at * 4 + 1], to.Data[at * 4 + 2], to.Data[at * 4 + 3]) = ((System.Half)n.X, (System.Half)n.Y, (System.Half)n.Z, (System.Half)System.Math.Max(d, -.31f));
        }
    }
}
