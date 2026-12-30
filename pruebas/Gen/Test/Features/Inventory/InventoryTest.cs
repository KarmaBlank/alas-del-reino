// Traducido de test/features/inventory/inventory_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Inventory;
using Inventory = global::Worldloom.Features.Inventory.Domain.Inventory;

public static partial class InventoryTestLib
{

    public static void MainOf()
    {
        Comprobar.Group("Inventario (recursos.md §4.2)", () =>
        {
            Comprobar.Test("los materiales van a la mochila y se apilan de a 50", () =>
            {
                var inv = new Inventory();
                Comprobar.Expect(inv.Add(Items.Madera, 120L), 0L);
                Comprobar.Expect(inv.Count(Items.Madera), 120L);
                Comprobar.Expect(inv.Slots[Inventory.HotbarSize].Count, 50L);
                Comprobar.Expect(inv.Slots[Inventory.HotbarSize + 2].Count, 20L);
                for (long i = 0; i < Inventory.HotbarSize; i++)
                {
                    Comprobar.Expect(inv.Slots[i], Comprobar.IsNull);
                }
            });
            Comprobar.Test("las herramientas van a la barra, de a una", () =>
            {
                var inv = new Inventory();
                inv.Add(Items.Hacha, 2L);
                Comprobar.Expect(inv.Slots[0], new ItemStack(Items.Hacha, 1L));
                Comprobar.Expect(inv.Slots[1], new ItemStack(Items.Hacha, 1L));
            });
            Comprobar.Test("primero suma a pilas que ya existen, aunque estén en la barra", () =>
            {
                var inv = new Inventory();
                inv.Slots[3] = new ItemStack(Items.Palo, 10L);
                inv.Add(Items.Palo, 5L);
                Comprobar.Expect(inv.Slots[3].Count, 15L);
            });
            Comprobar.Test("con la mochila llena devuelve lo que no cupo", () =>
            {
                var inv = new Inventory(size: 9L);
                Comprobar.Expect(inv.Add(Items.Piedra, 50L * 9L + 7L), 7L);
                Comprobar.Expect(inv.RoomFor(Items.Piedra), 0L);
            });
            Comprobar.Test("quitar, mover, partir, juntar y ordenar", () =>
            {
                var inv = new Inventory();
                inv.Add(Items.Fibra, 30L);
                Comprobar.Expect(inv.Remove(Items.Fibra, 40L), Comprobar.IsFalse);
                Comprobar.Expect(inv.Remove(Items.Fibra, 10L), Comprobar.IsTrue);
                Comprobar.Expect(inv.Count(Items.Fibra), 20L);
                long from = Inventory.HotbarSize;
                long half = inv.Split(from).Value;
                Comprobar.Expect(inv.Slots[from].Count + inv.Slots[half].Count, 20L);
                inv.Move(half, from);
                Comprobar.Expect(inv.Slots[from].Count, 20L);
                Comprobar.Expect(inv.Slots[half], Comprobar.IsNull);
                inv.QuickMove(from);
                Comprobar.Expect(inv.Slots[0].Id, Items.Fibra);
                inv.Add(Items.Palo, 3L);
                inv.Add(Items.Baya, 2L);
                inv.Sort();
                var ids = D.Build(new DartList<string>(), l1_ =>
                {
                    for (long i = Inventory.HotbarSize; i < inv.Size; i++)
                    {
                        if (inv.Slots[i] is not null)
                        {
                            l1_.Add(inv.Slots[i].Id);
                        }
                    }
                });
                Comprobar.Expect(ids, DartList<string>.Of(new string[] { Items.Palo, Items.Baya }));
            });
            Comprobar.Test("guarda y carga, y conserva ids desconocidos", () =>
            {
                var inv = new Inventory();
                inv.Add(Items.Madera, 12L);
                inv.Slots[20] = new ItemStack("cristal_raro", 3L);
                var back = new Inventory();
                back.LoadJson(inv.ToJson());
                Comprobar.Expect(back.Count(Items.Madera), 12L);
                Comprobar.Expect(back.Slots[20], new ItemStack("cristal_raro", 3L));
                Comprobar.Expect(Items.Of("cristal_raro").Stack, 50L);
            });
        });
        Comprobar.Group("Recetas (§7)", () =>
        {
            Comprobar.Test("se aprenden al recoger un ingrediente", () =>
            {
                var c = new Crafting();
                Comprobar.Expect(c.LearnFrom(Items.Pedernal).Map((System.Func<Recipe, string>)((Recipe r) => r.Id)), DartList<string>.Of(new string[] { Items.Hacha }));
                Comprobar.Expect(c.LearnFrom(Items.Pedernal), Comprobar.IsEmpty);
                Comprobar.Expect(c.LearnFrom(Items.Fibra).Map((System.Func<Recipe, string>)((Recipe r) => r.Id)), Comprobar.ContainsAll(DartList<object>.Of(new object[] { Items.Cuerda, Items.Antorcha })));
            });
            Comprobar.Test("fabricar quita ingredientes y suma el resultado", () =>
            {
                var inv = new Inventory();
                inv.Add(Items.Palo, 3L);
                inv.Add(Items.Pedernal, 2L);
                inv.Add(Items.Fibra, 2L);
                var axe = Recipes.ById(Items.Hacha);
                Comprobar.Expect(Crafting.Craft(axe, inv, nearCampfire: false), 0L);
                Comprobar.Expect(inv.Count(Items.Hacha), 1L);
                Comprobar.Expect(inv.Count(Items.Palo), 0L);
                Comprobar.Expect(Crafting.Craft(axe, inv, nearCampfire: false), Comprobar.IsNull);
            });
            Comprobar.Test("el arranque alcanza: hacha, fogata, antorcha y lecho", () =>
            {
                var inv = new Inventory();
                inv.Add(Items.Palo, 4L);
                inv.Add(Items.Pedernal, 2L);
                inv.Add(Items.Fibra, 10L);
                inv.Add(Items.Piedra, 5L);
                inv.Add(Items.Madera, 7L);
                inv.Add(Items.Hoja, 10L);
                foreach (var id in DartList<string>.Of(new string[]
                {
                    Items.Hacha,
                    Items.Antorcha,
                    Items.Fogata,
                    Items.Cuerda,
                    Items.Cuerda,
                    Items.Lecho,
                }))
                {
                    Comprobar.Expect(Crafting.Craft(Recipes.ById(id), inv, nearCampfire: false), 0L, reason: id);
                }
            });
            Comprobar.Test(("bringToBar: a una casilla vacía de la barra o cambiando de lugar " + "(tutorial_combate.md §5)"), () =>
            {
                var inv = new Inventory();
                inv.Add(Items.Madera, 5L);
                Comprobar.Expect(inv.BringToBar(Items.Madera, swapWith: () => 3), 0L);
                Comprobar.Expect(inv.Slots[0].Id, Items.Madera);
                Comprobar.Expect(inv.Slots[Inventory.HotbarSize], Comprobar.IsNull);
                // Ya en la barra: la misma casilla.
                Comprobar.Expect(inv.BringToBar(Items.Madera, swapWith: () => 3), 0L);
                // Sin el objeto: null.
                Comprobar.Expect(inv.BringToBar(Items.Piedra, swapWith: () => 3), Comprobar.IsNull);
                var full = new Inventory();
                Comprobar.Expect(full.Add(Items.Hacha, Inventory.HotbarSize), 0L);
                full.Add(Items.Madera, 5L);
                Comprobar.Expect(full.BringToBar(Items.Madera, swapWith: () => 3), 3L);
                Comprobar.Expect(full.Slots[3].Id, Items.Madera);
                Comprobar.Expect(full.Slots[Inventory.HotbarSize].Id, Items.Hacha);
                Comprobar.Expect(full.Count(Items.Hacha), Inventory.HotbarSize);
            });
        });
    }
}
