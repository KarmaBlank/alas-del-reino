// Traducido de features/resources/domain/rock_shard.dart.
#nullable disable
namespace Worldloom.Features.Resources.Domain;


/// <summary>
/// Un pedazo de piedra que salta al partirse (`recursos.md` §5.12): un
/// sólido rígido que choca con el suelo por sus vértices. Paso fijo
/// (1/120 s), Dart puro; cada PC lo simula para dibujarlo (no cambia el
/// mundo).
/// </summary>
public partial class RockShard
{
    public const double Step = 0.008333333333333333;
    public const double Gravity = 7.0;
    public const double Restitution = 0.3;
    public const double Friction = 0.5;
    /// <summary>
    /// Se queda quieto (despacio en un tiempo) o lo da por quieto a los
    /// [maxLife] s.
    /// </summary>
    public const double _sleepSpeed = 0.05;
    /// <summary>
    /// Se queda quieto (despacio en un tiempo) o lo da por quieto a los
    /// [maxLife] s.
    /// </summary>
    public const double _sleepSpin = 0.4;
    /// <summary>
    /// Se queda quieto (despacio en un tiempo) o lo da por quieto a los
    /// [maxLife] s.
    /// </summary>
    public const double _sleepAfter = 0.3;
    public const double MaxLife = 4.0;
    public Vector3 Center;
    public Vector3 Velocity;
    public Vector3 Spin;
    public Quaternion Orientation;
    public readonly DartList<Vector3> Corners;
    public bool Asleep = false;
    public double Age = 0.0;
    public double _still = 0.0;
    /// <summary>Tocó el suelo fuerte en este paso (para polvo y un golpecito).</summary>
    public bool BouncedNow = false;

    /// <summary>
    /// [center]: su centro en el mundo; [corners]: sus vértices relativos
    /// al centro (en el mundo, ya a escala). Sale con [velocity] y gira con
    /// [spin] (rad/s, en el mundo).
    /// </summary>
    public RockShard(Vector3 center, DartList<Vector3> corners, Vector3 velocity, Vector3 spin)
    {
        this.Center = center;
        this.Corners = corners;
        this.Velocity = velocity;
        this.Spin = spin;
        this.Orientation = Quaternion.Identity();
    }

    /// <summary>
    /// Uno de [count] pedazos de la piedra de "arriba" [up] (unitario) que
    /// estaba en [rockCenter]: hacia afuera de ella, un poco hacia arriba,
    /// más rápido cuanto más chico ([size], u). [seed] fija el giro.
    /// </summary>
    public static RockShard Burst(Vector3 center, DartList<Vector3> corners, Vector3 rockCenter, Vector3 up, double size, long seed)
    {
        var rng = new DartRandom(seed);
        var @out = center - rockCenter;
        @out = @out - (up * @out.Dot(up));
        if (@out.Length2 < 1e-10)
        {
            @out = _anyTangent(up);
        }
        @out.Normalize();
        double speed = D.Clamp((double)(0.5 / System.Math.Max(0.15, size)), 0.4, 1.6);
        var v = (@out * speed) + (up * (0.6 + 0.6 * rng.NextDouble()) * speed);
        var axis = (@out.Cross(up) + (_randUnit(rng) * 0.4));
        axis.Normalize();
        var w = axis * ((2L + 3L * rng.NextDouble()) * speed);
        return new RockShard(center.Clone(), corners, v, w);
    }

    /// <summary>Un paso de [dt] con el suelo a [floor] (radio en una dirección).</summary>
    public void Advance(double dt, System.Func<Vector3, double> floor)
    {
        BouncedNow = false;
        Age += dt;
        if (Asleep)
        {
            return;
        }
        if (Age >= MaxLife)
        {
            Asleep = true;
            return;
        }
        var up = Center.Normalized();
        Velocity.AddScaled(up, (-Gravity) * dt);
        Center.AddScaled(Velocity, dt);
        double w = Spin.Length;
        if (w > 1e-9)
        {
            var q = Quaternion.AxisAngle(Spin / w, w * dt);
            var o1_ = (q * Orientation);
            o1_.Normalize();
            Orientation = o1_;
        }
        // El vértice más hundido manda.
        double worst = 0.0;
        Vector3 contact = default;
        Vector3 normal = default;
        foreach (var c in Corners)
        {
            var r = Orientation.Rotated(c);
            var p = Center + r;
            var dir = p.Normalized();
            double pen = floor(dir) - p.Length;
            if (pen > worst)
            {
                worst = pen;
                contact = r;
                normal = dir;
            }
        }
        bool touching = false;
        if ((contact is not null) && (normal is not null))
        {
            touching = true;
            Center.AddScaled(normal, worst);
            var vp = Velocity + Spin.Cross(contact);
            double vn = vp.Dot(normal);
            if (vn < 0L)
            {
                if ((-vn) > 0.5)
                {
                    BouncedNow = true;
                }
                var tangent = Velocity - (normal * Velocity.Dot(normal));
                Velocity = (tangent * (1L - Friction)) - (normal * (vn * (((-vn) * Restitution < 0.2) ? (double)(0L) : (double)(Restitution))));
                // El golpe en una esquina lo hace volcar hacia donde iba.
                double r2 = System.Math.Max(contact.Length2, 1e-6);
                Spin = (Spin * 0.6) + (contact.Cross(normal) * ((-vn) / r2) * 0.3);
            }
            double k = System.Math.Exp((-5L) * dt);
            Velocity.Scale(k);
            Spin.Scale(k);
        }
        if (touching && Velocity.Length < _sleepSpeed && Spin.Length < _sleepSpin)
        {
            _still += dt;
            if (_still >= _sleepAfter)
            {
                Asleep = true;
                Velocity.SetZero();
                Spin.SetZero();
            }
        }
        else
        {
            _still = 0.0;
        }
    }

    public static Vector3 _anyTangent(Vector3 up)
    {
        var o2_ = up.Cross((System.Math.Abs(up.Y) < 0.9) ? Vector3.Create(0.0, 1.0, 0.0) : Vector3.Create(1.0, 0.0, 0.0));
        o2_.Normalize();
        return o2_;
    }

    public static Vector3 _randUnit(DartRandom rng)
    {
        double z = rng.NextDouble() * 2L - 1L;
        double a = rng.NextDouble() * 2L * System.Math.PI;
        double s = System.Math.Sqrt(1L - z * z);
        return Vector3.Create(s * System.Math.Cos(a), s * System.Math.Sin(a), z);
    }
}
