// Traducido de features/trailer/domain/lake_view.dart.
#nullable disable
namespace Worldloom.Features.Trailer.Domain;


/// <summary>
/// Busca [LakeView] cerca de un punto. No conoce el mundo: pregunta por
/// direcciones unitarias del planeta con [calmWater] (agua quieta que
/// refleja: lagos y ríos al nivel del mar, no el mar abierto ni los lagos
/// de montaña), [elevation] (alto del suelo sobre el mar, u) y [forest].
/// </summary>
public partial class LakeViewFinder
{
    /// <summary>A qué distancia del agua se para el viajero (u).</summary>
    public const double Edge = 1.6;
    /// <summary>Alto de los ojos sobre el suelo (u).</summary>
    public const double Eye = 1.7;
    /// <summary>Agua delante: ni charco ni mar (u).</summary>
    public const double MinOpen = 45.0;
    /// <summary>Agua delante: ni charco ni mar (u).</summary>
    public const double MaxOpen = 420.0;
    /// <summary>La montaña: al menos este ángulo sobre los ojos.</summary>
    public const double MinPeak = 0.06981317007977318;
    /// <summary>La montaña: al menos este ángulo sobre los ojos.</summary>
    public const double GoodPeak = 0.20943951023931953;
    /// <summary>Hasta dónde se mira la montaña.</summary>
    public const double PeakReach = 7000.0;
    /// <summary>El paso de la grilla de búsqueda y el tamaño de las celdas de agua.</summary>
    public const double GridStep = 70.0;
    /// <summary>El paso de la grilla de búsqueda y el tamaño de las celdas de agua.</summary>
    public const double Cell = 260.0;
    public readonly System.Func<Vector3, bool> CalmWater;
    public readonly System.Func<Vector3, double> Elevation;
    public readonly System.Func<Vector3, bool> Forest;
    public readonly double Radius;

    public LakeViewFinder(System.Func<Vector3, bool> calmWater, System.Func<Vector3, double> elevation, System.Func<Vector3, bool> forest, double radius)
    {
        this.CalmWater = calmWater;
        this.Elevation = elevation;
        this.Forest = forest;
        this.Radius = radius;
    }

    public Vector3 _walk(Vector3 from, Vector3 t, double u)
    {
        return ((from * Radius) + (t * u)).Normalized();
    }

    /// <summary>El mejor lugar a [reach] u de [from], o null.</summary>
    public (double Distance, Vector3 Look, double Open, Vector3 Peak, double PeakAngle, double PeakDistance, double PeakHeight, double Score, Vector3 Stand, double Trees)? Find(Vector3 from, double reach = 5000.0)
    {
        var up = from.Normalized();
        var e1 = TangentOf(up);
        var e2 = up.Cross(e1);
        e2.Normalize();
        var seen = new DartSet<(long, long)>();
        (double Distance, Vector3 Look, double Open, Vector3 Peak, double PeakAngle, double PeakDistance, double PeakHeight, double Score, Vector3 Stand, double Trees)? best = default;
        for (double x = -reach; x <= reach; x += GridStep)
        {
            for (double y = -reach; y <= reach; y += GridStep)
            {
                double rho = System.Math.Sqrt(x * x + y * y);
                if (rho > reach)
                {
                    continue;
                }
                (long, long) key = (D.Floor((x / Cell)), D.Floor((y / Cell)));
                if (seen.Contains(key))
                {
                    continue;
                }
                var d = ((up * Radius) + (e1 * x) + (e2 * y)).Normalized();
                if (!CalmWater(d))
                {
                    continue;
                }
                seen.Add(key);
                (double Distance, Vector3 Look, double Open, Vector3 Peak, double PeakAngle, double PeakDistance, double PeakHeight, double Score, Vector3 Stand, double Trees)? v = _bestAround(d, distance: rho, reach: reach);
                if ((v is not null) && ((best is null) || v.Value.Score > best.Value.Score))
                {
                    best = v.Value;
                }
            }
        }
        return best;
    }

    /// <summary>Desde un punto del agua: las orillas de alrededor, mirando al agua.</summary>
    public (double Distance, Vector3 Look, double Open, Vector3 Peak, double PeakAngle, double PeakDistance, double PeakHeight, double Score, Vector3 Stand, double Trees)? _bestAround(Vector3 water, double distance, double reach)
    {
        var e1 = TangentOf(water);
        var e2 = water.Cross(e1);
        e2.Normalize();
        (double Distance, Vector3 Look, double Open, Vector3 Peak, double PeakAngle, double PeakDistance, double PeakHeight, double Score, Vector3 Stand, double Trees)? best = default;
        for (long i = 0; i < 10; i++)
        {
            double a = ((double)i / 10) * 2L * System.Math.PI;
            var t = (e1 * System.Math.Cos(a)) + (e2 * System.Math.Sin(a));
            double? shore = default;
            for (double u = 3.0; u <= 160L; u += 3L)
            {
                if (!CalmWater(_walk(water, t, u)))
                {
                    shore = u;
                    break;
                }
            }
            if (shore is null)
            {
                continue;
            }
            // Afinar la orilla (1 u).
            double s = shore.Value;
            while (s > 0L && (!CalmWater(_walk(water, t, s - 1L))))
            {
                s -= 1L;
            }
            var stand = _walk(water, t, s + Edge);
            double h = Elevation(stand);
            if (h < 0L || h > 3L)
            {
                continue;
            }
            var back = _walk(water, t, s + Edge + 3L);
            if (System.Math.Abs((Elevation(back) - h)) > 1.5 || CalmWater(back))
            {
                continue;
            }
            // Mirando al agua (−t), y un poco a cada lado.
            foreach (double yaw in DartList<double>.Unmodifiable(new double[] { 0.0, -0.35, 0.35, -0.7, 0.7 }))
            {
                var up = stand;
                var into = (-t) - (up * (-t).Dot(up));
                into.Normalize();
                var side = up.Cross(into);
                side.Normalize();
                var look = ((into * System.Math.Cos(yaw)) + (side * System.Math.Sin(yaw)));
                look.Normalize();
                (double Distance, Vector3 Look, double Open, Vector3 Peak, double PeakAngle, double PeakDistance, double PeakHeight, double Score, Vector3 Stand, double Trees)? v = _score(stand, look, h, distance: distance + (s + Edge), reach: reach);
                if ((v is not null) && ((best is null) || v.Value.Score > best.Value.Score))
                {
                    best = v.Value;
                }
            }
        }
        return best;
    }

    public (double Distance, Vector3 Look, double Open, Vector3 Peak, double PeakAngle, double PeakDistance, double PeakHeight, double Score, Vector3 Stand, double Trees)? _score(Vector3 stand, Vector3 look, double h, double distance, double reach)
    {
        // Agua delante hasta la orilla de enfrente.
        double? open = default;
        for (double u = 4.0; u <= MaxOpen + 10L; u += 6L)
        {
            if (!CalmWater(_walk(stand, look, u)))
            {
                open = u;
                break;
            }
        }
        if ((open is null) || open.Value < MinOpen)
        {
            return null;
        }
        // Los primeros metros, agua sí o sí (el reflejo).
        foreach (double u in DartList<double>.Unmodifiable(new double[] { 3.0, 8.0, 14.0, 22.0 }))
        {
            if (!CalmWater(_walk(stand, look, u)))
            {
                return null;
            }
        }
        // La montaña: el mayor ángulo sobre los ojos detrás de la orilla.
        double eyeH = h + Eye;
        double peak = -1.0;
        double peakAt = 0.0;
        var peakDir = stand;
        for (double u = open.Value + 20L; u <= PeakReach; u *= 1.12)
        {
            var d = _walk(stand, look, u);
            double e = Elevation(d);
            // La curvatura del planeta baja lo lejano (u² / 2R).
            double drop = (u * u) / (2L * Radius);
            double ang = System.Math.Atan2(e - eyeH - drop, u);
            if (ang > peak)
            {
                peak = ang;
                peakAt = u;
                peakDir = d;
            }
        }
        if (peak < MinPeak)
        {
            return null;
        }
        // Bosque en la orilla de enfrente.
        var side = stand.Cross(look);
        side.Normalize();
        long trees = 0;
        long all = 0;
        foreach (double along in DartList<double>.Unmodifiable(new double[] { 8.0, 25.0, 50.0 }))
        {
            foreach (double across in DartList<double>.Unmodifiable(new double[] { -60.0, -25.0, 0.0, 25.0, 60.0 }))
            {
                var p = ((stand * Radius) + (look * (open.Value + along)) + (side * across)).Normalized();
                all++;
                if ((!CalmWater(p)) && Forest(p))
                {
                    trees++;
                }
            }
        }
        double treeShare = (double)trees / all;
        double m = D.Clamp((double)(peak / GoodPeak), 0.0, 1.4);
        // Ni tan cerca (se ve solo el cerro) ni tan lejos (bruma).
        double far = (peakAt < 300L) ? 0.4 : (peakAt > 4500L) ? 0.6 : 1.0;
        double openScore = (open.Value > 80L && open.Value < 320L) ? 0.3 : 0.1;
        // Una montaña de verdad (el relieve llega a ~200 u), no un cerrito.
        double peakH = Elevation(peakDir);
        double tall = D.Clamp((double)(peakH / 150L), 0.0, 1.2);
        double score = m * far + tall * 0.6 + treeShare * 0.6 + openScore - (distance / reach) * 0.35;
        var peakPos = peakDir * (Radius + peakH);
        return (Distance: distance, Look: look, Open: open.Value, Peak: peakPos, PeakAngle: peak, PeakDistance: peakAt, PeakHeight: peakH, Score: score, Stand: stand * (Radius + h), Trees: treeShare);
    }

    public static Vector3 TangentOf(Vector3 up)
    {
        Vector3 a = (System.Math.Abs(up.X) < 0.9) ? Vector3.Create(1.0, 0.0, 0.0) : Vector3.Create(0.0, 1.0, 0.0);
        var o1_ = (a - (up * a.Dot(up)));
        o1_.Normalize();
        return o1_;
    }
}
