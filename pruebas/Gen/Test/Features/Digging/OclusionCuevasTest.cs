// Traducido de test/features/digging/oclusion_cuevas_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Digging;

public static partial class OclusionCuevasTestLib
{

    /// <summary>
    /// La oclusión por conectividad (`cuevas_v2.md` §5): qué lados de una
    /// sección se unen por aire.
    /// </summary>
    public static void MainOf()
    {
        // Una rejilla de 6 × 6 × 6 puntos, toda de roca, y un túnel a mano.
        const long n = 6;
        double[] rock()
        {
            var o1_ = new double[n * n * n];
            o1_.FillRange(0L, n * n * n, 1.0);
            return o1_;
        }
        void air(double[] f, long p, long q, long l)
        {
            f[(l * n + q) * n + p] = -1.0;
        }
        long linksOf(double[] f)
        {
            return DigLinks.Of(f, n, 0L, n - 1, 0L, n - 1, 0L, n - 1);
        }
        Comprobar.Test("toda roca: nada se une", () => { Comprobar.Expect(linksOf(rock()), DigLinks.None); });
        Comprobar.Test("toda aire: todo se une con todo", () =>
        {
            double[] f = new double[n * n * n];
            f.FillRange(0L, n * n * n, -1.0);
            Comprobar.Expect(linksOf(f), DigLinks.All);
        });
        Comprobar.Test("un túnel recto en i une lowI con highI y con nada más", () =>
        {
            double[] f = rock();
            for (long p = 0; p < n; p++)
            {
                air(f, p, 2L, 2L);
            }
            long links = linksOf(f);
            Comprobar.Expect(DigLinks.Joins(links, 0L, 1L), Comprobar.IsTrue);
            Comprobar.Expect(DigLinks.Joins(links, 1L, 0L), Comprobar.IsTrue);
            for (long b = 2; b < 6; b++)
            {
                Comprobar.Expect(DigLinks.Joins(links, 0L, b), Comprobar.IsFalse, reason: $"lado {b}");
            }
        });
        Comprobar.Test("un codo une el lado de abajo con highJ", () =>
        {
            double[] f = rock();
            for (long l = 0; l <= 3; l++)
            {
                air(f, 2L, 2L, l);
            }
            for (long q = 2; q < n; q++)
            {
                air(f, 2L, q, 3L);
            }
            long links = linksOf(f);
            Comprobar.Expect(DigLinks.Joins(links, 4L, 3L), Comprobar.IsTrue);
            Comprobar.Expect(DigLinks.Joins(links, 4L, 5L), Comprobar.IsFalse);
            Comprobar.Expect(DigLinks.Joins(links, 0L, 1L), Comprobar.IsFalse);
        });
        Comprobar.Test("dos bolsas separadas no se unen entre sí", () =>
        {
            double[] f = rock();
            for (long p = 0; p < 2; p++)
            {
                air(f, p, 1L, 1L);
                // toca lowI
            }
            for (long p = 4; p < n; p++)
            {
                air(f, p, 4L, 4L);
                // toca highI
            }
            long links = linksOf(f);
            Comprobar.Expect(DigLinks.Joins(links, 0L, 1L), Comprobar.IsFalse);
        });
        Comprobar.Test("cada bolsa que toca un lado lo une consigo mismo", () =>
        {
            double[] f = rock();
            air(f, 0L, 3L, 3L);
            Comprobar.Expect(DigLinks.Joins(linksOf(f), 0L, 0L), Comprobar.IsTrue);
        });
    }
}
