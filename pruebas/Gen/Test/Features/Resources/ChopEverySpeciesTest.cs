// Traducido de test/features/resources/chop_every_species_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Resources;

public static partial class ChopEverySpeciesTestLib
{

    /// <summary>Juega un pedido como el anfitrión: decide y aplica.</summary>
    public static void _play(WorldAuthority a, DartMap<string, object> req, double t)
    {
        foreach (var c in a.Handle(D.Build(new DartMap<string, object>(), l1_ =>
        {
            l1_.AddAll(req);
            l1_["j"] = "yo";
        }), t))
        {
            a.World.Apply(c, me: "yo");
        }
    }

    /// <summary>
    /// Talar y partir cada especie hasta el final (`recursos.md` §5.17.1,
    /// bug del dueño 2026-12-18: «Partir tronco» se quedaba en 0 de 4 y el
    /// pino en 2 de 4). Cada clic que el aviso ofrece suma un golpe: aquí,
    /// los golpes que manda el tajo, con y sin la altura de la hoja.
    /// </summary>
    public static void MainOf()
    {
        Comprobar.Test("el tronco golpeado se sacude y vuelve a su lugar", () =>
        {
            Comprobar.Expect(ChopTuning.Jolt(0.0), 0L);
            Comprobar.Expect(ChopTuning.Jolt(ChopTuning.JoltTime), 0L);
            double peak = 0.0;
            for (double t = 0.0; t < ChopTuning.JoltTime; t += 0.005)
            {
                double j = System.Math.Abs(ChopTuning.Jolt(t));
                Comprobar.Expect(j, Comprobar.LessThanOrEqualTo(0.35));
                if (j > peak)
                {
                    peak = j;
                }
            }
            // Se nota (más de un décimo del radio) sin salirse del tronco.
            Comprobar.Expect(peak, Comprobar.GreaterThan(0.1));
        });
        foreach (var kind in PlantKind.Values.Where((PlantKind k) => k.IsTree))
        {
            Comprobar.Test($"{kind.EnumName}: se tala, se parte y se hace leña hasta el final", () =>
            {
                long id = 1000;
                for (long seed = 1; seed <= 4; seed++)
                {
                    var p = PlantGeneratorLib.BuildPlant(kind, seed, 0L);
                    foreach (double sc in DartList<double>.Of(new double[] { 0.6, 1.0, 1.4 }))
                    {
                        foreach (bool withHeight in DartList<bool>.Of(new bool[] { false, true }))
                        {
                            var w = new WorldChanges();
                            var a = new WorldAuthority(w);
                            var n = new ResourceNode(id: id++, kind: NodeKind.Tree, species: (kind == PlantKind.Pine) ? 0L : kind.Index + 1, @base: Vector3.Create(0.0, 100.0, 0.0), up: Vector3.Create(0.0, 1.0, 0.0), height: p.Height * sc, trunkRadius: p.TrunkRadius * sc);
                            var why = $"{kind.EnumName} s{seed} ×{D.S(sc)} altura {D.S(withHeight)}";
                            long need = ChopTuning.HitsToFell(n.TrunkRadius);
                            double t = 0.0;
                            for (long i = 0; i < need; i++)
                            {
                                Comprobar.Expect(w.TreeStanding(n.Id, t), Comprobar.IsTrue, reason: $"{why}: golpe {i}");
                                ChopEverySpeciesTestLib._play(a, D.Build(new DartMap<string, object>(), l2_ =>
                                {
                                    l2_["k"] = "golpe";
                                    l2_["n"] = n.Id;
                                    l2_["node"] = WorldAuthorityLib.NodeJson(n);
                                    l2_["a"] = 0.3;
                                    l2_["d"] = 1.0;
                                    if (withHeight)
                                    {
                                        l2_["y"] = 0.2 + 0.04 * ((D.Mod(i, 3)) - 1);
                                    }
                                }), t += 0.6);
                                if (i < need - 1)
                                {
                                    Comprobar.Expect(w.Hits[n.Id].Damage, i + 1.0, reason: $"{why}: cada golpe suma");
                                }
                            }
                            Comprobar.Expect(w.TreeStanding(n.Id, t + 1L), Comprobar.IsFalse, reason: why);
                            var log = ((LogRecord)(object)w.Logs.Values.Single);
                            // Partir el tronco largo: cada golpe suma.
                            for (long i = 0; i < ChopTuning.SplitHits; i++)
                            {
                                Comprobar.Expect(w.Logs.ContainsKey(log.Id), Comprobar.IsTrue, reason: $"{why}: partir {i}");
                                ChopEverySpeciesTestLib._play(a, new DartMap<string, object> { { "k", "golpeTronco" }, { "l", log.Id }, { "a", 0L }, { "d", 1.0 } }, t += 0.6);
                                if (i < ChopTuning.SplitHits - 1)
                                {
                                    Comprobar.Expect(w.Logs[log.Id].Hits.Damage, i + 1.0, reason: why);
                                }
                            }
                            var shorts = w.Logs.Values.ToList();
                            Comprobar.Expect(shorts, Comprobar.IsNotEmpty, reason: why);
                            Comprobar.Expect(shorts.Every((LogRecord l) => l.Short), Comprobar.IsTrue, reason: why);
                            // Cada corto, a leña.
                            foreach (var s in shorts)
                            {
                                for (long i = 0; i < ChopTuning.LogHits; i++)
                                {
                                    ChopEverySpeciesTestLib._play(a, new DartMap<string, object> { { "k", "golpeTronco" }, { "l", s.Id }, { "a", 0L }, { "d", 1.0 } }, t += 0.6);
                                }
                            }
                            Comprobar.Expect(w.Logs, Comprobar.IsEmpty, reason: $"{why}: no queda tronco");
                            long wood = w.Drops.Values.Where((DropRecord d) => d.Item == Items.Madera).Fold(0L, (long s, DropRecord d) => s + d.Count);
                            Comprobar.Expect(wood, Comprobar.GreaterThanOrEqualTo(4 * shorts.Length), reason: why);
                        }
                    }
                }
            });
        }
    }
}
