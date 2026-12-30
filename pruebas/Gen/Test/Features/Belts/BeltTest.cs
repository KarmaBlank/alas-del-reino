// Traducido de test/features/belts/belt_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Belts;
using Inventory = global::Worldloom.Features.Inventory.Domain.Inventory;
using Pieces = global::Worldloom.Features.Building.Domain.Pieces;


public partial class Line
{
    public readonly BuildState Build = new BuildState();
    public readonly BeltState State = new BeltState();
    private BeltAuthority AuthLate;
    private bool AuthLateSet;
    public BeltAuthority Auth
    {
        get
        {
            if (!AuthLateSet) { AuthLate = new BeltAuthority(State, Build); AuthLateSet = true; }
            return AuthLate;
        }
        set { AuthLate = value; AuthLateSet = true; }
    }
    public readonly DartList<DartMap<string, object>> Log = new DartList<DartMap<string, object>>();
    public readonly DartMap<string, long> Bag = new DartMap<string, long>();

    public Line()
    {
        Build.Bases[1L] = new BuildBase(1L, Vector3.Create(0.0, 12500.0, 0.0), Vector3.Create(0.0, 1.0, 0.0), "Fábrica");
    }

    public void Put(long id, string type, double x, double z = 0.0)
    {
        Build.Pieces[id] = new PieceRecord(id: id, @base: 1L, type: type, x: x, z: z, h: 0.0, yaw: 0.0, author: "0", born: 0.0);
        if (type == Pieces.Cofre)
        {
            Build.Chests[id] = new Inventory(size: 8L);
        }
    }

    public void Emit(DartMap<string, object> c)
    {
        Log.Add(c);
        (DartMap<string, long> Gained, long Spent) fx = State.Apply(c, Build, me: "0");
        fx.Gained.ForEach((string k, long n) => { Bag[k] = (Bag.Get(k) ?? 0) + n; });
    }

    public void Ask(DartMap<string, object> r)
    {
        Auth.Handle(D.Build(new DartMap<string, object>(), l1_ =>
        {
            l1_.AddAll(r);
            l1_["j"] = "0";
        })).ForEach(Emit);
    }

    public void Tie(long a, long b, long have = 99)
    {
        Ask(new DartMap<string, object> { { "k", "cin_tender" }, { "a", a }, { "b", b }, { "n", have } });
    }

    public void Run(double secs, long hz = 60)
    {
        for (long i = 0; i < D.Round((secs * hz)); i++)
        {
            State.Advance((double)1 / hz, () => { Auth.Step(Emit); });
        }
    }

    public long InChest(long id, string item)
    {
        return Build.Chests[id].Count(item);
    }

    public long Riding
    {
        get => State.Belts.Values.Fold(0L, (long n, Belt b) => n + b.Items.Length);
    }
}
public static partial class BeltTestLib
{

    /// <summary>Cofre 1 → cofre 2, a 8 u.</summary>
    public static Line _simple(long n = 200)
    {
        var o2_ = new Line();
        o2_.Put(1L, Pieces.Cofre, 0.0);
        o2_.Put(2L, Pieces.Cofre, 8.0);
        o2_.Build.Chests[1L].Add("piedra", n);
        o2_.Tie(1L, 2L);
        return o2_;
    }

    public static void MainOf()
    {
        Comprobar.Test("60 por minuto, igual a 30, 60 y 144 cuadros", () =>
        {
            var got = new DartSet<long>();
            foreach (long hz in DartList<long>.Unmodifiable(new long[] { 30L, 60L, 144L }))
            {
                var s = BeltTestLib._simple();
                double len = ((Belt)(object)s.State.Belts.Values.Single).Length;
                s.Run(len + 0.5, hz);
                long first = s.InChest(2L, "piedra");
                Comprobar.Expect(first, 1L);
                s.Run(60.0, hz);
                got.Add(s.InChest(2L, "piedra") - first);
                Comprobar.Expect(s.InChest(1L, "piedra") + s.Riding + s.InChest(2L, "piedra"), 200L);
            }
            Comprobar.Expect(got, DartSet<long>.Of(new long[] { 60L }));
        });
        Comprobar.Test("llena, espera encima; al hacer lugar sigue y nada se pierde", () =>
        {
            var s = BeltTestLib._simple(50L);
            for (long i = 0; i < 8; i++)
            {
                s.Build.Chests[2L].Add("madera", 50L);
            }
            s.Run(20.0);
            Comprobar.Expect(s.Riding, 0L, reason: "no sube lo que no cabe");
            s.Build.Chests[2L].Remove("madera", 50L);
            s.Run(5.0);
            s.Build.Chests[2L].Add("madera", 50L);
            s.Run(30.0);
            var b = ((Belt)(object)s.State.Belts.Values.Single);
            Comprobar.Expect(b.Ready, Comprobar.IsTrue);
            Comprobar.Expect(b.Moving, Comprobar.IsFalse);
            Comprobar.Expect(s.Riding, Comprobar.GreaterThan(3L));
            s.Build.Chests[2L].Remove("madera", 50L);
            s.Run(80.0);
            Comprobar.Expect(s.InChest(2L, "piedra"), 50L);
        });
        Comprobar.Test("el rodillo reparte por turnos y se salta la llena", () =>
        {
            var s = new Line();
            s.Put(1L, Pieces.Cofre, 0.0);
            s.Put(5L, Pieces.Rodillo, 5.0);
            s.Put(2L, Pieces.Cofre, 10.0, 4.0);
            s.Put(3L, Pieces.Cofre, 10.0, -4.0);
            s.Build.Chests[1L].Add("piedra", 100L);
            s.Tie(1L, 5L);
            s.Tie(5L, 2L);
            s.Tie(5L, 3L);
            s.Run(50.0);
            Comprobar.Expect(System.Math.Abs((s.InChest(2L, "piedra") - s.InChest(3L, "piedra"))), Comprobar.LessThanOrEqualTo(1L));
            for (long i = 0; i < 9; i++)
            {
                s.Build.Chests[2L].Add("madera", 50L);
            }
            s.Build.Chests[2L].Add("piedra", 50L);
            s.Run(150.0);
            Comprobar.Expect(s.InChest(1L, "piedra"), 0L);
            Comprobar.Expect(s.InChest(3L, "piedra"), Comprobar.GreaterThan(50L));
        });
        Comprobar.Test("el rodillo junta por turnos", () =>
        {
            var s = new Line();
            s.Put(1L, Pieces.Cofre, 0.0, 3.0);
            s.Put(2L, Pieces.Cofre, 0.0, -3.0);
            s.Put(5L, Pieces.Rodillo, 5.0);
            s.Put(3L, Pieces.Cofre, 10.0);
            s.Build.Chests[1L].Add("piedra", 100L);
            s.Build.Chests[2L].Add("madera", 100L);
            s.Tie(1L, 5L);
            s.Tie(2L, 5L);
            s.Tie(5L, 3L);
            s.Run(70.0);
            long a = s.InChest(3L, "piedra");
            long b = s.InChest(3L, "madera");
            Comprobar.Expect(a + b, Comprobar.InInclusiveRange(56L, 62L));
            Comprobar.Expect(System.Math.Abs((a - b)), Comprobar.LessThanOrEqualTo(1L));
        });
        Comprobar.Test("solo sube lo que alguien quiere, y se alterna", () =>
        {
            var s = BeltTestLib._simple(20L);
            s.Build.Chests[1L].Add("madera", 20L);
            s.Run(6.0);
            var items = ((Belt)(object)s.State.Belts.Values.Single).Items;
            for (long i = 1; i < items.Length; i++)
            {
                Comprobar.Expect(items[i], Comprobar.IsNot(items[i - 1]));
            }
            s.Ask(new DartMap<string, object> { { "k", "cin_elegir" }, { "a", 1L }, { "b", 2L }, { "o", "madera" } });
            s.Run(100.0);
            Comprobar.Expect(s.InChest(2L, "madera"), 20L);
            Comprobar.Expect(s.InChest(1L, "piedra"), Comprobar.GreaterThan(10L));
            s.Ask(new DartMap<string, object> { { "k", "cin_elegir" }, { "a", 1L }, { "b", 2L }, { "o", "madera" } });
            s.Run(100.0);
            Comprobar.Expect(s.InChest(2L, "piedra"), 20L);
        });
        Comprobar.Test("una vuelta sin salida no sube nada ni se cuelga", () =>
        {
            var s = new Line();
            s.Put(1L, Pieces.Cofre, 0.0);
            s.Put(5L, Pieces.Rodillo, 4.0);
            s.Put(6L, Pieces.Rodillo, 8.0, 3.0);
            s.Put(7L, Pieces.Rodillo, 8.0, -3.0);
            s.Build.Chests[1L].Add("piedra", 5L);
            s.Tie(1L, 5L);
            s.Tie(5L, 6L);
            s.Tie(6L, 7L);
            s.Tie(7L, 5L);
            s.Run(10.0);
            Comprobar.Expect(s.Riding, 0L);
            Comprobar.Expect(s.InChest(1L, "piedra"), 5L);
        });
        Comprobar.Test("recoger y desarmar devuelven la cinta y su carga", () =>
        {
            var s = BeltTestLib._simple();
            s.Run(5.0);
            long n = s.Riding;
            long cost = ((Belt)(object)s.State.Belts.Values.Single).Cost;
            Comprobar.Expect(n, Comprobar.GreaterThan(2L));
            s.Ask(new DartMap<string, object> { { "k", "cin_recoger" }, { "a", 1L }, { "b", 2L } });
            Comprobar.Expect(s.Bag, new DartMap<string, long> { { "piedra", n }, { BeltItems.Cinta, cost } });
            s.Tie(1L, 2L);
            s.Run(5.0);
            s.Build.Pieces.Remove(2L);
            s.Auth.Prune((string _1) => true).ForEach(s.Emit);
            Comprobar.Expect(s.State.Belts, Comprobar.IsEmpty);
        });
        Comprobar.Test("lo que no se puede tender dice por qué", () =>
        {
            var s = new Line();
            s.Put(1L, Pieces.Cofre, 0.0);
            s.Put(2L, Pieces.Cofre, 30.0);
            s.Put(3L, Pieces.Horno, 4.0);
            s.Put(4L, Pieces.Taladro, 6.0);
            s.Put(5L, Pieces.Cofre, 5.0, 5.0);
            Comprobar.Expect(s.State.TieProblem(s.Build, 1L, 2L), Comprobar.Contains("rodillo"));
            Comprobar.Expect(s.State.TieProblem(s.Build, 1L, 3L), Comprobar.Contains("cofres de al lado"));
            Comprobar.Expect(s.State.TieProblem(s.Build, 1L, 4L), Comprobar.Contains("solo saca"));
            s.Tie(1L, 5L, have: 0L);
            Comprobar.Expect(s.State.Belts, Comprobar.IsEmpty);
            s.Tie(1L, 5L);
            s.Tie(5L, 1L);
            Comprobar.Expect(s.State.Belts, Comprobar.HasLength(1L));
            s.Tie(4L, 1L);
            s.Tie(4L, 5L);
            Comprobar.Expect(s.State.OutOf(4L), Comprobar.HasLength(1L));
        });
        Comprobar.Test("el taladro deja todo en su cinta", () =>
        {
            var s = new Line();
            s.Put(4L, Pieces.Taladro, 0.0);
            s.Put(9L, Pieces.Molino, 0.0, 5.0);
            s.Put(2L, Pieces.Cofre, 8.0);
            s.Put(3L, Pieces.Cofre, 0.0, 2.0);
            s.Tie(4L, 2L);
            var en = new EnergyState();
            var ea = new EnergyAuthority(en, s.Build);
            ea.Belts = (Free: (System.Func<long, string, bool>)((long id, string i) => s.Auth.Outlet(id, i) is not null), Has: s.Auth.HasOutlet, Put: (System.Action<long, string>)((long id, string i) => { s.Emit(s.Auth.LoadFrom(s.Auth.Outlet(id, i), i)); }));
            foreach (var c in ea.Handle(new DartMap<string, object> { { "k", "ene_hilo" }, { "a", 4L }, { "b", 9L }, { "j", "0" }, { "n", 9L } }))
            {
                en.Apply(c, s.Build, me: "0");
            }
            en.Measure(s.Build, supplyOf: (long _1, EnergyRole _2) => 6.0, working: (long _1, EnergyRole _2) => true);
            for (long i = 0; i < 60L * 60L; i++)
            {
                foreach (var c in ea.Drill((double)1L / 60L, (long _1) => "mena_cobre"))
                {
                    en.Apply(c, s.Build, me: "0");
                }
                s.State.Advance((double)1L / 60L, () => { s.Auth.Step(s.Emit); });
            }
            Comprobar.Expect(s.InChest(3L, "mena_cobre"), 0L);
            Comprobar.Expect(s.InChest(2L, "mena_cobre") + s.Riding, Comprobar.InInclusiveRange(4L, 5L));
        });
        Comprobar.Test("guardar, cargar y otra PC con los mismos cambios quedan igual", () =>
        {
            var s = BeltTestLib._simple();
            s.Run(7.0);
            var back = new BeltState();
            back.LoadJson(s.State.ToJson());
            Comprobar.Expect(back.ToJson(), s.State.ToJson());
            // La otra PC: mismos cofres, solo los cambios.
            var o = new Line();
            o.Put(1L, Pieces.Cofre, 0.0);
            o.Put(2L, Pieces.Cofre, 8.0);
            o.Build.Chests[1L].Add("piedra", 200L);
            foreach (var c in s.Log)
            {
                o.State.Apply(c, o.Build, me: "1");
                o.State.Advance(0.02);
                // atrasada
            }
            Comprobar.Expect(o.InChest(2L, "piedra"), s.InChest(2L, "piedra"));
            Comprobar.Expect(o.InChest(1L, "piedra"), s.InChest(1L, "piedra"));
            Comprobar.Expect(o.Riding, s.Riding);
            Comprobar.Expect(o.Bag, Comprobar.IsEmpty);
        });
        Comprobar.Test("dibujar entre pasos no salta ni se pasa", () =>
        {
            var b = new Belt(1L, 2L, 1L, "0", 5.0);
            b.Push("piedra");
            for (long i = 0; i < 20; i++)
            {
                b.Advance(0.05);
            }
            b.Push("madera");
            var now = b.Places(0.0);
            var next = b.Places(0.05);
            b.Advance(0.05);
            var after = b.Places(0.0);
            for (long i = 0; i < 2; i++)
            {
                Comprobar.Expect(next[i], Comprobar.CloseTo(after[i], 1e-9));
                Comprobar.Expect(next[i], Comprobar.GreaterThan(now[i]));
            }
            for (long i = 0; i < 300; i++)
            {
                b.Advance(0.05);
            }
            Comprobar.Expect(b.Places(1.0), DartList<Matcher>.Of(new Matcher[] { Comprobar.CloseTo(5L, 1e-9), Comprobar.CloseTo(4L, 1e-9) }));
        });
        Comprobar.Test("120 cintas llenas cuestan poco", () =>
        {
            var s = new Line();
            for (long i = 0; i < 120; i++)
            {
                s.Put(1000 + i * 2, Pieces.Cofre, 0.0, i * 3.0);
                s.Put(1001 + i * 2, Pieces.Cofre, 10.0, i * 3.0);
                s.Build.Chests[1000 + i * 2].Add("piedra", 400L);
                s.Tie(1000 + i * 2, 1001 + i * 2);
            }
            s.Run(15.0);
            var sw = new DartStopwatch();
            sw.Start();
            s.Run(10.0);
            double ms = ((double)sw.ElapsedMicroseconds / 1000) / 600L;
            D.Print($"120 cintas: {D.ToStringAsFixed(ms, 3L)} ms por cuadro");
            Comprobar.Expect(ms, Comprobar.LessThan(0.6));
        });
    }
}
