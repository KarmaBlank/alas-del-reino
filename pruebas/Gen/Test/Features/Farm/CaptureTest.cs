// Traducido de test/features/farm/capture_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Farm;


public partial class CaptureTestFlat : AnimalGround
{

    public double FloorRadius(Vector3 d)
    {
        return 100.0;
    }

    public bool IsWater(Vector3 d)
    {
        return false;
    }
}
public static partial class CaptureTestLib
{

    public static void MainOf()
    {
        Comprobar.Group("especies", () =>
        {
            Comprobar.Test("seis, con producto, comida y cuerpo", () =>
            {
                Comprobar.Expect(FarmAnimals.All.Map((System.Func<FarmSpecies, string>)((FarmSpecies s) => s.Id)), DartList<string>.Of(new string[] { "gallina", "oveja", "cabra", "cerdo", "uro", "ciervo" }));
                foreach (var s in FarmAnimals.All)
                {
                    // El ciervo no da nada vivo (`fauna_por_planeta.md` §3).
                    if (DartString.IsNotEmpty(s.Product))
                    {
                        Comprobar.Expect(Items.IsKnown(s.Product), Comprobar.IsTrue, reason: s.Product);
                    }
                    Comprobar.Expect(Items.IsKnown(s.Item), Comprobar.IsTrue, reason: s.Item);
                    Comprobar.Expect(Items.Of(s.Item).Stack, 1L);
                    bool wild = (s == FarmAnimals.Aurochs) || (s == FarmAnimals.Deer);
                    if (!wild)
                    {
                        Comprobar.Expect(s.Def.Hits, 1L);
                    }
                    Comprobar.Expect(AnimalRig.Count(s.Def.Kind), Comprobar.GreaterThan(6L));
                    Comprobar.Expect(Animals.Of(s.Def.Kind), Comprobar.Same(s.Def));
                    // Los de corral no salen como caza; el uro y el ciervo sí (§3:
                    // los salvajes se capturan).
                    if ((s != FarmAnimals.Aurochs) && (s != FarmAnimals.Deer))
                    {
                        Comprobar.Expect(Animals.All.Contains(s.Def), Comprobar.IsFalse);
                    }
                }
                Comprobar.Expect(FarmAnimals.Hen.Eats("semilla_nabo_claro"), Comprobar.IsTrue);
                Comprobar.Expect(FarmAnimals.Hen.Eats("trigo_dorado"), Comprobar.IsTrue);
                Comprobar.Expect(FarmAnimals.Sheep.Eats("baya"), Comprobar.IsFalse);
                Comprobar.Expect(FarmAnimals.Pig.Eats("baya"), Comprobar.IsTrue);
                Comprobar.Expect(FarmAnimals.OfItem("animal_cabra"), FarmAnimals.Goat);
            });
            Comprobar.Test("las poses de granja no dan números raros", () =>
            {
                foreach (var s in FarmAnimals.All)
                {
                    var @out = D.Build(new DartList<PartPose>(), l1_ =>
                    {
                        for (long i = 0; i < AnimalRig.Count(s.Def.Kind); i++)
                        {
                            l1_.Add(new PartPose());
                        }
                    });
                    AnimalRig.Pose(s.Def, len: s.Def.Length, speed: 1.0, gait: 0.3, headDown: 0.5, alertness: 0.2, t: 3.0, @out: @out, sleep: 0.4);
                    foreach (var p in @out)
                    {
                        foreach (double v in DartList<double>.Of(new double[] { p.X, p.Y, p.Z, p.Sx, p.Sy, p.Sz }))
                        {
                            Comprobar.Expect(double.IsFinite(v), Comprobar.IsTrue);
                        }
                    }
                }
            });
        });
        Comprobar.Group("aparición", () =>
        {
            Comprobar.Test("determinista por celda, de su hábitat y con ids propios", () =>
            {
                long groups = 0;
                for (long i = 0; i < 200; i++)
                {
                    var c = new SurfaceCell(1L, i, 7L);
                    var a = FarmSpawner.SpawnsIn(42L, c, heightAboveSea: 20.0);
                    var b = FarmSpawner.SpawnsIn(42L, c, heightAboveSea: 20.0);
                    Comprobar.Expect(a.Map((FarmSpawn s) => s.Id), b.Map((FarmSpawn s) => s.Id));
                    if (a.IsNotEmpty)
                    {
                        groups++;
                    }
                    foreach (var s in a)
                    {
                        Comprobar.Expect(s.Species.Def.GroupMin <= a.Length && a.Length <= s.Species.Def.GroupMax, Comprobar.IsTrue);
                    }
                }
                // ~1 de cada 4 celdas.
                Comprobar.Expect(groups, Comprobar.InInclusiveRange(25L, 80L));
                // En el agua o la playa no hay.
                Comprobar.Expect(FarmSpawner.SpawnsIn(42L, new SurfaceCell(1L, 3L, 3L), heightAboveSea: -1.0), Comprobar.IsEmpty);
                Comprobar.Expect(FarmSpawner.SpawnsIn(42L, new SurfaceCell(1L, 3L, 3L), heightAboveSea: 1.0), Comprobar.IsEmpty);
            });
        });
        Comprobar.Group("atraer con comida", () =>
        {
            Comprobar.Test("empieza cerca y despacio, se renueva y se pierde", () =>
            {
                var l = new Lure();
                Comprobar.Expect(l.Step(0.1, 5.0, 0.0, true), Comprobar.IsFalse);
                // lejos
                Comprobar.Expect(l.Step(0.1, 3.0, 3.0, true), Comprobar.IsFalse);
                // corriendo
                Comprobar.Expect(l.Step(0.1, 3.0, 0.5, true), Comprobar.IsTrue);
                // A 8 u (más que keepReach) no se renueva: se acaba a los 30 s.
                for (double t = 0.0; t < 29L; t += 1L)
                {
                    l.Step(1.0, 8.0, 2.0, true);
                }
                Comprobar.Expect(l.Following, Comprobar.IsTrue);
                l.Step(2.0, 8.0, 2.0, true);
                Comprobar.Expect(l.Following, Comprobar.IsFalse);
                // Sin la comida en la mano, deja de seguir.
                l.Step(0.1, 2.0, 0.0, true);
                Comprobar.Expect(l.Step(0.1, 2.0, 0.0, false), Comprobar.IsFalse);
                // Muy lejos, también.
                l.Step(0.1, 2.0, 0.0, true);
                Comprobar.Expect(l.Step(0.1, 11.0, 0.0, true), Comprobar.IsFalse);
            });
            Comprobar.Test("el animal sigue al que lo atrae y no huye", () =>
            {
                var a = new AnimalAgent(id: 1L, def: Animals.Sheep, home: Vector3.Create(0.0, 100.0, 0.0), size: 1.0, seed: 3L);
                a.Lead = Vector3.Create(2.0, 100.0, 0.0);
                for (long i = 0; i < 300; i++)
                {
                    a.Step((double)1L / 30L, Vector3.Create(2.0, 100.0, 0.2), 4.0, new CaptureTestFlat());
                }
                Comprobar.Expect(a.State, Comprobar.IsNot(AnimalState.Flee));
                Comprobar.Expect(a.Position.DistanceTo(Vector3.Create(2.0, 100.0, 0.0)), Comprobar.LessThan(1.2));
            });
        });
        Comprobar.Group("dardo de sueño", () =>
        {
            Comprobar.Test("vuela recto, toca y duerme 45 s", () =>
            {
                var d = new SleepDart(new Vector3(default(Vector3.CtorZero)), Vector3.Create(1.0, 0.0, 0.0));
                long? hit = default;
                for (long i = 0; i < 60 && (hit is null); i++)
                {
                    hit = d.Advance((double)1L / 60L, (Vector3 p) => (p.X > 3L) ? (long?)(7L) : (long?)(null));
                }
                Comprobar.Expect(hit, 7L);
                Comprobar.Expect(d.Done, Comprobar.IsTrue);
                var miss = new SleepDart(new Vector3(default(Vector3.CtorZero)), Vector3.Create(0.0, 0.0, 1.0));
                for (long i = 0; i < 120; i++)
                {
                    Comprobar.Expect(miss.Advance((double)1L / 60L, (Vector3 _1) => null), Comprobar.IsNull);
                }
                Comprobar.Expect(miss.Done, Comprobar.IsTrue);
                Comprobar.Expect(miss.Position.Z, Comprobar.CloseTo(SleepDart.Range, 0.31));
            });
            Comprobar.Test("dormido no huye y despierta pasado el tiempo", () =>
            {
                var a = new AnimalAgent(id: 1L, def: Animals.Hen, home: Vector3.Create(0.0, 100.0, 0.0), size: 1.0, seed: 3L);
                a.Drowsy = SleepDart.SleepSec;
                for (long i = 0; i < 30L * 40L; i++)
                {
                    a.Step((double)1L / 30L, Vector3.Create(0.3, 100.0, 0.0), 3.0, new CaptureTestFlat());
                }
                Comprobar.Expect(a.State, AnimalState.Sleep);
                for (long i = 0; i < 30L * 8L; i++)
                {
                    a.Step((double)1L / 30L, Vector3.Create(30.0, 100.0, 0.0), 0.0, new CaptureTestFlat());
                }
                Comprobar.Expect(a.Drowsy, 0L);
                Comprobar.Expect(a.State, Comprobar.IsNot(AnimalState.Sleep));
            });
        });
        Comprobar.Group("jaula", () =>
        {
            Comprobar.Test("tiempos y lo que atrapa según el hábitat", () =>
            {
                Comprobar.Expect(CageRules.Ready(0.0, 359.0), Comprobar.IsFalse);
                Comprobar.Expect(CageRules.Ready(0.0, 360.0), Comprobar.IsTrue);
                Comprobar.Expect(CageRules.Ready(0.0, 700.0, nearBase: true), Comprobar.IsFalse);
                Comprobar.Expect(CageRules.CatchOf(1L, 0.0, AnimalHabitat.Beach), Comprobar.IsNull);
                Comprobar.Expect(CageRules.CatchOf(1L, 0.0, null), Comprobar.IsNull);
                Comprobar.Expect(FarmAnimals.Sheep.Def.Habitats, Comprobar.Contains(AnimalHabitat.Meadow));
                var m = CageRules.CatchOf(5L, 10.0, AnimalHabitat.Meadow);
                Comprobar.Expect(m.Def.Habitats, Comprobar.Contains(AnimalHabitat.Meadow));
                Comprobar.Expect(CageRules.CatchOf(5L, 10.0, AnimalHabitat.Meadow), m);
            });
        });
        Comprobar.Group("autoridad", () =>
        {
            FarmState state = default;
            FarmAuthority host = default;
            Comprobar.SetUp(() =>
            {
                state = new FarmState();
                host = new FarmAuthority(state, (() => new BuildState()));
            });
            Comprobar.Test("cazar da el botín una vez y vuelve a nacer a los 900 s", () =>
            {
                var c = host.Decide(new DartMap<string, object> { { "k", "cazar" }, { "i", 99L }, { "sp", "oveja" } }, now: 10.0, who: "yo");
                var fx = state.Apply(c, me: "yo");
                Comprobar.Expect(fx.Gained, new DartMap<string, long> { { "carne", 2L }, { "lana", 2L } });
                Comprobar.Expect(state.Alive(99L, 500.0), Comprobar.IsFalse);
                Comprobar.Expect(host.Decide(new DartMap<string, object> { { "k", "cazar" }, { "i", 99L }, { "sp", "oveja" } }, now: 20.0, who: "otro"), Comprobar.IsNull);
                Comprobar.Expect(state.Alive(99L, 910.0), Comprobar.IsTrue);
            });
            Comprobar.Test("cargar uno dormido lo pone en la mano", () =>
            {
                var fx = state.Apply(host.Decide(new DartMap<string, object> { { "k", "cargar" }, { "i", 5L }, { "sp", "gallina" } }, now: 1.0, who: "yo"), me: "yo");
                Comprobar.Expect(fx.Gained, new DartMap<string, long> { { "animal_gallina", 1L } });
            });
            Comprobar.Test("jaula: armar, esperar, vaciar y levantar", () =>
            {
                var a = host.Decide(new DartMap<string, object> { { "k", "armar" }, { "p", DartList<long>.Of(new long[] { 0L, 100L, 0L }) } }, now: 0.0, who: "yo");
                Comprobar.Expect(state.Apply(a, me: "yo").Spent, new DartMap<string, long> { { "jaula", 1L } });
                long id = D.L(state.Cages.Keys.Single);
                var req = new DartMap<string, object> { { "k", "vaciar" }, { "i", id }, { "hab", AnimalHabitat.Meadow.Index } };
                Comprobar.Expect(host.Decide(req, now: 100.0, who: "yo"), Comprobar.IsNull);
                var v = host.Decide(req, now: 400.0, who: "yo");
                var fx = state.Apply(v, me: "yo");
                Comprobar.Expect(((string)(object)fx.Gained.Keys.Single), Comprobar.StartsWith("animal_"));
                // Se rearma: hasta otros 360 s.
                Comprobar.Expect(host.Decide(req, now: 500.0, who: "yo"), Comprobar.IsNull);
                // En la playa no atrapa nada.
                Comprobar.Expect(host.Decide(D.Build(new DartMap<string, object>(), l2_ =>
                {
                    l2_.AddAll(req);
                    l2_["hab"] = AnimalHabitat.Beach.Index;
                }), now: 2000.0, who: "yo"), Comprobar.IsNull);
                var l = host.Decide(new DartMap<string, object> { { "k", "levantar" }, { "i", id } }, now: 600.0, who: "yo");
                Comprobar.Expect(state.Apply(l, me: "yo").Gained, new DartMap<string, long> { { "jaula", 1L } });
                Comprobar.Expect(state.Cages, Comprobar.IsEmpty);
            });
            Comprobar.Test("tope de 12 jaulas y JSON de ida y vuelta", () =>
            {
                for (long i = 0; i < 14; i++)
                {
                    var c = host.Decide(new DartMap<string, object> { { "k", "armar" }, { "p", DartList<long>.Of(new long[] { i, 100L, 0L }) } }, now: (double)i, who: "yo");
                    if (c is not null)
                    {
                        state.Apply(c);
                    }
                }
                Comprobar.Expect(state.Cages.Length, CageRules.MaxPerWorld);
                state.Apply(host.Decide(new DartMap<string, object> { { "k", "cazar" }, { "i", 3L }, { "sp", "cerdo" } }, now: 0.0, who: "yo"));
                var copy = new FarmState();
                copy.LoadJson(state.ToJson());
                Comprobar.Expect(D.S(copy.ToJson()), D.S(state.ToJson()));
                Comprobar.Expect(copy.NextId, state.NextId);
            });
        });
    }
}
