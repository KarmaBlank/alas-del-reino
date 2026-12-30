// Traducido de test/features/farm/craft_trips_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Farm;

public static partial class CraftTripsTestLib
{

    public static void MainOf()
    {
        Comprobar.Group("quién sabe usar cada estación (§9.7)", () =>
        {
            Comprobar.Test("criaturas por elemento y tamaño", () =>
            {
                DartSet<CraftStation> st(DartList<CreatureElement> e, double size)
                {
                    return HelperJobs.Stations(HelperJobs.Of(elements: e, mount: MountKind.None, aquatic: false, size: size));
                }
                Comprobar.Expect(st(DartList<CreatureElement>.Of(new CreatureElement[] { CreatureElement.Fire }), 0.3), DartSet<CraftStation>.Of(new CraftStation[] { CraftStation.Kiln }));
                // Grande: además leña (`progresion_y_automatizacion.md` §4.5).
                Comprobar.Expect(st(DartList<CreatureElement>.Of(new CreatureElement[] { CreatureElement.Fire }), 0.9), DartSet<CraftStation>.Of(new CraftStation[] { CraftStation.Kiln, CraftStation.Anvil, CraftStation.Woodpile }));
                Comprobar.Expect(st(DartList<CreatureElement>.Of(new CreatureElement[] { CreatureElement.Plant }), 0.3), DartSet<CraftStation>.Of(new CraftStation[] { CraftStation.Bench, CraftStation.Loom }));
                Comprobar.Expect(st(DartList<CreatureElement>.Of(new CreatureElement[] { CreatureElement.Wind }), 0.3), DartSet<CraftStation>.Of(new CraftStation[] { CraftStation.Loom }));
                Comprobar.Expect(st(DartList<CreatureElement>.Of(new CreatureElement[] { CreatureElement.Stone }), 0.3), DartSet<CraftStation>.Of(new CraftStation[] { CraftStation.Anvil, CraftStation.Woodpile }));
                Comprobar.Expect(st(DartList<CreatureElement>.Of(new CreatureElement[] { CreatureElement.Water }), 0.3), Comprobar.IsEmpty);
            });
            Comprobar.Test("gente por oficio; sin oficio es de campo", () =>
            {
                Comprobar.Expect(HelperJobs.Stations(HelperJobs.Trade(HandTrade.Herreria)), DartSet<CraftStation>.Of(new CraftStation[] { CraftStation.Kiln, CraftStation.Anvil }));
                Comprobar.Expect(HelperJobs.Stations(HelperJobs.Trade(HandTrade.Campo)), DartSet<CraftStation>.Of(new CraftStation[] { CraftStation.Woodpile }));
                var h = new FarmHand(id: 1L, name: "Ilse", tint: 0L, @base: 2L, from: "v", who: "a", trade: HandTrade.Tejido);
                var back = FarmHand.FromJson(h.ToJson());
                Comprobar.Expect(back.Trade, HandTrade.Tejido);
                Comprobar.Expect(back.Skills, DartSet<FarmJob>.Of(new FarmJob[] { FarmJob.Weave }));
                var old = FarmHand.FromJson(new DartMap<string, object> { { "i", 3L }, { "n", "Bo" } });
                Comprobar.Expect(old.Trade, HandTrade.Campo);
                Comprobar.Expect(HelperJobs.Cycle(back.Skills), DartList<string>.Of(new string[] { HelperTask.All, "weave", HelperTask.Rest }));
                Comprobar.Expect(HelperJobs.Label("smelt"), "Fundir");
            });
        });
        Comprobar.Group("un viaje de fabricar", () =>
        {
            StationJob job(long id, CraftStation k, DartSet<string> at = null, bool missing = false)
            {
                at ??= new DartSet<string>();
                return new StationJob(station: id, kind: k, label: $"L{id}", attending: at, missing: missing);
            }
            Comprobar.Test("elige una estación que sabe usar, sin materiales no va", () =>
            {
                var jobs = DartList<StationJob>.Of(new StationJob[]
                {
                    job(1L, CraftStation.Loom),
                    job(2L, CraftStation.Kiln, missing: true),
                    job(3L, CraftStation.Kiln),
                });
                Comprobar.Expect((CraftTrips.Pick(jobs, DartSet<CraftStation>.Of(new CraftStation[] { CraftStation.Kiln }), "c:1", 0L) is { } t1_ ? ((long?)t1_.Station) : default(long?)), 3L);
                Comprobar.Expect(CraftTrips.Pick(jobs, DartSet<CraftStation>.Of(new CraftStation[] { CraftStation.Anvil }), "c:1", 0L), Comprobar.IsNull);
            });
            Comprobar.Test("primero la que nadie atiende; tope 2 ayudantes; sigue en la suya", () =>
            {
                var jobs = DartList<StationJob>.Of(new StationJob[]
                {
                    job(1L, CraftStation.Kiln, at: DartSet<string>.Of(new string[] { "c:9" })),
                    job(2L, CraftStation.Kiln),
                });
                Comprobar.Expect((CraftTrips.Pick(jobs, DartSet<CraftStation>.Of(new CraftStation[] { CraftStation.Kiln }), "h:1", 0L) is { } t2_ ? ((long?)t2_.Station) : default(long?)), 2L);
                var full = DartList<StationJob>.Of(new StationJob[]
                {
                    job(1L, CraftStation.Kiln, at: DartSet<string>.Of(new string[] { "c:9", "h:4", "yo" })),
                });
                Comprobar.Expect(CraftTrips.Pick(full, DartSet<CraftStation>.Of(new CraftStation[] { CraftStation.Kiln }), "h:1", 0L), Comprobar.IsNull);
                Comprobar.Expect((CraftTrips.Pick(full, DartSet<CraftStation>.Of(new CraftStation[] { CraftStation.Kiln }), "h:4", 0L) is { } t3_ ? ((long?)t3_.Station) : default(long?)), 1L);
                // Un viajero atendiendo no ocupa el lugar de una ayudante.
                var one = DartList<StationJob>.Of(new StationJob[]
                {
                    job(1L, CraftStation.Kiln, at: DartSet<string>.Of(new string[] { "yo", "c:9" })),
                });
                Comprobar.Expect((CraftTrips.Pick(one, DartSet<CraftStation>.Of(new CraftStation[] { CraftStation.Kiln }), "h:1", 0L) is { } t4_ ? ((long?)t4_.Station) : default(long?)), 1L);
            });
            Comprobar.Test("a igualdad, la semilla reparte", () =>
            {
                var jobs = DartList<StationJob>.Of(new StationJob[] { job(1L, CraftStation.Kiln), job(2L, CraftStation.Kiln) });
                var got = D.Build(new DartSet<long>(), l5_ =>
                {
                    for (long s = 0; s < 2; s++)
                    {
                        l5_.Add(CraftTrips.Pick(jobs, DartSet<CraftStation>.Of(new CraftStation[] { CraftStation.Kiln }), $"c:{s}", s).Station);
                    }
                });
                Comprobar.Expect(got, DartSet<long>.Of(new long[] { 1L, 2L }));
            });
            Comprobar.Test("cofre, estación, producto al cofre", () =>
            {
                var t = new CraftTrip(helper: "c:7", @base: 2L, station: 9L, kind: CraftStation.Anvil, label: "Clavos", chest: 5L);
                Comprobar.Expect(t.Carrying, Comprobar.IsFalse);
                Comprobar.Expect(t.Attending, Comprobar.IsFalse);
                Comprobar.Expect(CraftTrips.Arrive(t), Comprobar.IsFalse);
                Comprobar.Expect(t.Leg, CraftLeg.Work);
                Comprobar.Expect(t.Attending, Comprobar.IsTrue);
                Comprobar.Expect(t.Carrying, Comprobar.IsTrue);
                Comprobar.Expect(CraftTrips.Arrive(t, dt: 5.0), Comprobar.IsFalse);
                CraftTrips.Done(t, 11L);
                Comprobar.Expect(t.Leg, CraftLeg.Deliver);
                Comprobar.Expect(t.Chest, 11L);
                Comprobar.Expect(t.Attending, Comprobar.IsFalse);
                Comprobar.Expect(CraftTrips.Arrive(t), Comprobar.IsTrue);
            });
            Comprobar.Test("se cansa del turno y vuelve a empezar", () =>
            {
                var t = new CraftTrip(helper: "c:7", @base: 2L, station: 9L, kind: CraftStation.Kiln, label: "");
                t.Leg = CraftLeg.Work;
                Comprobar.Expect(CraftTrips.Arrive(t, dt: CraftTrips.Shift - 1L), Comprobar.IsFalse);
                Comprobar.Expect(CraftTrips.Arrive(t, dt: 1.0), Comprobar.IsTrue);
                // Sin cofre adónde dejar, sigue.
                var u = new CraftTrip(helper: "c:7", @base: 2L, station: 9L, kind: CraftStation.Kiln, label: "");
                u.Leg = CraftLeg.Work;
                CraftTrips.Done(u, null);
                Comprobar.Expect(u.Leg, CraftLeg.Work);
            });
            Comprobar.Test("se guarda y se lee igual (coop)", () =>
            {
                var t = new CraftTrip(helper: "h:3", @base: 2L, station: 9L, kind: CraftStation.Loom, label: "Tela", chest: 5L);
                t.Leg = CraftLeg.Work;
                t.Worked = 2.5;
                Comprobar.Expect(CraftTrip.FromJson(t.ToJson()).ToJson(), t.ToJson());
            });
            Comprobar.Test("pedido para atender y el cartelito", () =>
            {
                Comprobar.Expect(CraftTrips.Attend(9L, "c:7", true), new DartMap<string, object> { { "k", "est_atender" }, { "i", 9L }, { "w", "c:7" }, { "on", true } });
                Comprobar.Expect(CraftTrips.Label("Lila", "Clavos"), "Lila · Clavos");
                Comprobar.Expect(CraftTrips.Label("Ilse", "Lingote de hierro", keep: 20L, have: 12L), "Ilse · Lingote de hierro · 12/20");
                Comprobar.Expect(CraftTrips.Label("Ilse", "Lingote", keep: 20L, have: 25L), "Ilse · Lingote · 20/20");
            });
        });
    }
}
