// Traducido de features/trailer/domain/trailer_plan.dart.
#nullable disable
namespace Worldloom.Features.Trailer.Domain;


/// <summary>Los tiempos y las curvas del tráiler (`trailer.md` §3). Dart puro.</summary>
public static partial class TrailerPlan
{
    /// <summary>Imagen quieta antes de la acción (s).</summary>
    public const double StillSec = 2.5;
    /// <summary>
    /// El día en 1.ª persona (s) y cuánto gira la vista (rad) y sube. La
    /// toma quieta mira [dayYaw] a la izquierda de la montaña; el giro la
    /// centra.
    /// </summary>
    public const double DaySec = 3.5;
    public const double DayYaw = 0.24434609527920614;
    public const double DayPitch = -0.03;
    /// <summary>
    /// El timelapse (s) y las horas por defecto (v1: de la tarde dorada a
    /// la mañana; la v2 elige la hora por el sol del lugar).
    /// </summary>
    public const double NightSec = 4.6;
    public const double StartHour = 16.85;
    public const double EndHour = 7.4;
    /// <summary>
    /// La noche del timelapse: del anochecer al alba se le da casi la mitad
    /// del tiempo (que se note: estrellas), el día pasa rápido.
    /// </summary>
    public const double DuskHour = 19.6;
    /// <summary>
    /// La noche del timelapse: del anochecer al alba se le da casi la mitad
    /// del tiempo (que se note: estrellas), el día pasa rápido.
    /// </summary>
    public const double DawnHour = 5.3;
    public const double DuskAt = 0.3;
    public const double DawnAt = 0.74;
    /// <summary>
    /// El ave se llama a los [callAt] s del timelapse (llega cuando
    /// amanece) y la toma la espera hasta [mountWait] s.
    /// </summary>
    public const double CallAt = 3.0;
    /// <summary>
    /// El ave se llama a los [callAt] s del timelapse (llega cuando
    /// amanece) y la toma la espera hasta [mountWait] s.
    /// </summary>
    public const double MountWait = 6.0;
    /// <summary>
    /// La subida (s) y la altura sobre el mar a la que se suelta: encima de
    /// la capa alta de nubes (360–510 u, `clouds.md` §12).
    /// </summary>
    public const double ClimbSec = 11.0;
    /// <summary>
    /// La subida (s) y la altura sobre el mar a la que se suelta: encima de
    /// la capa alta de nubes (360–510 u, `clouds.md` §12).
    /// </summary>
    public const double ReleaseAboveSea = 720.0;
    /// <summary>Lo que avanza el ave hacia el titán mientras sube (u).</summary>
    public const double ClimbReach = 170.0;
    /// <summary>
    /// La caída: cuándo se llama al ave (s desde que te sueltas), el tope
    /// para que te atrape, y de qué a qué distancia se aleja la cámara.
    /// </summary>
    public const double FallCallAt = 2.4;
    /// <summary>
    /// La caída: cuándo se llama al ave (s desde que te sueltas), el tope
    /// para que te atrape, y de qué a qué distancia se aleja la cámara.
    /// </summary>
    public const double CatchWait = 8.0;
    /// <summary>
    /// En picada (W) los primeros segundos: cruza la nube alta de abajo. La
    /// picada del juego llega a 30 u/s (cruzar 300 u tomaba 10 s): en
    /// [plungeSec] s el guion baja [plungeDrop] u con easing y después
    /// sigue la física, ya abierto (S, ~8 u/s), y el ave lo atrapa.
    /// </summary>
    public const double FallDiveSec = 3.4;
    /// <summary>
    /// En picada (W) los primeros segundos: cruza la nube alta de abajo. La
    /// picada del juego llega a 30 u/s (cruzar 300 u tomaba 10 s): en
    /// [plungeSec] s el guion baja [plungeDrop] u con easing y después
    /// sigue la física, ya abierto (S, ~8 u/s), y el ave lo atrapa.
    /// </summary>
    public const double PlungeSec = 3.6;
    /// <summary>
    /// En picada (W) los primeros segundos: cruza la nube alta de abajo. La
    /// picada del juego llega a 30 u/s (cruzar 300 u tomaba 10 s): en
    /// [plungeSec] s el guion baja [plungeDrop] u con easing y después
    /// sigue la física, ya abierto (S, ~8 u/s), y el ave lo atrapa.
    /// </summary>
    public const double PlungeDrop = 280.0;
    /// <summary>
    /// Desde cuándo frena la caída abriéndose (S, la de verdad): en picada
    /// cae casi tan rápido como vuela el ave y no lo alcanza.
    /// </summary>
    public const double FallBrakeAt = 3.4;
    public const double FallCamFrom = 1.5;
    public const double FallCamTo = 7.0;
    public const double FallCamSec = 2.2;
    /// <summary>
    /// La bajada al lago (s) y a qué altura sobre el suelo la suelta el
    /// guion (el resto lo hace el ave).
    /// </summary>
    public const double DescendSec = 7.0;
    /// <summary>
    /// La bajada al lago (s) y a qué altura sobre el suelo la suelta el
    /// guion (el resto lo hace el ave).
    /// </summary>
    public const double HandOffAbove = 2.0;
    /// <summary>
    /// La cámara fija del final de la bajada: a esta altura sobre la orilla
    /// (u), bajo las copas de los árboles.
    /// </summary>
    public const double ShoreEye = 2.0;
    /// <summary>La pesca: carga (s) y lo que dura el plano del lago al final.</summary>
    public const double ChargeSec = 0.9;
    /// <summary>La pesca: carga (s) y lo que dura el plano del lago al final.</summary>
    public const double EndShotSec = 2.6;
    /// <summary>
    /// El cielo de la segunda mitad: más nubes, sin lluvia (la lluvia
    /// empieza en 0,42, `clima`).
    /// </summary>
    public const double CloudyIntensity = 0.32;
    /// <summary>El clima de la foto «con viento» de `--espejo` (`water.md` §14).</summary>
    public const double WindyIntensity = 0.8;
    /// <summary>Cuánto espera el terreno a cargar en el lugar antes de grabar (s).</summary>
    public const double SettleSec = 6.0;

    /// <summary>Ease in-out cúbico: 0 → 1 sin tirones al empezar ni al terminar.</summary>
    public static double Ease(double t)
    {
        double k = D.Clamp((double)t, 0.0, 1.0);
        return (k < 0.5) ? 4L * k * k * k : 1L - (D.Pow((-2L) * k + 2L, 3L) / 2L);
    }

    /// <summary>Ease in-out suave (smoothstep).</summary>
    public static double Smooth(double t)
    {
        double k = D.Clamp((double)t, 0.0, 1.0);
        return k * k * (3L - 2L * k);
    }

    /// <summary>
    /// La hora del timelapse con [k] 0..1: de [startHour] a [endHour] del
    /// día siguiente, siempre hacia adelante (0–24).
    /// </summary>
    public static double NightHour(double k)
    {
        return TimelapseHour(k, StartHour, EndHour);
    }

    /// <summary>
    /// La hora del timelapse con [k] 0..1, de [from] a [to] (del día
    /// siguiente si hace falta: siempre pasa una noche), siempre hacia
    /// adelante: rápido de día, despacio de noche ([duskAt]..[dawnAt]), con
    /// arranque y final suaves (curva cúbica monótona).
    /// </summary>
    public static double TimelapseHour(double k, double from, double to)
    {
        double span = D.Mod((to - from), 24L);
        if (span < 6L)
        {
            span += 24L;
        }
        double eDusk = D.Mod((DuskHour - from), 24L);
        double eDawn = eDusk + (D.Mod((DawnHour - DuskHour), 24L));
        double e = default;
        if (eDusk <= 0.5 || eDawn >= span - 0.5)
        {
            e = span * Ease(k);
        }
        else
        {
            e = Monotone(DartList<double>.Unmodifiable(new double[] { 0.0, DuskAt, DawnAt, 1.0 }), DartList<double>.Of(new double[] { 0.0, eDusk, eDawn, span }), D.Clamp((double)k, 0.0, 1.0));
        }
        return D.Mod((from + e), 24L);
    }

    /// <summary>
    /// Curva cúbica monótona (Fritsch–Carlson) por los puntos ([xs], [ys]),
    /// con pendiente cero en las puntas.
    /// </summary>
    public static double Monotone(DartList<double> xs, DartList<double> ys, double x)
    {
        long n = xs.Length;
        var d = D.Build(new DartList<double>(), l1_ =>
        {
            for (long i2 = 0; i2 < n - 1; i2++)
            {
                l1_.Add((ys[i2 + 1] - ys[i2]) / (xs[i2 + 1] - xs[i2]));
            }
        });
        var m = DartList<double>.Filled(n, 0.0);
        for (long i2 = 1; i2 < n - 1; i2++)
        {
            m[i2] = (d[i2 - 1] * d[i2] <= 0L) ? 0.0 : (d[i2 - 1] + d[i2]) / 2L;
        }
        for (long i2 = 0; i2 < n - 1; i2++)
        {
            if (d[i2] == 0)
            {
                m[i2] = m[i2 + 1] = 0.0;
                continue;
            }
            double a = m[i2] / d[i2];
            double b = m[i2 + 1] / d[i2];
            double h = a * a + b * b;
            if (h > 9L)
            {
                double t4 = 3L / System.Math.Sqrt(h);
                m[i2] = t4 * a * d[i2];
                m[i2 + 1] = t4 * b * d[i2];
            }
        }
        long i = 0;
        while (i < n - 2 && x > xs[i + 1])
        {
            i++;
        }
        double w = xs[i + 1] - xs[i];
        double t = D.Clamp((double)((x - xs[i]) / w), 0.0, 1.0);
        double t2 = t * t;
        double t3 = t2 * t;
        return (2L * t3 - 3L * t2 + 1L) * ys[i] + (t3 - 2L * t2 + t) * w * m[i] + ((-2L) * t3 + 3L * t2) * ys[i + 1] + (t3 - t2) * w * m[i + 1];
    }

    /// <summary>
    /// La altura (sobre el mar) de la subida con [k] 0..1, de [from] a
    /// [releaseAboveSea]: arranca suave, va rápido en medio y llega suave
    /// (smoothstep: la punta es 1,5 × la media, ~100 u/s; con el cúbico
    /// pasaba de 200).
    /// </summary>
    public static double ClimbAltitude(double from, double k)
    {
        return from + (ReleaseAboveSea - from) * Smooth(k);
    }

    /// <summary>
    /// La altura de la bajada con [k] 0..1, de [from] a [to]: empieza a
    /// caer de a poco y termina planeando (sin frenazo al final).
    /// </summary>
    public static double DescendAltitude(double from, double to, double k)
    {
        double e = 1L - D.Pow(1L - D.Clamp((double)k, 0.0, 1.0), 2.2);
        return from + (to - from) * (0.35 * Ease(k) + 0.65 * e);
    }

    /// <summary>Cuánto bajó la picada del guion a [t] s de soltarse (u).</summary>
    public static double Plunge(double t)
    {
        return PlungeDrop * Smooth(t / PlungeSec);
    }

    /// <summary>La distancia de la cámara en la caída a [t] s de soltarse.</summary>
    public static double FallCamDistance(double t)
    {
        return FallCamFrom + (FallCamTo - FallCamFrom) * Smooth(t / FallCamSec);
    }
}

/// <summary>
/// Busca la orilla de un lago cerca de [from] (una dirección unitaria del
/// planeta). No conoce el mundo: pregunta con [isLake] (agua de lago, no
/// mar), [isWater] y [ground] (radio del suelo o de la superficie del
/// agua) por direcciones unitarias. [radius] es el del planeta.
/// </summary>
public partial class ShoreFinder
{
    public const double MaxReach = 2000.0;
    public const double RingStep = 40.0;
    public const long Rays = 32;
    public const double MinShare = 0.6;
    public const double MaxSlope = 0.3;
    public const double MaxAbove = 2.5;
    public readonly System.Func<Vector3, bool> IsLake;
    public readonly System.Func<Vector3, bool> IsWater;
    public readonly System.Func<Vector3, double> Ground;
    public readonly double Radius;
    /// <summary>Centros de los titanes (para el puntaje: uno cerca, mejor).</summary>
    public readonly DartList<Vector3> Titans;

    public ShoreFinder(System.Func<Vector3, bool> isLake, System.Func<Vector3, bool> isWater, System.Func<Vector3, double> ground, double radius, DartList<Vector3> titans = null)
    {
        titans ??= new DartList<Vector3>();
        this.IsLake = isLake;
        this.IsWater = isWater;
        this.Ground = ground;
        this.Radius = radius;
        this.Titans = titans;
    }

    /// <summary>La dirección a [u] unidades sobre el suelo de [from] hacia [t].</summary>
    public Vector3 _walk(Vector3 from, Vector3 t, double u)
    {
        return ((from * Radius) + (t * u)).Normalized();
    }

    /// <summary>
    /// La mejor orilla alrededor de [from] (mejor, el centro de un lago)
    /// hasta [reach] u, o null si no hay.
    /// </summary>
    public (Vector3 Lake, double LakeShare, double Score, double Slope, Vector3 Stand)? Find(Vector3 from, double reach = 2000.0)
    {
        var up = from.Normalized();
        var e1 = _anyTangent(up);
        var e2 = up.Cross(e1);
        e2.Normalize();
        (Vector3 Lake, double LakeShare, double Score, double Slope, Vector3 Stand)? best = default;
        for (double rho = RingStep * 0.5; rho <= reach; rho += RingStep)
        {
            for (long i = 0; i < Rays; i++)
            {
                double a = ((double)i / Rays) * 2L * System.Math.PI;
                var t = (e1 * System.Math.Cos(a)) + (e2 * System.Math.Sin(a));
                var d = _walk(up, t, rho);
                if (!IsLake(d))
                {
                    continue;
                }
                (Vector3 Lake, double LakeShare, double Score, double Slope, Vector3 Stand)? spot = _shoreOf(d, distance: rho);
                if ((spot is not null) && ((best is null) || spot.Value.Score > best.Value.Score))
                {
                    best = spot.Value;
                }
            }
            // Una buena cerca basta: no seguir lejos (la carga del lugar).
            if ((best is not null) && best.Value.Score > 1.2 && rho > 200L)
            {
                break;
            }
        }
        return best;
    }

    /// <summary>Desde un punto del lago, la orilla más plana con el lago delante.</summary>
    public (Vector3 Lake, double LakeShare, double Score, double Slope, Vector3 Stand)? _shoreOf(Vector3 lake, double distance)
    {
        var up = lake;
        var e1 = _anyTangent(up);
        var e2 = up.Cross(e1);
        e2.Normalize();
        double water = Ground(lake);
        (Vector3 Lake, double LakeShare, double Score, double Slope, Vector3 Stand)? best = default;
        for (long i = 0; i < 16; i++)
        {
            double a = ((double)i / 16) * 2L * System.Math.PI;
            var t = (e1 * System.Math.Cos(a)) + (e2 * System.Math.Sin(a));
            // Camina hasta la tierra.
            double? shore = default;
            for (double u = 2.0; u <= 90L; u += 2L)
            {
                if (!IsWater(_walk(up, t, u)))
                {
                    shore = u;
                    break;
                }
            }
            if ((shore is null) || shore.Value < 14L)
            {
                continue;
            }
            var standDir = _walk(up, t, shore.Value + 3L);
            var aheadDir = _walk(up, t, shore.Value + 5L);
            if (IsWater(standDir) || IsWater(aheadDir))
            {
                continue;
            }
            double h = Ground(standDir);
            double slope = System.Math.Abs((Ground(aheadDir) - h)) / 2L;
            double above = h - water;
            if (slope > MaxSlope || above > MaxAbove || above < 0L)
            {
                continue;
            }
            // Lo que se ve del lago: un círculo de 25 u alrededor de un punto
            // a 12 u de la orilla, hacia adentro.
            var look = _walk(up, t, shore.Value - 12L);
            double share = _share(look);
            if (share < MinShare)
            {
                continue;
            }
            double titan = _nearestTitan(standDir * h);
            double score = share + (1L - (slope / MaxSlope)) * 0.4 - (distance / MaxReach) * 0.6 + ((titan < 3000L) ? (double)(0.4 * (1L - (titan / 3000L))) : (double)(0L));
            if ((best is null) || score > best.Value.Score)
            {
                best = (Lake: look * Ground(look), LakeShare: share, Score: score, Slope: slope, Stand: standDir * h);
            }
        }
        return best;
    }

    public double _share(Vector3 at)
    {
        var e1 = _anyTangent(at);
        var e2 = at.Cross(e1);
        e2.Normalize();
        long wet = 0;
        long all = 0;
        foreach (double u in DartList<double>.Unmodifiable(new double[] { 8.0, 16.0, 25.0 }))
        {
            for (long i = 0; i < 12; i++)
            {
                double a = ((double)i / 12) * 2L * System.Math.PI;
                all++;
                if (IsLake(_walk(at, (e1 * System.Math.Cos(a)) + (e2 * System.Math.Sin(a)), u)))
                {
                    wet++;
                }
            }
        }
        return (double)wet / all;
    }

    public double _nearestTitan(Vector3 p)
    {
        double best = DartDouble.Infinity;
        foreach (var c in Titans)
        {
            var flat = c.Normalized() * p.Length;
            best = System.Math.Min(best, flat.DistanceTo(p));
        }
        return best;
    }

    public static Vector3 _anyTangent(Vector3 up)
    {
        Vector3 a = (System.Math.Abs(up.X) < 0.9) ? Vector3.Create(1.0, 0.0, 0.0) : Vector3.Create(0.0, 1.0, 0.0);
        var o2_ = (a - (up * a.Dot(up)));
        o2_.Normalize();
        return o2_;
    }
}
