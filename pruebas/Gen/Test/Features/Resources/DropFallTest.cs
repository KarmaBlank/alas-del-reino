// Traducido de test/features/resources/drop_fall_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Resources;

public static partial class DropFallTestLib
{

    /// <summary>El botín cae, rebota y se apoya (`recursos.md` §6.1).</summary>
    public static void MainOf()
    {
        const double r = 100.0;
        double flat(Vector3 d)
        {
            return r;
        }
        // Una loma: el suelo sube hacia +x.
        double slope(Vector3 d)
        {
            return r + 2L * d.X;
        }
        (long Bounces, DropFall F, double T) run(DropFall f, System.Func<Vector3, double> floor)
        {
            double t = 0.0;
            long bounces = 0;
            while ((!f.Asleep) && t < 20L)
            {
                f.Step((double)1L / 120L, floor);
                if (f.BouncedNow)
                {
                    bounces++;
                }
                t += (double)1L / 120L;
            }
            return (Bounces: bounces, F: f, T: t);
        }
        Comprobar.Test("soltado sale hacia arriba, cae, rebota y se apoya en el suelo", () =>
        {
            var at = Vector3.Create(0.0, r + 0.2, 0.0);
            var f = DropFall.Thrown(at, 7L);
            double top = 0.0;
            double t = 0.0;
            while ((!f.Asleep) && t < 20L)
            {
                f.Step((double)1L / 120L, flat);
                top = System.Math.Max(top, f.Position.Length - r);
                t += (double)1L / 120L;
            }
            Comprobar.Expect(top, Comprobar.GreaterThan(0.25));
            // sube un poco
            Comprobar.Expect(f.Asleep, Comprobar.IsTrue);
            Comprobar.Expect(t, Comprobar.LessThan(4L));
            // Apoyado: ni flota ni se hunde.
            Comprobar.Expect(f.Position.Length - r, Comprobar.CloseTo(DropFall.Radius, 1e-4));
            // No se va lejos.
            Comprobar.Expect(f.Position.DistanceTo(at), Comprobar.LessThan(1.5));
        });
        Comprobar.Test("lo que estaba en el aire cae hasta el suelo", () =>
        {
            (long Bounces, DropFall F, double T) @out = run(DropFall.Resting(Vector3.Create(0.0, r + 1.5, 0.0)), flat);
            Comprobar.Expect(@out.F.Asleep, Comprobar.IsTrue);
            Comprobar.Expect(@out.F.Position.Length - r, Comprobar.CloseTo(DropFall.Radius, 1e-4));
            Comprobar.Expect(@out.Bounces, Comprobar.GreaterThanOrEqualTo(1L));
        });
        Comprobar.Test("lo enterrado sube a la superficie", () =>
        {
            (long Bounces, DropFall F, double T) @out = run(DropFall.Resting(Vector3.Create(0.0, r - 0.3, 0.0)), flat);
            Comprobar.Expect(@out.F.Position.Length - r, Comprobar.CloseTo(DropFall.Radius, 1e-4));
        });
        Comprobar.Test("en una loma se apoya sobre la loma", () =>
        {
            (long Bounces, DropFall F, double T) @out = run(DropFall.Thrown(Vector3.Create(0.0, r + 0.1, 0.0), 3L), slope);
            var d = @out.F.Position.Normalized();
            Comprobar.Expect(@out.F.Asleep, Comprobar.IsTrue);
            Comprobar.Expect(@out.F.Position.Length - slope(d), Comprobar.CloseTo(DropFall.Radius, 1e-4));
        });
        Comprobar.Test("el mismo id cae igual en todas las PCs", () =>
        {
            var a = run(DropFall.Thrown(Vector3.Create(0.0, r, 0.0), 11L), flat).F.Position;
            var b = run(DropFall.Thrown(Vector3.Create(0.0, r, 0.0), 11L), flat).F.Position;
            Comprobar.Expect(a, b);
        });
    }
}
