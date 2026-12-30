// Traducido de test/features/storage/storage_domain_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Storage;
using Inventory = global::Worldloom.Features.Inventory.Domain.Inventory;

public static partial class StorageDomainTestLib
{

    /// <summary>Inventario y cofres (`inventario.md` §11).</summary>
    public static Inventory _bag(DartMap<long, ItemStack> at)
    {
        var inv = new Inventory();
        at.ForEach((long i, ItemStack s) => { inv.Slots[i] = s; });
        return inv;
    }

    public static long _total(IEnumerable<Inventory> invs, string id)
    {
        return invs.Fold(0L, (long a, Inventory inv) => a + inv.Count(id));
    }

    public static (long Id, Inventory Inv, ChestMeta Meta) _chest(long id, StorageCategory tag = null, DartMap<string, long> has = null)
    {
        var inv = new Inventory(size: ChestRules.SlotsAt(1L));
        if (has is { } t1_) t1_.ForEach((a0, a1) => inv.Add(a0, a1));
        return (Id: id, Inv: inv, Meta: new ChestMeta(tag: tag));
    }

    public static void MainOf()
    {
        Comprobar.Group("categorías (§2)", () =>
        {
            Comprobar.Test("cada objeto en una", () =>
            {
                Comprobar.Expect(StorageCategory.Of(Items.Madera), StorageCategory.Materials);
                Comprobar.Expect(StorageCategory.Of(Items.Baya), StorageCategory.Food);
                Comprobar.Expect(StorageCategory.Of(Items.Hacha), StorageCategory.Tools);
                Comprobar.Expect(StorageCategory.Of(Items.Antorcha), StorageCategory.Tools);
                Comprobar.Expect(StorageCategory.Of(CombatItems.Espada), StorageCategory.Gear);
                Comprobar.Expect(StorageCategory.Of(CombatItems.Flecha), StorageCategory.Gear);
                Comprobar.Expect(StorageCategory.Of(CombatItems.Escama), StorageCategory.Materials);
                Comprobar.Expect(StorageCategory.Of(Items.Fogata), StorageCategory.Building);
            });
            Comprobar.Test("todos los objetos del juego tienen categoría", () =>
            {
                foreach (var d in Items.All)
                {
                    Comprobar.Expect(StorageCategory.Values, Comprobar.Contains(StorageCategory.Of(d.Id)));
                }
            });
            Comprobar.Test("el depósito no lleva herramientas ni equipo", () =>
            {
                Comprobar.Expect(StorageCategory.Deposits(Items.Madera), Comprobar.IsTrue);
                Comprobar.Expect(StorageCategory.Deposits(Items.Hacha), Comprobar.IsFalse);
                Comprobar.Expect(StorageCategory.Deposits(CombatItems.Arco), Comprobar.IsFalse);
            });
        });
        Comprobar.Group("buscador (§2)", () =>
        {
            Comprobar.Test("sin mayúsculas ni tildes, todas las palabras", () =>
            {
                Comprobar.Expect(StorageQuery.Fold("Ñandú ÁRBOL"), "nandu arbol");
                Comprobar.Expect(StorageQuery.Matches(Items.Cana, query: "cana"), Comprobar.IsTrue);
                Comprobar.Expect(StorageQuery.Matches(Items.Cana, query: "CAÑA pesca"), Comprobar.IsTrue);
                Comprobar.Expect(StorageQuery.Matches(Items.Cana, query: "caña madera"), Comprobar.IsFalse);
                Comprobar.Expect(StorageQuery.Matches(Items.Baya, query: "comida"), Comprobar.IsTrue);
            });
            Comprobar.Test("filtro por categoría", () =>
            {
                Comprobar.Expect(StorageQuery.Matches(Items.Baya, filter: StorageCategory.Food), Comprobar.IsTrue);
                Comprobar.Expect(StorageQuery.Matches(Items.Madera, filter: StorageCategory.Food), Comprobar.IsFalse);
            });
        });
        Comprobar.Group("orden (§3)", () =>
        {
            Comprobar.Test("por tipo junta pilas y no toca la barra", () =>
            {
                var inv = StorageDomainTestLib._bag(new DartMap<long, ItemStack>
                {
                    { 0L, new ItemStack(Items.Hacha, 1L) },
                    { 8L, new ItemStack(Items.Baya, 10L) },
                    { 9L, new ItemStack(Items.Madera, 30L) },
                    { 12L, new ItemStack(Items.Madera, 30L) },
                    { 20L, new ItemStack(Items.Baya, 5L) },
                });
                StorageQuery.Sort(inv, StorageSort.Type, from: Inventory.HotbarSize);
                Comprobar.Expect(inv.Slots[0], new ItemStack(Items.Hacha, 1L));
                Comprobar.Expect(inv.Slots[8], new ItemStack(Items.Madera, 50L));
                Comprobar.Expect(inv.Slots[9], new ItemStack(Items.Madera, 10L));
                Comprobar.Expect(inv.Slots[10], new ItemStack(Items.Baya, 15L));
                Comprobar.Expect(inv.Slots[11], Comprobar.IsNull);
            });
            Comprobar.Test("por cantidad y por nombre", () =>
            {
                var inv = new Inventory(size: 24L);
                inv.Add(Items.Piedra, 3L);
                inv.Add(Items.Baya, 20L);
                inv.Add(Items.Madera, 7L);
                StorageQuery.Sort(inv, StorageSort.Count);
                Comprobar.Expect(inv.Slots.Take(3L).Map((System.Func<ItemStack, string>)((ItemStack s) => s.Id)), DartList<string>.Of(new string[] { Items.Baya, Items.Madera, Items.Piedra }));
                StorageQuery.Sort(inv, StorageSort.Name);
                Comprobar.Expect(inv.Slots.Take(3L).Map((System.Func<ItemStack, string>)((ItemStack s) => s.Id)), DartList<string>.Of(new string[] { Items.Baya, Items.Madera, Items.Piedra }));
            });
        });
        Comprobar.Group("niveles (§6)", () =>
        {
            Comprobar.Test("casillas y costos", () =>
            {
                Comprobar.Expect(ChestRules.SlotsAt(1L), 24L);
                Comprobar.Expect(ChestRules.SlotsAt(2L), 36L);
                Comprobar.Expect(ChestRules.SlotsAt(3L), 48L);
                Comprobar.Expect(ChestRules.CostTo(2L), Comprobar.IsNotEmpty);
                Comprobar.Expect(ChestRules.CostTo(4L), Comprobar.IsEmpty);
                Comprobar.Expect(ChestRules.NeedsWorkbench(3L), Comprobar.IsTrue);
                Comprobar.Expect(ChestRules.NeedsWorkbench(2L), Comprobar.IsFalse);
            });
            Comprobar.Test("subir conserva todo en sus casillas", () =>
            {
                var inv = new Inventory(size: 24L);
                inv.Slots[5] = new ItemStack(Items.Madera, 40L);
                inv.Slots[23] = new ItemStack(Items.Baya, 3L);
                var big = ChestRules.Resize(inv, 36L);
                Comprobar.Expect(big.Size, 36L);
                Comprobar.Expect(big.Slots[5], new ItemStack(Items.Madera, 40L));
                Comprobar.Expect(big.Slots[23], new ItemStack(Items.Baya, 3L));
                Comprobar.Expect(big.Slots[30], Comprobar.IsNull);
            });
            Comprobar.Test("meta por JSON y partida vieja", () =>
            {
                var m = new ChestMeta(level: 2L, tag: StorageCategory.Food);
                var back = ChestMeta.FromJson(m.ToJson());
                Comprobar.Expect(back.Level, 2L);
                Comprobar.Expect(back.Tag, StorageCategory.Food);
                var old = ChestMeta.FromJson(null);
                Comprobar.Expect(old.Level, 1L);
                Comprobar.Expect(old.Tag, Comprobar.IsNull);
                Comprobar.Expect(ChestRules.Title(back), "Cofre de comida");
            });
            Comprobar.Test("categoría dominante", () =>
            {
                var inv = new Inventory(size: 24L);
                inv.Add(Items.Baya, 5L);
                inv.Add(Items.Madera, 20L);
                Comprobar.Expect(ChestRules.Dominant(inv), StorageCategory.Materials);
                Comprobar.Expect(ChestRules.Dominant(new Inventory(size: 24L)), Comprobar.IsNull);
            });
        });
        Comprobar.Group("depósito rápido (§5)", () =>
        {
            Comprobar.Test("al que ya lo tiene, después a su tipo, después Auto vacío", () =>
            {
                var bag = StorageDomainTestLib._bag(new DartMap<long, ItemStack>
                {
                    { 0L, new ItemStack(Items.Madera, 10L) },
                    { 3L, new ItemStack(Items.Hacha, 1L) },
                    { 8L, new ItemStack(Items.Madera, 20L) },
                    { 9L, new ItemStack(Items.Baya, 12L) },
                    { 10L, new ItemStack(Items.Piedra, 15L) },
                    { 11L, new ItemStack(Items.Hacha, 1L) },
                });
                (long Id, Inventory Inv, ChestMeta Meta) food = StorageDomainTestLib._chest(1L, tag: StorageCategory.Food);
                (long Id, Inventory Inv, ChestMeta Meta) wood = StorageDomainTestLib._chest(2L, has: new DartMap<string, long> { { Items.Madera, 5L } });
                (long Id, Inventory Inv, ChestMeta Meta) empty = StorageDomainTestLib._chest(3L);
                var plan = QuickDeposit.Plan(bag, DartList<(long Id, Inventory Inv, ChestMeta Meta)>.Of(new (long Id, Inventory Inv, ChestMeta Meta)[]
                {
                    food,
                    wood,
                    empty,
                }));
                // La piedra es material como la madera: va al Auto de materiales.
                Comprobar.Expect(plan.Moves[2L], new DartMap<string, long> { { Items.Madera, 20L }, { Items.Piedra, 15L } });
                Comprobar.Expect(plan.Moves[1L], new DartMap<string, long> { { Items.Baya, 12L } });
                Comprobar.Expect(plan.Moves[3L], Comprobar.IsNull);
                Comprobar.Expect(plan.Left, Comprobar.IsEmpty);
                Comprobar.Expect(plan.Total, 47L);
            });
            Comprobar.Test("Auto vacío toma la categoría y no mezcla", () =>
            {
                var bag = StorageDomainTestLib._bag(new DartMap<long, ItemStack>
                {
                    { 8L, new ItemStack(Items.Baya, 5L) },
                    { 9L, new ItemStack(Items.Madera, 5L) },
                });
                (long Id, Inventory Inv, ChestMeta Meta) a = StorageDomainTestLib._chest(1L);
                (long Id, Inventory Inv, ChestMeta Meta) b = StorageDomainTestLib._chest(2L);
                var plan = QuickDeposit.Plan(bag, DartList<(long Id, Inventory Inv, ChestMeta Meta)>.Of(new (long Id, Inventory Inv, ChestMeta Meta)[]
                {
                    a,
                    b,
                }));
                Comprobar.Expect(plan.Moves[1L], new DartMap<string, long> { { Items.Baya, 5L } });
                Comprobar.Expect(plan.Moves[2L], new DartMap<string, long> { { Items.Madera, 5L } });
            });
            Comprobar.Test("sin cofre para su categoría se queda en la mochila", () =>
            {
                var bag = StorageDomainTestLib._bag(new DartMap<long, ItemStack> { { 8L, new ItemStack(Items.Baya, 5L) } });
                (long Id, Inventory Inv, ChestMeta Meta) wood = StorageDomainTestLib._chest(1L, tag: StorageCategory.Materials);
                var plan = QuickDeposit.Plan(bag, DartList<(long Id, Inventory Inv, ChestMeta Meta)>.Of(new (long Id, Inventory Inv, ChestMeta Meta)[]
                {
                    wood,
                }));
                Comprobar.Expect(plan.IsEmpty, Comprobar.IsTrue);
                Comprobar.Expect(plan.Left, new DartMap<string, long> { { Items.Baya, 5L } });
                Comprobar.Expect(plan.Homeless, DartSet<StorageCategory>.Of(new StorageCategory[] { StorageCategory.Food }));
                Comprobar.Expect(QuickDeposit.Notice(plan), Comprobar.Contains("Comida"));
            });
            Comprobar.Test("lleno pasa al siguiente y nada se duplica", () =>
            {
                (long Id, Inventory Inv, ChestMeta Meta) full = StorageDomainTestLib._chest(1L, tag: StorageCategory.Materials);
                for (long i = 0; i < full.Inv.Size - 1; i++)
                {
                    full.Inv.Slots[i] = new ItemStack(Items.Piedra, 50L);
                }
                (long Id, Inventory Inv, ChestMeta Meta) next = StorageDomainTestLib._chest(2L, tag: StorageCategory.Materials);
                var bag = StorageDomainTestLib._bag(new DartMap<long, ItemStack>
                {
                    { 8L, new ItemStack(Items.Madera, 50L) },
                    { 9L, new ItemStack(Items.Madera, 30L) },
                });
                var plan = QuickDeposit.Plan(bag, DartList<(long Id, Inventory Inv, ChestMeta Meta)>.Of(new (long Id, Inventory Inv, ChestMeta Meta)[]
                {
                    full,
                    next,
                }));
                Comprobar.Expect(plan.Moves[1L], new DartMap<string, long> { { Items.Madera, 50L } });
                Comprobar.Expect(plan.Moves[2L], new DartMap<string, long> { { Items.Madera, 30L } });
                // El plan no cambia los cofres de verdad.
                Comprobar.Expect(full.Inv.Count(Items.Madera), 0L);
                Comprobar.Expect(StorageDomainTestLib._total(DartList<Inventory>.Of(new Inventory[] { bag }), Items.Madera), 80L);
            });
            Comprobar.Test("el JSON del pedido", () =>
            {
                var bag = StorageDomainTestLib._bag(new DartMap<long, ItemStack> { { 8L, new ItemStack(Items.Baya, 2L) } });
                var plan = QuickDeposit.Plan(bag, DartList<(long Id, Inventory Inv, ChestMeta Meta)>.Of(new (long Id, Inventory Inv, ChestMeta Meta)[]
                {
                    StorageDomainTestLib._chest(7L),
                }));
                Comprobar.Expect(plan.ToJson(), new DartMap<string, DartMap<string, long>> { { "7", new DartMap<string, long> { { Items.Baya, 2L } } } });
            });
        });
        Comprobar.Group("pilas (§7)", () =>
        {
            const double r = 0.1;
            const double h = 0.12;
            (double H, long Id, double X, double Yaw, double Z) at(long id, double x, double hh)
            {
                return (H: hh, Id: id, X: x, Yaw: 0.5, Z: 0.0);
            }
            Comprobar.Test("apuntar encima apila con su giro", () =>
            {
                (long Below, double H, double X, double Yaw, double Z) s = ChestStacks.Snap(DartList<(double H, long Id, double X, double Yaw, double Z)>.Of(new (double H, long Id, double X, double Yaw, double Z)[]
                {
                    at(1L, 0.0, 0.0),
                }), 0.05, 0.02, radius: r, height: h).Value;
                Comprobar.Expect(s.X, 0L);
                Comprobar.Expect(s.H, Comprobar.CloseTo(h, 1e-9));
                Comprobar.Expect(s.Yaw, 0.5);
                Comprobar.Expect(s.Below, 1L);
                Comprobar.Expect(ChestStacks.Snap(DartList<(double H, long Id, double X, double Yaw, double Z)>.Of(new (double H, long Id, double X, double Yaw, double Z)[]
                {
                    at(1L, 0.0, 0.0),
                }), 1.0, 0.0, radius: r, height: h), Comprobar.IsNull);
            });
            Comprobar.Test("hasta 4 de alto", () =>
            {
                var col = D.Build(new DartList<(double H, long Id, double X, double Yaw, double Z)>(), l2_ =>
                {
                    for (long i = 0; i < 4; i++)
                    {
                        l2_.Add(at(i + 1, 0.0, i * h));
                    }
                });
                Comprobar.Expect(ChestStacks.Snap(col, 0.0, 0.0, radius: r, height: h), Comprobar.IsNull);
                var three = col.Take(3L).ToList();
                Comprobar.Expect(ChestStacks.Snap(three, 0.0, 0.0, radius: r, height: h).Value.Below, 3L);
            });
            Comprobar.Test("columnas de abajo arriba y quién tiene otro encima", () =>
            {
                var all = DartList<(double H, long Id, double X, double Yaw, double Z)>.Of(new (double H, long Id, double X, double Yaw, double Z)[]
                {
                    at(3L, 0.0, 2L * h),
                    at(1L, 0.0, 0.0),
                    at(9L, 1.0, 0.0),
                    at(2L, 0.0, h),
                });
                var cols = ChestStacks.Columns(all, radius: r);
                Comprobar.Expect(cols, Comprobar.HasLength(2L));
                Comprobar.Expect(((DartList<(double H, long Id, double X, double Yaw, double Z)>)(object)cols.First).Map(((double H, long Id, double X, double Yaw, double Z) c) => c.Id), DartList<long>.Of(new long[] { 1L, 2L, 3L }));
                Comprobar.Expect(ChestStacks.HasAbove(1L, all, radius: r), Comprobar.IsTrue);
                Comprobar.Expect(ChestStacks.HasAbove(3L, all, radius: r), Comprobar.IsFalse);
                Comprobar.Expect(ChestStacks.HasAbove(9L, all, radius: r), Comprobar.IsFalse);
            });
        });
    }
}
