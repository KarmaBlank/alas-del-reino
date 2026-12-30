// Traducido de test/features/digging/camara_cueva_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Digging;

public static partial class CamaraCuevaTestLib
{

    /// <summary>
    /// La cámara de 3.ª persona en las cuevas (`cuevas_v2.md` §7; pedido del
    /// dueño: «la cámara no tiene que traspasar paredes; en un túnel podías ver
    /// a través del techo»). Con la densidad completa de la física, el brazo
    /// jinete → cámara se acorta antes de la roca y nunca la cruza.
    /// </summary>
    public static void MainOf()
    {
        var config = new PlanetConfig(seed: 42L);
        var @base = DigBase.Of(config);
        double sea = config.Radius;
        var @field = new CaveField(42L, sea);
        double ground(Vector3 d)
        {
            (long Face, double U, double V) f = VoxelGrid.FaceUv(d);
            return @base.RadiusAt(f.Face, f.U, f.V);
        }
        double density(Vector3 p)
        {
            double g = ground(p.Normalized());
            return DigOps.DensityWith(g, p.X, p.Y, p.Z, new DartList<DigOp>(), caves: @field);
        }
        // Lo mismo que [DigController.cameraSolidAt].
        bool solid(Vector3 p)
        {
            return density(p) > (-DigController.CameraClearance);
        }
        // Puntos de aire de cueva: angostos (túneles de ~3 u) y de techo bajo.
        var rnd = new DartRandom(7L);
        DartList<Vector3> narrow = new DartList<Vector3>();
        DartList<Vector3> low = new DartList<Vector3>();
        for (long n = 0; n < 40000 && (narrow.Length < 40 || low.Length < 40); n++)
        {
            var d = Vector3.Create(rnd.NextDouble() - 0.5, rnd.NextDouble() - 0.5, rnd.NextDouble() - 0.5).Normalized();
            double g = ground(d);
            if (g < sea + 5L)
            {
                continue;
            }
            var p = d * (g - 20L - 30L * rnd.NextDouble());
            if (density(p) > (-0.6))
            {
                continue;
            }
            var up = p.Normalized();
            double free(Vector3 dir)
            {
                double t = 0.0;
                while (t < 12L && density(p + (dir * t)) < 0L)
                {
                    t += 0.1;
                }
                return t;
            }
            var (e1, e2) = CamaraCuevaTestLib._axes(up);
            double ceiling = free(up);
            double across = free(e1) + free(-e1);
            double across2 = free(e2) + free(-e2);
            if (System.Math.Min(across, across2) <= 3.2 && ceiling < 4L)
            {
                narrow.Add(p);
            }
            else if (ceiling < 2.2)
            {
                low.Add(p);
            }
        }
        void check(DartList<Vector3> pivots)
        {
            long pulled = 0;
            foreach (var pivot in pivots)
            {
                var up = pivot.Normalized();
                var (e1, e2) = CamaraCuevaTestLib._axes(up);
                for (long k = 0; k < 8; k++)
                {
                    double a = (k * System.Math.PI) / 4L;
                    var back = (e1 * System.Math.Cos(a)) + (e2 * System.Math.Sin(a));
                    // Detrás y un poco arriba, y mirando hacia arriba (la cámara baja).
                    foreach (double rise in DartList<double>.Of(new double[] { 0.6, 1.8, -1.0 }))
                    {
                        var eye = pivot + (back * 4.5) + (up * rise);
                        double f = CameraClearance.ReachFine(pivot, eye, solid, maxStep: FollowCamera.BuriedStep);
                        if (f < 1L)
                        {
                            pulled++;
                        }
                        var shown = pivot + ((eye - pivot) * f);
                        var arm = shown - pivot;
                        double len = arm.Length;
                        for (double t = 0.0; t <= len; t += 0.05)
                        {
                            var q = pivot + (arm * ((len == 0) ? 0.0 : t / len));
                            Comprobar.Expect(density(q), Comprobar.LessThanOrEqualTo(0L), reason: $"el brazo cruza roca a {D.ToStringAsFixed(t, 2L)} u");
                        }
                        Comprobar.Expect(density(shown), Comprobar.LessThan(0L));
                    }
                }
            }
            // Las paredes de verdad la frenan.
            Comprobar.Expect(pulled, Comprobar.GreaterThan(pivots.Length * 4));
        }
        Comprobar.Test("en un túnel angosto (~3 u) el brazo nunca cruza la roca", () =>
        {
            Comprobar.Expect(narrow.Length, Comprobar.GreaterThan(10L));
            check(narrow);
        });
        Comprobar.Test("en una caverna de techo bajo el brazo nunca cruza la roca", () =>
        {
            Comprobar.Expect(low.Length, Comprobar.GreaterThan(10L));
            check(low);
        });
        Comprobar.Test("el ojo queda a ~0,35 u de la roca (el plano cercano no la corta)", () =>
        {
            foreach (var pivot in D.Build(new DartList<Vector3>(), l1_ =>
            {
                l1_.AddAll(narrow);
                l1_.AddAll(low);
            }))
            {
                var up = pivot.Normalized();
                var eye = pivot + (up * 6.0);
                double f = CameraClearance.ReachFine(pivot, eye, solid, maxStep: FollowCamera.BuriedStep);
                var shown = pivot + ((eye - pivot) * f);
                // Al menos lo libre de la cámara, salvo que el viajero mismo esté
                // más pegado al techo (entonces el ojo no pasa del pivote).
                if (f > 0L)
                {
                    Comprobar.Expect(density(shown), Comprobar.LessThan(-0.15));
                }
            }
        });
    }

    public static (Vector3, Vector3) _axes(Vector3 up)
    {
        Vector3 @ref = (System.Math.Abs(up.X) < 0.9) ? Vector3.Create(1.0, 0.0, 0.0) : Vector3.Create(0.0, 1.0, 0.0);
        var e1 = up.Cross(@ref);
        e1.Normalize();
        var e2 = up.Cross(e1);
        e2.Normalize();
        return (e1, e2);
    }
}
