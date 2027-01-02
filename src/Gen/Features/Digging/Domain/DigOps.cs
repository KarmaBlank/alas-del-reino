// Traducido de features/digging/domain/dig_ops.dart.
#nullable disable
namespace Worldloom.Features.Digging.Domain;


/// <summary>
/// Qué hace una operación (`picar.md` §2). El índice es el código que se
/// guarda: no reordenar. [flatCut] aplana sin rellenar (no alcanzó la
/// tierra, §1.1). [carve] es el golpe del pico desde 2026-12-09: saca una
/// esfera entera (`min`), así cada golpe ahonda lo mismo a cualquier
/// hondura; [dig] (resta suave) queda para los mundos guardados antes y
/// para el agua de celdas.
///
/// [window]: una entrada de las cuevas de ruido (`cuevas_v2.md` §13.7).
/// No cambia la densidad (el hueco lo abre `CaveField.topAt`): marca los
/// trozos que se mallan desde el suelo, con el terreno hundido.
/// </summary>
public sealed partial class DigOpKind : DartEnum
{
    public static readonly DigOpKind Dig = new("dig", 0);
    public static readonly DigOpKind Add = new("add", 1);
    public static readonly DigOpKind Flat = new("flat", 2);
    public static readonly DigOpKind FlatCut = new("flatCut", 3);
    public static readonly DigOpKind Carve = new("carve", 4);
    public static readonly DigOpKind Window = new("window", 5);

    public static readonly DartList<DigOpKind> Values = DartList<DigOpKind>.Unmodifiable(new DigOpKind[] { Dig, Add, Flat, FlatCut, Carve, Window });

    private DigOpKind(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>
/// Una operación sobre la densidad del suelo (`picar.md` §2): cavar o
/// sumar una esfera, o aplanar al plano [plane] (un radio). Dart puro; es
/// lo único que se guarda y se manda (nunca la malla).
/// </summary>
public partial class DigOp
{
    /// <summary>
    /// Desde este radio un [carve] es de una cueva de la semilla (el pico
    /// saca 0,25 u).
    /// </summary>
    public const double NaturalRadius = 1.0;
    public readonly DigOpKind Kind;
    public readonly double X;
    public readonly double Y;
    public readonly double Z;
    public readonly double Radius;
    public readonly double Amount;
    public readonly double Plane;
    public readonly DigMaterial Material;

    public DigOp(DigOpKind kind, double x, double y, double z, double radius, double amount, DigMaterial material = null, double plane = 0.0)
    {
        material ??= DigMaterial.Soil;
        this.Kind = kind;
        this.X = x;
        this.Y = y;
        this.Z = z;
        this.Radius = radius;
        this.Amount = amount;
        this.Material = material;
        this.Plane = plane;
    }

    /// <summary>Cavar con el pico donde miras.</summary>
    public static DigOp Dig(Vector3 c, double radius = 0.35, double amount = 0.35)
    {
        return new DigOp(DigOpKind.Dig, c.X, c.Y, c.Z, radius, amount, material: DigMaterial.Air);
    }

    /// <summary>
    /// Un golpe del pico (§2): saca la esfera de radio [radius]. Con
    /// [rise] (&lt; [radius]) saca un elipsoide aplanado: [radius] a lo ancho
    /// y [rise] de alto (a lo largo del «arriba» de su centro); va en
    /// [plane] como la proporción rise / radius (las cavernas, §15.3; lo
    /// del jugador, 0: esfera).
    /// </summary>
    public static DigOp Carve(Vector3 c, double radius = 0.25, double? rise = default)
    {
        return new DigOp(DigOpKind.Carve, c.X, c.Y, c.Z, radius, 0.0, material: DigMaterial.Air, plane: ((rise is null) || rise.Value >= radius) ? 0.0 : rise.Value / radius);
    }

    /// <summary>Sumar [m] donde miras.</summary>
    public static DigOp Add(Vector3 c, DigMaterial m, double radius = 0.35, double amount = 0.35)
    {
        return new DigOp(DigOpKind.Add, c.X, c.Y, c.Z, radius, amount, material: m);
    }

    /// <summary>
    /// Una entrada de las cuevas de ruido en [c] (sobre el suelo), de
    /// [radius] u en el plano.
    /// </summary>
    public static DigOp Window(Vector3 c, double radius)
    {
        return new DigOp(DigOpKind.Window, c.X, c.Y, c.Z, radius, 0.0, material: DigMaterial.Air);
    }

    /// <summary>
    /// Aplanar alrededor de [c] hasta el radio [plane] (el nivel). Con
    /// [fill] false solo corta (§1.1).
    /// </summary>
    public static DigOp Flat(Vector3 c, double plane, double radius = 1.0, bool fill = true)
    {
        return new DigOp(fill ? DigOpKind.Flat : DigOpKind.FlatCut, c.X, c.Y, c.Z, radius, 1.0, plane: plane);
    }

    /// <summary>Aplana (corta o rellena) hasta un plano.</summary>
    public bool Flattens
    {
        get => (Kind == DigOpKind.Flat) || (Kind == DigOpKind.FlatCut);
    }

    public Vector3 Center
    {
        get => Vector3.Create(X, Y, Z);
    }

    /// <summary>Si es un elipsoide aplanado (un [carve] con [plane] en (0, 1)).</summary>
    public bool Flattened
    {
        get => (Kind == DigOpKind.Carve) && Plane > 0L && Plane < 1L;
    }

    Gully _gully;
    /// <summary>El tramo de barranco que lleva, o null (`cuevas_v2.md` §4.2).</summary>
    public Gully Gully => Kind == DigOpKind.Carve && Gully.Is(this) ? _gully ??= Gully.Of(this) : null;
    Crag _crag;
    /// <summary>El peñasco de una boca que lleva, o null (`cuevas_v2.md` §15.11).</summary>
    public Crag Crag => Kind == DigOpKind.Carve && Crag.Is(this) ? _crag ??= Crag.Of(this) : null;
    /// <summary>Lo que alcanza hacia arriba y hacia abajo del centro.</summary>
    public double Tall => Gully?.Tall ?? Radius;

    /// <summary>Medio alto del hueco: [radius] o, aplanado, radius × plane.</summary>
    public double Rise
    {
        get => Flattened ? Radius * Plane : Radius;
    }

    /// <summary>
    /// Cuánto baja (o sube) la pared desde el centro a la distancia
    /// horizontal [rho] del eje: √(R² − ρ²) en la esfera.
    /// </summary>
    public double Drop(double rho)
    {
        double q = rho / Radius;
        return Rise * System.Math.Sqrt(System.Math.Max(0.0, 1L - q * q));
    }

    /// <summary>
    /// Distancia con signo al hueco de un [carve] (&gt; 0 afuera). Aplanado,
    /// la aproximación de un elipsoide (k0 (k0 − 1) / k1): exacta en la
    /// pared, que es lo que mira la malla.
    /// </summary>
    public double CarveDistance(double px, double py, double pz)
    {
        double dx = px - X;
        double dy = py - Y;
        double dz = pz - Z;
        double d2 = dx * dx + dy * dy + dz * dz;
        if (!Flattened)
        {
            return System.Math.Sqrt(d2) - Radius;
        }
        double n = System.Math.Sqrt(X * X + Y * Y + Z * Z);
        double v = (dx * X + dy * Y + dz * Z) / n;
        double h2 = System.Math.Max(0.0, d2 - v * v);
        double a2 = Radius * Radius;
        double b = Radius * Plane;
        double b2 = b * b;
        double k0 = System.Math.Sqrt((h2 / a2) + ((v * v) / b2));
        double k1 = System.Math.Sqrt((h2 / (a2 * a2)) + ((v * v) / (b2 * b2)));
        if (k1 < 1e-12)
        {
            return -b;
        }
        return (k0 * (k0 - 1L)) / k1;
    }

    /// <summary>
    /// Peso de la esfera en (px, py, pz): `(1 − (d/R)²)²`, 0 afuera.
    /// Aplanar usa una meseta (1 en la mitad de adentro, `picar.md` §2).
    /// </summary>
    public double Weight(double px, double py, double pz)
    {
        if (Kind == DigOpKind.Window)
        {
            return 0.0;
        }
        double dx = px - X;
        double dy = py - Y;
        double dz = pz - Z;
        double q = (dx * dx + dy * dy + dz * dz) / (Radius * Radius);
        if (q >= 1L)
        {
            return 0.0;
        }
        if (Flattens)
        {
            double s2 = System.Math.Min(1.0, 2L * (1L - System.Math.Sqrt(q)));
            return s2 * s2 * (3L - 2L * s2);
        }
        double s = 1L - q;
        return s * s;
    }

    /// <summary>
    /// Aplica la operación a la densidad [f] en el punto (px, py, pz) a
    /// distancia [len] del centro del planeta.
    /// </summary>
    public double Apply(double f, double px, double py, double pz, double len)
    {
        if (Kind == DigOpKind.Carve)
        {
            // La distancia con signo a la esfera (> 0 afuera): el suelo queda
            // con la menor. Un poco más allá del radio también, para que la
            // malla corte el borde donde va.
            double dx = px - X;
            double dy = py - Y;
            double dz = pz - Z;
            double d2 = dx * dx + dy * dy + dz * dz;
            double reach = Radius + VoxelGrid.Layer;
            if (d2 >= reach * reach)
            {
                return f;
            }
            if (Amount != 0 && Crag is { } crag) return crag.Apply(f, px, py, pz, len);
            if (Amount != 0 && Gully is { } gully) return System.Math.Min(f, gully.Distance(px, py, pz, len));
            double d = Flattened ? CarveDistance(px, py, pz) : System.Math.Sqrt(d2) - Radius;
            // Las cuevas (no un golpe de pico, ni los barrancos y las bocas a
            // cielo abierto, con fuerza) van con forma de roca.
            if (Radius < NaturalRadius || (Amount != 0) || (!RockShape.On))
            {
                return System.Math.Min(f, d);
            }
            if (Flattened)
            {
                return System.Math.Min(f, RockShape.Hall(d, px, py, pz, len, X, Y, Z, Rise));
            }
            return RockShape.Carve(f, px, py, pz, X, Y, Z, Radius);
        }
        double w = Weight(px, py, pz);
        if (w == 0)
        {
            return f;
        }
        switch (Kind)
        {
            case var c1_ when c1_ == DigOpKind.Dig:
                return f - Amount * w;
            case var c2_ when c2_ == DigOpKind.Add:
                return f + Amount * w;
            case var c3_ when c3_ == DigOpKind.Flat:
                return f + w * ((Plane - len) - f);
            case var c4_ when c4_ == DigOpKind.FlatCut:
                return f + w * System.Math.Min(0.0, (Plane - len) - f);
            case var c5_ when c5_ == DigOpKind.Carve:
            case var c6_ when c6_ == DigOpKind.Window:
                return f;
            default: throw new DartStateError("switch");
        }
    }

    /// <summary>`[tipo, x, y, z, R, h, material, plano]`.</summary>
    public DartList<double> ToList()
    {
        return DartList<double>.Of(new double[] { Kind.Index, X, Y, Z, Radius, Amount, Material.Index, Plane });
    }

    public static DigOp FromList(object o)
    {
        if ((!(D.IsList(o))) || D.AsList<object>(o).Length < 8)
        {
            return null;
        }
        DartList<double> v = new DartList<double>();
        foreach (var e in D.AsList<object>(o))
        {
            if (!(D.IsNum(e)))
            {
                return null;
            }
            v.Add(D.Num(e));
        }
        long k = D.ToInt(v[0]);
        long m = D.ToInt(v[6]);
        if (k < 0 || k >= DigOpKind.Values.Length)
        {
            return null;
        }
        if (m < 0 || m >= DigMaterial.Values.Length)
        {
            return null;
        }
        // Las cavernas (`picar.md` §15.3) pasan por acá hacia el isolate y
        // miden hasta ~5,4 u; lo del jugador, mucho menos; una entrada
        // (`cuevas_v2.md` §13.7), 12 u.
        long most = (k == DigOpKind.Window.Index) ? 16L : 8L;
        // Un tramo de barranco entero (§4.2).
        if (k == DigOpKind.Carve.Index && v[5] >= Gully.Mark) most = 64L;
        if (!(v[4] > 0L && v[4] < most))
        {
            return null;
        }
        return new DigOp(DigOpKind.Values[k], v[1], v[2], v[3], v[4], v[5], material: DigMaterial.Values[m], plane: v[7]);
    }

    public override bool Equals(object other)
    {
        return (other is DigOp) && (((DigOp)other).Kind == Kind) && (((DigOp)other).X == X) && (((DigOp)other).Y == Y) && (((DigOp)other).Z == Z) && (((DigOp)other).Radius == Radius) && (((DigOp)other).Amount == Amount) && (((DigOp)other).Material == Material) && (((DigOp)other).Plane == Plane);
    }

    public override int GetHashCode()
    {
        return D.Hc(DartObject.Hash(Kind, X, Y, Z, Radius, Amount, Material, Plane));
    }

    public static bool operator ==(DigOp a, DigOp b) => D.Eq(a, b);
    public static bool operator !=(DigOp a, DigOp b) => !D.Eq(a, b);
}

/// <summary>
/// Las operaciones de un mundo, en orden (`picar.md` §4): las numeradas
/// (el orden que puso el anfitrión, o el propio jugando solo) y, encima,
/// las propias pendientes de número (invitado en coop). Índice por trozo
/// de `VoxelGrid` para evaluar solo las que tocan. Dart puro.
/// </summary>
public partial class DigOps
{
    /// <summary>El pico (§2): R y alto de la esfera.</summary>
    public const double PickRadius = 0.35;
    /// <summary>El pico (§2): R y alto de la esfera.</summary>
    public const double PickAmount = 0.35;
    /// <summary>El golpe del pico desde 2026-12-09 (§2): la esfera que saca.</summary>
    public const double CarveRadius = 0.25;
    /// <summary>
    /// La roca dura (§3.1): hondura máxima bajo el suelo natural. 80 u con
    /// las cuevas v2 (`cuevas_v2.md` §2; antes 12 u).
    /// </summary>
    public const double MaxDepth = 80.0;
    /// <summary>Aplanar (§1.1): R (plano exacto en la mitad de adentro).</summary>
    public const double FlatRadius = 1.0;
    /// <summary>
    /// Lo aplanado queda con la capa de arriba del lugar hasta esta hondura
    /// bajo su superficie (§1.1).
    /// </summary>
    public const double FlatSoil = 0.3;
    /// <summary>
    /// Cuánto suelo vale un objeto al aplanar (§1.1): lo cortado da 1 y lo
    /// rellenado pide 1 por cada tanto (u³).
    /// </summary>
    public const double FlatUnit = 0.1;
    /// <summary>Columnas de margen alrededor de lo cambiado que se re-mallan (§5).</summary>
    public const long Margin = 12;
    public const long _logMax = 64;
    /// <summary>
    /// El alcance de antes de 2026-12-11 (ancho de columna nominal, que
    /// deja trozos de las salas sin mallar). Solo para medir y comparar.
    /// </summary>
    public static bool LegacyReach = false;
    /// <summary>
    /// Cuánto más allá de la esfera se quita la hierba: media diagonal de
    /// una tesela de hierba (2×2 cuadros de ~0,6 u), así ninguna brizna de
    /// una tesela que quede cae dentro de lo tocado (`picar.md` §1).
    /// </summary>
    public const double BareMargin = 0.9;
    /// <summary>Lado de las celdas del índice de [bareAt].</summary>
    public const double _bareCell = 3.0;
    /// <summary>
    /// Brizna a brizna (en el shader de la hierba): sin hierba a menos de
    /// R + esto del centro, y crece entera 0,15 u más allá (`picar.md` §1).
    /// </summary>
    public const double BladeMargin = 0.12;
    /// <summary>
    /// Cuántas operaciones recorta el shader y a qué distancia del viajero
    /// como mucho; las demás esconden la tesela entera ([bareAt]).
    /// </summary>
    public const long ShaderSlots = 16;
    public const double ShaderRange = 20.0;
    /// <summary>Cuánta roca sobre la cabeza ya es techo (u): rozar un saliente no.</summary>
    public const double ClimbRoof = 0.04;
    /// <summary>A cuánto de la pared, además del cuerpo, llegan las manos (u).</summary>
    public const double ClimbReach = 0.12;
    /// <summary>Cuántas veces se corrige el empuje de pared en un paso.</summary>
    public const long WallIterations = 3;
    /// <summary>Lo más que la pared mueve en un paso (u).</summary>
    public const double WallMaxPush = 0.3;
    /// <summary>
    /// Lo más empinada que llega la densidad de la roca (las cuevas de
    /// ruido, ~5): para descartar con una muestra lo que está lejos.
    /// </summary>
    public const double WallSteepest = 6.0;
    /// <summary>
    /// Desde cuánto bajo el suelo natural empieza a oscurecer, y en cuánto
    /// más llega a oscuro (§13).
    /// </summary>
    public const double CoverStart = 0.3;
    /// <summary>
    /// Desde cuánto bajo el suelo natural empieza a oscurecer, y en cuánto
    /// más llega a oscuro (§13).
    /// </summary>
    public const double CoverRamp = 2.5;
    /// <summary>
    /// R de la esfera equivalente a un cubito de la v1 (&gt; 0,15: los
    /// vecinos se tocan).
    /// </summary>
    public const double CellRadius = 0.16;
    /// <summary>Radio del planeta (para el ancho de las columnas).</summary>
    public readonly double PlanetRadius;
    public readonly DartList<DigOp> _done = new DartList<DigOp>();
    public readonly DartList<(string, DigOp)> _pending = new DartList<(string, DigOp)>();
    public readonly DartMap<long, DigOp> _early = new DartMap<long, DigOp>();
    public readonly DartMap<long, string> _earlyIds = new DartMap<long, string>();
    /// <summary>Trozo → índices (en [_done]) de las operaciones que lo tocan.</summary>
    public readonly DartMap<long, DartList<long>> _byChunk = new DartMap<long, DartList<long>>();
    /// <summary>
    /// Las cuevas cercanas (§13): esferas que salen de la semilla, se
    /// aplican antes que todas y no se guardan ni se mandan. [_open]: las
    /// de las bocas (las únicas que llegan a la hierba).
    /// </summary>
    public readonly DartList<DigOp> _natural = new DartList<DigOp>();
    // Por identidad: son siempre los mismos objetos (los de cada red de
    // cuevas), y el hash de 8 campos de [DigOp] hacía que armar el conjunto
    // de ~25 000 costara 8–12 ms cada vez que llegaba una región
    // (rendimiento, 2026-12-14).
    public readonly DartSet<DigOp> _naturalSet = DartHashSet<DigOp>.Identity();
    // Por identidad: son siempre los mismos objetos (los de cada red de
    // cuevas), y el hash de 8 campos de [DigOp] hacía que armar el conjunto
    // de ~25 000 costara 8–12 ms cada vez que llegaba una región
    // (rendimiento, 2026-12-14).
    public readonly DartSet<DigOp> _open = DartHashSet<DigOp>.Identity();
    /// <summary>
    /// Trozo → índices de las cuevas que lo tocan, por partes (una por red,
    /// `picar.md` §16): (dónde empieza en [_natural], su índice). Las redes
    /// llegan indexadas del isolate y se usan tal cual.
    /// </summary>
    public readonly DartList<(DartMap<long, DartList<long>> Chunks, long Start)> _naturalParts = new DartList<(DartMap<long, DartList<long>> Chunks, long Start)>();
    public long _version = 0;
    /// <summary>
    /// Qué trozos tocó cada una de las últimas [_logMax] versiones; null:
    /// todos.
    /// </summary>
    public readonly DartList<DartSet<long>> _log = new DartList<DartSet<long>>();
    public long _chunksVersion = -1;
    public DartSet<long> _chunksCache = new DartSet<long>();
    public readonly DartMap<(long, long, long), DartList<DigOp>> _bare = new DartMap<(long, long, long), DartList<DigOp>>();
    /// <summary>
    /// Si [_bare] está armado: entonces cada operación que entra o sale lo
    /// toca solo en sus celdas ([_bareAdd], [_bareRemove]); se arma entero
    /// una sola vez, al primer [bareAt] después de cargar o vaciar.
    /// </summary>
    public bool _bareLive = false;

    public DigOps(double planetRadius)
    {
        this.PlanetRadius = planetRadius;
    }

    /// <summary>
    /// Cuánto avanza el punto (x, y, z) a lo largo de la dirección [d] y el
    /// cuadrado de su distancia al eje (§6). Con la resta de vectores y no
    /// con `|c|² − (c·d)²`: a radio 12 500 y con [Vector3] de 32 bits, esa
    /// resta erraba ±20 u² y el suelo picado o aplanado se perdía al azar
    /// (la granja veía la loma natural: «Muy empinado», 2026-12-09).
    /// </summary>
    public static (double Along, double Lat2) OffAxis(double x, double y, double z, Vector3 d)
    {
        double dx = d.X;
        double dy = d.Y;
        double dz = d.Z;
        double n = System.Math.Sqrt(dx * dx + dy * dy + dz * dz);
        double ux = dx / n;
        double uy = dy / n;
        double uz = dz / n;
        double along = x * ux + y * uy + z * uz;
        double lx = x - ux * along;
        double ly = y - uy * along;
        double lz = z - uz * along;
        return (Along: along, Lat2: lx * lx + ly * ly + lz * lz);
    }

    /// <summary>
    /// El golpe del pico apuntado a [center] (0,08 u adentro de lo que
    /// miras) con el suelo natural a [natural] (un radio). Cerca de la roca
    /// dura la esfera sube lo justo para que el fondo quede en [maxDepth];
    /// null si el fondo ya está ahí (§3.1).
    /// </summary>
    public static DigOp CarveAt(Vector3 center, double natural)
    {
        double len = center.Length;
        double depth = natural - len;
        if (depth >= MaxDepth + 0.05)
        {
            return null;
        }
        if (depth + CarveRadius <= MaxDepth)
        {
            return DigOp.Carve(center);
        }
        var up = center / len;
        return DigOp.Carve(up * (natural - (MaxDepth - CarveRadius)));
    }

    /// <summary>Sube con cada cambio (para cachés).</summary>
    public long Version
    {
        get => _version;
    }

    public void _bump(DartSet<long> chunks)
    {
        _version++;
        _log.Add(chunks);
        if (_log.Length > _logMax)
        {
            _log.RemoveAt(0L);
        }
    }

    /// <summary>
    /// Los trozos que cambiaron desde la versión [since]: así quien guarda
    /// algo por trozo rehace solo esos y no los demás (`rendimiento.md`
    /// §10.8). null: todos.
    /// </summary>
    public DartSet<long> ChangedSince(long since)
    {
        long n = _version - since;
        if (n < 0 || n > _log.Length)
        {
            return null;
        }
        var @out = new DartSet<long>();
        for (long i = _log.Length - n; i < _log.Length; i++)
        {
            var c = _log[i];
            if (c is null)
            {
                return null;
            }
            @out.AddAll(c);
        }
        return @out;
    }

    /// <summary>Las numeradas, en orden.</summary>
    public DartList<DigOp> Done
    {
        get => DartList<DigOp>.Unmodifiable(_done);
    }

    public long Length
    {
        get => _done.Length;
    }

    public long PendingCount
    {
        get => _pending.Length;
    }

    public bool IsEmpty
    {
        get => _done.IsEmpty && _pending.IsEmpty && _natural.IsEmpty;
    }

    /// <summary>Las de las cuevas (§13), en orden.</summary>
    public DartList<DigOp> Natural
    {
        get => DartList<DigOp>.Unmodifiable(_natural);
    }

    /// <summary>Si [op] es de una cueva, y si es de una boca.</summary>
    public bool IsNatural(DigOp op)
    {
        return _naturalSet.Contains(op);
    }

    public bool IsOpen(DigOp op)
    {
        return _open.Contains(op);
    }

    /// <summary>
    /// Reemplaza las de las cuevas (§13): [ops] en orden y, de ellas, las
    /// que abren el suelo ([open]). [parts], si viene, es el índice por
    /// trozo de cada tramo de [ops] (una red de cuevas cada uno, armado fuera
    /// del hilo del juego, [indexByChunk]); si no, se arma aquí.
    ///
    /// Devuelve las bocas que entraron o salieron (para el pasto).
    /// </summary>
    public DartList<DigOp> SetNatural(IEnumerable<DigOp> ops, DartSet<DigOp> open = null, DartList<(DartMap<long, DartList<long>> Chunks, long Start)> parts = null)
    {
        open ??= new DartSet<DigOp>();
        var o7_ = _natural;
        o7_.Clear();
        o7_.AddAll(ops);
        var o8_ = _naturalSet;
        o8_.Clear();
        o8_.AddAll(_natural);
        var was = DartHashSet<DigOp>.Identity();
        was.AddAll(_open);
        var o9_ = _open;
        o9_.Clear();
        o9_.AddAll(open.Where(((a0) => _naturalSet.Contains(a0))));
        // El índice de [bareAt], solo con las bocas que entran y salen
        // (rendimiento, 2026-12-14: rehacerlo entero eran tirones de 40–77 ms
        // al llegar cuevas volando).
        var changed = D.Build(new DartList<DigOp>(), l10_ =>
        {
            foreach (var o in was)
            {
                if (!_open.Contains(o))
                {
                    l10_.Add(o);
                }
            }
            foreach (var o in _open)
            {
                if (!was.Contains(o))
                {
                    l10_.Add(o);
                }
            }
        });
        if (_bareLive)
        {
            foreach (var o in changed)
            {
                if (_open.Contains(o))
                {
                    _bareAdd(o);
                }
                else
                {
                    _bareRemove(o);
                }
            }
        }
        _naturalParts.Clear();
        if (parts is not null)
        {
            _naturalParts.AddAll(parts);
        }
        else if (_natural.IsNotEmpty)
        {
            _naturalParts.Add((Chunks: IndexByChunk(_natural), Start: 0L));
        }
        _bump(null);
        return changed;
    }

    /// <summary>
    /// Todas en el orden en que se aplican: las cuevas, las numeradas y
    /// las pendientes.
    /// Las del jugador (numeradas y pendientes), sin las de las cuevas.
    /// </summary>
    public IEnumerable<DigOp> Placed
    {
        get
        {
            foreach (var y_ in _done) yield return y_;
            foreach ((string, DigOp) p in _pending)
            {
                yield return p.Item2;
            }
        }
    }

    public IEnumerable<DigOp> All
    {
        get
        {
            foreach (var y_ in _natural) yield return y_;
            foreach (var y_ in _done) yield return y_;
            foreach ((string, DigOp) p in _pending)
            {
                yield return p.Item2;
            }
        }
    }

    /// <summary>
    /// Columnas que alcanza la esfera de [op] desde su columna (con
    /// holgura de 2).
    /// </summary>
    public long _reach(DigOp op)
    {
        var c = op.Center;
        long col = VoxelGrid.ColumnAt(c / c.Length);
        // Solo para comparar en la foto de la cueva (`picar.md` §5): el
        // alcance de antes, con el ancho nominal.
        if (LegacyReach)
        {
            return D.Ceil((op.Radius / VoxelGrid.ColumnWidth(PlanetRadius))) + 2;
        }
        // El ancho de ahí, un 10 % menos (la esfera cruza columnas algo más
        // angostas hacia la esquina de la cara).
        double w = VoxelGrid.LocalColumnWidth(col, PlanetRadius) * 0.9;
        return D.Ceil((op.Radius / w)) + 2;
    }

    /// <summary>
    /// Los trozos (misma cara) con alguna columna a ≤ [m] columnas de la
    /// columna [c]: el círculo que toca la esfera, no el cuadrado entero
    /// (en una sala de 4 u, ~1/5 menos trozos que mallar).
    /// </summary>
    public static DartSet<long> ChunksNear(long c, long m)
    {
        long face = VoxelGrid.FaceOfColumn(c);
        long i = VoxelGrid.IOf(c);
        long j = VoxelGrid.JOf(c);
        const long n = 16;
        const long last = 131071;
        long ci0 = D.DivInt(D.Clamp((i - m), 0L, last), n);
        long ci1 = D.DivInt(D.Clamp((i + m), 0L, last), n);
        long cj0 = D.DivInt(D.Clamp((j - m), 0L, last), n);
        long cj1 = D.DivInt(D.Clamp((j + m), 0L, last), n);
        long gap(long x, long a)
        {
            return (x < a * n) ? a * n - x : System.Math.Max(0L, x - (a * n + n - 1));
        }
        return D.Build(new DartSet<long>(), l11_ =>
        {
            for (long a = ci0; a <= ci1; a++)
            {
                for (long b = cj0; b <= cj1; b++)
                {
                    if (gap(i, a) * gap(i, a) + gap(j, b) * gap(j, b) <= m * m)
                    {
                        l11_.Add(VoxelGrid.ChunkKey(face, a, b));
                    }
                }
            }
        });
    }

    /// <summary>Los trozos cuya densidad cambia con [op].</summary>
    public DartSet<long> Touched(DigOp op)
    {
        var c = op.Center;
        double len = c.Length;
        if (len < 1e-9)
        {
            return new DartSet<long>();
        }
        return ChunksNear(VoxelGrid.ColumnAt(c / len), _reach(op));
    }

    /// <summary>
    /// Los trozos que se re-mallan por [op] (los que toca y los vecinos a
    /// [margin] columnas, `picar.md` §5).
    /// </summary>
    public DartSet<long> ShownFor(DigOp op)
    {
        var c = op.Center;
        double len = c.Length;
        if (len < 1e-9)
        {
            return new DartSet<long>();
        }
        return ChunksNear(VoxelGrid.ColumnAt(c / len), _reach(op) + Margin);
    }

    /// <summary>Trozo → índices (en [ops]) de las que lo tocan.</summary>
    public DartMap<long, DartList<long>> IndexByChunk(DartList<DigOp> ops)
    {
        var @out = new DartMap<long, DartList<long>>();
        for (long i = 0; i < ops.Length; i++)
        {
            foreach (long k in Touched(ops[i]))
            {
                (@out[k] ??= new DartList<long>()).Add(i);
            }
        }
        return @out;
    }

    /// <summary>
    /// Las operaciones (en orden) que cambian la densidad en el trozo
    /// [chunk].
    /// </summary>
    public DartList<DigOp> OpsFor(long chunk)
    {
        var idx = _byChunk[chunk];
        return D.Build(new DartList<DigOp>(), l12_ =>
        {
            foreach ((DartMap<long, DartList<long>> Chunks, long Start) p in _naturalParts)
            {
                if (p.Chunks[chunk] is var s13_ && s13_ is { } t14_ && t14_ is var nat)
                {
                    foreach (long i in nat)
                    {
                        l12_.Add(_natural[p.Start + i]);
                    }
                }
            }
            if (idx is not null)
            {
                foreach (long i in idx)
                {
                    l12_.Add(_done[i]);
                }
            }
            foreach ((string, DigOp) p in _pending)
            {
                if (Touched(p.Item2).Contains(chunk))
                {
                    l12_.Add(p.Item2);
                }
            }
        });
    }

    /// <summary>
    /// Si el trozo [chunk] tiene alguna operación (numerada o pendiente),
    /// sin armar el conjunto entero ([chunks]: ~6 ms tras cada golpe).
    /// </summary>
    public bool HasOps(long chunk)
    {
        return _byChunk.ContainsKey(chunk) || _naturalParts.Any(((DartMap<long, DartList<long>> Chunks, long Start) p) => p.Chunks.ContainsKey(chunk)) || _pending.Any(((string, DigOp) p) => Touched(p.Item2).Contains(chunk));
    }

    /// <summary>
    /// Trozos con alguna operación (numerada o pendiente).
    ///
    /// Se arma una vez por [version] (eran 2–4 ms por llamada).
    /// </summary>
    public DartSet<long> Chunks
    {
        get
        {
            if (_chunksVersion != Version)
            {
                _chunksVersion = Version;
                _chunksCache = D.Build(new DartSet<long>(), l15_ =>
                {
                    foreach ((DartMap<long, DartList<long>> Chunks, long Start) p in _naturalParts)
                    {
                        l15_.AddAll(p.Chunks.Keys);
                    }
                    l15_.AddAll(_byChunk.Keys);
                    foreach ((string, DigOp) p in _pending)
                    {
                        l15_.AddAll(Touched(p.Item2));
                    }
                });
            }
            return _chunksCache;
        }
    }

    // ── Agregar ───────────────────────────────────────────────────────
    public DartSet<long> _append(DigOp op)
    {
        long i = _done.Length;
        _done.Add(op);
        if (_bareLive)
        {
            _bareAdd(op);
        }
        var at = Touched(op);
        foreach (long k in at)
        {
            (_byChunk[k] ??= new DartList<long>()).Add(i);
        }
        return at;
    }

    /// <summary>
    /// Jugando solo o siendo el anfitrión: la agrega numerada y devuelve su
    /// índice.
    /// </summary>
    public long Push(DigOp op)
    {
        _bump(_append(op));
        return _done.Length - 1;
    }

    /// <summary>Invitado: la aplica ya, pendiente de que el anfitrión le dé número.</summary>
    public void PushPending(string id, DigOp op)
    {
        _pending.Add((id, op));
        if (_bareLive)
        {
            _bareAdd(op);
        }
        _bump(Touched(op));
    }

    /// <summary>
    /// Llegó la operación numerada [n] (con el [id] de quien la pidió, si
    /// era pendiente). Se aplican en orden de [n]: una que llega antes de
    /// tiempo espera a las que faltan; una repetida se ignora. Devuelve las
    /// que entraron (para re-mallar).
    /// </summary>
    public DartList<DigOp> Confirm(long n, DigOp op, string id = null)
    {
        if (n < _done.Length || _early.ContainsKey(n))
        {
            return new DartList<DigOp>();
        }
        _early[n] = op;
        if (id is not null)
        {
            _earlyIds[n] = id;
        }
        DartList<DigOp> added = new DartList<DigOp>();
        var at = new DartSet<long>();
        while (_early.ContainsKey(_done.Length))
        {
            long k = _done.Length;
            var o = _early.Remove(k);
            var pid = _earlyIds.Remove(k);
            if (pid is not null)
            {
                _pending.RemoveWhere(((string, DigOp) p) =>
                {
                    if (p.Item1 != pid)
                    {
                        return false;
                    }
                    if (_bareLive)
                    {
                        _bareRemove(p.Item2);
                    }
                    at.AddAll(Touched(p.Item2));
                    return true;
                });
            }
            at.AddAll(_append(o));
            added.Add(o);
        }
        if (added.IsNotEmpty)
        {
            _bump(at);
        }
        return added;
    }

    public void Clear()
    {
        _bareLive = false;
        _done.Clear();
        _pending.Clear();
        _early.Clear();
        _earlyIds.Clear();
        _byChunk.Clear();
        _natural.Clear();
        _naturalSet.Clear();
        _open.Clear();
        _naturalParts.Clear();
        _bump(null);
    }

    public void _bareCells(DigOp op, System.Action<(long, long, long)> f)
    {
        double m = op.Radius + BareMargin;
        var (x0, y0, z0) = _bareKey(op.X - m, op.Y - m, op.Z - m);
        var (x1, y1, z1) = _bareKey(op.X + m, op.Y + m, op.Z + m);
        for (long x = x0; x <= x1; x++)
        {
            for (long y = y0; y <= y1; y++)
            {
                for (long z = z0; z <= z1; z++)
                {
                    f((x, y, z));
                }
            }
        }
    }

    public void _bareAdd(DigOp op)
    {
        _bareCells(op, ((long, long, long) k) => { (_bare[k] ??= new DartList<DigOp>()).Add(op); });
    }

    public void _bareRemove(DigOp op)
    {
        _bareCells(op, ((long, long, long) k) =>
        {
            var l = _bare[k];
            if (l is null)
            {
                return;
            }
            l.Remove(op);
            if (l.IsEmpty)
            {
                _bare.Remove(k);
            }
        });
    }

    /// <summary>Para las pruebas: [bareAt] con el índice armado de cero.</summary>
    public void RebuildBare()
    {
        _bareLive = false;
    }

    public static (long, long, long) _bareKey(double x, double y, double z)
    {
        return (D.Floor((x / _bareCell)), D.Floor((y / _bareCell)), D.Floor((z / _bareCell)));
    }

    /// <summary>
    /// Si en [p] (el centro de una tesela de hierba) no crece hierba: cerca
    /// de un hoyo, de lo aplanado o de lo sumado (`picar.md` §1). Las de
    /// [except] no cuentan (esas las recorta el shader brizna a brizna).
    /// [margin] (≤ [bareMargin]): cuánto más allá de la esfera cuenta.
    /// </summary>
    public bool BareAt(Vector3 p, DartSet<DigOp> except = null, double margin = 0.9)
    {
        if (_done.IsEmpty && _pending.IsEmpty && _open.IsEmpty)
        {
            return false;
        }
        if (!_bareLive)
        {
            _bareLive = true;
            _bare.Clear();
            // De las cuevas, solo las bocas: las enterradas no llegan.
            foreach (var op in _open)
            {
                // La ventana de una entrada mide 12 u y su boca 2 o 3: esa se recorta justo
                // por el hueco (`GrassOpenMask`), no en redondo.
                if (op.Kind == DigOpKind.Window) continue;
                _bareAdd(op);
            }
            foreach (var op in _done)
            {
                _bareAdd(op);
            }
            foreach ((string, DigOp) p2 in _pending)
            {
                _bareAdd(p2.Item2);
            }
        }
        var list = _bare[_bareKey(p.X, p.Y, p.Z)];
        if (list is null)
        {
            return false;
        }
        foreach (var op in list)
        {
            if ((except is not null) && except.Contains(op))
            {
                continue;
            }
            double m = op.Radius + margin;
            double dx = p.X - op.X;
            double dy = p.Y - op.Y;
            double dz = p.Z - op.Z;
            if (dx * dx + dy * dy + dz * dz < m * m)
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// Las [n] operaciones más cercanas a [p] a menos de [within] u. Sin las
    /// ventanas de las entradas: no cavan nada.
    /// </summary>
    public DartList<DigOp> Nearest(Vector3 p, long n = 16, double within = 20.0)
    {
        var near = D.Build(new DartList<(double, DigOp)>(), l16_ =>
        {
            foreach (var op in All)
            {
                if (op.Kind != DigOpKind.Window && ((!_naturalSet.Contains(op)) || _open.Contains(op)) && op.Center.DistanceTo(p) < within)
                {
                    l16_.Add((op.Center.DistanceTo(p), op));
                }
            }
        });
        near.Sort(((double, DigOp) a, (double, DigOp) b) => D.Compare(a.Item1, b.Item1));
        return D.Build(new DartList<DigOp>(), l17_ =>
        {
            foreach ((double, DigOp) e in near.Take(n))
            {
                l17_.Add(e.Item2);
            }
        });
    }

    /// <summary>
    /// Lo que se le pasa al shader de la hierba: un hoyo por operación
    /// (centro, radio sin hierba) y una esfera que los contiene a todos con
    /// el fundido (radio 0 si no hay ninguno).
    /// </summary>
    public static (Vector4 Bound, DartList<Vector4> Holes) ShaderHoles(DartList<DigOp> ops)
    {
        if (ops.IsEmpty)
        {
            return (Bound: new Vector4(default(Vector4.CtorZero)), Holes: new DartList<Vector4>());
        }
        var holes = D.Build(new DartList<Vector4>(), l18_ =>
        {
            foreach (var o in ops)
            {
                l18_.Add(Vector4.Create(o.X, o.Y, o.Z, o.Radius + BladeMargin));
            }
        });
        var c = new Vector3(default(Vector3.CtorZero));
        foreach (var o in ops)
        {
            c.Add(o.Center);
        }
        c.Scale((double)1 / ops.Length);
        double r = 0.0;
        foreach (var h in holes)
        {
            r = System.Math.Max(r, c.DistanceTo(Vector3.Create(h.X, h.Y, h.Z)) + h.W + 0.15);
        }
        return (Bound: Vector4.Create(c.X, c.Y, c.Z, r), Holes: holes);
    }

    /// <summary>
    /// La densidad en (px, py, pz) con la superficie natural a [base] (un
    /// radio) y las operaciones [ops] en orden: &gt; 0 sólido.
    ///
    /// [caves]: las cuevas de ruido (`cuevas_v2.md` §3), debajo de las
    /// operaciones.
    /// </summary>
    public static double DensityWith(double @base, double px, double py, double pz, IEnumerable<DigOp> ops, CaveField caves = null)
    {
        double len = System.Math.Sqrt(px * px + py * py + pz * pz);
        double f = @base - len;
        // Bajo el techo de las cuevas (más arriba en una entrada, §13.7).
        if ((caves is not null) && f > CaveField.EntranceTop && (f > CaveField.Top || f > caves.TopAt(px, py, pz, @base)))
        {
            f = System.Math.Min(f, -caves.Air(px, py, pz, @base));
        }
        foreach (var o in ops)
        {
            f = o.Apply(f, px, py, pz, len);
        }
        return f;
    }

    /// <summary>
    /// Las operaciones [ops] sobre la densidad [f] en (px, py, pz), que está
    /// a [len] del centro.
    /// </summary>
    public static double ApplyAll(double f, double px, double py, double pz, double len, IEnumerable<DigOp> ops)
    {
        foreach (var o in ops)
        {
            f = o.Apply(f, px, py, pz, len);
        }
        return f;
    }

    /// <summary>
    /// El radio de la primera superficie bajo [from] por la recta radial,
    /// con [density] (&gt; 0 sólido) en función del radio: marcha de 0,05 u
    /// hacia abajo hasta [floor] y bisección. Si [from] ya está en sólido,
    /// sube hasta salir (máx. 1 u). null si no hay suelo (`picar.md` §6).
    /// El suelo para el viajero bajo tierra (`picar.md` §6), en una
    /// dirección a menos de 1 u de él: la primera superficie bajo sus pies
    /// + 0,35 u (un escalón). Si ahí ya hay roca es una pared del túnel: el
    /// suelo se queda en [feet] (antes se subía por ella hasta 1 u por
    /// cuadro y, al salir del alcance del túnel, aparecía arriba en la
    /// superficie). Solo si su propio centro quedó en la roca ([inRock]) se
    /// lo saca hacia arriba como antes.
    /// </summary>
    public static double? TunnelGround(System.Func<double, double> density, double feet, double floor, bool inRock)
    {
        double from = feet + 0.35;
        if ((!inRock) && density(from) > 0L)
        {
            return feet;
        }
        return SurfaceBelow(density, from, floor);
    }

    /// <summary>
    /// Las paredes de un túnel (`picar.md` §6): cuánto mover una esfera de
    /// radio [radius] en [center] para que no entre en la roca, o null.
    /// La esfera se mide un radio más arriba: así el piso (hasta ~56°) no
    /// empuja y quien está quieto en una cuesta del túnel no resbala; solo
    /// la pared y el techo. La física quita lo vertical: queda la pared.
    ///
    /// La densidad no es una distancia (las cuevas de ruido llegan a
    /// ~5 × más empinadas, las esferas cavadas cerca de 1 ×): la distancia
    /// a la pared se estima como densidad / |gradiente|, y se empuja hasta
    /// [wallIterations] veces, cada una con la normal del punto nuevo. Así
    /// en un rincón irregular (dos caras) sale por la bisectriz en vez de
    /// rebotar de una cara a la otra, y no se pasa de largo (2026-12-16:
    /// «en paredes muy irregulares el personaje se queda medio trabado»).
    /// En total, hasta [wallMaxPush] u por paso.
    ///
    /// Hacia abajo empuja solo un techo: roca justo sobre el cuerpo. Un
    /// saliente al costado (una esfera picada más honda que su radio deja
    /// una tapa) empujaba al que saltaba junto a la pared de vuelta al
    /// fondo en el mismo paso, y de una zanja de 0,4 u no se salía nunca
    /// (`picar.md` §6, 2026-12-17). Ahí empuja solo de lado.
    /// </summary>
    public static Vector3 WallPush(System.Func<Vector3, double> density, Vector3 center, double radius)
    {
        var p = center + (center.Normalized() * radius);
        // Lejos de todo: una muestra. Con pendiente de hasta [wallSteepest]
        // la pared no puede estar a menos de un radio.
        if (density(p) < (-radius) * WallSteepest)
        {
            return null;
        }
        const double e = 0.05;
        var ex = Vector3.Create(e, 0.0, 0.0);
        var ey = Vector3.Create(0.0, e, 0.0);
        var ez = Vector3.Create(0.0, 0.0, e);
        var total = new Vector3(default(Vector3.CtorZero));
        for (long it = 0; it < WallIterations; it++)
        {
            double d0 = density(p);
            var g = Vector3.Create(density(p + ex) - density(p - ex), density(p + ey) - density(p - ey), density(p + ez) - density(p - ez));
            g.Scale(1L / (2L * e));
            double gl = g.Length;
            if (gl < 1e-6)
            {
                break;
            }
            // Distancia con signo (negativa en el aire).
            double dist = d0 / gl;
            double want = radius + dist;
            if (want <= 1e-4)
            {
                break;
            }
            double room = WallMaxPush - total.Length;
            if (room <= 1e-4)
            {
                break;
            }
            var move = g;
            move.Scale((-System.Math.Min(want, room)) / gl);
            p.Add(move);
            total.Add(move);
        }
        var up = center.Normalized();
        double down = total.Dot(up);
        if (down < 0L && density(center + (up * (2L * radius))) <= 0L)
        {
            total.AddScaled(up, -down);
        }
        else if (down > 0L && density(center) <= 0L)
        {
            // Una pared no sostiene: el apoyo es del suelo ([DugFooting]). En un
            // hueco angosto las dos caras dejaban al viajero colgado en el aire
            // para siempre, sin poder saltar (2026-12-31).
            total.AddScaled(up, -down);
        }
        return (total.Length2 < 1e-12) ? (Vector3)(null) : (Vector3)(total);
    }

    /// <summary>
    /// El montón que se pone bajo los pies al saltar (`picar.md` §6.3): una suma
    /// que sube el suelo hasta [feet] (un punto) justo debajo de quien está en el
    /// aire. null si no hay suelo a menos de [PillarMost] o si casi lo toca.
    /// </summary>
    public static DigOp Pillar(System.Func<Vector3, double> density, Vector3 feet, DigMaterial m)
    {
        double len = feet.Length;
        var up = feet / len;
        if (SurfaceBelow(r => density(up * r), len, len - PillarMost - 0.1) is not { } ground) return null;
        double gap = len - ground;
        if (gap < PillarLeast || gap > PillarMost) return null;
        double q = gap / PillarRadius;
        double w = (1 - q * q) * (1 - q * q);
        return DigOp.Add(up * ground, m, radius: PillarRadius, amount: (0.02 - density(feet)) / w);
    }
    /// <summary>Lo menos y lo más que sube un montón, y el radio de su esfera (u).</summary>
    public const double PillarLeast = 0.12, PillarMost = 0.5, PillarRadius = 0.7;

    public static double? SurfaceBelow(System.Func<double, double> density, double from, double floor)
    {
        const double step = 0.05;
        double r = from;
        if (density(r) > 0L)
        {
            // Enterrado: el techo de este sólido.
            double top = r;
            while (density(top) > 0L && top < from + 1L)
            {
                top += step;
            }
            return _bisect(density, r, top);
        }
        // En el aire la densidad es casi la distancia a lo sólido (una esfera
        // picada lo es; la resta suave crece hasta ~2,5× más rápido): se baja
        // de a 0,4 de esa distancia. El primer metro, nunca menos de [step]
        // (escalones finos bajo los pies); más abajo, nunca menos de una capa
        // (0,15 u, lo que dibuja la malla). Un pozo de 12 u son ~100
        // consultas, no 240.
        double d = density(r);
        while (r > floor)
        {
            double min = (r > from - 1L) ? step : VoxelGrid.Layer;
            double next = r - System.Math.Max(min, (-d) * 0.4);
            double dn = density(next);
            if (dn > 0L)
            {
                return _bisect(density, next, r);
            }
            r = next;
            d = dn;
        }
        return null;
    }

    /// <summary>El cruce entre [solid] (sólido) y [air] (aire).</summary>
    public static double _bisect(System.Func<double, double> density, double solid, double air)
    {
        for (long k = 0; k < 12; k++)
        {
            double m = (solid + air) / 2L;
            if (density(m) > 0L)
            {
                solid = m;
            }
            else
            {
                air = m;
            }
        }
        return (solid + air) / 2L;
    }

    /// <summary>
    /// Cuánto techo de roca hay a radio [r] (0..1, §13), con el suelo
    /// natural a [natural] y la superficie de más arriba a [top]: 0 al aire
    /// o en un pozo abierto (lo de arriba está bajo [r]); con roca encima,
    /// sube suave de 0 a 1 entre [coverStart] y [coverStart] + [coverRamp]
    /// bajo el suelo natural.
    /// </summary>
    public static double RoofCover(double natural, double top, double r)
    {
        double below = natural - r;
        if (below < CoverStart || top < r + 0.2)
        {
            return 0.0;
        }
        double t = D.Clamp((double)((below - CoverStart) / CoverRamp), 0.0, 1.0);
        return t * t * (3L - 2L * t);
    }

    /// <summary>
    /// El material sumado que cubre (px, py, pz): el de la última suma
    /// cuya esfera lo toca, o null.
    /// </summary>
    public static DigMaterial AddedAt(double px, double py, double pz, IEnumerable<DigOp> ops)
    {
        DigMaterial m = default;
        foreach (var o in ops)
        {
            if ((o.Kind == DigOpKind.Add) && o.Weight(px, py, pz) > 0L)
            {
                m = o.Material;
            }
        }
        return m;
    }

    /// <summary>
    /// Qué hay en (px, py, pz) con el suelo natural a [base] (un radio) y
    /// las operaciones [ops] en orden (`picar.md` §3): lo cubierto (la
    /// última suma sobre el suelo natural, o la capa [flatTop] de un
    /// aplanado hasta [flatSoil] bajo su superficie) o, si no, el perfil
    /// [natural] a esa hondura (desde la capa 1 si alguna operación lo cavó:
    /// la pared de un hoyo no es la capa con pasto). [added]: lo cubrió una
    /// suma; [dug]: el mayor peso de lo que cavó o aplanó.
    /// </summary>
    public static (bool Added, double Dug, DigMaterial M) MaterialWith(double px, double py, double pz, double @base, IEnumerable<DigOp> ops, System.Func<long, DigMaterial> natural, DigMaterial flatTop)
    {
        double len = System.Math.Sqrt(px * px + py * py + pz * pz);
        double above = len - @base;
        DigMaterial cover = default;
        bool added = false;
        double dug = 0.0;
        foreach (var o in ops)
        {
            if (o.Crag is { } crag)
            {
                if ((px - o.X) * (px - o.X) + (py - o.Y) * (py - o.Y) + (pz - o.Z) * (pz - o.Z) > o.Radius * o.Radius) continue;
                if (above > 0.03) (cover, added) = (DigMaterial.Stone, true);
                else if (crag.Opened(px, py, pz, len)) dug = 1.0;
                continue;
            }
            if (o.Kind == DigOpKind.Carve)
            {
                // La pared del golpe (en el borde el peso ya es 0) es cavada.
                double dx = px - o.X;
                double dy = py - o.Y;
                double dz = pz - o.Z;
                double r = o.Radius + 0.1;
                if (dx * dx + dy * dy + dz * dz <= r * r && (o.Gully is { } gully ? gully.Distance(px, py, pz, System.Math.Sqrt(px * px + py * py + pz * pz)) <= 0.1 : (!o.Flattened) || o.CarveDistance(px, py, pz) <= 0.1))
                {
                    dug = 1.0;
                }
                continue;
            }
            double w = o.Weight(px, py, pz);
            if (w == 0)
            {
                continue;
            }
            switch (o.Kind)
            {
                case var c19_ when c19_ == DigOpKind.Add:
                    if (above > 0.03)
                    {
                        cover = o.Material;
                        added = true;
                    }
                    break;
                case var c20_ when c20_ == DigOpKind.Dig:
                case var c21_ when c21_ == DigOpKind.Carve:
                    if (w > dug)
                    {
                        dug = w;
                    }
                    break;
                case var c22_ when c22_ == DigOpKind.Flat:
                case var c23_ when c23_ == DigOpKind.FlatCut:
                    if (w > dug)
                    {
                        dug = w;
                    }
                    // La superficie que deja (sin otras operaciones): entre el suelo
                    // natural y el plano según el peso.
                    double top = @base + w * (o.Plane - @base);
                    if (len <= top + 0.03 && top - len < FlatSoil)
                    {
                        cover = flatTop;
                        added = false;
                    }
                    break;
                case var c24_ when c24_ == DigOpKind.Window:
                    break;
                default: throw new DartStateError("switch");
            }
        }
        if (cover is not null)
        {
            return (Added: added, Dug: dug, M: cover);
        }
        long depth = System.Math.Max(0L, D.Floor(((-above) / VoxelGrid.Layer)));
        return (Added: false, Dug: dug, M: natural((dug > 0L) ? System.Math.Max(1L, depth) : depth));
    }

    /// <summary>
    /// Lo que cambia [op] en el suelo, muestreado cada [step] u dentro de su
    /// esfera (`picar.md` §1.1): u³ que corta (por material, el de antes)
    /// y que rellena. [density] es la densidad de antes (&gt; 0 sólido).
    /// </summary>
    public static (double Cut, DartMap<DigMaterial, double> CutBy, double Fill) Exchange(DigOp op, System.Func<Vector3, double> density, System.Func<Vector3, DigMaterial> material, double step = 0.15)
    {
        var cutBy = new DartMap<DigMaterial, double>();
        double cut = 0.0;
        double fill = 0.0;
        double vol = step * step * step;
        long n = D.Ceil((op.Radius / step));
        var p = new Vector3(default(Vector3.CtorZero));
        for (long a = -n; a <= n; a++)
        {
            for (long b = -n; b <= n; b++)
            {
                for (long c = -n; c <= n; c++)
                {
                    p.SetValues(op.X + a * step, op.Y + b * step, op.Z + c * step);
                    if (op.Weight(p.X, p.Y, p.Z) == 0)
                    {
                        continue;
                    }
                    double f0 = density(p);
                    double f1 = op.Apply(f0, p.X, p.Y, p.Z, p.Length);
                    if (f0 > 0L && f1 <= 0L)
                    {
                        cut += vol;
                        var m = material(p);
                        cutBy[m] = (cutBy.Get(m) ?? 0.0) + vol;
                    }
                    else if (f0 <= 0L && f1 > 0L)
                    {
                        fill += vol;
                    }
                }
            }
        }
        return (Cut: cut, CutBy: cutBy, Fill: fill);
    }

    /// <summary>
    /// Qué hay en un punto (§3): si está [above] u por encima del suelo
    /// natural (más de 0,03), lo sumado; si no, el perfil de [biome] a esa
    /// hondura.
    /// </summary>
    public static DigMaterial MaterialAt(double above, DigMaterial added, System.Func<long, DigMaterial> natural)
    {
        if (above > 0.03 && (added is not null))
        {
            return added;
        }
        long depth = System.Math.Max(0L, D.Floor(((-above) / VoxelGrid.Layer)));
        return natural(depth);
    }

    /// <summary>`{"v":2,"ops":[[…], …]}` (las numeradas; las pendientes no).</summary>
    public DartMap<string, object> ToJson()
    {
        return new DartMap<string, object>
        {
            { "v", 2L },
            { "ops", D.Build(new DartList<DartList<double>>(), l25_ =>
            {
                foreach (var o in _done)
                {
                    l25_.Add(o.ToList());
                }
            }) },
        };
    }

    /// <summary>Carga lo guardado (reemplaza las numeradas; las pendientes siguen).</summary>
    public void LoadJson(DartMap<string, object> j)
    {
        _bareLive = false;
        _done.Clear();
        _byChunk.Clear();
        _early.Clear();
        _earlyIds.Clear();
        var ops = j["ops"];
        if (D.IsList(ops))
        {
            foreach (var o in D.AsList<object>(ops))
            {
                var op = DigOp.FromList(o);
                if (op is not null)
                {
                    _append(op);
                }
            }
        }
        _bump(null);
    }

    /// <summary>
    /// La v1 de cubitos (`{"v":1,"c":[clave, material, …]}`) como
    /// operaciones (§4): cada cubito picado, una resta en su centro; cada
    /// puesto, una suma con su material. [baseAt] da el radio del suelo
    /// natural en una dirección (sin él, el radio del planeta).
    /// </summary>
    public static DartList<DigOp> MigrateV1(DartMap<string, object> j, double radius, System.Func<Vector3, double> baseAt = null)
    {
        var c = j["c"];
        if (!(D.IsList(c)))
        {
            return new DartList<DigOp>();
        }
        DartList<DigOp> @out = new DartList<DigOp>();
        for (long k = 0; k + 1 < D.AsList<object>(c).Length; k += 2L)
        {
            var key = D.AsList<object>(c)[k];
            var mat = D.AsList<object>(c)[k + 1];
            if ((!(D.IsNum(key))) || (!(D.IsNum(mat))))
            {
                continue;
            }
            long m = D.Whole(mat);
            if (m < 0 || m >= DigMaterial.Values.Length)
            {
                continue;
            }
            var op = FromCell(D.Whole(key), DigMaterial.Values[m], radius, baseAt: baseAt);
            @out.Add(op);
        }
        return @out;
    }

    /// <summary>
    /// Un cubito de la v1 ([cell] con [m]: aire = picado) como operación.
    /// La fuerza es la hondura (o la altura) del centro respecto del suelo
    /// natural más una capa: el centro queda en aire (o sólido) aunque esté
    /// enterrado (o en el aire), y los vecinos se unen.
    /// </summary>
    public static DigOp FromCell(long cell, DigMaterial m, double radius, System.Func<Vector3, double> baseAt = null)
    {
        long col = VoxelGrid.ColumnOf(cell);
        var d = VoxelGrid.ColumnDirection(col);
        double r = VoxelGrid.LayerBottom(radius, VoxelGrid.LayerOf(cell)) + (VoxelGrid.Layer / 2L);
        var c = d * r;
        double @base = (baseAt is { } t26_ ? t26_(d) : default(double?)) ?? radius;
        if (m == DigMaterial.Air)
        {
            double h2 = System.Math.Max(0.0, @base - r) + VoxelGrid.Layer;
            return DigOp.Dig(c, radius: CellRadius, amount: h2);
        }
        double h = System.Math.Max(0.0, r - @base) + VoxelGrid.Layer;
        return DigOp.Add(c, m, radius: CellRadius, amount: h);
    }

    /// <summary>Mensaje de coop de una operación numerada (§4).</summary>
    public static DartMap<string, object> Message(long n, DigOp op, string id = null)
    {
        return D.Build(new DartMap<string, object>(), l27_ =>
        {
            l27_["k"] = "cavar";
            l27_["n"] = n;
            l27_["op"] = op.ToList();
            if (id is { } t28_) l27_["id"] = t28_;
        });
    }

    /// <summary>Lo que pide un invitado al anfitrión (§4).</summary>
    public static DartMap<string, object> Request(string id, DigOp op)
    {
        return new DartMap<string, object> { { "k", "cavarPide" }, { "id", id }, { "op", op.ToList() } };
    }
}
