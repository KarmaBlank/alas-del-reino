// Traducido de features/weather/domain/snow_trails.dart.
#nullable disable
namespace Worldloom.Features.Weather.Domain;


/// <summary>
/// Un tramo de huella en la nieve (`clima.md` §10.8): de [a] a [b], de
/// ancho [width] (u, medio ancho), hecho al tiempo [time] (el último
/// paso). Los angostos (el viajero) se dibujan como pisadas; los anchos
/// (criaturas, el ave posada), como surco.
/// </summary>
public partial class SnowTrail
{
    public readonly Vector3 A;
    public Vector3 B;
    public readonly double Width;
    public double Time;

    public SnowTrail(Vector3 a, Vector3 b, double width, double time)
    {
        this.A = a;
        this.B = b;
        this.Width = width;
        this.Time = time;
    }

    public double Length
    {
        get => (B - A).Length;
    }
}

/// <summary>
/// Las huellas recientes en la nieve: pocas ([capacity]) y cerca de la
/// cámara, para que el shader del terreno baje la nieve ahí. Cada cosa
/// que pisa ([step]) alarga su tramo abierto hasta [maxLength] o hasta
/// doblar; al levantarse (vuela, nada) se cierra. La nieve que cae las
/// va rellenando: se borran a los [refill] s (más rápido si nieva).
///
/// Es solo dibujo, de cada PC: los demás se ven porque sus posiciones ya
/// llegan por la red; no viaja nada nuevo.
/// </summary>
public partial class SnowTrails
{
    /// <summary>Tramos como mucho (los uniformes del shader, `terrain.fmat`).</summary>
    public const long Capacity = 16;
    /// <summary>Largo máximo de un tramo (u) y paso mínimo para alargarlo.</summary>
    public const double MaxLength = 1.2;
    /// <summary>Largo máximo de un tramo (u) y paso mínimo para alargarlo.</summary>
    public const double MinStep = 0.04;
    /// <summary>Más que esto de giro (coseno) cierra el tramo y abre otro.</summary>
    public const double BendCos = 0.94;
    /// <summary>Un salto más largo que esto (teletransporte, red) no deja huella.</summary>
    public const double MaxJump = 1.5;
    /// <summary>Segundos hasta rellenarse sin nevar y nevando fuerte.</summary>
    public const double Refill = 150.0;
    /// <summary>Segundos hasta rellenarse sin nevar y nevando fuerte.</summary>
    public const double RefillSnowing = 35.0;
    public readonly DartList<SnowTrail> Trails = new DartList<SnowTrail>();
    public readonly DartMap<object, SnowTrail> _open = new DartMap<object, SnowTrail>();
    public readonly DartMap<object, Vector3> _last = new DartMap<object, Vector3>();

    /// <summary>
    /// [id] está en [p]: si [touching] (pisa nieve), deja huella de medio
    /// ancho [width]; si no, se cierra su tramo.
    /// </summary>
    public void Step(object id, Vector3 p, double width, bool touching, double time)
    {
        var last = _last[id];
        _last[id] = p.Clone();
        if ((!touching) || (last is null) || (p - last).Length > MaxJump)
        {
            _open.Remove(id);
            return;
        }
        var open = _open[id];
        if ((open is not null) && Trails.Contains(open))
        {
            double moved = (p - open.B).Length;
            if (moved < MinStep)
            {
                open.Time = time;
                return;
            }
            var dirOld = open.B - open.A;
            var dirNew = p - open.B;
            bool straight = dirOld.Length2 < 1e-8 || dirOld.Normalized().Dot(dirNew.Normalized()) > BendCos;
            if (straight && (p - open.A).Length <= MaxLength)
            {
                open.B = p.Clone();
                open.Time = time;
                return;
            }
            // Dobló o ya es largo: el tramo nuevo empieza donde acabó el otro.
            _start(id, open.B.Clone(), p, width, time);
            return;
        }
        if ((p - last).Length < MinStep)
        {
            _start(id, last.Clone(), last.Clone(), width, time);
            return;
        }
        _start(id, last.Clone(), p, width, time);
    }

    public void _start(object id, Vector3 a, Vector3 b, double width, double time)
    {
        var t = new SnowTrail(a, b.Clone(), width, time);
        Trails.Add(t);
        _open[id] = t;
        if (Trails.Length > Capacity)
        {
            var old = Trails.RemoveAt(0L);
            _open.RemoveWhere((object _1, SnowTrail v) => D.Identical(v, old));
        }
    }

    /// <summary>Olvida a [id] (se fue del mundo).</summary>
    public void Forget(object id)
    {
        _open.Remove(id);
        _last.Remove(id);
    }

    /// <summary>
    /// Cuánto se nota cada tramo (1 recién hecho, 0 ya relleno) con [snowing]
    /// (0..1) cayendo.
    /// </summary>
    public static double Freshness(SnowTrail t, double time, double snowing = 0.0)
    {
        double span = Refill + (RefillSnowing - Refill) * D.Clamp((double)snowing, 0.0, 1.0);
        return D.Clamp((double)(1L - ((time - t.Time) / span)), 0.0, 1.0);
    }

    /// <summary>Borra los rellenos y los que quedaron a más de [far] u de [camera].</summary>
    public void Prune(double time, Vector3 camera, double snowing = 0.0, double far = 60.0)
    {
        Trails.RemoveWhere((SnowTrail t) => Freshness(t, time, snowing: snowing) <= 0L || (t.B - camera).Length > far);
        _open.RemoveWhere((object _1, SnowTrail v) => !Trails.Contains(v));
    }

    /// <summary>
    /// Cuánto bajó la nieve en [p] (0..1): dentro de algún tramo, su
    /// frescura (lo mismo que dibuja el shader, sin el dibujo de pisadas).
    /// </summary>
    public double PressedAt(Vector3 p, double time, double snowing = 0.0)
    {
        double best = 0.0;
        foreach (var t in Trails)
        {
            var ab = t.B - t.A;
            double l2 = ab.Length2;
            double u = (l2 < 1e-10) ? 0.0 : D.Clamp((double)((p - t.A).Dot(ab) / l2), 0.0, 1.0);
            double d = (t.A + (ab * u) - p).Length;
            if (d > t.Width)
            {
                continue;
            }
            best = System.Math.Max(best, Freshness(t, time, snowing: snowing));
        }
        return best;
    }
}
