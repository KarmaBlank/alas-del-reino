// Traducido de test/features/stations/stations_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Stations;
using Inventory = global::Worldloom.Features.Inventory.Domain.Inventory;


/// <summary>Anfitrión e invitado: aplican los mismos cambios.</summary>
public partial class StationsTestRoom
{
    public readonly BuildState Build;
    public readonly BuildState GuestBuild;
    public readonly StationState State = new StationState();
    public readonly StationState Guest = new StationState();
    public StationAuthority Host;
    public readonly DartMap<string, long> HostGot = new DartMap<string, long>();
    public readonly DartMap<string, long> HostSpent = new DartMap<string, long>();
    public readonly DartMap<string, long> GuestGot = new DartMap<string, long>();
    public readonly DartMap<string, long> GuestSpent = new DartMap<string, long>();

    public StationsTestRoom(bool chest = true)
    {
        this.Build = StationsTestLib._base(chest: chest);
        this.GuestBuild = StationsTestLib._base(chest: chest);
        Host = new StationAuthority(State, Build, host: "0");
    }

    public void _run(DartList<DartMap<string, object>> changes)
    {
        foreach (var c in changes)
        {
            var a = State.Apply(c, Build, me: "0");
            var b = Guest.Apply(c, GuestBuild, me: "1");
            a.Gained.ForEach((string k, long v) => { HostGot[k] = (HostGot.Get(k) ?? 0) + v; });
            a.Spent.ForEach((string k, long v) => { HostSpent[k] = (HostSpent.Get(k) ?? 0) + v; });
            b.Gained.ForEach((string k, long v) => { GuestGot[k] = (GuestGot.Get(k) ?? 0) + v; });
            b.Spent.ForEach((string k, long v) => { GuestSpent[k] = (GuestSpent.Get(k) ?? 0) + v; });
        }
    }

    public DartList<DartMap<string, object>> Ask(DartMap<string, object> r)
    {
        var c = Host.Handle(r);
        _run(c);
        return c;
    }

    /// <summary>Corre [seconds] en pasos de 0,1 s (el invitado imita el avance).</summary>
    public void Run(double seconds)
    {
        for (double t = 0.0; t < seconds - 1e-9; t += 0.1)
        {
            var c = Host.Tick(0.1);
            Guest.Advance(0.1);
            _run(c);
        }
    }
}
public static partial class StationsTestLib
{

    /// <summary>Una base con un horno (pieza 10), un telar (11) y un cofre (12).</summary>
    public static BuildState _base(bool chest = true)
    {
        var b = new BuildState();
        b.Apply(new DartMap<string, object>
        {
            { "k", "fundada" },
            { "b", 1L },
            { "c", DartList<double>.Of(new double[] { 0.0, 100.0, 0.0 }) },
            { "u", DartList<double>.Of(new double[] { 0.0, 1.0, 0.0 }) },
            { "s", 1L },
        }, me: "0");
        long s = 1;
        void put(long id, string type, double x)
        {
            b.Apply(new DartMap<string, object>
            {
                { "k", "construida" },
                { "i", id },
                { "b", 1L },
                { "o", type },
                { "x", x },
                { "z", 0.0 },
                { "h", 0.0 },
                { "g", 0.0 },
                { "l", true },
                { "s", (++s) },
            }, me: "0");
        }
        put(10L, "horno", 0.5);
        put(11L, "telar", -0.5);
        if (chest)
        {
            put(12L, "cofre", 0.0);
        }
        return b;
    }

    public static void MainOf()
    {
        Comprobar.Group("qué receta va dónde (estaciones.md §2)", () =>
        {
            Comprobar.Test("lingotes en el horno, tela en el telar, hierro en el yunque", () =>
            {
                Comprobar.Expect(Recipes.ById(MetalItems.LingoteCobre).Station, StationOfRecipes.Kiln);
                Comprobar.Expect(Recipes.ById(MetalItems.LingoteCobre).Ingredients, new DartMap<string, long> { { MetalItems.MenaCobre, 2L } });
                Comprobar.Expect(Recipes.ById(MetalItems.LingoteHierro).Ingredients, new DartMap<string, long> { { MetalItems.MenaHierro, 2L } });
                Comprobar.Expect(Recipes.ById(MetalItems.Tela).Station, StationOfRecipes.Loom);
                Comprobar.Expect(Recipes.ById(MetalItems.HachaHierro).Station, StationOfRecipes.Anvil);
                Comprobar.Expect(Recipes.ById(MetalItems.PicoHierro).Station, StationOfRecipes.Anvil);
            });
            Comprobar.Test("la lana y las alforjas pasan al telar", () =>
            {
                Comprobar.Expect(Recipes.ById("cuerda_lana").Station, StationOfRecipes.Loom);
                Comprobar.Expect(Recipes.ById("alforjas_lana").Station, StationOfRecipes.Loom);
                Comprobar.Expect(Recipes.ById(GearItems.Alforjas).Station, StationOfRecipes.Loom);
                Comprobar.Expect(Recipes.ById(CombatItems.MantoPlumas).Station, StationOfRecipes.Loom);
            });
            Comprobar.Test("el Tab hace lo de a mano y la fogata; lo demás se encarga", () =>
            {
                Comprobar.Expect(Crafting.InTab(Recipes.ById(Items.Hacha)), Comprobar.IsTrue);
                Comprobar.Expect(Crafting.InTab(Recipes.ById(MetalItems.Tela)), Comprobar.IsFalse);
                Comprobar.Expect(Crafting.InTab(Recipes.ById(TravelRules.Crystal)), Comprobar.IsFalse);
            });
            Comprobar.Test("ids únicos y los objetos nuevos existen", () =>
            {
                var ids = D.Build(new DartList<string>(), l1_ =>
                {
                    foreach (var r in Recipes.All)
                    {
                        l1_.Add(r.Id);
                    }
                });
                Comprobar.Expect(ids.ToSet().Length, ids.Length);
                var items = D.Build(new DartList<string>(), l2_ =>
                {
                    foreach (var d in Items.All)
                    {
                        l2_.Add(d.Id);
                    }
                });
                Comprobar.Expect(items.ToSet().Length, items.Length);
                foreach (var id in DartList<string>.Of(new string[]
                {
                    MetalItems.MenaCobre,
                    MetalItems.MenaHierro,
                    MetalItems.LingoteCobre,
                    MetalItems.LingoteHierro,
                    MetalItems.Tela,
                    MetalItems.HachaHierro,
                    MetalItems.PicoHierro,
                }))
                {
                    Comprobar.Expect(Items.IsKnown(id), Comprobar.IsTrue, reason: id);
                }
                Comprobar.Expect(Items.Of(MetalItems.HachaHierro).IsTool, Comprobar.IsTrue);
            });
            Comprobar.Test("se aprenden al recoger la mena y el lingote", () =>
            {
                var c = new Crafting();
                Comprobar.Expect(c.LearnFrom(MetalItems.MenaCobre).Map((System.Func<Recipe, string>)((Recipe r) => r.Id)), Comprobar.Contains(MetalItems.LingoteCobre));
                Comprobar.Expect(c.LearnFrom(MetalItems.LingoteHierro).Map((System.Func<Recipe, string>)((Recipe r) => r.Id)), Comprobar.ContainsAll(DartList<object>.Of(new object[] { MetalItems.HachaHierro, MetalItems.PicoHierro })));
            });
            Comprobar.Test("tiempo por unidad: el de la receta o el de su estación", () =>
            {
                Comprobar.Expect(StationRules.SecondsOf(Recipes.ById(MetalItems.LingoteHierro)), 12L);
                Comprobar.Expect(StationRules.SecondsOf(Recipes.ById(MetalItems.Tela)), 6L);
                Comprobar.Expect(StationRules.SecondsOf(Recipes.ById(TravelRules.Crystal)), 6L);
            });
        });
        Comprobar.Group("el hierro rinde más (§2.1)", () =>
        {
            // Desde la fase A el hacha de hierro vale ×2 (golpes 3 → 1,5,
            // `progresion_y_automatizacion.md` §2.1).
            Comprobar.Test("el hacha de hierro tumba en 4 lo que la de pedernal en 8", () =>
            {
                Comprobar.Expect(ChopTuning.HitsToFell(0.3), 8L);
                Comprobar.Expect(ToolPower.HitsWith(Items.Hacha, 8L), 8L);
                Comprobar.Expect(ToolPower.HitsWith(MetalItems.HachaHierro, 8L), 4L);
                Comprobar.Expect(ToolPower.HitsWith(MetalItems.HachaHierro, 4L), 2L);
            });
            Comprobar.Test("el pico de hierro parte en menos golpes", () =>
            {
                Comprobar.Expect(ToolPower.HitsWith(MetalItems.PicoHierro, 6L), 4L);
                Comprobar.Expect(ToolPower.IsPick(MetalItems.PicoHierro), Comprobar.IsTrue);
                Comprobar.Expect(ToolPower.IsAxe(MetalItems.HachaHierro), Comprobar.IsTrue);
                Comprobar.Expect(ToolPower.Of("pico_piedra"), 1L);
            });
        });
        Comprobar.Group("la cola (§4)", () =>
        {
            Comprobar.Test("encargar con adelanto: sale de mi mochila", () =>
            {
                var r = new StationsTestRoom();
                r.Ask(new DartMap<string, object>
                {
                    { "k", "est_pedir" },
                    { "i", 10L },
                    { "r", MetalItems.LingoteCobre },
                    { "n", 2L },
                    { "j", "1" },
                    { "inv", new DartMap<string, long> { { MetalItems.MenaCobre, 9L } } },
                });
                var q = r.State.Queues[10L];
                Comprobar.Expect(((StationOrder)(object)q.Orders.Single).Left, 2L);
                // Nunca más de lo que pide el pedido entero.
                Comprobar.Expect(((StationOrder)(object)q.Orders.Single).Paid, new DartMap<string, long> { { MetalItems.MenaCobre, 4L } });
                Comprobar.Expect(r.GuestSpent, new DartMap<string, long> { { MetalItems.MenaCobre, 4L } });
                Comprobar.Expect(r.HostSpent, Comprobar.IsEmpty);
            });
            Comprobar.Test("una receta de otra estación no se encarga", () =>
            {
                var r = new StationsTestRoom();
                Comprobar.Expect(r.Ask(new DartMap<string, object>
                {
                    { "k", "est_pedir" },
                    { "i", 11L },
                    { "r", MetalItems.LingoteCobre },
                    { "n", 1L },
                    { "j", "1" },
                }), Comprobar.IsEmpty);
                Comprobar.Expect(r.Ask(new DartMap<string, object> { { "k", "est_pedir" }, { "i", 99L }, { "r", "tela" }, { "n", 1L } }), Comprobar.IsEmpty);
            });
            Comprobar.Test(("sin nadie que atienda no avanza; atendiendo, termina y llega a " + "quien la encargó"), () =>
            {
                var r = new StationsTestRoom();
                r.Ask(new DartMap<string, object>
                {
                    { "k", "est_pedir" },
                    { "i", 10L },
                    { "r", MetalItems.LingoteCobre },
                    { "n", 1L },
                    { "j", "1" },
                    { "inv", new DartMap<string, long> { { MetalItems.MenaCobre, 2L }, { Items.Madera, 1L } } },
                });
                r.Run(30.0);
                Comprobar.Expect(r.State.Queues[10L].Unit, Comprobar.IsNull);
                r.Ask(new DartMap<string, object> { { "k", "est_atender" }, { "i", 10L }, { "j", "1" }, { "on", true } });
                r.Run(5.0);
                Comprobar.Expect(r.State.Queues[10L].Unit.Progress, Comprobar.CloseTo(0.5, 0.02));
                Comprobar.Expect(r.Guest.Queues[10L].Unit.Progress, Comprobar.CloseTo(0.5, 0.02));
                r.Run(5.2);
                Comprobar.Expect(r.GuestGot, new DartMap<string, long> { { MetalItems.LingoteCobre, 1L } });
                Comprobar.Expect(r.State.Queues[10L].Idle, Comprobar.IsTrue);
            });
            Comprobar.Test(("sin adelanto toma de los cofres; lo hecho va al cofre si quien " + "encargó no atiende"), () =>
            {
                var r = new StationsTestRoom();
                r.Build.Chests[12L].Add("lana", 4L);
                r.GuestBuild.Chests[12L].Add("lana", 4L);
                r.Ask(new DartMap<string, object>
                {
                    { "k", "est_pedir" },
                    { "i", 11L },
                    { "r", "tela" },
                    { "n", 2L },
                    { "j", "1" },
                });
                r.Ask(new DartMap<string, object> { { "k", "est_atender" }, { "i", 11L }, { "w", "c:7" }, { "on", true } });
                r.Run(0.1);
                Comprobar.Expect(r.Build.Chests[12L].Count("lana"), 2L);
                // Una ayudante vale ×0,75: 6 s / 0,75 = 8 s por tela.
                r.Run(16.2);
                foreach (var b in DartList<BuildState>.Of(new BuildState[] { r.Build, r.GuestBuild }))
                {
                    Comprobar.Expect(b.Chests[12L].Count("lana"), 0L);
                    Comprobar.Expect(b.Chests[12L].Count(MetalItems.Tela), 2L);
                }
                Comprobar.Expect(r.GuestGot, Comprobar.IsEmpty);
            });
            Comprobar.Test("faltan materiales: espera y la API lo dice", () =>
            {
                var r = new StationsTestRoom();
                r.Ask(new DartMap<string, object>
                {
                    { "k", "est_pedir" },
                    { "i", 11L },
                    { "r", "tela" },
                    { "n", 1L },
                    { "j", "1" },
                });
                r.Ask(new DartMap<string, object> { { "k", "est_atender" }, { "i", 11L }, { "w", "c:7" }, { "on", true } });
                r.Run(1.0);
                var q = r.State.Queues[11L];
                Comprobar.Expect(q.Unit, Comprobar.IsNull);
                Comprobar.Expect(r.State.CanStart(r.Build, q, ((StationOrder)(object)q.Orders.Single)), Comprobar.IsFalse);
                Comprobar.Expect((((Vector3 At, long? Have, long? Keep, StationOfRecipes Kind, bool Missing, string Recipe, long Station, DartSet<string> Workers))(object)r.State.OpenJobs(r.Build, 1L).Single).Missing, Comprobar.IsTrue);
                r.Build.Chests[12L].Add("lana", 2L);
                (Vector3 At, long? Have, long? Keep, StationOfRecipes Kind, bool Missing, string Recipe, long Station, DartSet<string> Workers) job = (((Vector3 At, long? Have, long? Keep, StationOfRecipes Kind, bool Missing, string Recipe, long Station, DartSet<string> Workers))(object)r.State.OpenJobs(r.Build, 1L).Single);
                Comprobar.Expect(job.Recipe, "tela");
                Comprobar.Expect(job.Missing, Comprobar.IsFalse);
                Comprobar.Expect(job.Workers, DartSet<string>.Of(new string[] { "c:7" }));
                r.Run(0.1);
                Comprobar.Expect(q.Unit, Comprobar.IsNotNull);
            });
            Comprobar.Test("sin cofres ni lugar, lo hecho queda en la bandeja y se recoge", () =>
            {
                var r = new StationsTestRoom(chest: false);
                r.Ask(new DartMap<string, object>
                {
                    { "k", "est_pedir" },
                    { "i", 11L },
                    { "r", "tela" },
                    { "n", 1L },
                    { "j", "1" },
                    { "inv", new DartMap<string, long> { { "lana", 2L } } },
                });
                r.Ask(new DartMap<string, object> { { "k", "est_atender" }, { "i", 11L }, { "w", "c:7" }, { "on", true } });
                r.Run(8.2);
                Comprobar.Expect(r.State.Queues[11L].Tray, new DartMap<string, long> { { MetalItems.Tela, 1L } });
                Comprobar.Expect(r.Guest.Queues[11L].Tray, new DartMap<string, long> { { MetalItems.Tela, 1L } });
                r.Ask(new DartMap<string, object> { { "k", "est_recoger" }, { "i", 11L }, { "j", "0" } });
                Comprobar.Expect(r.HostGot, new DartMap<string, long> { { MetalItems.Tela, 1L } });
                Comprobar.Expect(r.Guest.Queues[11L].Tray, Comprobar.IsEmpty);
            });
            Comprobar.Test("cancelar no pierde nada: adelanto y unidad a medias a la bandeja", () =>
            {
                var r = new StationsTestRoom();
                r.Ask(new DartMap<string, object>
                {
                    { "k", "est_pedir" },
                    { "i", 10L },
                    { "r", MetalItems.LingoteHierro },
                    { "n", 3L },
                    { "j", "1" },
                    { "inv", new DartMap<string, long> { { MetalItems.MenaHierro, 6L }, { Items.Madera, 3L } } },
                });
                r.Ask(new DartMap<string, object> { { "k", "est_atender" }, { "i", 10L }, { "j", "1" }, { "on", true } });
                r.Run(3.0);
                long o = ((StationOrder)(object)r.State.Queues[10L].Orders.Single).Id;
                r.Ask(new DartMap<string, object> { { "k", "est_cancelar" }, { "i", 10L }, { "o", o }, { "j", "1" } });
                Comprobar.Expect(r.State.Queues[10L].Tray, new DartMap<string, long> { { MetalItems.MenaHierro, 6L }, { Items.Madera, 3L } });
                Comprobar.Expect(r.Guest.Queues[10L].Unit, Comprobar.IsNull);
            });
            Comprobar.Test("a lo sumo 8 pedidos y 20 por pedido", () =>
            {
                var r = new StationsTestRoom();
                for (long i = 0; i < 10; i++)
                {
                    r.Ask(new DartMap<string, object>
                    {
                        { "k", "est_pedir" },
                        { "i", 11L },
                        { "r", "tela" },
                        { "n", 99L },
                        { "j", "1" },
                    });
                }
                var q = r.State.Queues[11L];
                Comprobar.Expect(q.Orders.Length, StationRules.MaxOrders);
                Comprobar.Expect(((StationOrder)(object)q.Orders.First).Left, StationRules.MaxPerOrder);
            });
            Comprobar.Test("dos que atienden suman, hasta ×2; la gente vale como ayudante", () =>
            {
                var q = new StationQueue(1L);
                q.Workers.AddAll(DartList<string>.Of(new string[] { "1", "2", "c:3" }));
                Comprobar.Expect(q.Speed, StationRules.MaxSpeed);
                q.Workers.Remove("2");
                Comprobar.Expect(q.Speed, 1.75);
                var o3_ = q.Workers;
                o3_.Clear();
                o3_.Add("h:4");
                Comprobar.Expect(q.Speed, StationRules.HelperSpeed);
            });
            Comprobar.Test(("permanente: hace mientras en los cofres haya menos de lo pedido " + "(granja.md §9.7)"), () =>
            {
                var r = new StationsTestRoom();
                foreach (var b in DartList<BuildState>.Of(new BuildState[] { r.Build, r.GuestBuild }))
                {
                    b.Chests[12L].Add("lana", 10L);
                    b.Chests[12L].Add(MetalItems.Tela, 1L);
                }
                r.Ask(new DartMap<string, object>
                {
                    { "k", "est_pedir" },
                    { "i", 11L },
                    { "r", "tela" },
                    { "n", 1L },
                    { "m", 3L },
                    { "j", "1" },
                    { "inv", new DartMap<string, long> { { "lana", 4L } } },
                });
                var o = ((StationOrder)(object)r.State.Queues[11L].Orders.Single);
                Comprobar.Expect(o.Keep, 3L);
                // Sin adelanto: todo de los cofres.
                Comprobar.Expect(o.Paid, Comprobar.IsEmpty);
                Comprobar.Expect(r.GuestSpent, Comprobar.IsEmpty);
                (Vector3 At, long? Have, long? Keep, StationOfRecipes Kind, bool Missing, string Recipe, long Station, DartSet<string> Workers) job = (((Vector3 At, long? Have, long? Keep, StationOfRecipes Kind, bool Missing, string Recipe, long Station, DartSet<string> Workers))(object)r.State.OpenJobs(r.Build, 1L).Single);
                Comprobar.Expect((job.Keep, job.Have), (3L, 1L));
                r.Ask(new DartMap<string, object> { { "k", "est_atender" }, { "i", 11L }, { "w", "h:5" }, { "on", true } });
                r.Run(30.0);
                // Hizo 2 y espera: el pedido sigue, sin faltar nada.
                Comprobar.Expect(r.Build.Chests[12L].Count(MetalItems.Tela), 3L);
                Comprobar.Expect(r.Build.Chests[12L].Count("lana"), 6L);
                Comprobar.Expect(((StationOrder)(object)r.State.Queues[11L].Orders.Single).Keep, 3L);
                Comprobar.Expect(r.State.Lacks(r.Build, r.State.Queues[11L], o), Comprobar.IsFalse);
                Comprobar.Expect(r.State.OpenJobs(r.Build, 1L), Comprobar.IsEmpty);
                // Al sacar una tela del cofre, vuelve a hacer.
                foreach (var b in DartList<BuildState>.Of(new BuildState[] { r.Build, r.GuestBuild }))
                {
                    b.Chests[12L].Remove(MetalItems.Tela, 1L);
                }
                r.Run(8.2);
                Comprobar.Expect(r.Build.Chests[12L].Count(MetalItems.Tela), 3L);
                Comprobar.Expect(r.Guest.ToJson(), r.State.ToJson());
                // Se guarda.
                var back = new StationState();
                back.LoadJson(r.State.ToJson());
                Comprobar.Expect(((StationOrder)(object)back.Queues[11L].Orders.Single).Keep, 3L);
            });
            Comprobar.Test("desarmar la estación devuelve todo a los cofres", () =>
            {
                var r = new StationsTestRoom();
                r.Ask(new DartMap<string, object>
                {
                    { "k", "est_pedir" },
                    { "i", 11L },
                    { "r", "tela" },
                    { "n", 2L },
                    { "j", "1" },
                    { "inv", new DartMap<string, long> { { "lana", 4L } } },
                });
                r.Ask(new DartMap<string, object> { { "k", "est_atender" }, { "i", 11L }, { "j", "1" }, { "on", true } });
                r.Run(1.0);
                foreach (var b in DartList<BuildState>.Of(new BuildState[] { r.Build, r.GuestBuild }))
                {
                    b.Apply(new DartMap<string, object> { { "k", "desarmada" }, { "i", 11L }, { "s", b.Seq + 100 } }, me: "9");
                }
                r.Run(0.1);
                Comprobar.Expect(r.State.Queues.ContainsKey(11L), Comprobar.IsFalse);
                Comprobar.Expect(r.Guest.Queues.ContainsKey(11L), Comprobar.IsFalse);
                Comprobar.Expect(r.Build.Chests[12L].Count("lana"), 4L);
                Comprobar.Expect(r.GuestBuild.Chests[12L].Count("lana"), 4L);
            });
        });
        Comprobar.Group("guardado y coop (§5)", () =>
        {
            Comprobar.Test("guardar y cargar deja la cola igual, sin quién atiende", () =>
            {
                var r = new StationsTestRoom();
                r.Ask(new DartMap<string, object>
                {
                    { "k", "est_pedir" },
                    { "i", 10L },
                    { "r", MetalItems.LingoteCobre },
                    { "n", 3L },
                    { "j", "1" },
                    { "inv", new DartMap<string, long> { { MetalItems.MenaCobre, 6L }, { Items.Madera, 3L } } },
                });
                r.Ask(new DartMap<string, object> { { "k", "est_atender" }, { "i", 10L }, { "j", "1" }, { "on", true } });
                r.Run(4.0);
                var saved = r.State.ToJson();
                var back = new StationState();
                back.LoadJson(saved);
                var q = back.Queues[10L];
                Comprobar.Expect(((StationOrder)(object)q.Orders.Single).Left, 3L);
                Comprobar.Expect(((StationOrder)(object)q.Orders.Single).Paid, new DartMap<string, long> { { MetalItems.MenaCobre, 4L }, { Items.Madera, 2L } });
                Comprobar.Expect(q.Unit.Progress, Comprobar.CloseTo(0.4, 0.02));
                Comprobar.Expect(q.Workers, Comprobar.IsEmpty);
                Comprobar.Expect(back.ToJson(), saved);
                // Un invitado que llega recibe quién atiende.
                var live = new StationState();
                live.LoadJson(r.State.ToJson(live: true));
                Comprobar.Expect(live.Queues[10L].Workers, DartSet<string>.Of(new string[] { "1" }));
            });
            Comprobar.Test("un invitado que aplica los mismos cambios queda igual", () =>
            {
                var r = new StationsTestRoom();
                r.Build.Chests[12L].Add("lana", 6L);
                r.GuestBuild.Chests[12L].Add("lana", 6L);
                r.Ask(new DartMap<string, object>
                {
                    { "k", "est_pedir" },
                    { "i", 11L },
                    { "r", "tela" },
                    { "n", 3L },
                    { "j", "0" },
                });
                r.Ask(new DartMap<string, object> { { "k", "est_atender" }, { "i", 11L }, { "w", "c:2" }, { "on", true } });
                r.Run(10.0);
                r.Ask(new DartMap<string, object> { { "k", "est_atender" }, { "i", 11L }, { "w", "c:2" }, { "on", false } });
                Comprobar.Expect(r.Guest.ToJson(), r.State.ToJson());
                Comprobar.Expect(r.GuestBuild.Chests[12L].ToJson(), r.Build.Chests[12L].ToJson());
            });
            Comprobar.Test("los cambios viejos (repetidos) no se aplican dos veces", () =>
            {
                var r = new StationsTestRoom();
                var c = r.Ask(new DartMap<string, object>
                {
                    { "k", "est_pedir" },
                    { "i", 11L },
                    { "r", "tela" },
                    { "n", 1L },
                    { "j", "1" },
                });
                r.State.Apply(((DartMap<string, object>)(object)c.Single), r.Build, me: "0");
                Comprobar.Expect(r.State.Queues[11L].Orders.Length, 1L);
            });
        });
    }
}
