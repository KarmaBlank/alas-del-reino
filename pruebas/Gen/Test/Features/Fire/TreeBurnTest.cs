// Traducido de test/features/fire/tree_burn_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Fire;

public static partial class TreeBurnTestLib
{

    /// <summary>
    /// `fuego.md` §7.1: el fuego quema los árboles; quedan chamuscados,
    /// sueltan carbón y rebrotan.
    /// </summary>
    public static void MainOf()
    {
        var tree = new ResourceNode(id: 4242L, kind: NodeKind.Tree, @base: Vector3.Create(0.0, 100.0, 0.0), up: Vector3.Create(0.0, 1.0, 0.0), species: 1L, height: 3.0, trunkRadius: 0.2);
        DartMap<string, object> burn(ResourceNode n)
        {
            return new DartMap<string, object>
            {
                { "k", "quemar" },
                { "n", n.Id },
                { "node", WorldAuthorityLib.NodeJson(n) },
                { "j", "0" },
            };
        }
        Comprobar.Test("quemar un árbol de pie lo deja chamuscado y suelta carbón", () =>
        {
            var w = new WorldChanges();
            var a = new WorldAuthority(w);
            var @out = a.Handle(burn(tree), 10.0);
            Comprobar.Expect(@out, Comprobar.HasLength(1L));
            foreach (var c in @out)
            {
                w.Apply(c);
            }
            var f = w.Felled[tree.Id];
            Comprobar.Expect(f.Burned, Comprobar.IsTrue);
            Comprobar.Expect(f.CutHeight, Comprobar.CloseTo(3L * Yields.BurntStump, 1e-9));
            Comprobar.Expect(w.PresenceOf(tree.Id, 11.0).Show, NodeShow.Stump);
            var coal = w.Drops.Values.Where((DropRecord d) => d.Item == Items.Carbon);
            Comprobar.Expect(coal, Comprobar.HasLength(1L));
            Comprobar.Expect(((DropRecord)(object)coal.Single).Count, Comprobar.InInclusiveRange(2L, 4L));
            // Ya quemado no se vuelve a quemar.
            Comprobar.Expect(a.Handle(burn(tree), 12.0), Comprobar.IsEmpty);
        });
        Comprobar.Test("rebrota como uno talado", () =>
        {
            var w = new WorldChanges();
            foreach (var c in new WorldAuthority(w).Handle(burn(tree), 0.0))
            {
                w.Apply(c);
            }
            Comprobar.Expect(w.PresenceOf(tree.Id, ChopTuning.SproutAt + 1L).Show, NodeShow.Growing);
            Comprobar.Expect(w.PresenceOf(tree.Id, ChopTuning.GrownAt + 1L).Show, NodeShow.Present);
        });
        Comprobar.Test("lo quemado se guarda y vuelve", () =>
        {
            var w = new WorldChanges();
            foreach (var c in new WorldAuthority(w).Handle(burn(tree), 5.0))
            {
                w.Apply(c);
            }
            var back = new WorldChanges();
            back.LoadJson(w.ToJson(6.0));
            Comprobar.Expect(back.Felled[tree.Id].Burned, Comprobar.IsTrue);
            Comprobar.Expect(((DropRecord)(object)back.Drops.Values.Single).Item, Items.Carbon);
        });
        Comprobar.Test("una mata o una piedra no se queman así", () =>
        {
            var bush = new ResourceNode(id: 7L, kind: NodeKind.Bush, @base: Vector3.Create(0.0, 100.0, 0.0), up: Vector3.Create(0.0, 1.0, 0.0));
            Comprobar.Expect(new WorldAuthority(new WorldChanges()).Handle(burn(bush), 0.0), Comprobar.IsEmpty);
        });
        Comprobar.Test("el árbol se quema cuando su celda se apaga", () =>
        {
            var tracked = new DartMap<long, Vector3>();
            var lit = DartList<DartList<double>>.Of(new DartList<double>[]
            {
                DartList<double>.Of(new double[] { 0L, 11L, 1.0, 2.0, 3.0, FireFuel.Tree.Index, 14L, 0L }),
                DartList<double>.Of(new double[] { 0L, 12L, 4.0, 5.0, 6.0, FireFuel.Grass.Index, 3L, 0L }),
            });
            Comprobar.Expect(FireField.TreesBurnt(lit, tracked), Comprobar.IsEmpty);
            var @out = FireField.TreesBurnt(DartList<DartList<double>>.Of(new DartList<double>[]
            {
                DartList<double>.Of(new double[] { 1L, 12L, 30L }),
                DartList<double>.Of(new double[] { 1L, 11L, 60L }),
            }), tracked);
            Comprobar.Expect(((Vector3)(object)@out.Single), Vector3.Create(1.0, 2.0, 3.0));
            Comprobar.Expect(tracked, Comprobar.IsEmpty);
        });
    }
}
