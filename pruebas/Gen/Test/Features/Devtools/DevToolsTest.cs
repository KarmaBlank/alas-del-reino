// Traducido de test/features/devtools/dev_tools_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Devtools;

public static partial class DevToolsTestLib
{

    /// <summary>`herramientas_dev.md` (dueño, 2026-12-15).</summary>
    public static void MainOf()
    {
        Comprobar.TearDown(() => DevTools.Reset());
        Comprobar.Test("apagado por defecto y nada prendido", () =>
        {
            Comprobar.Expect(DevTools.Enabled, Comprobar.IsFalse);
            Comprobar.Expect(DevTools.AnyCheat, Comprobar.IsFalse);
            Comprobar.Expect(DevTools.Available(guest: false), Comprobar.IsFalse);
        });
        Comprobar.Test("como invitado no está disponible", () =>
        {
            DevTools.Enabled = true;
            Comprobar.Expect(DevTools.Available(guest: true), Comprobar.IsFalse);
            Comprobar.Expect(DevTools.Available(guest: false), Comprobar.IsTrue);
            DevTools.Enabled = false;
        });
        Comprobar.Test("cada objeto del juego cae en una categoría y el buscador lo halla", () =>
        {
            var all = DevTools.Items("", DevCategory.All);
            Comprobar.Expect(all.Length, Items.All.Length);
            long sum = 0;
            foreach (var c in DevCategory.Values.Skip(1L))
            {
                sum += DevTools.Items("", c).Length;
            }
            Comprobar.Expect(sum, Items.All.Length, reason: "cada uno en una sola categoría");
            Comprobar.Expect(DevTools.CategoryOf(Items.Of(CombatItems.Arco)), DevCategory.Weapons);
            Comprobar.Expect(DevTools.CategoryOf(Items.Of(GearItems.Silla)), DevCategory.Gear);
            Comprobar.Expect(DevTools.Items("MADERA", DevCategory.All).Map((System.Func<ItemDef, string>)((ItemDef d) => d.Id)), Comprobar.Contains(Items.Madera));
            Comprobar.Expect(DevTools.Fold("Árbol Ñandú"), "arbol nandu");
        });
        Comprobar.Test("clic da 1; Mayús, el montón entero", () =>
        {
            var d = Items.Of(Items.Madera);
            Comprobar.Expect(DevTools.AmountFor(d, shift: false), 1L);
            Comprobar.Expect(DevTools.AmountFor(d, shift: true), d.Stack);
        });
        Comprobar.Test("sin daño, volar libre y recetas: en memoria y se apagan", () =>
        {
            var h = new Health();
            double full = h.Value;
            DevTools.NoDamage = true;
            Comprobar.Expect(h.Hurt(999.0), Comprobar.IsFalse);
            Comprobar.Expect(h.Value, full);
            DevTools.FreeFly = true;
            Comprobar.Expect(FlightPhysics.DevFly, Comprobar.IsTrue);
            DevTools.AllRecipes = true;
            var c = new Crafting();
            Comprobar.Expect(c.KnownRecipes.Length, Recipes.All.Length);
            DevTools.Reset();
            Comprobar.Expect(DevTools.AnyCheat, Comprobar.IsFalse);
            Comprobar.Expect(h.Hurt(1.0), Comprobar.IsFalse);
            Comprobar.Expect(h.Value, full - 1L);
            Comprobar.Expect(c.KnownRecipes.Length, Comprobar.LessThan(Recipes.All.Length));
        });
    }
}
