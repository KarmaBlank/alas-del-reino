// Traducido de test/features/digging/hoyo_quieto_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Digging;


public partial class DigWorld : FlightWorld
{
    public readonly DartList<DigOp> Ops;
    public readonly double Slope;
    public FlightState Me;

    public DigWorld(DartList<DigOp> ops, double slope = 0.1)
    {
        this.Ops = ops;
        this.Slope = slope;
    }

    public double Base(Vector3 d)
    {
        return HoyoQuietoTestLib.RadiusOf + (d.X / d.Y) * HoyoQuietoTestLib.RadiusOf * Slope;
    }

    public double Ground(Vector3 d)
    {
        double b = Base(d);
        var s = Me;
        // Como `DigController._ground`: cerca del viajero, bajo sus pies.
        double from = b + 3.6;
        if (s is not null)
        {
            var p = s.Position;
            double along = p.Dot(d);
            if (p.Length2 - along * along < 1.0)
            {
                from = p.Length - new FlightTuning().GroundOffset + 0.35;
            }
        }
        return DigOps.SurfaceBelow((double r) => DigOps.DensityWith(b, d.X * r, d.Y * r, d.Z * r, Ops), from, b - 3L) ?? b;
    }

    public double SeaRadius
    {
        get => HoyoQuietoTestLib.RadiusOf - 10L;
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

    public virtual Vector3 ObstaclePush(Vector3 p, double r)
    {
        return null;
    }
}
public static partial class HoyoQuietoTestLib
{
    /// <summary>
    /// Parado quieto en lo picado (`picar.md` §6, 2026-12-09: «me meto en el
    /// hoyito que hice, empiezo a temblar muchísimo»): el suelo es el de la
    /// densidad, como `DigController` (cerca del viajero, la primera
    /// superficie bajo sus pies + 0,35 u), en una ladera suave.
    /// </summary>
    public const double RadiusOf = 12500.0;

    public static Vector3 At(double x, double z, double r)
    {
        return Vector3.Create(x, HoyoQuietoTestLib.RadiusOf, z).Normalized() * r;
    }

    public static void MainOf()
    {
        // Llega caminando desde 1,5 u, se para en (0, 0) y se queda 3 s:
        // cuánto se mueve el último segundo.
        double settle(DartList<DigOp> ops, double slope = 0.1)
        {
            var w = new DigWorld(ops, slope: slope);
            var start = Vector3.Create(-1.5, HoyoQuietoTestLib.RadiusOf, 0.0).Normalized();
            var s = new FlightState(position: start * (w.Ground(start) + 0.12), forward: Vector3.Create(1.0, 0.0, 0.0));
            w.Me = s;
            var p = new FlightPhysics(world: w);
            // Camina hasta el centro.
            for (long i = 0; i < 600 && s.Position.X < 0L; i++)
            {
                p.Step(s, new FlightInput(pitch: 0.5), (double)1L / 120L);
            }
            for (long i = 0; i < 240; i++)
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
            Comprobar.Expect(s.IsGrounded, Comprobar.IsTrue);
            // Llegó: está en lo picado, no se quedó en el borde.
            Comprobar.Expect(System.Math.Abs(s.Position.X), Comprobar.LessThan(0.3));
            var d = s.Position.Normalized();
            if (((DigOp)(object)ops.First).Kind == DigOpKind.Dig)
            {
                Comprobar.Expect(w.Ground(d), Comprobar.LessThan(w.Base(d) - 0.1));
            }
            return most;
        }
        var c = HoyoQuietoTestLib.At(0.0, 0.0, HoyoQuietoTestLib.RadiusOf);
        Comprobar.Test("quieto en un cráter de un golpe", () =>
        {
            Comprobar.Expect(settle(DartList<DigOp>.Of(new DigOp[] { DigOp.Dig(c + (c.Normalized() * (-0.08))) })), Comprobar.LessThan(1e-4));
        });
        Comprobar.Test("quieto en un hoyo hondo (8 golpes)", () =>
        {
            var ops = D.Build(new DartList<DigOp>(), l1_ =>
            {
                for (long k = 0; k < 8; k++)
                {
                    l1_.Add(DigOp.Dig(c + (c.Normalized() * ((-0.08) - k * 0.25))));
                }
            });
            Comprobar.Expect(settle(ops), Comprobar.LessThan(1e-4));
        });
        Comprobar.Test("quieto en una zanja de 6 golpes", () =>
        {
            var ops = D.Build(new DartList<DigOp>(), l2_ =>
            {
                for (long k = 0; k < 6; k++)
                {
                    l2_.Add(DigOp.Dig(HoyoQuietoTestLib.At((-0.75) + k * 0.3, 0.0, HoyoQuietoTestLib.RadiusOf - 0.08)));
                }
            });
            Comprobar.Expect(settle(ops), Comprobar.LessThan(1e-4));
        });
        Comprobar.Test("quieto sobre un montículo y sobre lo aplanado", () =>
        {
            Comprobar.Expect(settle(DartList<DigOp>.Of(new DigOp[] { DigOp.Add(c, DigMaterial.Soil) })), Comprobar.LessThan(1e-4));
            Comprobar.Expect(settle(DartList<DigOp>.Of(new DigOp[] { DigOp.Flat(c, HoyoQuietoTestLib.RadiusOf - 0.2) }), slope: 0.27), Comprobar.LessThan(1e-4));
        });
    }
}
