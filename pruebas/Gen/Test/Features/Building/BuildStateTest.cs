// Traducido de test/features/building/build_state_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Building;
using Inventory = global::Worldloom.Features.Inventory.Domain.Inventory;
using Pieces = global::Worldloom.Features.Building.Domain.Pieces;


/// <summary>
/// Una sala de prueba: el anfitrión decide y todos aplican (`construccion.md`
/// §12, §14).
/// </summary>
public partial class BuildStateTestRoom
{
    public readonly BuildState Host = new BuildState();
    public readonly BuildState Guest = new BuildState();
    public BuildAuthority Authority;
    public double Now = 100.0;

    public BuildStateTestRoom()
    {
        Authority = new BuildAuthority(Host);
    }

    public DartList<DartMap<string, object>> Ask(DartMap<string, object> req, string who = "1")
    {
        var @out = Authority.Handle(D.Build(new DartMap<string, object>(), l1_ =>
        {
            l1_.AddAll(req);
            l1_["j"] = who;
        }), Now);
        foreach (var c in @out)
        {
            Host.Apply(c, me: "1");
            Guest.Apply(c, me: "2");
        }
        return @out;
    }

    /// <summary>
    /// Una obra vacía en el polo (como la deja `fundada`): las pruebas de
    /// abajo construyen en ella.
    /// </summary>
    public long Found()
    {
        var c = new DartMap<string, object>
        {
            { "k", "fundada" },
            { "b", 500L },
            { "c", BuildStateLib.BuildVecJson(Vector3.Create(0.0, 12500.0, 0.0)) },
            { "u", BuildStateLib.BuildVecJson(Vector3.Create(0.0, 1.0, 0.0)) },
            { "nombre", ((string)(object)BuildState.Names.First) },
            { "j", "1" },
            { "s", Host.Seq + 1 },
            { "t", Now },
        };
        Host.Apply(c, me: "1");
        Guest.Apply(c, me: "2");
        return 500;
    }

    public DartMap<string, object> Build(long @base, string type, double x, double z, double yaw = 0.0, DartMap<string, long> inv = null, string who = "1")
    {
        var def = Pieces.Of(type);
        var @out = Ask(new DartMap<string, object>
        {
            { "k", "construir" },
            { "b", @base },
            { "o", type },
            { "x", x },
            { "z", z },
            { "h", 0.0 },
            { "g", yaw },
            { "inv", inv ?? def.Cost },
            { "cofres", new DartMap<string, object>() },
        }, who: who);
        return @out.IsEmpty ? (DartMap<string, object>)(null) : (DartMap<string, object>)(((DartMap<string, object>)(object)@out.Single));
    }
}
public static partial class BuildStateTestLib
{

    public static void MainOf()
    {
        Comprobar.Group("Sin zonas (construccion_v3.md §6)", () =>
        {
            Comprobar.Test("la fogata ya no funda obras", () =>
            {
                var r = new BuildStateTestRoom();
                Comprobar.Expect(r.Ask(new DartMap<string, object> { { "k", "fundar" }, { "f", 7L } }), Comprobar.IsEmpty);
                Comprobar.Expect(r.Host.Bases, Comprobar.IsEmpty);
            });
            Comprobar.Test("la primera pieza funda, con nombre y 3 semillas", () =>
            {
                var r = new BuildStateTestRoom();
                var @out = r.Ask(new DartMap<string, object>
                {
                    { "k", "construir" },
                    { "fb", new DartMap<string, DartList<double>>
                    {
                        { "c", BuildStateLib.BuildVecJson(Vector3.Create(0.0, 12500.0, 0.0)) },
                        { "u", BuildStateLib.BuildVecJson(Vector3.Create(0.0, 1.0, 0.0)) },
                    } },
                    { "o", Pieces.Suelo },
                    { "x", 0.35 },
                    { "z", 0.35 },
                    { "h", 0.0 },
                    { "g", 0.0 },
                    { "inv", Pieces.Of(Pieces.Suelo).Cost },
                    { "cofres", new DartMap<string, object>() },
                });
                var fx = new BuildState().Apply(((DartMap<string, object>)(object)@out.First), me: "1");
                Comprobar.Expect(fx.Gained.Values.Fold(0L, (long a, long b) => a + b), 3L);
                Comprobar.Expect(((BuildBase)(object)r.Host.Bases.Values.Single).Name, ((string)(object)BuildState.Names.First));
                Comprobar.Expect(r.Guest.Bases.Length, 1L);
            });
            Comprobar.Test("dentro de una obra = a menos de 8 u de una de sus piezas", () =>
            {
                var r = new BuildStateTestRoom();
                long b = r.Found();
                var f = r.Host.Bases[b].Frame;
                // Vacía: cuenta su centro.
                Comprobar.Expect((r.Host.BaseAt(f.ToWorld(7.0, 0.0, 0.0)) is { } t2_ ? ((long?)t2_.Id) : default(long?)), b);
                Comprobar.Expect(r.Host.BaseAt(f.ToWorld(9.0, 0.0, 0.0)), Comprobar.IsNull);
                Comprobar.Expect(r.Build(b, Pieces.Suelo, 0.35, 0.35), Comprobar.IsNotNull);
                Comprobar.Expect(r.Build(b, Pieces.Suelo, 20.65, 0.35), Comprobar.IsNotNull);
                // A 7 u de la pieza lejana sí; a 12 de las dos, no.
                Comprobar.Expect((r.Host.BaseAt(f.ToWorld(27.0, 0.35, 0.0)) is { } t3_ ? ((long?)t3_.Id) : default(long?)), b);
                Comprobar.Expect(r.Host.BaseAt(f.ToWorld(33.0, 0.35, 0.0)), Comprobar.IsNull);
                Comprobar.Expect(r.Host.BaseAt(f.ToWorld(10.0, 0.35, 0.0)), Comprobar.IsNull);
                Comprobar.Expect((r.Host.BaseAt(f.ToWorld(7.0, 0.35, 0.0)) is { } t4_ ? ((long?)t4_.Id) : default(long?)), b);
                Comprobar.Expect(r.Host.RadiusOf(b), Comprobar.CloseTo(20.65 + BaseRules.Reach, 0.1));
            });
        });
        Comprobar.Group("Grilla y lugares (§4)", () =>
        {
            Comprobar.Test("suelo a la celda, pared al lado, libres de a 0,1", () =>
            {
                // En celdas de 0,7 (`construccion.md` §3.1): k pasa de las de 0,4.
                const double k = 1.75;
                (string Slot, double X, double Yaw, double Z) suelo = GridSnap.Snap(Pieces.Of(Pieces.Suelo), 0.13 * k, 0.31 * k, 1.0);
                Comprobar.Expect(suelo.X, Comprobar.CloseTo(0.2 * k, 1e-9));
                Comprobar.Expect(suelo.Z, Comprobar.CloseTo(0.2 * k, 1e-9));
                Comprobar.Expect(suelo.Yaw, 0L);
                (string Slot, double X, double Yaw, double Z) pared = GridSnap.Snap(Pieces.Of(Pieces.Pared), 0.2 * k, 0.37 * k, 0.0);
                Comprobar.Expect(pared.Z, Comprobar.CloseTo(0.4 * k, 1e-9));
                Comprobar.Expect(pared.Slot, "e:0:1:0");
                (string Slot, double X, double Yaw, double Z) cofre = GridSnap.Snap(Pieces.Of(Pieces.Cofre), 0.234, -0.51, 0.3);
                Comprobar.Expect(cofre.X, Comprobar.CloseTo(0.2, 1e-9));
                Comprobar.Expect(cofre.Z, Comprobar.CloseTo(-0.5, 1e-9));
                Comprobar.Expect(cofre.Slot, Comprobar.IsNull);
            });
            Comprobar.Test("suelo y techo comparten celda; dos suelos no", () =>
            {
                var r = new BuildStateTestRoom();
                long b = r.Found();
                Comprobar.Expect(r.Build(b, Pieces.Suelo, 0.1, 0.1), Comprobar.IsNotNull);
                Comprobar.Expect(r.Build(b, Pieces.Techo, 0.1, 0.1), Comprobar.IsNotNull);
                Comprobar.Expect(r.Build(b, Pieces.Suelo, 0.15, 0.05), Comprobar.IsNull);
                Comprobar.Expect(r.Host.PlacementProblem(b, Pieces.Suelo, 0.1, 0.1, 0.0), "Ya hay algo aquí");
            });
            Comprobar.Test("libres no se encimen; piedra sin mesa; fuera del radio no", () =>
            {
                var r = new BuildStateTestRoom();
                long b = r.Found();
                Comprobar.Expect(r.Build(b, Pieces.Cofre, 1.0, 1.0), Comprobar.IsNotNull);
                // Un cofre sobre otro se apila (`inventario.md` §7); otra pieza no.
                Comprobar.Expect(r.Build(b, Pieces.Cofre, 1.1, 1.0), Comprobar.IsNotNull);
                Comprobar.Expect(r.Build(b, Pieces.Mesa, 1.1, 1.0), Comprobar.IsNull);
                // v2 (`construccion.md` §5): la piedra ya no pide mesa de trabajo.
                Comprobar.Expect(r.Build(b, Pieces.ParedPiedra, 0.2, 0.0), Comprobar.IsNotNull);
                Comprobar.Expect(r.Build(b, Pieces.Mesa, 3.0, 3.0), Comprobar.IsNotNull);
                Comprobar.Expect(r.Build(b, Pieces.Suelo, BaseRules.MaxSpan + 3L, 0.0), Comprobar.IsNull);
            });
        });
        Comprobar.Group("Pagar y devolver (§6)", () =>
        {
            Comprobar.Test("sin pagar el costo no se construye", () =>
            {
                var r = new BuildStateTestRoom();
                long b = r.Found();
                Comprobar.Expect(r.Build(b, Pieces.Pared, 0.2, 0.0, inv: new DartMap<string, long> { { "madera", 1L } }), Comprobar.IsNull);
            });
            Comprobar.Test("primero la mochila, lo que falta de los cofres", () =>
            {
                var inv = new Inventory(size: 8L);
                inv.Add("madera", 1L);
                var c1 = new Inventory(size: 4L);
                c1.Add("madera", 5L);
                c1.Add("palo", 1L);
                (DartMap<long, DartMap<string, long>> Chests, DartMap<string, long> Inv)? plan = BuildState.PlanPayment(Pieces.Of(Pieces.Pared).Cost, inv, DartList<(long, Inventory)>.Of(new (long, Inventory)[] { (3L, c1) }));
                Comprobar.Expect(plan, Comprobar.IsNotNull);
                Comprobar.Expect(plan.Value.Inv, new DartMap<string, long> { { "madera", 1L } });
                Comprobar.Expect(plan.Value.Chests[3L], new DartMap<string, long> { { "madera", 1L }, { "palo", 1L } });
                Comprobar.Expect(BuildState.PlanPayment(new DartMap<string, long> { { "cuerda", 1L } }, inv, DartList<(long, Inventory)>.Of(new (long, Inventory)[] { (3L, c1) })), Comprobar.IsNull);
            });
            Comprobar.Test("quien construye gasta; al desarmar se le devuelve todo", () =>
            {
                var r = new BuildStateTestRoom();
                long b = r.Found();
                var c = r.Build(b, Pieces.Pared, 0.2, 0.0);
                var fx = new BuildState();
                fx.Apply(new DartMap<string, object>
                {
                    { "k", "fundada" },
                    { "b", b },
                    { "c", DartList<long>.Of(new long[] { 0L, 12500L, 0L }) },
                    { "u", DartList<long>.Of(new long[] { 0L, 1L, 0L }) },
                });
                Comprobar.Expect(fx.Apply(c, me: "1").Spent, Pieces.Of(Pieces.Pared).Cost);
                long id = D.ToInt((D.Num(c["i"])));
                var @out = r.Ask(new DartMap<string, object> { { "k", "desarmar" }, { "i", id } }, who: "2");
                var back = new BuildState();
                back.Apply(new DartMap<string, object>
                {
                    { "k", "fundada" },
                    { "b", b },
                    { "c", DartList<long>.Of(new long[] { 0L, 12500L, 0L }) },
                    { "u", DartList<long>.Of(new long[] { 0L, 1L, 0L }) },
                });
                back.Apply(c);
                Comprobar.Expect(back.Apply(((DartMap<string, object>)(object)@out.First), me: "2").Gained, Pieces.Of(Pieces.Pared).Cost);
            });
            Comprobar.Test("un cofre con cosas no se desarma", () =>
            {
                var r = new BuildStateTestRoom();
                long b = r.Found();
                var c = r.Build(b, Pieces.Cofre, 1.0, 1.0);
                long id = D.ToInt((D.Num(c["i"])));
                Comprobar.Expect(r.Ask(new DartMap<string, object> { { "k", "cofre" }, { "c", id }, { "o", "madera" }, { "n", 3L } }), Comprobar.HasLength(1L));
                Comprobar.Expect(r.Host.Chests[id].Count("madera"), 3L);
                Comprobar.Expect(r.Ask(new DartMap<string, object> { { "k", "desarmar" }, { "i", id } }), Comprobar.IsEmpty);
                Comprobar.Expect(r.Ask(new DartMap<string, object> { { "k", "cofre" }, { "c", id }, { "o", "madera" }, { "n", -3L } }), Comprobar.HasLength(1L));
                Comprobar.Expect(r.Ask(new DartMap<string, object> { { "k", "desarmar" }, { "i", id } }), Comprobar.IsNotEmpty);
            });
        });
        Comprobar.Group("Deshacer de la sala (§6)", () =>
        {
            Comprobar.Test("cualquiera deshace lo último, también lo de otro", () =>
            {
                var r = new BuildStateTestRoom();
                long b = r.Found();
                r.Build(b, Pieces.Suelo, 0.1, 0.1, who: "1");
                r.Build(b, Pieces.Suelo, 0.1 + BaseRules.Cell, 0.1, who: "2");
                Comprobar.Expect(r.Host.CountOf(b), 2L);
                (UndoEntry Entry, long Pop) t = r.Host.UndoTarget().Value;
                Comprobar.Expect(t.Entry.Piece.Author, "2");
                r.Ask(new DartMap<string, object> { { "k", "deshacer" }, { "e", t.Entry.Id } }, who: "1");
                Comprobar.Expect(r.Host.CountOf(b), 1L);
                Comprobar.Expect(r.Guest.CountOf(b), 1L);
            });
            Comprobar.Test("deshacer un desarmado lo vuelve a poner (pagando)", () =>
            {
                var r = new BuildStateTestRoom();
                long b = r.Found();
                // Otra pieza que la sostiene: sin piezas la obra se iría (§6 de v3,
                // ya no queda una fogata que la tenga).
                r.Build(b, Pieces.Mesa, 3.0, 3.0);
                var c = r.Build(b, Pieces.Pared, 0.2, 0.0);
                r.Ask(new DartMap<string, object> { { "k", "desarmar" }, { "i", D.ToInt((D.Num(c["i"]))) } });
                Comprobar.Expect(r.Host.CountOf(b), 1L);
                (UndoEntry Entry, long Pop) t = r.Host.UndoTarget().Value;
                Comprobar.Expect(t.Entry.Placed, Comprobar.IsFalse);
                r.Ask(new DartMap<string, object>
                {
                    { "k", "deshacer" },
                    { "e", t.Entry.Id },
                    { "inv", Pieces.Of(Pieces.Pared).Cost },
                });
                Comprobar.Expect(r.Host.CountOf(b), 2L);
            });
            Comprobar.Test("una entrada vieja no se deshace; la lista guarda 20", () =>
            {
                var r = new BuildStateTestRoom();
                long b = r.Found();
                for (long k = 0; k < 25; k++)
                {
                    r.Build(b, Pieces.Suelo, 0.1 + (D.Mod(k, 5)) * BaseRules.Cell, 0.1 + (D.DivInt(k, 5)) * BaseRules.Cell);
                }
                Comprobar.Expect(r.Host.Undo.Length, BuildState.UndoKeep);
                Comprobar.Expect(r.Ask(new DartMap<string, object> { { "k", "deshacer" }, { "e", -5L } }), Comprobar.IsEmpty);
            });
        });
        Comprobar.Group("Guardado (§12)", () =>
        {
            Comprobar.Test("ida y vuelta por JSON", () =>
            {
                var r = new BuildStateTestRoom();
                long b = r.Found();
                r.Build(b, Pieces.Suelo, 0.1, 0.1);
                var c = r.Build(b, Pieces.Cofre, 1.0, 1.0);
                r.Ask(new DartMap<string, object> { { "k", "cofre" }, { "c", c["i"] }, { "o", "madera" }, { "n", 2L } });
                r.Build(b, Pieces.Maceta, -1.0, 1.0);
                var copy = new BuildState();
                copy.LoadJson(r.Host.ToJson());
                Comprobar.Expect(copy.Bases.Keys, r.Host.Bases.Keys);
                Comprobar.Expect(copy.CountOf(b), 3L);
                Comprobar.Expect(copy.Chests[D.ToInt((D.Num(c["i"])))].Count("madera"), 2L);
                Comprobar.Expect(copy.Pots.Length, 1L);
                Comprobar.Expect(copy.Undo.Length, r.Host.Undo.Length);
                Comprobar.Expect(copy.Seq, r.Host.Seq);
            });
            Comprobar.Test("el invitado que aplica todo queda igual que el anfitrión", () =>
            {
                var r = new BuildStateTestRoom();
                long b = r.Found();
                r.Build(b, Pieces.Pared, 0.2, 0.0);
                r.Build(b, Pieces.Farol, 2.0, 2.0, who: "2");
                Comprobar.Expect(r.Guest.ToJson(), r.Host.ToJson());
            });
        });
    }
}
