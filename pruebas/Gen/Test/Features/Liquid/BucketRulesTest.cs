// Traducido de test/features/liquid/bucket_rules_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Liquid;

public static partial class BucketRulesTestLib
{

    public static void MainOf()
    {
        Comprobar.Test("vacío: el aviso dice cómo llenarlo según lo que miras", () =>
        {
            string h(BucketAim a)
            {
                return BucketRules.Hint(full: false, aim: a);
            }
            Comprobar.Expect(h(BucketAim.NaturalWater), "Clic  Llenar el balde");
            Comprobar.Expect(h(BucketAim.CellWater), "Clic  Llenar el balde");
            // Si el clic no hace nada, no hay aviso (`ui.md` R11).
            foreach (var a in DartList<BucketAim>.Of(new BucketAim[]
            {
                BucketAim.None,
                BucketAim.Ground,
                BucketAim.Crops,
                BucketAim.FewWater,
                BucketAim.FarWater,
            }))
            {
                Comprobar.Expect(h(a), Comprobar.IsNull, reason: $"{D.S(a)}");
            }
        });
        Comprobar.Test("lleno: riega la huerta y si no se vacía siempre", () =>
        {
            string h(BucketAim a)
            {
                return BucketRules.Hint(full: true, aim: a);
            }
            Comprobar.Expect(h(BucketAim.Crops), "Clic  Regar la huerta con el balde");
            Comprobar.Expect(h(BucketAim.NaturalWater), "Clic  Vaciar el balde en el agua");
            foreach (var a in DartList<BucketAim>.Of(new BucketAim[]
            {
                BucketAim.None,
                BucketAim.Ground,
                BucketAim.CellWater,
                BucketAim.FewWater,
                BucketAim.FarWater,
            }))
            {
                Comprobar.Expect(h(a), "Clic  Vaciar el balde", reason: $"{D.S(a)}");
            }
        });
        Comprobar.Test("un balde moja 5 × 5 de huerta, la regadera 3 × 3 por carga", () =>
        {
            var sq = PlotRules.BucketSquare((4L, -2L));
            Comprobar.Expect(sq.Length, BucketRules.CropSide * BucketRules.CropSide);
            Comprobar.Expect(sq.ToSet().Length, sq.Length);
            Comprobar.Expect(sq, Comprobar.Contains((2L, -4L)));
            Comprobar.Expect(sq, Comprobar.Contains((6L, 0L)));
            Comprobar.Expect(sq.ToSet().ContainsAll(PlotRules.WaterSquare((4L, -2L))), Comprobar.IsTrue);
        });
    }
}
