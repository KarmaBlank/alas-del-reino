// Traducido de features/creatures/domain/mount_camera.dart.
#nullable disable
namespace Worldloom.Features.Creatures.Domain;


/// <summary>
/// La cámara en 3.ª persona montado en una criatura (`criaturas.md`
/// §7.3.3): tan lejos que se vea entera con el jinete (como el ave) y que
/// quede detrás de la grupa y de la cola, nunca dentro del cuerpo.
///
/// `FollowCamera` se pone a 1,3 × tamaño detrás del jinete y 0,5 × tamaño
/// encima (con la rueda en ×1). Dart puro.
/// </summary>
public partial class MountCamera
{
    /// <summary>El tamaño de cámara a pie (`TravelerBody.cameraSize`): el piso.</summary>
    public const double FootSize = 1.8;
    /// <summary>Distancia de la cámara detrás del jinete por unidad de tamaño.</summary>
    public const double Behind = 1.3;
    /// <summary>Aire que queda entre la cámara y lo último del cuerpo (u).</summary>
    public const double Margin = 0.7;
    /// <summary>Cuánto del largo de la cola cuenta hacia atrás: se curva y se alza.</summary>
    public const double TailShare = 0.6;
    /// <summary>
    /// Tope para las nadadoras sin patas (§7.3.6): la cola va en el agua,
    /// detrás y abajo, y con la silla en el cuello la cámara cerca no la
    /// toca; así queda centrada en el jinete y no a 7 u (antes, ~5 × 1,3).
    /// </summary>
    public const double SwimmerCap = 2.5;
    /// <summary>
    /// Campo de visión vertical de la cámara en 3.ª persona
    /// (`FollowCamera._baseFov`, 50°) y cuánto de él ocupa la criatura.
    /// </summary>
    public const double FovY = 0.8726646259971648;
    /// <summary>
    /// Campo de visión vertical de la cámara en 3.ª persona
    /// (`FollowCamera._baseFov`, 50°) y cuánto de él ocupa la criatura.
    /// </summary>
    public const double Fill = 0.85;
    /// <summary>
    /// Altura de los ojos del jinete sobre la silla (u): el ancla que mira
    /// la cámara.
    /// </summary>
    public const double RiderEyes = 0.3;
    /// <summary>
    /// Distancia de la cámara al jinete por unidad de tamaño
    /// (`FollowCamera`: 1,3 atrás y 0,5 arriba).
    /// </summary>
    public static readonly double PerSize = System.Math.Sqrt(Behind * Behind + 0.25);
    /// <summary>Pantalla ancha: el campo horizontal sale del vertical con 16:9.</summary>
    public const double Aspect = 1.7777777777777777;

    /// <summary>
    /// Lo que se extiende el cuerpo detrás de la silla (u, en reposo): la
    /// columna desde la silla hasta la grupa más parte de la cola más larga.
    /// </summary>
    public static double RearReach(CreatureBody b)
    {
        var spine = b.Spine;
        double at = b.SaddleAt;
        double rear = 0.0;
        for (long i = 0; i < spine.Count - 1; i++)
        {
            // Tramo i → i+1; solo lo que queda detrás de la silla.
            double from = System.Math.Max(at, (double)i);
            double share = D.Clamp((double)((i + 1) - from), 0.0, 1.0);
            rear += spine.Lengths[i] * share;
        }
        double tail = 0.0;
        foreach (var t in b.Tails)
        {
            tail = System.Math.Max(tail, t.RestLength);
        }
        return rear + D.R(spine.Radii.Last) + tail * TailShare;
    }

    /// <summary>
    /// Los puntos que tienen que verse montado en [b] (en reposo): cada
    /// eslabón de la columna y de las colas, con su radio hacia afuera, y
    /// los pies en el suelo bajo la silla. [eye]: los ojos del jinete.
    /// </summary>
    public static DartList<(Vector3, double)> _points(CreatureBody b, Vector3 eye)
    {
        var up = b.Ground.Normal;
        DartList<(Vector3, double)> @out = new DartList<(Vector3, double)>();
        var spine = b.Spine;
        for (long i = 0; i < spine.Count; i++)
        {
            @out.Add((spine.Point(i), spine.Radii[i]));
        }
        foreach (var t in b.Tails)
        {
            for (long i = 0; i < t.Count; i++)
            {
                @out.Add((t.Point(i), t.Radii[i]));
            }
        }
        // Los pies, hasta donde llegan sus patas: montándola en pleno vuelo el suelo
        // está a cientos de metros y la cámara se iba al máximo (dueño, 2027-01-01).
        double legs = b.Genome.LegLength;
        double h = System.Math.Min((eye - b.Ground.Point).Dot(up), legs + b.SaddleGirth * 2 + RiderEyes);
        @out.Add((eye - (up * h), 0.0));
        return @out;
    }

    /// <summary>
    /// Si con tamaño de cámara [size] todo [b] cabe en [fill] del campo
    /// de visión, mirando hacia [fwd].
    /// </summary>
    public static bool _fits(CreatureBody b, double size, Vector3 eye, Vector3 fwd, DartList<(Vector3, double)> pts)
    {
        var up = b.Ground.Normal;
        var cam = eye - (fwd * (Behind * size)) + (up * (0.5 * size));
        var dir = (eye - cam);
        dir.Normalize();
        var right = dir.Cross(up);
        right.Normalize();
        var camUp = right.Cross(dir);
        camUp.Normalize();
        double tv = System.Math.Tan(0.5 * FovY * Fill);
        double th = System.Math.Tan(System.Math.Atan(System.Math.Tan(0.5 * FovY) * Aspect) * Fill);
        foreach (var it1_ in pts)
        {
            var p = it1_.Item1;
            double r = it1_.Item2;
            var v = p - cam;
            double along = v.Dot(dir);
            if (along < r + 0.2)
            {
                return false;
            }
            if (((System.Math.Abs(v.Dot(camUp)) + r) / along) > tv)
            {
                return false;
            }
            if (((System.Math.Abs(v.Dot(right)) + r) / along) > th)
            {
                return false;
            }
        }
        return true;
    }

    /// <summary>
    /// El tamaño más chico con el que la criatura entera, con el jinete,
    /// cabe en pantalla (`criaturas.md` §7.3.3, dueño obra-v3: «tiene que
    /// verse completa la criatura con el jinete, como el ave»).
    /// </summary>
    public static double FrameFor(CreatureBody b)
    {
        var up = b.Ground.Normal;
        var eye = b.SaddleSpine;
        eye.AddScaled(up, b.SaddleGirth + RiderEyes);
        var f = b.Forward - (up * b.Forward.Dot(up));
        Vector3 fwd = (f.Length2 > 1e-8) ? f.Normalized() : Vector3.Create(1.0, 0.0, 0.0);
        var pts = _points(b, eye);
        double lo = 0.5;
        double hi = 20.0;
        if (!_fits(b, hi, eye, fwd, pts))
        {
            return hi;
        }
        for (long k = 0; k < 24; k++)
        {
            double mid = 0.5 * (lo + hi);
            if (_fits(b, mid, eye, fwd, pts))
            {
                hi = mid;
            }
            else
            {
                lo = mid;
            }
        }
        return hi;
    }

    /// <summary>El tamaño que se le pasa a `FollowCamera.update` montado en [b].</summary>
    public static double SizeFor(CreatureBody b)
    {
        double rule = System.Math.Max(System.Math.Max(FootSize, (RearReach(b) + Margin) / Behind), FrameFor(b));
        var s = b.Genome.Species;
        // Sin patas la silla va en el cuello o el lomo y la cola queda lejos,
        // en el agua o en el suelo: la cámara no se aleja por ella.
        return (s.LegCount == 0) ? System.Math.Min(rule, SwimmerCap) : rule;
    }
}
