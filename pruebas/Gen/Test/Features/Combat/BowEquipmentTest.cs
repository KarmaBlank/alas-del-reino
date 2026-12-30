// Traducido de test/features/combat/bow_equipment_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Combat;

public static partial class BowEquipmentTestLib
{
    public const double Dt = 0.016666666666666666;
    public const double R = 12500.0;

    public static double? Hold(BowDraw b, double seconds, bool arrows = true, bool quick = false)
    {
        double? shot = default;
        long n = D.Round((seconds / BowEquipmentTestLib.Dt));
        for (long i = 0; i < n; i++)
        {
            shot ??= b.Step(BowEquipmentTestLib.Dt, attack: true, hasArrows: arrows, quick: quick);
        }
        return shot ?? b.Step(BowEquipmentTestLib.Dt, attack: false, hasArrows: arrows);
    }

    public static void MainOf()
    {
        Comprobar.Group("arco (§5)", () =>
        {
            Comprobar.Test("tensar y soltar dispara con la tensión", () =>
            {
                var b = new BowDraw();
                double? shot = BowEquipmentTestLib.Hold(b, 0.4);
                Comprobar.Expect(shot, Comprobar.CloseTo(0.5, 0.03));
            });
            Comprobar.Test("menos de 0,2 no dispara", () => { Comprobar.Expect(BowEquipmentTestLib.Hold(new BowDraw(), 0.1), Comprobar.IsNull); });
            Comprobar.Test("a tope en 0,8 s; el Ojo de halcón tensa antes", () =>
            {
                Comprobar.Expect(BowEquipmentTestLib.Hold(new BowDraw(), 1.0), 1L);
                Comprobar.Expect(BowEquipmentTestLib.Hold(new BowDraw(), 0.6, quick: true), 1L);
            });
            Comprobar.Test("sin flechas no tensa", () =>
            {
                var b = new BowDraw();
                Comprobar.Expect(BowEquipmentTestLib.Hold(b, 0.5, arrows: false), Comprobar.IsNull);
                Comprobar.Expect(b.Drawing, Comprobar.IsFalse);
            });
            Comprobar.Test("cancelar no gasta flecha", () =>
            {
                var b = new BowDraw();
                for (long i = 0; i < 30; i++)
                {
                    b.Step(BowEquipmentTestLib.Dt, attack: true);
                }
                Comprobar.Expect(b.Step(BowEquipmentTestLib.Dt, attack: true, cancel: true), Comprobar.IsNull);
                Comprobar.Expect(b.Step(BowEquipmentTestLib.Dt, attack: false), Comprobar.IsNull);
            });
            Comprobar.Test("la flecha vuela, cae y se clava en el suelo", () =>
            {
                var f = new ArrowFlight();
                var from = Vector3.Create(0.0, BowEquipmentTestLib.R + 1.5, 0.0);
                f.Shoot(from, Vector3.Create(0.0, 0.0, 1.0), 1.0);
                Comprobar.Expect(ArrowFlight.SpeedFor(1.0), 50L);
                (Arrow Arrow, Vector3 At, bool Burning, string Key, ArrowSurface Surface)? ground = default;
                for (long i = 0; i < 300 && (ground is null); i++)
                {
                    var hits = f.Step(BowEquipmentTestLib.Dt, ground: (Vector3 _1) => BowEquipmentTestLib.R);
                    if (hits.IsNotEmpty)
                    {
                        ground = (((Arrow Arrow, Vector3 At, bool Burning, string Key, ArrowSurface Surface))(object)hits.First);
                    }
                }
                Comprobar.Expect(ground, Comprobar.IsNotNull);
                Comprobar.Expect(ground.Value.Key, Comprobar.IsNull);
                // Con 1,5 u de alto, gravedad 7 y 50 u/s cae a unos 33 u.
                Comprobar.Expect(ground.Value.At.Z, Comprobar.InInclusiveRange(25L, 40L));
            });
            Comprobar.Test("toca a una criatura en su camino (sin atravesarla)", () =>
            {
                var f = new ArrowFlight();
                f.Shoot(Vector3.Create(0.0, BowEquipmentTestLib.R + 1L, 0.0), Vector3.Create(0.0, 0.0, 1.0), 1.0);
                var targets = DartList<(Vector3 Center, string Key, double Radius)>.Of(new (Vector3 Center, string Key, double Radius)[]
                {
                    (Center: Vector3.Create(0.0, BowEquipmentTestLib.R + 1L, 10.0), Key: "w1", Radius: 0.6),
                });
                string hit = default;
                for (long i = 0; i < 60 && (hit is null); i++)
                {
                    var hits = f.Step(BowEquipmentTestLib.Dt, ground: (Vector3 _1) => BowEquipmentTestLib.R, targets: targets);
                    foreach ((Arrow Arrow, Vector3 At, bool Burning, string Key, ArrowSurface Surface) h in hits)
                    {
                        hit = h.Key;
                    }
                }
                Comprobar.Expect(hit, "w1");
                // Queda clavada en ella y la sigue (§17.3); a los 3 s se va.
                var a = ((Arrow)(object)f.Arrows.Single);
                Comprobar.Expect(a.StuckTo, "w1");
                f.Follow((string _1) => Vector3.Create(0.0, BowEquipmentTestLib.R + 1L, 12.0));
                Comprobar.Expect(a.Position.Z, Comprobar.CloseTo(12L + a.StuckOffset.Z, 1e-9));
                for (long i = 0; i < 200; i++)
                {
                    f.Step(BowEquipmentTestLib.Dt, ground: (Vector3 _1) => BowEquipmentTestLib.R, targets: targets);
                }
                Comprobar.Expect(f.Arrows, Comprobar.IsEmpty);
            });
            Comprobar.Test("daño: 3 + 11 × tensión", () =>
            {
                Comprobar.Expect(ArrowFlight.DamageFor(0.2), Comprobar.CloseTo(5.2, 1e-9));
                Comprobar.Expect(ArrowFlight.DamageFor(1.0), 14L);
            });
            Comprobar.Test("como mucho 48 en vuelo o clavadas (§18.30)", () =>
            {
                var f = new ArrowFlight();
                for (long i = 0; i < ArrowFlight.MaxArrows + 6; i++)
                {
                    f.Shoot(Vector3.Create(0.0, BowEquipmentTestLib.R + 1L, 0.0), Vector3.Create(0.0, 0.0, 1.0), 0.5);
                }
                Comprobar.Expect(f.Arrows.Length, ArrowFlight.MaxArrows);
            });
        });
        Comprobar.Group("equipo (§6)", () =>
        {
            Comprobar.Test("poner, cambiar y quitar", () =>
            {
                var e = new Equipment();
                Comprobar.Expect(e.Wear(CombatItems.PetoCorteza), Comprobar.IsNull);
                Comprobar.Expect(e.Wear(CombatItems.CotaCuero), CombatItems.PetoCorteza);
                Comprobar.Expect(e.Wear(CombatItems.Colmillo), Comprobar.IsNull);
                Comprobar.Expect(e.Wear("baya"), Comprobar.IsNull);
                Comprobar.Expect(e.Armor, CombatItems.CotaCuero);
                Comprobar.Expect(e.TakeOff(), CombatItems.CotaCuero);
                Comprobar.Expect(e.TakeOff(), CombatItems.Colmillo);
                Comprobar.Expect(e.TakeOff(), Comprobar.IsNull);
            });
            Comprobar.Test("lo que hace cada cosa", () =>
            {
                var e = new Equipment(armor: CombatItems.CotaEscamas, trinket: CombatItems.Lazo);
                Comprobar.Expect(e.DamageReduction, 0.35);
                Comprobar.Expect(e.WalkFactor, Comprobar.LessThan(1L));
                Comprobar.Expect(e.AbilityFactor, 1.3);
                Comprobar.Expect(new Equipment(trinket: CombatItems.Colmillo).MeleeFactor, 1.15);
                Comprobar.Expect(new Equipment(trinket: CombatItems.PlumaLigera).PostureRelief, 0.3);
                Comprobar.Expect(new Equipment(trinket: CombatItems.Brote).RegenDelay, 2L);
                Comprobar.Expect(new Equipment(armor: CombatItems.MantoPlumas).FallFactor, 0.5);
                Comprobar.Expect(new Equipment().DamageReduction, 0L);
            });
            Comprobar.Test("ida y vuelta JSON (lo desconocido no entra)", () =>
            {
                var e = new Equipment(armor: CombatItems.CotaCuero, trinket: CombatItems.Brote);
                var back = Equipment.FromJson(e.ToJson());
                Comprobar.Expect(back.Armor, e.Armor);
                Comprobar.Expect(back.Trinket, e.Trinket);
                var bad = Equipment.FromJson(new DartMap<string, object> { { "armadura", "baya" } });
                Comprobar.Expect(bad.Armor, Comprobar.IsNull);
            });
            Comprobar.Test("recetas: flechas ×8 a mano y todo el equipo existe", () =>
            {
                var arrows = Recipes.All.FirstWhere((Recipe x) => x.Result == CombatItems.Flecha);
                Comprobar.Expect(arrows.Count, 8L);
                Comprobar.Expect(arrows.Station, StationOfRecipes.Hand);
                Comprobar.Expect(arrows.Ingredients, new DartMap<string, long> { { Items.Palo, 1L }, { Items.Pedernal, 1L } });
                foreach (var id in D.Build(new DartList<string>(), l1_ =>
                {
                    l1_.AddAll(CombatItems.Armors);
                    l1_.AddAll(CombatItems.Trinkets);
                    l1_.Add(CombatItems.Lanza);
                    l1_.Add(CombatItems.Maza);
                }))
                {
                    Comprobar.Expect(Items.IsKnown(id), Comprobar.IsTrue, reason: id);
                    Comprobar.Expect(Items.Of(id).Stack, 1L, reason: id);
                    Comprobar.Expect(Recipes.All.Any((Recipe x) => x.Result == id), Comprobar.IsTrue, reason: id);
                }
            });
        });
    }
}
