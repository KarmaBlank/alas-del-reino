#nullable disable
namespace Worldloom.Features.Planet.Domain;

/// <summary>
/// Las hoyas (`worldgen.md` §22.4): un hundimiento de paredes a pique en tierra alta, con
/// un manantial en el borde que cae en cascada a la poza del fondo. Una repisa baja en
/// espiral por la pared: se entra y se sale caminando. El agua es la de los lagos.
/// </summary>
public static class Sinkhole
{
    /// <summary>De la entrada de la espiral al fondo: 300° de la vuelta; el resto es la cascada.</summary>
    const double Turn = 300.0 / 360;

    /// <summary>
    /// La altura en un punto a [dist] u del centro y en el ángulo [angle] desde la cascada,
    /// con el suelo de alrededor a [h]. [floor], el fondo; [radius], el radio medio.
    /// </summary>
    public static double Shape(double h, double floor, double radius, double phase, double dist, double angle)
    {
        if (h <= floor) return h;
        double q = dist / Edge(radius, phase, angle);
        if (q >= 1) return h;
        double a = angle / (2 * System.Math.PI) - 0.5 * (1 - Turn); a -= System.Math.Floor(a);
        double s = a < Turn ? a / Turn : 1 - Smooth(0, 1, (a - Turn) / (1 - Turn));
        double f = s * Smooth(1.0, 0.86, q) + (1 - s) * Smooth(0.70, 0.58, q);
        return h + (floor - h) * f;
    }

    /// <summary>El contorno: irregular, nunca un círculo.</summary>
    public static double Edge(double radius, double phase, double angle) =>
        radius * (1 + 0.10 * System.Math.Sin(2 * angle + phase) + 0.06 * System.Math.Sin(5 * angle + 2.1 * phase));

    /// <summary>
    /// Lo malo que es [at] para una hoya, o null si no sirve: pide tierra alta y pareja
    /// (que no cambie más de [uneven] u alrededor), y mejor si no está en plena montaña. [least]: la altura mínima.
    /// </summary>
    public static double? Cost(TerrainSampler s, Vector3 at, double uneven, double least)
    {
        double ground = s.GroundHeight(at.X, at.Y, at.Z), low = ground, high = ground;
        if (ground < least || ground > 105) return null;
        var (e1, e2) = AtlasBuilder._basis(at);
        for (int k = 0; k < 16; k++)
        {
            double a = k * System.Math.PI / 8, t = (k % 2 == 0 ? 46 : 85) / s.Config.Radius;
            var d = (at + (e1 * System.Math.Cos(a) + e2 * System.Math.Sin(a)) * t).Normalized();
            double h = s.GroundHeight(d.X, d.Y, d.Z); low = System.Math.Min(low, h); high = System.Math.Max(high, h);
            if (high - low > uneven || low < least - 2) return null;
        }
        return high - low + System.Math.Max(0, ground - 60) * 0.5 + System.Math.Max(0, 45 - low) * 0.8;
    }

    /// <summary>La hoya en [at], un sitio que [Cost] aceptó: el manantial, la cascada, el hoyo y la poza, en ese orden.</summary>
    public static LandmarkGroup Make(TerrainSampler s, Vector3 at, DartRandom rng)
    {
        double rad = s.Config.Radius;
        double H(Vector3 d) => s.GroundHeight(d.X, d.Y, d.Z);
        var (e1, e2) = AtlasBuilder._basis(at);
        Vector3 By(double a, double away) => (at + (e1 * System.Math.Cos(a) + e2 * System.Math.Sin(a)) * (away / rad)).Normalized();
        double r = 24 + 20 * rng.NextDouble(), phase = rng.NextDouble() * 6.28;
        double low = H(at), way = 0, top = double.NegativeInfinity;
        for (int k = 0; k < 16; k++)
        {
            double a = k * System.Math.PI / 8, far = H(By(a, r * 1.7));
            low = System.Math.Min(low, H(By(a, r * 1.15)));
            if (far > top) (top, way) = (far, a);
        }
        // El fondo, siempre sobre el mar.
        double depth = System.Math.Max(8, System.Math.Min(38 + 26 * rng.NextDouble(), low - 6));
        double floor = low - depth, pool = floor - 0.8, poolR = r * 0.40;
        double edge = Edge(r, phase, 0), springR = 9 + 5 * rng.NextDouble(), springAt = edge + springR * 1.05 + 1.5;
        var spring = By(way, springAt);
        double level = H(spring) - 1.2;
        var back = (at - spring * at.Dot(spring)).Normalized();
        double width = 4.5 + 2.5 * rng.NextDouble();
        // La cinta de agua: cada 2 u, del borde del manantial a la poza.
        var path = new DartList<double>(); var mid = new Vector3(default(Vector3.CtorZero)); int n = 0;
        double from = springAt - springR * 1.05, to = poolR * 0.8;
        for (double d = from; d >= to; d -= 2)
        {
            var p = By(way, d); double t = (from - d) / (from - to);
            path.AddAll(DartList<double>.Of(new[] { p.X, p.Y, p.Z, level + (pool - level) * t })); mid.Add(p); n++;
        }
        mid.Normalize();
        var lip = By(way, from); var foot = By(way, to); var shore = By(way + System.Math.PI, poolR);
        long land = s.Plates.ContinentAt(at.X, at.Y, at.Z).Id;
        Landmark Put(LandmarkKind k, Vector3 d, double radius, double topH, double a, double b, double c, double dd, double[] pathOf, long parent, params Anchor[] anchors) =>
            new(kind: k, x: d.X, y: d.Y, z: d.Z, radius: radius, topHeight: topH, continentId: land, a: a, b: b, c: c, d: dd, path: pathOf, parent: parent, anchors: DartList<Anchor>.Of(anchors));
        Anchor Point(AnchorKind k, Vector3 d, double h) => new(k, d.X, d.Y, d.Z, h);
        var entry = By(way + System.Math.PI * 2 * 0.5 * (1 - Turn), edge * 1.1);
        return new LandmarkGroup(DartList<Landmark>.Of(new[]
        {
            Put(LandmarkKind.MountainLake, spring, springR, level, level, 2.2, 1.6, 1, DartTyped.Float64ListFromList(DartList<double>.Of(new[] { back.X, back.Y, back.Z, 0.0 })), -1,
                Point(AnchorKind.Shore, By(way, springAt + springR * 1.15), level)),
            Put(LandmarkKind.Waterfall, mid, (from - to) / 2 + width, level, width, 0, 0, 0, DartTyped.Float64ListFromList(path), 0,
                Point(AnchorKind.Top, lip, level), Point(AnchorKind.WaterfallFoot, foot, pool)),
            Put(LandmarkKind.Sinkhole, at, r * 1.2, low, r, floor, phase, way, null, 0,
                Point(AnchorKind.Top, entry, H(entry)), Point(AnchorKind.Foot, shore, floor)),
            Put(LandmarkKind.MountainLake, at, poolR, pool, pool, 2.4, 0, 0, null, 2, Point(AnchorKind.Shore, shore, pool)),
        }));
    }

    static double Smooth(double a, double b, double x)
    {
        double t = (x - a) / (b - a); t = t < 0 ? 0 : t > 1 ? 1 : t;
        return t * t * (3 - 2 * t);
    }
}
