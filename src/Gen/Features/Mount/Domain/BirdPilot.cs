// Traducido de features/mount/domain/bird_pilot.dart.
#nullable disable
namespace Worldloom.Features.Mount.Domain;


/// <summary>
/// Piloto del ave cuando vuela sola (`mount.md` §7): un "seguidor" con
/// aceleración limitada. Quiere ir a [target] llevando [targetVelocity]
/// (la del viajero que cae, para atraparlo), sin bajar del suelo.
///
/// Corre en el bucle de paso fijo como toda la física. Además deja en
/// [BirdState.body] la inclinación, el alabeo y el aleteo que le tocan a
/// ese movimiento, para que el dibujo salga de lo que de verdad hace.
/// </summary>
public partial class BirdPilot
{
    /// <summary>Aceleración máxima (u/s²): gira y frena firme, nunca en seco.</summary>
    public const double MaxAccel = 28.0;
    /// <summary>Qué tanto corrige la distancia que falta (1/s).</summary>
    public const double Gain = 1.5;
    /// <summary>Altura mínima sobre el suelo mientras no esté posándose.</summary>
    public const double Clearance = 4.0;
    /// <summary>Distancias a las que busca tierra para posarse (`mount.md` §18.1).</summary>
    public static readonly DartList<double> DryRings = DartList<double>.Unmodifiable(new double[] { 3.0, 6.0, 10.0, 14.0 });
    public FlightWorld World;

    public BirdPilot(FlightWorld world)
    {
        this.World = world;
    }

    /// <summary>Suspendida sobre el agua: patas a esto del agua (u).</summary>
    public static double HoverLift(double size)
    {
        return 0.5 + 0.5 * size;
    }

    /// <summary>
    /// Un punto seco donde posarse cerca de [point] (el mismo si es tierra):
    /// 8 rumbos en cada anillo de [dryRings]. null: solo agua alrededor.
    /// El punto queda sobre el suelo más [groundOffset].
    /// </summary>
    public Vector3 DryNear(Vector3 point, double groundOffset)
    {
        var up = point.Normalized();
        if (!World.IsWater(up))
        {
            return up * (World.SurfaceRadius(up) + groundOffset);
        }
        var e1 = up.Cross(Vector3.Create(0.0, 1.0, 0.0));
        if (e1.Length2 < 1e-6)
        {
            e1 = up.Cross(Vector3.Create(1.0, 0.0, 0.0));
        }
        e1.Normalize();
        var e2 = up.Cross(e1);
        double r = point.Length;
        foreach (double ring in DryRings)
        {
            for (long i = 0; i < 8; i++)
            {
                double a = (i * System.Math.PI) / 4L;
                var dir = (up + (((e1 * System.Math.Cos(a)) + (e2 * System.Math.Sin(a))) * (ring / r)));
                dir.Normalize();
                if (!World.IsWater(dir))
                {
                    return dir * (World.SurfaceRadius(dir) + groundOffset);
                }
            }
        }
        return null;
    }

    /// <summary>Dónde queda suspendida sobre el agua en [point].</summary>
    public Vector3 HoverPoint(BirdState b, Vector3 point)
    {
        var up = point.Normalized();
        return up * (World.SurfaceRadius(up) + b.Genome.GroundOffset + HoverLift(b.Genome.Size));
    }

    /// <summary>
    /// Suspendida sobre el agua (`mount.md` §18.1): aletea suave en
    /// [anchor], meciéndose. El rocío bajo ella lo pone la estela del ave
    /// (`water.md` §11.2).
    /// </summary>
    public void Hover(BirdState b, double dt, Vector3 anchor)
    {
        var up = anchor.Normalized();
        double bob = 0.15 * System.Math.Sin(b.Timer * 4L);
        Fly(b, dt, target: anchor + (up * bob), targetVelocity: new Vector3(default(Vector3.CtorZero)), maxSpeed: 3.0, landing: true);
        var s = b.Body;
        s.FlapPower = 2.0;
        s.Lift = 2.0;
        s.PitchAngle = s.PitchAngle * 0.9;
        s.WingPhase += dt * 6L;
    }

    public void Fly(BirdState b, double dt, Vector3 target, Vector3 targetVelocity, double maxSpeed, bool landing = false)
    {
        var s = b.Body;
        var v = b.Velocity;
        var up = s.Position.Normalized();
        var toTarget = target - s.Position;
        var flat = toTarget - (up * toTarget.Dot(up));
        var desired = targetVelocity + (toTarget * Gain);
        double altitude = s.Position.Length - World.SurfaceRadius(up);
        if ((!(landing && flat.Length < 8L)) && altitude < Clearance)
        {
            desired.AddScaled(up, (Clearance - altitude) * 3L);
        }
        if (desired.Length > maxSpeed)
        {
            desired.Scale(maxSpeed / desired.Length);
        }
        var accel = desired - v;
        double most = MaxAccel * dt;
        if (accel.Length > most)
        {
            accel.Scale(most / accel.Length);
        }
        v.Add(accel);
        s.Position = s.Position + (v * dt);
        // Ni bajo tierra ni dentro de rocas y árboles.
        var dir = s.Position.Normalized();
        double minR = World.SurfaceRadius(dir) + b.Genome.GroundOffset;
        if (s.Position.Length < minR)
        {
            s.Position = dir * minR;
            double into = v.Dot(dir);
            if (into < 0L)
            {
                v.AddScaled(dir, -into);
            }
        }
        var push = World.ObstaclePush(s.Position, b.Genome.BodyRadius);
        if (push is not null)
        {
            s.Position = s.Position + push;
        }
        // Lo que se ve: rumbo, inclinación, alabeo y aleteo según el movimiento.
        up = s.Position.Normalized();
        double vertical = v.Dot(up);
        var horizontal = v - (up * vertical);
        double hs = horizontal.Length;
        double turnRate = 0.0;
        if (hs > 0.3)
        {
            var f = horizontal / hs;
            var before = s.Forward - (up * s.Forward.Dot(up));
            if (before.Length2 > 1e-9)
            {
                before.Normalize();
                double angle = System.Math.Atan2(before.Cross(f).Dot(up), before.Dot(f));
                turnRate = (dt > 0L) ? angle / dt : 0.0;
            }
            s.Forward = f;
        }
        else
        {
            var o1_ = (s.Forward - (up * s.Forward.Dot(up)));
            o1_.Normalize();
            s.Forward = o1_;
        }
        s.Mode = MotionMode.Airborne;
        s.Speed = System.Math.Sqrt(hs * hs + vertical * vertical);
        s.Climb = vertical;
        s.InWater = false;
        double pitch = D.Clamp((double)System.Math.Atan2(vertical, System.Math.Max(hs, 0.5)), -1.3, 1.0);
        s.PitchAngle += (pitch - s.PitchAngle) * _ease(6.0, dt);
        double bank = D.Clamp((double)(turnRate * 0.35), -0.8, 0.8);
        s.Bank += (bank - s.Bank) * _ease(4.0, dt);
        // Aletea para subir, para frenar o si va lento; planea si baja rápido.
        bool needLift = (accel.Dot(up) / System.Math.Max(dt, 1e-6)) > 2L || (hs < 5L && vertical > (-2L)) || vertical > 1L;
        s.FlapPower = needLift ? 3.5 : 0.0;
        s.Lift += (s.FlapPower - s.Lift) * _ease(6.0, dt);
        s.WingPhase += dt * ((s.Lift > 1L) ? (double)(11L) : (double)(2.2));
        s.Updraft = 0.0;
    }

    /// <summary>
    /// Se posa en el suelo donde está y queda esperando. Sobre el agua no
    /// se posa: queda suspendida (`mount.md` §18.1).
    /// </summary>
    public void Settle(BirdState b, Vector3 face = null)
    {
        var s = b.Body;
        var dir = s.Position.Normalized();
        if (World.IsWater(dir))
        {
            var p = HoverPoint(b, s.Position);
            s.Position = p;
            s.Mode = MotionMode.Airborne;
            s.InWater = false;
            s.Climb = 0.0;
            var o2_ = b;
            o2_.Mode = BirdMode.Waiting;
            o2_.Timer = 0.0;
            o2_.Velocity.SetZero();
            o2_.Anchor.SetFrom(p);
            return;
        }
        s.Position = dir * (World.SurfaceRadius(dir) + b.Genome.GroundOffset);
        s.Mode = MotionMode.Grounded;
        s.InWater = World.IsWater(dir);
        s.Speed = 0.0;
        s.Climb = 0.0;
        s.PitchAngle = 0.0;
        s.Lift = 0.0;
        s.FlapPower = 0.0;
        if (face is not null)
        {
            var f = face - s.Position;
            f.AddScaled(dir, -f.Dot(dir));
            if (f.Length2 > 1e-6)
            {
                s.Forward = f.Normalized();
            }
        }
        var o3_ = (s.Forward - (dir * s.Forward.Dot(dir)));
        o3_.Normalize();
        s.Forward = o3_;
        var o4_ = b;
        o4_.Mode = BirdMode.Waiting;
        o4_.Timer = 0.0;
        o4_.Velocity.SetZero();
    }

    public static double _ease(double rate, double dt)
    {
        return 1L - System.Math.Exp((-rate) * dt);
    }
}
