// Traducido de test/features/sky/breeze_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Sky;

public static partial class BreezeTestLib
{

    /// <summary>Brisas de vez en cuando (`audio.md` §9.5).</summary>
    public static void MainOf()
    {
        Comprobar.Test("cada 16 a 56 s, de 4 a 8 s, sin cruzarse", () =>
        {
            double lastEnd = DartDouble.NegativeInfinity;
            for (long k = -5; k < 200; k++)
            {
                var (start, length) = Breeze.Window(k);
                Comprobar.Expect(length, Comprobar.InInclusiveRange(4L, 8L));
                Comprobar.Expect(start, Comprobar.GreaterThanOrEqualTo(k * Breeze.Slot + Breeze.Margin));
                Comprobar.Expect(start + length, Comprobar.LessThanOrEqualTo((k + 1) * Breeze.Slot - Breeze.Margin));
                if (double.IsFinite(lastEnd))
                {
                    Comprobar.Expect(start - lastEnd, Comprobar.InInclusiveRange(16L, 56L));
                }
                lastEnd = start + length;
            }
        });
        Comprobar.Test("sube y baja suave, y en calma no hay nada", () =>
        {
            var (start, length) = Breeze.Window(3L);
            Comprobar.Expect(Breeze.At(start - 0.5), 0L);
            Comprobar.Expect(Breeze.At(start + length + 0.5), 0L);
            double top = Breeze.At(start + (length / 2L));
            Comprobar.Expect(top, Comprobar.InInclusiveRange(Breeze.MinPeak, 1L));
            // Sin saltos: de 0,05 s en 0,05 s cambia poco.
            double last = Breeze.At(start - 1L);
            for (double t = start - 1L; t < start + length + 1L; t += 0.05)
            {
                double b = Breeze.At(t);
                Comprobar.Expect(System.Math.Abs((b - last)), Comprobar.LessThan(0.06));
                last = b;
            }
        });
        Comprobar.Test("casi todo el tiempo es calma; la misma para todos", () =>
        {
            long on = 0;
            const long n = 40000;
            for (long i = 0; i < n; i++)
            {
                if (Breeze.At(i * 0.1) > 0L)
                {
                    on++;
                }
            }
            // Una brisa de ~6 s cada 40 s: ~15 % del tiempo.
            Comprobar.Expect((double)on / n, Comprobar.InInclusiveRange(0.1, 0.2));
            Comprobar.Expect(Breeze.At(1234.5), Breeze.At(1234.5));
            Comprobar.Expect(Breeze.Window(5L, seed: 9L), Comprobar.IsNot(Breeze.Window(5L)));
        });
    }
}
