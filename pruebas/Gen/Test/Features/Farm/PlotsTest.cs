// Traducido de test/features/farm/plots_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Farm;
using Pieces = global::Worldloom.Features.Building.Domain.Pieces;

public static partial class PlotsTestLib
{

    public static BuildState _build()
    {
        var b = new BuildState();
        b.Bases[1L] = new BuildBase(1L, Vector3.Create(0.0, 100.0, 0.0), Vector3.Create(0.0, 1.0, 0.0), "Prueba");
        return b;
    }

    public static void MainOf()
    {
        Comprobar.Group("rectángulo y celdas", () =>
        {
            Comprobar.Test("la azada marca un rectángulo hasta 6 × 6 desde la esquina", () =>
            {
                Comprobar.Expect(PlotRules.Rect((0L, 0L), (2L, 1L)).Length, 6L);
                Comprobar.Expect(PlotRules.Rect((2L, 1L), (0L, 0L)).Length, 6L);
                var big = PlotRules.Rect((0L, 0L), (20L, -20L));
                Comprobar.Expect(big.Length, 36L);
                Comprobar.Expect(big.Any(((long, long) c) => D.Eq(c, (5L, -5L))), Comprobar.IsTrue);
                Comprobar.Expect(big.Any(((long, long) c) => D.Eq(c, (6L, 0L))), Comprobar.IsFalse);
            });
            Comprobar.Test("la regadera moja 3 × 3", () =>
            {
                var s = PlotRules.WaterSquare((4L, 4L));
                Comprobar.Expect(s.Length, 9L);
                Comprobar.Expect(s, Comprobar.Contains((3L, 5L)));
            });
            Comprobar.Test("clave de celda de ida y vuelta", () =>
            {
                foreach ((long, long) c in DartList<(long, long)>.Of(new (long, long)[] { (0L, 0L), (-50L, 99L), (100L, -100L) }))
                {
                    Comprobar.Expect(PlotRules.Unkey(PlotRules.Key(c.Item1, c.Item2)), c);
                }
            });
            Comprobar.Test("no se ara bajo un suelo ni bajo una pieza libre ni afuera", () =>
            {
                var b = PlotsTestLib._build();
                Comprobar.Expect(PlotRules.Blocked(b, 1L, 0L, 0L), Comprobar.IsNull);
                b.Apply(new DartMap<string, object>
                {
                    { "k", "construida" },
                    { "i", 5L },
                    { "b", 1L },
                    { "o", Pieces.Suelo },
                    { "x", 0.2 },
                    { "z", 0.2 },
                    { "h", 0L },
                    { "g", 0L },
                    { "e", 6L },
                });
                Comprobar.Expect(PlotRules.Blocked(b, 1L, 0L, 0L), "Ahí hay un suelo");
                b.Apply(new DartMap<string, object>
                {
                    { "k", "construida" },
                    { "i", 7L },
                    { "b", 1L },
                    { "o", Pieces.Cofre },
                    { "x", 2.0 },
                    { "z", 2.0 },
                    { "h", 0L },
                    { "g", 0L },
                    { "e", 8L },
                });
                var (ci, cj) = PlotRules.CellOf(2.0, 2.0);
                Comprobar.Expect(PlotRules.Blocked(b, 1L, ci, cj), Comprobar.IsNotNull);
                // Sin zonas (`construccion_v3.md` §6): hasta donde llega la grilla.
                Comprobar.Expect(PlotRules.Blocked(b, 1L, 100L, 0L), Comprobar.Contains("Demasiado lejos"));
                Comprobar.Expect(PlotRules.Blocked(b, 9L, 0L, 0L), Comprobar.IsNotNull);
            });
        });
        Comprobar.Group("crecer", () =>
        {
            var nabo = Plants.Of("nabo_claro");
            // 150 s
            Comprobar.Test("seca crece a 0,35 y mojada a 1", () =>
            {
                var p = new PlotState();
                p.Sow(nabo.Id, 0.0);
                Comprobar.Expect(p.Growth(100.0), Comprobar.CloseTo((double)35L / 150L, 1e-9));
                var q = new PlotState();
                q.Sow(nabo.Id, 0.0);
                q.Water(0.0);
                // 240 s mojada
                Comprobar.Expect(q.Growth(100.0), Comprobar.CloseTo((double)100L / 150L, 1e-9));
                Comprobar.Expect(q.Ripe(150.0), Comprobar.IsTrue);
                Comprobar.Expect(p.Ripe(150.0), Comprobar.IsFalse);
                Comprobar.Expect(p.Ripe((150L / 0.35) + 1L), Comprobar.IsTrue);
            });
            Comprobar.Test("etapas de brote a madura", () =>
            {
                var p = new PlotState();
                p.Sow(nabo.Id, 0.0);
                p.Water(0.0);
                Comprobar.Expect(p.Stage(0.0), 0L);
                Comprobar.Expect(p.Stage(60.0), 1L);
                Comprobar.Expect(p.Stage(110.0), 2L);
                Comprobar.Expect(p.Stage(150.0), 3L);
                Comprobar.Expect(new PlotState().Stage(0.0), -1L);
            });
            Comprobar.Test("regar dos veces junta el rato", () =>
            {
                var p = new PlotState();
                p.Sow(nabo.Id, 0.0);
                p.Water(0.0);
                p.Water(100.0);
                Comprobar.Expect(p.Wet.Length, 1L);
                Comprobar.Expect((((double, double))(object)p.Wet.Single).Item2, 340L);
                Comprobar.Expect(p.WetAt(300.0), Comprobar.IsTrue);
                Comprobar.Expect(p.WetAt(400.0), Comprobar.IsFalse);
            });
            Comprobar.Test("mojada antes de sembrar sigue mojando", () =>
            {
                var p = new PlotState();
                p.Water(0.0);
                p.Sow(nabo.Id, 100.0);
                Comprobar.Expect(p.WetAt(200.0), Comprobar.IsTrue);
                // 140 s mojada (100–240) y después seca.
                Comprobar.Expect(p.Growth(240.0), Comprobar.CloseTo((double)140L / 150L, 1e-9));
            });
            Comprobar.Test("JSON de ida y vuelta", () =>
            {
                var p = new PlotState(tilledAt: 3.0);
                p.Sow(nabo.Id, 10.0);
                p.Water(20.0);
                var q = PlotState.FromJson(p.ToJson());
                Comprobar.Expect(q.Plant, nabo.Id);
                Comprobar.Expect(q.Growth(200.0), p.Growth(200.0));
                Comprobar.Expect(PlotState.FromJson(new DartMap<string, string> { { "p", "no_existe" } }).Plant, Comprobar.IsNull);
            });
        });
        Comprobar.Test("una celda arada esconde la tesela de hierba donde está", () =>
        {
            long k = PlotRules.Key(3L, -2L);
            var (cx, cz) = PlotRules.Center(3L, -2L);
            // Teselas de ~1,2 u con la celda en cualquier lugar adentro.
            foreach (var it1_ in DartList<(double, double)>.Of(new (double, double)[] { (0.0, 0.0), (0.55, 0.5), (-0.5, 0.3) }))
            {
                double dx = it1_.Item1;
                double dz = it1_.Item2;
                Comprobar.Expect(PlotRules.CoversTile(DartList<long>.Of(new long[] { k }), cx + dx, cz + dz), Comprobar.IsTrue);
            }
            // La celda de 0,7 u tapa también la tesela que pisa por el borde.
            Comprobar.Expect(PlotRules.CoversTile(DartList<long>.Of(new long[] { k }), cx + 0.8, cz), Comprobar.IsTrue);
            Comprobar.Expect(PlotRules.CoversTile(DartList<long>.Of(new long[] { k }), cx + 0.9, cz), Comprobar.IsFalse);
            Comprobar.Expect(PlotRules.CoversTile(new DartList<long>(), cx, cz), Comprobar.IsFalse);
        });
        Comprobar.Group("autoridad y estado", () =>
        {
            Comprobar.Test("el cambio decidido es nuevo para quien lo aplica (seq)", () =>
            {
                var build2 = new BuildState();
                build2.Bases[1L] = new BuildBase(1L, Vector3.Create(0.0, 100.0, 0.0), Vector3.Create(0.0, 1.0, 0.0), "Prueba");
                var state2 = new FarmState();
                var host2 = new FarmAuthority(state2, () => build2);
                for (long k = 0; k < 3; k++)
                {
                    var c = host2.Decide(new DartMap<string, object>
                    {
                        { "k", "arar" },
                        { "b", 1L },
                        { "c", DartList<long>.Of(new long[] { PlotRules.Key(k, 0L) }) },
                    }, now: 0.0, who: "yo");
                    // Lo que hace `FarmController._applyAll`: descarta lo viejo.
                    Comprobar.Expect((D.Int(c["s"])) > state2.Seq, Comprobar.IsTrue);
                    state2.Apply(c);
                }
                Comprobar.Expect(state2.TilledIn(1L), 3L);
            });
            BuildState build = default;
            FarmState state = default;
            FarmAuthority host = default;
            Comprobar.SetUp(() =>
            {
                build = PlotsTestLib._build();
                state = new FarmState();
                host = new FarmAuthority(state, () => build);
            });
            DartMap<string, object> keys(DartList<(long, long)> cs)
            {
                return new DartMap<string, object>
                {
                    { "c", D.Build(new DartList<long>(), l2_ =>
                    {
                        foreach ((long, long) c in cs)
                        {
                            l2_.Add(PlotRules.Key(c.Item1, c.Item2));
                        }
                    }) },
                };
            }
            Comprobar.Test("arar, sembrar en fila, regar y cosechar", () =>
            {
                var row = PlotRules.Rect((0L, 0L), (3L, 0L));
                var a = host.Decide(D.Build(new DartMap<string, object>(), l3_ =>
                {
                    l3_["k"] = "arar";
                    l3_["b"] = 1L;
                    l3_.AddAll(keys(row));
                }), now: 0.0, who: "yo");
                state.Apply(a, me: "yo");
                Comprobar.Expect(state.TilledIn(1L), 4L);
                // Ya aradas: nada nuevo.
                Comprobar.Expect(host.Decide(D.Build(new DartMap<string, object>(), l4_ =>
                {
                    l4_["k"] = "arar";
                    l4_["b"] = 1L;
                    l4_.AddAll(keys(row));
                }), now: 1.0, who: "yo"), Comprobar.IsNull);
                var s = host.Decide(D.Build(new DartMap<string, object>(), l5_ =>
                {
                    l5_["k"] = "sembrar";
                    l5_["b"] = 1L;
                    l5_["p"] = "nabo_claro";
                    l5_["n"] = 3L;
                    l5_.AddAll(keys(row));
                }), now: 10.0, who: "yo");
                var fx = state.Apply(s, me: "yo");
                Comprobar.Expect(fx.Spent, new DartMap<string, long> { { "semilla_nabo_claro", 3L } });
                Comprobar.Expect(state.PlotsOf(1L).Values.Where((PlotState p) => p.Plant is not null).Length, 3L);
                state.Apply(host.Decide(D.Build(new DartMap<string, object>(), l6_ =>
                {
                    l6_["k"] = "regar";
                    l6_["b"] = 1L;
                    l6_.AddAll(keys(row));
                }), now: 10.0, who: "yo"));
                Comprobar.Expect(host.Decide(D.Build(new DartMap<string, object>(), l7_ =>
                {
                    l7_["k"] = "cosechar";
                    l7_["b"] = 1L;
                    l7_.AddAll(keys(row));
                }), now: 50.0, who: "yo"), Comprobar.IsNull);
                var h = host.Decide(D.Build(new DartMap<string, object>(), l8_ =>
                {
                    l8_["k"] = "cosechar";
                    l8_["b"] = 1L;
                    l8_.AddAll(keys(row));
                }), now: 200.0, who: "yo");
                var got = state.Apply(h, me: "yo");
                Comprobar.Expect(got.Gained.Get("nabo_claro"), 6L);
                Comprobar.Expect(got.Gained.Get("semilla_nabo_claro"), Comprobar.InInclusiveRange(3L, 6L));
                // Quedan aradas y vacías.
                Comprobar.Expect(state.TilledIn(1L), 4L);
                Comprobar.Expect(state.PlotsOf(1L).Values.Every((PlotState p) => p.Plant is null), Comprobar.IsTrue);
            });
            Comprobar.Test("lo que gana otro no entra a mi inventario", () =>
            {
                state.Apply(host.Decide(D.Build(new DartMap<string, object>(), l9_ =>
                {
                    l9_["k"] = "arar";
                    l9_["b"] = 1L;
                    l9_.AddAll(keys(DartList<(long, long)>.Of(new (long, long)[] { (0L, 0L) })));
                }), now: 0.0, who: "otro"));
                var fx = state.Apply(host.Decide(D.Build(new DartMap<string, object>(), l10_ =>
                {
                    l10_["k"] = "sembrar";
                    l10_["b"] = 1L;
                    l10_["p"] = "nabo_claro";
                    l10_["n"] = 1L;
                    l10_.AddAll(keys(DartList<(long, long)>.Of(new (long, long)[] { (0L, 0L) })));
                }), now: 0.0, who: "otro"), me: "yo");
                Comprobar.Expect(fx.IsEmpty, Comprobar.IsTrue);
            });
            Comprobar.Test("tope de 96 por base", () =>
            {
                var many = D.Build(new DartList<(long, long)>(), l11_ =>
                {
                    for (long i = -10; i < 10; i++)
                    {
                        for (long j = -6; j < 6; j++)
                        {
                            l11_.Add((i, j));
                        }
                    }
                });
                state.Apply(host.Decide(D.Build(new DartMap<string, object>(), l12_ =>
                {
                    l12_["k"] = "arar";
                    l12_["b"] = 1L;
                    l12_.AddAll(keys(many));
                }), now: 0.0, who: "yo"));
                Comprobar.Expect(state.TilledIn(1L), PlotRules.MaxPerBase);
            });
            Comprobar.Test("desarar solo lo vacío", () =>
            {
                state.Apply(host.Decide(D.Build(new DartMap<string, object>(), l13_ =>
                {
                    l13_["k"] = "arar";
                    l13_["b"] = 1L;
                    l13_.AddAll(keys(DartList<(long, long)>.Of(new (long, long)[] { (0L, 0L), (1L, 0L) })));
                }), now: 0.0, who: "yo"));
                state.Apply(host.Decide(D.Build(new DartMap<string, object>(), l14_ =>
                {
                    l14_["k"] = "sembrar";
                    l14_["b"] = 1L;
                    l14_["p"] = "nabo_claro";
                    l14_["n"] = 1L;
                    l14_.AddAll(keys(DartList<(long, long)>.Of(new (long, long)[] { (0L, 0L) })));
                }), now: 0.0, who: "yo"));
                var d = host.Decide(D.Build(new DartMap<string, object>(), l15_ =>
                {
                    l15_["k"] = "desarar";
                    l15_["b"] = 1L;
                    l15_.AddAll(keys(DartList<(long, long)>.Of(new (long, long)[] { (0L, 0L), (1L, 0L) })));
                }), now: 1.0, who: "yo");
                state.Apply(d);
                Comprobar.Expect(state.TilledIn(1L), 1L);
            });
            Comprobar.Test("la lluvia moja lo sembrado", () =>
            {
                state.Apply(host.Decide(D.Build(new DartMap<string, object>(), l16_ =>
                {
                    l16_["k"] = "arar";
                    l16_["b"] = 1L;
                    l16_.AddAll(keys(DartList<(long, long)>.Of(new (long, long)[] { (0L, 0L) })));
                }), now: 0.0, who: "yo"));
                state.Apply(host.Decide(D.Build(new DartMap<string, object>(), l17_ =>
                {
                    l17_["k"] = "sembrar";
                    l17_["b"] = 1L;
                    l17_["p"] = "nabo_claro";
                    l17_["n"] = 1L;
                    l17_.AddAll(keys(DartList<(long, long)>.Of(new (long, long)[] { (0L, 0L) })));
                }), now: 0.0, who: "yo"));
                state.Apply(host.Rain(1L, 5.0));
                Comprobar.Expect(state.Plot(1L, 0L, 0L).WetAt(100.0), Comprobar.IsTrue);
            });
            Comprobar.Test("dos PCs aplicando los mismos cambios quedan iguales", () =>
            {
                var other = new FarmState();
                var reqs = DartList<(DartMap<string, object>, string)>.Of(new (DartMap<string, object>, string)[]
                {
                    (D.Build(new DartMap<string, object>(), l18_ =>
                    {
                        l18_["k"] = "arar";
                        l18_["b"] = 1L;
                        l18_.AddAll(keys(PlotRules.Rect((0L, 0L), (2L, 2L))));
                    }), "a"),
                    (D.Build(new DartMap<string, object>(), l19_ =>
                    {
                        l19_["k"] = "sembrar";
                        l19_["b"] = 1L;
                        l19_["p"] = "trigo_dorado";
                        l19_["n"] = 9L;
                        l19_.AddAll(keys(PlotRules.Rect((0L, 0L), (2L, 2L))));
                    }), "a"),
                    (D.Build(new DartMap<string, object>(), l20_ =>
                    {
                        l20_["k"] = "regar";
                        l20_["b"] = 1L;
                        l20_.AddAll(keys(PlotRules.WaterSquare((1L, 1L))));
                    }), "b"),
                });
                double t = 0.0;
                foreach (var it21_ in reqs)
                {
                    var r = it21_.Item1;
                    var who = it21_.Item2;
                    var c = host.Decide(r, now: t += 3L, who: who);
                    state.Apply(c);
                    other.Apply(c);
                }
                Comprobar.Expect(D.S(other.ToJson()), D.S(state.ToJson()));
                var loaded = new FarmState();
                loaded.LoadJson(state.ToJson());
                Comprobar.Expect(D.S(loaded.ToJson()), D.S(state.ToJson()));
            });
        });
        Comprobar.Test("azada, regadera, jaula y dardos están en el catálogo y se fabrican", () =>
        {
            foreach (var id in DartList<string>.Of(new string[]
            {
                FarmItems.Azada,
                FarmItems.Regadera,
                FarmItems.Jaula,
                FarmItems.Dardo,
                FarmItems.Lana,
                FarmItems.Leche,
                FarmItems.Trufa,
            }))
            {
                Comprobar.Expect(Items.IsKnown(id), Comprobar.IsTrue, reason: id);
            }
            Comprobar.Expect(Items.Of(FarmItems.Azada).IsTool, Comprobar.IsTrue);
            foreach (var id in DartList<string>.Of(new string[] { FarmItems.Azada, FarmItems.Regadera, FarmItems.Jaula, FarmItems.Dardo }))
            {
                Comprobar.Expect(Recipes.All.Any((Recipe r) => r.Result == id), Comprobar.IsTrue, reason: id);
            }
        });
        Comprobar.Test("guardia del pico: nada a menos de 0,3 u de una celda arada", () =>
        {
            var keys = DartList<long>.Of(new long[] { PlotRules.Key(0L, 0L) });
            const double c = 0.7;
            // Dentro de la celda, y al lado hasta 0,3 u de su borde.
            Comprobar.Expect(PlotRules.Near(keys, c / 2L, c / 2L, 0.3), Comprobar.IsTrue);
            Comprobar.Expect(PlotRules.Near(keys, c + 0.29, c / 2L, 0.3), Comprobar.IsTrue);
            Comprobar.Expect(PlotRules.Near(keys, c + 0.31, c / 2L, 0.3), Comprobar.IsFalse);
            // En diagonal mide a la esquina.
            Comprobar.Expect(PlotRules.Near(keys, c + 0.2, c + 0.2, 0.3), Comprobar.IsTrue);
            Comprobar.Expect(PlotRules.Near(keys, c + 0.25, c + 0.25, 0.3), Comprobar.IsFalse);
            Comprobar.Expect(PlotRules.Near(new DartList<long>(), 0.0, 0.0, 5.0), Comprobar.IsFalse);
        });
        Comprobar.Test("arena y nieve piden tierra encima; lo demás se ara", () =>
        {
            Comprobar.Expect(PlotRules.GroundProblem(DigMaterial.Sand), "Arena: pon tierra para arar");
            Comprobar.Expect(PlotRules.GroundProblem(DigMaterial.Snow), "Nieve: pon tierra para arar");
            // El fondo de un hoyo en la piedra (`picar.md` §3.1).
            Comprobar.Expect(PlotRules.GroundProblem(DigMaterial.Stone), "Piedra: pon tierra para arar");
            foreach (var m in DartList<DigMaterial>.Of(new DigMaterial[] { DigMaterial.Sod, DigMaterial.Soil, DigMaterial.Mud }))
            {
                Comprobar.Expect(PlotRules.GroundProblem(m), Comprobar.IsNull, reason: $"{D.S(m)}");
            }
        });
        Comprobar.Test("arena y nieve como se ven, con puntos reales del mundo 1", () =>
        {
            var s = new TerrainSampler(new PlanetConfig(seed: 1L));
            (Biome, DigMaterial) at(double x, double y, double z)
            {
                var t = s.Sample(x, y, z);
                return (t.Biome, DigRules.Top(t.Biome, t.Color));
            }
            // Duna del interior: meseta a 18 u sobre el mar, pintada de arena.
            (Biome, DigMaterial) dune = at(0.9199986211338924, -0.28552634096712354, -0.2684720576254864);
            Comprobar.Expect(dune, (Biome.Plateau, DigMaterial.Sand));
            Comprobar.Expect(PlotRules.GroundProblem(dune.Item2), "Arena: pon tierra para arar");
            // Cima nevada de un bosque frío (no es el bioma nieve).
            (Biome, DigMaterial) peak = at(0.18619088286524016, 0.945119589389709, 0.2684807570193628);
            Comprobar.Expect(peak, (Biome.ColdForest, DigMaterial.Snow));
            Comprobar.Expect(PlotRules.GroundProblem(peak.Item2), "Nieve: pon tierra para arar");
            // Playa y pasto.
            Comprobar.Expect(at(-0.4256575264797093, 0.6146101236136682, 0.6641310609381006), (Biome.Beach, DigMaterial.Sand));
            (Biome, DigMaterial) grass = at(0.3947314081317339, 0.38877905614279956, 0.8324890155065425);
            Comprobar.Expect(grass, (Biome.Meadow, DigMaterial.Sod));
            Comprobar.Expect(PlotRules.GroundProblem(grass.Item2), Comprobar.IsNull);
            // La roca y los acantilados grises no son arena.
            Comprobar.Expect(DigRules.Top(Biome.Cliffs, BiomePalette.Cliffs), DigMaterial.Stone);
        });
        Comprobar.Test("el pico suelta arena donde se ve arena; la tierra la tapa", () =>
        {
            var s = new TerrainSampler(new PlanetConfig(seed: 1L));
            var t = s.Sample(0.9199986211338924, -0.28552634096712354, -0.2684720576254864);
            // La duna: arena arriba y unas capas más, aunque el bioma sea meseta.
            Comprobar.Expect(DigRules.Layer(t.Biome, t.Color, 0L), DigMaterial.Sand);
            Comprobar.Expect(DigRules.Layer(t.Biome, t.Color, 3L), DigMaterial.Sand);
            Comprobar.Expect(DigRules.Layer(t.Biome, t.Color, 9L), DigRules.Natural(t.Biome, 9L));
            // El pasto sigue igual.
            var g = s.Sample(0.3947314081317339, 0.38877905614279956, 0.8324890155065425);
            Comprobar.Expect(DigRules.Layer(g.Biome, g.Color, 0L), DigMaterial.Sod);
            // Una capa de tierra en el centro de la celda: arriba es tierra en el
            // centro y hasta el medio del borde (más de 0,03 u sobre el suelo).
            const double br = 12500.0;
            var op = DigOp.Add(Vector3.Create(0.0, br, 0.0), DigMaterial.Soil, radius: PlotRules.SoilRadius, amount: PlotRules.SoilAmount);
            double surface(double x)
            {
                double lo = br - 0.5;
                double hi = br + 0.5;
                for (long k = 0; k < 40; k++)
                {
                    double m = (lo + hi) / 2L;
                    if (DigOps.DensityWith(br, x, m, 0.0, DartList<DigOp>.Of(new DigOp[] { op })) > 0L)
                    {
                        lo = m;
                    }
                    else
                    {
                        hi = m;
                    }
                }
                return lo - br;
            }
            Comprobar.Expect(surface(0.0), Comprobar.CloseTo(PlotRules.SoilAmount, 0.01));
            Comprobar.Expect(surface(BaseRules.Cell / 2L), Comprobar.GreaterThan(0.03));
            Comprobar.Expect(DigOps.AddedAt(0.0, br + 0.06, 0.0, DartList<DigOp>.Of(new DigOp[] { op })), DigMaterial.Soil);
        });
        Comprobar.Test("pendiente: se ara en loma suave, no en fuerte ni torcida (§4.2)", () =>
        {
            const double c = 0.7;
            // Plano.
            Comprobar.Expect(PlotRules.TooSteep(0.0, 0.0, 0.0, 0.0), Comprobar.IsFalse);
            // Loma suave de 10° hacia el este.
            double s10 = c * System.Math.Tan((10L * System.Math.PI) / 180L);
            Comprobar.Expect(PlotRules.TooSteep(0.0, s10, 0.0, s10), Comprobar.IsFalse);
            // Fuerte: 20°.
            double s20 = c * System.Math.Tan((20L * System.Math.PI) / 180L);
            Comprobar.Expect(PlotRules.TooSteep(0.0, s20, 0.0, s20), Comprobar.IsTrue);
            // Torcida: una esquina 0,15 u más alta que el plano de las otras.
            Comprobar.Expect(PlotRules.TooSteep(0.0, 0.0, 0.0, 0.15), Comprobar.IsTrue);
            Comprobar.Expect(PlotRules.TooSteep(0.0, 0.0, 0.0, 0.08), Comprobar.IsFalse);
        });
    }
}
