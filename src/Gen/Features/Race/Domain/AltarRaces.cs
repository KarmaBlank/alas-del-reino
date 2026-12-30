// Traducido de features/race/domain/altar_races.dart.
#nullable disable
namespace Worldloom.Features.Race.Domain;


/// <summary>
/// Las tres carreras que larga el altar de la base
/// (`carreras_tierra_agua.md` §5.1). Función pura de dónde está el altar
/// y del terreno: la misma base da siempre los mismos circuitos.
/// </summary>
public partial class AltarRaces
{
    public const double _golden = 2.399963229728653;
    /// <summary>La aérea sale siempre (como un santuario).</summary>
    public readonly (Vector3 At, Vector3 Forward) Air;
    /// <summary>La de tierra, desde el altar; null si ahí no cabe un circuito.</summary>
    public readonly (Vector3 At, Vector3 Forward)? Land;
    /// <summary>
    /// La de agua, desde el agua honda más cercana a ≤
    /// [RaceTracks.waterReach] u; null si no hay o no cabe.
    /// </summary>
    public readonly (Vector3 At, Vector3 Forward)? Water;
    /// <summary>Los circuitos ya armados (para mostrar su salida sin volver a armar).</summary>
    public readonly RaceCourse LandCourse;
    /// <summary>Los circuitos ya armados (para mostrar su salida sin volver a armar).</summary>
    public readonly RaceCourse WaterCourse;

    public AltarRaces((Vector3 At, Vector3 Forward) air, (Vector3 At, Vector3 Forward)? land = default, (Vector3 At, Vector3 Forward)? water = default, RaceCourse landCourse = null, RaceCourse waterCourse = null)
    {
        this.Air = air;
        this.Land = land;
        this.Water = water;
        this.LandCourse = landCourse;
        this.WaterCourse = waterCourse;
    }

    /// <summary>
    /// El rumbo de salida de un altar en [at]: sale de su lugar (redondeado
    /// a 1 u), así es siempre el mismo y el mejor tiempo sirve.
    /// </summary>
    public static Vector3 ForwardAt(Vector3 at)
    {
        var up = at.Normalized();
        Vector3 helper = (System.Math.Abs(up.Y) < 0.9) ? Vector3.Create(0.0, 1.0, 0.0) : Vector3.Create(1.0, 0.0, 0.0);
        var e1 = up.Cross(helper);
        e1.Normalize();
        var e2 = up.Cross(e1);
        e2.Normalize();
        long h = 17;
        foreach (double v in DartList<double>.Of(new double[] { at.X, at.Y, at.Z }))
        {
            h = (h * 31 + D.Round(v)) & 0x3fffffff;
        }
        double a = (D.Mod(h, 997)) * _golden;
        return (e1 * System.Math.Cos(a)) + (e2 * System.Math.Sin(a));
    }

    /// <summary>
    /// Las salidas desde un altar en [at] (posición en el mundo). Arma los
    /// dos circuitos sobre el terreno para saber si caben (~20 ms cada
    /// uno): llamarlo en un isolate.
    /// </summary>
    public static AltarRaces Plan(Vector3 at, CourseGround ground)
    {
        var forward = ForwardAt(at);
        var up = at.Normalized();
        var land = TerrainCourse.Build(at: up, forward: forward, kind: RaceKind.Land, ground: ground);
        (Vector3 At, Vector3 Forward)? water = default;
        RaceCourse waterCourse = default;
        var w = RaceTracks.NearestWater(up, ground);
        if (w is not null)
        {
            // Corre a lo largo de la costa, como el muelle de una pista.
            var toWater = w - (up * w.Dot(up));
            Vector3 along = (toWater.Length2 > 1e-14) ? (D.Also(up.Cross(toWater.Normalized()), o1_ => { o1_.Normalize(); })) : forward;
            var course = TerrainCourse.Build(at: w, forward: along, kind: RaceKind.Water, ground: ground);
            if (course is not null)
            {
                waterCourse = course;
                double level = ground.Probe(w).Water ?? 0.0;
                water = (At: w * (ground.Radius + level), Forward: along);
            }
        }
        return new AltarRaces(air: (At: at.Clone(), Forward: forward), land: (land is null) ? ((Vector3 At, Vector3 Forward)?)(null) : ((Vector3 At, Vector3 Forward)?)((At: at.Clone(), Forward: forward)), water: water, landCourse: land, waterCourse: waterCourse);
    }

    /// <summary>
    /// Hacia dónde queda [to] visto desde [from] mirando a [facing], en
    /// palabras («adelante», «a la izquierda»…). En un planeta no hay un
    /// norte que se vea, así que se dice respecto de la cámara.
    /// </summary>
    public static string Bearing(Vector3 from, Vector3 to, Vector3 facing)
    {
        var up = from.Normalized();
        var ahead = facing - (up * facing.Dot(up));
        if (ahead.Length2 < 1e-10)
        {
            return "cerca";
        }
        ahead.Normalize();
        // Como la cámara (`FollowCamera.project`): derecha = arriba × adelante.
        var right = up.Cross(ahead);
        right.Normalize();
        var d = to.Normalized() - up;
        double a = System.Math.Atan2(d.Dot(right), d.Dot(ahead));
        // 0 adelante, + derecha
        var names = DartList<string>.Unmodifiable(new string[]
        {
            "adelante",
            "adelante a la derecha",
            "a la derecha",
            "atrás a la derecha",
            "atrás",
            "atrás a la izquierda",
            "a la izquierda",
            "adelante a la izquierda",
        });
        long i = D.Round((a / (System.Math.PI / 4L)));
        return names[D.Mod(((D.Mod(i, 8)) + 8), 8)];
    }
}
