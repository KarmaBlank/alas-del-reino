// Traducido de test/features/creatures/rider_slope_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Creatures;


/// <summary>
/// Terreno de prueba a lo largo de x: llano, una loma en pendiente,
/// escalones y bultos.
/// </summary>
public partial class Rough : FlightWorld
{
    public readonly string Kind;

    public Rough(string kind)
    {
        this.Kind = kind;
    }

    public double Ground(Vector3 d)
    {
        double x = d.X * RiderSlopeTestLib._r;
        double z = d.Z * RiderSlopeTestLib._r;
        return ((double)(Kind switch
        {
            "loma" => ((x < 2L) ? 0.0 : (x < 12L) ? (x - 2L) * 0.6 : (x < 22L) ? 6L - (x - 12L) * 0.6 : 0.0),
            "ladera" => z * 0.6,
            "escalones" => D.Clamp(D.Floor((x / 2L)), 0L, 8L) * 0.35,
            "llano" => 0.0,
            _ => 0.4 * System.Math.Sin(x * 1.3) * System.Math.Cos(z * 0.9 + x * 0.4),
        }));
    }

    public double SeaRadius
    {
        get => RiderSlopeTestLib._r - 50L;
    }

    public double SurfaceRadius(Vector3 d)
    {
        return RiderSlopeTestLib._r + Ground(d);
    }

    public double FloorRadius(Vector3 d)
    {
        return RiderSlopeTestLib._r + Ground(d);
    }

    public bool IsWater(Vector3 d)
    {
        return false;
    }

    public double Updraft(Vector3 p)
    {
        return 0.0;
    }

    public Vector3 ObstaclePush(Vector3 p, double r)
    {
        return null;
    }
}
public static partial class RiderSlopeTestLib
{
    public const double _r = 400.0;
    public const double _dt = 0.016666666666666666;

    /// <summary>
    /// Montado y corriendo por [kind] como en el juego (física del jinete,
    /// el cuerpo llevado como en `CreatureController._carry` y el asiento
    /// como en `_seatRider`). Devuelve el mayor corrimiento que necesita el
    /// jinete para quedar en la silla (u, sin tope) y cuánto tiempo pasa más
    /// lejos que el tope que el juego corrige.
    /// </summary>
    public static (double Horiz, double OverFor, double Vert, double Worst) RideOf(SpeciesDef s, string kind, double seconds = 6.0, bool jump = false)
    {
        var g = CreatureGenome.Create(s, 1L);
        var t = MountTuning.ForGenome(g);
        var world = new Rough(kind);
        var p = new FlightPhysics(world: world, tuning: t, canFly: false);
        var dir = Vector3.Create(0.0, 1.0, 0.0);
        var rider = new FlightState(position: dir * (world.SurfaceRadius(dir) + t.GroundOffset), forward: Vector3.Create(1.0, 0.0, 0.0));
        double seat = MountTuning.SaddleHeight(g);
        LocalGround groundAt(Vector3 at, double reach = 0.6)
        {
            return LocalGround.Fit(at, (Vector3 q) =>
            {
                var e = q.Normalized();
                return e * world.FloorRadius(e);
            }, up: at.Normalized(), reach: reach);
        }
        var b = new CreatureBody(g, position: rider.Position - (dir * seat), heading: Vector3.Create(1.0, 0.0, 0.0), ground: groundAt(rider.Position));
        b.GroundSource = ((Vector3 probe, double reach) => groundAt(probe, reach));
        b.FootQuery = ((Vector3 q) =>
        {
            var d = q.Normalized();
            return d * world.FloorRadius(d);
        });
        void carry()
        {
            var up = rider.Position.Normalized();
            var target = rider.Position - (up * seat);
            var fwd = rider.Forward - (up * rider.Forward.Dot(up));
            if (fwd.Length2 > 1e-8)
            {
                fwd.Normalize();
            }
            var gap = target - b.SaddleSpine;
            gap.Sub(up * gap.Dot(up));
            if (gap.Length > 3L)
            {
                b.Teleport(b.Center + gap);
                return;
            }
            var err = b.RideError(target, fwd);
            err.Sub(up * 0.0);
            err.Sub(up * err.Dot(up));
            var v = rider.Velocity.Clone();
            v.Sub(up * v.Dot(up));
            b.Ridden = true;
            b.AccelScale = 6.0;
            b.DesiredVelocity.SetFrom(v + (err * 6.0));
            b.FaceTarget = b.Center + (fwd * 10.0);
            b.LookTarget = b.HeadPosition + (fwd * 5.0);
        }
        for (long i = 0; i < 120; i++)
        {
            p.Step(rider, new FlightInput(), RiderSlopeTestLib._dt);
            carry();
            b.Step(RiderSlopeTestLib._dt);
        }
        double[] frames = new double[b.Frames.Length];
        var seatP = new Vector3(default(Vector3.CtorZero));
        var seatUp = new Vector3(default(Vector3.CtorZero));
        var seatF = new Vector3(default(Vector3.CtorZero));
        double worst = 0.0;
        double over = 0.0;
        double vert = 0.0;
        double horiz = 0.0;
        long steps = D.Round((seconds / RiderSlopeTestLib._dt));
        for (long i = 0; i < steps; i++)
        {
            bool hop = jump && ((D.Mod(i, 90)) == 10);
            p.Step(rider, new FlightInput(walk: Vector3.Create(1.0, 0.0, 0.0), boost: true, action: hop), RiderSlopeTestLib._dt);
            carry();
            b.Step(RiderSlopeTestLib._dt);
            // Como `_seatRider`.
            var up = rider.Position.Normalized();
            double air = rider.Position.Length - (world.SurfaceRadius(up) + seat);
            b.Lift = System.Math.Max(0.0, air);
            frames.SetAll(0L, b.Frames);
            if (air > 0.005)
            {
                for (long o = 0; o + 2 < frames.Length; o += 12L)
                {
                    frames[o] += up.X * air;
                    frames[o + 1] += up.Y * air;
                    frames[o + 2] += up.Z * air;
                }
            }
            b.SaddleFrom(frames, seatP, seatUp, seatF, gap: TravelerBody.SaddleGap);
            var d = seatP - rider.Position;
            double shift = d.Length;
            if (i > 30)
            {
                if (shift > worst)
                {
                    vert = d.Dot(up);
                    horiz = (d - (up * d.Dot(up))).Dot(rider.Forward.Normalized());
                }
                worst = System.Math.Max(worst, shift);
                if (shift > 0.6 * g.Size)
                {
                    over += RiderSlopeTestLib._dt;
                }
            }
        }
        return (Horiz: horiz, OverFor: over, Vert: vert, Worst: worst);
    }

    public static void MainOf()
    {
        // `criaturas.md` §7.3.11: montado, el jinete va siempre en la silla
        // (dueño, obra-v3): en lomas, escalones, bultos y saltos, corriendo a
        // todo galope. Lo que el juego corre al jinete para sentarlo tiene un
        // tope de 0,6 × el tamaño (`_seatRider`): más lejos se veía despegado.
        var mounts = D.Build(new DartList<SpeciesDef>(), l2_ =>
        {
            foreach (var s in CreatureFamilyLib.CodexSpecies)
            {
                if (s.Implemented && s.LegCount >= 2 && (s.Plan != BodyPlan.Bird) && ((s.Mount == MountKind.Land) || (s.Mount == MountKind.Amphibious)))
                {
                    l2_.Add(s);
                }
            }
        });
        foreach (var s in mounts)
        {
            Comprobar.Test($"{s.Name}: el jinete no se despega en lomas, escalones y saltos", () =>
            {
                var g = CreatureGenome.Create(s, 1L);
                foreach (var it3_ in DartList<(string, bool)>.Unmodifiable(new (string, bool)[]
                {
                    ("llano", false),
                    ("loma", false),
                    ("escalones", false),
                    ("bultos", false),
                    ("loma", true),
                }))
                {
                    var k = it3_.Item1;
                    bool jump = it3_.Item2;
                    (double Horiz, double OverFor, double Vert, double Worst) r = RiderSlopeTestLib.RideOf(s, k, jump: jump);
                    Comprobar.Expect(r.Worst, Comprobar.LessThan(0.6 * g.Size), reason: ($"{s.Name} {k}{(jump ? " saltando" : "")}: silla a " + $"{D.ToStringAsFixed(r.Worst, 2L)} u del jinete " + $"(v {D.ToStringAsFixed(r.Vert, 2L)}, h {D.ToStringAsFixed(r.Horiz, 2L)})"));
                }
            });
        }
    }
}
