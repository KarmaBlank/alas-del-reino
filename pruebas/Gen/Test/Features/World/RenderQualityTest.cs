// Traducido de test/features/world/render_quality_test.dart.
#nullable disable
namespace Worldloom.Test.Features.World;

public static partial class RenderQualityTestLib
{

    public static void MainOf()
    {
        // [seconds] de muestras de medio segundo a [fps].
        bool run(AutoQuality q, double fps, double seconds, bool loading = false)
        {
            bool changed = false;
            for (double t = 0.0; t < seconds; t += 0.5)
            {
                changed = q.Sample(fps, 0.5, loading: loading) || changed;
            }
            return changed;
        }
        Comprobar.Test("al abrir y mientras carga no cambia nada", () =>
        {
            var q = new AutoQuality();
            Comprobar.Expect(run(q, 10.0, 5.5), Comprobar.IsFalse);
            Comprobar.Expect(run(q, 10.0, 20.0, loading: true), Comprobar.IsFalse);
            Comprobar.Expect(q.Scale, 1.0);
        });
        // Una PC: los ms de procesador y los de tarjeta a resolución nativa
        // (25 % fijo, `rendimiento.md` §5). La escala más baja que tocó.
        double play(AutoQuality q, double cpu, double gpu, double seconds)
        {
            double least = q.Scale;
            for (double t = 0.0; t < seconds; t += 0.5)
            {
                double s = q.Scale;
                double ms = DartList<double>.Of(new double[] { cpu, gpu * (0.75 * s * s + 0.25), 16.67 }).Reduce((double a, double b) => (a > b) ? a : b);
                q.Sample(1000L / ms, 0.5);
                if (q.Scale < least)
                {
                    least = q.Scale;
                }
            }
            return least;
        }
        Comprobar.Test("si el límite es la tarjeta, baja escalón por escalón", () =>
        {
            var q = new AutoQuality();
            run(q, 60.0, 6.0);
            play(q, 8.0, 70.0, 60.0);
            Comprobar.Expect(q.Scale, D.R(QualityLevels.Scales.Last));
        });
        Comprobar.Test("si el límite es el procesador, no se queda borroso", () =>
        {
            var q = new AutoQuality();
            run(q, 60.0, 6.0);
            // 45 FPS en el bosque, con la tarjeta de sobra.
            Comprobar.Expect(play(q, 22.0, 6.0, 120.0), 0.85, reason: "nunca más de un escalón");
            double blurry = 0.0;
            for (double t = 0.0; t < 300L; t += 0.5)
            {
                q.Sample(45.0, 0.5);
                if (q.Scale < 1L)
                {
                    blurry += 0.5;
                }
            }
            Comprobar.Expect(blurry / 300L, Comprobar.LessThan(0.06));
        });
        Comprobar.Test("un bajón corto no cambia la calidad", () =>
        {
            var q = new AutoQuality();
            run(q, 60.0, 8.0);
            run(q, 30.0, 1.0);
            run(q, 60.0, 2.0);
            Comprobar.Expect(q.Scale, 1.0);
        });
        Comprobar.Test("si sobra, sube; si al subir cae, no vuelve a probar en un rato", () =>
        {
            var q = new AutoQuality();
            run(q, 60.0, 6.0);
            run(q, 40.0, 2.0);
            // baja a 0.85
            Comprobar.Expect(q.Level, 1L);
            run(q, 60.0, 15.0);
            // sobra: sube a 1.0
            Comprobar.Expect(q.Level, 0L);
            run(q, 40.0, 2.0);
            // no aguantó: baja otra vez
            Comprobar.Expect(q.Level, 1L);
            run(q, 60.0, 60.0);
            // y se queda ahí
            Comprobar.Expect(q.Level, 1L);
        });
        Comprobar.Test("modos fijos y pasos de las nubes", () =>
        {
            Comprobar.Expect(QualityLevels.ScaleFor(QualityMode.Low), 0.5);
            Comprobar.Expect(QualityLevels.CloudStepFor(1.0), 1.0);
            Comprobar.Expect(QualityLevels.CloudStepFor(0.5), 2.0);
            Comprobar.Expect(QualityMode.Parse("medium"), QualityMode.Medium);
            Comprobar.Expect(QualityMode.Parse(null), QualityMode.Auto);
        });
    }
}
