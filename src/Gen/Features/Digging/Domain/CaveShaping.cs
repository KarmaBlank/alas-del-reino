// Traducido de features/digging/domain/cave_shaping.dart.
#nullable disable
namespace Worldloom.Features.Digging.Domain;


/// <summary>
/// La capa de irregularidad común de las cuevas v3 (`cuevas_v3.md` §4.3):
/// piezas exactas (o casi) que usan todas las galerías, el cañón y las
/// salas. Todo SDF: negativo en el aire, |∇| ≈ 1.
/// Un serpenteo: suma de senos de costado sobre un eje recto. Analítico, así
/// que el punto más cercano sale exacto por Newton (con estas curvaturas la
/// distancia de primer orden no alcanza).
/// </summary>
public partial class Meander
{
    /// <summary>(número de onda, amplitud, fase).</summary>
    public readonly DartList<(double Amp, double K, double Phase)> Waves;

    public Meander(DartList<(double Amp, double K, double Phase)> waves)
    {
        this.Waves = waves;
    }

    /// <summary>
    /// Corrimiento de costado y sus dos derivadas a [a] (más [shift] a lo
    /// largo, para la migración del cañón).
    /// </summary>
    public (double, double, double) Eval(double a, double shift = 0.0)
    {
        double f = 0.0;
        double f1 = 0.0;
        double f2 = 0.0;
        foreach ((double Amp, double K, double Phase) w in Waves)
        {
            double x = w.K * (a + shift) + w.Phase;
            double sn = System.Math.Sin(x);
            double cs = System.Math.Cos(x);
            f += w.Amp * sn;
            f1 += w.Amp * w.K * cs;
            f2 -= w.Amp * w.K * w.K * sn;
        }
        return (f, f1, f2);
    }

    /// <summary>La curvatura más grande posible (1/u).</summary>
    public double MaxCurvature
    {
        get => Waves.Fold(0.0, (double s, (double Amp, double K, double Phase) w) => s + w.Amp * w.K * w.K);
    }

    /// <summary>
    /// El punto de la curva más cercano a (a, b): su distancia de costado con
    /// signo (+ a la izquierda de la curva) y dónde cae a lo largo. [extra]
    /// suma otra curva (f, f′, f″) a la propia (el cañón sobre la galería).
    /// [start]: desde dónde arranca Newton (por defecto [a]); una curva
    /// parecida ya resuelta ahorra pasos.
    /// </summary>
    public static (double Along, double Lateral) Nearest(double a, double b, System.Func<double, (double, double, double)> curve, double? start = default)
    {
        double x = start ?? a;
        for (long i = 0; i < 6; i++)
        {
            var (f2, f12, f22) = curve(x);
            double g1 = (x - a) + (f2 - b) * f12;
            double g2 = 1L + f12 * f12 + (f2 - b) * f22;
            double step = (g2 > 0.2) ? g1 / g2 : D.Sign(g1) * 0.5;
            x -= D.Clamp((double)step, -1.5, 1.5);
            if (System.Math.Abs(step) < 1e-4)
            {
                break;
            }
        }
        var (f, f1, _) = curve(x);
        double dx = a - x;
        double dy = b - f;
        double d = System.Math.Sqrt(dx * dx + dy * dy);
        double sign = ((dy - f1 * dx) < 0L) ? -1.0 : 1.0;
        return (Along: x, Lateral: sign * d);
    }
}

/// <summary>
/// Roca quebrada por planos de Voronoi (`cuevas_v3.md` §4.3): en celdas de
/// [scales] u, cada celda cerca de una pared define un plano de fractura
/// (la normal de la pared ± 25°, con sesgo hacia los planos de [bias]: el
/// estrato y las diaclasas) y una losa convexa de roca que sobresale de la
/// pared (o, en las que se retraen, un hueco que se mete en ella).
///
/// Cada losa es un max de distancias a planos (1-Lipschitz, |∇| = 1), y
/// se compone con max (roca) y min (hueco): el SDF sigue sano y da caras
/// planas y aristas vivas, como roca partida. Cada punto mira solo las
/// 2 × 2 × 2 celdas cuyos centros lo rodean, por escala.
/// </summary>
public partial class FacetRock
{
    /// <summary>
    /// Lo más hondo que un hueco baja la pared de base (u): el frente
    /// (≤ 0,45 de la celda grande) más el giro de 25° por el semilado
    /// (≤ 0,65 celdas), con la celda de 2,5 u.
    /// </summary>
    public const double MaxRecessDrop = 1.9;
    /// <summary>Lo más que una losa de roca sale de la pared (su tope, [_Facet.lim]).</summary>
    public const double MaxSlabRise = 0.6;
    public const double _maxTilt = 0.4363323129985824;
    public const double _roofTilt = 0.13962634015954636;
    public const double _canyonTilt = 0.20943951023931953;
    public readonly long Seed;
    /// <summary>El SDF sin facetas (negativo en el aire).</summary>
    public readonly System.Func<double, double, double, double> Base;
    /// <summary>
    /// Qué superficie es el punto (en la superficie): pared, pared de cañón
    /// (solo la escala grande: con las dos quedaba demasiado quebrada),
    /// techo (facetas suaves) o nada (piso de sedimento, bloques).
    /// </summary>
    public readonly System.Func<double, double, double, FacetKind> KindOf;
    /// <summary>
    /// Si hay una diaclasa cerca del punto: en el techo, ahí se desprende
    /// un bloque (un hueco) en vez de una faceta suave.
    /// </summary>
    public readonly System.Func<double, double, double, bool> NearJoint;
    /// <summary>
    /// Las normales preferidas de los planos de fractura (unitarias): el
    /// estrato y los polos de las familias de diaclasas.
    /// </summary>
    public readonly DartList<(double, double, double)> Bias;
    public readonly DartList<double> Scales;
    public readonly DartList<double> RecessShare;
    public readonly DartMap<long, Facet> _cells = new DartMap<long, Facet>();
    private DartList<Facet> _bufferLate;
    private bool _bufferLateSet;
    public DartList<Facet> _buffer
    {
        get
        {
            if (!_bufferLateSet) { _bufferLate = DartList<Facet>.Filled(8 * Scales.Length, null); _bufferLateSet = true; }
            return _bufferLate;
        }
        set { _bufferLate = value; _bufferLateSet = true; }
    }
    public bool _busy = false;

    public FacetRock(long seed, System.Func<double, double, double, double> @base, System.Func<double, double, double, FacetKind> kindOf, DartList<(double, double, double)> bias, System.Func<double, double, double, bool> nearJoint = null, DartList<double> scales = null, DartList<double> recessShare = null)
    {
        scales ??= DartList<double>.Unmodifiable(new double[] { 2.5, 0.8 });
        recessShare ??= DartList<double>.Unmodifiable(new double[] { 0.45, 0.2 });
        this.Seed = seed;
        this.Base = @base;
        this.KindOf = kindOf;
        this.Bias = bias;
        this.NearJoint = nearJoint;
        this.Scales = scales;
        this.RecessShare = recessShare;
    }

    /// <summary>
    /// Cuánto puede cambiar el SDF por las facetas: más lejos de la pared
    /// que esto no se miran las celdas.
    /// </summary>
    public double Reach
    {
        get => D.R(Scales.First) * 1.2;
    }

    /// <summary>Cuántas celdas se armaron (para medir).</summary>
    public long CellCount
    {
        get => _cells.Length;
    }

    /// <summary>
    /// El SDF facetado a partir del de base [d] en (x, y, z), y si ganó una
    /// faceta (entonces es pared).
    /// </summary>
    public (double Distance, bool Facet) Apply(double x, double y, double z, double d)
    {
        if (System.Math.Abs(d) > Reach)
        {
            return (Distance: d, Facet: false);
        }
        // Las celdas en un búfer fijo (sin armar una lista por punto). Armar
        // una celda puede volver a entrar acá (una cerradura mira su galería
        // facetada): entonces, una lista propia, o pisaría la de afuera.
        bool outer = _busy;
        DartList<Facet> cells = outer ? DartList<Facet>.Filled(8 * Scales.Length, null) : _buffer;
        _busy = true;
        long count = 0;
        for (long si = 0; si < Scales.Length; si++)
        {
            double sc = Scales[si];
            // Una losa no llega más lejos que 1,2 veces su celda de la pared.
            if (System.Math.Abs(d) > sc * 1.2)
            {
                continue;
            }
            double u = (x / sc) - 0.5;
            double v = (y / sc) - 0.5;
            double w = (z / sc) - 0.5;
            long i0 = D.Floor(u);
            long j0 = D.Floor(v);
            long k0 = D.Floor(w);
            for (long c = 0; c < 8; c++)
            {
                var f = _cell(si, i0 + (c & 1), j0 + ((D.Shr(c, 1)) & 1), k0 + (D.Shr(c, 2)));
                if (f is not null)
                {
                    cells[count++] = f;
                }
            }
        }
        // Primero los huecos; después las losas de roca, con el tope medido
        // sobre la pared de base. Al revés, un hueco cortaba una losa y le
        // dejaba astillas sueltas en el aire.
        double rock = d;
        for (long c = 0; c < count; c++)
        {
            var f = cells[c];
            if (!f.Recess)
            {
                continue;
            }
            double e = f.Distance(x, y, z);
            if (e < rock)
            {
                rock = e;
            }
        }
        for (long c = 0; c < count; c++)
        {
            var f = cells[c];
            if (f.Recess)
            {
                continue;
            }
            // La losa solo pone roca hasta [_Facet.lim] u sobre la pared de base
            // (si no, una losa de un borde convexo, el labio, tapaba una ranura
            // entera) y sobre su propia pared: una losa girada y ancha cuelga
            // hasta 0,75 u en una punta, y esa punta, cerca de otra superficie
            // (el piso, un bloque), quedaba suelta en el aire. min de
            // 1-Lipschitz: sigue sano.
            double term = System.Math.Min(-f.Distance(x, y, z), System.Math.Min(d, f.InWall(x, y, z)) + f.Lim);
            if (term > rock)
            {
                rock = term;
            }
        }
        _busy = outer;
        double @out = rock;
        return (Distance: @out, Facet: @out != d);
    }

    public Facet _cell(long si, long i, long j, long k)
    {
        // 1 + 3 × 20 bits: entra en un entero chico de la VM (con 21 bits
        // por eje pasaba de 63 y cada clave era un entero en caja, lento). Las
        // celdas van de −16 000 a 16 000 por eje (radio 12 500 / 0,8 u).
        long key = (D.Shl(((D.Shl(((D.Shl(si, 20)) | (i & 0xFFFFF)), 20)) | (j & 0xFFFFF)), 20)) | (k & 0xFFFFF);
        var hit = _cells[key];
        if ((hit is not null) || _cells.ContainsKey(key))
        {
            return hit;
        }
        var f = _build(si, i, j, k);
        _cells[key] = f;
        return f;
    }

    public Facet _build(long si, long i, long j, long k)
    {
        double sc = Scales[si];
        long h = CaveShapingLib._mix(CaveShapingLib._mix(CaveShapingLib._mix(CaveShapingLib._mix(Seed, si + 1), i), j), k);
        double next()
        {
            h = CaveShapingLib._mix(h, 0x9E37L);
            return (double)(h & 0xFFFFF) / 0x100000;
        }
        // El centro, corrido dentro de la celda.
        double cx = (i + 0.5 + (next() - 0.5) * 0.3) * sc;
        double cy = (j + 0.5 + (next() - 0.5) * 0.3) * sc;
        double cz = (k + 0.5 + (next() - 0.5) * 0.3) * sc;
        double d0 = Base(cx, cy, cz);
        if (System.Math.Abs(d0) > 0.3 * sc)
        {
            return null;
        }
        // La normal de la pared (hacia la roca) y el punto de la superficie.
        const double e = 0.05;
        double gx = Base(cx + e, cy, cz) - Base(cx - e, cy, cz);
        double gy = Base(cx, cy + e, cz) - Base(cx, cy - e, cz);
        double gz = Base(cx, cy, cz + e) - Base(cx, cy, cz - e);
        double gl = System.Math.Sqrt(gx * gx + gy * gy + gz * gz);
        if (gl < 1e-6)
        {
            return null;
        }
        gx /= gl;
        gy /= gl;
        gz /= gl;
        double px = cx - gx * d0;
        double py = cy - gy * d0;
        double pz = cz - gz * d0;
        var kind = KindOf(px, py, pz);
        if (kind == FacetKind.None)
        {
            return null;
        }
        // El cañón y lo de afuera, solo la escala grande.
        if (((kind == FacetKind.Canyon) || (kind == FacetKind.Outdoor)) && si > 0)
        {
            return null;
        }
        bool roof = kind == FacetKind.Roof;
        // En el techo, solo la escala grande y con giro chico: sigue plano.
        if (roof && si > 0)
        {
            return null;
        }
        bool canyon = kind == FacetKind.Canyon;
        double maxTilt = roof ? _roofTilt : canyon ? _canyonTilt : _maxTilt;
        // La normal de la faceta (hacia el aire): la de la pared girada hasta
        // 25°, primero hacia un plano preferido y después un poco al azar.
        (double, double, double) m = (-gx, -gy, -gz);
        (double, double, double) b = Bias[D.Mod(D.Floor((next() * Bias.Length)), Bias.Length)];
        if (CaveShapingLib._dot(b, m) < 0L)
        {
            b = (-b.Item1, -b.Item2, -b.Item3);
        }
        m = CaveShapingLib._towards(m, b, (0.25 + 0.75 * next()) * maxTilt);
        (double, double, double) r = CaveShapingLib._unit((next() - 0.5, next() - 0.5, next() - 0.5));
        double tilt = maxTilt - CaveShapingLib._angle(m, (-gx, -gy, -gz));
        if (tilt > 0L)
        {
            m = CaveShapingLib._towards(m, r, next() * System.Math.Min(tilt, 0.2));
        }
        // Dos direcciones de costado, giradas al azar alrededor de m.
        (double, double, double) @ref = (System.Math.Abs(m.Item3) < 0.9) ? (0.0, 0.0, 1.0) : (1.0, 0.0, 0.0);
        (double, double, double) t1 = CaveShapingLib._unit(CaveShapingLib._cross(m, @ref));
        (double, double, double) t2 = CaveShapingLib._cross(m, t1);
        // En el techo se desprende un bloque solo junto a una diaclasa.
        bool recess = roof ? ((NearJoint is { } t1_ ? t1_(px, py, pz) : default(bool?)) ?? false) && next() < 0.6 : next() < (canyon ? 0.6 : (kind == FacetKind.Outdoor) ? CaveShapingLib.OutdoorRecess : RecessShare[si]);
        // Semilados de 0,5–0,65 celdas: las losas vecinas se pisan y sus
        // planos se cortan en aristas (como la roca partida), en vez de quedar
        // como baldosas sueltas pegadas a la pared.
        double half1 = sc * (0.5 + 0.15 * next());
        double half2 = sc * (0.5 + 0.15 * next());
        double backDepth = sc * 0.5;
        // Un hueco solo donde detrás hay roca maciza en toda su cara de atrás
        // (las 4 esquinas y el medio): si no, atravesaba una aleta delgada (el
        // encuentro de la sala con el tubo) y le dejaba un pedazo suelto.
        if (recess)
        {
            // En la escala chica (huecos ≤ 0,36 u) alcanza con el medio.
            foreach (var it2_ in (si == 0) ? CaveShapingLib._backProbe : CaveShapingLib._backCenter)
            {
                long k1 = it2_.Item1;
                long k2 = it2_.Item2;
                double bx = px - m.Item1 * backDepth + (t1.Item1 * k1 * half1 + t2.Item1 * k2 * half2);
                double by = py - m.Item2 * backDepth + (t1.Item2 * k1 * half1 + t2.Item2 * k2 * half2);
                double bz = pz - m.Item3 * backDepth + (t1.Item3 * k1 * half1 + t2.Item3 * k2 * half2);
                if (Base(bx, by, bz) < 0.15)
                {
                    recess = false;
                    break;
                }
            }
        }
        // Losa de roca: el frente sobresale 0,05–0,18 de la celda (en el
        // techo, 0–0,06); hueco: el fondo se mete 0,15–0,45 (en el techo, el
        // bloque que se cayó: 0,15–0,3).
        // En el cañón (angosto: 0,8–2 u) la losa queda un poco atrás de la
        // pared y con giro ≤ 12°: sobresale ≤ 0,1 u y no cierra la ranura.
        double front = recess ? -System.Math.Min(sc * (roof ? 0.15 + 0.15 * next() : 0.15 + 0.3 * next()), backDepth - 0.1) : canyon ? (-sc) * 0.1 : sc * (roof ? 0.06 * next() : 0.05 + 0.13 * next());
        // Lo más que sobresale: el frente más el giro por el semilado.
        double lean = System.Math.Tan(CaveShapingLib._angle(m, (-gx, -gy, -gz)));
        double lim = System.Math.Max(front, 0.0) + System.Math.Max(half1, half2) * lean + 0.05;
        // Lo hondo de una losa de roca: hasta tocar la pared de base debajo de
        // sus 4 esquinas. Donde la pared se aleja del plano (un pozo en el
        // piso, un borde), una losa de 0,3 celdas quedaba como una lámina
        // suelta en el aire sobre el hueco. Hasta una celda.
        double depth = sc * 0.3;
        if (!recess)
        {
            foreach (var it3_ in CaveShapingLib._corners)
            {
                long k1 = it3_.Item1;
                long k2 = it3_.Item2;
                double dc = Base(px + t1.Item1 * k1 * half1 + t2.Item1 * k2 * half2, py + t1.Item2 * k1 * half1 + t2.Item2 * k2 * half2, pz + t1.Item3 * k1 * half1 + t2.Item3 * k2 * half2);
                if (dc < 0L)
                {
                    depth = System.Math.Max(depth, (-1.5) * dc + 0.15);
                }
            }
            depth = System.Math.Min(depth, sc);
        }
        // Una losa chica cuyo centro cae adentro de un hueco grande no va: se
        // apoyaba en la pared que el hueco se comió y quedaba como una aleta
        // suelta en el aire. Entera o nada (cortarla en el borde del hueco
        // dejaba astillas).
        if (si > 0 && (!recess))
        {
            double big = D.R(Scales.First);
            double u = (px / big) - 0.5;
            double v = (py / big) - 0.5;
            double w = (pz / big) - 0.5;
            long i0 = D.Floor(u);
            long j0 = D.Floor(v);
            long k0 = D.Floor(w);
            for (long c = 0; c < 8; c++)
            {
                var f = _cell(0L, i0 + (c & 1), j0 + ((D.Shr(c, 1)) & 1), k0 + (D.Shr(c, 2)));
                if ((f is not null) && f.Recess && f.Distance(px, py, pz) < 0L)
                {
                    return null;
                }
            }
        }
        return new Facet((px, py, pz), m, t1, t2, half1, half2, front, depth, recess, canyon ? System.Math.Min(lim, 0.12) : System.Math.Min(lim, 0.6), (gx, gy, gz));
    }
}

/// <summary>
/// Las facetas de cada superficie. [outdoor]: las caras de afuera (el
/// acantilado, el resalte de la grieta, el pozo de la dolina): solo la
/// escala grande y pocos huecos, para que se lean las capas y las losas
/// grandes y no un granulado de astillas oscuras (estilo Wind Waker).
/// </summary>
public sealed partial class FacetKind : DartEnum
{
    public static readonly FacetKind None = new("none", 0);
    public static readonly FacetKind Wall = new("wall", 1);
    public static readonly FacetKind Canyon = new("canyon", 2);
    public static readonly FacetKind Roof = new("roof", 3);
    public static readonly FacetKind Outdoor = new("outdoor", 4);

    public static readonly DartList<FacetKind> Values = DartList<FacetKind>.Unmodifiable(new FacetKind[] { None, Wall, Canyon, Roof, Outdoor });

    private FacetKind(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

public partial class Facet
{
    /// <summary>[wall]: la normal de la pared de base donde se apoya (hacia la roca).</summary>
    public readonly (double, double, double) C;
    /// <summary>[wall]: la normal de la pared de base donde se apoya (hacia la roca).</summary>
    public readonly (double, double, double) M;
    /// <summary>[wall]: la normal de la pared de base donde se apoya (hacia la roca).</summary>
    public readonly (double, double, double) T1;
    /// <summary>[wall]: la normal de la pared de base donde se apoya (hacia la roca).</summary>
    public readonly (double, double, double) T2;
    /// <summary>[wall]: la normal de la pared de base donde se apoya (hacia la roca).</summary>
    public readonly (double, double, double) Wall;
    public readonly double Half1;
    public readonly double Half2;
    public readonly double Front;
    public readonly double Depth;
    /// <summary>Lo más que la losa de roca puede subir el SDF sobre la pared de base.</summary>
    public readonly double Lim;
    public readonly bool Recess;

    public Facet((double, double, double) c, (double, double, double) m, (double, double, double) t1, (double, double, double) t2, double half1, double half2, double front, double depth, bool recess, double lim, (double, double, double) wall)
    {
        this.C = c;
        this.M = m;
        this.T1 = t1;
        this.T2 = t2;
        this.Half1 = half1;
        this.Half2 = half2;
        this.Front = front;
        this.Depth = depth;
        this.Recess = recess;
        this.Lim = lim;
        this.Wall = wall;
    }

    /// <summary>
    /// Cuánto adentro de su propia pared (el plano de base por [c]) está el
    /// punto: positivo en la roca.
    /// </summary>
    public double InWall(double x, double y, double z)
    {
        return (x - C.Item1) * Wall.Item1 + (y - C.Item2) * Wall.Item2 + (z - C.Item3) * Wall.Item3;
    }

    /// <summary>
    /// La distancia (positiva afuera) a la losa: roca detrás del plano del
    /// frente; hueco delante del plano del fondo. Max de planos.
    /// </summary>
    public double Distance(double x, double y, double z)
    {
        double dx = x - C.Item1;
        double dy = y - C.Item2;
        double dz = z - C.Item3;
        double a = dx * M.Item1 + dy * M.Item2 + dz * M.Item3;
        double s1 = System.Math.Abs((dx * T1.Item1 + dy * T1.Item2 + dz * T1.Item3)) - Half1;
        double s2 = System.Math.Abs((dx * T2.Item1 + dy * T2.Item2 + dz * T2.Item3)) - Half2;
        double along = Recess ? System.Math.Max(Front - a, a - Depth) : System.Math.Max(a - Front, (-a) - Depth);
        return System.Math.Max(along, System.Math.Max(s1, s2));
    }
}
public static partial class CaveShapingLib
{
    /// <summary>Qué faceta lleva una superficie ([FacetRock.kindOf]).</summary>
    public static readonly DartList<(long, long)> _backProbe = DartList<(long, long)>.Unmodifiable(new (long, long)[]
    {
        (0L, 0L),
        (1L, 1L),
        (1L, -1L),
        (-1L, 1L),
        (-1L, -1L),
    });
    public static readonly DartList<(long, long)> _backCenter = DartList<(long, long)>.Unmodifiable(new (long, long)[] { (0L, 0L) });
    public static readonly DartList<(long, long)> _corners = DartList<(long, long)>.Unmodifiable(new (long, long)[] { (1L, 1L), (1L, -1L), (-1L, 1L), (-1L, -1L) });
    /// <summary>La parte de huecos en las caras de afuera.</summary>
    public const double OutdoorRecess = 0.15;

    /// <summary>
    /// El SDF exacto de un rectángulo de esquinas redondas en el plano de la
    /// sección: [s] de costado (≥ 0), [t] en vertical; semiancho [halfW], de
    /// [bottom] a [top], radio [rTop] en las esquinas de arriba y [rBottom] en
    /// las de abajo.
    /// </summary>
    public static double RoundRect(double s, double t, double halfW, double bottom, double top, double rTop, double rBottom)
    {
        double mid = 0.5 * (bottom + top);
        double halfH = 0.5 * (top - bottom);
        double cap = 0.95 * System.Math.Min(halfW, halfH);
        double r = System.Math.Min((t > mid) ? rTop : rBottom, cap);
        double qx = s - halfW + r;
        double qy = System.Math.Abs((t - mid)) - halfH + r;
        double ox = System.Math.Max(qx, 0.0);
        double oy = System.Math.Max(qy, 0.0);
        return System.Math.Min(System.Math.Max(qx, qy), 0.0) + System.Math.Sqrt(ox * ox + oy * oy) - r;
    }

    /// <summary>
    /// Extruir un SDF de sección [d] a lo largo, con tapas planas: [over] es
    /// cuánto se pasa de la punta (negativo adentro).
    /// </summary>
    public static double CapEnds(double d, double over)
    {
        double ox = System.Math.Max(d, 0.0);
        double oy = System.Math.Max(over, 0.0);
        return System.Math.Min(System.Math.Max(d, over), 0.0) + System.Math.Sqrt(ox * ox + oy * oy);
    }

    public static long _mix(long a, long b)
    {
        long h = (a * 0x2C1B3C6D + b * 0x297A2D39) & 0x7FFFFFFF;
        h ^= D.Shr(h, 15);
        h = (h * 0x2C1B3C6D) & 0x7FFFFFFF;
        h ^= D.Shr(h, 13);
        return h;
    }

    public static double _dot((double, double, double) a, (double, double, double) b)
    {
        return a.Item1 * b.Item1 + a.Item2 * b.Item2 + a.Item3 * b.Item3;
    }

    public static (double, double, double) _cross((double, double, double) a, (double, double, double) b)
    {
        return (a.Item2 * b.Item3 - a.Item3 * b.Item2, a.Item3 * b.Item1 - a.Item1 * b.Item3, a.Item1 * b.Item2 - a.Item2 * b.Item1);
    }

    public static (double, double, double) _unit((double, double, double) a)
    {
        double l = System.Math.Sqrt(CaveShapingLib._dot(a, a));
        return (l < 1e-9) ? (0.0, 0.0, 1.0) : (a.Item1 / l, a.Item2 / l, a.Item3 / l);
    }

    public static double _angle((double, double, double) a, (double, double, double) b)
    {
        return System.Math.Acos(D.Clamp((double)CaveShapingLib._dot(a, b), -1.0, 1.0));
    }

    /// <summary>Gira [a] hacia [b] hasta [max] radianes (sin pasarse de [b]).</summary>
    public static (double, double, double) _towards((double, double, double) a, (double, double, double) b, double max)
    {
        double ang = CaveShapingLib._angle(a, b);
        if (ang < 1e-6)
        {
            return a;
        }
        double t = System.Math.Min(max, ang);
        // Componente de b ⟂ a.
        double k = CaveShapingLib._dot(a, b);
        (double, double, double) p = CaveShapingLib._unit((b.Item1 - a.Item1 * k, b.Item2 - a.Item2 * k, b.Item3 - a.Item3 * k));
        double c = System.Math.Cos(t);
        double s = System.Math.Sin(t);
        return CaveShapingLib._unit((a.Item1 * c + p.Item1 * s, a.Item2 * c + p.Item2 * s, a.Item3 * c + p.Item3 * s));
    }
}
