// Traducido de test/features/resources/planted_trees_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Resources;

public static partial class PlantedTreesTestLib
{
    public const double _r = 100.0;

    /// <summary>Juega un pedido como el anfitrión: decide y aplica.</summary>
    public static DartMap<string, long> _play(WorldAuthority a, DartMap<string, object> req, double t, string me = "yo")
    {
        var gained = new DartMap<string, long>();
        foreach (var c in a.Handle(D.Build(new DartMap<string, object>(), l1_ =>
        {
            l1_.AddAll(req);
            l1_["j"] = me;
        }), t))
        {
            a.World.Apply(c, me: me).ForEach((string k, long v) => { gained[k] = (gained.Get(k) ?? 0) + v; });
        }
        return gained;
    }

    public static DartMap<string, object> _plantReq(string item, Vector3 p)
    {
        return new DartMap<string, object>
        {
            { "k", "plantar" },
            { "o", item },
            { "p", WorldChangesLib.VecJson(p) },
            { "u", WorldChangesLib.VecJson(Vector3.Create(0.0, 1.0, 0.0)) },
            { "g", 0.3 },
        };
    }

    /// <summary>`recursos.md` §5.16.</summary>
    public static void MainOf()
    {
        Comprobar.Group("Semillas", () =>
        {
            Comprobar.Test("una por especie de árbol, en el catálogo", () =>
            {
                Comprobar.Expect(TreeSeeds.Items, Comprobar.HasLength(5L));
                foreach (var id in TreeSeeds.Items)
                {
                    Comprobar.Expect(Items.Of(id).Id, id);
                    Comprobar.Expect(DartString.StartsWith(id, "semilla_"), Comprobar.IsFalse);
                }
                Comprobar.Expect(TreeSeeds.ItemOf(1L), TreeSeeds.Bellota);
                // Del nodo de recurso: el pino es la especie 0.
                Comprobar.Expect(TreeSeeds.ItemOf(TreeSeeds.KindOfNode(0L)), TreeSeeds.Pina);
                Comprobar.Expect(TreeSeeds.KindOfNode(TreeSeeds.NodeSpeciesOf(3L)), 3L);
            });
            Comprobar.Test("al talar, a veces suelta semillas de su especie", () =>
            {
                long withSeeds = 0;
                long total = 0;
                for (long id = 1; id <= 60; id++)
                {
                    var w = new WorldChanges();
                    var a = new WorldAuthority(w);
                    var tree = new ResourceNode(id: id * 1000, kind: NodeKind.Tree, species: 2L, @base: Vector3.Create(0.0, PlantedTreesTestLib._r, 0.0), up: Vector3.Create(0.0, 1.0, 0.0), height: 3.0, trunkRadius: 0.1);
                    for (long i = 0; i < 12 && (!w.Felled.ContainsKey(tree.Id)); i++)
                    {
                        PlantedTreesTestLib._play(a, new DartMap<string, object>
                        {
                            { "k", "golpe" },
                            { "n", tree.Id },
                            { "a", 0.0 },
                            { "d", 1.0 },
                            { "node", WorldAuthorityLib.NodeJson(tree) },
                        }, 10.0 + i);
                    }
                    Comprobar.Expect(w.Felled.ContainsKey(tree.Id), Comprobar.IsTrue);
                    total++;
                    long seeds = w.Drops.Values.Where((DropRecord d) => d.Item == TreeSeeds.Bellota).Fold(0L, (long s, DropRecord d) => s + d.Count);
                    Comprobar.Expect(seeds, Comprobar.LessThanOrEqualTo(2L));
                    if (seeds > 0)
                    {
                        withSeeds++;
                    }
                }
                // «A veces»: ni nunca ni siempre (la mitad, más o menos).
                Comprobar.Expect(withSeeds, Comprobar.GreaterThan(total * 0.25));
                Comprobar.Expect(withSeeds, Comprobar.LessThan(total * 0.75));
            });
            Comprobar.Test("una rama bajo la copa a veces trae la semilla del árbol", () =>
            {
                long seeds = 0;
                for (long id = 1; id <= 200; id++)
                {
                    var w = new WorldChanges();
                    var a = new WorldAuthority(w);
                    var branch = new ResourceNode(id: id, kind: NodeKind.Branch, @base: Vector3.Create(0.0, PlantedTreesTestLib._r, 0.0), up: Vector3.Create(0.0, 1.0, 0.0));
                    var got = PlantedTreesTestLib._play(a, new DartMap<string, object>
                    {
                        { "k", "tomar" },
                        { "n", id },
                        { "node", WorldAuthorityLib.NodeJson(branch) },
                        { "bajo", 0L },
                    }, 5.0);
                    Comprobar.Expect(got.Get(Items.Palo), 1L);
                    seeds += got.Get(TreeSeeds.Pina) ?? 0;
                }
                Comprobar.Expect(seeds, Comprobar.GreaterThan(20L));
                Comprobar.Expect(seeds, Comprobar.LessThan(70L));
            });
        });
        Comprobar.Group("Plantar y crecer", () =>
        {
            Comprobar.Test("plantar gasta la semilla y deja un brote", () =>
            {
                var w = new WorldChanges();
                var a = new WorldAuthority(w);
                var c = a.Handle(D.Build(new DartMap<string, object>(), l2_ =>
                {
                    l2_.AddAll(PlantedTreesTestLib._plantReq(TreeSeeds.Bellota, Vector3.Create(0.0, PlantedTreesTestLib._r, 0.0)));
                    l2_["j"] = "yo";
                }), 100.0);
                Comprobar.Expect(((DartMap<string, object>)(object)c.Single)["k"], "plantado");
                w.Apply(((DartMap<string, object>)(object)c.Single), me: "yo");
                var t = ((PlantedTree)(object)w.Planted.Values.Single);
                Comprobar.Expect(PlantedIds.IsPlanted(t.Id), Comprobar.IsTrue);
                Comprobar.Expect(t.Kind, 1L);
                Comprobar.Expect(t.Stage(100.0), TreeStage.Sprout);
                // No otra encima, ni con algo que no es semilla.
                Comprobar.Expect(a.Handle(PlantedTreesTestLib._plantReq(TreeSeeds.Bellota, Vector3.Create(0.5, PlantedTreesTestLib._r, 0.0)), 101.0), Comprobar.IsEmpty);
                Comprobar.Expect(a.Handle(PlantedTreesTestLib._plantReq(Items.Madera, Vector3.Create(5.0, PlantedTreesTestLib._r, 0.0)), 101.0), Comprobar.IsEmpty);
            });
            Comprobar.Test("etapas: brote → arbolito → árbol; seco tarda 1/0,4 más", () =>
            {
                var t = new PlantedTree(id: PlantedIds.Of(1L), kind: 0L, position: Vector3.Create(0.0, PlantedTreesTestLib._r, 0.0), up: Vector3.Create(0.0, 1.0, 0.0), yaw: 0.0, plantedAt: 0.0);
                const double full = 3000.0;
                // 3000 s
                Comprobar.Expect(t.Stage(0.0), TreeStage.Sprout);
                Comprobar.Expect(t.Stage(full * 0.2), TreeStage.Sprout);
                Comprobar.Expect(t.Stage(full * 0.3), TreeStage.Sapling);
                Comprobar.Expect(t.Stage(full * 0.99), TreeStage.Sapling);
                Comprobar.Expect(t.Stage(full), TreeStage.Adult);
            });
            Comprobar.Test("regado crece más rápido", () =>
            {
                var dry = new PlantedTree(id: PlantedIds.Of(1L), kind: 0L, position: new Vector3(default(Vector3.CtorZero)), up: Vector3.Create(0.0, 1.0, 0.0), yaw: 0.0, plantedAt: 0.0);
                var wet = new PlantedTree(id: PlantedIds.Of(2L), kind: 0L, position: new Vector3(default(Vector3.CtorZero)), up: Vector3.Create(0.0, 1.0, 0.0), yaw: 0.0, plantedAt: 0.0);
                // Regado cada 4 min: siempre mojado.
                for (double s = 0.0; s < 1200L; s += PlantTuning.WetSec)
                {
                    wet.Water(s);
                }
                Comprobar.Expect(wet.IsAdult(1200.0), Comprobar.IsTrue);
                Comprobar.Expect(dry.IsAdult(1200.0), Comprobar.IsFalse);
                Comprobar.Expect(dry.Growth(1200.0), Comprobar.CloseTo(0.4, 1e-9));
            });
            Comprobar.Test("crece aunque nadie mire: sale de la hora, no de pasos", () =>
            {
                var w = new WorldChanges();
                var a = new WorldAuthority(w);
                foreach (var c in a.Handle(D.Build(new DartMap<string, object>(), l3_ =>
                {
                    l3_.AddAll(PlantedTreesTestLib._plantReq(TreeSeeds.Pina, Vector3.Create(0.0, PlantedTreesTestLib._r, 0.0)));
                    l3_["j"] = "yo";
                }), 0.0))
                {
                    w.Apply(c, me: "yo");
                }
                // Guardado y vuelto a abrir mucho después: ya es árbol.
                var saved = w.ToJson(10.0);
                var again = new WorldChanges();
                again.LoadJson(saved.Cast<string, object>());
                var t = ((PlantedTree)(object)again.Planted.Values.Single);
                Comprobar.Expect(t.IsAdult(4000.0), Comprobar.IsTrue);
                Comprobar.Expect(t.Kind, 2L);
                Comprobar.Expect(t.Position.Y, Comprobar.CloseTo(PlantedTreesTestLib._r, 1e-6));
            });
            Comprobar.Test("sin cortes: el tamaño cambia de a poco entre etapas", () =>
            {
                // Segundo a segundo creciendo regado (lo más rápido): nunca salta
                // más de un 3 % del tamaño.
                (double Sprout, double Tree) prev = PlantedTree.LookAt(0.0);
                const double steps = 1200.0;
                for (long i = 1; i <= steps; i++)
                {
                    double g = i / steps;
                    (double Sprout, double Tree) l = PlantedTree.LookAt(g);
                    Comprobar.Expect(System.Math.Abs((l.Sprout - prev.Sprout)), Comprobar.LessThan(0.03), reason: $"{D.S(g)}");
                    Comprobar.Expect(System.Math.Abs((l.Tree - prev.Tree)), Comprobar.LessThan(0.03), reason: $"{D.S(g)}");
                    prev = l;
                }
                Comprobar.Expect(PlantedTree.LookAt(0.1).Sprout, 1L);
                Comprobar.Expect(PlantedTree.LookAt(0.1).Tree, 0L);
                Comprobar.Expect(PlantedTree.LookAt(0.5).Sprout, 0L);
                Comprobar.Expect(PlantedTree.LookAt(0.5).Tree, Comprobar.InInclusiveRange(0.25, 0.55));
                Comprobar.Expect(PlantedTree.LookAt(1.0).Tree, Comprobar.CloseTo(1L, 1e-9));
            });
            Comprobar.Test("regar con la autoridad; el adulto no se riega", () =>
            {
                var w = new WorldChanges();
                var a = new WorldAuthority(w);
                foreach (var c in a.Handle(D.Build(new DartMap<string, object>(), l4_ =>
                {
                    l4_.AddAll(PlantedTreesTestLib._plantReq(TreeSeeds.Bellota, Vector3.Create(0.0, PlantedTreesTestLib._r, 0.0)));
                    l4_["j"] = "yo";
                }), 0.0))
                {
                    w.Apply(c, me: "yo");
                }
                var t = ((PlantedTree)(object)w.Planted.Values.Single);
                foreach (var c in a.Handle(new DartMap<string, object> { { "k", "regarArbol" }, { "i", t.Id } }, 10.0))
                {
                    w.Apply(c);
                }
                Comprobar.Expect(t.WetAt(11.0), Comprobar.IsTrue);
                Comprobar.Expect(a.Handle(new DartMap<string, object> { { "k", "regarArbol" }, { "i", t.Id } }, 5000.0), Comprobar.IsEmpty);
            });
        });
        Comprobar.Group("El adulto se tala", () =>
        {
            Comprobar.Test("de pie solo de adulto; talado suelta madera y rebrota", () =>
            {
                var w = new WorldChanges();
                var a = new WorldAuthority(w);
                foreach (var c in a.Handle(D.Build(new DartMap<string, object>(), l5_ =>
                {
                    l5_.AddAll(PlantedTreesTestLib._plantReq(TreeSeeds.Bellota, Vector3.Create(0.0, PlantedTreesTestLib._r, 0.0)));
                    l5_["j"] = "yo";
                }), 0.0))
                {
                    w.Apply(c, me: "yo");
                }
                var t = ((PlantedTree)(object)w.Planted.Values.Single);
                var node = new ResourceNode(id: t.Id, kind: NodeKind.Tree, species: TreeSeeds.NodeSpeciesOf(t.Kind), @base: t.Position, up: t.Up, height: 6.0, trunkRadius: 0.12);
                DartMap<string, object> hit()
                {
                    return new DartMap<string, object>
                    {
                        { "k", "golpe" },
                        { "n", t.Id },
                        { "a", 0.0 },
                        { "d", 1.0 },
                        { "node", WorldAuthorityLib.NodeJson(node) },
                    };
                }
                // Arbolito: no se tala.
                Comprobar.Expect(w.TreeStanding(t.Id, 100.0), Comprobar.IsFalse);
                Comprobar.Expect(a.Handle(hit(), 100.0), Comprobar.IsEmpty);
                // Adulto: sí, igual que uno del mundo.
                const double adult = 3100.0;
                Comprobar.Expect(w.TreeStanding(t.Id, adult), Comprobar.IsTrue);
                for (long i = 0; i < 20 && (!w.Felled.ContainsKey(t.Id)); i++)
                {
                    PlantedTreesTestLib._play(a, hit(), adult + i);
                }
                Comprobar.Expect(w.Felled.ContainsKey(t.Id), Comprobar.IsTrue);
                Comprobar.Expect(w.Logs, Comprobar.IsNotEmpty);
                Comprobar.Expect(w.PresenceOf(t.Id, adult + 30L).Show, NodeShow.Stump);
                // Vuelve a crecer del tocón como los del mundo (§5.6).
                double fellAt = w.Felled[t.Id].Time;
                Comprobar.Expect(w.PresenceOf(t.Id, fellAt + ChopTuning.GrownAt + 1L).Show, NodeShow.Present);
                // Sigue plantado (vuelve a dar semillas al talarlo otra vez).
                Comprobar.Expect(w.Planted.ContainsKey(t.Id), Comprobar.IsTrue);
            });
        });
    }
}
