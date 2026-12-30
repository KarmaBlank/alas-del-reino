// Traducido de test/features/stations/tiers_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Stations;
using Inventory = global::Worldloom.Features.Inventory.Domain.Inventory;


/// <summary>
/// Solo el anfitrión (las pruebas de cola de `stations_test.dart` ya
/// miran que el invitado imite).
/// </summary>
public partial class Kiln
{
    public readonly BuildState Build = TiersTestLib._base();
    public readonly StationState State = new StationState();
    private StationAuthority HostLate;
    private bool HostLateSet;
    public StationAuthority Host
    {
        get
        {
            if (!HostLateSet) { HostLate = new StationAuthority(State, Build, host: "0"); HostLateSet = true; }
            return HostLate;
        }
        set { HostLate = value; HostLateSet = true; }
    }

    public void Ask(DartMap<string, object> r)
    {
        foreach (var c in Host.Handle(r))
        {
            State.Apply(c, Build, me: "0");
        }
    }

    public void Run(double seconds)
    {
        for (double t = 0.0; t < seconds - 1e-9; t += 0.1)
        {
            foreach (var c in Host.Tick(0.1))
            {
                State.Apply(c, Build, me: "0");
            }
        }
    }

    public long Chest(string id)
    {
        return Build.Chests[12L].Count(id);
    }
}
public static partial class TiersTestLib
{

    /// <summary>Una base con un horno (pieza 10) y un cofre (12).</summary>
    public static BuildState _base()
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
        put(12L, "cofre", 0.0);
        return b;
    }

    public static void MainOf()
    {
        Comprobar.Group("tiers (progresion_y_automatizacion.md §2.1)", () =>
        {
            Comprobar.Test("cada pico rompe lo de su tier; con piedra no se pica hierro", () =>
            {
                Comprobar.Expect(ToolTiers.CanBreak(ToolTiers.PicoPiedra, DigMaterial.Copper), Comprobar.IsTrue);
                Comprobar.Expect(ToolTiers.CanBreak(ToolTiers.PicoPiedra, DigMaterial.Coal), Comprobar.IsTrue);
                Comprobar.Expect(ToolTiers.CanBreak(ToolTiers.PicoPiedra, DigMaterial.Iron), Comprobar.IsFalse);
                Comprobar.Expect(ToolTiers.CanBreak(MetalItems.PicoCobre, DigMaterial.Iron), Comprobar.IsTrue);
                Comprobar.Expect(ToolTiers.CanBreak(MetalItems.PicoCobre, DigMaterial.Crystal), Comprobar.IsFalse);
                Comprobar.Expect(ToolTiers.CanBreak(MetalItems.PicoHierro, DigMaterial.Crystal), Comprobar.IsTrue);
                // Tierra y arena, con cualquier cosa.
                Comprobar.Expect(ToolTiers.CanBreak(null, DigMaterial.Soil), Comprobar.IsTrue);
                Comprobar.Expect(ToolTiers.TooHard(DigMaterial.Iron), Comprobar.Contains("cobre"));
            });
            Comprobar.Test("golpes del hacha: 3 / 2,5 / 2 / 1,5 por árbol de 3", () =>
            {
                double hits(string id)
                {
                    return 3L / ToolTiers.Power(id);
                }
                Comprobar.Expect(hits(ToolTiers.HachaPedernal), 3L);
                Comprobar.Expect(hits(ToolTiers.HachaRoca), 2.5);
                Comprobar.Expect(hits(ToolTiers.HachaCobre), 2L);
                Comprobar.Expect(hits(ToolTiers.HachaHierro), 1.5);
                Comprobar.Expect(ToolPower.IsAxe(ToolTiers.HachaCobre), Comprobar.IsTrue);
                Comprobar.Expect(ToolPower.IsPick(ToolTiers.PicoCobre), Comprobar.IsTrue);
                Comprobar.Expect(ToolPower.IsPick(ToolTiers.HachaCobre), Comprobar.IsFalse);
            });
            Comprobar.Test("el pico más alto parte más rápido", () =>
            {
                Comprobar.Expect(ToolTiers.Power(ToolTiers.PicoPiedra), 1L);
                Comprobar.Expect(ToolTiers.Power(ToolTiers.PicoCobre), Comprobar.GreaterThan(ToolTiers.Power(ToolTiers.PicoPiedra)));
                Comprobar.Expect(ToolTiers.Power(ToolTiers.PicoHierro), Comprobar.GreaterThan(ToolTiers.Power(ToolTiers.PicoCobre)));
            });
            Comprobar.Test("área de la azada: 1, 1×3, 3×3", () =>
            {
                Comprobar.Expect(ToolTiers.HoeStamp(ToolTiers.Azada, (4L, 4L)), DartList<(long, long)>.Of(new (long, long)[] { (4L, 4L) }));
                Comprobar.Expect(ToolTiers.HoeStamp(ToolTiers.AzadaCobre, (4L, 4L)).Length, 3L);
                Comprobar.Expect(ToolTiers.HoeStamp(ToolTiers.AzadaHierro, (4L, 4L)).Length, 9L);
                Comprobar.Expect(ToolTiers.HoeStamp(ToolTiers.AzadaHierro, (4L, 4L)), Comprobar.Contains((3L, 5L)));
                Comprobar.Expect(ToolTiers.HoeRectMax(ToolTiers.Azada), Comprobar.LessThan(ToolTiers.HoeRectMax(ToolTiers.AzadaHierro)));
            });
            Comprobar.Test("regadera: 3×3 hasta 5×5, más cargas desde el cobre", () =>
            {
                Comprobar.Expect(ToolTiers.Square((0L, 0L), ToolTiers.CanSide(ToolTiers.Regadera)).Length, 9L);
                Comprobar.Expect(ToolTiers.Square((0L, 0L), ToolTiers.CanSide(ToolTiers.RegaderaHierro)).Length, 25L);
                Comprobar.Expect(ToolTiers.CanCharges(ToolTiers.Regadera), 10L);
                Comprobar.Expect(ToolTiers.CanCharges(ToolTiers.RegaderaCobre), 20L);
            });
            Comprobar.Test("las herramientas de tier son objetos con receta", () =>
            {
                foreach ((string Id, ToolKind Kind, long Tier) t in ToolTiers.All)
                {
                    Comprobar.Expect(Items.IsKnown(t.Id), Comprobar.IsTrue, reason: t.Id);
                    Comprobar.Expect(Recipes.ById(t.Id), Comprobar.IsNotNull, reason: t.Id);
                }
                Comprobar.Expect(Recipes.ById(ToolTiers.PicoCobre).Station, StationOfRecipes.Anvil);
                Comprobar.Expect(Recipes.ById(ToolTiers.HachaRoca).Station, StationOfRecipes.Hand);
            });
        });
        Comprobar.Group("carbón (§2)", () =>
        {
            Comprobar.Test("hay vetas de carbón hondo, y nada arriba", () =>
            {
                Comprobar.Expect(DigOres.Share(7L, DigMaterial.Coal, 0.5), 0L);
                Comprobar.Expect(DigOres.Share(7L, DigMaterial.Coal, 4.0), Comprobar.GreaterThan(0.01));
                Comprobar.Expect(DigRules.YieldOf(DigMaterial.Coal), DigItems.CarbonMineral);
                Comprobar.Expect(Items.IsKnown(DigItems.CarbonMineral), Comprobar.IsTrue);
            });
            Comprobar.Test("el carbón vegetal: madera en el horno, sin combustible aparte", () =>
            {
                var r = Recipes.ById(Items.Carbon);
                Comprobar.Expect(r.Station, StationOfRecipes.Kiln);
                Comprobar.Expect(Fuel.NeedOf(r), 0L);
            });
        });
        Comprobar.Group("combustible agnóstico (§2)", () =>
        {
            Comprobar.Test("cualquier objeto con valor sirve; lo que sobra queda de calor", () =>
            {
                Comprobar.Expect(Fuel.Cover(1.0, new DartMap<string, long> { { "carbon_mineral", 1L } }).Value.Heat, 4L);
                Comprobar.Expect(Fuel.Cover(1.0, new DartMap<string, long> { { "palo", 4L } }).Value.Take, new DartMap<string, long> { { "palo", 4L } });
                Comprobar.Expect(Fuel.Cover(1.0, new DartMap<string, long> { { "palo", 3L } }), Comprobar.IsNull);
                Comprobar.Expect(Fuel.Cover(1.0, new DartMap<string, long> { { "piedra", 9L } }), Comprobar.IsNull);
            });
            Comprobar.Test("el lingote pide combustible: de los cofres si no lo adelantas", () =>
            {
                var k = new Kiln();
                k.Build.Chests[12L].Add(MetalItems.MenaHierro, 4L);
                k.Ask(new DartMap<string, object>
                {
                    { "k", "est_pedir" },
                    { "i", 10L },
                    { "r", MetalItems.LingoteHierro },
                    { "n", 2L },
                    { "j", "0" },
                });
                k.Ask(new DartMap<string, object> { { "k", "est_atender" }, { "i", 10L }, { "w", "c:1" }, { "on", true } });
                k.Run(5.0);
                // Sin combustible no empieza.
                Comprobar.Expect(k.State.Queues[10L].Unit, Comprobar.IsNull);
                k.Build.Chests[12L].Add("carbon", 1L);
                k.Run(40.0);
                // Un carbón (2 de calor) alcanza para dos lingotes.
                Comprobar.Expect(k.Chest("carbon"), 0L);
                Comprobar.Expect(k.Chest(MetalItems.LingoteHierro), 2L);
                Comprobar.Expect(k.State.Queues[10L].Heat, Comprobar.CloseTo(0L, 1e-9));
            });
            Comprobar.Test("el adelanto lleva el combustible justo", () =>
            {
                var k = new Kiln();
                k.Ask(new DartMap<string, object>
                {
                    { "k", "est_pedir" },
                    { "i", 10L },
                    { "r", MetalItems.LingoteCobre },
                    { "n", 2L },
                    { "j", "0" },
                    { "inv", new DartMap<string, long> { { MetalItems.MenaCobre, 4L }, { "madera", 9L }, { "carbon", 5L } } },
                });
                Comprobar.Expect(((StationOrder)(object)k.State.Queues[10L].Orders.Single).Paid, new DartMap<string, long> { { MetalItems.MenaCobre, 4L }, { "carbon", 1L } });
            });
            Comprobar.Test("el calor sobrante se guarda", () =>
            {
                var q = new StationQueue(3L);
                q.Heat = 1.5;
                var s = new StationState();
                s.LoadJson(new DartMap<string, object>
                {
                    { "colas", DartList<DartMap<string, object>>.Of(new DartMap<string, object>[] { q.ToJson() }) },
                });
                Comprobar.Expect(s.Queues[3L].Heat, 1.5);
            });
        });
    }
}
