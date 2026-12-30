// Traducido de features/building/domain/walk_surfaces.dart.
#nullable disable
namespace Worldloom.Features.Building.Domain;


/// <summary>Cómo se pisa una pieza (`construccion.md` §7).</summary>
public sealed partial class WalkShape : DartEnum
{
    /// <summary>No se pisa (paredes, muebles, vallas: esas chocan de costado).</summary>
    public static readonly WalkShape None = new("none", 0);
    /// <summary>Losa fina: suelos y techos planos. Tapa a 0,03 u.</summary>
    public static readonly WalkShape Slab = new("slab", 1);
    /// <summary>Bloque de un nivel entero: tapa a 0,42 u.</summary>
    public static readonly WalkShape Block = new("block", 2);
    /// <summary>Medio bloque: tapa a 0,21 u.</summary>
    public static readonly WalkShape HalfBlock = new("halfBlock", 3);
    /// <summary>
    /// Escalera inclinada: sube un nivel a lo largo de su z local (de −z a
    /// +z), de lado a lado de su celda.
    /// </summary>
    public static readonly WalkShape Stair = new("stair", 4);
    /// <summary>Faldón de techo: sube de −z (alero, sobre la pared) a +z (caballete).</summary>
    public static readonly WalkShape Roof = new("roof", 5);
    /// <summary>Escalera de mano: se trepa (§7), no se pisa.</summary>
    public static readonly WalkShape Ladder = new("ladder", 6);
    /// <summary>
    /// Faldón de 45° (`construccion_v3.md` §2.1): como [roof], pero sube
    /// 0,47 (modelo) en vez de 0,24.
    /// </summary>
    public static readonly WalkShape Roof45 = new("roof45", 7);
    /// <summary>
    /// Esquina exterior de techo (limatesa, 2b): alero en −z y en −x, sube
    /// hacia la esquina +x +z; el alto es el del faldón por el lado que
    /// menos sube.
    /// </summary>
    public static readonly WalkShape RoofOut = new("roofOut", 8);
    /// <summary>
    /// Esquina interior (limahoya, 2b): baja solo en la esquina −x −z; el
    /// alto es el del faldón por el lado que más sube.
    /// </summary>
    public static readonly WalkShape RoofIn = new("roofIn", 9);
    public static readonly WalkShape RoofOut45 = new("roofOut45", 10);
    public static readonly WalkShape RoofIn45 = new("roofIn45", 11);

    public static readonly DartList<WalkShape> Values = DartList<WalkShape>.Unmodifiable(new WalkShape[] { None, Slab, Block, HalfBlock, Stair, Roof, Ladder, Roof45, RoofOut, RoofIn, RoofOut45, RoofIn45 });

    private WalkShape(string enumName, long enumIndex) : base(enumName, enumIndex) { }

    /// <summary>Faldones y esquinas de techo.</summary>
    public bool IsRoof
    {
        get => this.Index >= Roof.Index && (this != Ladder);
    }

    /// <summary>Lo que sube (modelo): 0,24 a 26°, 0,47 a 45°.</summary>
    public double RoofRise
    {
        get => ((this == Roof45) || (this == RoofOut45) || (this == RoofIn45)) ? 0.47 : 0.24;
    }
}

/// <summary>
/// Las superficies que se pisan de una base, en una tabla por celda
/// (`construccion.md` §7). Se arma cuando la base cambia; preguntar es
/// O(piezas de la celda). Dart puro.
/// </summary>
public partial class WalkSurfaces
{
    public const double _c = 0.7;
    public const double Level = 0.735;
    /// <summary>Medidas de las piezas en unidades de modelo × esto (§3.1).</summary>
    public const double _k = 1.75;
    /// <summary>
    /// Lo que sube el viajero sin saltar (un escalón). Es de la física: no
    /// crece con la obra (§3.1).
    /// </summary>
    public const double StepUp = 0.22;
    /// <summary>Grosor de la tapa de un suelo.</summary>
    public const double SlabTop = 0.0525;
    /// <summary>Velocidad al trepar una escalera de mano (u/s).</summary>
    public const double ClimbSpeed = 1.2;
    /// <summary>Qué tan cerca de la escalera de mano hay que estar para trepar.</summary>
    public const double LadderReach = 0.28;
    /// <summary>
    /// Lo que mide el cuerpo del viajero de los pies a la cabeza, para
    /// golpearse con un piso de arriba (§7.1).
    /// </summary>
    public const double Head = 0.45;
    public readonly DartMap<long, DartList<(double H, long Id, WalkShape Shape, double X, double Yaw, double Z)>> _cells = new DartMap<long, DartList<(double H, long Id, WalkShape Shape, double X, double Yaw, double Z)>>();
    public readonly DartList<(double H, long Id, WalkShape Shape, double X, double Yaw, double Z)> _ladders = new DartList<(double H, long Id, WalkShape Shape, double X, double Yaw, double Z)>();

    public WalkSurfaces(IEnumerable<(double H, long Id, WalkShape Shape, double X, double Yaw, double Z)> pieces)
    {
        foreach ((double H, long Id, WalkShape Shape, double X, double Yaw, double Z) p in pieces)
        {
            if (p.Shape == WalkShape.None)
            {
                continue;
            }
            // Caja que ocupa en el plano (girada): se anota en todas sus celdas.
            double r = p.Shape.IsRoof ? _c * 0.75 : _c * 0.72;
            long i0 = D.Floor(((p.X - r) / _c));
            long i1 = D.Floor(((p.X + r) / _c));
            long j0 = D.Floor(((p.Z - r) / _c));
            long j1 = D.Floor(((p.Z + r) / _c));
            for (long i = i0; i <= i1; i++)
            {
                for (long j = j0; j <= j1; j++)
                {
                    (_cells[_key(i, j)] ??= new DartList<(double H, long Id, WalkShape Shape, double X, double Yaw, double Z)>()).Add(p);
                }
            }
            if (p.Shape == WalkShape.Ladder)
            {
                _ladders.Add(p);
            }
        }
    }

    public bool IsEmpty
    {
        get => _cells.IsEmpty;
    }

    public static long _key(long i, long j)
    {
        return (i + 32768) * 65536 + (j + 32768);
    }

    /// <summary>El punto (x, z) en el marco de la pieza [p]: (a lo largo, de frente).</summary>
    public static (double, double) Local((double H, long Id, WalkShape Shape, double X, double Yaw, double Z) p, double x, double z)
    {
        double dx = x - p.X;
        double dz = z - p.Z;
        double c = System.Math.Cos(p.Yaw);
        double s = System.Math.Sin(p.Yaw);
        return (dx * c + dz * s, (-dx) * s + dz * c);
    }

    /// <summary>
    /// La tapa de [p] en (x, z) (alto sobre el centro de la base), o null
    /// si (x, z) cae fuera de ella.
    /// </summary>
    public static double? TopOf((double H, long Id, WalkShape Shape, double X, double Yaw, double Z) p, double x, double z)
    {
        var (lx, lz) = Local(p, x, z);
        const double half = 0.35;
        switch (p.Shape)
        {
            case var c1_ when (c1_ == WalkShape.None || c1_ == WalkShape.Ladder):
                return null;
            case var c2_ when c2_ == WalkShape.Slab:
                if (System.Math.Abs(lx) > half || System.Math.Abs(lz) > half)
                {
                    return null;
                }
                return p.H + SlabTop;
            case var c3_ when c3_ == WalkShape.Block:
                if (System.Math.Abs(lx) > half || System.Math.Abs(lz) > half)
                {
                    return null;
                }
                return p.H + Level;
            case var c4_ when c4_ == WalkShape.HalfBlock:
                if (System.Math.Abs(lx) > half || System.Math.Abs(lz) > half)
                {
                    return null;
                }
                return p.H + (Level / 2L);
            case var c5_ when c5_ == WalkShape.Stair:
                if (System.Math.Abs(lx) > half || System.Math.Abs(lz) > half)
                {
                    return null;
                }
                // La rampa se camina lisa (los escalones son del dibujo).
                double t = D.Clamp((double)((lz + half) / _c), 0.0, 1.0);
                return p.H + Level * t + 0.01;
            case var c6_ when (c6_ == WalkShape.Roof || c6_ == WalkShape.Roof45):
                // Como el faldón de `PieceMeshes._roof`: alero en −z con 0,07 u de
                // vuelo, caballete en +z.
                const double over = 0.12250000000000001;
                double rise = p.Shape.RoofRise * _k;
                if (System.Math.Abs(lx) > half + 0.02 * _k || lz > half || lz < (-half) - over)
                {
                    return null;
                }
                double k = (lz + half + over) / (_c + over);
                return p.H + Level + ((-0.02) + 0.03) * _k + rise * k;
            case var c7_ when (((c7_ == WalkShape.RoofOut || c7_ == WalkShape.RoofOut45) || c7_ == WalkShape.RoofIn) || c7_ == WalkShape.RoofIn45):
                // Dos faldones que se cruzan en la diagonal (`_v3RoofCorner`).
                const double over2 = 0.12250000000000001;
                bool outer = (p.Shape == WalkShape.RoofOut) || (p.Shape == WalkShape.RoofOut45);
                double lo = outer ? (-half) - over2 : -half;
                if (lx > half || lz > half || lx < lo || lz < lo)
                {
                    return null;
                }
                double kx = (lx + half + over2) / (_c + over2);
                double kz = (lz + half + over2) / (_c + over2);
                double k2 = outer ? System.Math.Min(kx, kz) : System.Math.Max(kx, kz);
                return p.H + Level + ((-0.02) + 0.03) * _k + p.Shape.RoofRise * _k * k2;
            default: throw new DartStateError("switch");
        }
    }

    /// <summary>
    /// La superficie más alta en (x, z) que no pase de [feet] + [stepUp]
    /// (§7), o null si no hay ninguna (manda el terreno).
    /// </summary>
    public double? FloorAt(double x, double z, double feet)
    {
        var list = _cells[_key(D.Floor((x / _c)), D.Floor((z / _c)))];
        if (list is null)
        {
            return null;
        }
        double? best = default;
        foreach ((double H, long Id, WalkShape Shape, double X, double Yaw, double Z) p in list)
        {
            double? t = TopOf(p, x, z);
            if ((t is null) || t.Value > feet + StepUp)
            {
                continue;
            }
            if ((best is null) || t.Value > best.Value)
            {
                best = t.Value;
            }
        }
        return best;
    }

    /// <summary>
    /// El techo sobre (x, z): de la cara de abajo del faldón más bajo a lo
    /// más alto de la columna, o null si ahí no hay techo.
    /// </summary>
    public (double Top, double Under)? RoofSpan(double x, double z)
    {
        var list = _cells[_key(D.Floor((x / _c)), D.Floor((z / _c)))];
        if (list is null)
        {
            return null;
        }
        double? under = default;
        double top = 0.0;
        foreach ((double H, long Id, WalkShape Shape, double X, double Yaw, double Z) p in list)
        {
            if (!p.Shape.IsRoof)
            {
                continue;
            }
            double? t = TopOf(p, x, z);
            if (t is null)
            {
                continue;
            }
            if ((under is null) || t.Value - 0.09 * _k < under.Value)
            {
                under = t.Value - 0.09 * _k;
            }
            top = System.Math.Max(top, t.Value);
        }
        return (under is null) ? ((double Top, double Under)?)(null) : ((double Top, double Under)?)((Top: top, Under: under.Value));
    }

    /// <summary>
    /// Hasta dónde pueden subir los pies en (x, z) sin meter la cabeza en
    /// una pieza de arriba (§7.1): un piso alto, un bloque, una escalera o
    /// un techo cuya cara de abajo quede sobre [feet]. null si no hay nada
    /// encima. Saltando, el cuerpo da contra eso y vuelve a caer.
    /// </summary>
    public double? Headroom(double x, double z, double feet)
    {
        var list = _cells[_key(D.Floor((x / _c)), D.Floor((z / _c)))];
        if (list is null)
        {
            return null;
        }
        double? best = default;
        foreach ((double H, long Id, WalkShape Shape, double X, double Yaw, double Z) p in list)
        {
            double? t = TopOf(p, x, z);
            if (t is null)
            {
                continue;
            }
            // La cara de abajo: el pie de la pieza; la del techo, bajo el faldón.
            double under = p.Shape.IsRoof ? t.Value - 0.09 * _k : p.H;
            if (under <= feet + 0.05)
            {
                continue;
            }
            double most = under - Head;
            if ((best is null) || most < best.Value)
            {
                best = most;
            }
        }
        return best;
    }

    /// <summary>
    /// La escalera de mano que se puede trepar desde (x, z) con los pies en
    /// [feet], o null. Se trepa desde su frente (+z local), a menos de
    /// [ladderReach], entre su pie y su tapa.
    /// </summary>
    public (double Bottom, double Fx, double Fz, long Id, double Top)? LadderAt(double x, double z, double feet)
    {
        foreach ((double H, long Id, WalkShape Shape, double X, double Yaw, double Z) p in _ladders)
        {
            var (lx, lz) = Local(p, x, z);
            if (System.Math.Abs(lx) > (_c / 2L) - 0.04 * _k)
            {
                continue;
            }
            if (lz < (-0.02) || lz > LadderReach)
            {
                continue;
            }
            double top = p.H + Level;
            if (feet < p.H - 0.05 || feet > top + 0.02)
            {
                continue;
            }
            // Mirando hacia la escalera: −z local en el plano de la base.
            double c = System.Math.Cos(p.Yaw);
            double s = System.Math.Sin(p.Yaw);
            return (Bottom: p.H, Fx: s, Fz: -c, Id: p.Id, Top: top);
        }
        return null;
    }

    /// <summary>
    /// El piso de quien está en una escalera de mano [l] con los pies en
    /// [feet] y empuja [push] (−1 atrás, 0 nada, 1 adelante) durante [dt]
    /// (un paso fijo): sube, baja o se queda colgado. Arriba, se pasa al
    /// tope + un escalón para salir caminando al piso de encima.
    /// </summary>
    public static double Climb((double Bottom, double Fx, double Fz, long Id, double Top) l, double feet, double push, double dt)
    {
        if (push > 0.2)
        {
            return System.Math.Min(l.Top + 0.02, feet + ClimbSpeed * dt * push);
        }
        if (push < (-0.2))
        {
            return System.Math.Max(l.Bottom, feet + ClimbSpeed * dt * push);
        }
        return feet;
    }
}
