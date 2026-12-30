// Traducido de test/features/vegetation/grass_burial_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Vegetation;

public static partial class GrassBurialTestLib
{

    /// <summary>
    /// La hierba bajo tierra (`grass_v2.md`, «Bajo tierra»): desde una cueva no
    /// se ve el prado de arriba a través de la roca (pasto flotando,
    /// 2026-12-16).
    /// </summary>
    public static void MainOf()
    {
        Comprobar.Test("al aire libre la hierba está entera", () =>
        {
            Comprobar.Expect(GrassBurialLib.GrassBuried(deep: 0.0, cover: 0.0, depth: -1.7), 0L);
            Comprobar.Expect(GrassBurialLib.GrassBuried(deep: 0.0, cover: 0.0, depth: 0.0), 0L);
        });
        Comprobar.Test("hondo en la cueva no queda ninguna brizna", () =>
        {
            Comprobar.Expect(GrassBurialLib.GrassBuried(deep: 1.0, cover: 1.0, depth: 30.0), 1L);
            // Bajo una entrada (cueva a 8 u, la cáscara aún apagada): igual.
            Comprobar.Expect(GrassBurialLib.GrassBuried(deep: 0.0, cover: 1.0, depth: 8.0), 1L);
        });
        Comprobar.Test("en el fondo de un pozo natural, sin techo, tampoco", () => { Comprobar.Expect(GrassBurialLib.GrassBuried(deep: 0.0, cover: 0.0, depth: 20.0), 1L); });
        Comprobar.Test("un hoyo del pico o un túnel poco hondo conservan la de afuera", () =>
        {
            // El hoyo más hondo del pico (12 u), a cielo abierto.
            Comprobar.Expect(GrassBurialLib.GrassBuried(deep: 0.0, cover: 0.0, depth: 12.0), 0L);
            // Un túnel a 2 u bajo el suelo.
            Comprobar.Expect(GrassBurialLib.GrassBuried(deep: 0.0, cover: 1.0, depth: 2.0), 0L);
        });
        Comprobar.Test("se funde: entre los bordes va de 0 a 1 sin saltos", () =>
        {
            double last = 0.0;
            for (double d = 0.0; d <= 20L; d += 0.25)
            {
                double k = GrassBurialLib.GrassBuried(deep: 0.0, cover: 1.0, depth: d);
                Comprobar.Expect(k, Comprobar.GreaterThanOrEqualTo(last));
                Comprobar.Expect(k - last, Comprobar.LessThan(0.2), reason: $"salto a {D.S(d)} u");
                last = k;
            }
        });
    }
}
