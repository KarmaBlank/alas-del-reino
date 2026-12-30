// Traducido de features/digging/data/cave_light.dart.
#nullable disable
namespace Worldloom.Features.Digging.Data;


/// <summary>
/// Luz horneada de las cuevas (`cuevas_v2.md` §13), como Minecraft: una
/// rejilla de celdas cúbicas de [cell] u alineada al mundo; luz de cielo
/// y de bloque de 0 a [full] que se propaga por las 6 vecinas de aire
/// bajando [fall] por celda (un llenado por anchura).
///
/// Se hornea al mallar cada sección (en su isolate), en la caja de la
/// sección más [margin] celdas de cada lado. La celda es la misma para
/// todas las secciones: en la costura ven lo mismo.
/// </summary>
public partial class CaveLight
{
    /// <summary>Lado de la celda (u).</summary>
    public const double Cell = 2.0;
    /// <summary>Celdas de margen alrededor de la caja de la sección.</summary>
    public const long Margin = 6;
    /// <summary>La luz más alta (cielo abierto) y lo que baja por celda.</summary>
    public const long Full = 15;
    /// <summary>La luz más alta (cielo abierto) y lo que baja por celda.</summary>
    public const long Fall = 3;
    /// <summary>Lo que emite un punto de cueva (hongo).</summary>
    public const long Glow = 12;
    public static readonly double[] _out = new double[2L];
    public const double AoOffset = 0.75;
    public const double AoFloor = 0.45;
    /// <summary>La primera celda (índices enteros del mundo) y el tamaño.</summary>
    public readonly long Gx0;
    /// <summary>La primera celda (índices enteros del mundo) y el tamaño.</summary>
    public readonly long Gy0;
    /// <summary>La primera celda (índices enteros del mundo) y el tamaño.</summary>
    public readonly long Gz0;
    /// <summary>La primera celda (índices enteros del mundo) y el tamaño.</summary>
    public readonly long Nx;
    /// <summary>La primera celda (índices enteros del mundo) y el tamaño.</summary>
    public readonly long Ny;
    /// <summary>La primera celda (índices enteros del mundo) y el tamaño.</summary>
    public readonly long Nz;
    /// <summary>Luz de cielo y de bloque por celda, y si la celda es aire (1).</summary>
    public readonly byte[] Sky;
    /// <summary>Luz de cielo y de bloque por celda, y si la celda es aire (1).</summary>
    public readonly byte[] Block;
    /// <summary>Luz de cielo y de bloque por celda, y si la celda es aire (1).</summary>
    public readonly byte[] Air;

    public struct CtorPrivate { }
    public CaveLight(CtorPrivate _, long gx0, long gy0, long gz0, long nx, long ny, long nz)
    {
        this.Gx0 = gx0;
        this.Gy0 = gy0;
        this.Gz0 = gz0;
        this.Nx = nx;
        this.Ny = ny;
        this.Nz = nz;
        this.Sky = new byte[nx * ny * nz];
        this.Block = new byte[nx * ny * nz];
        this.Air = new byte[nx * ny * nz];
    }

    public long Index(long i, long j, long k)
    {
        return (k * Ny + j) * Nx + i;
    }

    /// <summary>El centro de la celda (i, j, k) de la caja.</summary>
    public double Cx(long i)
    {
        return (Gx0 + i + 0.5) * Cell;
    }

    public double Cy(long j)
    {
        return (Gy0 + j + 0.5) * Cell;
    }

    public double Cz(long k)
    {
        return (Gz0 + k + 0.5) * Cell;
    }

    /// <summary>
    /// Hornea la luz para la caja (x0..x1, y0..y1, z0..z1) más el margen.
    ///
    /// [density] (&gt; 0 roca) en un punto; [open]: si un punto de aire está
    /// a cielo abierto (sobre el suelo natural). En vez de las dos, [cellAt]:
    /// la celda del mundo es roca (0), aire (1) o cielo abierto (2); con
    /// enteros no deja basura (`rendimiento.md` §10.13). [sources]: las celdas que
    /// emiten luz de bloque (índices del mundo), de [emitters] si viene
    /// (recibe la luz ya con el aire puesto).
    /// </summary>
    public static CaveLight Bake(double x0, double y0, double z0, double x1, double y1, double z1, System.Func<double, double, double, double> density = null, System.Func<double, double, double, bool> open = null, System.Func<long, long, long, long> cellAt = null, System.Func<CaveLight, DartList<(long, long, long)>> emitters = null)
    {
        long gx0 = D.Floor((x0 / Cell)) - Margin;
        long gy0 = D.Floor((y0 / Cell)) - Margin;
        long gz0 = D.Floor((z0 / Cell)) - Margin;
        long nx = D.Floor((x1 / Cell)) + Margin - gx0 + 1;
        long ny = D.Floor((y1 / Cell)) + Margin - gy0 + 1;
        long nz = D.Floor((z1 / Cell)) + Margin - gz0 + 1;
        var l = new CaveLight(default(CaveLight.CtorPrivate), gx0, gy0, gz0, nx, ny, nz);
        var queue = new DartListQueue<long>();
        for (long k = 0; k < nz; k++)
        {
            double z = l.Cz(k);
            for (long j = 0; j < ny; j++)
            {
                double y = l.Cy(j);
                for (long i = 0; i < nx; i++)
                {
                    long n = l.Index(i, j, k);
                    bool sky = default;
                    if (cellAt is not null)
                    {
                        long c = cellAt(gx0 + i, gy0 + j, gz0 + k);
                        if (c == 0)
                        {
                            continue;
                        }
                        sky = c == 2;
                    }
                    else
                    {
                        double x = l.Cx(i);
                        if (density(x, y, z) > 0L)
                        {
                            continue;
                        }
                        sky = open(x, y, z);
                    }
                    l.Air[n] = (byte)(1L);
                    if (sky)
                    {
                        l.Sky[n] = (byte)(Full);
                        queue.Add(n);
                    }
                }
            }
        }
        l._spread(l.Sky, queue, down: true);
        var src = (emitters is { } t1_ ? t1_(l) : default(DartList<(long, long, long)>)) ?? new DartList<(long, long, long)>();
        foreach (var it2_ in src)
        {
            long gi = it2_.Item1;
            long gj = it2_.Item2;
            long gk = it2_.Item3;
            long i = gi - gx0;
            long j = gj - gy0;
            long k = gk - gz0;
            if (i < 0 || j < 0 || k < 0 || i >= nx || j >= ny || k >= nz)
            {
                continue;
            }
            long n = l.Index(i, j, k);
            if ((long)l.Block[n] < Glow)
            {
                l.Block[n] = (byte)(Glow);
                queue.Add(n);
            }
        }
        l._spread(l.Block, queue);
        l._fillRock(l.Sky);
        l._fillRock(l.Block);
        return l;
    }

    /// <summary>
    /// El llenado por anchura desde [queue] (las celdas ya puestas). Con
    /// [down] (la de cielo), la luz entera baja derecho sin perder (como
    /// Minecraft: un pozo o un barranco abierto queda iluminado hasta el
    /// fondo; lo que dobla a un costado se apaga de a poco).
    /// </summary>
    public void _spread(byte[] v, DartListQueue<long> queue, bool down = false)
    {
        long plane = Nx * Ny;
        while (queue.IsNotEmpty)
        {
            long n = queue.RemoveFirst();
            long i = D.Mod(n, Nx);
            long j = D.Mod((D.DivInt(n, Nx)), Ny);
            long k = D.DivInt(n, plane);
            long downN = -1;
            if (down && ((long)v[n] == Full))
            {
                var (bi, bj, bk) = Below(Gx0 + i, Gy0 + j, Gz0 + k);
                long di = bi - Gx0;
                long dj = bj - Gy0;
                long dk = bk - Gz0;
                if (di >= 0 && dj >= 0 && dk >= 0 && di < Nx && dj < Ny && dk < Nz)
                {
                    downN = Index(di, dj, dk);
                    if (((long)Air[downN] == 1) && (long)v[downN] < Full)
                    {
                        v[downN] = (byte)(Full);
                        queue.Add(downN);
                    }
                }
            }
            long next = (long)v[n] - Fall;
            if (next <= 0)
            {
                continue;
            }
            if (i > 0)
            {
                _to(v, queue, n - 1, downN, next);
            }
            if (i < Nx - 1)
            {
                _to(v, queue, n + 1, downN, next);
            }
            if (j > 0)
            {
                _to(v, queue, n - Nx, downN, next);
            }
            if (j < Ny - 1)
            {
                _to(v, queue, n + Nx, downN, next);
            }
            if (k > 0)
            {
                _to(v, queue, n - plane, downN, next);
            }
            if (k < Nz - 1)
            {
                _to(v, queue, n + plane, downN, next);
            }
        }
    }

    public void _to(byte[] v, DartListQueue<long> queue, long m, long downN, long next)
    {
        if ((m != downN) && ((long)Air[m] == 1) && (long)v[m] < next)
        {
            v[m] = (byte)(next);
            queue.Add(m);
        }
    }

    /// <summary>
    /// Las celdas de roca toman la mayor de sus vecinas de aire: junto a la
    /// pared la interpolación no se oscurece.
    /// </summary>
    public void _fillRock(byte[] v)
    {
        long plane = Nx * Ny;
        byte[] @out = DartTyped.Uint8ListFromList(v);
        for (long n = 0; n < v.Length; n++)
        {
            if ((long)Air[n] == 1)
            {
                continue;
            }
            long i = D.Mod(n, Nx);
            long j = D.Mod((D.DivInt(n, Nx)), Ny);
            long k = D.DivInt(n, plane);
            long best = 0;
            if (i > 0)
            {
                best = _best(v, n - 1, best);
            }
            if (i < Nx - 1)
            {
                best = _best(v, n + 1, best);
            }
            if (j > 0)
            {
                best = _best(v, n - Nx, best);
            }
            if (j < Ny - 1)
            {
                best = _best(v, n + Nx, best);
            }
            if (k > 0)
            {
                best = _best(v, n - plane, best);
            }
            if (k < Nz - 1)
            {
                best = _best(v, n + plane, best);
            }
            @out[n] = (byte)(best);
        }
        v.SetAll(0L, @out);
    }

    public long _best(byte[] v, long m, long best)
    {
        return (((long)Air[m] == 1) && (long)v[m] > best) ? (long)v[m] : best;
    }

    public static long _in(long i, long most)
    {
        return (i < 0) ? 0L : ((i > most) ? most : i);
    }

    public static double _unit(double x)
    {
        return (x <= 0L) ? 0.0 : ((x > 1L) ? 1.0 : x);
    }

    /// <summary>Trilineal de [v] (o del aire si [v] es null) en (x, y, z).</summary>
    public double Sample(double x, double y, double z, byte[] v = null)
    {
        double fx = (x / Cell) - Gx0 - 0.5;
        double fy = (y / Cell) - Gy0 - 0.5;
        double fz = (z / Cell) - Gz0 - 0.5;
        long i = _in(D.Floor(fx), Nx - 2);
        long j = _in(D.Floor(fy), Ny - 2);
        long k = _in(D.Floor(fz), Nz - 2);
        double tx = _unit(fx - i);
        double ty = _unit(fy - j);
        double tz = _unit(fz - k);
        byte[] a = v ?? Air;
        // La celda y sus vecinas: +1 en x, +nx en y, +plane en z. Sin una
        // función adentro ni `clamp` (basura, `rendimiento.md` §10.21).
        long o = Index(i, j, k);
        long p = o + Nx;
        long q = o + Nx * Ny;
        long r = q + Nx;
        double c00 = (long)a[o] + ((long)a[o + 1] - (long)a[o]) * tx;
        double c10 = (long)a[p] + ((long)a[p + 1] - (long)a[p]) * tx;
        double c01 = (long)a[q] + ((long)a[q + 1] - (long)a[q]) * tx;
        double c11 = (long)a[r] + ((long)a[r + 1] - (long)a[r]) * tx;
        double c0 = c00 + (c10 - c00) * ty;
        double c1 = c01 + (c11 - c01) * ty;
        return c0 + (c1 - c0) * tz;
    }

    /// <summary>
    /// El canal del vértice (§13.2) en (x, y, z) con normal (ux, uy, uz):
    /// (cielo × AO, bloque × AO), de 0 a 1 (se interpolan bien en el
    /// triángulo; empacados en un número no).
    /// </summary>
    public (double, double) Vertex(double x, double y, double z, double ux, double uy, double uz)
    {
        VertexInto(x, y, z, ux, uy, uz, _out);
        return (_out[0], _out[1]);
    }

    /// <summary>[vertex] en [out], sin crear nada.</summary>
    public void VertexInto(double x, double y, double z, double ux, double uy, double uz, double[] @out)
    {
        double s = _unit(Sample(x, y, z, Sky) / Full);
        double b = _unit(Sample(x, y, z, Block) / Full);
        double ao = this.Ao(x, y, z, ux, uy, uz);
        @out[0] = s * ao;
        @out[1] = b * ao;
    }

    /// <summary>
    /// El AO del vértice: el aire de la rejilla [aoOffset] u afuera por la
    /// normal (de [aoFloor] en un rincón cerrado a 1 al aire).
    /// </summary>
    public double Ao(double x, double y, double z, double ux, double uy, double uz)
    {
        double a = _unit(Sample(x + ux * AoOffset, y + uy * AoOffset, z + uz * AoOffset));
        return AoFloor + (1L - AoFloor) * a;
    }

    /// <summary>La celda del mundo de (x, y, z).</summary>
    public static (long, long, long) CellOf(double x, double y, double z)
    {
        return (D.Floor((x / Cell)), D.Floor((y / Cell)), D.Floor((z / Cell)));
    }

    /// <summary>Si la celda del mundo (gi, gj, gk) está en la caja.</summary>
    public bool Has(long gi, long gj, long gk)
    {
        return gi >= Gx0 && gj >= Gy0 && gk >= Gz0 && gi < Gx0 + Nx && gj < Gy0 + Ny && gk < Gz0 + Nz;
    }

    /// <summary>Si la celda del mundo es aire (false fuera de la caja).</summary>
    public bool IsAir(long gi, long gj, long gk)
    {
        return Has(gi, gj, gk) && ((long)Air[Index(gi - Gx0, gj - Gy0, gk - Gz0)] == 1);
    }

    /// <summary>
    /// La vecina de abajo (hacia el centro del planeta) de la celda del
    /// mundo: el eje que más apunta hacia abajo.
    /// </summary>
    public static (long, long, long) Below(long gi, long gj, long gk, long sign = -1)
    {
        double x = (gi + 0.5);
        double y = (gj + 0.5);
        double z = (gk + 0.5);
        double ax = System.Math.Abs(x);
        double ay = System.Math.Abs(y);
        double az = System.Math.Abs(z);
        if (ax >= ay && ax >= az)
        {
            return (gi + sign * D.ToInt(D.Sign(x)), gj, gk);
        }
        if (ay >= az)
        {
            return (gi, gj + sign * D.ToInt(D.Sign(y)), gk);
        }
        return (gi, gj, gk + sign * D.ToInt(D.Sign(z)));
    }

    /// <summary>La de arriba.</summary>
    public static (long, long, long) Above(long gi, long gj, long gk)
    {
        return Below(gi, gj, gk, 1L);
    }

    /// <summary>Distancia (en celdas) que alcanza una luz de [from]: hasta 0.</summary>
    public static long Reach(long from)
    {
        return D.Ceil(((double)from / Fall));
    }

    /// <summary>Para pruebas: la luz máxima (cielo o bloque) de la celda del mundo.</summary>
    public long LightAt(long gi, long gj, long gk)
    {
        if (!Has(gi, gj, gk))
        {
            return 0;
        }
        long n = Index(gi - Gx0, gj - Gy0, gk - Gz0);
        return System.Math.Max((long)Sky[n], (long)Block[n]);
    }
}
