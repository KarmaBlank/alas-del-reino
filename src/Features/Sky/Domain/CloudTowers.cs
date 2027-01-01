#nullable disable
using V = System.Numerics.Vector3;
namespace Worldloom.Features.Sky.Domain;

/// <summary>
/// Los cúmulos gigantes del horizonte (`clouds.md` §18): dónde hay uno a cada hora y
/// cómo es su dibujo. Todo sale de la semilla y del reloj: en coop son los mismos.
/// </summary>
public static class CloudTowers
{
    /// <summary>Formas distintas, y cómo van acomodadas en la imagen.</summary>
    public const int Shapes = 6, Columns = 2, Width = 1024, Height = 768;
    /// <summary>De borde a borde, la imagen mide esto en «unidades de torre»; la base queda a [Foot] del borde de abajo.</summary>
    public const double Span = 2.32, Foot = 70.0 / Width * Span;
    /// <summary>Lugares donde puede crecer uno, en todo el planeta.</summary>
    const int Spots = 620;
    /// <summary>Más cerca que [Gone] no se ve ninguno; desde [Full], entero. Más allá de [Last], tampoco.</summary>
    public const double Gone = 1700, Full = 2700, Last = 6800;

    /// <summary>Un cúmulo: su pie sobre el mar, el tamaño de su unidad (u), cuánto se ve (0–1), la forma, si va espejado y cuánto le tapan el sol otros.</summary>
    public readonly record struct One(int Spot, V At, double Size, double Show, int Shape, bool Flip, double Dim);

    public static double Rise(double far, double sea) => 0.6 * far * far / (2 * sea);

    static double Hash(long a, long b)
    {
        var h = unchecked((ulong)a * 0x9E3779B97F4A7C15UL ^ (ulong)b * 0xC2B2AE3D27D4EB4FUL);
        h = unchecked((h ^ (h >> 31)) * 0xD6E8FEB86659FD93UL);
        return ((h ^ (h >> 32)) & 0xffffffff) / 4294967296.0;
    }

    static double Smooth(double a, double b, double x)
    {
        var t = System.Math.Clamp((x - a) / (b - a), 0, 1);
        return t * t * (3 - 2 * t);
    }

    /// <summary>Los que se ven desde [eye] a la hora [time], del más lejano al más cercano.</summary>
    public static List<One> Around(V eye, double sea, long seed, double time)
    {
        var up = V.Normalize(eye);
        var list = new List<One>();
        var near = (float)System.Math.Cos(Last / sea);
        for (var i = 0; i < Spots; i++)
        {
            // Puntos parejos en la esfera, cada uno corrido un poco.
            double y = 1 - (i + 0.5) * 2 / Spots, a = i * 2.399963229728653 + Hash(seed, 7), r = System.Math.Sqrt(1 - y * y);
            var d = V.Normalize(new V((float)(r * System.Math.Cos(a)), (float)y, (float)(r * System.Math.Sin(a)))
                + new V((float)Hash(seed + i, 1) - .5f, (float)Hash(seed + i, 2) - .5f, (float)Hash(seed + i, 3) - .5f) * 0.1f);
            if (V.Dot(d, up) < near) continue;
            var at = d * (float)sea;
            var far = V.Distance(at, eye);
            // Cada lugar vive a su ritmo: crece, dura y se deshace (18 a 30 min). Cuando vuelve, es otro.
            double period = 1080 + 720 * Hash(seed + i, 4), turn = time / period + Hash(seed + i, 5);
            var life = (long)System.Math.Floor(turn);
            var age = turn - life;
            if (Hash(seed + i, 100 + life) > 0.34) continue;
            var show = Smooth(0, 0.14, age) * Smooth(1, 0.86, age) * Smooth(Gone, Full, far) * Smooth(Last, Last - 900, far);
            if (show < 0.004) continue;
            var big = Hash(seed + i, 200 + life);
            var size = (900 + 1300 * big * big) * (0.82 + 0.18 * Smooth(0, 0.45, age));
            var dim = Hash(seed + i, 300 + life);
            // La curva del planeta los hundiría: se los alza algo más de la mitad de lo que baja.
            list.Add(new(i, d * (float)(sea + Rise(far, sea)), size, show, (int)(Hash(seed + i, 400 + life) * Shapes), Hash(seed + i, 500 + life) < 0.5, dim < 0.62 ? 0 : (dim - 0.62) * 1.6));
        }
        list.Sort((p, q) => V.DistanceSquared(q.At, eye).CompareTo(V.DistanceSquared(p.At, eye)));
        return list;
    }

    // ── El dibujo ──────────────────────────────────────────────────────

    /// <summary>Un bollo: centro, radio, piso (0 masa, 1 bollo, 2 bollito) y cuánto mira a quien lo ve.</summary>
    readonly record struct Ball(V At, float R, int Level, float Facing);

    static List<Ball> Build(System.Random r, List<Ball> big)
    {
        float U(double a, double b) => (float)(a + (b - a) * r.NextDouble());
        var main = U(-.25, .25);
        var columns = new List<(float X, float Z, float H, float R)> { (main, 0, U(.98, 1.16), .30f) };
        for (int i = 0, n = r.Next(4, 7); i < n; i++)
        {
            float d = U(.2, .72);
            columns.Add((main + (i % 2 == 1 ? -d : d), U(-.3, .35), (1 - d * 1.05f) * U(.7, 1.05), U(.2, .27)));
        }
        // Cada columna, masas apiladas que se achican hacia arriba.
        foreach (var (x, z, h, size) in columns)
        {
            var lean = U(-.12, .12);
            for (float y = 0; y < h;)
            {
                float k = y / h, rr = size * (1 - .6f * System.MathF.Pow(k, 1.2f)) * U(.8, 1.15);
                big.Add(new(new(x + lean * k + U(-.5, .5) * size * (1 - .3f * k), y, z + U(-.1, .1)), rr, 0, 1));
                y += rr * U(.45, .75);
            }
        }
        for (var i = 0; i < 20; i++)
        {
            var x = U(-.95, .95);
            big.Add(new(new(x, U(0, .08), U(-.1, .4)), .17f * (1 - .5f * System.Math.Abs(x)) * U(.7, 1.2), 0, 1));
        }
        var all = new List<Ball>(big);
        void Grow(Ball p, int count, float k, int level)
        {
            for (var i = 0; i < count; i++)
            {
                float a = U(0, 2 * System.Math.PI), w = U(-.35, 1), q = System.MathF.Sqrt(1 - w * w);
                var d = new V(q * System.MathF.Cos(a), w, q * System.MathF.Sin(a));
                if (d.Z < -.25f) d.Z = -d.Z;
                var c = new Ball(p.At + d * (p.R * .84f), p.R * k * (.45f + System.MathF.Pow((float)r.NextDouble(), 1.6f)), level, System.Math.Max(d.Z, 0));
                all.Add(c);
                if (level < 2) Grow(c, 8, .44f, level + 1);
            }
        }
        foreach (var p in big) Grow(p, 16, .5f, 1);
        all.Sort((p, q) => (p.At.Z + p.R * .5f).CompareTo(q.At.Z + q.R * .5f));
        return all;
    }

    /// <summary>Ruido suave de tres tamaños, para que ningún bollo sea un círculo.</summary>
    static float[] Waves(System.Random r)
    {
        var z = new float[Width * Height];
        foreach (var (f, a) in ((int, float)[])[(6, 1f), (14, .6f), (34, .35f)])
        {
            int w = f + 2, h = f * 3 / 4 + 3;
            var g = new float[w * h];
            for (var i = 0; i < g.Length; i++) g[i] = (float)r.NextDouble() - .5f;
            for (var y = 0; y < Height; y++)
            {
                float v = y * (h - 1.01f) / Height; int j = (int)v; v -= j; v = v * v * (3 - 2 * v);
                for (var x = 0; x < Width; x++)
                {
                    float u = x * (w - 1.01f) / Width; int i = (int)u; u -= i; u = u * u * (3 - 2 * u);
                    z[y * Width + x] += a * ((g[j * w + i] * (1 - u) + g[j * w + i + 1] * u) * (1 - v) + (g[j * w + w + i] * (1 - u) + g[j * w + w + i + 1] * u) * v);
                }
            }
        }
        return z;
    }

    /// <summary>
    /// Pinta una forma de atrás hacia adelante: cada bollo tiene el borde de arriba
    /// nítido y se pierde en niebla hacia abajo. Deja hacia dónde mira (rojo y verde),
    /// cuánto cielo le llega (azul) y cuánto tapa (alfa): la luz la pone la placa.
    /// </summary>
    static void Paint(int shape, byte[] to)
    {
        var r = new System.Random(9001 + shape * 37);
        var big = new List<Ball>();
        var all = Build(r, big);
        float[] n1 = Waves(r), n2 = Waves(r);
        var nx = new float[Width * Height]; var ny = new float[nx.Length]; var nz = new float[nx.Length]; var sky = new float[nx.Length]; var alpha = new float[nx.Length];
        float scale = (float)(Width / Span), ground = Height - 70;
        foreach (var p in all)
        {
            float cx = Width / 2f + p.At.X * scale, cy = ground - p.At.Y * scale, rr = p.R * scale * (p.Level == 0 ? .93f : 1);
            if (rr < 2.2f) continue;
            int x0 = System.Math.Max(0, (int)(cx - rr * 1.3f - 1)), x1 = System.Math.Min(Width, (int)(cx + rr * 1.3f + 2)),
                y0 = System.Math.Max(0, (int)(cy - rr * 1.3f - 1)), y1 = System.Math.Min(Height, (int)(cy + rr * 1.3f + 2));
            // Hacia dónde mira la masa en la que está: los bollos solo la ondulan.
            var mass = V.Zero;
            if (p.Level > 0)
            {
                var best = float.MaxValue;
                foreach (var b in big)
                {
                    var d = V.DistanceSquared(b.At, p.At) - b.R * b.R;
                    if (d < best) (best, mass) = (d, (p.At - b.At) / b.R);
                }
                mass *= .95f;
            }
            float own = p.Level == 0 ? 1 : p.Level == 1 ? .55f : .4f;
            // De canto, el borde se marca; de frente se funde (si no, parecían burbujas).
            float soft = 1 / (p.Level == 0 ? .25f : .035f + .5f * p.Facing * p.Facing), full = p.Level == 2 ? 1 - .55f * p.Facing : 1;
            soft = System.Math.Min(soft, rr / 1.3f);
            for (var y = y0; y < y1; y++)
                for (var x = x0; x < x1; x++)
                {
                    var i = y * Width + x;
                    float u = (x - cx) / rr + n1[i] * .2f, v = (cy - y) / rr + n2[i] * .2f, dd = u * u + v * v;
                    if (dd >= 1) continue;
                    float a = System.Math.Min((1 - System.MathF.Sqrt(dd)) * soft, 1) * full, low = System.Math.Clamp((v + .55f) / 1.3f, 0, 1);
                    low = low * low * (3 - 2 * low);
                    // En la silueta el bollo queda redondo entero; adentro se pierde hacia abajo.
                    if (p.Level > 0) a *= low + (1 - low) * .85f * System.Math.Max(0, 1 - 2.2f * p.Facing);
                    float k = 1 - a, o = p.Level > 0 ? .3f + .7f * low : .45f;
                    nx[i] = nx[i] * k + (u * own + mass.X) * a;
                    ny[i] = ny[i] * k + (v * own + mass.Y) * a;
                    nz[i] = nz[i] * k + (System.MathF.Sqrt(1 - dd) * own + mass.Z) * a;
                    sky[i] = sky[i] * k + o * a;
                    alpha[i] = alpha[i] * k + a;
                }
        }
        int ox = shape % Columns * Width, oy = shape / Columns * Height;
        for (var y = 0; y < Height; y++)
            for (var x = 0; x < Width; x++)
            {
                int i = y * Width + x, at = ((oy + y) * Columns * Width + ox + x) * 4;
                var n = new V(nx[i], ny[i], System.Math.Max(nz[i], 0));
                n = n.LengthSquared() > 1e-8f ? V.Normalize(n) : V.UnitY;
                // Nada llega al borde de su cuadro: si no, se vería cortado.
                float side = System.Math.Clamp(System.Math.Min(System.Math.Min(x, Width - 1 - x), y) / 24f, 0, 1);
                to[at] = (byte)(127.5f + 127.5f * n.X);
                to[at + 1] = (byte)(127.5f + 127.5f * n.Y);
                to[at + 2] = (byte)(255 * (alpha[i] > 1e-3f ? System.Math.Clamp(sky[i] / alpha[i], 0, 1) : 1));
                to[at + 3] = (byte)(255 * alpha[i] * side * side * (3 - 2 * side));
            }
    }

    /// <summary>La imagen con todas las formas (RGBA).</summary>
    public static byte[] Bake()
    {
        var to = new byte[Columns * Width * (Shapes / Columns) * Height * 4];
        System.Threading.Tasks.Parallel.For(0, Shapes, new() { MaxDegreeOfParallelism = System.Math.Max(1, System.Environment.ProcessorCount / 4) }, i => Paint(i, to));
        return to;
    }
}
