// Traducido de test/features/resources/resources_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Resources;


public partial class ResourcesTestSphere : LogGround
{

    public double SurfaceRadius(Vector3 unitDirection)
    {
        return ResourcesTestLib._r;
    }

    public Vector3 ObstaclePush(Vector3 position, double radius)
    {
        return null;
    }
}
public static partial class ResourcesTestLib
{
    public const double _r = 100.0;

    public static ResourceNode _tree(double radius = 0.1, long id = 77)
    {
        return new ResourceNode(id: id, kind: NodeKind.Tree, @base: Vector3.Create(0.0, ResourcesTestLib._r, 0.0), up: Vector3.Create(0.0, 1.0, 0.0), height: 3.0, trunkRadius: radius);
    }

    /// <summary>Juega un pedido como lo haría el anfitrión: decide y aplica.</summary>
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

    public static DartMap<string, object> _hit(ResourceNode n, double angle)
    {
        return new DartMap<string, object>
        {
            { "k", "golpe" },
            { "n", n.Id },
            { "a", angle },
            { "d", 1.0 },
            { "node", WorldAuthorityLib.NodeJson(n) },
        };
    }

    public static void MainOf()
    {
        Comprobar.Group("Tala (recursos.md §5)", () =>
        {
            Comprobar.Test("golpes por grosor: 4 a 8 (§5.10)", () =>
            {
                Comprobar.Expect(ChopTuning.HitsToFell(0.05), 4L);
                Comprobar.Expect(ChopTuning.HitsToFell(0.1), 5L);
                Comprobar.Expect(ChopTuning.HitsToFell(0.15), 6L);
                Comprobar.Expect(ChopTuning.HitsToFell(0.22), 8L);
                Comprobar.Expect(ChopTuning.HitsToFell(0.3), 8L);
            });
            Comprobar.Test("cae hacia el lado cortado y deja tocón y sueltos", () =>
            {
                var w = new WorldChanges();
                var a = new WorldAuthority(w);
                var tree = ResourcesTestLib._tree();
                long need = ChopTuning.HitsToFell(0.1);
                for (long i = 0; i < need - 1; i++)
                {
                    ResourcesTestLib._play(a, ResourcesTestLib._hit(tree, 0.0), (double)i);
                }
                Comprobar.Expect(w.Felled, Comprobar.IsEmpty);
                ResourcesTestLib._play(a, ResourcesTestLib._hit(tree, 0.0), 10.0);
                Comprobar.Expect(w.Felled.ContainsKey(tree.Id), Comprobar.IsTrue);
                Comprobar.Expect(w.PresenceOf(tree.Id, 11.0).Show, NodeShow.Stump);
                var log = ((LogRecord)(object)w.Logs.Values.Single);
                var notch = WorldAuthorityLib.DirAt(tree.Up, 0.0);
                Comprobar.Expect(log.Fall.Dot(notch), Comprobar.GreaterThan(0.9));
                Comprobar.Expect(w.Drops.Values.Map((System.Func<DropRecord, string>)((DropRecord d) => d.Item)), Comprobar.ContainsAll(DartList<object>.Of(new object[] { Items.Hoja, Items.Palo })));
            });
            // §5.11.4: picado bajo el pie, el árbol cae como talado (tronco y
            // sueltos de la copa) y su tocón, que colgaría sobre el hoyo, se rompe
            // con lo suyo.
            Comprobar.Test("socavado: cae hacia donde se pide, suelta todo y no deja tocón", () =>
            {
                var w = new WorldChanges();
                var a = new WorldAuthority(w);
                var tree = ResourcesTestLib._tree();
                var away = Vector3.Create(0.0, 0.0, 1.0);
                ResourcesTestLib._play(a, new DartMap<string, object>
                {
                    { "k", "socavado" },
                    { "n", tree.Id },
                    { "node", WorldAuthorityLib.NodeJson(tree) },
                    { "fd", WorldChangesLib.VecJson(away) },
                }, 5.0);
                Comprobar.Expect(w.Felled[tree.Id].StumpBroken, Comprobar.IsTrue);
                Comprobar.Expect(((LogRecord)(object)w.Logs.Values.Single).Fall.Dot(away), Comprobar.GreaterThan(0.99));
                Comprobar.Expect(w.Drops.Values.Map((System.Func<DropRecord, string>)((DropRecord d) => d.Item)), Comprobar.ContainsAll(DartList<object>.Of(new object[] { Items.Hoja, Items.Palo, Items.Madera })));
                // Otra vez (el invitado y el anfitrión lo piden a la vez): nada.
                long before = w.Drops.Length;
                ResourcesTestLib._play(a, new DartMap<string, object>
                {
                    { "k", "socavado" },
                    { "n", tree.Id },
                    { "node", WorldAuthorityLib.NodeJson(tree) },
                }, 6.0);
                Comprobar.Expect(w.Drops.Length, before);
                Comprobar.Expect(w.Logs.Length, 1L);
            });
            Comprobar.Test("la muesca se cierra si nadie golpea en 60 s", () =>
            {
                var w = new WorldChanges();
                var a = new WorldAuthority(w);
                var tree = ResourcesTestLib._tree();
                for (long i = 0; i < 4; i++)
                {
                    ResourcesTestLib._play(a, ResourcesTestLib._hit(tree, 0.0), (double)i);
                }
                Comprobar.Expect(w.Hits[tree.Id].Damage, 4L);
                ResourcesTestLib._play(a, ResourcesTestLib._hit(tree, 0.0), 100.0);
                Comprobar.Expect(w.Hits[tree.Id].Damage, 1L);
            });
            Comprobar.Test("rebrota a los 2 días y crece al 3.º; el tocón roto no vuelve", () =>
            {
                var w = new WorldChanges();
                var a = new WorldAuthority(w);
                var tree = ResourcesTestLib._tree(radius: 0.05);
                for (long i = 0; i < 5; i++)
                {
                    ResourcesTestLib._play(a, ResourcesTestLib._hit(tree, 1.0), 0.0);
                }
                const double day = 1440.0;
                Comprobar.Expect(w.PresenceOf(tree.Id, day).Show, NodeShow.Stump);
                var g = w.PresenceOf(tree.Id, 2.5 * day);
                Comprobar.Expect(g.Show, NodeShow.Growing);
                Comprobar.Expect(g.Growth, Comprobar.CloseTo(0.525, 0.01));
                Comprobar.Expect(w.PresenceOf(tree.Id, 3L * day + 1L).Show, NodeShow.Present);
                var w2 = new WorldChanges();
                var a2 = new WorldAuthority(w2);
                for (long i = 0; i < 5; i++)
                {
                    ResourcesTestLib._play(a2, ResourcesTestLib._hit(tree, 1.0), 0.0);
                }
                long drops = w2.Drops.Length;
                for (long i = 0; i < ChopTuning.StumpHits; i++)
                {
                    ResourcesTestLib._play(a2, ResourcesTestLib._hit(tree, 1.0), 1.0);
                }
                Comprobar.Expect(w2.Felled[tree.Id].StumpBroken, Comprobar.IsTrue);
                Comprobar.Expect(w2.Drops.Length, Comprobar.GreaterThan(drops));
                Comprobar.Expect(w2.PresenceOf(tree.Id, 10L * day).Show, NodeShow.Gone);
            });
            Comprobar.Test("los cortos salen donde está el tronco caído, no en el tocón", () =>
            {
                var w = new WorldChanges();
                var a = new WorldAuthority(w);
                var tree = ResourcesTestLib._tree(radius: 0.05);
                for (long i = 0; i < 5; i++)
                {
                    ResourcesTestLib._play(a, ResourcesTestLib._hit(tree, 0.0), 0.0);
                }
                var log = ((LogRecord)(object)w.Logs.Values.Single);
                // El registro sigue con la pose de pie (no llegó «tronco»); quien
                // lo parte lo ve acostado en otro lado.
                var lying = log.Center + Vector3.Create(3.0, 0.0, 1.0);
                Vector3 side = (log.Axis.Cross(Vector3.Create(1.0, 0.0, 0.0)).Length2 > 0.01) ? log.Axis.Cross(Vector3.Create(1.0, 0.0, 0.0)).Normalized() : Vector3.Create(0.0, 0.0, 1.0);
                for (long i = 0; i < ChopTuning.SplitHits; i++)
                {
                    ResourcesTestLib._play(a, new DartMap<string, object>
                    {
                        { "k", "golpeTronco" },
                        { "l", log.Id },
                        { "a", 0L },
                        { "d", 1.0 },
                        { "c", WorldChangesLib.VecJson(lying) },
                        { "x", WorldChangesLib.VecJson(side) },
                    }, 1.0);
                }
                var shorts = w.Logs.Values.ToList();
                Comprobar.Expect(shorts.Length, Comprobar.GreaterThanOrEqualTo(2L));
                foreach (var s in shorts)
                {
                    // Acostados como el tronco caído y repartidos a lo largo de él.
                    Comprobar.Expect(System.Math.Abs(s.Axis.Normalized().Dot(side)), Comprobar.CloseTo(1L, 1e-6));
                    Comprobar.Expect((s.Center - lying).Cross(side).Length, Comprobar.LessThan(1e-6));
                    Comprobar.Expect(s.Center.DistanceTo(lying), Comprobar.LessThanOrEqualTo(log.Length / 2L));
                }
                Comprobar.Expect(((LogRecord)(object)shorts.First).Center.DistanceTo(((LogRecord)(object)shorts.Last).Center), Comprobar.GreaterThan(0.1));
            });
            Comprobar.Test("el tronco se parte en cortos y los cortos en madera", () =>
            {
                var w = new WorldChanges();
                var a = new WorldAuthority(w);
                var tree = ResourcesTestLib._tree(radius: 0.05);
                for (long i = 0; i < 5; i++)
                {
                    ResourcesTestLib._play(a, ResourcesTestLib._hit(tree, 0.0), 0.0);
                }
                var log = ((LogRecord)(object)w.Logs.Values.Single);
                for (long i = 0; i < ChopTuning.SplitHits; i++)
                {
                    ResourcesTestLib._play(a, new DartMap<string, object> { { "k", "golpeTronco" }, { "l", log.Id }, { "a", 0L }, { "d", 1.0 } }, 1.0);
                }
                var shorts = w.Logs.Values.ToList();
                Comprobar.Expect(shorts.Length, Comprobar.GreaterThanOrEqualTo(2L));
                Comprobar.Expect(shorts.Every((LogRecord l) => l.Short), Comprobar.IsTrue);
                long woodBefore = w.Drops.Values.Where((DropRecord d) => d.Item == Items.Madera).Fold(0L, (long s, DropRecord d) => s + d.Count);
                for (long i = 0; i < ChopTuning.LogHits; i++)
                {
                    ResourcesTestLib._play(a, new DartMap<string, object>
                    {
                        { "k", "golpeTronco" },
                        { "l", ((LogRecord)(object)shorts.First).Id },
                        { "a", 0L },
                        { "d", 1.0 },
                    }, 2.0);
                }
                long wood = w.Drops.Values.Where((DropRecord d) => d.Item == Items.Madera).Fold(0L, (long s, DropRecord d) => s + d.Count);
                Comprobar.Expect(wood - woodBefore, Comprobar.InInclusiveRange(4L, 6L));
            });
            Comprobar.Test("el primero que toma gana; vuelve al día", () =>
            {
                var w = new WorldChanges();
                var a = new WorldAuthority(w);
                var pebble = new ResourceNode(id: 5L, kind: NodeKind.Branch, @base: new Vector3(default(Vector3.CtorZero)), up: Vector3.Create(0.0, 1.0, 0.0));
                var req = new DartMap<string, object> { { "k", "tomar" }, { "n", 5L }, { "node", WorldAuthorityLib.NodeJson(pebble) } };
                Comprobar.Expect(ResourcesTestLib._play(a, req, 0.0, me: "ana"), new DartMap<string, long> { { Items.Palo, 1L } });
                Comprobar.Expect(ResourcesTestLib._play(a, req, 0.0, me: "yo"), Comprobar.IsEmpty);
                Comprobar.Expect(w.PresenceOf(5L, 10.0).Show, NodeShow.Gone);
                Comprobar.Expect(w.PresenceOf(5L, ChopTuning.Day + 1L).Show, NodeShow.Present);
            });
            Comprobar.Test("recoger un suelto: solo uno lo recibe", () =>
            {
                var w = new WorldChanges();
                var a = new WorldAuthority(w);
                ResourcesTestLib._play(a, new DartMap<string, object>
                {
                    { "k", "soltar" },
                    { "o", Items.Piedra },
                    { "c", 3L },
                    { "p", DartList<long>.Of(new long[] { 0L, 0L, 0L }) },
                }, 0.0);
                long id = D.L(w.Drops.Keys.Single);
                Comprobar.Expect(ResourcesTestLib._play(a, new DartMap<string, object> { { "k", "recoger" }, { "i", id } }, 0.0, me: "yo"), new DartMap<string, long> { { Items.Piedra, 3L } });
                Comprobar.Expect(ResourcesTestLib._play(a, new DartMap<string, object> { { "k", "recoger" }, { "i", id } }, 0.0, me: "ana"), Comprobar.IsEmpty);
            });
            Comprobar.Test("colocar respeta la distancia y desarmar devuelve la pieza", () =>
            {
                var w = new WorldChanges();
                var a = new WorldAuthority(w);
                DartMap<string, object> place(double x)
                {
                    return new DartMap<string, object>
                    {
                        { "k", "colocar" },
                        { "o", Items.Fogata },
                        { "p", DartList<double>.Of(new double[] { x, ResourcesTestLib._r, 0L }) },
                        { "u", DartList<long>.Of(new long[] { 0L, 1L, 0L }) },
                        { "g", 0.0 },
                    };
                }
                ResourcesTestLib._play(a, place(0.0), 0.0);
                ResourcesTestLib._play(a, place(0.3), 0.0);
                Comprobar.Expect(w.Placed.Length, 1L);
                ResourcesTestLib._play(a, place(3.0), 0.0);
                Comprobar.Expect(w.Placed.Length, 2L);
                long id = D.L(w.Placed.Keys.First);
                Comprobar.Expect(ResourcesTestLib._play(a, new DartMap<string, object> { { "k", "desarmar" }, { "i", id } }, 0.0), new DartMap<string, long> { { Items.Fogata, 1L } });
            });
            Comprobar.Test("guardar y cargar da el mismo estado; un invitado llega igual", () =>
            {
                var w = new WorldChanges();
                var a = new WorldAuthority(w);
                var guest = new WorldChanges();
                var tree = ResourcesTestLib._tree(radius: 0.05);
                for (long i = 0; i < 5; i++)
                {
                    foreach (var c in a.Handle(D.Build(new DartMap<string, object>(), l2_ =>
                    {
                        l2_.AddAll(ResourcesTestLib._hit(tree, 0.0));
                        l2_["j"] = "yo";
                    }), 3.0))
                    {
                        w.Apply(c, me: "yo");
                        guest.Apply(c, me: "ana");
                    }
                }
                var back = new WorldChanges();
                back.LoadJson(w.ToJson(4.0));
                foreach (var x in DartList<WorldChanges>.Of(new WorldChanges[] { w, guest, back }))
                {
                    Comprobar.Expect(x.PresenceOf(tree.Id, 5.0).Show, NodeShow.Stump);
                    Comprobar.Expect(x.Logs.Length, 1L);
                    Comprobar.Expect(x.Drops.Length, w.Drops.Length);
                }
                Comprobar.Expect(back.NextId, w.NextId);
            });
            Comprobar.Test("tope de 200 sueltos: los viejos se juntan, no se pierden", () =>
            {
                var w = new WorldChanges();
                for (long i = 1; i <= 205; i++)
                {
                    w.Apply(new DartMap<string, object>
                    {
                        { "k", "suelto" },
                        { "i", i },
                        { "o", Items.Piedra },
                        { "c", 1L },
                        { "p", DartList<double>.Of(new double[] { i * 0.1, 0L, 0L }) },
                    });
                }
                Comprobar.Expect(w.Drops.Length, 200L);
                Comprobar.Expect(w.Drops.Values.Fold(0L, (long s, DropRecord d) => s + d.Count), 205L);
            });
        });
        Comprobar.Group("Física del tronco (§5.4)", () =>
        {
            FallingLog fresh()
            {
                return new FallingLog(default(FallingLog.CtorStanding), pivot: Vector3.Create(0.0, ResourcesTestLib._r + 0.12, 0.0), up: Vector3.Create(0.0, 1.0, 0.0), fall: Vector3.Create(1.0, 0.0, 0.0), length: 2.8, radius: 0.1);
            }
            Comprobar.Test("cae hacia el lado pedido, toca el suelo y se duerme", () =>
            {
                var log = fresh();
                var g = new ResourcesTestSphere();
                double t = 0.0;
                while ((!log.Asleep) && t < 30L)
                {
                    log.Step((double)1L / 120L, g);
                    t += (double)1L / 120L;
                }
                Comprobar.Expect(log.Asleep, Comprobar.IsTrue);
                Comprobar.Expect(log.Center.X, Comprobar.GreaterThan(0.8));
                Comprobar.Expect(System.Math.Abs(log.Axis.Y), Comprobar.LessThan(0.3));
                Comprobar.Expect(log.Center.Length - ResourcesTestLib._r, Comprobar.CloseTo(0.1, 0.1));
            });
            Comprobar.Test("a paso fijo da lo mismo sin importar los FPS", () =>
            {
                // Lo que cambia con los FPS es cuántos pasos se dan por cuadro, no
                // el tamaño del paso: el resultado es idéntico.
                FallingLog run(long perFrame)
                {
                    var log = fresh();
                    var g = new ResourcesTestSphere();
                    for (long frame = 0; frame < (D.DivInt(3600, perFrame)); frame++)
                    {
                        for (long i = 0; i < perFrame; i++)
                        {
                            log.Step((double)1L / 120L, g);
                        }
                    }
                    return log;
                }
                var a = run(1L);
                var b = run(4L);
                Comprobar.Expect(a.Center.DistanceTo(b.Center), Comprobar.LessThan(1e-9));
                Comprobar.Expect(System.Math.Max(a.Center.X, b.Center.X), Comprobar.GreaterThan(0.5));
            });
            Comprobar.Test("no se duerme de punta: termina de caer (§5.10)", () =>
            {
                // Apoyado sobre una punta, casi de pie y quieto.
                var axis = Vector3.Create(0.05, 1.0, 0.0);
                axis.Normalize();
                var log = new FallingLog(default(FallingLog.CtorLying), center: Vector3.Create(0.0, ResourcesTestLib._r + 0.1, 0.0) + (axis * 1.0), axis: axis, length: 2.0, radius: 0.1);
                Comprobar.Expect(FallingLog.TooSteep(log.Center, log.Axis), Comprobar.IsTrue);
                var g = new ResourcesTestSphere();
                double t = 0.0;
                while ((!log.Asleep) && t < 40L)
                {
                    log.Step((double)1L / 120L, g);
                    t += (double)1L / 120L;
                }
                Comprobar.Expect(log.Asleep, Comprobar.IsTrue);
                Comprobar.Expect(FallingLog.TooSteep(log.Center, log.Axis), Comprobar.IsFalse);
            });
            Comprobar.Test("un tronco guardado empinado se carga despierto (§5.10)", () =>
            {
                DartMap<string, object> saved(Vector3 axis)
                {
                    return new DartMap<string, object>
                    {
                        { "troncos", DartList<DartMap<string, object>>.Of(new DartMap<string, object>[]
                        {
                            new DartMap<string, object>
                            {
                                { "l", 7L },
                                { "n", 1L },
                                { "c", DartList<double>.Of(new double[] { 0.0, ResourcesTestLib._r + 1L, 0.0 }) },
                                { "x", DartList<double>.Of(new double[] { axis.X, axis.Y, axis.Z }) },
                                { "ll", 2.0 },
                                { "r", 0.1 },
                            },
                        }) },
                    };
                }
                var steep = new WorldChanges();
                steep.LoadJson(saved(Vector3.Create(0.0, 1.0, 0.0)));
                Comprobar.Expect(steep.Logs[7L].Settled, Comprobar.IsFalse);
                var flat = new WorldChanges();
                flat.LoadJson(saved(Vector3.Create(1.0, 0.0, 0.0)));
                Comprobar.Expect(flat.Logs[7L].Settled, Comprobar.IsTrue);
            });
        });
    }
}
