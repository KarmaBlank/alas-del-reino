// Traducido de features/resources/domain/falling_log.dart.
#nullable disable
namespace Worldloom.Features.Resources.Domain;


/// <summary>
/// El suelo para la física de los troncos: radio de la superficie en una
/// dirección (terreno o agua: los troncos flotan) y lo que empuja (rocas).
/// </summary>
public interface LogGround
{

    double SurfaceRadius(Vector3 unitDirection);

    Vector3 ObstaclePush(Vector3 position, double radius);
}

public sealed partial class LogPhase : DartEnum
{
    public static readonly LogPhase Hinge = new("hinge", 0);
    public static readonly LogPhase Rigid = new("rigid", 1);
    public static readonly LogPhase Asleep = new("asleep", 2);

    public static readonly DartList<LogPhase> Values = DartList<LogPhase>.Unmodifiable(new LogPhase[] { Hinge, Rigid, Asleep });

    private LogPhase(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>
/// Un tronco que cae y rueda (`recursos.md` §5.4). Paso fijo, Dart puro.
///
/// 1. **Bisagra**: gira sobre el borde del tocón como una barra que cae,
///    `θ¨ = (3g / 2L)·sin θ`, hasta que la punta toca el suelo.
/// 2. **Cuerpo rígido**: cápsula con masa y giro que choca con el suelo
///    en sus dos puntas y el centro (rebote 0,2, fricción 0,6).
/// 3. **Dormido**: casi quieto durante 1 s.
/// </summary>
public partial class FallingLog
{
    public const double Gravity = 7.0;
    /// <summary>
    /// Solo chocan con obstáculos (troncos de pie, rocas) los puntos a esto
    /// o menos sobre el suelo (§5.10): las copas no sostienen troncos.
    /// </summary>
    public const double ObstacleHeight = 0.6;
    /// <summary>
    /// Más empinado que esto (seno del ángulo con el suelo: 30°) no se
    /// duerme: se le da un empujón para que termine de caer (§5.10).
    /// </summary>
    public const double MaxRestSlope = 0.5;
    public const double Restitution = 0.2;
    public const double Friction = 0.6;
    /// <summary>
    /// La «masa» de un trozo de leña (largo × radio²): hasta esta, el cuerpo
    /// lo empuja con todo (la leña del juego mide ~0,9 × 0,3); más pesado,
    /// menos, con el cuadrado de la razón: un tronco entero, poco.
    /// </summary>
    public const double ShoveMass = 0.081;
    /// <summary>Qué parte de la velocidad del cuerpo hacia el tronco le pasa.</summary>
    public const double ShoveGain = 0.5;
    /// <summary>Lo más rápido que un empujón lo hace ir (u/s).</summary>
    public const double MaxShove = 1.2;
    public readonly double Length;
    public readonly double Radius;
    public Vector3 Center;
    public Vector3 Axis;
    public LogPhase Phase;
    public Vector3 Velocity = new Vector3(default(Vector3.CtorZero));
    public Vector3 Spin = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 _pivot;
    public readonly Vector3 _up;
    public readonly Vector3 _fall;
    public double _theta = 0.0;
    public double _omega = 0.15;
    public double _still = 0.0;
    /// <summary>La punta tocó el suelo en este paso (para el golpe y las hojas).</summary>
    public bool LandedNow = false;
    public bool Landed = false;

    public struct CtorStanding { }
    public FallingLog(CtorStanding _, Vector3 pivot, Vector3 up, Vector3 fall, double length, double radius)
    {
        this.Length = length;
        this.Radius = radius;
        this._pivot = pivot.Clone();
        this._up = up.Normalized();
        this._fall = fall.Normalized();
        this.Phase = LogPhase.Hinge;
        this.Center = pivot + (up.Normalized() * (length / 2L));
        this.Axis = up.Normalized();
    }

    /// <summary>
    /// Un tronco que ya cayó (partido o cargado): cuerpo rígido desde
    /// [center] con [axis].
    /// </summary>
    public struct CtorLying { }
    public FallingLog(CtorLying _, Vector3 center, Vector3 axis, double length, double radius, bool asleep = false)
    {
        this.Center = center;
        this.Axis = axis;
        this.Length = length;
        this.Radius = radius;
        this._pivot = center.Clone();
        this._up = center.Normalized();
        this._fall = axis.Clone();
        this.Phase = asleep ? LogPhase.Asleep : LogPhase.Rigid;
    }

    /// <summary>
    /// Si el eje [axis] del tronco en [center] está demasiado empinado
    /// para quedar quieto.
    /// </summary>
    public static bool TooSteep(Vector3 center, Vector3 axis)
    {
        double a = axis.Length;
        double c = center.Length;
        if (a < 1e-9 || c < 1e-9)
        {
            return false;
        }
        return System.Math.Abs((axis.Dot(center) / (a * c))) > MaxRestSlope;
    }

    public bool Asleep
    {
        get => Phase == LogPhase.Asleep;
    }

    /// <summary>
    /// Cuánto sacar una esfera [p]/[r] (el cuerpo del viajero) de la
    /// cápsula del tronco ([center], [axis], [length], [radius]); null si
    /// no la toca.
    /// </summary>
    public static Vector3 CapsulePush(Vector3 p, double r, Vector3 center, Vector3 axis, double length, double radius)
    {
        var a = axis.Normalized();
        double k = D.Clamp((double)(p - center).Dot(a), (-length) / 2L, length / 2L);
        var q = center + (a * k);
        var gap = p - q;
        double d = gap.Length;
        double reach = r + radius;
        if (d >= reach)
        {
            return null;
        }
        if (d < 1e-6)
        {
            // En el eje: hacia afuera del planeta.
            return p.Normalized() * reach;
        }
        return gap * ((reach - d) / d);
    }

    /// <summary>Cuánto le cuesta moverse: largo × radio².</summary>
    public double Mass
    {
        get => Length * Radius * Radius;
    }

    /// <summary>
    /// El viajero camina contra el tronco a [bodyVel] (u/s) y lo toca en
    /// [at], con [n] del tronco hacia el cuerpo: lo empuja un poco, de lado
    /// (en el plano del suelo) y más cuanto más liviano. Lo despierta.
    /// </summary>
    public void Shove(Vector3 at, Vector3 n, Vector3 bodyVel)
    {
        var up = Center.Normalized();
        double into = -bodyVel.Dot(n);
        if (into <= 0L)
        {
            return;
        }
        var push = (-n) - (up * (-n).Dot(up));
        if (push.Length2 < 1e-10)
        {
            return;
        }
        push.Normalize();
        // Al cuadrado: un tronco entero (×4,6 la leña) apenas se corre.
        double k = D.Pow(D.Clamp((double)(ShoveMass / Mass), 0.0, 1.0), 2L);
        double want = System.Math.Min(MaxShove, into * ShoveGain * k);
        double now = Velocity.Dot(push);
        if (now >= want)
        {
            return;
        }
        var dv = push * (want - now);
        Velocity = Velocity + dv;
        // Empujado lejos del centro, además gira.
        Spin = Spin + ((at - Center).Cross(dv) * (0.5 / _inertia));
        if (Phase == LogPhase.Asleep)
        {
            Phase = LogPhase.Rigid;
        }
        _still = 0.0;
    }

    public double _inertia
    {
        get => ((Length * Length) / 12L) + ((Radius * Radius) / 4L);
    }

    public void Wake()
    {
        if (Phase == LogPhase.Asleep)
        {
            Phase = LogPhase.Rigid;
        }
        _still = 0.0;
    }

    public void Step(double dt, LogGround ground)
    {
        LandedNow = false;
        switch (Phase)
        {
            case var c1_ when c1_ == LogPhase.Asleep:
                return;
            case var c2_ when c2_ == LogPhase.Hinge:
                _stepHinge(dt, ground);
                break;
            case var c3_ when c3_ == LogPhase.Rigid:
                _stepRigid(dt, ground);
                break;
            default: throw new DartStateError("switch");
        }
    }

    public Vector3 _dir(double theta)
    {
        var o4_ = ((_up * System.Math.Cos(theta)) + (_fall * System.Math.Sin(theta)));
        o4_.Normalize();
        return o4_;
    }

    public void _stepHinge(double dt, LogGround ground)
    {
        double alpha = ((3L * Gravity) / (2L * Length)) * System.Math.Sin(_theta);
        _omega += alpha * dt;
        _theta += _omega * dt;
        var d = _dir(_theta);
        Axis = d;
        Center = _pivot + (d * (Length / 2L));
        var tip = _pivot + (d * Length);
        double h = tip.Length - ground.SurfaceRadius(tip.Normalized());
        if (h <= Radius || _theta > System.Math.PI * 0.75)
        {
            // Pasa a cuerpo rígido con la velocidad que llevaba.
            var k = _up.Cross(_fall);
            k.Normalize();
            Spin = k * _omega;
            Velocity = Spin.Cross(Center - _pivot);
            Phase = LogPhase.Rigid;
            LandedNow = true;
            Landed = true;
        }
    }

    public void _stepRigid(double dt, LogGround ground)
    {
        var down = -Center.Normalized();
        Velocity = Velocity + (down * (Gravity * dt));
        Center = Center + (Velocity * dt);
        double w = Spin.Length;
        if (w > 1e-6)
        {
            var o5_ = FallingLogLib._rotate(Axis, Spin / w, w * dt);
            o5_.Normalize();
            Axis = o5_;
        }
        // Contactos: las dos puntas y el centro.
        var a = Axis.Normalized();
        bool touched = false;
        foreach (double off in DartList<double>.Of(new double[] { (-Length) / 2L, 0.0, Length / 2L }))
        {
            var p = Center + (a * off);
            var n = p.Normalized();
            double pen = Radius - (p.Length - ground.SurfaceRadius(n));
            if (pen <= 0L)
            {
                continue;
            }
            touched = true;
            Center = Center + (n * (pen * 0.8));
            var r = a * off;
            var vp = Velocity + Spin.Cross(r);
            double vn = vp.Dot(n);
            if (vn >= 0L)
            {
                continue;
            }
            var rn = r.Cross(n);
            double j = ((-(1L + Restitution)) * vn) / (1L + (rn.Length2 / _inertia));
            Velocity = Velocity + (n * j);
            Spin = Spin + (rn * (j / _inertia));
            // Fricción: frena lo que resbala, hasta μ·j.
            var vt = vp - (n * vn);
            double vtl = vt.Length;
            if (vtl > 1e-6)
            {
                double jt = System.Math.Min(vtl * 0.5, Friction * j);
                var t = vt / vtl;
                Velocity = Velocity - (t * jt);
                Spin = Spin - (r.Cross(t) * (jt / _inertia));
            }
        }
        // Rocas y otros obstáculos.
        foreach (double off in DartList<double>.Of(new double[] { (-Length) / 2L, Length / 2L }))
        {
            var push = ground.ObstaclePush(Center + (a * off), Radius);
            if (push is not null)
            {
                Center = Center + push;
                var n = push.Normalized();
                double vn = Velocity.Dot(n);
                if (vn < 0L)
                {
                    Velocity = Velocity - (n * (vn * (1L + Restitution)));
                }
            }
        }
        if (touched)
        {
            Spin.Scale(D.Pow(0.35, dt));
        }
        // Casi quieto en el suelo, el roce de rodar apaga el temblor del giro
        // (los tres puntos de apoyo se lo pasaban de uno a otro y no se dormía,
        // §5.15).
        if (touched && Velocity.Length < 0.15)
        {
            Spin.Scale(D.Pow(0.01, dt));
        }
        if ((!Landed) && touched)
        {
            Landed = true;
            LandedNow = true;
        }
        // Apoyado, un giro de < 0,15 rad/s es el balanceo sobre el apoyo (a
        // 0,09 u de radio, ~1 cm/s): ya está quieto (§5.15).
        if (Velocity.Length < 0.05 && Spin.Length < (touched ? 0.15 : 0.05))
        {
            _still += dt;
            if (_still >= 0.5 && TooSteep(Center, a))
            {
                // Apoyado de punta: un empujón hacia donde ya se inclina.
                var up = Center.Normalized();
                var lean = a - (up * a.Dot(up));
                Vector3 k = (lean.Length2 > 1e-10) ? up.Cross(lean.Normalized()) * ((a.Dot(up) >= 0L) ? 1.0 : -1.0) : up.Cross(Vector3.Create(up.Y, -up.X, 0.3)).Normalized();
                Spin = Spin + (k * 0.8);
                _still = 0.0;
            }
            else if (_still >= 1L)
            {
                Phase = LogPhase.Asleep;
                Velocity.SetZero();
                Spin.SetZero();
            }
        }
        else
        {
            _still = 0.0;
        }
    }
}
public static partial class FallingLogLib
{

    /// <summary>
    /// Gira [v] [angle] rad alrededor de [k] (unitario), regla de la mano
    /// derecha (fórmula de Rodrigues).
    /// </summary>
    public static Vector3 _rotate(Vector3 v, Vector3 k, double angle)
    {
        double c = System.Math.Cos(angle);
        double s = System.Math.Sin(angle);
        return (v * c) + (k.Cross(v) * s) + (k * (k.Dot(v) * (1L - c)));
    }
}
