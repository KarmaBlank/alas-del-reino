// Traducido de features/digging/domain/dig_ores.dart.
#nullable disable
namespace Worldloom.Features.Digging.Domain;


/// <summary>
/// Las menas (`picar.md` §14): vetas de color en la capa de piedra, que se
/// ven en las paredes de los hoyos y de las cuevas y dan su material al
/// picarlas. Deterministas por semilla y por punto (cualquier máquina ve
/// la misma veta en el mismo lugar); más ricas a más hondura. Dart puro.
/// </summary>
public static partial class DigOres
{
    /// <summary>
    /// Por encima de esta hondura bajo el suelo natural (u) no hay menas:
    /// arriba es tierra o la piedra de la superficie.
    /// </summary>
    public const double MinDepth = 0.9;
    /// <summary>El hierro, solo desde aquí (u).</summary>
    public const double IronDepth = 4.0;
    /// <summary>El cristal, solo desde aquí (u).</summary>
    public const double CrystalDepth = 2.0;
    /// <summary>Lado de la celda de las bolsas (u, en x, y, z del mundo).</summary>
    public const double PocketCell = 6.0;
    /// <summary>Bolsas por celda.</summary>
    public const long PocketsPerCell = 3;
    /// <summary>Radio de una bolsa (u).</summary>
    public const double PocketMinRadius = 0.45;
    /// <summary>Radio de una bolsa (u).</summary>
    public const double PocketMaxRadius = 0.9;
    /// <summary>
    /// En la pared de una cueva (`picar.md` §15.3) la mena asoma en
    /// **puntos aislados y escasos**: uno posible por celda de
    /// [wallSpeckCell] u (en [wallSpeckOdds] de ellas), en un lugar al azar
    /// del medio de la celda; se pinta la mena a menos de [wallSpeckRadius]
    /// de ese lugar (3–9 vértices) y el resto es piedra lisa. Dos puntos
    /// quedan a 0,7 u o más (entre sus bordes, más de una diagonal de la
    /// malla: nunca se juntan). Antes una bolsa cortada por la pared era un
    /// parche de hasta 1,8 u, y después franjas de vértices sueltos a lo
    /// largo de la veta; con radio 0,14 se perdían de lejos (`cuevas_v2.md`
    /// §9). Lo que da al picarla no cambia.
    /// </summary>
    public const double WallSpeckCell = 1.0;
    /// <summary>
    /// En la pared de una cueva (`picar.md` §15.3) la mena asoma en
    /// **puntos aislados y escasos**: uno posible por celda de
    /// [wallSpeckCell] u (en [wallSpeckOdds] de ellas), en un lugar al azar
    /// del medio de la celda; se pinta la mena a menos de [wallSpeckRadius]
    /// de ese lugar (3–9 vértices) y el resto es piedra lisa. Dos puntos
    /// quedan a 0,7 u o más (entre sus bordes, más de una diagonal de la
    /// malla: nunca se juntan). Antes una bolsa cortada por la pared era un
    /// parche de hasta 1,8 u, y después franjas de vértices sueltos a lo
    /// largo de la veta; con radio 0,14 se perdían de lejos (`cuevas_v2.md`
    /// §9). Lo que da al picarla no cambia.
    /// </summary>
    public const double WallSpeckRadius = 0.24;
    /// <summary>
    /// En la pared de una cueva (`picar.md` §15.3) la mena asoma en
    /// **puntos aislados y escasos**: uno posible por celda de
    /// [wallSpeckCell] u (en [wallSpeckOdds] de ellas), en un lugar al azar
    /// del medio de la celda; se pinta la mena a menos de [wallSpeckRadius]
    /// de ese lugar (3–9 vértices) y el resto es piedra lisa. Dos puntos
    /// quedan a 0,7 u o más (entre sus bordes, más de una diagonal de la
    /// malla: nunca se juntan). Antes una bolsa cortada por la pared era un
    /// parche de hasta 1,8 u, y después franjas de vértices sueltos a lo
    /// largo de la veta; con radio 0,14 se perdían de lejos (`cuevas_v2.md`
    /// §9). Lo que da al picarla no cambia.
    /// </summary>
    public const double WallSpeckOdds = 0.85;
    /// <summary>Lado de un manchón de veta, cuántos la tienen y los puntos sueltos fuera de ellos.</summary>
    public const double WallVeinCell = 5.0, WallVeinShare = 0.28, WallSpeckLone = 0.06;
    public static readonly double[] _shade = new double[3L];

    /// <summary>
    /// La mena en (x, y, z) del mundo, a [depth] u bajo el suelo natural,
    /// donde la roca es piedra; null si es piedra lisa. [cave] (0..1) suma
    /// riqueza cerca de una cueva.
    /// </summary>
    public static DigMaterial At(long seed, double x, double y, double z, double depth, double cave = 0.0)
    {
        if (depth < MinDepth)
        {
            return null;
        }
        // Las bolsas (§15.2): las que garantizan menas en cada trozo.
        var pocket = PocketAt(seed, x, y, z, depth);
        if (pocket is not null)
        {
            return pocket;
        }
        // 0 arriba, 1 en la roca dura (12 u).
        double t = (depth - MinDepth) / 11.1;
        if (t <= 0L)
        {
            t = 0.0;
        }
        else if (t > 1L)
        {
            t = 1.0;
        }
        double rich = t + cave * 0.5;
        // Cristal: racimos (manchas del ruido alto), más arriba que el hierro.
        if (depth >= CrystalDepth)
        {
            double c = _noise(seed + 31, x * 0.55, y * 0.55, z * 0.55);
            if (c > 0.87 - 0.07 * rich)
            {
                return DigMaterial.Crystal;
            }
        }
        // Hierro: vetas finas (cerca del cero de un ruido), solo hondo.
        if (depth >= IronDepth)
        {
            double gate2 = _noise(seed + 41, x * 0.05, y * 0.05, z * 0.05);
            if (gate2 > 0.45)
            {
                double v = _noise(seed + 43, x * 0.30, y * 0.30, z * 0.30) - 0.5;
                if (System.Math.Abs(v) < 0.018 + 0.030 * rich)
                {
                    return DigMaterial.Iron;
                }
            }
        }
        // Cobre: vetas más anchas, en la mitad del mundo (por zonas).
        double gate = _noise(seed + 51, x * 0.04, y * 0.04, z * 0.04);
        if (gate > 0.5)
        {
            double v = _noise(seed + 53, x * 0.35, y * 0.35, z * 0.35) - 0.5;
            if (System.Math.Abs(v) < 0.022 + 0.035 * rich)
            {
                return DigMaterial.Copper;
            }
        }
        // Carbón (`progresion_y_automatizacion.md` §2): vetas anchas en otras
        // zonas que el cobre; después del cobre para no mover las de antes.
        double coalGate = _noise(seed + 61, x * 0.045, y * 0.045, z * 0.045);
        if (coalGate > 0.55)
        {
            double v = _noise(seed + 63, x * 0.32, y * 0.32, z * 0.32) - 0.5;
            if (System.Math.Abs(v) < 0.026 + 0.030 * rich)
            {
                return DigMaterial.Coal;
            }
        }
        return null;
    }

    /// <summary>
    /// Las bolsas de la celda (i, j, k): centro, radio y su mena según la
    /// hondura del centro, que da [depthOf] (u bajo el suelo natural). Sin
    /// mena (arriba o la tirada vacía) no se devuelve.
    /// </summary>
    public static DartList<(DigMaterial Ore, double R, double X, double Y, double Z)> PocketsOf(long seed, long i, long j, long k, System.Func<double, double, double, double> depthOf)
    {
        DartList<(DigMaterial Ore, double R, double X, double Y, double Z)> @out = new DartList<(DigMaterial Ore, double R, double X, double Y, double Z)>();
        for (long nLoop = 0; nLoop < PocketsPerCell; nLoop++)
        {
            long n = nLoop;
            double h(long salt)
            {
                return _hash(seed + 7001 + n * 13 + salt, i, j, k);
            }
            double x = (i + h(0L)) * PocketCell;
            double y = (j + h(1L)) * PocketCell;
            double z = (k + h(2L)) * PocketCell;
            double r = PocketMinRadius + (PocketMaxRadius - PocketMinRadius) * h(3L);
            var ore = PocketOre(depthOf(x, y, z), h(4L));
            if (ore is not null)
            {
                @out.Add((Ore: ore, R: r, X: x, Y: y, Z: z));
            }
        }
        return @out;
    }

    /// <summary>
    /// La mena de una bolsa con el centro a [depth] u y la tirada [roll]
    /// (0..1), según la tabla de §15.2; null si no hay.
    /// </summary>
    public static DigMaterial PocketOre(double depth, double roll)
    {
        if (depth < MinDepth)
        {
            return null;
        }
        if (depth < 2L)
        {
            return (roll < 0.7) ? (DigMaterial)(DigMaterial.Copper) : (DigMaterial)(null);
        }
        var (cu, fe, cr) = (depth < 4L) ? (0.45, 0.30, 0.15) : (0.35, 0.40, 0.20);
        if (roll < cu)
        {
            return DigMaterial.Copper;
        }
        if (roll < cu + fe)
        {
            return DigMaterial.Iron;
        }
        if (roll < cu + fe + cr)
        {
            return DigMaterial.Crystal;
        }
        return null;
    }

    /// <summary>
    /// La mena de la bolsa que tiene al punto (x, y, z), a [depth] u bajo
    /// el suelo natural; null si ninguna. La hondura del centro de cada
    /// bolsa se toma de la del punto (la diferencia de radios).
    /// </summary>
    public static DigMaterial PocketAt(long seed, double x, double y, double z, double depth)
    {
        double len = System.Math.Sqrt(x * x + y * y + z * z);
        const double reach = 0.9;
        long i0 = D.Floor(((x - reach) / PocketCell));
        long i1 = D.Floor(((x + reach) / PocketCell));
        long j0 = D.Floor(((y - reach) / PocketCell));
        long j1 = D.Floor(((y + reach) / PocketCell));
        long k0 = D.Floor(((z - reach) / PocketCell));
        long k1 = D.Floor(((z + reach) / PocketCell));
        for (long i = i0; i <= i1; i++)
        {
            for (long j = j0; j <= j1; j++)
            {
                for (long k = k0; k <= k1; k++)
                {
                    // Las de [pocketsOf], sin armar la lista: corre por vértice de
                    // cueva (`rendimiento.md` §10.21).
                    for (long n = 0; n < PocketsPerCell; n++)
                    {
                        long s = seed + 7001 + n * 13;
                        double cx = (i + _hash(s, i, j, k)) * PocketCell;
                        double cy = (j + _hash(s + 1, i, j, k)) * PocketCell;
                        double cz = (k + _hash(s + 2, i, j, k)) * PocketCell;
                        double r = PocketMinRadius + (PocketMaxRadius - PocketMinRadius) * _hash(s + 3, i, j, k);
                        double dx = x - cx;
                        double dy = y - cy;
                        double dz = z - cz;
                        if (dx * dx + dy * dy + dz * dz >= r * r)
                        {
                            continue;
                        }
                        var ore = PocketOre(depth + len - System.Math.Sqrt(cx * cx + cy * cy + cz * cz), _hash(s + 4, i, j, k));
                        if (ore is not null)
                        {
                            return ore;
                        }
                    }
                }
            }
        }
        return null;
    }

    // ── Ruido de valores 3D (0..1), suave y determinista ──────────────
    public static double _noise(long seed, double x, double y, double z)
    {
        long xi = D.Floor(x);
        long yi = D.Floor(y);
        long zi = D.Floor(z);
        double fx = _fade(x - xi);
        double fy = _fade(y - yi);
        double fz = _fade(z - zi);
        double x00 = _lerp(_hash(seed, xi, yi, zi), _hash(seed, xi + 1, yi, zi), fx);
        double x10 = _lerp(_hash(seed, xi, yi + 1, zi), _hash(seed, xi + 1, yi + 1, zi), fx);
        double x01 = _lerp(_hash(seed, xi, yi, zi + 1), _hash(seed, xi + 1, yi, zi + 1), fx);
        double x11 = _lerp(_hash(seed, xi, yi + 1, zi + 1), _hash(seed, xi + 1, yi + 1, zi + 1), fx);
        return _lerp(_lerp(x00, x10, fy), _lerp(x01, x11, fy), fz);
    }

    public static double _lerp(double a, double b, double t)
    {
        return a + (b - a) * t;
    }

    public static double _fade(double t)
    {
        return t * t * (3L - 2L * t);
    }

    /// <summary>En [0, 1), igual en todas las máquinas (enteros de 32 bits).</summary>
    public static double _hash(long seed, long x, long y, long z)
    {
        long h = (seed * 374761393 + x * 668265263 + y * 2147483647 + z * 1274126177) & 0xFFFFFFFFL;
        h = ((h ^ (D.Shr(h, 13))) * 1274126177) & 0xFFFFFFFFL;
        h = (h ^ (D.Shr(h, 16))) & 0xFFFFFFFFL;
        return h / 4294967296.0;
    }

    /// <summary>
    /// Lo que hay de verdad en (x, y, z) a [depth] u bajo el suelo natural
    /// si el perfil dice [m]: la piedra natural (no la sumada, [added]) puede
    /// ser mena; lo demás queda igual.
    /// </summary>
    public static DigMaterial Refine(long seed, DigMaterial m, bool added, double x, double y, double z, double depth, double cave = 0.0)
    {
        if ((m != DigMaterial.Stone) || added)
        {
            return m;
        }
        return At(seed, x, y, z, depth, cave: cave) ?? m;
    }

    /// <summary>
    /// La piedra de la pared de una cueva varía de tono por celda de 0,3 u
    /// (× 0,75–1,25, un poco más tibia o más fría): se lee como roca
    /// tallada y no como un gris liso (`picar.md` §15.3).
    /// </summary>
    public static (double, double, double) WallShade(double x, double y, double z)
    {
        WallShadeInto(x, y, z, _shade);
        return (_shade[0], _shade[1], _shade[2]);
    }

    public static long _mix(long h, long v, long shift)
    {
        h = ((h ^ v) * 0x9E3779B1L) & 0x3FFFFFFF;
        return h ^ (D.Shr(h, shift));
    }

    /// <summary>[wallShade] en [out], sin crear nada.</summary>
    public static void WallShadeInto(double x, double y, double z, double[] @out)
    {
        long h = _mix(0x1B873593L, D.Floor((x / 0.3)), 15L);
        h = _mix(h, D.Floor((y / 0.3)), 15L);
        h = _mix(h, D.Floor((z / 0.3)), 15L);
        double k = 0.75 + 0.5 * ((double)(h & 0xFFFF) / 0x10000);
        double warm = ((double)((D.Shr(h, 16)) & 0xFF) / 255) - 0.5;
        @out[0] = k * (1L + 0.08 * warm);
        @out[1] = k;
        @out[2] = k * (1L - 0.08 * warm);
    }

    /// <summary>
    /// Si el punto (x, y, z) de la pared de una cueva muestra la mena
    /// (igual en todas las PCs).
    /// </summary>
    public static bool WallSpeck(double x, double y, double z)
    {
        const double cell = 1.0;
        long i = D.Floor((x / cell));
        long j = D.Floor((y / cell));
        long k = D.Floor((z / cell));
        long h = _mix(_mix(_mix(0x2545F491L, i, 13L), j, 13L), k, 13L);
        // En vetas: manchones de [WallVeinCell] u con muchos puntos y, entre
        // ellos, casi ninguno (repartidos parejo se leían como confeti).
        long g = _mix(_mix(_mix(0x5BD1E995L, D.Floor(x / WallVeinCell), 13L), D.Floor(y / WallVeinCell), 13L), D.Floor(z / WallVeinCell), 13L);
        if (((double)(h & 0xFF) / 256) >= ((double)(g & 0xFF) / 256 < WallVeinShare ? WallSpeckOdds : WallSpeckLone))
        {
            return false;
        }
        // El lugar del punto: en el medio de la celda (0,35–0,65 de cada
        // lado), así dos puntos nunca quedan a menos de 0,7 u.
        double dx = x - _speckAt(i, D.Shr(h, 8));
        double dy = y - _speckAt(j, D.Shr(h, 18));
        h = (h * 0x85EBCA6BL) & 0x3FFFFFFF;
        double dz = z - _speckAt(k, D.Shr(h, 7));
        return dx * dx + dy * dy + dz * dz < WallSpeckRadius * WallSpeckRadius;
    }

    public static double _speckAt(long c, long bits)
    {
        return (c + 0.35 + ((0.3 * (bits & 0x3FF)) / 1023L)) * WallSpeckCell;
    }

    /// <summary>Cuánto de la piedra es mena en una muestra (para pruebas y ajustes).</summary>
    public static double Share(long seed, DigMaterial m, double depth, long samples = 4000)
    {
        long n = 0;
        var r = new DartRandom(seed);
        for (long k = 0; k < samples; k++)
        {
            double x = r.NextDouble() * 400L;
            double y = 12500L + r.NextDouble() * 40L;
            double z = r.NextDouble() * 400L;
            if (At(seed, x, y, z, depth) == m)
            {
                n++;
            }
        }
        return (double)n / samples;
    }
}
