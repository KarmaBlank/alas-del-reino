// Traducido de test/features/farm/craft_crew_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Farm;

public static partial class CraftCrewTestLib
{

    public static void MainOf()
    {
        var fire = DartSet<FarmJob>.Of(new FarmJob[] { FarmJob.Smelt });
        CraftCrew crew = default;
        DartList<DartMap<string, object>> sent = default;
        DartList<StationJob> open = default;
        Comprobar.SetUp(() =>
        {
            sent = new DartList<DartMap<string, object>>();
            open = DartList<StationJob>.Of(new StationJob[]
            {
                new StationJob(station: 9L, kind: CraftStation.Kiln, label: "Lingote de hierro", keep: 20L, have: 12L),
            });
            var o1_ = new CraftCrew();
            o1_.Jobs = ((long b) => (b == 1) ? open : new DartList<StationJob>());
            o1_.Request = ((a0) => sent.Add(a0));
            o1_.Chests = ((long b) => (b == 1) ? DartList<long>.Of(new long[] { 4L, 5L }) : new DartList<long>());
            crew = o1_;
        });
        // Las criaturas de esta prueba son de fuego: su llama va con el pedido
        // (`progresion_y_automatizacion.md` §4.5).
        DartMap<string, object> att(string who, bool on)
        {
            return CraftTrips.Attend(9L, who, on, fire: DartString.StartsWith(who, "c:"));
        }
        Comprobar.Test("cofre → estación (atiende) → producto al cofre donde quedó", () =>
        {
            Comprobar.Expect(crew.Target("c:1", "Lila", 1L, 1L, fire, mine: true), 4L);
            Comprobar.Expect(sent, Comprobar.IsEmpty);
            Comprobar.Expect(crew.Arrive("c:1"), Comprobar.IsTrue);
            Comprobar.Expect(sent, DartList<DartMap<string, object>>.Of(new DartMap<string, object>[] { att("c:1", true) }));
            Comprobar.Expect(crew.Target("c:1", "Lila", 1L, 1L, fire, mine: true), 9L);
            Comprobar.Expect(crew.TripOf("c:1").Label, "Lila · Lingote de hierro · 12/20");
            crew.Done(9L, 5L);
            Comprobar.Expect(((DartMap<string, object>)(object)sent.Last), att("c:1", false));
            Comprobar.Expect(crew.Target("c:1", "Lila", 1L, 1L, fire, mine: true), 5L);
            Comprobar.Expect(crew.Arrive("c:1"), Comprobar.IsTrue);
            Comprobar.Expect(crew.TripOf("c:1"), Comprobar.IsNull);
        });
        Comprobar.Test("sin estación que sepa usar, o sin cola, hace lo de la huerta", () =>
        {
            Comprobar.Expect(crew.Target("c:2", "Bo", 2L, 1L, DartSet<FarmJob>.Of(new FarmJob[] { FarmJob.Weave }), mine: true), Comprobar.IsNull);
            Comprobar.Expect(crew.Target("c:2", "Bo", 2L, 3L, fire, mine: true), Comprobar.IsNull);
            Comprobar.Expect(crew.Arrive("c:2"), Comprobar.IsFalse);
        });
        Comprobar.Test("vuelve a mirar la cola cada 2 s, no cada cuadro", () =>
        {
            open = new DartList<StationJob>();
            Comprobar.Expect(crew.Target("c:1", "Lila", 1L, 1L, fire, mine: true), Comprobar.IsNull);
            open = DartList<StationJob>.Of(new StationJob[]
            {
                new StationJob(station: 9L, kind: CraftStation.Kiln, label: "L"),
            });
            Comprobar.Expect(crew.Target("c:1", "Lila", 1L, 1L, fire, mine: true), Comprobar.IsNull);
            crew.Tick(CraftTrips.Rethink);
            Comprobar.Expect(crew.Target("c:1", "Lila", 1L, 1L, fire, mine: true), 4L);
        });
        Comprobar.Test("la de otra PC camina igual pero no manda est_atender", () =>
        {
            crew.Target("h:3", "Ilse", 3L, 1L, fire, mine: false);
            crew.Arrive("h:3");
            Comprobar.Expect(crew.TripOf("h:3").Leg, CraftLeg.Work);
            Comprobar.Expect(sent, Comprobar.IsEmpty);
        });
        Comprobar.Test("si nadie pide su meta en 30 s, suelta la estación", () =>
        {
            crew.Target("c:1", "Lila", 1L, 1L, fire, mine: true);
            crew.Arrive("c:1");
            crew.Tick(CraftCrew.Drop + 1L);
            Comprobar.Expect(crew.TripOf("c:1"), Comprobar.IsNull);
            Comprobar.Expect(((DartMap<string, object>)(object)sent.Last), att("c:1", false));
        });
        Comprobar.Test("cambiar de tarea suelta el viaje", () =>
        {
            crew.Target("c:1", "Lila", 1L, 1L, fire, mine: true);
            crew.Arrive("c:1");
            Comprobar.Expect(crew.Target("c:1", "Lila", 1L, 1L, DartSet<FarmJob>.Of(new FarmJob[] { FarmJob.Water }), mine: true), Comprobar.IsNull);
            Comprobar.Expect(((DartMap<string, object>)(object)sent.Last), att("c:1", false));
        });
        Comprobar.Test("sin cofres va directo a la estación y ya atiende", () =>
        {
            crew.Chests = (long _1) => new DartList<long>();
            Comprobar.Expect(crew.Target("c:1", "Lila", 1L, 1L, fire, mine: true), 9L);
            Comprobar.Expect(sent, DartList<DartMap<string, object>>.Of(new DartMap<string, object>[] { att("c:1", true) }));
        });
        Comprobar.Test("las que no pasean atienden sin moverse, y sueltan al irse", () =>
        {
            crew.SyncRemote(DartList<(long Base, DartSet<FarmJob> Jobs, long Seed, string Who)>.Of(new (long Base, DartSet<FarmJob> Jobs, long Seed, string Who)[]
            {
                (Base: 1L, Jobs: fire, Seed: 7L, Who: "c:7"),
            }));
            Comprobar.Expect(sent, DartList<DartMap<string, object>>.Of(new DartMap<string, object>[] { att("c:7", true) }));
            Comprobar.Expect(crew.Remote, new DartMap<string, long> { { "c:7", 9L } });
            // Otra vez lo mismo: no repite.
            crew.SyncRemote(DartList<(long Base, DartSet<FarmJob> Jobs, long Seed, string Who)>.Of(new (long Base, DartSet<FarmJob> Jobs, long Seed, string Who)[]
            {
                (Base: 1L, Jobs: fire, Seed: 7L, Who: "c:7"),
            }));
            Comprobar.Expect(sent.Length, 1L);
            crew.SyncRemote(new DartList<(long Base, DartSet<FarmJob> Jobs, long Seed, string Who)>());
            Comprobar.Expect(((DartMap<string, object>)(object)sent.Last), att("c:7", false));
            Comprobar.Expect(crew.Remote, Comprobar.IsEmpty);
        });
        Comprobar.Test("clear suelta todo", () =>
        {
            crew.Target("c:1", "Lila", 1L, 1L, fire, mine: true);
            crew.Arrive("c:1");
            crew.SyncRemote(DartList<(long Base, DartSet<FarmJob> Jobs, long Seed, string Who)>.Of(new (long Base, DartSet<FarmJob> Jobs, long Seed, string Who)[]
            {
                (Base: 1L, Jobs: fire, Seed: 7L, Who: "c:7"),
            }));
            sent.Clear();
            crew.Clear();
            Comprobar.Expect(sent, Comprobar.UnorderedEquals(DartList<object>.Of(new object[] { att("c:1", false), att("c:7", false) })));
        });
    }
}
