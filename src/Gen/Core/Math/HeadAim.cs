// Traducido de core/math/head_aim.dart.
#nullable disable
namespace Worldloom.Core.Math;


/// <summary>Topes y rapidez de un cuello (`criaturas.md` §4.5.5). Dart puro.</summary>
public partial class HeadLimits
{
    /// <summary>Giro de lado (rad, a cada lado).</summary>
    public readonly double YawMax;
    /// <summary>Cabeceo hacia arriba y hacia abajo (rad).</summary>
    public readonly double PitchUp;
    /// <summary>Cabeceo hacia arriba y hacia abajo (rad).</summary>
    public readonly double PitchDown;
    /// <summary>Tope de velocidad angular, giro y cabeceo juntos (rad/s).</summary>
    public readonly double MaxSpeed;
    /// <summary>Resorte crítico (rad/s): más alto, más rápido llega.</summary>
    public readonly double Omega;
    /// <summary>Cuánto del giro lo hace el cuello (el resto, la cabeza).</summary>
    public readonly double NeckShare;

    public HeadLimits(double yawMax, double pitchUp = 0.7, double pitchDown = 0.9, double maxSpeed = 6.283185307179586, double omega = 14.0, double neckShare = 0.5)
    {
        this.YawMax = yawMax;
        this.PitchUp = pitchUp;
        this.PitchDown = pitchDown;
        this.MaxSpeed = maxSpeed;
        this.Omega = omega;
        this.NeckShare = neckShare;
    }

    /// <summary>Las grandes giran más lento: ω y el tope bajan con √tamaño.</summary>
    public HeadLimits Scaled(double size)
    {
        double k = 1L / System.Math.Sqrt(System.Math.Max(1.0, size));
        return new HeadLimits(yawMax: YawMax, pitchUp: PitchUp, pitchDown: PitchDown, maxSpeed: System.Math.Max(System.Math.PI * 0.75, MaxSpeed * k), omega: System.Math.Max(6.0, Omega * k), neckShare: NeckShare);
    }
}

/// <summary>
/// A dónde mira una cabeza (`criaturas.md` §4.5.5): giro y cabeceo
/// respecto del cuerpo, con
///
/// - topes de ángulo y de velocidad angular;
/// - un resorte crítico resuelto en forma exacta (estable con cualquier
///   paso, así da lo mismo a 60, 30 o 15 Hz) y en sub-pasos de 1/60 s;
/// - una meta estable: una zona muerta para que un blanco que se mueve
///   a saltos no la haga temblar, una espera antes de cambiar de meta a
///   lo lejos (dos blancos que se alternan no la hacen ir y venir) y
///   un lado fijo cuando la meta queda detrás (no cruza por la nuca ni
///   salta de un tope al otro al envolver ±180°);
/// - el giro repartido entre cuello y cabeza.
/// </summary>
public partial class HeadAim
{
    /// <summary>Sub-paso máximo (s).</summary>
    public const double MaxStep = 0.016666666666666666;
    /// <summary>Zona muerta de la meta (rad, ~3°).</summary>
    public const double Deadband = 0.05;
    /// <summary>Un cambio de meta mayor que esto (rad, ~29°) espera [dwell] s.</summary>
    public const double BigJump = 0.5;
    public const double Dwell = 0.2;
    /// <summary>
    /// Detrás: la meta tiene que pasar a este margen (rad) del frente del
    /// otro lado para que la cabeza cambie de lado.
    /// </summary>
    public const double BackBand = 0.6;
    public HeadLimits Limits;
    public double Yaw = 0.0;
    public double Pitch = 0.0;
    public double YawVel = 0.0;
    public double PitchVel = 0.0;
    public double _goalYaw = 0.0;
    public double _goalPitch = 0.0;
    public double _pendYaw = 0.0;
    public double _pendPitch = 0.0;
    public double _pendFor = 0.0;
    public bool _hasPending = false;
    /// <summary>Lado al que se queda mirando cuando la meta está detrás (1 o −1).</summary>
    public long Side = 1;

    public HeadAim(HeadLimits limits)
    {
        this.Limits = limits;
    }

    /// <summary>La meta que sigue el resorte ahora (rad).</summary>
    public double GoalYaw
    {
        get => _goalYaw;
    }

    public double GoalPitch
    {
        get => _goalPitch;
    }

    public double NeckYaw
    {
        get => Yaw * Limits.NeckShare;
    }

    public double NeckPitch
    {
        get => Pitch * Limits.NeckShare;
    }

    public double HeadYaw
    {
        get => Yaw - NeckYaw;
    }

    public double HeadPitch
    {
        get => Pitch - NeckPitch;
    }

    /// <summary>Rapidez angular actual (rad/s).</summary>
    public double AngularSpeed
    {
        get => System.Math.Sqrt(YawVel * YawVel + PitchVel * PitchVel);
    }

    /// <summary>Vuelve al frente sin movimiento.</summary>
    public void Reset()
    {
        Yaw = Pitch = YawVel = PitchVel = 0.0;
        _goalYaw = _goalPitch = 0.0;
        _hasPending = false;
    }

    /// <summary>
    /// Un paso de [dt] s hacia [wantYaw] (rad, + derecha, cualquier valor;
    /// se envuelve a ±π) y [wantPitch] (+ arriba). [bodyTurn]: lo que giró
    /// el cuerpo en este paso (rad, + derecha), que se descuenta para que la
    /// cabeza quede quieta en el mundo. [lift]: cabeceo extra inmediato
    /// (un golpe que alza la cabeza), sin espera.
    /// </summary>
    public void Step(double dt, double wantYaw, double wantPitch = 0.0, double bodyTurn = 0.0, double lift = 0.0)
    {
        var l = Limits;
        if (bodyTurn != 0)
        {
            Yaw = D.Clamp((double)(Yaw - bodyTurn), -l.YawMax, l.YawMax);
            _goalYaw = D.Clamp((double)(_goalYaw - bodyTurn), -l.YawMax, l.YawMax);
            _pendYaw -= bodyTurn;
        }
        if (dt <= 0L)
        {
            return;
        }
        double want = _wrap(wantYaw);
        // Lado: lo decide la meta mientras está adelante; detrás se mantiene.
        if (System.Math.Abs(want) <= l.YawMax)
        {
            if (System.Math.Abs(want) > 0.05)
            {
                Side = (want > 0L) ? 1L : -1L;
            }
        }
        else if ((D.Sign(want) != Side) && System.Math.Abs(want) < System.Math.PI - BackBand)
        {
            Side = (want > 0L) ? 1L : -1L;
        }
        double y = (System.Math.Abs(want) > l.YawMax) ? Side * l.YawMax : want;
        double p = D.Clamp((double)wantPitch, -l.PitchDown, l.PitchUp);
        _retarget(y, p, dt);
        double goalP = D.Clamp((double)(_goalPitch + lift), -l.PitchDown, l.PitchUp);
        double left = dt;
        while (left > 1e-9)
        {
            double h = System.Math.Min(left, MaxStep);
            left -= h;
            _spring(h, _goalYaw, goalP);
        }
    }

    public void _retarget(double y, double p, double dt)
    {
        double dy = y - _goalYaw;
        double dp = p - _goalPitch;
        double jump = System.Math.Sqrt(dy * dy + dp * dp);
        if (jump < Deadband)
        {
            _hasPending = false;
            return;
        }
        if (jump < BigJump)
        {
            _goalYaw = y;
            _goalPitch = p;
            _hasPending = false;
            return;
        }
        // Lejos: tiene que sostenerse [dwell] s cerca del mismo lugar.
        double py = y - _pendYaw;
        double pp = p - _pendPitch;
        if ((!_hasPending) || System.Math.Sqrt(py * py + pp * pp) > BigJump * 0.6)
        {
            _hasPending = true;
            _pendYaw = y;
            _pendPitch = p;
            _pendFor = 0.0;
        }
        _pendFor += dt;
        if (_pendFor >= Dwell - 1e-9)
        {
            _goalYaw = y;
            _goalPitch = p;
            _hasPending = false;
        }
    }

    public void _spring(double h, double gy, double gp)
    {
        var l = Limits;
        double w = l.Omega;
        double e = System.Math.Exp((-w) * h);
        // Resorte crítico exacto: x(t) = meta + (e₀ + (v₀ + ω·e₀)·t)·e^(−ωt).
        double nx(double x, double v, double g)
        {
            double e0 = x - g;
            return g + (e0 + (v + w * e0) * h) * e;
        }
        double nv(double x, double v, double g)
        {
            double e0 = x - g;
            return (v - (v + w * e0) * w * h) * e;
        }
        double ny = nx(Yaw, YawVel, gy);
        double np = nx(Pitch, PitchVel, gp);
        double vy = nv(Yaw, YawVel, gy);
        double vp = nv(Pitch, PitchVel, gp);
        // Tope de velocidad angular (giro y cabeceo juntos).
        double dy = ny - Yaw;
        double dp = np - Pitch;
        double moved = System.Math.Sqrt(dy * dy + dp * dp);
        double most = l.MaxSpeed * h;
        if (moved > most)
        {
            double k = most / moved;
            ny = Yaw + dy * k;
            np = Pitch + dp * k;
            vy = (dy * k) / h;
            vp = (dp * k) / h;
        }
        double sv = System.Math.Sqrt(vy * vy + vp * vp);
        if (sv > l.MaxSpeed)
        {
            vy *= l.MaxSpeed / sv;
            vp *= l.MaxSpeed / sv;
        }
        // Topes de ángulo: en el tope, la velocidad hacia afuera se pierde.
        if (System.Math.Abs(ny) > l.YawMax)
        {
            ny = D.Sign(ny) * l.YawMax;
            if (vy * ny > 0L)
            {
                vy = 0.0;
            }
        }
        if (np > l.PitchUp || np < (-l.PitchDown))
        {
            np = D.Clamp((double)np, -l.PitchDown, l.PitchUp);
            if (vp * np > 0L)
            {
                vp = 0.0;
            }
        }
        Yaw = ny;
        Pitch = np;
        YawVel = vy;
        PitchVel = vp;
    }

    public static double _wrap(double a)
    {
        if (double.IsNaN(a))
        {
            return 0.0;
        }
        double r = D.Mod(a, (2L * System.Math.PI));
        if (r > System.Math.PI)
        {
            r -= 2L * System.Math.PI;
        }
        return r;
    }
}
