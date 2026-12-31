// Traducido de test/features/digging/trepar_hoyo_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Digging;


public partial class PitWorld : FlightWorld
{
    public readonly DartList<DigOp> Ops;
    public FlightState Me;

    public PitWorld(DartList<DigOp> ops)
    {
        this.Ops = ops;
    }

    public double Density(Vector3 p)
    {
        return DigOps.DensityWith(TreparHoyoTestLib.Top, p.X, p.Y, p.Z, Ops);
    }

    public double _ground(Vector3 d)
    {
        var p = Me.Position;
        var r1_ = DigOps.OffAxis(p.X, p.Y, p.Z, d);
        double along = r1_.Along;
        double lat2 = r1_.Lat2;
        bool nearMe = lat2 < 1.0 && along > 0L;
        double feet = p.Length - TravelerBody.FeetBelowCenter;
        bool buried = nearMe && feet < TreparHoyoTestLib.Top - 0.3;
        bool near = Ops.Any((DigOp op) =>
        {
            var r2_ = DigOps.OffAxis(op.X, op.Y, op.Z, d);
            double a = r2_.Along;
            double l = r2_.Lat2;
            double reach = op.Radius + 0.05;
            return a > 0L && l < reach * reach;
        });
        if (!near)
        {
            return buried ? feet : TreparHoyoTestLib.Top;
        }
        double dens(double r)
        {
            return Density(d * r);
        }
        return (buried ? DigOps.TunnelGround(dens, feet, TreparHoyoTestLib.Top - 24L, inRock: Density(p) > 0L) : DigOps.SurfaceBelow(dens, nearMe ? feet + 0.35 : TreparHoyoTestLib.Top + 3.6, TreparHoyoTestLib.Top - 24L)) ?? TreparHoyoTestLib.Top;
    }

    public bool _underground(Vector3 p)
    {
        return p.Length - TravelerBody.FeetBelowCenter < TreparHoyoTestLib.Top - 0.3;
    }

    public double SeaRadius
    {
        get => 12500.0;
    }

    public double SurfaceRadius(Vector3 d)
    {
        return _ground(d);
    }

    public (double Radius, bool Rough) Stand(Vector3 d, double feet, double radius) => (DugFooting.Stand(_ground, d, feet, radius), true);

    public double FloorRadius(Vector3 d)
    {
        return _ground(d);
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
        return _underground(p) ? (Vector3)(DigOps.WallPush(Density, p, r)) : (Vector3)(null);
    }
}
public static partial class TreparHoyoTestLib
{
    /// <summary>
    /// Salir de un hoyo hondo picado por uno mismo (`picar.md` §6; el dueño,
    /// 2026-12-29: «me quedé trabado en un hoyo que hice»). El suelo es el de
    /// `DigController._ground` y las paredes, las de `_push`.
    /// </summary>
    public const double Top = 12506.0;

    public static Vector3 At(double x, double z, double r)
    {
        return Vector3.Create(x, 12500.0, z).Normalized() * r;
    }

    /// <summary>
    /// Desde el fondo en (0, 0), W hacia [angle]; salta si no avanza 0,2 s.
    /// Con [turns] mira a otro lado cada 2,5 s, como quien busca por dónde; y
    /// con [pickAt], desde ese segundo pica una vez por segundo hacia adelante
    /// y arriba (el pico lo tiene en la mano).
    /// </summary>
    public static (double High, bool Out, double Time, double WorstStep) Escape(DartList<DigOp> ops, double angle = 0.0, double fps = 120.0, double seconds = 12.0, bool walks = true, bool turns = false, double pickAt = double.PositiveInfinity, bool holds = true, bool stairs = false)
    {
        var w = new PitWorld(ops);
        // De pie en el fondo.
        var up = TreparHoyoTestLib.At(0.0, 0.0, 1.0);
        double r = TreparHoyoTestLib.Top + 0.5;
        while (w.Density(up * (r - 0.02)) <= 0L)
        {
            r -= 0.02;
        }
        var dir = Vector3.Create(System.Math.Cos(angle), 0.0, System.Math.Sin(angle));
        var s = new FlightState(position: up * (r + TravelerBody.FeetBelowCenter), forward: dir.Clone());
        w.Me = s;
        var p = new FlightPhysics(world: w, abilities: BirdLib.WalkerAbilities, canFly: false, tuning: FlightTuning.Traveler);
        double dt = 1L / fps;
        double t = 0.0;
        double jump = 0.0;
        double wait = 0.0;
        int strike = 0;
        double worst = 0.0;
        double high = 0.0;
        var last = s.Position.Clone();
        while (t < seconds)
        {
            p.Step(s, new FlightInput(walk: walks ? dir : new Vector3(default(Vector3.CtorZero)), action: jump > 0L || (holds && !s.IsGrounded)), dt);
            t += dt;
            if (turns)
            {
                double a = angle + D.Floor((t / 2.5)) * 2.4;
                dir = Vector3.Create(System.Math.Cos(a), 0.0, System.Math.Sin(a));
            }
            if (t > pickAt)
            {
                pickAt += 1L;
                if (stairs)
                {
                    // Como una persona: frente a los pies, al pecho y sobre la cabeza.
                    pickAt -= 0.5;
                    double pitch = new[] { -0.2, 0.35, 1.0 }[strike++ % 3];
                    var eye = s.Position + (s.Up * 0.225);
                    var look = (dir * System.Math.Cos(pitch)) + (s.Up * System.Math.Sin(pitch));
                    for (double a = 0.0; a < 1.2; a += 0.03)
                    {
                        if (w.Density(eye + (look * a)) > 0L)
                        {
                            ops.Add(DigOp.Carve(eye + (look * (a + 0.08))));
                            break;
                        }
                    }
                }
                else
                {
                    ops.Add(DigOp.Carve(s.Position + (dir * 0.25) + (s.Up * 0.3)));
                }
            }
            if (jump > 0L)
            {
                jump -= dt;
            }
            wait = (s.Position.DistanceTo(last) < 0.2 * dt) ? wait + dt : 0.0;
            if (s.IsGrounded && jump <= 0L && wait > 0.2)
            {
                jump = 0.1;
            }
            worst = System.Math.Max(worst, s.Position.DistanceTo(last));
            last = s.Position.Clone();
            high = System.Math.Max(high, s.Position.Length - TreparHoyoTestLib.Top);
            if (s.IsGrounded && s.Position.Length - TravelerBody.FeetBelowCenter > TreparHoyoTestLib.Top - 0.05 && s.Position.X * s.Position.X + s.Position.Z * s.Position.Z > 0.09)
            {
                return (High: high, Out: true, Time: t, WorstStep: worst);
            }
        }
        return (High: high, Out: false, Time: t, WorstStep: worst);
    }

    /// <summary>Un pozo picado bajo los pies: golpes cada 0,3 u hasta [deep].</summary>
    public static DartList<DigOp> ShaftOf(double deep, double radius = 0.25)
    {
        return D.Build(new DartList<DigOp>(), l3_ =>
        {
            for (double d = 0.0; d <= deep; d += 0.3)
            {
                l3_.Add(DigOp.Carve(TreparHoyoTestLib.At(0.0, 0.0, TreparHoyoTestLib.Top - d), radius: radius));
            }
        });
    }

    /// <summary>
    /// Salta y pone material bajo los pies hasta salir (`picar.md` §6.3), y sale
    /// caminando hacia [angle]. Cuenta los montones.
    /// </summary>
    public static (bool Out, double Time, int Used, double WorstStep, double Stuck) Rise(DartList<DigOp> ops, double angle, double fps, double seconds = 40)
    {
        var w = new PitWorld(ops);
        var up = At(0.0, 0.0, 1.0);
        double r = Top + 0.5;
        while (w.Density(up * (r - 0.02)) <= 0) r -= 0.02;
        var dir = Vector3.Create(System.Math.Cos(angle), 0.0, System.Math.Sin(angle));
        var s = new FlightState(position: up * (r + TravelerBody.FeetBelowCenter), forward: dir.Clone());
        w.Me = s;
        var p = new FlightPhysics(world: w, abilities: BirdLib.WalkerAbilities, canFly: false, tuning: FlightTuning.Traveler);
        double stood = 0, dt = 1 / fps, jump = 0, worst = 0, stuck = 0, grounded = 0;
        int used = 0;
        bool placed = false;
        for (double t = 0; t < seconds; t += dt)
        {
            double feet = s.Position.Length - TravelerBody.FeetBelowCenter;
            if (s.IsGrounded) stood = feet;
            bool near = stood > Top - 0.4;
            grounded = s.IsGrounded ? grounded + dt : 0;
            if (jump <= 0 && grounded > 0.1 && (!near || grounded > 0.6)) (jump, placed) = (0.08, false);
            var before = s.Position.Clone();
            p.Step(s, new FlightInput(walk: near ? dir : new Vector3(default(Vector3.CtorZero)), action: jump > 0), dt);
            jump -= dt;
            worst = System.Math.Max(worst, s.Position.DistanceTo(before));
            stuck = System.Math.Max(stuck, w.Density(s.Position));
            feet = s.Position.Length - TravelerBody.FeetBelowCenter;
            if (!s.IsGrounded && !placed && !near && s.Climb <= 0.4 && DigOps.Pillar(w.Density, s.Up * feet, DigMaterial.Soil) is { } op)
            {
                ops.Add(op);
                (placed, used) = (true, used + 1);
            }
            if (s.IsGrounded && feet > Top - 0.05 && s.Position.X * s.Position.X + s.Position.Z * s.Position.Z > 0.36) return (true, t, used, worst, stuck);
        }
        return (false, seconds, used, worst, stuck);
    }

    public static void MainOf()
    {
        foreach (double fps in new[] { 30.0, 120.0 })
        {
            Comprobar.Test($"saltando y poniendo material se sale de cualquier hondura ({fps:0} FPS)", () =>
            {
                foreach (double radius in new[] { 0.25, 0.35, 0.8 })
                    foreach (double deep in new[] { 0.6, 1.0, 1.6, 2.5, 4.0 })
                        foreach (double angle in new[] { 0.0, 1.1, 2.6, 4.4 })
                        {
                            var r = Rise(ShaftOf(deep, radius), angle, fps);
                            string how = $"hondo {deep:0.0}, ancho {radius:0.00}, hacia {angle:0.0}: {r.Time:0.0} s, {r.Used} montones, paso {r.WorstStep:0.00}, dentro {r.Stuck:0.00}";
                            if (angle == 0 || !r.Out) D.Print(how);
                            Comprobar.Expect(r.Out, Comprobar.IsTrue, reason: how);
                            Comprobar.Expect(r.WorstStep, Comprobar.LessThan(0.36), reason: how);
                            Comprobar.Expect(r.Stuck, Comprobar.LessThan(0.05), reason: how);
                        }
            });
        }
        Comprobar.Test("y de 24 hoyos enredados al azar", () =>
        {
            var rng = new DartRandom(65L);
            for (int h = 0; h < 24; h++)
            {
                double deep = 0.8 + rng.NextDouble() * 2.5;
                var ops = ShaftOf(deep);
                for (int k = 0; k < 14; k++) ops.Add(DigOp.Carve(At(rng.NextDouble() * 1.6 - 0.8, rng.NextDouble() * 1.6 - 0.8, Top - rng.NextDouble() * deep)));
                var r = Rise(ops, rng.NextDouble() * 6.28, 120);
                Comprobar.Expect(r.Out, Comprobar.IsTrue, reason: $"hoyo {h}, hondo {deep:0.0}, {r.Used} montones");
            }
        });
        Comprobar.Test("empujar la pared saltando ya no trepa", () =>
        {
            Comprobar.Expect(Escape(ShaftOf(3.0), seconds: 8.0).Out, Comprobar.IsFalse);
        });
    }
}
