// Traducido de features/digging/domain/cave_shaft.dart.
#nullable disable
namespace Worldloom.Features.Digging.Domain;


/// <summary>
/// Un pozo entre dos niveles de la red (`cuevas_v3.md` §4 y §6.1): sube
/// por una fractura desde el techo de una galería de abajo hasta el aire
/// de una de arriba.
///
/// - **Planta:** un paralelogramo con los lados en los planos de las dos
///   familias de fractura del lugar (las paredes son diaclasas), de
///   [minHalf]–[maxHalf] u de semilado.
/// - **Por estrato,** como el pozo de la dolina (§5.1): los duros entran
///   ([hardInset]) y los blandos salen ([softOutset]), así la pared queda
///   escalonada. Prismas apilados, con puentes entre uno y otro (sin
///   ellos el `min` da caras de adentro en pleno aire, §5.1).
/// - Con las facetas del cañón (§4.3): es angosto como la ranura de la
///   grieta.
///
/// [distance] es un SDF (negativo en el aire).
/// </summary>
public partial class CaveShaft
{
    /// <summary>Semilado de la planta (u) y lo que cambia por estrato.</summary>
    public const double MinHalf = 1.0;
    /// <summary>Semilado de la planta (u) y lo que cambia por estrato.</summary>
    public const double MaxHalf = 1.8;
    public const double HardInset = 0.5;
    public const double SoftOutset = 0.4;
    /// <summary>Nunca más angosto que esto (u): pasa el viajero con su montura.</summary>
    public const double MinClear = 0.8;
    /// <summary>Medio alto de un puente entre bandas (u).</summary>
    public const double Bridge = 1.4;
    public readonly CaveGeology Geology;
    /// <summary>
    /// El centro (en el mundo), la vertical y el fondo y el tope en altura
    /// estratigráfica.
    /// </summary>
    public readonly (double, double, double) Center;
    /// <summary>
    /// El centro (en el mundo), la vertical y el fondo y el tope en altura
    /// estratigráfica.
    /// </summary>
    public readonly (double, double, double) Up;
    public readonly double Bottom;
    public readonly double Top;
    public (double, double, double) N1;
    public (double, double, double) N2;
    public readonly DartList<(double A, double B, double Hi, double Lo)> Bands = new DartList<(double A, double B, double Hi, double Lo)>();
    public FacetRock Facets;

    public CaveShaft(CaveGeology geology, (double, double, double) center, (double, double, double) up, double bottom, double top, long id = 0)
    {
        this.Geology = geology;
        this.Center = center;
        this.Up = up;
        this.Bottom = bottom;
        this.Top = top;
        var g = Geology;
        long h = g.Seed * 6151 + id * 409 + 29;
        double next()
        {
            h = (h * 1103515245 + 12345) & 0x7FFFFFFF;
            return g.Unit(h);
        }
        // Los lados: las normales de las dos familias en el horizonte.
        (double, double, double) flat((double, double, double) p)
        {
            double d = _dot(p, Up);
            return _unit((p.Item1 - Up.Item1 * d, p.Item2 - Up.Item2 * d, p.Item3 - Up.Item3 * d));
        }
        N1 = flat(((((double, double, double) E1, (double, double, double) E2, (double, double, double) Pole, double Presence, double Spacing))(object)g.Families.First).Pole);
        (double, double, double) second = (g.Families.Length > 1) ? flat(g.Families[1].Pole) : N1;
        if (System.Math.Abs(_dot(second, N1)) > System.Math.Cos((40L * System.Math.PI) / 180L))
        {
            // Casi paralelas: la otra, a 90°.
            second = _cross(Up, N1);
        }
        N2 = second;
        double half1 = MinHalf + next() * (MaxHalf - MinHalf);
        double half2 = MinHalf + next() * (MaxHalf - MinHalf);
        // Las bandas: de estrato en estrato desde el fondo hasta arriba.
        long k = g.StratumAt(Center.Item1, Center.Item2, Center.Item3).Layer;
        while (g.LayerBottom(k + 1) <= Bottom)
        {
            k++;
        }
        while (g.LayerBottom(k) < Top)
        {
            bool hard = g.IsHard(k);
            double side()
            {
                return hard ? (-HardInset) * (0.4 + 0.6 * next()) : SoftOutset * next();
            }
            Bands.Add(D.Let<(double, double, double, double), (double A, double B, double Hi, double Lo)>((Bands.IsEmpty ? Bottom : g.LayerBottom(k), System.Math.Min(Top, g.LayerBottom(k + 1)), System.Math.Max(MinClear, half1 + side()), System.Math.Max(MinClear, half2 + side())), static r_ => (A: r_.Item3, B: r_.Item4, Hi: r_.Item2, Lo: r_.Item1)));
            k++;
        }
        Facets = new FacetRock(seed: g.Seed * 31337 + id * 17 + 3, @base: (double x, double y, double z) => EvaluateBase(x, y, z).Distance, kindOf: (double x, double y, double z) => FacetKind.Canyon, bias: D.Build(new DartList<(double, double, double)>(), l1_ =>
        {
            foreach (((double, double, double) E1, (double, double, double) E2, (double, double, double) Pole, double Presence, double Spacing) f in g.Families)
            {
                l1_.Add(f.Pole);
            }
        }), nearJoint: (double x, double y, double z) => false);
    }

    public (double Distance, GallerySurface Surface) Evaluate(double x, double y, double z)
    {
        (double Distance, GallerySurface Surface) b = EvaluateBase(x, y, z);
        (double Distance, bool Facet) f = Facets.Apply(x, y, z, b.Distance);
        return (Distance: f.Facet ? f.Distance : b.Distance, Surface: b.Surface);
    }

    public (double Distance, GallerySurface Surface) EvaluateBase(double x, double y, double z)
    {
        (double, double, double) p = (x - Center.Item1, y - Center.Item2, z - Center.Item3);
        double u = System.Math.Abs(_dot(p, N1));
        double v = System.Math.Abs(_dot(p, N2));
        double hs = Geology.StrataHeight(x, y, z);
        double d = DartDouble.Infinity;
        double prism(double a, double b, double lo, double hi)
        {
            double side = System.Math.Max(u - a, v - b);
            double vert = System.Math.Max(lo - hs, hs - hi);
            return System.Math.Max(side, vert);
        }
        for (long i = 0; i < Bands.Length; i++)
        {
            (double A, double B, double Hi, double Lo) bd = Bands[i];
            d = System.Math.Min(d, prism(bd.A, bd.B, bd.Lo, bd.Hi));
            if (i > 0)
            {
                (double A, double B, double Hi, double Lo) pr = Bands[i - 1];
                double hb = System.Math.Min(Bridge, 0.5 * System.Math.Min(bd.Hi - bd.Lo, pr.Hi - pr.Lo));
                d = System.Math.Min(d, prism(System.Math.Min(bd.A, pr.A), System.Math.Min(bd.B, pr.B), bd.Lo - hb, bd.Lo + hb));
            }
        }
        return (Distance: d, Surface: GallerySurface.Wall);
    }

    /// <summary>El semilado más grande (para el alcance).</summary>
    public double Reach
    {
        get => Bands.Fold(0.0, (double m, (double A, double B, double Hi, double Lo) b) => System.Math.Max(m, System.Math.Max(b.A, b.B))) * D.Sqrt2;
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
        double l = System.Math.Sqrt(_dot(a, a));
        return (a.Item1 / l, a.Item2 / l, a.Item3 / l);
    }
}
