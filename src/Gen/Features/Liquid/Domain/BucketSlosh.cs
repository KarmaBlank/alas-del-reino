// Traducido de features/liquid/domain/bucket_slosh.dart.
#nullable disable
namespace Worldloom.Features.Liquid.Domain;


/// <summary>
/// El agua del balde lleno que chapotea un poco (`water.md` §12.4): la
/// superficie es un péndulo amortiguado que busca quedar nivelada con el
/// mundo y se ladea contra la aceleración de la mano (como el agua de
/// verdad: con aceleración horizontal a, la superficie se inclina
/// atan(a / g) hacia atrás). Dart puro, para cada balde que se ve.
/// </summary>
public partial class BucketSlosh
{
    /// <summary>
    /// Frecuencia del vaivén (Hz) y amortiguación (0..1): poco, se calma en
    /// ~1 s («un ligero chapoteo»).
    /// </summary>
    public const double Hz = 1.7;
    /// <summary>
    /// Frecuencia del vaivén (Hz) y amortiguación (0..1): poco, se calma en
    /// ~1 s («un ligero chapoteo»).
    /// </summary>
    public const double Damping = 0.16;
    /// <summary>Gravedad para el ladeo (u/s²) y lo más que se ladea (rad).</summary>
    public const double Gravity = 9.0;
    /// <summary>Gravedad para el ladeo (u/s²) y lo más que se ladea (rad).</summary>
    public const double MaxLean = 0.3;
    /// <summary>
    /// Lo más que la superficie se aparta del eje del balde (rad): con el
    /// balde inclinado el agua no atraviesa las paredes.
    /// </summary>
    public const double MaxFromAxis = 0.22;
    /// <summary>La inclinación de ahora (vector tangente, rad) y su velocidad.</summary>
    public readonly Vector3 Lean = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 _rate = new Vector3(default(Vector3.CtorZero));
    public Vector3 _p;
    public Vector3 _v;

    /// <summary>Avanza [dt] s con la boca en [at] (mundo) y el arriba [up].</summary>
    public void Step(double dt, Vector3 at, Vector3 up)
    {
        if (dt <= 0L)
        {
            return;
        }
        var u = up.Normalized();
        var p = _p;
        var v0 = _v;
        var accel = new Vector3(default(Vector3.CtorZero));
        if (p is not null)
        {
            var v = (at - p) / dt;
            if (v0 is not null)
            {
                // Suavizado: la mano tiembla de cuadro a cuadro.
                accel = (v - v0) / dt;
                v.SetFrom(v0 + ((v - v0) * 0.5));
            }
            _v = v;
        }
        else
        {
            _v = new Vector3(default(Vector3.CtorZero));
        }
        _p = at.Clone();
        accel = accel - (u * accel.Dot(u));
        if (accel.Length > 20L)
        {
            accel = accel.Normalized() * 20.0;
        }
        var target = accel * ((-1L) / Gravity);
        if (target.Length > MaxLean)
        {
            target.Scale(MaxLean / target.Length);
        }
        double w = 2L * System.Math.PI * Hz;
        // Semi-implícito: estable con cualquier dt de cuadro.
        double h = System.Math.Min(dt, 0.05);
        _rate.Add(((target - Lean) * (w * w * h)) - (_rate * (2L * Damping * w * h)));
        _rate.Sub(u * _rate.Dot(u));
        Lean.Add(_rate * h);
        Lean.Sub(u * Lean.Dot(u));
        if (Lean.Length > MaxLean)
        {
            Lean.Scale(MaxLean / Lean.Length);
        }
    }

    /// <summary>
    /// El arriba de la superficie del agua (mundo) para un balde con el eje
    /// [axis] (de la base a la boca) y el arriba del mundo [up].
    /// </summary>
    public Vector3 SurfaceNormal(Vector3 axis, Vector3 up)
    {
        var n = (up.Normalized() + Lean);
        n.Normalize();
        var a = axis.Normalized();
        double off = System.Math.Acos(D.Clamp((double)n.Dot(a), -1.0, 1.0));
        if (off <= MaxFromAxis)
        {
            return n;
        }
        // Más que eso, la superficie se queda pegada al eje: de a = 0 a n = 1.
        double k = MaxFromAxis / off;
        var o1_ = ((a * (1L - k)) + (n * k));
        o1_.Normalize();
        return o1_;
    }
}
