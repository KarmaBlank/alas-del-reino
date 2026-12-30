// Traducido de test/app/loom_animation_test.dart.
#nullable disable
namespace Worldloom.Test.App;

public static partial class LoomAnimationTestLib
{

    /// <summary>El telar de la carga a todo el ancho (`mundos.md` §8.4).</summary>
    public static void MainOf()
    {
        Comprobar.Test("los hilos van de borde a borde", () =>
        {
            Comprobar.Expect(LoomAnimation.X(0.0), 0L);
            Comprobar.Expect(LoomAnimation.X(1.0), 1L);
        });
        Comprobar.Test("en los bordes los hilos todavía ondulan", () =>
        {
            // Lo más que se aparta un hilo de su línea en el borde, a lo largo de
            // un rato: al menos un tercio de lo que se aparta en el medio.
            double reach(double u)
            {
                double most = 0.0;
                for (double t = 0.0; t < 10L; t += 0.05)
                {
                    double rest = LoomAnimation.CenterY;
                    most = (System.Math.Abs((LoomAnimation.Y(3L, u, t) - rest)) > most) ? System.Math.Abs((LoomAnimation.Y(3L, u, t) - rest)) : most;
                }
                return most;
            }
            Comprobar.Expect(reach(0.0), Comprobar.GreaterThan(reach(0.5) / 3L));
            Comprobar.Expect(reach(1.0), Comprobar.GreaterThan(reach(0.5) / 3L));
        });
        Comprobar.Test("la lanzadera cruza casi todo el ancho", () =>
        {
            double lo = 1.0;
            double hi = 0.0;
            for (double t = 0.0; t < 10L; t += 0.01)
            {
                double x = LoomAnimation.X(LoomAnimation.ShuttleU(t));
                if (x < lo)
                {
                    lo = x;
                }
                if (x > hi)
                {
                    hi = x;
                }
            }
            Comprobar.Expect(lo, Comprobar.LessThan(0.05));
            Comprobar.Expect(hi, Comprobar.GreaterThan(0.95));
        });
        Comprobar.Test("los hilos no se salen de la banda del medio", () =>
        {
            for (long i = 0; i < LoomAnimation.Threads; i++)
            {
                for (double u = 0.0; u <= 1L; u += 0.01)
                {
                    double y = LoomAnimation.Y(i, u, 3.7);
                    Comprobar.Expect(y, Comprobar.InInclusiveRange(0.45, 0.67));
                }
            }
        });
    }
}
