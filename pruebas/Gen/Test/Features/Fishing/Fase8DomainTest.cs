// Traducido de test/features/fishing/fase8_domain_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Fishing;
using Inventory = global::Worldloom.Features.Inventory.Domain.Inventory;


/// <summary>Suelo plano a radio fijo y sin agua.</summary>
public partial class Fase8DomainTestFlat : AnimalGround
{
    public readonly double R;

    public Fase8DomainTestFlat(double r)
    {
        this.R = r;
    }

    public double FloorRadius(Vector3 d)
    {
        return R;
    }

    public bool IsWater(Vector3 d)
    {
        return false;
    }
}
public static partial class Fase8DomainTestLib
{

    public static void MainOf()
    {
        Comprobar.Group("minijuego de pesca: lance y picada (pesca_y_cocina.md §4.2.1)", () =>
        {
            var trucha = new FishCatch(new FishDef("t", "T", FishWater.Fresh, FishRarity.Common, minCm: 1L, maxCm: 2L, color: 0L), 1L);
            FishingMinigame cast(System.Func<double> r)
            {
                var g = new FishingMinigame(r);
                g.Press();
                for (long i = 0; i < 30; i++)
                {
                    g.Tick((double)1L / 30L);
                }
                Comprobar.Expect(g.Power, Comprobar.CloseTo(((double)30L / 30L) / FishingTuning.ChargeSec, 0.05));
                g.Release();
                Comprobar.Expect(g.Phase, FishPhase.Flying);
                g.Tick(FishingTuning.FlySec + 0.01);
                Comprobar.Expect(g.Phase, FishPhase.Waiting);
                return g;
            }
            Comprobar.Test("tirar durante la espera pierde el pez", () =>
            {
                var g = cast(() => 0.5);
                g.Press();
                Comprobar.Expect(g.Phase, FishPhase.Lost);
                Comprobar.Expect(g.LostReason, Comprobar.Contains("pronto"));
            });
            Comprobar.Test("picada a tiempo clava y empieza la pelea", () =>
            {
                var g = cast(() => 0.0);
                g.Tick(g.BiteAt + 0.01);
                Comprobar.Expect(g.Phase, FishPhase.Bite);
                g.Hook(trucha);
                Comprobar.Expect(g.Phase, FishPhase.Fight);
                Comprobar.Expect(g.Distance, Comprobar.CloseTo(g.CastDistance, 1e-9));
            });
            Comprobar.Test("sin reaccionar en la ventana se va", () =>
            {
                var g = cast(() => 0.0);
                g.Tick(g.BiteAt + 0.01);
                g.Tick(FishingTuning.BiteWindowSec + 0.01);
                Comprobar.Expect(g.Phase, FishPhase.Lost);
            });
        });
        Comprobar.Group("peces (§4.3)", () =>
        {
            Comprobar.Test("agua según altura y hondura", () =>
            {
                Comprobar.Expect(FishCatalog.WaterOf(surfaceAboveSea: 5.0, depth: 1.0), FishWater.Fresh);
                Comprobar.Expect(FishCatalog.WaterOf(surfaceAboveSea: 0.0, depth: 3.0), FishWater.Bay);
                Comprobar.Expect(FishCatalog.WaterOf(surfaceAboveSea: 0.0, depth: 20.0), FishWater.Sea);
                Comprobar.Expect(FishCatalog.WaterOf(surfaceAboveSea: 0.0, depth: 60.0), FishWater.Deep);
            });
            Comprobar.Test("los de noche no pican de día; la rareza sigue los pesos", () =>
            {
                Comprobar.Expect(FishCatalog.Biting(FishWater.Fresh, night: false).Map((System.Func<FishDef, string>)((FishDef f) => f.Id)), Comprobar.IsNot(Comprobar.Contains("pez_luna")));
                Comprobar.Expect(FishCatalog.Biting(FishWater.Fresh, night: true).Map((System.Func<FishDef, string>)((FishDef f) => f.Id)), Comprobar.Contains("pez_luna"));
                var r = new DartRandom(1L);
                long common = 0;
                for (long i = 0; i < 2000; i++)
                {
                    var c = FishCatalog.Roll(FishWater.Sea, night: false, power: 0.0, r1: r.NextDouble(), r2: r.NextDouble());
                    Comprobar.Expect(c.Def.Water, FishWater.Sea);
                    Comprobar.Expect(c.SizeCm, Comprobar.InInclusiveRange(c.Def.MinCm, c.Def.MaxCm));
                    if (c.Def.Rarity == FishRarity.Common)
                    {
                        common++;
                    }
                }
                // Mar de día: común 70 contra raro 22.
                Comprobar.Expect((double)common / 2000, Comprobar.CloseTo((double)70L / 92L, 0.04));
            });
            Comprobar.Test("mar hondo de día solo da el legendario", () =>
            {
                var c = FishCatalog.Roll(FishWater.Deep, night: false, power: 1.0, r1: 0.1, r2: 0.5);
                Comprobar.Expect(c.Def.Id, "dragon");
            });
        });
        Comprobar.Group("fauna (§3)", () =>
        {
            var grid = new SurfaceGrid(12500.0);
            Comprobar.Test("la misma celda da los mismos animales", () =>
            {
                var c = grid.CellOf(Vector3.Create(0.3, 1.0, 0.2));
                for (long k = 0; k < 30; k++)
                {
                    var cell = new SurfaceCell(c.Face, c.I + k, c.J);
                    var a = WildSpawner.SpawnsIn(7L, cell, heightAboveSea: 20.0);
                    var b = WildSpawner.SpawnsIn(7L, cell, heightAboveSea: 20.0);
                    Comprobar.Expect(a.Map((AnimalSpawn s) => s.Id), b.Map((AnimalSpawn s) => s.Id));
                    Comprobar.Expect(a.Map((System.Func<AnimalSpawn, AnimalKind>)((AnimalSpawn s) => s.Def.Kind)), b.Map((System.Func<AnimalSpawn, AnimalKind>)((AnimalSpawn s) => s.Def.Kind)));
                }
            });
            Comprobar.Test("cerca de una base hay menos; en la playa, cangrejos; en el agua, nada", () =>
            {
                var c = grid.CellOf(Vector3.Create(1.0, 0.2, 0.1));
                long far = 0;
                long near = 0;
                for (long k = 0; k < 300; k++)
                {
                    var cell = new SurfaceCell(c.Face, c.I, c.J + k);
                    far += WildSpawner.SpawnsIn(3L, cell, heightAboveSea: 20.0).Length;
                    near += WildSpawner.SpawnsIn(3L, cell, heightAboveSea: 20.0, nearBase: true).Length;
                    foreach (var s in WildSpawner.SpawnsIn(3L, cell, heightAboveSea: 1.0))
                    {
                        Comprobar.Expect(s.Def.Kind, AnimalKind.Crab);
                    }
                    Comprobar.Expect(WildSpawner.SpawnsIn(3L, cell, heightAboveSea: -2.0), Comprobar.IsEmpty);
                }
                Comprobar.Expect(far, Comprobar.GreaterThan(100L));
                Comprobar.Expect((double)near / far, Comprobar.CloseTo(WildSpawner.NearBaseChance, 0.15));
            });
            Comprobar.Test("las celdas cercanas rodean al jugador y la dirección vuelve a su celda", () =>
            {
                var p = Vector3.Create(0.2, 0.9, -0.3);
                p.Normalize();
                var cells = grid.CellsNear(p * 12500.0, 36.0);
                Comprobar.Expect(cells, Comprobar.Contains(grid.CellOf(p)));
                Comprobar.Expect(cells.Length, Comprobar.InInclusiveRange(9L, 60L));
                foreach (var c in cells)
                {
                    Comprobar.Expect(grid.CellOf(grid.Direction(c, 0.5, 0.5)), c);
                }
            });
            Comprobar.Test("cazado reaparece a los 600 s; el botín es el de la especie", () =>
            {
                var s = new WildState();
                s.Kill(42L, 100L + WildSpawner.RespawnSec);
                Comprobar.Expect(s.Alive(42L, 300.0), Comprobar.IsFalse);
                Comprobar.Expect(s.Alive(42L, 700.0), Comprobar.IsTrue);
                var back = new WildState();
                back.LoadJson(s.ToJson());
                Comprobar.Expect(back.DeadUntil.Get(42L), 700L);
                Comprobar.Expect(Animals.LootOf(Animals.Deer, 0.9), new DartMap<string, long> { { "carne", 3L }, { "cuero", 2L }, { "hueso", 2L } });
                Comprobar.Expect(Animals.LootOf(Animals.Pheasant, 0.1).Get("huevo"), 1L);
                Comprobar.Expect(Animals.LootOf(Animals.Pheasant, 0.9).ContainsKey("huevo"), Comprobar.IsFalse);
            });
            Comprobar.Test("trampa: 240 s (480 cerca de base) y solo animales chicos", () =>
            {
                Comprobar.Expect(TrapRule.Ready(0.0, 239.0), Comprobar.IsFalse);
                Comprobar.Expect(TrapRule.Ready(0.0, 241.0), Comprobar.IsTrue);
                Comprobar.Expect(TrapRule.Ready(0.0, 300.0, nearBase: true), Comprobar.IsFalse);
                for (long id = 0; id < 50; id++)
                {
                    Comprobar.Expect(TrapRule.CatchOf(id, 10.0, AnimalHabitat.Forest).Small, Comprobar.IsTrue);
                    Comprobar.Expect(TrapRule.CatchOf(id, 10.0, AnimalHabitat.Beach).Kind, AnimalKind.Crab);
                }
            });
            Comprobar.Test("el conejo huye del jugador que corre cerca y se aleja", () =>
            {
                const double r = 100.0;
                var home = Vector3.Create(0.0, r, 0.0);
                var a = new AnimalAgent(id: 1L, def: Animals.Rabbit, home: home, size: 1.0, seed: 3L);
                var player = Vector3.Create(1.5, r, 0.0);
                var g = new Fase8DomainTestFlat(r);
                // Alerta 0,6 s y luego huye.
                for (long i = 0; i < 60; i++)
                {
                    a.Step((double)1L / 60L, player, 4.0, g);
                }
                Comprobar.Expect(a.State, AnimalState.Flee);
                for (long i = 0; i < 180; i++)
                {
                    a.Step((double)1L / 60L, player, 4.0, g);
                }
                Comprobar.Expect(a.Position.DistanceTo(player), Comprobar.GreaterThan(3L));
                Comprobar.Expect(a.Position.Length, Comprobar.CloseTo(r, 0.01));
            });
            Comprobar.Test("con el suelo desfasado no termina en NaN (congelaba el juego)", () =>
            {
                const double r = 50.0;
                var a = new AnimalAgent(id: 2L, def: Animals.Rabbit, home: Vector3.Create(0.0, r, 0.0), size: 1.0, seed: 7L, groundPhase: 0.15);
                var g = new Fase8DomainTestFlat(r);
                for (long i = 0; i < 300; i++)
                {
                    a.Step((double)1L / 60L, Vector3.Create(30.0, r, 0.0), 0.0, g);
                    Comprobar.Expect(double.IsNaN(a.Position.X) || double.IsNaN(a.Position.Y), Comprobar.IsFalse);
                }
                Comprobar.Expect(a.Position.Length, Comprobar.CloseTo(r, 0.01));
            });
            Comprobar.Test("golpes: el ciervo cae al segundo", () =>
            {
                var a = new AnimalAgent(id: 1L, def: Animals.Deer, home: Vector3.Create(0.0, 50.0, 0.0), size: 1.0, seed: 1L);
                Comprobar.Expect(a.Hit(1L), Comprobar.IsFalse);
                Comprobar.Expect(a.State, AnimalState.Flee);
                Comprobar.Expect(a.Hit(1L), Comprobar.IsTrue);
                Comprobar.Expect(a.Dead, Comprobar.IsTrue);
            });
            Comprobar.Test("cada especie arma sus piezas sin números raros", () =>
            {
                foreach (var d in Animals.All)
                {
                    var @out = D.Build(new DartList<PartPose>(), l1_ =>
                    {
                        for (long i = 0; i < AnimalRig.Count(d.Kind); i++)
                        {
                            l1_.Add(new PartPose());
                        }
                    });
                    AnimalRig.Pose(d, len: d.Length, speed: d.FleeSpeed, gait: 0.3, headDown: 0.5, alertness: 0.5, t: 1.0, @out: @out);
                    foreach (var p in @out)
                    {
                        foreach (double v in DartList<double>.Of(new double[] { p.X, p.Y, p.Z, p.Pitch, p.Roll, p.Sx, p.Sy, p.Sz }))
                        {
                            Comprobar.Expect(double.IsFinite(v), Comprobar.IsTrue, reason: d.Name);
                        }
                        Comprobar.Expect(p.Y, Comprobar.GreaterThan(-d.Length), reason: d.Name);
                    }
                }
            });
        });
        Comprobar.Group("sin NaN (red de seguridad)", () =>
        {
            Comprobar.Test("un animal sin número vuelve a su casa", () =>
            {
                var home = Vector3.Create(0.0, 100.0, 0.0);
                var a = new AnimalAgent(id: 1L, def: Animals.Rabbit, home: home, size: 1.0, seed: 1L);
                a.Position.SetValues(DartDouble.Nan, 0.0, 0.0);
                a.Step((double)1L / 60L, Vector3.Create(50.0, 100.0, 0.0), 0.0, new Fase8DomainTestFlat(100.0));
                Comprobar.Expect(double.IsFinite(a.Position.X), Comprobar.IsTrue);
                Comprobar.Expect(a.Position.DistanceTo(home), Comprobar.LessThan(0.5));
            });
            Comprobar.Test("un pez sin número vuelve a la casa del cardumen", () =>
            {
                var home = Vector3.Create(0.0, 95.0, 0.0);
                var s = new FishSchool(def: ((FishDef)(object)FishCatalog.All.First), home: home, length: 0.05, fish: DartList<SchoolFish>.Of(new SchoolFish[]
                {
                    new SchoolFish(0L, Vector3.Create(DartDouble.Nan, 95.0, 0.0), Vector3.Create(0.3, 0.0, 0.0)),
                }));
                s.Floor = 90.0;
                s.Surface = 100.0;
                s.Step((double)1L / 60L, Vector3.Create(50.0, 95.0, 0.0), 0.0);
                Comprobar.Expect(double.IsFinite(((SchoolFish)(object)s.Fish.First).Position.X), Comprobar.IsTrue);
            });
        });
        Comprobar.Group("cardumen y aliento (§5)", () =>
        {
            FishSchool school()
            {
                var home = Vector3.Create(0.0, 95.0, 0.0);
                var r = new DartRandom(2L);
                var o2_ = new FishSchool(def: ((FishDef)(object)FishCatalog.All.First), home: home, length: 0.05, fish: D.Build(new DartList<SchoolFish>(), l3_ =>
                {
                    for (long i = 0; i < 8; i++)
                    {
                        l3_.Add(new SchoolFish(i, home + Vector3.Create(r.NextDouble(), r.NextDouble(), r.NextDouble()), Vector3.Create(0.3, 0.0, 0.0)));
                    }
                }));
                o2_.Floor = 90.0;
                o2_.Surface = 100.0;
                return o2_;
            }
            Comprobar.Test("no se aleja de su casa y se agarra yendo despacio", () =>
            {
                var s = school();
                var far = Vector3.Create(50.0, 95.0, 0.0);
                for (long i = 0; i < 600; i++)
                {
                    s.Step((double)1L / 60L, far, 0.0);
                }
                foreach (var f2 in s.Fish)
                {
                    Comprobar.Expect(f2.Position.DistanceTo(s.Home), Comprobar.LessThan(FishSchool.HomeRadius + 1L));
                }
                var f = ((SchoolFish)(object)s.Fish.First);
                Comprobar.Expect(s.Grabbable(f.Position, 1.0), Comprobar.IsNotNull);
                Comprobar.Expect(s.Grabbable(f.Position, 4.0), Comprobar.IsNull);
            });
            Comprobar.Test("el nadador rápido los dispersa", () =>
            {
                var s = school();
                var f = ((SchoolFish)(object)s.Fish.First);
                s.Step((double)1L / 60L, f.Position + Vector3.Create(0.2, 0.0, 0.0), 5.0);
                Comprobar.Expect(s.Scared, Comprobar.GreaterThan(0L));
                Comprobar.Expect(s.Grabbable(f.Position, 1.0), Comprobar.IsNull);
            });
            Comprobar.Test("aliento: baja abajo, se llena arriba, doble con la sopa", () =>
            {
                var b = new Breath();
                b.Step(10.0, underwater: true);
                Comprobar.Expect(b.Left, Comprobar.CloseTo(20L, 1e-9));
                b.Step(25.0, underwater: true);
                Comprobar.Expect(b.Empty, Comprobar.IsTrue);
                b.Step(Breath.RefillSec, underwater: false);
                Comprobar.Expect(b.Full, Comprobar.IsTrue);
                b.Step(0.01, underwater: false, multiplier: 2.0);
                Comprobar.Expect(b.Max, 60L);
                b.Step(1.0, underwater: true, free: true, multiplier: 2.0);
                Comprobar.Expect(b.Left, 60L);
            });
            Comprobar.Test("oxígeno vacío duele 4/s, no antes ni montado", () =>
            {
                Comprobar.Expect(Breath.DrownDamage(1.0, underwater: true, empty: false), 0L);
                Comprobar.Expect(Breath.DrownDamage(1.0, underwater: false, empty: true), 0L);
                Comprobar.Expect(Breath.DrownDamage(1.0, underwater: true, empty: true, free: true), 0L);
                Comprobar.Expect(Breath.DrownDamage(0.5, underwater: true, empty: true), Comprobar.CloseTo(2L, 1e-9));
            });
            Comprobar.Test("la barra se ve al bajar y se va 1 s después de llenarse", () =>
            {
                var b = new Breath();
                b.Step(0.5, underwater: false);
                Comprobar.Expect(b.Shown, Comprobar.LessThan(0.01));
                for (long i = 0; i < 60; i++)
                {
                    b.Step((double)1L / 60L, underwater: true);
                }
                Comprobar.Expect(b.Shown, Comprobar.GreaterThan(0.9));
                for (long i = 0; i < 60L * 5L; i++)
                {
                    b.Step((double)1L / 60L, underwater: false);
                }
                Comprobar.Expect(b.Shown, Comprobar.LessThan(0.05));
            });
            Comprobar.Test("pez a mano: delante y cerca; no atrás, lejos ni disperso", () =>
            {
                var s = school();
                foreach (var f2 in s.Fish)
                {
                    f2.Fade = 1.0;
                }
                var f = ((SchoolFish)(object)s.Fish.First);
                var look = Vector3.Create(1.0, 0.0, 0.0);
                // Ojos 0,4 u detrás del pez, mirándolo.
                Comprobar.Expect(s.InReach(f.Position - (look * 0.4), look), Comprobar.IsNotNull);
                // De espaldas: no.
                Comprobar.Expect(s.InReach(f.Position + (look * 0.4), look), Comprobar.IsNull);
                // Lejos: no.
                var far = f.Position - (look * 3.0);
                var got = s.InReach(far, look);
                Comprobar.Expect((got is null) || got.Position.DistanceTo(far) < 1L, Comprobar.IsTrue);
                // Aún sin aparecer: no.
                foreach (var g in s.Fish)
                {
                    g.Fade = 0.2;
                }
                Comprobar.Expect(s.InReach(f.Position - (look * 0.4), look), Comprobar.IsNull);
                foreach (var g in s.Fish)
                {
                    g.Fade = 1.0;
                }
                s.Scared = 1.0;
                Comprobar.Expect(s.InReach(f.Position - (look * 0.4), look), Comprobar.IsNull);
            });
        });
        Comprobar.Group("cocina (§6)", () =>
        {
            Comprobar.Test("los platos no se fabrican en el panel: solo la olla", () =>
            {
                foreach (var d in Dishes.All)
                {
                    Comprobar.Expect(Recipes.ById(d.Id), Comprobar.IsNull, reason: d.Id);
                }
                var olla = Recipes.ById(Items.Olla);
                Comprobar.Expect(olla.Ingredients, new DartMap<string, long> { { Items.Piedra, 5L } });
                var inv = new Inventory();
                inv.Add(Items.Piedra, 5L);
                Crafting.Craft(olla, inv, nearCampfire: false);
                Comprobar.Expect(inv.Count(Items.Olla), 1L);
            });
            Comprobar.Test("se aprende la olla al recoger un pez cualquiera", () =>
            {
                var c = new Crafting();
                var fresh = c.LearnFrom("pez_sardina").Map((System.Func<Recipe, string>)((Recipe r) => r.Id));
                Comprobar.Expect(fresh, Comprobar.Contains(Items.Olla));
                Comprobar.Expect(c.LearnFrom(Items.Cuerda).Map((System.Func<Recipe, string>)((Recipe r) => r.Id)), Comprobar.ContainsAll(DartList<object>.Of(new object[] { Items.Cana, Items.Trampa })));
            });
            Comprobar.Test("efectos: no se suman, se renuevan; tope; guardado", () =>
            {
                var b = new MealBuffs();
                var (asado, _) = Dishes.OfItem("pescado_asado").Value;
                var (sopa, _) = Dishes.OfItem("sopa_pescador").Value;
                var (tortilla, _) = Dishes.OfItem("tortilla").Value;
                var (guiso, _) = Dishes.OfItem("guiso_cazador").Value;
                b.Eat(asado);
                b.Step(100.0);
                b.Eat(asado, grade: DishGrade.Fine);
                Comprobar.Expect(b.Active.Length, 1L);
                Comprobar.Expect(((ActiveMeal)(object)b.Active.First).Left, 270L);
                Comprobar.Expect(b.RegenMultiplier, 2L);
                b.Eat(sopa);
                b.Eat(tortilla);
                b.Eat(guiso);
                Comprobar.Expect(b.Active.Length, 3L);
                var back = new MealBuffs();
                back.LoadJson(b.ToJson());
                Comprobar.Expect(back.Active.Map((System.Func<ActiveMeal, MealEffectKind>)((ActiveMeal a) => a.Kind)), b.Active.Map((System.Func<ActiveMeal, MealEffectKind>)((ActiveMeal a) => a.Kind)));
                b.Step(1000.0);
                Comprobar.Expect(b.Active, Comprobar.IsEmpty);
            });
            Comprobar.Test("a una criatura le da lo de criatura; quemado rinde la mitad", () =>
            {
                var b = new MealBuffs();
                var (guiso, _) = Dishes.OfItem("guiso_cazador").Value;
                b.Eat(guiso, creature: true);
                Comprobar.Expect(b.Has(MealEffectKind.Regen), Comprobar.IsFalse);
                Comprobar.Expect(b.Stamina, Comprobar.CloseTo(0.25, 1e-9));
                Comprobar.Expect(b.Endurance, Comprobar.CloseTo(0.15, 1e-9));
                var q = new MealBuffs();
                q.Eat(guiso, grade: DishGrade.Burnt, creature: true);
                Comprobar.Expect(q.Stamina, Comprobar.CloseTo(0.125, 1e-9));
                Comprobar.Expect(((ActiveMeal)(object)q.Active.First).Left, 150L);
                Comprobar.Expect(Dishes.OfItem("guiso_cazador_quemado").Value.Item2, DishGrade.Burnt);
            });
            Comprobar.Test("todos los objetos nuevos existen en el catálogo", () =>
            {
                foreach (var id in D.Build(new DartList<string>(), l4_ =>
                {
                    l4_.Add(Items.Cana);
                    l4_.Add(Items.Trampa);
                    l4_.Add(Items.Carne);
                    l4_.Add(Items.Cuero);
                    l4_.Add(Items.Hueso);
                    l4_.Add(Items.Pluma);
                    l4_.Add(Items.Concha);
                    l4_.Add(Items.Huevo);
                    foreach (var f in FishCatalog.All)
                    {
                        l4_.Add(f.ItemId);
                    }
                    foreach (var d in Dishes.All)
                    {
                        l4_.AddAll(DartList<string>.Of(new string[] { d.Id, d.FineId, d.BurntId }));
                    }
                    l4_.Add(Items.Olla);
                }))
                {
                    Comprobar.Expect(Items.IsKnown(id), Comprobar.IsTrue, reason: id);
                }
            });
        });
    }
}
