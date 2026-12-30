// Traducido de test/features/inventory/learn_from_inventory_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Inventory;
using Inventory = global::Worldloom.Features.Inventory.Domain.Inventory;

public static partial class LearnFromInventoryTestLib
{

    /// <summary>
    /// Dueño, 2026-12-13: «la receta de la flecha nunca apareció». Solo se
    /// aprendía al recoger con `receive` o al fabricar; el kit de prueba y
    /// las partidas con el arco ya en la mochila no la enseñaban.
    /// </summary>
    public static void MainOf()
    {
        bool knowsArrow(Crafting c)
        {
            return c.KnownRecipes.Any((Recipe r) => r.Result == CombatItems.Flecha);
        }
        Comprobar.Test("el kit de prueba enseña la receta de la flecha", () =>
        {
            var inv = new Inventory();
            foreach (var it1_ in TestKit.All)
            {
                var id = it1_.Item1;
                long n = it1_.Item2;
                inv.Add(id, n);
            }
            Comprobar.Expect(inv.Count(CombatItems.Arco), Comprobar.GreaterThan(0L));
            var c = new Crafting();
            Comprobar.Expect(knowsArrow(c), Comprobar.IsFalse);
            var fresh = c.LearnFromInventory(inv);
            Comprobar.Expect(knowsArrow(c), Comprobar.IsTrue);
            Comprobar.Expect(fresh.Any((Recipe r) => r.Result == CombatItems.Flecha), Comprobar.IsTrue);
        });
        Comprobar.Test("una partida con arco y sin la receta la aprende al cargar", () =>
        {
            var saved = new Inventory();
            saved.Add(CombatItems.Arco, 1L);
            var inv = new Inventory();
            inv.LoadJson(saved.ToJson());
            var c = new Crafting();
            c.LearnFromInventory(inv);
            Comprobar.Expect(knowsArrow(c), Comprobar.IsTrue);
            // Una sola vez: cargar de nuevo no la vuelve a anunciar.
            Comprobar.Expect(c.LearnFromInventory(inv), Comprobar.IsEmpty);
        });
        Comprobar.Test("lo que entra a la mochila por cualquier lado enseña", () =>
        {
            var c = new Crafting();
            var inv = new Inventory();
            inv.OnGained = (string id, long n) => { c.LearnFrom(id); };
            inv.Add(CombatItems.Arco, 1L);
            Comprobar.Expect(knowsArrow(c), Comprobar.IsTrue);
        });
    }
}
