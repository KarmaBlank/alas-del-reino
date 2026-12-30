// Traducido de test/features/building/rules_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Building;
using Inventory = global::Worldloom.Features.Inventory.Domain.Inventory;
using Pieces = global::Worldloom.Features.Building.Domain.Pieces;

public static partial class RulesTestLib
{

    public static void MainOf()
    {
        Comprobar.Group("Macetas (§10)", () =>
        {
            var def = ((PlantDef)(object)Plants.All.First);
            Comprobar.Test("crece con el tiempo y regar la apura", () =>
            {
                var dry = new PotState();
                dry.PlantNow(def.Id, 0.0);
                var wet = new PotState();
                wet.PlantNow(def.Id, 0.0);
                wet.Water(0.0);
                double t = def.GrowSec / 3L;
                Comprobar.Expect(dry.Growth(t), Comprobar.CloseTo((double)1L / 3L, 1e-9));
                Comprobar.Expect(wet.Growth(t), Comprobar.GreaterThan(dry.Growth(t)));
                Comprobar.Expect(dry.Ripe(def.GrowSec), Comprobar.IsTrue);
                Comprobar.Expect(dry.Stage(0.0), 0L);
                Comprobar.Expect(new PotState().Stage(0.0), -1L);
            });
            Comprobar.Test("cosecha: 2 frutos y semillas", () =>
            {
                var h = PotState.Harvest(def, 5L);
                Comprobar.Expect(h.Get(def.Crop), 2L);
                Comprobar.Expect(h.Get(def.Seed), Comprobar.InInclusiveRange(1L, 2L));
            });
            Comprobar.Test("las 12 plantas tienen semilla y fruto en el catálogo", () =>
            {
                Comprobar.Expect(Plants.All, Comprobar.HasLength(12L));
                foreach (var p in Plants.All)
                {
                    Comprobar.Expect(Items.Of(p.Seed).Id, p.Seed);
                    Comprobar.Expect(Items.Of(p.Crop).Id, p.Crop);
                    Comprobar.Expect(Plants.OfSeed(p.Seed), Comprobar.Same(p));
                }
            });
            Comprobar.Test("la sala planta, riega y cosecha", () =>
            {
                var s = new BuildState();
                s.Apply(new DartMap<string, object>
                {
                    { "k", "fundada" },
                    { "b", 1L },
                    { "c", DartList<long>.Of(new long[] { 0L, 1L, 0L }) },
                    { "u", DartList<long>.Of(new long[] { 0L, 1L, 0L }) },
                });
                s.Apply(new DartMap<string, object>
                {
                    { "k", "construida" },
                    { "i", 2L },
                    { "b", 1L },
                    { "o", Pieces.Maceta },
                    { "x", 0.0 },
                    { "z", 0.0 },
                    { "h", 0.0 },
                    { "g", 0.0 },
                    { "j", "1" },
                    { "inv", new DartMap<object, object>() },
                });
                s.Apply(new DartMap<string, object>
                {
                    { "k", "plantada" },
                    { "m", 2L },
                    { "p", def.Id },
                    { "j", "1" },
                    { "t", 10.0 },
                });
                Comprobar.Expect(s.Pots[2L].Plant, def.Id);
                s.Apply(new DartMap<string, object>
                {
                    { "k", "regada" },
                    { "m", DartList<long>.Of(new long[] { 2L }) },
                    { "t", 20.0 },
                });
                Comprobar.Expect(s.Pots[2L].WateredAt(30.0), Comprobar.IsTrue);
                var fx = s.Apply(new DartMap<string, object>
                {
                    { "k", "cosechada" },
                    { "m", 2L },
                    { "j", "1" },
                    { "o", new DartMap<string, long> { { def.Crop, 2L } } },
                    { "t", 10L + def.GrowSec },
                }, me: "1");
                Comprobar.Expect(fx.Gained.Get(def.Crop), 2L);
                Comprobar.Expect(s.Pots[2L].Plant, Comprobar.IsNull);
            });
        });
        Comprobar.Group("Establo (§9)", () =>
        {
            Comprobar.Test("cada elemento ayuda en lo suyo", () =>
            {
                Comprobar.Expect(StableHelp.JobsFor(DartList<CreatureElement>.Of(new CreatureElement[] { CreatureElement.Plant })), DartSet<HelpJob>.Of(new HelpJob[] { HelpJob.Berries }));
                Comprobar.Expect(StableHelp.JobsFor(DartList<CreatureElement>.Of(new CreatureElement[] { CreatureElement.Fire, CreatureElement.Water })), DartSet<HelpJob>.Of(new HelpJob[] { HelpJob.Light, HelpJob.Water }));
                // Minar lo hace la granja (`granja.md` §9).
                Comprobar.Expect(StableHelp.Trip(DartSet<HelpJob>.Of(new HelpJob[] { HelpJob.Stones }), 1L).Get("piedra"), Comprobar.IsNull);
                Comprobar.Expect(StableHelp.Trip(DartSet<HelpJob>.Of(new HelpJob[] { HelpJob.Feathers }), 31L).Get("pluma"), 1L);
            });
            Comprobar.Test("una vuelta cada 120 s", () =>
            {
                Comprobar.Expect(StableHelp.TripsBetween(0.0, 119.0), 0L);
                Comprobar.Expect(StableHelp.TripsBetween(100.0, 250.0), 2L);
                Comprobar.Expect(StableHelp.TripsBetween(300.0, 200.0), 0L);
            });
        });
        Comprobar.Group("Viaje rápido (§7)", () =>
        {
            Comprobar.Test("un cristal cada 10 000 u, mínimo uno", () =>
            {
                var a = Vector3.Create(0.0, 12500.0, 0.0);
                Comprobar.Expect(TravelRules.Cost(a, Vector3.Create(0.0, 12500.0, 5.0)), 1L);
                var far = Vector3.Create(0.0, 12500.0, 0.0);
                far.ApplyAxisAngle(Vector3.Create(1.0, 0.0, 0.0), (double)25000L / 12500L);
                far.Normalize();
                far.Scale(12500.0);
                Comprobar.Expect(TravelRules.Cost(a, far), 3L);
                // A un santuario, gratis; a una fogata, no.
                Comprobar.Expect(TravelRules.CostTo(a, new TravelSpot("s:1", "S", far, shrine: true)), 0L);
                Comprobar.Expect(TravelRules.CostTo(a, new TravelSpot("f:1", "F", far)), 3L);
            });
            Comprobar.Test("destinos sin el lugar propio, del más cerca al más lejos", () =>
            {
                var from = Vector3.Create(0.0, 12500.0, 0.0);
                Vector3 at(double z)
                {
                    return (D.Also(Vector3.Create(0.0, 12500.0, z), o1_ => { o1_.Normalize(); })) * 12500.0;
                }
                var list = TravelRules.Destinations(from, DartList<TravelSpot>.Of(new TravelSpot[]
                {
                    new TravelSpot("f:1", "Aquí", at(1.0)),
                    new TravelSpot("f:2", "Lejos", at(900.0)),
                    new TravelSpot("f:3", "Cerca", at(40.0)),
                }));
                Comprobar.Expect(list.Map((System.Func<TravelSpot, string>)((TravelSpot s) => s.Name)), DartList<string>.Of(new string[] { "Cerca", "Lejos" }));
            });
        });
        Comprobar.Group("Equipo del ave (§8, `fauna_por_planeta.md` §5)", () =>
        {
            Comprobar.Test("poner, cambiar y sacar; dos amuletos", () =>
            {
                var g = new Gear();
                var b = GearBody.Bird;
                Comprobar.Expect(g.Equip("madera", b).Ok, Comprobar.IsFalse);
                Comprobar.Expect(g.Equip(GearItems.AmuletoAliento, b).Previous, Comprobar.IsNull);
                // El segundo va al otro hueco: los dos suman.
                Comprobar.Expect(g.Equip(GearItems.AmuletoPlaneo, b).Previous, Comprobar.IsNull);
                Comprobar.Expect(g.Effects.GlideSink, Comprobar.LessThan(1L));
                Comprobar.Expect(g.Effects.MaxStamina, Comprobar.CloseTo(1.2, 1e-9));
                // Con los dos llenos, cambia el primero.
                Comprobar.Expect(g.Equip(GearItems.AmuletoSaciedad, b).Previous, GearItems.AmuletoAliento);
                Comprobar.Expect(g.Unequip(GearSlot.Amulet, 1L), GearItems.AmuletoPlaneo);
            });
            Comprobar.Test("alforjas con cosas no se sacan; ida y vuelta por JSON", () =>
            {
                var g = new Gear();
                g.Equip(GearItems.Alforjas, GearBody.Bird);
                Comprobar.Expect(g.Effects.ExtraSlots, Gear.BagSlots);
                g.Bags.Add("madera", 4L);
                Comprobar.Expect(g.Unequip(GearSlot.Bags), Comprobar.IsNull);
                var copy = new Gear();
                copy.LoadJson(g.ToJson());
                Comprobar.Expect(copy.HasBags, Comprobar.IsTrue);
                Comprobar.Expect(copy.Bags.Count("madera"), 4L);
            });
            Comprobar.Test("las recetas de la mesa de trabajo piden la mesa", () =>
            {
                Comprobar.Expect(BuildingItems.Recipes, Comprobar.IsNotEmpty);
                foreach (var r in BuildingItems.Recipes)
                {
                    // Lo de tela se teje en el telar (`estaciones.md` §2).
                    var woven = DartSet<string>.Of(new string[] { GearItems.Alforjas, GearItems.SillaViaje, GearItems.SillaJuncos, GearItems.CintaRoja });
                    Comprobar.Expect(r.Station, woven.Contains(r.Result) ? StationOfRecipes.Loom : StationOfRecipes.Workbench);
                    Comprobar.Expect(Recipes.All, Comprobar.Contains(r));
                }
            });
        });
        Comprobar.Group("Presupuesto (v2 §13)", () =>
        {
            Comprobar.Test("una InstancedMesh por tipo: el catálogo entero entra en 128", () =>
            {
                // Cada tipo de pieza y las dos de las plantas; solo se dibujan los
                // tipos en uso (una malla sin instancias sale de la escena). El
                // presupuesto es por tipo en uso (§13); este tope solo vigila que el
                // catálogo no crezca sin mirar (64 → 72 con la leñera, fase B de
                // `progresion_y_automatizacion.md`; 72 → 96 con el kit de v3,
                // `construccion_v3.md` §10: lo que cuenta es lo visible por obra;
                // 96 → 128 con la etapa 2b).
                Comprobar.Expect(Pieces.All.Length + 2, Comprobar.LessThanOrEqualTo(128L));
                Comprobar.Expect(PieceRecords.FruitPrototype, Pieces.All.Length + 1);
            });
            Comprobar.Test("lo que choca: paredes con tres cápsulas, el suelo nada", () =>
            {
                var b = new BuildBase(1L, Vector3.Create(0.0, 12500.0, 0.0), Vector3.Create(0.0, 1.0, 0.0), "A");
                PieceRecord p(string type)
                {
                    return new PieceRecord(id: 1L, @base: 1L, type: type, x: 0.2, z: 0.0, h: 0.0, yaw: 0.0, author: "", born: 0.0);
                }
                Comprobar.Expect(PieceRecords.Solids(b, DartList<PieceRecord>.Of(new PieceRecord[] { p(Pieces.Suelo) })), Comprobar.IsEmpty);
                Comprobar.Expect(PieceRecords.Solids(b, DartList<PieceRecord>.Of(new PieceRecord[] { p(Pieces.Pared) })).Length, 3L * 9L);
            });
            Comprobar.Test("la planta muestra fruto desde la mitad", () =>
            {
                var b = new BuildBase(1L, Vector3.Create(0.0, 12500.0, 0.0), Vector3.Create(0.0, 1.0, 0.0), "A");
                var pot = new PieceRecord(id: 1L, @base: 1L, type: Pieces.Maceta, x: 0.0, z: 0.0, h: 0.0, yaw: 0.0, author: "", born: 0.0);
                Comprobar.Expect(PieceRecords.PlantRecords(b, pot, ((PlantDef)(object)Plants.All.First), 0.3), Comprobar.HasLength(1L));
                Comprobar.Expect(PieceRecords.PlantRecords(b, pot, ((PlantDef)(object)Plants.All.First), 0.8), Comprobar.HasLength(2L));
            });
        });
    }
}
