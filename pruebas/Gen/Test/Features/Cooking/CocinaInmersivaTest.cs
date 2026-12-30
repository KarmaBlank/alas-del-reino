// Traducido de test/features/cooking/cocina_inmersiva_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Cooking;
using Inventory = global::Worldloom.Features.Inventory.Domain.Inventory;


/// <summary>Una llanura sin agua.</summary>
public partial class Flat : FlightWorld
{
    public const double R = 400.0;

    public double SeaRadius
    {
        get => R - 5L;
    }

    public double SurfaceRadius(Vector3 d)
    {
        return R;
    }

    public double FloorRadius(Vector3 d)
    {
        return R;
    }

    public bool IsWater(Vector3 d)
    {
        return false;
    }

    public double Updraft(Vector3 p)
    {
        return 0.0;
    }

    public Vector3 ObstaclePush(Vector3 p, double r)
    {
        return null;
    }
}
public static partial class CocinaInmersivaTestLib
{

    /// <summary>Cocina inmersiva y comida que sirve (`pesca_y_cocina.md` §6).</summary>
    public static DishDef Dish(string id)
    {
        return Dishes.ById(id);
    }

    /// <summary>
    /// Avanza la brocheta [seconds] a 60 cuadros por segundo, girándola
    /// [turnEvery] s un cuarto de vuelta (0: nunca).
    /// </summary>
    public static void Cook(Skewer s, double seconds, double turnEvery = 0.0)
    {
        const double dt = 0.016666666666666666;
        double t = 0.0;
        double next = turnEvery;
        for (long i = 0; i < D.Round((seconds / dt)); i++)
        {
            t += dt;
            if (turnEvery > 0L && t >= next)
            {
                s.QuarterTurn();
                next += turnEvery;
            }
            s.Step(dt);
        }
    }

    public static bool IsFish(string id)
    {
        return DartString.StartsWith(id, "pez_");
    }

    public static Combatant Creature(string id, Side side, string owner = "")
    {
        return new Combatant(id: id, side: side, species: 1L, seed: 3L, level: 4L, elements: DartList<CreatureElement>.Unmodifiable(new CreatureElement[] { CreatureElement.Fire }), maxHp: 300L, atk: 16.0, def: 5.0, spd: 8.0, techniques: D.Build(new DartList<string>(), l1_ =>
        {
            foreach (var t in Techniques.Loadout(DartList<CreatureElement>.Unmodifiable(new CreatureElement[] { CreatureElement.Fire }), 10L))
            {
                l1_.Add(t.Id);
            }
        }), owner: owner);
    }

    public static ActionFight RiddenOf(FightMeal meal = null)
    {
        var f = new ActionFight(zoneId: 1L, wild: DartList<Fighter>.Of(new Fighter[]
        {
            D.Also(new Fighter(CocinaInmersivaTestLib.Creature("w0", Side.Wild)), o2_ => { o2_.Pos.SetFrom(Vector3.Create(2.0, 12500.0, 0.0)); }),
        }), ambush: true, seed: 3L);
        f.Join("a", creature: D.Also(new Fighter(CocinaInmersivaTestLib.Creature("p:a:1", Side.Party, owner: "a"), owner: "a"), o3_ => { o3_.Pos.SetFrom(Vector3.Create(0.0, 12500.0, 0.0)); }), mounted: true);
        if (meal is not null)
        {
            f.Meals = new DartMap<string, FightMeal> { { "a", meal } };
        }
        return f;
    }

    public static Villager PersonOf(string id, VillagerRole role)
    {
        return new Villager(id: id, name: "Brudha", role: role, temper: Temper.Kind, home: new Vector3(default(Vector3.CtorZero)), work: new Vector3(default(Vector3.CtorZero)), plaza: new Vector3(default(Vector3.CtorZero)), legs: new DartList<float[]>(), team: new DartList<DuelCreature>(), level: 1L, shift: 0.0, tint: 0L);
    }

    public static void MainOf()
    {
        Comprobar.Group("brocheta (§6.3): punto por tiempo y lado", () =>
        {
            Comprobar.Test("el lado que mira al fuego se cocina más que el de arriba", () =>
            {
                var s = new Skewer("carne", CocinaInmersivaTestLib.Dish("brocheta"));
                CocinaInmersivaTestLib.Cook(s, 4.0);
                Comprobar.Expect(s.Cook[0], Comprobar.GreaterThan(s.Cook[4] * 4L));
                Comprobar.Expect(Skewer.DonenessOf(s.Cook[4]), Doneness.Raw);
            });
            Comprobar.Test("pasa por crudo, dorado, en su punto y quemado con el tiempo", () =>
            {
                var s = new Skewer("carne", CocinaInmersivaTestLib.Dish("brocheta"));
                DartList<Doneness> seen = new DartList<Doneness>();
                for (long i = 0; i < 200; i++)
                {
                    CocinaInmersivaTestLib.Cook(s, 0.25);
                    var d = Skewer.DonenessOf(s.Cook[0]);
                    if (seen.IsEmpty || (((Doneness)(object)seen.Last) != d))
                    {
                        seen.Add(d);
                    }
                }
                Comprobar.Expect(seen, DartList<Doneness>.Of(new Doneness[] { Doneness.Raw, Doneness.Golden, Doneness.Perfect, Doneness.Burnt }));
            });
            Comprobar.Test("sin girar se quema abajo y queda crudo arriba", () =>
            {
                var s = new Skewer("pez_trucha", CocinaInmersivaTestLib.Dish("pescado_asado"));
                CocinaInmersivaTestLib.Cook(s, Skewer.SecondsFacing * 2L);
                Comprobar.Expect(s.Most, Comprobar.GreaterThanOrEqualTo(Skewer.BurntAt));
                Comprobar.Expect(s.Least, Comprobar.LessThan(Skewer.RawBelow));
                Comprobar.Expect(s.Grade, DishGrade.Burnt);
            });
            Comprobar.Test("girándolo parejo sale fino; si se olvida, quemado", () =>
            {
                var s = new Skewer("pez_trucha", CocinaInmersivaTestLib.Dish("pescado_asado"));
                const double dt = 0.016666666666666666;
                double t = 0.0;
                double next = 1.2;
                double fineFrom = -1.0;
                double fineTo = -1.0;
                for (long i = 0; i < 45L * 60L; i++)
                {
                    t += dt;
                    if (t >= next)
                    {
                        s.QuarterTurn();
                        next += 1.2;
                    }
                    s.Step(dt);
                    if (t > 7.9 && t < 8L)
                    {
                        Comprobar.Expect(s.Grade, DishGrade.Raw);
                    }
                    if (s.Grade == DishGrade.Fine)
                    {
                        if (fineFrom < 0L)
                        {
                            fineFrom = t;
                        }
                        fineTo = t;
                    }
                }
                // Fino entre ~15 y ~25 s, con unos segundos para sacarlo.
                Comprobar.Expect(fineFrom, Comprobar.InInclusiveRange(12L, 22L));
                Comprobar.Expect(fineTo - fineFrom, Comprobar.GreaterThan(2L));
                Comprobar.Expect(s.Grade, DishGrade.Burnt);
            });
            Comprobar.Test("perdona unos segundos sin girar al principio, no cinco", () =>
            {
                bool fineAfter(double wait)
                {
                    var s = new Skewer("pez_trucha", CocinaInmersivaTestLib.Dish("pescado_asado"));
                    const double dt = 0.016666666666666666;
                    double t = 0.0;
                    while (t < wait)
                    {
                        s.Step(dt);
                        t += dt;
                    }
                    s.QuarterTurn();
                    s.QuarterTurn();
                    double last = t;
                    while (t < 60L)
                    {
                        s.Step(dt);
                        t += dt;
                        if (t - last > 1.2)
                        {
                            last = t;
                            s.QuarterTurn();
                        }
                        if (s.Grade == DishGrade.Fine)
                        {
                            return true;
                        }
                        if (s.Grade == DishGrade.Burnt)
                        {
                            return false;
                        }
                    }
                    return false;
                }
                Comprobar.Expect(fineAfter(3.0), Comprobar.IsTrue);
                Comprobar.Expect(fineAfter(5.0), Comprobar.IsFalse);
            });
            Comprobar.Test("el giro se da de a poco (se ve girar) y el color cambia", () =>
            {
                var s = new Skewer("carne", CocinaInmersivaTestLib.Dish("brocheta"));
                s.QuarterTurn();
                s.Step((double)1L / 60L);
                Comprobar.Expect(s.Angle, Comprobar.GreaterThan(0L));
                Comprobar.Expect(s.Angle, Comprobar.LessThan(System.Math.PI / 2L));
                CocinaInmersivaTestLib.Cook(s, 1.0);
                Comprobar.Expect(s.Angle, Comprobar.CloseTo(System.Math.PI / 2L, 1e-6));
                (double, double, double) raw = Skewer.ColorOf(0.0, fish: false);
                (double, double, double) done = Skewer.ColorOf(1.0, fish: false);
                (double, double, double) burnt = Skewer.ColorOf(2.0, fish: false);
                Comprobar.Expect(done.Item1, Comprobar.LessThan(raw.Item1));
                Comprobar.Expect(burnt.Item1, Comprobar.LessThan(0.2));
            });
            Comprobar.Test("chisporrotea más cuanto más se dora la cara de abajo", () =>
            {
                var s = new Skewer("carne", CocinaInmersivaTestLib.Dish("brocheta"));
                double cold = s.Sizzle;
                CocinaInmersivaTestLib.Cook(s, 5.0);
                Comprobar.Expect(s.Sizzle, Comprobar.GreaterThan(cold + 0.4));
            });
        });
        Comprobar.Group("olla (§6.4)", () =>
        {
            StewPot sopa()
            {
                var o4_ = new StewPot(isFish: CocinaInmersivaTestLib.IsFish);
                o4_.Add("pez_trucha");
                o4_.Add("pez_sardina");
                o4_.Add("hoja");
                o4_.Add("hoja");
                return o4_;
            }
            Comprobar.Test("lo echado arma la receta; lo que falta se avisa", () =>
            {
                var p = new StewPot(isFish: CocinaInmersivaTestLib.IsFish);
                p.Add("carne");
                Comprobar.Expect(p.Recipe, Comprobar.IsNull);
                // Lo más cercano a una carne sola es el estofado
                // (`fauna_por_planeta.md` §4).
                Comprobar.Expect(p.Missing, new DartMap<string, long> { { "papa_piedra", 1L }, { "nabo_claro", 1L } });
                p.Add("carne");
                p.Add("baya");
                p.Add("baya");
                p.Add("baya");
                Comprobar.Expect(p.Recipe.Id, "guiso_cazador");
                Comprobar.Expect(sopa().Recipe.Id, "sopa_pescador");
            });
            Comprobar.Test("revolviendo sale fina; sin revolver se pega y sale quemada", () =>
            {
                var good = sopa();
                var lazy = sopa();
                for (long i = 0; i < 20L * 60L; i++)
                {
                    good.Step((double)1L / 60L);
                    lazy.Step((double)1L / 60L);
                    if ((D.Mod(i, (4L * 60L))) == 0)
                    {
                        good.Stir();
                    }
                }
                Comprobar.Expect(good.Grade, DishGrade.Fine);
                for (long i = 0; i < 12L * 60L; i++)
                {
                    lazy.Step((double)1L / 60L);
                }
                Comprobar.Expect(lazy.Stuck, Comprobar.GreaterThan(StewPot.BurntStuck));
                Comprobar.Expect(lazy.Grade, DishGrade.Burnt);
            });
            Comprobar.Test("antes de tiempo está crudo; pasada, quemada", () =>
            {
                var p = sopa();
                for (long i = 0; i < 5L * 60L; i++)
                {
                    p.Step((double)1L / 60L);
                }
                Comprobar.Expect(p.Grade, DishGrade.Raw);
                for (long i = 0; i < 40L * 60L; i++)
                {
                    p.Step((double)1L / 60L);
                    if ((D.Mod(i, 120)) == 0)
                    {
                        p.Stir();
                    }
                }
                Comprobar.Expect(p.Grade, DishGrade.Burnt);
            });
            Comprobar.Test("color y vapor cambian al cocinarse", () =>
            {
                var p = sopa();
                (double, double, double) c0 = p.Color;
                double s0 = p.Steam;
                for (long i = 0; i < 18L * 60L; i++)
                {
                    p.Step((double)1L / 60L);
                    if ((D.Mod(i, 120)) == 0)
                    {
                        p.Stir();
                    }
                }
                Comprobar.Expect(p.Steam, Comprobar.GreaterThan(s0 + 0.5));
                Comprobar.Expect(System.Math.Abs((p.Color.Item1 - c0.Item1)) + System.Math.Abs((p.Color.Item2 - c0.Item2)), Comprobar.GreaterThan(0.1));
            });
            Comprobar.Test("lo que sobra no deja el fino; echar frío baja la cocción", () =>
            {
                var p = sopa();
                p.Add("baya");
                for (long i = 0; i < 20L * 60L; i++)
                {
                    p.Step((double)1L / 60L);
                    if ((D.Mod(i, 120)) == 0)
                    {
                        p.Stir();
                    }
                }
                Comprobar.Expect(p.Grade, DishGrade.Normal);
                double before = p.Cook;
                p.Add("hoja");
                Comprobar.Expect(p.Cook, Comprobar.CloseTo(before - StewPot.CoolPerItem, 1e-9));
            });
        });
        Comprobar.Group("platos para la montura y la compañera (§6.5)", () =>
        {
            Comprobar.Test("cada uno con lo suyo; el fino rinde 1,5×", () =>
            {
                var m = new CreatureMeals();
                m.Mount.Eat(CocinaInmersivaTestLib.Dish("pescado_asado"), grade: DishGrade.Fine, creature: true);
                m.Companion.Eat(CocinaInmersivaTestLib.Dish("caldo_hueso"), creature: true);
                Comprobar.Expect(m.MountStaminaBonus, Comprobar.CloseTo(0.375, 1e-9));
                Comprobar.Expect(m.Mount.Strength, 0L);
                Comprobar.Expect(m.Companion.Strength, Comprobar.CloseTo(0.15, 1e-9));
                Comprobar.Expect(m.Companion.Endurance, Comprobar.CloseTo(0.1, 1e-9));
                var back = new CreatureMeals();
                back.LoadJson(m.ToJson());
                Comprobar.Expect(back.MountStaminaBonus, Comprobar.CloseTo(0.375, 1e-9));
                Comprobar.Expect(back.Companion.Strength, Comprobar.CloseTo(0.15, 1e-9));
                m.Step(1000.0);
                Comprobar.Expect(m.MountStaminaBonus, 0L);
            });
            Comprobar.Test("la montura lee la velocidad: corre más con boost", () =>
            {
                var m = new CreatureMeals();
                m.Mount.Eat(CocinaInmersivaTestLib.Dish("tortilla"), creature: true);
                Comprobar.Expect(m.MountSpeedScale, Comprobar.CloseTo(1.15, 1e-9));
                double runFor(double scale)
                {
                    var t = new FlightTuning();
                    var p = new FlightPhysics(world: new Flat(), tuning: t, canFly: false);
                    p.RunScale = scale;
                    var s = new FlightState(position: Vector3.Create(0.0, Flat.R + t.GroundOffset, 0.0), forward: Vector3.Create(1.0, 0.0, 0.0));
                    for (long i = 0; i < 180; i++)
                    {
                        p.Step(s, new FlightInput(walk: Vector3.Create(1.0, 0.0, 0.0), boost: true), (double)1L / 60L);
                    }
                    return System.Math.Abs(s.Speed);
                }
                Comprobar.Expect(runFor(m.MountSpeedScale), Comprobar.GreaterThan(runFor(1.0) * 1.1));
            });
            Comprobar.Test("la pelea lee el ataque y el aguante (montada y compañera)", () =>
            {
                FightMeal meal(double str, double end)
                {
                    return new FightMeal(mountStrength: str, mountEndurance: end);
                }
                double dealt(FightMeal m)
                {
                    var f = CocinaInmersivaTestLib.RiddenOf(meal: m);
                    var w = f.Fighters["w0"];
                    double hp = w.C.Hp;
                    f.MountMove("a", MountMove.Basic, DartList<string>.Of(new string[] { "w0" }));
                    return hp - w.C.Hp;
                }
                double taken(FightMeal m)
                {
                    var f = CocinaInmersivaTestLib.RiddenOf(meal: m);
                    var mine = f.Fighters["p:a:1"];
                    double hp = mine.C.Hp;
                    f.MountHit("a", "w0", 1.0);
                    return hp - mine.C.Hp;
                }
                double @base = dealt(null);
                Comprobar.Expect(@base, Comprobar.GreaterThan(0L));
                Comprobar.Expect(dealt(meal(0.5, 0.0)), Comprobar.GreaterThan(@base * 1.3));
                double hurt = taken(null);
                Comprobar.Expect(hurt, Comprobar.GreaterThan(0L));
                Comprobar.Expect(taken(meal(0.0, 0.4)), Comprobar.LessThan(hurt * 0.75));
                // La de a pie lee lo de la compañera, no lo de la montura.
                var pal = new FightMeal(companionStrength: 0.3);
                Comprobar.Expect(pal.DamageScale(ridden: false), Comprobar.CloseTo(1.3, 1e-9));
                Comprobar.Expect(pal.DamageScale(ridden: true), 1L);
                Comprobar.Expect(new FightMeal(companionEndurance: 0.9).TakenScale(ridden: false), 0.5);
            });
            Comprobar.Test("lo de la pelea viaja en el coop", () =>
            {
                var m = new FightMeal(mountStrength: 0.15, mountEndurance: 0.1, companionStrength: 0.2, companionEndurance: 0.05);
                Comprobar.Expect(FightMeal.FromJson(m.ToJson()), m);
                Comprobar.Expect(FightMeal.FromJson("basura"), FightMeal.None);
                Comprobar.Expect(FightMeal.FromJson(DartList<double>.Of(new double[] { 9L, -1L, DartDouble.Nan, 0.2 })).MountStrength, 1L);
            });
        });
        Comprobar.Group("trueque con los aldeanos (§6.6)", () =>
        {
            Comprobar.Test("cosecha por semilla rara y pescado por equipo de montura", () =>
            {
                var t = CocinaInmersivaTestLib.PersonOf("aldea1:p3", VillagerRole.Trader);
                var offers = HarvestBarter.Offers(t);
                Comprobar.Expect(offers.Map((System.Func<TradeOffer, string>)((TradeOffer o) => o.Id)), offers.Map((System.Func<TradeOffer, string>)((TradeOffer o) => o.Id)).ToSet());
                Comprobar.Expect(((TradeOffer)(object)HarvestBarter.Offers(t).First).Give, ((TradeOffer)(object)offers.First).Give);
                var crop = offers[0];
                var fish = offers[1];
                Comprobar.Expect(HarvestBarter.Crops, Comprobar.Contains(crop.Give));
                Comprobar.Expect(HarvestBarter.RareSeeds, Comprobar.Contains(crop.Get));
                Comprobar.Expect(HarvestBarter.Fish, Comprobar.Contains(fish.Give));
                Comprobar.Expect(HarvestBarter.Gear, Comprobar.Contains(fish.Get));
                foreach (var id in DartList<string>.Of(new string[] { crop.Give, crop.Get, fish.Give, fish.Get }))
                {
                    Comprobar.Expect(Items.IsKnown(id), Comprobar.IsTrue, reason: id);
                }
                var inv = new Inventory();
                inv.Add(fish.Give, fish.GiveCount);
                var p = new VillageProgress();
                Comprobar.Expect(VillageRules.Trade(crop, t, p, inv, 1L), Comprobar.IsFalse);
                Comprobar.Expect(VillageRules.Trade(fish, t, p, inv, 1L), Comprobar.IsTrue);
                Comprobar.Expect(inv.Count(fish.Give), 0L);
                Comprobar.Expect(inv.Count(fish.Get), 1L);
                Comprobar.Expect(p.FriendOf(t.Id), VillageRules.TradeGain);
            });
            Comprobar.Test("encargo «tráeme N»: se acepta, se entrega y paga", () =>
            {
                // Algún vecino de la aldea tiene encargo de comida.
                var who = D.Build(new DartList<Villager>(), l5_ =>
                {
                    for (long i = 0; i < 40; i++)
                    {
                        l5_.Add(CocinaInmersivaTestLib.PersonOf($"aldea2:p{i}", VillagerRole.Neighbor));
                    }
                }).FirstWhere((Villager v) => HarvestBarter.Quest(v.Id) is not null);
                var q = HarvestBarter.Quest(who.Id);
                Comprobar.Expect(VillageRules.QuestText(q), Comprobar.StartsWith($"Tráeme {q.Count} "));
                var p = new VillageProgress();
                var inv = new Inventory();
                inv.Add(q.Item, q.Count - 1);
                Comprobar.Expect(VillageRules.QuestStatus(who, p, quest: q), QuestStatus.Offered);
                VillageRules.Accept(who, p, quest: q);
                Comprobar.Expect(VillageRules.TurnIn(who, p, inv, null, quest: q), Comprobar.IsNull);
                inv.Add(q.Item, 1L);
                Comprobar.Expect(VillageRules.TurnIn(who, p, inv, null, quest: q), Comprobar.IsNotNull);
                Comprobar.Expect(inv.Count(q.Item), 0L);
                Comprobar.Expect(inv.Count(q.RewardItem), q.RewardCount);
                Comprobar.Expect(VillageRules.QuestStatus(who, p, quest: q), QuestStatus.Done);
                // Su encargo de siempre no se toca.
                Comprobar.Expect(VillageRules.QuestStatus(who, p), QuestStatus.Done);
            });
        });
    }
}
