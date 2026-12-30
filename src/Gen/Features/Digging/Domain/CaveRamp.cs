// Traducido de features/digging/domain/cave_ramp.dart.
#nullable disable
namespace Worldloom.Features.Digging.Domain;


/// <summary>
/// La bajada de una boca sobre el terreno real (`cuevas_v3.md` §5.2,
/// paso 3 de §6.1): un pasillo recto de [slopeDeg]° que sube desde la
/// punta de una galería del nivel alto hasta salir por el suelo del
/// planeta. Piso plano de sedimento, techo redondo y las facetas del cañón
/// (solo la escala grande, como los pozos: sin astillas).
///
/// El SDF de base es exacto: una cápsula de radio [radius] cortada por el
/// plano del piso, [floorBelow] u bajo el eje.
/// </summary>
public partial class CaveRamp
{
    /// <summary>La pendiente (°): se camina y cabe con la montura.</summary>
    public const double SlopeDeg = 35.0;
    /// <summary>
    /// Radio del pasillo y cuánto bajo el eje va el piso (u): 3 u de alto y
    /// ~3 u de ancho en el piso.
    /// </summary>
    public const double Radius = 1.9;
    /// <summary>
    /// Radio del pasillo y cuánto bajo el eje va el piso (u): 3 u de alto y
    /// ~3 u de ancho en el piso.
    /// </summary>
    public const double FloorBelow = 1.1;
    /// <summary>Cuánto sigue afuera del suelo (u): abre la boca entera.</summary>
    public const double Overshoot = 3.0;
    /// <summary>
    /// Lo más largo que se acepta (u): más es una boca lejos de la
    /// galería.
    /// </summary>
    public const double MaxLength = 70.0;
    public readonly CaveGeology Geology;
    public readonly (double, double, double) Start;
    public readonly (double, double, double) Up;
    public readonly double Length;
    public (double, double, double) Dir;
    public (double, double, double) End;
    public (double, double, double) FloorN;
    public FacetRock Facets;

    /// <summary>
    /// La bajada desde [start] (el eje, [floorBelow] sobre el piso de la
    /// galería) en el rumbo horizontal [heading], hasta [length] u (ya pasa
    /// [overshoot] u el suelo). [up]: la vertical del lugar.
    /// </summary>
    public CaveRamp(CaveGeology geology, (double, double, double) start, (double, double, double) heading, (double, double, double) up, double length, long id = 0)
    {
        this.Geology = geology;
        this.Start = start;
        this.Up = up;
        this.Length = length;
        const double a = 0.6108652381980153;
        Dir = _unit(_add(_scale(heading, System.Math.Cos(a)), _scale(Up, System.Math.Sin(a))));
        End = _add(Start, _scale(Dir, Length));
        // La normal del piso: la vertical sin lo que tiene del eje.
        FloorN = _unit(_sub(Up, _scale(Dir, _dot(Up, Dir))));
        Facets = new FacetRock(seed: Geology.Seed * 7457 + id * 23 + 11, @base: (double x, double y, double z) => EvaluateBase(x, y, z).Distance, kindOf: (double x, double y, double z) => _onFloor(x, y, z) ? FacetKind.None : FacetKind.Canyon, bias: D.Build(new DartList<(double, double, double)>(), l1_ =>
        {
            foreach (((double, double, double) E1, (double, double, double) E2, (double, double, double) Pole, double Presence, double Spacing) f in Geology.Families)
            {
                l1_.Add(f.Pole);
            }
        }), nearJoint: (double x, double y, double z) => false);
    }

    public (double Distance, GallerySurface Surface) Evaluate(double x, double y, double z)
    {
        (double Distance, GallerySurface Surface) b = EvaluateBase(x, y, z);
        (double Distance, bool Facet) f = Facets.Apply(x, y, z, b.Distance);
        return (Distance: f.Facet ? f.Distance : b.Distance, Surface: f.Facet ? GallerySurface.Wall : b.Surface);
    }

    public (double Distance, GallerySurface Surface) EvaluateBase(double x, double y, double z)
    {
        var (cap, floor) = _parts(x, y, z);
        return (floor > cap) ? (Distance: floor, Surface: GallerySurface.Sediment) : (Distance: cap, Surface: GallerySurface.Wall);
    }

    public (double, double) _parts(double x, double y, double z)
    {
        double px = x - Start.Item1;
        double py = y - Start.Item2;
        double pz = z - Start.Item3;
        double t = D.Clamp((double)(px * Dir.Item1 + py * Dir.Item2 + pz * Dir.Item3), 0.0, Length);
        double qx = px - Dir.Item1 * t;
        double qy = py - Dir.Item2 * t;
        double qz = pz - Dir.Item3 * t;
        double cap = System.Math.Sqrt(qx * qx + qy * qy + qz * qz) - Radius;
        double h = qx * FloorN.Item1 + qy * FloorN.Item2 + qz * FloorN.Item3;
        return (cap, -(h + FloorBelow));
    }

    public bool _onFloor(double x, double y, double z)
    {
        var (cap, floor) = _parts(x, y, z);
        return floor > cap - 0.3;
    }

    public static (double, double, double) _add((double, double, double) a, (double, double, double) b)
    {
        return (a.Item1 + b.Item1, a.Item2 + b.Item2, a.Item3 + b.Item3);
    }

    public static (double, double, double) _sub((double, double, double) a, (double, double, double) b)
    {
        return (a.Item1 - b.Item1, a.Item2 - b.Item2, a.Item3 - b.Item3);
    }

    public static (double, double, double) _scale((double, double, double) a, double s)
    {
        return (a.Item1 * s, a.Item2 * s, a.Item3 * s);
    }

    public static double _dot((double, double, double) a, (double, double, double) b)
    {
        return a.Item1 * b.Item1 + a.Item2 * b.Item2 + a.Item3 * b.Item3;
    }

    public static (double, double, double) _unit((double, double, double) a)
    {
        double l = System.Math.Sqrt(_dot(a, a));
        return (a.Item1 / l, a.Item2 / l, a.Item3 / l);
    }
}
