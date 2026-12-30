// Traducido de core/math/smooth_follow.dart.
#nullable disable
namespace Worldloom.Core.Math;


/// <summary>
/// Sigue un valor que tiembla (la altura de una montura que corre sobre
/// el terreno facetado, `camera.md` §8) con un resorte crítico que además
/// copia la tendencia lenta del valor.
///
/// - Una pendiente se sigue sin atraso: la tendencia (velocidad del
///   valor, suavizada en [trendTime] s) empuja al resorte.
/// - El rebote de cada paso y las facetas casi no pasan: queda un
///   balanceo leve, bajo y amortiguado (con ω = 4 y pasos a 3 Hz, ~17 %).
/// - Nunca se aparta más de [maxLag] del valor real.
/// - Sub-pasos de 1/120 s: da lo mismo a 30 o a 144 cuadros por segundo.
///
/// Dart puro.
/// </summary>
public partial class SmoothFollow
{
    /// <summary>Si se aparta más que esto de golpe (un teletransporte), salta.</summary>
    public const double SnapDistance = 3.0;
    public const double MaxStep = 0.008333333333333333;
    /// <summary>Resorte crítico (rad/s): más bajo, más suave.</summary>
    public double Omega;
    /// <summary>Cuánto se suaviza la tendencia (s).</summary>
    public double TrendTime;
    /// <summary>Lo más que se aparta del valor real.</summary>
    public double MaxLag;
    public double Value = 0.0;
    public double Velocity = 0.0;
    public double Trend = 0.0;
    public double? _last;

    public SmoothFollow(double omega = 4.0, double trendTime = 0.25, double maxLag = 0.3)
    {
        this.Omega = omega;
        this.TrendTime = trendTime;
        this.MaxLag = maxLag;
    }

    public bool Ready
    {
        get => _last is not null;
    }

    /// <summary>Arranca quieto en [v].</summary>
    public void Reset(double v)
    {
        Value = v;
        Velocity = 0.0;
        Trend = 0.0;
        _last = v;
    }

    /// <summary>Olvida todo: el próximo [step] arranca en su objetivo.</summary>
    public void Clear()
    {
        _last = null;
    }

    /// <summary>Avanza [dt] s hacia [target]. Devuelve el valor suavizado.</summary>
    public double Step(double dt, double target)
    {
        double? last = _last;
        if ((last is null) || System.Math.Abs((target - Value)) > SnapDistance)
        {
            Reset(target);
            return Value;
        }
        if (dt <= 0L)
        {
            return Value;
        }
        double raw = (target - last.Value) / dt;
        _last = target;
        // El objetivo se mueve en línea recta dentro del cuadro.
        double left = dt;
        double t = last.Value;
        while (left > 1e-9)
        {
            double h = System.Math.Min(left, MaxStep);
            left -= h;
            Trend += (raw - Trend) * (1L - System.Math.Exp((-h) / TrendTime));
            double w = Omega;
            // Semi-implícito con ω·h ≤ 0,05: estable de sobra. El valor y el
            // objetivo avanzan juntos (si no, queda un sub-paso atrás).
            Velocity += (w * w * (t - Value) + 2L * w * (Trend - Velocity)) * h;
            Value += Velocity * h;
            t += raw * h;
        }
        double lag = Value - target;
        if (System.Math.Abs(lag) > MaxLag)
        {
            Value = target + D.Sign(lag) * MaxLag;
            // Lo que empuja más allá del tope se pierde.
            if (Velocity * lag > 0L)
            {
                Velocity = Trend;
            }
        }
        return Value;
    }
}
