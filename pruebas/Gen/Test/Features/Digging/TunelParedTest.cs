// Traducido de test/features/digging/tunel_pared_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Digging;


public partial class TunnelWorld : FlightWorld
{
    public readonly DartList<DigOp> Ops;
    public FlightState Me;
    /// <summary>Con la regla vieja (sin pared y, fuera del túnel, el suelo de afuera).</summary>
    public bool Old = false;

    public TunnelWorld()
    {
        this.Ops = D.Build(new DartList<DigOp>(), l1_ =>
        {
            for (long k = -8; k <= 8; k++)
            {
                l1_.Add(DigOp.Carve(TunelParedTestLib.At(k * 0.8, 0.0, TunelParedTestLib.Axis), radius: TunelParedTestLib.Tube));
            }
        });
    }

    public double Density(Vector3 p)
    {
        return DigOps.DensityWith(TunelParedTestLib.Top, p.X, p.Y, p.Z, Ops);
    }

    public double Ground(Vector3 d)
    {
        var s = Me;
        var p = s.Position;
        // Como el controlador: la distancia al eje con [DigOps.offAxis] (con
        // |p|² − (p·d)² a radio 12 500 se pierde ~1 u²).
        var r2_ = DigOps.OffAxis(p.X, p.Y, p.Z, d);
        double along = r2_.Along;
        double meLat2 = r2_.Lat2;
        bool nearMe = meLat2 < 1.0 && along > 0L;
        bool near = false;
        foreach (var op in Ops)
        {
            var r3_ = DigOps.OffAxis(op.X, op.Y, op.Z, d);
            double a = r3_.Along;
            double lat2 = r3_.Lat2;
            if (a > 0L && lat2 < (op.Radius + 0.05) * (op.Radius + 0.05))
            {
                near = true;
            }
        }
        double feet = p.Length - new FlightTuning().GroundOffset;
        bool under = feet < TunelParedTestLib.Top - 0.3;
        double dens(double r)
        {
            return Density(d * r);
        }
        if (!near)
        {
            return ((!Old) && nearMe && under) ? feet : TunelParedTestLib.Top;
        }
        if (Old || (!nearMe) || (!under))
        {
            return DigOps.SurfaceBelow(dens, nearMe ? feet + 0.35 : TunelParedTestLib.Top + 3.6, TunelParedTestLib.Top - 12L) ?? TunelParedTestLib.Top;
        }
        return DigOps.TunnelGround(dens, feet, TunelParedTestLib.Top - 12L, inRock: Density(p) > 0L) ?? TunelParedTestLib.Top;
    }

    public double SeaRadius
    {
        get => TunelParedTestLib.RadiusOf;
    }

    public double SurfaceRadius(Vector3 d)
    {
        return Ground(d);
    }

    public double FloorRadius(Vector3 d)
    {
        return Ground(d);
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
        if (Old || p.Length > TunelParedTestLib.Top - 0.3)
        {
            return null;
        }
        return DigOps.WallPush(Density, p, r);
    }
}
public static partial class TunelParedTestLib
{
    /// <summary>
    /// Pegado a la pared de un túnel (`picar.md` §6; pedido del dueño,
    /// 2026-12-13: «al pegarme al borde del túnel me teletransporta arriba»).
    /// El suelo es el de `DigController._ground` bajo tierra
    /// ([DigOps.tunnelGround]; sin picado cerca, los pies) y la pared, la de
    /// `_push` ([DigOps.wallPush]).
    /// </summary>
    public const double RadiusOf = 12500.0;
    /// <summary>El suelo natural, plano, 6 u sobre el mar.</summary>
    public const double Top = 12506.0;
    /// <summary>
    /// El túnel: esferas de radio [tube] a lo largo de x, centro 3,5 u bajo
    /// el suelo.
    /// </summary>
    public const double Tube = 1.4;
    public const double Axis = 12502.5;

    public static Vector3 At(double x, double z, double r)
    {
        return Vector3.Create(x, TunelParedTestLib.RadiusOf, z).Normalized() * r;
    }

    public static void MainOf()
    {
        // Camina 5 s desde el fondo del túnel, de lado ([angle] 90°: derecho a
        // la pared). Lo más alto que llegó sobre el eje y lo más lejos del eje.
        (bool Grounded, double Rise, double Side) walk(double angle, bool old = false, double seconds = 5.0)
        {
            var w = new TunnelWorld();
            w.Old = old;
            var start = TunelParedTestLib.At(0.0, 0.0, 1.0).Normalized();
            double floor0 = TunelParedTestLib.Axis - TunelParedTestLib.Tube;
            var s = new FlightState(position: start * (floor0 + 0.12), forward: Vector3.Create(System.Math.Cos((angle * System.Math.PI) / 180L), 0.0, System.Math.Sin((angle * System.Math.PI) / 180L)));
            w.Me = s;
            var p = new FlightPhysics(world: w);
            // Asentarse.
            for (long i = 0; i < 60; i++)
            {
                p.Step(s, FlightInput.None, (double)1L / 120L);
            }
            double rise = -1e9;
            double side = 0.0;
            bool grounded = true;
            for (long i = 0; i < seconds * 120L; i++)
            {
                p.Step(s, new FlightInput(pitch: 1.0, boost: true), (double)1L / 120L);
                rise = System.Math.Max(rise, s.Position.Length - TunelParedTestLib.Axis);
                var d = s.Position.Normalized();
                side = System.Math.Max(side, System.Math.Abs((d.Z * TunelParedTestLib.RadiusOf)));
                grounded &= s.IsGrounded;
            }
            return (Grounded: grounded, Rise: rise, Side: side);
        }
        Comprobar.Test("contra la pared del túnel no sale a la superficie", () =>
        {
            // La regla vieja: sube por la curva y aparece arriba (el fallo).
            (bool Grounded, double Rise, double Side) before = walk(90.0, old: true);
            Comprobar.Expect(before.Rise, Comprobar.GreaterThan(3.5 - 0.5), reason: "la prueba ya no reproduce el fallo");
            foreach (double a in DartList<double>.Unmodifiable(new double[] { 90.0, 60.0, 30.0 }))
            {
                (bool Grounded, double Rise, double Side) r = walk(a);
                // Dentro del túnel: los pies bajo el techo y sin salir del tubo.
                Comprobar.Expect(r.Rise, Comprobar.LessThan(TunelParedTestLib.Tube - 0.3), reason: $"{D.S(a)}°: subió {D.S(r.Rise)}");
                Comprobar.Expect(r.Side, Comprobar.LessThan(TunelParedTestLib.Tube), reason: $"{D.S(a)}°: se fue {D.S(r.Side)} de lado");
                Comprobar.Expect(r.Grounded, Comprobar.IsTrue, reason: $"{D.S(a)}°");
            }
        });
        Comprobar.Test("a lo largo del túnel camina normal; quieto no resbala", () =>
        {
            var w = new TunnelWorld();
            var s = new FlightState(position: TunelParedTestLib.At(-3.0, 0.5, TunelParedTestLib.Axis - TunelParedTestLib.Tube + 0.2).Normalized() * (TunelParedTestLib.Axis - TunelParedTestLib.Tube + 0.5), forward: Vector3.Create(1.0, 0.0, 0.0));
            w.Me = s;
            var p = new FlightPhysics(world: w);
            for (long i = 0; i < 120; i++)
            {
                p.Step(s, FlightInput.None, (double)1L / 120L);
            }
            double x0 = s.Position.X;
            for (long i = 0; i < 240; i++)
            {
                p.Step(s, new FlightInput(pitch: 1.0), (double)1L / 120L);
            }
            // Avanzó a lo largo (≥ 2 u en 2 s).
            Comprobar.Expect(s.Position.X - x0, Comprobar.GreaterThan(2L));
            // Quieto en la cuesta del costado (z 0,5 u del eje): no se mueve.
            for (long i = 0; i < 120; i++)
            {
                p.Step(s, FlightInput.None, (double)1L / 120L);
            }
            double most = 0.0;
            var prev = s.Position.Clone();
            for (long i = 0; i < 120; i++)
            {
                p.Step(s, FlightInput.None, (double)1L / 120L);
                most = System.Math.Max(most, s.Position.DistanceTo(prev));
                prev = s.Position.Clone();
            }
            Comprobar.Expect(most, Comprobar.LessThan(1e-4));
        });
    }
}
