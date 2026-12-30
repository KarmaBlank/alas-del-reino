// Traducido de test/features/camp/test_kit_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Camp;
using Inventory = global::Worldloom.Features.Inventory.Domain.Inventory;

public static partial class TestKitTestLib
{

    public static void MainOf()
    {
        Comprobar.Test("--prueba: la barra son 8 herramientas y todo es un objeto real", () =>
        {
            Comprobar.Expect(TestKit.Hotbar.Length, Inventory.HotbarSize);
            foreach (var it1_ in TestKit.All)
            {
                var id = it1_.Item1;
                long n = it1_.Item2;
                Comprobar.Expect(Items.IsKnown(id), Comprobar.IsTrue, reason: id);
                Comprobar.Expect(n, Comprobar.GreaterThan(0L), reason: id);
            }
        });
        Comprobar.Test("--prueba: todo entra en la mochila y la barra queda en orden", () =>
        {
            var inv = new Inventory(size: TestKit.BagSize);
            foreach (var it2_ in TestKit.All)
            {
                var id = it2_.Item1;
                long n = it2_.Item2;
                Comprobar.Expect(inv.Add(id, n), 0L, reason: id);
            }
            for (long i = 0; i < TestKit.Hotbar.Length; i++)
            {
                Comprobar.Expect((inv.Slots[i] is { } t3_ ? t3_.Id : default(string)), TestKit.Hotbar[i].Item1);
            }
            Comprobar.Expect(inv.Slots.Where((ItemStack s) => s is null).Length, Comprobar.GreaterThanOrEqualTo(4L), reason: "queda lugar para juntar");
            Comprobar.Expect(D.Mod(TestKit.BagSize, 8), 0L, reason: "filas completas");
        });
        Comprobar.Test(("--prueba: alcanza para cualquier plano entero, con cimiento " + "(guia.md §6)"), () =>
        {
            var kit = new DartMap<string, long>();
            foreach (var it4_ in TestKit.All)
            {
                var id = it4_.Item1;
                long n = it4_.Item2;
                kit[id] = (kit.Get(id) ?? 0) + n;
            }
            // Llano y en pendiente (hasta donde el plano todavía va).
            foreach (double slope in DartList<double>.Of(new double[] { 0.0, 0.05, 0.1, 0.15, 0.2, 0.3, 0.45 }))
            {
                foreach (var bp in Blueprints.All)
                {
                    for (long q = 0; q < 4; q++)
                    {
                        foreach (var it5_ in DartList<(double, double)>.Of(new (double, double)[]
                        {
                            (slope, 0.0),
                            (0.0, slope),
                            (-slope, slope),
                            (slope, slope),
                        }))
                        {
                            double sx = it5_.Item1;
                            double sz = it5_.Item2;
                            var seat = PlanSeat.Seat(bp, q, 0.0, 0.0, (double x, double z) => sx * x + sz * z);
                            if (seat.Why is not null)
                            {
                                continue;
                            }
                            foreach (var e in Blueprint.CostOf(seat.Pieces).Entries)
                            {
                                Comprobar.Expect(kit.Get(((string)(object)e.Key)) ?? 0, Comprobar.GreaterThanOrEqualTo(D.L(e.Value)), reason: $"{bp.Id} giro {q} pendiente ({D.S(sx)}, {D.S(sz)}): {((string)(object)e.Key)}");
                            }
                        }
                    }
                }
            }
        });
        Comprobar.Test("--prueba: hay una criatura hecha para domar", () => { Comprobar.Expect(TestKit.CompanionSpecies().Implemented, Comprobar.IsTrue); });
        Comprobar.Test("--prueba: la criatura de V se monta en tierra (guia.md §6)", () => { Comprobar.Expect(TestKit.CompanionSpecies().Mount, MountKind.Land); });
    }
}
