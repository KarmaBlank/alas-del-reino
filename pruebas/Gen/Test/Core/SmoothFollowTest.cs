// Traducido de test/core/smooth_follow_test.dart.
#nullable disable
namespace Worldloom.Test.Core;

public static partial class SmoothFollowTestLib
{

    /// <summary>`camera.md` §8: la cámara montada no tiembla.</summary>
    public static void MainOf()
    {
        // Corre [seconds] s a [fps] siguiendo [f] y devuelve el error máximo
        // (valor − f) después de [settle] s.
        (double, double) run(System.Func<double, double> f, double fps = 60.0, double seconds = 6.0, double settle = 2.0, SmoothFollow sf = null)
        {
            var s = sf ?? new SmoothFollow();
            double dt = 1L / fps;
            double lo = DartDouble.Infinity;
            double hi = -DartDouble.Infinity;
            for (long i = 0; i <= seconds * fps; i++)
            {
                double t = i * dt;
                double v = s.Step(dt, f(t));
                if (t >= settle)
                {
                    double e = v - f(t);
                    lo = System.Math.Min(lo, e);
                    hi = System.Math.Max(hi, e);
                }
            }
            return (lo, hi);
        }
        Comprobar.Test("una pendiente se sigue sin atraso", () =>
        {
            // Subiendo una loma: 3,6 u/s hacia arriba (12 u/s con 30 %).
            var (lo, hi) = run((double t) => 3.6 * t, settle: 3.0);
            Comprobar.Expect(System.Math.Abs(lo), Comprobar.LessThan(0.02));
            Comprobar.Expect(System.Math.Abs(hi), Comprobar.LessThan(0.02));
        });
        Comprobar.Test("el rebote de los pasos casi no pasa: un balanceo leve", () =>
        {
            // Pasos a 3 Hz de ±0,1 u sobre una pendiente.
            double f(double t)
            {
                return 2L * t + 0.1 * System.Math.Sin(2L * System.Math.PI * 3L * t);
            }
            var s = new SmoothFollow();
            double dt = (double)1L / 60L;
            double lo = DartDouble.Infinity;
            double hi = -DartDouble.Infinity;
            for (long i = 0; i <= 6L * 60L; i++)
            {
                double t = i * dt;
                double v = s.Step(dt, f(t));
                if (t >= 2L)
                {
                    // Lo que queda del rebote: el valor contra la pendiente sola.
                    double e = v - 2L * t;
                    lo = System.Math.Min(lo, e);
                    hi = System.Math.Max(hi, e);
                }
            }
            Comprobar.Expect((hi - lo) / 2L, Comprobar.LessThan(0.02));
            // ≤ 20 % de ±0,1
        });
        Comprobar.Test("facetas rápidas (8 Hz) casi no se ven", () =>
        {
            double f(double t)
            {
                return 0.05 * System.Math.Abs((2L * (D.Mod((8L * t), 1L)) - 1L));
            }
            var s = new SmoothFollow();
            double lo = DartDouble.Infinity;
            double hi = -DartDouble.Infinity;
            for (long i = 0; i <= 360; i++)
            {
                double v = s.Step((double)1L / 60L, f((double)i / 60));
                if (i > 120)
                {
                    lo = System.Math.Min(lo, v);
                    hi = System.Math.Max(hi, v);
                }
            }
            Comprobar.Expect(hi - lo, Comprobar.LessThan(0.05 * 0.15));
        });
        Comprobar.Test("da casi lo mismo a 30 y a 144 cuadros por segundo", () =>
        {
            double f(double t)
            {
                return 2L * t + 0.1 * System.Math.Sin(2L * System.Math.PI * 3L * t);
            }
            var a = new SmoothFollow();
            var b = new SmoothFollow();
            for (long i = 0; i < 30L * 3L; i++)
            {
                a.Step((double)1L / 30L, f((double)(i + 1) / 30));
            }
            for (long i = 0; i < 144L * 3L; i++)
            {
                b.Step((double)1L / 144L, f((double)(i + 1) / 144));
            }
            Comprobar.Expect(a.Value, Comprobar.CloseTo(b.Value, 0.02));
        });
        Comprobar.Test("nunca se aparta más del tope; un salto grande la recoloca", () =>
        {
            var s = new SmoothFollow(maxLag: 0.2);
            s.Reset(0.0);
            for (long i = 0; i < 60; i++)
            {
                double v = s.Step((double)1L / 60L, (i < 30) ? 0.0 : 1.5);
                Comprobar.Expect(System.Math.Abs((v - ((i < 30) ? (double)(0L) : (double)(1.5)))), Comprobar.LessThanOrEqualTo(0.2 + 1e-9));
            }
            s.Step((double)1L / 60L, 50.0);
            Comprobar.Expect(s.Value, 50L);
        });
    }
}
