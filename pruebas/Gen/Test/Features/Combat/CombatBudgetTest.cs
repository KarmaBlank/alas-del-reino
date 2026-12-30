// Traducido de test/features/combat/combat_budget_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Combat;

public static partial class CombatBudgetTestLib
{

    /// <summary>
    /// Presupuesto de la zona (`combate.md` §13): la pared es una malla chica
    /// (el de la lógica está en `action_fight_test.dart`).
    /// </summary>
    public static void MainOf()
    {
        Comprobar.Test("la pared es chica: ≤ 2 000 triángulos", () =>
        {
            var ring = ZoneWallMesh.Ring(24.0, 8.0, DartList<double>.Filled(32L, 0.0));
            Comprobar.Expect(ring.Triangles, Comprobar.LessThanOrEqualTo(2000L));
            Comprobar.Expect(ZoneWallMesh.Sphere(24.0).Triangles, Comprobar.LessThanOrEqualTo(2000L));
        });
        Comprobar.Test("recetas de la mesa: espada y arco (las flechas, a mano)", () =>
        {
            foreach (var id in DartList<string>.Of(new string[] { CombatItems.Espada, CombatItems.Arco }))
            {
                var r = Recipes.ById(id);
                Comprobar.Expect(r.Station, StationOfRecipes.Workbench);
                Comprobar.Expect(Items.IsKnown(id), Comprobar.IsTrue);
            }
            var c = new Crafting();
            c.LearnFrom(Items.Cuerda);
            Comprobar.Expect(c.Known, Comprobar.ContainsAll(DartList<object>.Of(new object[] { CombatItems.Espada, CombatItems.Arco })));
            Comprobar.Expect(c.LearnFrom(CombatItems.Arco).Map((System.Func<Recipe, string>)((Recipe r) => r.Id)), Comprobar.Contains(CombatItems.Flecha));
        });
    }
}
