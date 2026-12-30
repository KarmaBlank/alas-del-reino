// Traducido de test/features/farm/helpers_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Farm;
using Inventory = global::Worldloom.Features.Inventory.Domain.Inventory;

public static partial class HelpersTestLib
{

    public static void MainOf()
    {
        Comprobar.Group("oficios (§9.1)", () =>
        {
            Comprobar.Test("salen del elemento y la forma; puede haber dos", () =>
            {
                Comprobar.Expect(HelperJobs.Of(elements: DartList<CreatureElement>.Of(new CreatureElement[] { CreatureElement.Water }), mount: MountKind.Water, aquatic: true, size: 0.3), DartSet<FarmJob>.Of(new FarmJob[] { FarmJob.Water, FarmJob.Fish }));
                Comprobar.Expect(HelperJobs.Of(elements: DartList<CreatureElement>.Of(new CreatureElement[] { CreatureElement.Plant, CreatureElement.Stone }), mount: MountKind.None, aquatic: false, size: 0.2), DartSet<FarmJob>.Of(new FarmJob[] { FarmJob.Sow, FarmJob.Cultivate, FarmJob.Bench, FarmJob.Weave, FarmJob.Till, FarmJob.Mine, FarmJob.Forge, FarmJob.Chop }));
                // Las grandes cargan aunque no se monten; el ave no.
                Comprobar.Expect(HelperJobs.Of(elements: DartList<CreatureElement>.Of(new CreatureElement[] { CreatureElement.Fire }), mount: MountKind.None, aquatic: false, size: 0.8), DartSet<FarmJob>.Of(new FarmJob[] { FarmJob.Carry, FarmJob.Smelt, FarmJob.Forge, FarmJob.Chop }));
                Comprobar.Expect(HelperJobs.Of(elements: DartList<CreatureElement>.Of(new CreatureElement[] { CreatureElement.Wind }), mount: MountKind.Air, aquatic: false, size: 0.4), DartSet<FarmJob>.Of(new FarmJob[] { FarmJob.Weave }));
                Comprobar.Expect(HelperJobs.Describe(DartSet<FarmJob>.Of(new FarmJob[] { FarmJob.Fish, FarmJob.Water })).Map((System.Func<(string Base, string Job, string Out), string>)(((string Base, string Job, string Out) d) => d.Job)), DartList<string>.Of(new string[] { "Regar", "Pescar" }));
            });
            Comprobar.Test("el nivel rinde más y el vínculo da tiradas extra", () =>
            {
                Comprobar.Expect(HelperJobs.Scale(1L), 1L);
                Comprobar.Expect(HelperJobs.Scale(50L), Comprobar.CloseTo(1.98, 1e-9));
                long low = 0;
                long high = 0;
                long glassLow = 0;
                long glassHigh = 0;
                for (long r = 0; r < 600; r++)
                {
                    var a = HelperJobs.MineTrip(1L, 0L, r * 7919);
                    var b = HelperJobs.MineTrip(50L, 5L, r * 7919);
                    low += a.Get("piedra").Value;
                    high += b.Get("piedra").Value;
                    Comprobar.Expect(a.Get("piedra"), Comprobar.InInclusiveRange(2L, 4L));
                    glassLow += a.Get("cristal") ?? 0;
                    glassHigh += b.Get("cristal") ?? 0;
                    foreach (var k in b.Keys)
                    {
                        Comprobar.Expect(Items.IsKnown(k), Comprobar.IsTrue, reason: k);
                    }
                }
                Comprobar.Expect((double)high / low, Comprobar.CloseTo(1.98, 0.05));
                Comprobar.Expect(glassHigh, Comprobar.GreaterThan(glassLow));
                // ~1 de cada 3 vueltas trae cristal.
                Comprobar.Expect((double)glassLow / 600, Comprobar.CloseTo((double)1L / 3L, 0.08));
            });
            Comprobar.Test("pescar: un pez del agua de la base, nada sin agua", () =>
            {
                Comprobar.Expect(HelperJobs.FishTrip(null, 1L, 5L, night: false), Comprobar.IsEmpty);
                var f = HelperJobs.FishTrip(FishWater.Bay, 1L, 12345L, night: false);
                Comprobar.Expect(D.L(f.Values.Single), 1L);
                Comprobar.Expect(FishCatalog.IsFish(((string)(object)f.Keys.Single)), Comprobar.IsTrue);
                Comprobar.Expect(Items.IsKnown(((string)(object)f.Keys.Single)), Comprobar.IsTrue);
            });
            Comprobar.Test("vínculo: +1 cada 10 vueltas", () =>
            {
                Comprobar.Expect(HelperJobs.BondFrom(0L, 9L), 0L);
                Comprobar.Expect(HelperJobs.BondFrom(9L, 10L), 1L);
                Comprobar.Expect(HelperJobs.BondFrom(5L, 31L), 3L);
            });
        });
        Comprobar.Group("en la base", () =>
        {
            BuildState build = default;
            FarmState state = default;
            FarmAuthority host = default;
            Comprobar.SetUp(() =>
            {
                build = new BuildState();
                build.Bases[1L] = new BuildBase(1L, Vector3.Create(0.0, 100.0, 0.0), Vector3.Create(0.0, 1.0, 0.0), "Prueba");
                state = new FarmState();
                host = new FarmAuthority(state, () => build);
                var keys = D.Build(new DartList<long>(), l1_ =>
                {
                    for (long i = 0; i < 3; i++)
                    {
                        l1_.Add(PlotRules.Key(i, 0L));
                    }
                });
                state.Apply(host.Decide(new DartMap<string, object> { { "k", "arar" }, { "b", 1L }, { "c", keys } }, now: 0.0, who: "yo"));
                state.Apply(host.Decide(new DartMap<string, object>
                {
                    { "k", "sembrar" },
                    { "b", 1L },
                    { "c", keys },
                    { "p", "nabo_claro" },
                    { "n", 3L },
                }, now: 0.0, who: "yo"));
            });
            Comprobar.Test("riega lo sembrado y no hace nada si no toca", () =>
            {
                Comprobar.Expect(host.Decide(new DartMap<string, object> { { "k", "ayudar" }, { "b", 1L } }, now: 10.0, who: "yo"), Comprobar.IsNull);
                var c = host.Decide(new DartMap<string, object> { { "k", "ayudar" }, { "b", 1L }, { "regar", true } }, now: 10.0, who: "yo");
                state.Apply(c);
                foreach (var p in state.PlotsOf(1L).Values)
                {
                    Comprobar.Expect(p.WetAt(20.0), Comprobar.IsTrue);
                }
            });
            Comprobar.Test("cultiva: cosecha, vuelve a sembrar y lo demás es de quien pide", () =>
            {
                double ripe = Plants.Of("nabo_claro").GrowSec * 4L;
                var c = host.Decide(new DartMap<string, object> { { "k", "ayudar" }, { "b", 1L }, { "cultivar", 1L } }, now: ripe, who: "yo");
                var fx = state.Apply(c, me: "yo");
                Comprobar.Expect(fx.Gained, Comprobar.IsNotEmpty);
                foreach (var p in state.PlotsOf(1L).Values)
                {
                    Comprobar.Expect(p.Plant, "nabo_claro");
                    Comprobar.Expect(p.Ripe(ripe + 1L), Comprobar.IsFalse);
                }
                var copy = new FarmState();
                copy.LoadJson(state.ToJson());
                Comprobar.Expect(D.S(copy.ToJson()), D.S(state.ToJson()));
            });
        });
        Comprobar.Group("afuera contigo (§9.2)", () =>
        {
            Comprobar.Test("la de carga abre 4 casillas en las alforjas", () =>
            {
                var g = new Gear();
                g.Equip(GearItems.Alforjas, GearBody.Bird);
                Comprobar.Expect(g.OpenSlots, Gear.BagSlots);
                // 10 casillas de 99 piedras como mucho; con carga, 14.
                long cap = Items.Of("piedra").Stack;
                Comprobar.Expect(g.BagRoom("piedra"), Gear.BagSlots * cap);
                Comprobar.Expect(g.PutInBags("piedra", 99999L), Gear.BagSlots * cap);
                Comprobar.Expect(g.BagRoom("piedra"), 0L);
                g.Carrier = true;
                Comprobar.Expect(g.Effects.ExtraSlots, 14L);
                Comprobar.Expect(g.PutInBags("palo", 3L), 3L);
                Comprobar.Expect(g.ShownSlots, 14L);
                // Se va la compañera: lo que quedó se ve y se saca, no entra más.
                g.Carrier = false;
                Comprobar.Expect(g.ShownSlots, 11L);
                Comprobar.Expect(g.BagRoom("hoja"), 0L);
                Comprobar.Expect(g.BagRoom("palo"), Items.Of("palo").Stack - 3);
                var copy = new Gear();
                copy.LoadJson(g.ToJson());
                Comprobar.Expect(copy.Bags.Count("palo"), 3L);
            });
            Comprobar.Test("la que mina: uno de cada 3 bloques da uno más", () =>
            {
                Comprobar.Expect(D.Build(new DartList<bool>(), l2_ =>
                {
                    for (long n = 1; n <= 6; n++)
                    {
                        l2_.Add(HelperJobs.MineBonus(n));
                    }
                }), DartList<bool>.Of(new bool[] { false, false, true, false, false, true }));
                Comprobar.Expect(HelperJobs.MineBonus(0L), Comprobar.IsFalse);
            });
            Comprobar.Test("la lana: cuerda y alforjas, sin pisar otras recetas", () =>
            {
                var ids = D.Build(new DartList<string>(), l3_ =>
                {
                    foreach (var r in Recipes.All)
                    {
                        l3_.Add(r.Id);
                    }
                });
                Comprobar.Expect(ids.ToSet().Length, ids.Length);
                var rope = Recipes.ById("cuerda_lana");
                Comprobar.Expect(rope.Result, "cuerda");
                Comprobar.Expect(rope.Ingredients, new DartMap<string, long> { { FarmItems.Lana, 1L } });
                Comprobar.Expect(Recipes.ById("cuerda").Ingredients, Comprobar.IsNot(Comprobar.Contains(FarmItems.Lana)));
                Comprobar.Expect(Recipes.ById("alforjas_lana").Result, GearItems.Alforjas);
                var learned = new Crafting().LearnFrom(FarmItems.Lana).Map((System.Func<Recipe, string>)((Recipe r) => r.Id));
                Comprobar.Expect(learned, Comprobar.ContainsAll(DartList<object>.Of(new object[] { "cuerda_lana", "alforjas_lana" })));
            });
        });
        Comprobar.Group("tareas, estacas, saco y gente (§9.2–§9.4)", () =>
        {
            BuildState build = default;
            FarmState state = default;
            FarmAuthority host = default;
            DartMap<string, object> ask(DartMap<string, object> r, double now, string who = "yo")
            {
                return host.Decide(r, now: now, who: who);
            }
            void run(DartMap<string, object> r, double now, string who = "yo")
            {
                state.Apply(ask(r, now, who), me: who);
            }
            Comprobar.SetUp(() =>
            {
                build = new BuildState();
                build.Bases[1L] = new BuildBase(1L, Vector3.Create(0.0, 100.0, 0.0), Vector3.Create(0.0, 1.0, 0.0), "Prueba");
                state = new FarmState();
                host = new FarmAuthority(state, () => build);
            });
            Comprobar.Test("la lista de tareas: todo, aptitudes, descansa y despedir", () =>
            {
                var skills = DartSet<FarmJob>.Of(new FarmJob[] { FarmJob.Water, FarmJob.Fish });
                Comprobar.Expect(HelperJobs.Cycle(skills), DartList<string>.Of(new string[] { "todo", "water", "fish", "descansa" }));
                Comprobar.Expect(HelperJobs.Next(skills, "descansa"), "todo");
                Comprobar.Expect(HelperJobs.Next(HelperJobs.People, "descansa", canFire: true), HelperJobs.Fire);
                Comprobar.Expect(HelperJobs.Active(skills, "todo"), skills);
                Comprobar.Expect(HelperJobs.Active(skills, "fish"), DartSet<FarmJob>.Of(new FarmJob[] { FarmJob.Fish }));
                Comprobar.Expect(HelperJobs.Active(skills, "descansa"), Comprobar.IsEmpty);
                // Una tarea que ya no sabe cuenta como todo.
                Comprobar.Expect(HelperJobs.Active(skills, "till"), skills);
                Comprobar.Expect(HelperJobs.Label("water"), "Regar");
            });
            Comprobar.Test("las estacas se aran de a 4 por vuelta, en orden", () =>
            {
                var keys = D.Build(new DartList<long>(), l4_ =>
                {
                    for (long i = 0; i < 6; i++)
                    {
                        l4_.Add(PlotRules.Key(i, 0L));
                    }
                });
                run(new DartMap<string, object> { { "k", "estacar" }, { "b", 1L }, { "c", keys }, { "on", true } }, 0.0);
                Comprobar.Expect(state.MarksOf(1L).Length, 6L);
                run(new DartMap<string, object> { { "k", "ayudar" }, { "b", 1L }, { "arar", HelperJobs.TillPerTrip } }, 1.0);
                Comprobar.Expect(state.TilledIn(1L), 4L);
                Comprobar.Expect(state.MarksOf(1L).Length, 2L);
                // Un viaje que se ve: solo esa celda.
                run(new DartMap<string, object>
                {
                    { "k", "ayudar" },
                    { "b", 1L },
                    { "arar", 1L },
                    { "solo", DartList<long>.Of(new long[] { keys[5] }) },
                }, 2.0);
                Comprobar.Expect(state.PlotsOf(1L).ContainsKey(keys[5]), Comprobar.IsTrue);
                Comprobar.Expect(state.MarksOf(1L), DartSet<long>.Of(new long[] { keys[4] }));
                // Quitar la estaca; sobre lo arado no se pone.
                run(new DartMap<string, object>
                {
                    { "k", "estacar" },
                    { "b", 1L },
                    { "c", DartList<long>.Of(new long[] { keys[4] }) },
                    { "on", false },
                }, 3.0);
                Comprobar.Expect(state.MarksOf(1L), Comprobar.IsEmpty);
                Comprobar.Expect(ask(new DartMap<string, object>
                {
                    { "k", "estacar" },
                    { "b", 1L },
                    { "c", DartList<long>.Of(new long[] { keys[0] }) },
                    { "on", true },
                }, 4.0), Comprobar.IsNull);
            });
            Comprobar.Test("sembrar del saco con el plan; lo que sobra de semilla al saco", () =>
            {
                long k = PlotRules.Key(0L, 0L);
                run(new DartMap<string, object> { { "k", "arar" }, { "b", 1L }, { "c", DartList<long>.Of(new long[] { k }) } }, 0.0);
                run(new DartMap<string, object>
                {
                    { "k", "sembrar" },
                    { "b", 1L },
                    { "c", DartList<long>.Of(new long[] { k }) },
                    { "p", "nabo_claro" },
                    { "n", 1L },
                }, 0.0);
                var def = Plants.Of("nabo_claro");
                // Cosechada a mano: queda vacía con su plan.
                run(new DartMap<string, object>
                {
                    { "k", "cosechar" },
                    { "b", 1L },
                    { "c", DartList<long>.Of(new long[] { k }) },
                }, def.GrowSec * 4L);
                Comprobar.Expect(state.PlotsOf(1L)[k].Plant, Comprobar.IsNull);
                Comprobar.Expect(state.PlotsOf(1L)[k].Plan, "nabo_claro");
                // Sin semillas en el saco no siembra.
                Comprobar.Expect(ask(new DartMap<string, object> { { "k", "ayudar" }, { "b", 1L }, { "sembrar", true } }, def.GrowSec * 4L), Comprobar.IsNull);
                run(new DartMap<string, object> { { "k", "saco" }, { "b", 1L }, { "p", def.Seed }, { "n", 5L } }, def.GrowSec * 4L);
                Comprobar.Expect(state.SackOf(1L).Get(def.Seed), 5L);
                run(new DartMap<string, object> { { "k", "ayudar" }, { "b", 1L }, { "sembrar", true } }, def.GrowSec * 4L + 1L);
                Comprobar.Expect(state.PlotsOf(1L)[k].Plant, "nabo_claro");
                Comprobar.Expect(state.SackOf(1L).Get(def.Seed), 4L);
                // El saco tiene tope.
                run(new DartMap<string, object> { { "k", "saco" }, { "b", 1L }, { "p", def.Seed }, { "n", 99L } }, 0.0);
                Comprobar.Expect(state.SackOf(1L).Get(def.Seed), HelperJobs.SackMax);
                // Se guarda.
                var copy = new FarmState();
                copy.LoadJson(state.ToJson());
                Comprobar.Expect(copy.SackOf(1L), state.SackOf(1L));
                Comprobar.Expect(copy.PlotsOf(1L)[k].Plan, "nabo_claro");
            });
            Comprobar.Test("contratar: pago, un pariente por vecino, 3 por base", () =>
            {
                DartMap<string, object> hire(string from)
                {
                    return new DartMap<string, object>
                    {
                        { "k", "contratar" },
                        { "b", 1L },
                        { "n", $"Ilse {from}" },
                        { "co", 0x336699L },
                        { "de", from },
                        { "o", new DartMap<string, long> { { "azada", 1L }, { "regadera", 1L } } },
                    };
                }
                var fx = state.Apply(ask(hire("a"), 5.0), me: "yo");
                Comprobar.Expect(fx.Spent, new DartMap<string, long> { { "azada", 1L }, { "regadera", 1L } });
                Comprobar.Expect(((FarmHand)(object)state.HandsAt(1L).Single).Name, "Ilse a");
                Comprobar.Expect(((FarmHand)(object)state.HandsAt(1L).Single).Who, "yo");
                Comprobar.Expect(ask(hire("a"), 6.0), Comprobar.IsNull);
                run(hire("b"), 6.0);
                run(hire("c"), 6.0);
                Comprobar.Expect(ask(hire("d"), 6.0), Comprobar.IsNull);
                // Tarea y despedir.
                var h = ((FarmHand)(object)state.HandsAt(1L).First);
                run(new DartMap<string, object> { { "k", "tarea" }, { "h", h.Id }, { "ta", "water" } }, 7.0);
                Comprobar.Expect(state.Hands[h.Id].Jobs, DartSet<FarmJob>.Of(new FarmJob[] { FarmJob.Water }));
                Comprobar.Expect(ask(new DartMap<string, object> { { "k", "tarea" }, { "h", h.Id }, { "ta", "fish" } }, 7.0), Comprobar.IsNull);
                var copy = new FarmState();
                copy.LoadJson(state.ToJson());
                Comprobar.Expect(copy.Hands[h.Id].Task_, "water");
                Comprobar.Expect(FarmHand.FromJson(h.ToJson()).From, h.From);
                run(new DartMap<string, object> { { "k", "despedir" }, { "h", h.Id } }, 8.0);
                Comprobar.Expect(state.HandsAt(1L).Length, 2L);
                // Sin la base no hay contrato.
                Comprobar.Expect(ask(D.Build(new DartMap<string, object>(), l5_ =>
                {
                    l5_.AddAll(hire("z"));
                    l5_["b"] = 9L;
                }), 9.0), Comprobar.IsNull);
            });
            Comprobar.Test("una aldeana reclutada se muda con su oficio y necesita lecho", () =>
            {
                DartMap<string, object> move(string id)
                {
                    return new DartMap<string, object>
                    {
                        { "k", "contratar" },
                        { "b", 1L },
                        { "n", $"Tova {id}" },
                        { "co", 0x884422L },
                        { "de", id },
                        { "of", "herreria" },
                        { "pi", 0x8a5a3aL },
                        { "al", 1.1 },
                        { "an", 0.9 },
                        { "ald", "Tirvanel" },
                    };
                }
                long beds = 0;
                host.Beds = (long b) => (b == 1) ? beds : 0L;
                Comprobar.Expect(ask(move("v1"), 5.0), Comprobar.IsNull);
                beds = 1L;
                run(move("v1"), 5.0);
                var h = ((FarmHand)(object)state.HandsAt(1L).Single);
                Comprobar.Expect(h.Recruit, Comprobar.IsTrue);
                Comprobar.Expect(h.Trade, HandTrade.Herreria);
                Comprobar.Expect(h.Skills, DartSet<FarmJob>.Of(new FarmJob[] { FarmJob.Smelt, FarmJob.Forge }));
                Comprobar.Expect(HelperJobs.Stations(h.Jobs), DartSet<CraftStation>.Of(new CraftStation[] { CraftStation.Kiln, CraftStation.Anvil }));
                Comprobar.Expect((h.Skin, h.Tall, h.Wide, h.Village), (0x8a5a3aL, 1.1, 0.9, "Tirvanel"));
                // El lecho ya está ocupado; un pariente (§9.4) no necesita.
                Comprobar.Expect(host.FreeBeds(1L), 0L);
                Comprobar.Expect(ask(move("v2"), 6.0), Comprobar.IsNull);
                run(new DartMap<string, object>
                {
                    { "k", "contratar" },
                    { "b", 1L },
                    { "n", "Ilse" },
                    { "co", 1L },
                    { "de", "vecino" },
                    { "o", new DartMap<string, long> { { "azada", 1L }, { "regadera", 1L } } },
                }, 6.0);
                Comprobar.Expect(state.HandsAt(1L).Length, 2L);
                // El vecino que recomendó a un pariente sigue en su casa y se puede
                // mudar él mismo; la que ya se mudó, no otra vez.
                Comprobar.Expect(state.Moved("vecino"), Comprobar.IsFalse);
                Comprobar.Expect(state.Recommended("vecino"), Comprobar.IsTrue);
                Comprobar.Expect(state.Moved("v1"), Comprobar.IsTrue);
                beds = 3L;
                Comprobar.Expect(ask(move("v1"), 7.0), Comprobar.IsNull);
                Comprobar.Expect(ask(move("vecino"), 7.0), Comprobar.IsNotNull);
                // Ida y vuelta por JSON.
                var copy = new FarmState();
                copy.LoadJson(state.ToJson());
                var back = copy.Hands[h.Id];
                Comprobar.Expect((back.Trade, back.Skin, back.Tall, back.Wide, back.Village), (h.Trade, h.Skin, h.Tall, h.Wide, h.Village));
            });
        });
    }
}
