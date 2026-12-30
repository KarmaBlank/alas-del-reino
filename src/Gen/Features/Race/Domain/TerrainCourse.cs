// Traducido de features/race/domain/terrain_course.dart.
#nullable disable
namespace Worldloom.Features.Race.Domain;


/// <summary>
/// Los tres tipos de carrera (`carreras_tierra_agua.md` §1). El índice va
/// por la red (`tipo`): no reordenar.
/// </summary>
public sealed partial class RaceKind : DartEnum
{
    public static readonly RaceKind Air = new("air", 0, "aérea");
    public static readonly RaceKind Land = new("land", 1, "terrestre");
    public static readonly RaceKind Water = new("water", 2, "acuática");

    public static readonly DartList<RaceKind> Values = DartList<RaceKind>.Unmodifiable(new RaceKind[] { Air, Land, Water });
    public readonly string Label;

    public RaceKind(string enumName, long enumIndex, string label) : base(enumName, enumIndex)
    {
        this.Label = label;
    }

    public static RaceKind Of(object index)
    {
        return ((D.IsNum(index)) && D.Num(index) >= 0L && D.Num(index) < Values.Length) ? Values[D.ToInt(D.Num(index))] : Air;
    }
}

/// <summary>
/// Lo que un circuito necesita saber del planeta (Dart puro: lo cumple el
/// muestreador en un isolate, o un doble en los tests).
/// </summary>
public interface CourseGround
{

    /// <summary>Radio del planeta (el nivel del mar).</summary>
    double Radius { get; }

    /// <summary>Altura del suelo sobre el mar (u) en la dirección unitaria [dir].</summary>
    double Height(Vector3 dir);

    /// <summary>
    /// Altura del agua sobre el mar (0 en el mar, la del lago en un lago) si
    /// hay agua sobre el suelo; null en tierra seca.
    /// </summary>
    double? WaterLevel(Vector3 dir);

    /// <summary>Las dos cosas de una vez (más barato que pedirlas por separado).</summary>
    (double Height, double? Water) Probe(Vector3 dir);
}

/// <summary>[CourseGround] con el muestreador del terreno (con su atlas: lagos).</summary>
public partial class SamplerCourseGround : CourseGround
{
    public readonly TerrainSampler Sampler;

    public SamplerCourseGround(TerrainSampler sampler)
    {
        this.Sampler = sampler;
    }

    public double Radius
    {
        get => Sampler.Config.Radius;
    }

    public double Height(Vector3 dir)
    {
        return Sampler.Elevation(dir.X, dir.Y, dir.Z) * Sampler.Config.MaxElevation;
    }

    public double? WaterLevel(Vector3 dir)
    {
        return Probe(dir).Water;
    }

    public (double Height, double? Water) Probe(Vector3 dir)
    {
        double h = Height(dir);
        if (h < 0L)
        {
            return (Height: h, Water: 0.0);
        }
        double? lake = Sampler.LakeLevel(dir.X, dir.Y, dir.Z);
        return (Height: h, Water: ((lake is not null) && h < lake.Value) ? (double?)(lake.Value) : (double?)(null));
    }
}

/// <summary>Circuitos de tierra y agua sobre el terreno (§2).</summary>
public static partial class TerrainCourse
{
    public const long Gates = 10;
    /// <summary>Tamaño del óvalo a escala completa (u).</summary>
    public const double LandLength = 700.0;
    /// <summary>Tamaño del óvalo a escala completa (u).</summary>
    public const double LandWidth = 380.0;
    public const double WaterLength = 600.0;
    public const double WaterWidth = 350.0;
    /// <summary>Cada cuánto se mira el terreno a lo largo del circuito (u).</summary>
    public const double SampleStep = 8.0;
    public const double MaxSlope = 0.45;
    public const double MinLand = 0.6;
    public const double MinDepth = 1.2;
    /// <summary>
    /// Agua que una montura de tierra vadea en un tramo (nunca en una
    /// puerta): los llanos tienen muchos charcos y lagunas.
    /// </summary>
    public const double MaxFord = 0.8;
    public const double LandGateHeight = 1.6;
    public const double WaterGateHeight = 1.2;
    public static readonly DartList<double> _scales = DartList<double>.Unmodifiable(new double[] { 1.0, 0.7, 0.5, 0.35, 0.25 });
    /// <summary>Rumbos que se prueban (de a 360° / [_turns], el pedido primero).</summary>
    public const long _turns = 12;
    /// <summary>
    /// Cuánto se puede correr cada puerta por el óvalo: escala del radio y
    /// giro (rad), en orden de preferencia.
    /// </summary>
    public static readonly DartList<double> _slides = DartList<double>.Unmodifiable(new double[] { 1.0, 0.85, 1.15, 0.7, 1.3, 0.55, 1.45 });
    public static readonly DartList<double> _nudges = DartList<double>.Unmodifiable(new double[] { 0.0, 0.12, -0.12, 0.24, -0.24 });

    /// <summary>
    /// El circuito de [kind] que sale de [at] hacia [forward], o null si no
    /// cabe (§2). Para [RaceKind.air] usar `RaceCourse.around`.
    /// </summary>
    public static RaceCourse Build(Vector3 at, Vector3 forward, RaceKind kind, CourseGround ground)
    {
        var up = at.Normalized();
        var f0 = forward - (up * forward.Dot(up));
        if (f0.Length2 < 1e-12)
        {
            f0 = up.Cross((System.Math.Abs(up.Y) < 0.9) ? Vector3.Create(0.0, 1.0, 0.0) : Vector3.Create(1.0, 0.0, 0.0));
        }
        f0.Normalize();
        var side0 = up.Cross(f0);
        side0.Normalize();
        for (long k = 0; k < _turns; k++)
        {
            double ang = (k * 2 * System.Math.PI) / _turns;
            var f = (f0 * System.Math.Cos(ang)) + (side0 * System.Math.Sin(ang));
            foreach (double hand in DartList<double>.Unmodifiable(new double[] { 1.0, -1.0 }))
            {
                var r = up.Cross(f);
                r.Scale(hand);
                foreach (double s in _scales)
                {
                    var c = _try(up, f, r, s, kind, ground);
                    if (c is not null)
                    {
                        return c;
                    }
                }
            }
        }
        return null;
    }

    public static RaceCourse _try(Vector3 up, Vector3 f, Vector3 r, double scale, RaceKind kind, CourseGround ground)
    {
        bool land = kind == RaceKind.Land;
        double len = (land ? LandLength : WaterLength) * scale;
        double wid = (land ? LandWidth : WaterWidth) * scale;
        double radius = ground.Radius;
        // El óvalo pasa por la salida (a = 0) y se abre hacia [r]; cada puerta
        // puede correrse hacia adentro o afuera ([k]) y por el óvalo ([a]).
        var center = (up * radius) + (r * (len / 2L));
        Vector3 dirAt(double a, double k)
        {
            return (center + (r * ((((-System.Math.Cos(a)) * len) / 2L) * k)) + (f * (((wid / 2L) * System.Math.Sin(a) + 60L * scale * System.Math.Sin(3L * a)) * k))).Normalized();
        }
        // Altura de la superficie donde va la montura, o null si no sirve.
        // Con [gate], una montura de tierra no vadea.
        double? surface(Vector3 d, bool gate = false)
        {
            (double Height, double? Water) p = ground.Probe(d);
            double h = p.Height;
            double? w = p.Water;
            if (land)
            {
                if (w is null)
                {
                    return (h >= MinLand) ? (double?)(h) : (double?)(null);
                }
                return ((!gate) && w.Value - h <= MaxFord) ? (double?)(w.Value) : (double?)(null);
            }
            return ((w is not null) && w.Value - h >= MinDepth) ? (double?)(w.Value) : (double?)(null);
        }
        // Si el tramo recto de [a] (a altura [ha]) a [b] se puede correr.
        bool leg(Vector3 a, double ha, Vector3 b)
        {
            double span = (b - a).Length * radius;
            // El agua se mira más fino: un bajo angosto encalla a la montura.
            long n = System.Math.Max(2L, D.Ceil((span / (land ? SampleStep : SampleStep / 2L))));
            var prev2 = a;
            double prevH2 = ha;
            for (long i = 1; i <= n; i++)
            {
                var d = ((a * (1L - ((double)i / n))) + (b * ((double)i / n)));
                d.Normalize();
                double? h = surface(d);
                if (h is null)
                {
                    return false;
                }
                if (land)
                {
                    double step = (d - prev2).Length * radius;
                    if (step > 0L && (System.Math.Abs((h.Value - prevH2)) / step) > MaxSlope)
                    {
                        return false;
                    }
                }
                prev2 = d;
                prevH2 = h.Value;
            }
            return true;
        }
        var start = dirAt(0.0, 1.0);
        double? h0 = surface(start, gate: true);
        if (h0 is null)
        {
            return null;
        }
        double lift = land ? LandGateHeight : WaterGateHeight;
        DartList<RaceRing> rings = new DartList<RaceRing>();
        var prev = start;
        double prevH = h0.Value;
        for (long g = 1; g <= Gates; g++)
        {
            double a = (2L * System.Math.PI * g) / Gates;
            Vector3 pick = default;
            double? pickH = default;
            if (g == Gates)
            {
                // La última es la línea de salida: la meta.
                if (leg(prev, prevH, start))
                {
                    pick = start;
                    pickH = h0.Value;
                }
            }
            else
            {
                foreach (double k in _slides)
                {
                    foreach (double j in _nudges)
                    {
                        var d = dirAt(a + j, k);
                        double? h = surface(d, gate: true);
                        if ((h is null) || (!leg(prev, prevH, d)))
                        {
                            continue;
                        }
                        pick = d;
                        pickH = h.Value;
                        goto searchBreak;
                    }
                    searchContinue: ;
                }
                searchBreak: ;
            }
            if ((pick is null) || (pickH is null))
            {
                return null;
            }
            var tangent = dirAt(a + 0.02, 1.0) - dirAt(a - 0.02, 1.0);
            tangent.Sub(pick * tangent.Dot(pick));
            rings.Add(new RaceRing(pick * (radius + pickH.Value + lift), tangent.Normalized()));
            prev = pick;
            prevH = pickH.Value;
        }
        return new RaceCourse(default(RaceCourse.CtorCustom), rings, start * (radius + h0.Value + lift), f.Clone());
    }

    /// <summary>Largo de una vuelta: de la salida por todas las puertas (u).</summary>
    public static double LapLength(RaceCourse c)
    {
        double total = 0.0;
        var prev = c.Start;
        foreach (var ring in c.Rings)
        {
            total += prev.DistanceTo(ring.Center);
            prev = ring.Center;
        }
        return total;
    }
}
