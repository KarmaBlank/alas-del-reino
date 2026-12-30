// Traducido de test/features/storage/storage_coop_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Storage;
using Inventory = global::Worldloom.Features.Inventory.Domain.Inventory;
using Pieces = global::Worldloom.Features.Building.Domain.Pieces;

public static partial class StorageCoopTestLib
{

    /// <summary>
    /// Cofres en coop (`inventario.md` §8): el anfitrión valida y todos
    /// aplican lo mismo.
    /// </summary>
    public static BuildState _world()
    {
        var s = new BuildState();
        s.Bases[1L] = new BuildBase(1L, Vector3.Create(0.0, 100.0, 0.0), Vector3.Create(0.0, 1.0, 0.0), "Prueba");
        return s;
    }

    /// <summary>Coloca [type] en (x, z) a través del anfitrión.</summary>
    public static long? _place(BuildState host, DartList<BuildState> all, string type, double x, double z)
    {
        var a = new BuildAuthority(host);
        var @out = a.Handle(new DartMap<string, object>
        {
            { "k", "construir" },
            { "b", 1L },
            { "o", type },
            { "x", x },
            { "z", z },
            { "h", 0.0 },
            { "g", 0.0 },
            { "j", "ana" },
            { "inv", Pieces.Of(type).Cost },
        }, 0.0);
        foreach (var c in @out)
        {
            foreach (var s in all)
            {
                s.Apply(c, me: "ana");
            }
        }
        return @out.IsEmpty ? (long?)(null) : (long?)(D.ToInt((D.Num(((DartMap<string, object>)(object)@out.First)["i"]))));
    }

    public static DartList<DartMap<string, object>> _send(BuildState host, DartList<BuildState> all, DartMap<string, object> req)
    {
        var @out = new BuildAuthority(host).Handle(D.Build(new DartMap<string, object>(), l1_ =>
        {
            l1_.AddAll(req);
            l1_["j"] = "ana";
        }), 1.0);
        foreach (var c in @out)
        {
            foreach (var s in all)
            {
                s.Apply(c, me: "ana");
            }
        }
        return @out;
    }

    public static void MainOf()
    {
        Comprobar.Test("depósito, tipo, orden y nivel dan lo mismo en dos PCs", () =>
        {
            var host = StorageCoopTestLib._world();
            var guest = StorageCoopTestLib._world();
            var all = DartList<BuildState>.Of(new BuildState[] { host, guest });
            long c1 = StorageCoopTestLib._place(host, all, Pieces.Cofre, 0.0, 0.0).Value;
            long c2 = StorageCoopTestLib._place(host, all, Pieces.Cofre, 1.0, 0.0).Value;
            StorageCoopTestLib._send(host, all, new DartMap<string, object> { { "k", "cofre_tipo" }, { "c", c2 }, { "tipo", "food" } });
            Comprobar.Expect(guest.MetaOf(c2).Tag, StorageCategory.Food);
            BuildState copy()
            {
                var o2_ = new BuildState();
                o2_.LoadJson(D.AsMap<string, object>(D.JsonDecode(D.JsonEncode(guest.ToJson()))));
                return o2_;
            }
            var third = copy();
            var fourth = copy();
            var dep = StorageCoopTestLib._send(host, all, new DartMap<string, object>
            {
                { "k", "deposito" },
                { "d", new DartMap<string, DartMap<string, long>>
                {
                    { $"{c1}", new DartMap<string, long> { { Items.Madera, 30L }, { Items.Piedra, 5L } } },
                    { $"{c2}", new DartMap<string, long> { { Items.Baya, 12L } } },
                } },
            });
            Comprobar.Expect(dep, Comprobar.HasLength(1L));
            // Quien deposita gasta lo suyo; los demás, nada.
            Comprobar.Expect(third.Apply(((DartMap<string, object>)(object)dep.First), me: "ana").Spent, new DartMap<string, long> { { Items.Madera, 30L }, { Items.Piedra, 5L }, { Items.Baya, 12L } });
            Comprobar.Expect(fourth.Apply(((DartMap<string, object>)(object)dep.First), me: "otro").Spent, Comprobar.IsEmpty);
            Comprobar.Expect(host.Chests[c1].Count(Items.Madera), 30L);
            Comprobar.Expect(guest.Chests[c1].Count(Items.Madera), 30L);
            Comprobar.Expect(guest.Chests[c2].Count(Items.Baya), 12L);
            StorageCoopTestLib._send(host, DartList<BuildState>.Of(new BuildState[] { guest }), new DartMap<string, object> { { "k", "cofre_orden" }, { "c", c1 }, { "o", "count" } });
            Comprobar.Expect(((ItemStack)(object)guest.Chests[c1].Slots.First).Id, Items.Madera);
            var up = StorageCoopTestLib._send(host, DartList<BuildState>.Of(new BuildState[] { guest }), new DartMap<string, object>
            {
                { "k", "cofre_nivel" },
                { "c", c1 },
                { "n", 2L },
                { "inv", ChestRules.CostTo(2L) },
            });
            Comprobar.Expect(up, Comprobar.HasLength(1L));
            Comprobar.Expect(guest.MetaOf(c1).Level, 2L);
            Comprobar.Expect(guest.Chests[c1].Size, 36L);
            Comprobar.Expect(guest.Chests[c1].Count(Items.Madera), 30L);
            // Guardar y volver a cargar conserva nivel, tipo y lo de adentro.
            var back = new BuildState();
            back.LoadJson(D.AsMap<string, object>(D.JsonDecode(D.JsonEncode(guest.ToJson()))));
            Comprobar.Expect(back.MetaOf(c1).Level, 2L);
            Comprobar.Expect(back.Chests[c1].Size, 36L);
            Comprobar.Expect(back.Chests[c1].Count(Items.Madera), 30L);
            Comprobar.Expect(back.MetaOf(c2).Tag, StorageCategory.Food);
        });
        Comprobar.Test("el anfitrión rechaza lo que no vale", () =>
        {
            var host = StorageCoopTestLib._world();
            long c = StorageCoopTestLib._place(host, DartList<BuildState>.Of(new BuildState[] { host }), Pieces.Cofre, 0.0, 0.0).Value;
            // Saltar del 1 al 3, o pagar de menos.
            Comprobar.Expect(StorageCoopTestLib._send(host, DartList<BuildState>.Of(new BuildState[] { host }), new DartMap<string, object>
            {
                { "k", "cofre_nivel" },
                { "c", c },
                { "n", 3L },
                { "inv", ChestRules.CostTo(3L) },
            }), Comprobar.IsEmpty);
            Comprobar.Expect(StorageCoopTestLib._send(host, DartList<BuildState>.Of(new BuildState[] { host }), new DartMap<string, object>
            {
                { "k", "cofre_nivel" },
                { "c", c },
                { "n", 2L },
                { "inv", new DartMap<string, long> { { Items.Madera, 1L } } },
            }), Comprobar.IsEmpty);
            // El nivel 3 pide mesa de trabajo.
            StorageCoopTestLib._send(host, DartList<BuildState>.Of(new BuildState[] { host }), new DartMap<string, object>
            {
                { "k", "cofre_nivel" },
                { "c", c },
                { "n", 2L },
                { "inv", ChestRules.CostTo(2L) },
            });
            Comprobar.Expect(StorageCoopTestLib._send(host, DartList<BuildState>.Of(new BuildState[] { host }), new DartMap<string, object>
            {
                { "k", "cofre_nivel" },
                { "c", c },
                { "n", 3L },
                { "inv", ChestRules.CostTo(3L) },
            }), Comprobar.IsEmpty);
            // Depositar más de lo que cabe: nada.
            Comprobar.Expect(StorageCoopTestLib._send(host, DartList<BuildState>.Of(new BuildState[] { host }), new DartMap<string, object>
            {
                { "k", "deposito" },
                { "d", new DartMap<string, DartMap<string, long>>
                {
                    { $"{c}", new DartMap<string, long> { { Items.Madera, 50L * 40L } } },
                } },
            }), Comprobar.IsEmpty);
            Comprobar.Expect(host.Chests[c].IsEmpty, Comprobar.IsTrue);
        });
        Comprobar.Test("apilar: encima de otro cofre va sobre su tapa", () =>
        {
            var host = StorageCoopTestLib._world();
            var def = Pieces.Of(Pieces.Cofre);
            long a = StorageCoopTestLib._place(host, DartList<BuildState>.Of(new BuildState[] { host }), Pieces.Cofre, 0.5, 0.5).Value;
            long? b = StorageCoopTestLib._place(host, DartList<BuildState>.Of(new BuildState[] { host }), Pieces.Cofre, 0.52, 0.49);
            Comprobar.Expect(b, Comprobar.IsNotNull, reason: "no choca con el de abajo");
            var pb = host.Pieces.GetN(b);
            var pa = host.Pieces[a];
            Comprobar.Expect(pb.X, pa.X);
            Comprobar.Expect(pb.Z, pa.Z);
            Comprobar.Expect(pb.H, Comprobar.CloseTo(pa.H + def.Height, 1e-9));
            Comprobar.Expect(host.ChestHasAbove(a), Comprobar.IsTrue);
            // No se desarma el de abajo.
            Comprobar.Expect(StorageCoopTestLib._send(host, DartList<BuildState>.Of(new BuildState[] { host }), new DartMap<string, object> { { "k", "desarmar" }, { "i", a } }), Comprobar.IsEmpty);
            Comprobar.Expect(StorageCoopTestLib._send(host, DartList<BuildState>.Of(new BuildState[] { host }), new DartMap<string, object> { { "k", "desarmar" }, { "i", b } }), Comprobar.HasLength(1L));
        });
    }
}
