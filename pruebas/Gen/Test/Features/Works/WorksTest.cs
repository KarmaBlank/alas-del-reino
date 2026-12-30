// Traducido de test/features/works/works_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Works;
using Inventory = global::Worldloom.Features.Inventory.Domain.Inventory;
using Pieces = global::Worldloom.Features.Building.Domain.Pieces;


/// <summary>
/// Una partida mínima: la obra, la torre y las autoridades, como el
/// controlador pero sin motor.
/// </summary>
public partial class WorksTestSite
{
    public readonly BuildState Build = new BuildState();
    public readonly WorksState Works = new WorksState();
    private BuildAuthority HandsLate;
    private bool HandsLateSet;
    public BuildAuthority Hands
    {
        get
        {
            if (!HandsLateSet) { HandsLate = new BuildAuthority(Build); HandsLateSet = true; }
            return HandsLate;
        }
        set { HandsLate = value; HandsLateSet = true; }
    }
    private WorksAuthority AuthLate;
    private bool AuthLateSet;
    public WorksAuthority Auth
    {
        get
        {
            if (!AuthLateSet) { AuthLate = new WorksAuthority(Works, Build); AuthLateSet = true; }
            return AuthLate;
        }
        set { AuthLate = value; AuthLateSet = true; }
    }
    public double Lift = 0.0;

    public WorksTestSite()
    {
        Build.Bases[1L] = new BuildBase(1L, Vector3.Create(0.0, 12500.0, 0.0), Vector3.Create(0.0, 1.0, 0.0), "Torre");
        Build.NextId = 100L;
        Put(2L, Pieces.CorazonTorre, 0.0, 0.0);
        Put(3L, Pieces.Cofre, 4.0, 0.0);
        Works.Towers[7L] = new global::Worldloom.Features.Works.Domain.Tower(7L, 1L, 2L, 0L);
    }

    public global::Worldloom.Features.Works.Domain.Tower Tower
    {
        get => Works.Towers[7L];
    }

    public void Put(long id, string type, double x, double z)
    {
        Build.Apply(new DartMap<string, object>
        {
            { "k", "construida" },
            { "i", id },
            { "b", 1L },
            { "o", type },
            { "x", x },
            { "z", z },
            { "h", 0.0 },
            { "g", 0.0 },
            { "l", true },
            { "j", BuildState.WorksAuthor },
        });
    }

    public void Run(DartList<DartMap<string, object>> cs)
    {
        foreach (var c in cs)
        {
            Works.Apply(c, Build, me: "0");
        }
    }

    public bool Work(DartMap<string, object> req)
    {
        var cs = Hands.Handle(D.Build(new DartMap<string, object>(), l1_ =>
        {
            l1_.AddAll(req);
            l1_["j"] = BuildState.WorksAuthor;
        }), 0.0);
        cs.ForEach((a0) => Build.Apply(a0));
        return cs.IsNotEmpty;
    }

    public void Wake()
    {
        Run(Auth.Handle(new DartMap<string, object>
        {
            { "k", "ob_despertar" },
            { "v", 7L },
            { "pie", new DartList<object>() },
            { "nombre", "Ana" },
        }));
    }

    /// <summary>Lo de `WorksController._check`.</summary>
    public void Check()
    {
        var t = Tower;
        if (!t.Rising)
        {
            return;
        }
        if (Auth.ScaffoldOf(t) is null)
        {
            var rows = Auth.Missing(t);
            if (rows.IsNotEmpty)
            {
                Comprobar.Expect(Work(new DartMap<string, object>
                {
                    { "k", "proyectar" },
                    { "b", 1L },
                    { "nombre", WorksAuthority.NameOf(t.Stage) },
                    { "p", rows },
                }), Comprobar.IsTrue, reason: $"tramo {t.Stage}");
            }
        }
        Run(Auth.Pull(t, DartList<long>.Unmodifiable(new long[] { 3L })));
        var on = Auth.Advance(t);
        if (on is not null)
        {
            Run(DartList<DartMap<string, object>>.Of(new DartMap<string, object>[] { on }));
        }
    }

    /// <summary>Lo de `WorksController._raise`: cuántas piezas subieron.</summary>
    public long Raise(double dt, double force)
    {
        Lift += dt * WorksRules.Speed(force);
        long n = 0;
        while (Lift >= 1L)
        {
            (long, DartMap<string, long>)? next = Auth.Next(Tower);
            if (next is null)
            {
                Lift = 0.0;
                break;
            }
            Lift -= 1L;
            var (i, cost) = next.Value;
            var sc = Auth.ScaffoldOf(Tower);
            (double H, string Type, double X, double Yaw, double Z) p = sc.Pending.Get(i).Value;
            Comprobar.Expect(Work(new DartMap<string, object>
            {
                { "k", "construir" },
                { "b", 1L },
                { "o", p.Type },
                { "x", p.X },
                { "z", p.Z },
                { "h", p.H },
                { "g", p.Yaw },
                { "a", DartList<long>.Of(new long[] { sc.Id, i }) },
                { "inv", Pieces.Of(p.Type).Cost },
                { "cofres", new DartMap<string, object>() },
            }), Comprobar.IsTrue, reason: $"{p.Type} en {D.S(p.X)}, {D.S(p.Z)}, {D.S(p.H)}");
            Run(DartList<DartMap<string, object>>.Of(new DartMap<string, object>[] { Auth.Spend(Tower, cost) }));
            n++;
        }
        return n;
    }

    /// <summary>Llena el cofre con lo que falta.</summary>
    public void Feed()
    {
        var n = Auth.NeedsOf(Tower);
        var chest = Build.Chests[3L];
        foreach (var e in n.Items.Entries)
        {
            if (chest.Count(((string)(object)e.Key)) < 40)
            {
                chest.Add(((string)(object)e.Key), 40L);
            }
        }
        foreach (var it2_ in n.Gifts)
        {
            var g = it2_.Item1;
            long left = it2_.Item2;
            var item = Items.All.FirstWhere((ItemDef d) => g.Accepts(d.Id)).Id;
            if (chest.Count(item) == 0)
            {
                chest.Add(item, left);
            }
        }
    }
}
public static partial class WorksTestLib
{

    public static void MainOf()
    {
        Comprobar.Group("el plano (§4)", () =>
        {
            Comprobar.Test("piezas del catálogo, en la huella y de a menos de 500", () =>
            {
                foreach (var b in TowerPlan.All)
                {
                    Comprobar.Expect(b.Pieces.Length, Comprobar.LessThanOrEqualTo(Blueprint.MaxPieces));
                    foreach ((double H, string Type, double X, double Yaw, double Z) p in b.Pieces)
                    {
                        Comprobar.Expect(Pieces.Of(p.Type), Comprobar.IsNotNull, reason: p.Type);
                        const double e = 0.000001;
                        const double w = 5.6;
                        Comprobar.Expect(p.X, Comprobar.InInclusiveRange(-e, w + e));
                        Comprobar.Expect(p.Z, Comprobar.InInclusiveRange(-e, w + e));
                    }
                    var cost = new DartMap<string, long>();
                    foreach ((double H, string Type, double X, double Yaw, double Z) p in b.Pieces)
                    {
                        foreach (var e in WorksRules.CostOf(p.Type).Entries)
                        {
                            cost[((string)(object)e.Key)] = (cost.Get(((string)(object)e.Key)) ?? 0) + D.L(e.Value);
                        }
                    }
                    D.Print($"{b.Id}: {b.Pieces.Length} piezas, {D.S(cost)}");
                }
            });
            Comprobar.Test("ninguna pieza donde ya hay otra", () =>
            {
                var seen = new DartMap<string, string>();
                foreach ((double H, string Type, double X, double Yaw, double Z) p in D.Build(new DartList<(double H, string Type, double X, double Yaw, double Z)>(), l3_ =>
                {
                    foreach (var b in TowerPlan.All)
                    {
                        l3_.AddAll(b.Pieces);
                    }
                }))
                {
                    var d = Pieces.Of(p.Type);
                    if (d.Snap == Snap.Free)
                    {
                        continue;
                    }
                    bool beam = BuildSupport.Beam(p.Type) || (p.Type == Pieces.VigaDiagonal45);
                    var key = ($"{D.S(d.Snap)} {D.S((d.Snap == Snap.Cell) ? (object)(d.Layer) : (object)(beam))} " + $"{D.ToStringAsFixed(p.X, 2L)} {D.ToStringAsFixed(p.Z, 2L)} " + $"{D.ToStringAsFixed(p.H, 2L)}");
                    Comprobar.Expect(seen[key], Comprobar.IsNull, reason: $"{p.Type} en {key}");
                    seen[key] = p.Type;
                }
            });
            Comprobar.Test("cada tramo se sostiene sobre los de abajo", () =>
            {
                DartList<(double H, string Type, double X, double Yaw, double Z)> up = new DartList<(double H, string Type, double X, double Yaw, double Z)>();
                foreach (var b in TowerPlan.All)
                {
                    up.AddAll(b.Pieces);
                    var bp = new Blueprint("t", "t", 8L, 8L, DartList<(double H, string Type, double X, double Yaw, double Z)>.Of(up));
                    foreach (double s in DartList<double>.Of(new double[] { 0.0, 0.15 }))
                    {
                        double g(double x, double z)
                        {
                            return (x + z) * s * 0.7;
                        }
                        var seat = PlanSeat.Seat(bp, 0L, 0.0, 0.0, g);
                        var loose = PlanSeat.LooseOf(seat, g);
                        Comprobar.Expect(D.Build(new DartList<string>(), l4_ =>
                        {
                            foreach (var p in loose)
                            {
                                l4_.Add($"{p.Type} {D.S(p.X)} {D.S(p.Z)} {D.S(p.H / BuildGrid.Level)}");
                            }
                        }), Comprobar.IsEmpty, reason: $"{b.Id}, pendiente {D.S(s)}");
                    }
                }
            });
        });
        Comprobar.Group("la obra (§3)", () =>
        {
            Comprobar.Test("se termina sola desde un cofre, con lo justo", () =>
            {
                var s = new WorksTestSite();
                s.Wake();
                long raised = 0;
                long turns = 0;
                while ((!s.Tower.Done) && turns++ < 20000)
                {
                    s.Feed();
                    s.Check();
                    raised += s.Raise(0.5, 1.0);
                }
                Comprobar.Expect(s.Tower.Done, Comprobar.IsTrue);
                Comprobar.Expect(raised, TowerPlan.All.Fold(0L, (long n, Blueprint b) => n + b.Pieces.Length));
                Comprobar.Expect(s.Tower.Store, Comprobar.IsEmpty);
                Comprobar.Expect(s.Works.AllDone, Comprobar.IsTrue);
                Comprobar.Expect(s.Build.UndoTarget(), Comprobar.IsNull);
                D.Print($"torre entera con 6 pulsos: {D.S((turns * 0.5) / 60L)} min");
            });
            Comprobar.Test("la misma velocidad a 30, 60 y 144 cuadros", () =>
            {
                var got = new DartSet<long>();
                foreach (long hz in DartList<long>.Unmodifiable(new long[] { 30L, 60L, 144L }))
                {
                    var s = new WorksTestSite();
                    s.Wake();
                    s.Check();
                    s.Tower.Store["piedra"] = 9999L;
                    long n = 0;
                    for (long i = 0; i < 30 * hz + 1; i++)
                    {
                        n += s.Raise((double)1 / hz, 0.0);
                    }
                    got.Add(n);
                }
                Comprobar.Expect(got, DartSet<long>.Of(new long[] { 10L }));
            });
            Comprobar.Test("la mochila da lo que sirve y nada más", () =>
            {
                var s = new WorksTestSite();
                s.Wake();
                s.Check();
                var need = s.Auth.NeedsOf(s.Tower);
                var give = WorksAuthority.OfferOf(need, new DartMap<string, long> { { "madera", 50L }, { "piedra", 7L }, { "pluma", 3L } });
                Comprobar.Expect(give, new DartMap<string, long> { { "madera", 20L }, { "piedra", 7L } });
                s.Run(s.Auth.Handle(new DartMap<string, object>
                {
                    { "k", "ob_dar" },
                    { "v", 7L },
                    { "j", "0" },
                    { "nombre", "Beto" },
                    { "o", new DartMap<string, long> { { "madera", 50L }, { "piedra", 7L }, { "pluma", 3L } } },
                }));
                Comprobar.Expect(s.Tower.Given.Get("lena"), 20L);
                Comprobar.Expect(s.Tower.Store.Get("piedra"), 7L);
                Comprobar.Expect(s.Tower.Helpers, DartSet<string>.Of(new string[] { "Ana", "Beto" }));
            });
            Comprobar.Test("guardar y cargar a medio tramo no pierde nada", () =>
            {
                var s = new WorksTestSite();
                s.Wake();
                s.Check();
                s.Tower.Store["piedra"] = 60L;
                s.Raise(9.0, 1.0);
                var back = new WorksState();
                back.LoadJson(s.Works.ToJson());
                Comprobar.Expect(back.ToJson(), s.Works.ToJson());
                var again = new WorksAuthority(back, s.Build);
                Comprobar.Expect(again.NeedsOf(back.Towers[7L]).Items, s.Auth.NeedsOf(s.Tower).Items);
            });
            Comprobar.Test("lo que alguien desarma vuelve a faltar", () =>
            {
                var s = new WorksTestSite();
                s.Wake();
                s.Check();
                s.Tower.Store["piedra"] = 20L;
                s.Raise(3.0, 0.0);
                long all = s.Auth.Missing(s.Tower).Length;
                var p = s.Build.Pieces.Values.FirstWhere((PieceRecord p2) => p2.Type == Pieces.SueloPiedra);
                s.Build.Apply(new DartMap<string, object>
                {
                    { "k", "desarmada" },
                    { "i", p.Id },
                    { "j", "0" },
                    { "o", new DartMap<object, object>() },
                });
                Comprobar.Expect(s.Auth.Missing(s.Tower), Comprobar.HasLength(all + 1));
            });
            Comprobar.Test("un guardado a medias se arregla", () =>
            {
                var s = new WorksTestSite();
                var at = Vector3.Create(0.0, 12500.0, 0.0);
                Comprobar.Expect(WorksRepair.Lost(s.Works, s.Build), Comprobar.IsEmpty);
                Comprobar.Expect(WorksRepair.Orphan(s.Works, s.Build, at), Comprobar.IsNull);
                s.Works.Towers.Clear();
                Comprobar.Expect((WorksRepair.Orphan(s.Works, s.Build, at) is { } t5_ ? ((long?)t5_.Id) : default(long?)), 2L);
                s.Works.Towers[7L] = new Tower(7L, 1L, 3L, 0L);
                // el id es de otra pieza
                Comprobar.Expect(WorksRepair.Lost(s.Works, s.Build), DartList<long>.Of(new long[] { 7L }));
            });
            Comprobar.Test("el corazón no se desarma", () =>
            {
                var s = new WorksTestSite();
                Comprobar.Expect(s.Build.DismantleGuard(s.Build.Pieces[2L]), Comprobar.IsNotNull);
                Comprobar.Expect(s.Build.IsWork(1L), Comprobar.IsTrue);
                Comprobar.Expect(Pieces.InCategory(PieceCategory.Energy).Map((System.Func<PieceDef, string>)((PieceDef p) => p.Id)), Comprobar.IsNot(Comprobar.Contains(Pieces.CorazonTorre)));
            });
        });
        Comprobar.Test("las ofrendas existen en el catálogo", () =>
        {
            foreach (var g in WorksRules.Gifts.Expand((System.Func<DartList<WorkGift>, IEnumerable<WorkGift>>)((DartList<WorkGift> x) => x)))
            {
                Comprobar.Expect(Items.All.Any((ItemDef d) => g.Accepts(d.Id)), Comprobar.IsTrue, reason: g.Id);
                foreach (var i in g.Items ?? new DartSet<string>())
                {
                    Comprobar.Expect(Items.All.Any((ItemDef d) => d.Id == i), Comprobar.IsTrue, reason: i);
                }
            }
        });
        Comprobar.Test("los arcos unen todas las torres con lo más corto", () =>
        {
            var x = DartList<double>.Unmodifiable(new double[] { 0.0, 10.0, 1.0, 11.0, 5.0 });
            var pairs = WorksWeave.Pairs(5L, (long a, long b) => System.Math.Abs((x[a] - x[b])));
            Comprobar.Expect(pairs, Comprobar.HasLength(4L));
            Comprobar.Expect(D.Build(new DartSet<long>(), l6_ =>
            {
                foreach (var it7_ in pairs)
                {
                    long a = it7_.Item1;
                    long b = it7_.Item2;
                    l6_.AddAll(DartList<long>.Of(new long[] { a, b }));
                }
            }), Comprobar.HasLength(5L));
            Comprobar.Expect(pairs.Fold(0.0, (double s, (long, long) p) => s + System.Math.Abs((x[p.Item1] - x[p.Item2]))), 11L);
            Comprobar.Expect(WorksWeave.Pairs(1L, (long _1, long _2) => 0.0), Comprobar.IsEmpty);
        });
    }
}
