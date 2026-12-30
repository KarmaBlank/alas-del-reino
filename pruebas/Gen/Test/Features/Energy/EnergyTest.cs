// Traducido de test/features/energy/energy_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Energy;
using Inventory = global::Worldloom.Features.Inventory.Domain.Inventory;
using Pieces = global::Worldloom.Features.Building.Domain.Pieces;


/// <summary>Un lado de la partida: su estado y quien decide.</summary>
public partial class EnergyTestSide
{
    public readonly BuildState Build;
    public readonly EnergyState State;
    public EnergyAuthority Auth;
    public long Purse = 0;
    public long Crystals = 0;

    public EnergyTestSide(BuildState build)
    {
        this.Build = build;
        this.State = new EnergyState();
        Auth = new EnergyAuthority(State, Build);
    }

    public void Force(long id, long have = 1)
    {
        Run(Auth.Handle(new DartMap<string, object> { { "k", "ene_forzar" }, { "i", id }, { "j", "0" }, { "n", have } }));
    }

    public void Run(DartList<DartMap<string, object>> changes)
    {
        foreach (var c in changes)
        {
            (long Crystals, long Gained, long Spent) fx = State.Apply(c, Build, me: "0");
            Purse += fx.Gained - fx.Spent;
            Crystals += fx.Crystals;
        }
    }

    public void Tie(long a, long b, long have = 99)
    {
        Run(Auth.Handle(new DartMap<string, object> { { "k", "ene_hilo" }, { "a", a }, { "b", b }, { "j", "0" }, { "n", have } }));
    }

    public void Measure(double mill = 6.0, bool working = true)
    {
        State.Measure(Build, supplyOf: (long _1, EnergyRole _2) => mill, working: (long _1, EnergyRole _2) => working);
    }
}
public static partial class EnergyTestLib
{
    public const long _mill = 10;
    public const long _post = 11;
    public const long _drill = 12;
    public const long _chest = 13;
    public const long _kiln = 14;

    public static BuildState _world()
    {
        var b = new BuildState();
        b.Bases[1L] = new BuildBase(1L, Vector3.Create(0.0, 12500.0, 0.0), Vector3.Create(0.0, 1.0, 0.0), "Taller");
        return b;
    }

    public static void _put(BuildState b, long id, string type, double x, double z = 0.0, long @base = 1)
    {
        b.Pieces[id] = new PieceRecord(id: id, @base: @base, type: type, x: x, z: z, h: 0.0, yaw: 0.0, author: "0", born: 0.0);
        if (type == Pieces.Cofre)
        {
            b.Chests[id] = new Inventory(size: 8L);
        }
    }

    public static EnergyTestSide _line()
    {
        var b = EnergyTestLib._world();
        EnergyTestLib._put(b, EnergyTestLib._mill, Pieces.Molino, 0.0);
        EnergyTestLib._put(b, EnergyTestLib._post, Pieces.PosteHilo, 12.0);
        EnergyTestLib._put(b, EnergyTestLib._drill, Pieces.Taladro, 20.0);
        EnergyTestLib._put(b, EnergyTestLib._chest, Pieces.Cofre, 22.0);
        EnergyTestLib._put(b, EnergyTestLib._kiln, Pieces.Horno, 24.0);
        return new EnergyTestSide(b);
    }

    public static void MainOf()
    {
        Comprobar.Test("cada pieza sabe su papel; la leñera y el cofre no se conectan", () =>
        {
            Comprobar.Expect(EnergyRules.RoleOf(Pieces.Molino), EnergyRole.Mill);
            Comprobar.Expect(EnergyRules.RoleOf(Pieces.Horno), EnergyRole.Station);
            Comprobar.Expect(EnergyRules.RoleOf(Pieces.Lenera), Comprobar.IsNull);
            Comprobar.Expect(EnergyRules.RoleOf(Pieces.Cofre), Comprobar.IsNull);
        });
        Comprobar.Test("el molino da según el sitio y los vecinos, nunca según el clima", () =>
        {
            Comprobar.Expect(EnergyRules.MillOutput(0.0), 3L);
            Comprobar.Expect(EnergyRules.MillOutput(40.0), EnergyRules.MillMax);
            Comprobar.Expect(EnergyRules.MillOutput(-40.0), 1L);
            Comprobar.Expect(EnergyRules.MillOutput(0.0, coast: true), 4.5);
            Comprobar.Expect(EnergyRules.MillOutput(5.0), Comprobar.GreaterThan(EnergyRules.MillOutput(0.0)));
            Comprobar.Expect(EnergyRules.MillOutput(0.0, neighbours: 1L), 2.5);
            Comprobar.Expect(EnergyRules.MillOutput(40.0, neighbours: 9L), 2.5);
            Comprobar.Expect(EnergyRules.MovingMill(raft: false), 6L);
            Comprobar.Expect(EnergyRules.MovingMill(raft: true), 4L);
            Comprobar.Expect(EnergyRules.WheelOutput(0.0), 0L);
            Comprobar.Expect(EnergyRules.WheelOutput(0.9), EnergyRules.WheelMax);
        });
        Comprobar.Test("atar une en una red y cuesta hilo; atar otra vez lo devuelve", () =>
        {
            var s = EnergyTestLib._line();
            s.Tie(EnergyTestLib._mill, EnergyTestLib._post);
            Comprobar.Expect(s.Purse, -2L);
            // 12 u, uno cada 6
            s.Tie(EnergyTestLib._post, EnergyTestLib._drill);
            s.Measure();
            Comprobar.Expect(s.State.Nets.Length, 1L);
            Comprobar.Expect(s.State.NetOf(EnergyTestLib._mill), Comprobar.Same(s.State.NetOf(EnergyTestLib._drill)));
            s.Tie(EnergyTestLib._mill, EnergyTestLib._post);
            Comprobar.Expect(s.Purse, -2L);
            s.Measure();
            Comprobar.Expect(s.State.ForceOf(EnergyTestLib._drill), 0L);
        });
        Comprobar.Test("no se ata lejos, sin hilo, a un cofre ni de más", () =>
        {
            var s = EnergyTestLib._line();
            s.Tie(EnergyTestLib._mill, EnergyTestLib._drill);
            // 20 u
            s.Tie(EnergyTestLib._mill, EnergyTestLib._chest);
            s.Tie(EnergyTestLib._mill, EnergyTestLib._post, have: 1L);
            Comprobar.Expect(s.State.Links, Comprobar.IsEmpty);
            Comprobar.Expect(s.State.TieProblem(s.Build, EnergyTestLib._mill, EnergyTestLib._drill), Comprobar.Contains("poste"));
            for (long i = 0; i < 6; i++)
            {
                EnergyTestLib._put(s.Build, 100 + i, Pieces.PosteHilo, i * 1.0, z: 3.0);
                s.Tie(EnergyTestLib._mill, 100 + i);
            }
            Comprobar.Expect(s.State.TiesOf(EnergyTestLib._mill), 4L);
        });
        Comprobar.Test("lo que viaja no se ata a lo que está quieto", () =>
        {
            var s = EnergyTestLib._line();
            s.Build.Bases[2L] = new BuildBase(2L, Vector3.Create(0.0, 12500.0, 3.0), Vector3.Create(0.0, 1.0, 0.0), "Lomo", carrier: "titan");
            EnergyTestLib._put(s.Build, 50L, Pieces.PosteHilo, 0.0, @base: 2L);
            Comprobar.Expect(s.State.TieProblem(s.Build, EnergyTestLib._mill, 50L), Comprobar.Contains("se mueve"));
        });
        Comprobar.Test("la torre pide 6 pulsos mientras sube y terminada da 12", () =>
        {
            var b = EnergyTestLib._world();
            EnergyTestLib._put(b, EnergyTestLib._mill, Pieces.Molino, 0.0);
            EnergyTestLib._put(b, EnergyTestLib._drill, Pieces.CorazonTorre, 6.0);
            var s = new EnergyTestSide(b);
            s.Tie(EnergyTestLib._mill, EnergyTestLib._drill);
            void measure(double tower, bool rising = true)
            {
                s.State.Measure(b, supplyOf: (long _1, EnergyRole r) => (r == EnergyRole.Tower) ? tower : 3.0, working: (long _1, EnergyRole _2) => rising);
            }
            measure(0.0);
            Comprobar.Expect(s.State.NetOf(EnergyTestLib._drill).Demand, WorksRules.Demand);
            Comprobar.Expect(s.State.ForceOf(EnergyTestLib._drill), 0.5);
            measure(0.0, rising: false);
            Comprobar.Expect(s.State.NetOf(EnergyTestLib._drill).Demand, 0L);
            measure(WorksRules.Output);
            Comprobar.Expect(s.State.NetOf(EnergyTestLib._drill).Supply, 15L);
            Comprobar.Expect(s.State.NetOf(EnergyTestLib._drill).Demand, 0L);
        });
        Comprobar.Test("poca energía frena en proporción y nunca corta", () =>
        {
            var s = EnergyTestLib._line();
            s.Tie(EnergyTestLib._mill, EnergyTestLib._post);
            s.Tie(EnergyTestLib._post, EnergyTestLib._drill);
            s.Tie(EnergyTestLib._drill, EnergyTestLib._kiln);
            s.Measure(mill: 1.5);
            // piden 2 + 1
            Comprobar.Expect(s.State.ForceOf(EnergyTestLib._drill), Comprobar.CloseTo(0.5, 1e-9));
            s.Measure(mill: 6.0);
            Comprobar.Expect(s.State.ForceOf(EnergyTestLib._drill), 1L);
            s.Measure(mill: 1.5, working: false);
            Comprobar.Expect(s.State.ForceOf(EnergyTestLib._drill), 1L);
            // nadie pide: sobra
        });
        Comprobar.Test("las redes se numeran solo al atar o desatar", () =>
        {
            var s = EnergyTestLib._line();
            s.Tie(EnergyTestLib._mill, EnergyTestLib._post);
            for (long i = 0; i < 50; i++)
            {
                s.Measure();
            }
            long n = s.State.Numberings;
            s.Measure();
            Comprobar.Expect(s.State.Numberings, n);
            s.Tie(EnergyTestLib._post, EnergyTestLib._drill);
            s.Measure();
            Comprobar.Expect(s.State.Numberings, n + 1);
        });
        Comprobar.Test("el taladro llena el cofre a su ritmo y espera si no hay lugar", () =>
        {
            foreach (long hz in DartList<long>.Unmodifiable(new long[] { 30L, 60L, 144L }))
            {
                var s2 = EnergyTestLib._line();
                s2.Tie(EnergyTestLib._mill, EnergyTestLib._post);
                s2.Tie(EnergyTestLib._post, EnergyTestLib._drill);
                s2.Measure();
                for (long i = 0; i < 61 * hz; i++)
                {
                    s2.Run(s2.Auth.Drill((double)1 / hz, (long _1) => "mena_hierro"));
                }
                Comprobar.Expect(s2.Build.Chests[EnergyTestLib._chest].Count("mena_hierro"), 5L, reason: $"{hz}");
            }
            var s = EnergyTestLib._line();
            s.Tie(EnergyTestLib._mill, EnergyTestLib._post);
            s.Tie(EnergyTestLib._post, EnergyTestLib._drill);
            s.Measure();
            s.Build.Chests.Clear();
            for (long i = 0; i < 100; i++)
            {
                s.Run(s.Auth.Drill(1.0, (long _1) => "mena_hierro"));
            }
            Comprobar.Expect(s.Auth.Progress.Get(EnergyTestLib._drill), 1L);
            Comprobar.Expect(s.Auth.ChestFor(EnergyTestLib._drill, "mena_hierro"), Comprobar.IsNull);
        });
        Comprobar.Test("un horno con hilo trabaja sin que nadie lo atienda", () =>
        {
            var s = EnergyTestLib._line();
            var st = new StationState();
            var a = new StationAuthority(st, s.Build);
            void run(DartList<DartMap<string, object>> cs)
            {
                foreach (var c in cs)
                {
                    st.Apply(c, s.Build, me: "0");
                }
            }
            var o1_ = s.Build.Chests[EnergyTestLib._chest];
            o1_.Add("mena_cobre", 4L);
            o1_.Add("carbon", 6L);
            run(a.Handle(new DartMap<string, object>
            {
                { "k", "est_pedir" },
                { "i", EnergyTestLib._kiln },
                { "r", "lingote_cobre" },
                { "n", 1L },
                { "m", 2L },
                { "j", "0" },
            }));
            for (long i = 0; i < 60; i++)
            {
                run(a.Tick(1.0));
            }
            Comprobar.Expect(s.Build.Chests[EnergyTestLib._chest].Count("lingote_cobre"), 0L);
            st.Queues[EnergyTestLib._kiln].Power = 1.0;
            for (long i = 0; i < 60; i++)
            {
                run(a.Tick(1.0));
            }
            Comprobar.Expect(s.Build.Chests[EnergyTestLib._chest].Count("lingote_cobre"), 2L);
        });
        Comprobar.Group("forzar", () =>
        {
            EnergyTestSide forced()
            {
                var s = EnergyTestLib._line();
                s.Tie(EnergyTestLib._mill, EnergyTestLib._post);
                s.Tie(EnergyTestLib._post, EnergyTestLib._drill);
                s.Tie(EnergyTestLib._drill, EnergyTestLib._kiln);
                s.Force(EnergyTestLib._drill);
                return s;
            }
            Comprobar.Test("el doble de rápido por el triple de pulsos", () =>
            {
                var s = forced();
                Comprobar.Expect(s.Crystals, -1L);
                s.Measure(working: true);
                Comprobar.Expect(s.State.NetOf(EnergyTestLib._drill).Demand, 6L + 1L);
                // Sin que falte: 10 por minuto en vez de 5.
                s.State.Links.Remove(EnergyState.KeyOf(EnergyTestLib._drill, EnergyTestLib._kiln));
                s.State.Revision++;
                s.Measure();
                Comprobar.Expect(s.State.SpeedOf(EnergyTestLib._drill), 2L);
                for (long i = 0; i < 60L * 60L; i++)
                {
                    s.Run(s.Auth.Drill((double)1L / 60L, (long _1) => "mena_cobre"));
                }
                Comprobar.Expect(s.Build.Chests[EnergyTestLib._chest].Count("mena_cobre"), Comprobar.InInclusiveRange(9L, 10L));
            });
            Comprobar.Test("si no alcanza, frena a todos por igual", () =>
            {
                var s = forced();
                s.Force(EnergyTestLib._kiln);
                s.Measure(mill: 4.5);
                Comprobar.Expect(s.State.NetOf(EnergyTestLib._kiln).Demand, 9L);
                Comprobar.Expect(s.State.ForceOf(EnergyTestLib._kiln), 0.5);
                Comprobar.Expect(s.State.SpeedOf(EnergyTestLib._drill), 1L);
            });
            Comprobar.Test("avisa cuánto le faltaría a la red", () =>
            {
                var s = EnergyTestLib._line();
                s.Tie(EnergyTestLib._mill, EnergyTestLib._post);
                s.Tie(EnergyTestLib._post, EnergyTestLib._drill);
                s.Tie(EnergyTestLib._drill, EnergyTestLib._kiln);
                s.Measure(mill: 4.5);
                // piden 3
                double gap(bool w)
                {
                    return s.State.MissingIfForced(EnergyTestLib._drill, EnergyRole.Drill, working: w);
                }
                Comprobar.Expect(gap(true), 2.5);
                s.Measure(mill: 7.0);
                Comprobar.Expect(gap(true), 0L);
                s.Measure(mill: 7.0, working: false);
                Comprobar.Expect(gap(false), -1L);
            });
            Comprobar.Test("una estación forzada pasa del tope de siempre", () =>
            {
                var q = new StationQueue(EnergyTestLib._kiln);
                q.Power = 2.0;
                Comprobar.Expect(q.Speed, 2L);
                q.Workers.AddAll(DartList<string>.Of(new string[] { "p0", "p1", "p2" }));
                Comprobar.Expect(q.Speed, 3L);
                q.Power = 1.0;
                Comprobar.Expect(q.Speed, 2L);
            });
            Comprobar.Test("otra vez saca el cristal; sin hilo, sin cristal o en un poste no", () =>
            {
                var s = forced();
                s.Force(EnergyTestLib._drill);
                Comprobar.Expect(s.Crystals, 0L);
                Comprobar.Expect(s.State.Forced, Comprobar.IsEmpty);
                s.Force(EnergyTestLib._kiln, have: 0L);
                s.Force(EnergyTestLib._post);
                s.Force(EnergyTestLib._mill);
                var alone = EnergyTestLib._line();
                alone.Force(EnergyTestLib._drill);
                Comprobar.Expect(D.Build(new DartList<long>(), l2_ =>
                {
                    l2_.AddAll(s.State.Forced.Keys);
                    l2_.AddAll(alone.State.Forced.Keys);
                }), Comprobar.IsEmpty);
            });
            Comprobar.Test("desarmar devuelve el cristal; se guarda y se carga", () =>
            {
                var s = forced();
                var back = new EnergyState();
                back.LoadJson(s.State.ToJson());
                Comprobar.Expect(back.Forced, new DartMap<long, string> { { EnergyTestLib._drill, "0" } });
                s.Build.Pieces.Remove(EnergyTestLib._drill);
                s.Run(s.Auth.Prune((string _1) => true));
                Comprobar.Expect(s.Crystals, 0L);
                Comprobar.Expect(s.State.Forced, Comprobar.IsEmpty);
            });
        });
        Comprobar.Test("el poste de hierro aguanta 10 hilos y llega a 30 u", () =>
        {
            var s = new EnergyTestSide(EnergyTestLib._world());
            EnergyTestLib._put(s.Build, 1L, Pieces.PosteHierro, 0.0);
            EnergyTestLib._put(s.Build, 2L, Pieces.PosteHilo, 29.0);
            EnergyTestLib._put(s.Build, 3L, Pieces.PosteHilo, -31.0);
            EnergyTestLib._put(s.Build, 4L, Pieces.PosteHilo, 29.0, z: 19.0);
            s.Tie(1L, 2L);
            Comprobar.Expect(s.Purse, -5L);
            Comprobar.Expect(s.State.TieProblem(s.Build, 1L, 3L), Comprobar.Contains("lejos"));
            Comprobar.Expect(s.State.TieProblem(s.Build, 2L, 4L), Comprobar.Contains("lejos"));
            for (long i = 0; i < 12; i++)
            {
                EnergyTestLib._put(s.Build, 100 + i, Pieces.PosteHilo, i * 1.0, z: 3.0);
                s.Tie(1L, 100 + i);
            }
            Comprobar.Expect(s.State.TiesOf(1L), 10L);
            // Tenso: a 30 u no toca el suelo.
            Comprobar.Expect(EnergyRules.SagOf(30.0, tight: true), Comprobar.LessThan(1.6));
        });
        Comprobar.Test("desarmar una pieza devuelve sus hilos", () =>
        {
            var s = EnergyTestLib._line();
            s.Tie(EnergyTestLib._mill, EnergyTestLib._post);
            s.Tie(EnergyTestLib._post, EnergyTestLib._drill);
            long spent = s.Purse;
            s.Build.Pieces.Remove(EnergyTestLib._post);
            s.Run(s.Auth.Prune((string _1) => true));
            Comprobar.Expect(spent, Comprobar.LessThan(0L));
            Comprobar.Expect(s.Purse, 0L);
            Comprobar.Expect(s.State.Links, Comprobar.IsEmpty);
            Comprobar.Expect(s.Auth.Prune((string _1) => true), Comprobar.IsEmpty);
        });
        Comprobar.Test("dos PCs con los mismos cambios quedan iguales; se guarda y carga", () =>
        {
            var host = EnergyTestLib._line();
            var guest = EnergyTestLib._line();
            foreach (var it3_ in DartList<(long, long)>.Unmodifiable(new (long, long)[]
            {
                (EnergyTestLib._mill, EnergyTestLib._post),
                (EnergyTestLib._post, EnergyTestLib._drill),
            }))
            {
                long a = it3_.Item1;
                long b = it3_.Item2;
                var cs = host.Auth.Handle(new DartMap<string, object> { { "k", "ene_hilo" }, { "a", a }, { "b", b }, { "j", "0" }, { "n", 9L } });
                host.Run(cs);
                guest.Run(cs);
                guest.Run(cs);
                // repetido: no cuenta dos veces
            }
            Comprobar.Expect(guest.State.ToJson(), host.State.ToJson());
            var dir = DartDirectory.SystemTemp.CreateTempSync("energia");
            Comprobar.AddTearDown(() => { dir.DeleteSync(recursive: true); });
            var store = new EnergyStore(root: dir);
            store.Save(7L, host.State.ToJson());
            var again = new EnergyState();
            again.LoadJson(store.Load(7L));
            Comprobar.Expect(again.Links.Keys, host.State.Links.Keys);
            Comprobar.Expect(store.Load(8L), Comprobar.IsNull);
        });
        Comprobar.Test("200 máquinas y 400 hilos: menos de 0,3 ms por revisión", () =>
        {
            var b = EnergyTestLib._world();
            var st = new EnergyState();
            for (long i = 0; i < 200; i++)
            {
                EnergyTestLib._put(b, i, ((D.Mod(i, 5)) == 0) ? Pieces.Molino : Pieces.Taladro, i * 1.0);
            }
            for (long i = 0; i < 400; i++)
            {
                var l = new EnergyLink(D.Mod(i, 199), (D.Mod(i, 199)) + 1 + ((i >= 199) ? 1L : 0L), 1L, "0");
                st.Links[l.Key] = l;
            }
            st.Revision++;
            void once()
            {
                st.Measure(b, supplyOf: (long _1, EnergyRole _2) => 3.0, working: (long _1, EnergyRole _2) => true);
            }
            for (long i = 0; i < 400; i++)
            {
                once();
            }
            var sw = new DartStopwatch();
            sw.Start();
            for (long i = 0; i < 400; i++)
            {
                once();
            }
            Comprobar.Expect((double)sw.ElapsedMicroseconds / 400, Comprobar.LessThan(300L));
        });
        Comprobar.Test("lo que piden las piezas y el hilo existe en el juego", () =>
        {
            foreach (var id in DartList<string>.Unmodifiable(new string[]
            {
                Pieces.Molino,
                Pieces.RuedaAgua,
                Pieces.PosteHilo,
                Pieces.Taladro,
            }))
            {
                foreach (var item in Pieces.Of(id).Cost.Keys)
                {
                    Comprobar.Expect(Items.All.Any((ItemDef i) => i.Id == item), Comprobar.IsTrue, reason: item);
                }
            }
            var r = Recipes.ById(EnergyItems.Hilo);
            Comprobar.Expect(r.Station, StationOfRecipes.Loom);
            foreach (var item in r.Ingredients.Keys)
            {
                Comprobar.Expect(Items.All.Any((ItemDef i) => i.Id == item), Comprobar.IsTrue, reason: item);
            }
        });
        Comprobar.Test("guardar luego no pisa un guardado más nuevo", async () =>
        {
            var dir = DartDirectory.SystemTemp.CreateTempSync("energia");
            Comprobar.AddTearDown(() => { dir.DeleteSync(recursive: true); });
            var store = new EnergyStore(root: dir);
            await store.SaveLater(7L, new DartMap<string, object> { { "v", 1L } });
            Comprobar.Expect(store.Load(7L), new DartMap<string, long> { { "v", 1L } });
            var late = store.SaveLater(7L, new DartMap<string, object> { { "v", 2L } });
            store.Save(7L, new DartMap<string, object> { { "v", 3L } });
            await late;
            Comprobar.Expect(store.Load(7L), new DartMap<string, long> { { "v", 3L } });
            Comprobar.Expect(D.WhereType<DartFile>(dir.ListSync(recursive: true)), Comprobar.HasLength(1L));
        });
        Comprobar.Group("la caldera (§3)", () =>
        {
            const long boiler = 20;
            EnergyTestSide side()
            {
                var s = EnergyTestLib._line();
                EnergyTestLib._put(s.Build, boiler, Pieces.Caldera, 8.0);
                s.Tie(boiler, EnergyTestLib._post);
                s.Tie(EnergyTestLib._post, EnergyTestLib._drill);
                return s;
            }
            // Como en el juego: cuatro revisiones por segundo.
            void run(EnergyTestSide s, double seconds, bool working = true, double mill = 0.0)
            {
                for (double t = 0.0; t < seconds; t += 0.25)
                {
                    s.Measure(mill: mill, working: working);
                    s.Run(s.Auth.Stoke());
                    s.State.Burn(0.25);
                }
                s.Measure(mill: mill, working: working);
            }
            Comprobar.Test("sin fuego no da; con leña a mano da 4", () =>
            {
                var s = side();
                s.Measure();
                Comprobar.Expect(s.State.ForceOf(EnergyTestLib._drill), 0L);
                s.Run(s.Auth.Handle(new DartMap<string, object>
                {
                    { "k", "ene_echa" },
                    { "i", boiler },
                    { "o", "madera" },
                    { "n", 3L },
                    { "j", "0" },
                }));
                s.Measure();
                Comprobar.Expect(s.State.Fires.Get(boiler), 60L);
                Comprobar.Expect(s.State.NetOf(EnergyTestLib._drill).Supply, 4L);
                Comprobar.Expect(s.State.ForceOf(EnergyTestLib._drill), 1L);
            });
            Comprobar.Test("quema solo lo que se usa, y nada si nadie pide", () =>
            {
                var s = side();
                s.State.Fires[boiler] = 100.0;
                run(s, 40.0, working: false);
                Comprobar.Expect(s.State.Fires.Get(boiler), 100L);
                run(s, 40.0);
                // el taladro pide 2 de 4: a medio fuego
                Comprobar.Expect(s.State.Fires.Get(boiler), Comprobar.CloseTo(80L, 0.5));
            });
            Comprobar.Test("lo gratis va primero", () =>
            {
                var s = side();
                s.Tie(EnergyTestLib._mill, EnergyTestLib._post);
                s.State.Fires[boiler] = 100.0;
                run(s, 40.0, mill: 6.0);
                Comprobar.Expect(s.State.Fires.Get(boiler), 100L);
            });
            Comprobar.Test("sola toma carbón del cofre de al lado y no la madera", () =>
            {
                var s = side();
                EnergyTestLib._put(s.Build, 21L, Pieces.Cofre, 9.0);
                var o4_ = s.Build.Chests[21L];
                o4_.Add("madera", 9L);
                o4_.Add("carbon_mineral", 2L);
                run(s, 50.0);
                Comprobar.Expect(s.Build.Chests[21L].Count("madera"), 9L);
                Comprobar.Expect(s.Build.Chests[21L].Count("carbon_mineral"), 1L);
                Comprobar.Expect(s.State.ForceOf(EnergyTestLib._drill), 1L);
                run(s, 120.0);
                Comprobar.Expect(s.Build.Chests[21L].Count("carbon_mineral"), 0L);
                Comprobar.Expect(s.State.ForceOf(EnergyTestLib._drill), 0L);
            });
            Comprobar.Test("dos calderas no se llevan el mismo carbón", () =>
            {
                var s = side();
                EnergyTestLib._put(s.Build, 22L, Pieces.Caldera, 10.0);
                EnergyTestLib._put(s.Build, 21L, Pieces.Cofre, 9.0);
                s.Tie(22L, EnergyTestLib._post);
                s.Measure();
                s.Build.Chests[21L].Add("carbon_mineral", 1L);
                s.Run(s.Auth.Stoke());
                Comprobar.Expect(s.State.Fires.Values.Where((double f) => f > 0L), Comprobar.HasLength(1L));
                Comprobar.Expect(s.Build.Chests[21L].Count("carbon_mineral"), 0L);
            });
            Comprobar.Test("no se pasa de llena, se guarda y se olvida al desarmar", () =>
            {
                var s = side();
                for (long i = 0; i < 9; i++)
                {
                    s.Run(s.Auth.Handle(new DartMap<string, object>
                    {
                        { "k", "ene_echa" },
                        { "i", boiler },
                        { "o", "madera" },
                        { "n", 9L },
                        { "j", "0" },
                    }));
                }
                Comprobar.Expect(s.State.Fires.Get(boiler), EnergyRules.FireMax);
                var again = new EnergyState();
                again.LoadJson(s.State.ToJson());
                Comprobar.Expect(again.Fires, s.State.Fires);
                s.Build.Pieces.Remove(boiler);
                s.Run(s.Auth.Stoke());
                Comprobar.Expect(s.State.Fires, Comprobar.IsEmpty);
            });
        });
    }
}
