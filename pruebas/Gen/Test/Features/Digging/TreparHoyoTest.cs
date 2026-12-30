// Traducido de test/features/digging/trepar_hoyo_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Digging;


public partial class PitWorld : FlightWorld, DugWalls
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

    public Vector3 DugWall(Vector3 p, double r)
    {
        return _underground(p) ? (Vector3)(DigOps.ClimbWall(Density, Ops, p, r)) : (Vector3)(null);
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
    public static (double High, bool Out, double Time, double WorstStep) Escape(DartList<DigOp> ops, double angle = 0.0, double fps = 120.0, double seconds = 12.0, bool walks = true, bool turns = false, double pickAt = double.PositiveInfinity, bool holds = true)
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
                ops.Add(DigOp.Carve(s.Position + (dir * 0.25) + (s.Up * 0.3)));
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

    public static void MainOf()
    {
        foreach (double fps in DartList<double>.Of(new double[] { 30.0, 120.0 }))
        {
            Comprobar.Test($"de un pozo de 1 a 4 u se sale trepando ({D.S(fps)} FPS)", () =>
            {
                foreach (double deep in DartList<double>.Of(new double[] { 0.6, 1.0, 1.6, 2.5, 4.0 }))
                {
                    foreach (double angle in DartList<double>.Of(new double[] { 0.0, 1.1, 2.6, 4.4 }))
                    {
                        (double High, bool Out, double Time, double WorstStep) r = TreparHoyoTestLib.Escape(TreparHoyoTestLib.ShaftOf(deep), angle: angle, fps: fps);
                        Comprobar.Expect(r.Out, Comprobar.IsTrue, reason: $"hondo {D.S(deep)}, hacia {D.S(angle)}");
                    }
                }
            });
        }
        Comprobar.Test("de hoyos hondos al azar: casi todos trepando; el resto, picando", () =>
        {
            var rng = new DartRandom(65L);
            long picked = 0;
            for (long h = 0; h < 24; h++)
            {
                double deep = 0.8 + rng.NextDouble() * 2.5;
                var ops = TreparHoyoTestLib.ShaftOf(deep);
                for (long k = 0; k < 14; k++)
                {
                    ops.Add(DigOp.Carve(TreparHoyoTestLib.At(rng.NextDouble() * 1.6 - 0.8, rng.NextDouble() * 1.6 - 0.8, TreparHoyoTestLib.Top - rng.NextDouble() * deep)));
                }
                // Los más enredados tienen bolsillos con techo: ahí hay que picar.
                (double High, bool Out, double Time, double WorstStep) r = TreparHoyoTestLib.Escape(ops, angle: rng.NextDouble() * 6.28, seconds: 40.0, turns: true, pickAt: 20.0);
                if (r.Time > 20L)
                {
                    picked++;
                }
                Comprobar.Expect(r.Out, Comprobar.IsTrue, reason: $"hoyo {h}, hondo {D.S(deep)}");
            }
            Comprobar.Expect(picked, Comprobar.LessThanOrEqualTo(2L));
        });
        Comprobar.Test("trepar no teletransporta", () =>
        {
            (double High, bool Out, double Time, double WorstStep) r = TreparHoyoTestLib.Escape(TreparHoyoTestLib.ShaftOf(3.0));
            Comprobar.Expect(r.WorstStep, Comprobar.LessThan(0.36));
            Comprobar.Expect(r.High, Comprobar.LessThan(1L));
        });
        Comprobar.Test("en un túnel con techo no se atraviesa la roca", () =>
        {
            // Un túnel a 3,5 u bajo el suelo: contra la pared, saltando 8 s.
            var ops = D.Build(new DartList<DigOp>(), l4_ =>
            {
                for (long k = -6; k <= 6; k++)
                {
                    l4_.Add(DigOp.Carve(TreparHoyoTestLib.At(0.0, k * 0.5, TreparHoyoTestLib.Top - 3.5), radius: 1.0));
                }
            });
            var w = new PitWorld(ops);
            var s = new FlightState(position: TreparHoyoTestLib.At(0.0, 0.0, TreparHoyoTestLib.Top - 4.4 + TravelerBody.FeetBelowCenter), forward: Vector3.Create(1.0, 0.0, 0.0));
            w.Me = s;
            var p = new FlightPhysics(world: w, abilities: BirdLib.WalkerAbilities, canFly: false, tuning: FlightTuning.Traveler);
            for (long i = 0; i < 960; i++)
            {
                p.Step(s, new FlightInput(walk: Vector3.Create(1.0, 0.0, 0.0), action: (D.Mod(i, 60)) < 12), (double)1L / 120L);
                Comprobar.Expect(s.Position.Length, Comprobar.LessThan(TreparHoyoTestLib.Top - 2.4));
                Comprobar.Expect(w.Density(s.Position), Comprobar.LessThan(0.05));
            }
        });
        Comprobar.Test("con solo caminar (sin el salto apretado) no se trepa", () =>
        {
            Comprobar.Expect(TreparHoyoTestLib.Escape(TreparHoyoTestLib.ShaftOf(3.0), holds: false, seconds: 6.0).Out, Comprobar.IsFalse);
        });
        Comprobar.Test("sin caminar contra la pared no se trepa", () =>
        {
            Comprobar.Expect(TreparHoyoTestLib.Escape(TreparHoyoTestLib.ShaftOf(1.6), walks: false, seconds: 4.0).Out, Comprobar.IsFalse);
        });
    }
}
