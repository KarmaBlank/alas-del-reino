// Traducido de test/features/combat/spells_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Combat;

public static partial class SpellsTestLib
{
    public const double Dt = 0.016666666666666666;

    public static Combatant Mon(string id, Side side, string owner = "", DartList<CreatureElement> el = null)
    {
        el ??= DartList<CreatureElement>.Unmodifiable(new CreatureElement[] { CreatureElement.Plant });
        return new Combatant(id: id, side: side, species: 1L, seed: D.Hash(id), level: 3L, elements: el, maxHp: 200L, atk: 10.0, def: 0.0, spd: 5.0, techniques: new DartList<string>(), owner: owner);
    }

    /// <summary>Mantiene [seconds] y suelta; devuelve lo que salió.</summary>
    public static (double Charge, SpellDef Spell)? CastFor(SpellHand h, Mana m, SpellDef s, double seconds, double speed = 1.0)
    {
        (double Charge, SpellDef Spell)? @out = default;
        for (long i = 0; i < D.Round((seconds / SpellsTestLib.Dt)); i++)
        {
            @out ??= h.Step(SpellsTestLib.Dt, attack: true, block: false, spell: s, mana: m, speed: speed);
        }
        return @out ?? h.Step(SpellsTestLib.Dt, attack: false, block: false, spell: s, mana: m, speed: speed);
    }

    public static void MainOf()
    {
        Comprobar.Group("catálogo y objetos (§17.5–17.6)", () =>
        {
            Comprobar.Test("pocos activos (uno o dos por tipo) con receta; el resto espera", () =>
            {
                Comprobar.Expect(Spells.All, Comprobar.HasLength(14L));
                Comprobar.Expect(Spells.Active.Map((System.Func<SpellDef, string>)((SpellDef s) => s.Id)).ToSet(), Spells.ActiveIds);
                foreach (var k in SpellKind.Values)
                {
                    long n = Spells.Active.Where((SpellDef s) => s.Kind == k).Length;
                    Comprobar.Expect(n, Comprobar.InInclusiveRange(1L, 2L), reason: k.EnumName);
                }
                foreach (var s in Spells.All)
                {
                    Comprobar.Expect(Items.IsKnown(s.Scroll), Comprobar.IsTrue, reason: s.Id);
                    Comprobar.Expect(Spells.OfScroll(s.Scroll), Comprobar.Same(s));
                    var r = Recipes.All.Where((Recipe x) => x.Result == s.Scroll);
                    // La Barrera se sabe desde el principio: su pergamino ya no se hace.
                    Comprobar.Expect(r.IsNotEmpty, Spells.ActiveIds.Contains(s.Id) && s.Id != "barrera", reason: s.Id);
                    if (r.IsEmpty)
                    {
                        continue;
                    }
                    Comprobar.Expect(((Recipe)(object)r.First).Station, StationOfRecipes.Workbench);
                    Comprobar.Expect(((Recipe)(object)r.First).Ingredients.Get(Items.Hoja), 4L);
                }
                Comprobar.Expect(CombatItems.Scrolls, D.Build(new DartList<string>(), l1_ =>
                {
                    foreach (var s in Spells.All)
                    {
                        l1_.Add(s.Scroll);
                    }
                }));
                foreach (var id in DartList<string>.Of(new string[] { CombatItems.Baston, CombatItems.Varita }))
                {
                    Comprobar.Expect(Items.Of(id).Stack, 1L);
                    Comprobar.Expect(Recipes.All.Any((Recipe x) => x.Result == id), Comprobar.IsTrue);
                    Comprobar.Expect(Weapons.Of(id).IsCaster, Comprobar.IsTrue);
                    Comprobar.Expect(Weapons.Of(id).ParryWindow, 0L);
                }
            });
            Comprobar.Test("daño ×2 con carga completa; la varita hace −20 %", () =>
            {
                var fuego = Spells.ById(Spells.Fuego);
                Comprobar.Expect(Spells.DamageOf(fuego, 0.0), 10L);
                Comprobar.Expect(Spells.DamageOf(fuego, 1.0), 20L);
                Comprobar.Expect(Spells.DamageOf(fuego, 1.0, power: Weapons.Of(CombatItems.Varita).SpellPower), 16L);
                Comprobar.Expect(Weapons.Of(CombatItems.Baston).SpellReach, 10L);
            });
        });
        Comprobar.Group("maná y mano de hechizos (§17.4–17.5)", () =>
        {
            Comprobar.Test("el maná vuelve lento (6/s tras 1,5 s) y al golpear (+8)", () =>
            {
                var m = new Mana();
                Comprobar.Expect(m.Spend(40.0), Comprobar.IsTrue);
                for (long i = 0; i < 90; i++)
                {
                    m.Step(SpellsTestLib.Dt);
                }
                Comprobar.Expect(m.Value, Comprobar.CloseTo(60L, 0.2));
                for (long i = 0; i < 60; i++)
                {
                    m.Step(SpellsTestLib.Dt);
                }
                Comprobar.Expect(m.Value, Comprobar.CloseTo(66L, 0.3));
                m.OnHit();
                Comprobar.Expect(m.Value, Comprobar.CloseTo(74L, 0.3));
                Comprobar.Expect(m.Spend(80.0), Comprobar.IsFalse);
            });
            Comprobar.Test("los de apoyo tienen espera; un golpe o la esquiva cortan la carga", () =>
            {
                var m = new Mana();
                var curar = Spells.ById(Spells.Curar);
                var h = new SpellHand();
                Comprobar.Expect(SpellsTestLib.CastFor(h, m, curar, 0.9), Comprobar.IsNotNull);
                Comprobar.Expect(h.CooldownOf(Spells.Curar), Comprobar.CloseTo(12L, 0.1));
                Comprobar.Expect(SpellsTestLib.CastFor(h, m, curar, 0.9), Comprobar.IsNull, reason: "en espera");
                var h2 = new SpellHand();
                for (long i = 0; i < 30; i++)
                {
                    h2.Step(SpellsTestLib.Dt, attack: true, block: false, spell: curar, mana: m);
                }
                Comprobar.Expect(h2.Interrupt(), Comprobar.IsTrue);
                Comprobar.Expect(h2.Step(SpellsTestLib.Dt, attack: false, block: false, spell: curar, mana: m), Comprobar.IsNull);
            });
            Comprobar.Test("soltar antes de la carga mínima no lanza ni gasta", () =>
            {
                var m = new Mana();
                var curar = Spells.ById(Spells.Curar);
                Comprobar.Expect(SpellsTestLib.CastFor(new SpellHand(), m, curar, 0.5), Comprobar.IsNull);
                Comprobar.Expect(m.Value, Mana.Max);
                (double Charge, SpellDef Spell)? c = SpellsTestLib.CastFor(new SpellHand(), m, curar, 0.9);
                Comprobar.Expect((c is { } t2_ ? t2_.Spell : default(SpellDef)), Comprobar.Same(curar));
                Comprobar.Expect(m.Value, Comprobar.CloseTo(65L, 0.1));
            });
            Comprobar.Test("la varita carga 30 % más rápido", () =>
            {
                var fuego = Spells.ById(Spells.Fuego);
                var h = new SpellHand();
                (double Charge, SpellDef Spell)? c = SpellsTestLib.CastFor(h, new Mana(), fuego, 0.5, speed: 1.3);
                Comprobar.Expect(c.Value.Charge, Comprobar.CloseTo(0.65, 0.02));
            });
            Comprobar.Test("sin maná no carga; la Barrera gasta 12/s y sin maná no sube", () =>
            {
                var m = new Mana();
                m.Value = 10.0;
                var fuego = Spells.ById(Spells.Fuego);
                var h = new SpellHand();
                Comprobar.Expect(SpellsTestLib.CastFor(h, m, fuego, 0.5), Comprobar.IsNull);
                Comprobar.Expect(h.Charging, Comprobar.IsFalse);
                var b = new Mana();
                var h2 = new SpellHand();
                for (long i = 0; i < 60; i++)
                {
                    h2.Step(SpellsTestLib.Dt, attack: false, block: true, spell: fuego, mana: b);
                }
                Comprobar.Expect(h2.Barrier, Comprobar.IsTrue);
                Comprobar.Expect(b.Value, Comprobar.CloseTo(88L, 0.2));
                b.Value = 0.0;
                h2.Step(SpellsTestLib.Dt, attack: false, block: true, spell: fuego, mana: b);
                Comprobar.Expect(h2.Barrier, Comprobar.IsFalse);
            });
            Comprobar.Test("con bastón no hay parry", () =>
            {
                var m = new Melee(Weapons.Of(CombatItems.Baston));
                m.Step(SpellsTestLib.Dt, attack: false, block: true);
                Comprobar.Expect(m.Receive(frontal: true, weight: 1.0), Comprobar.IsNot(GuardResult.Parried));
            });
        });
        Comprobar.Group("efectos en la pelea (§17.6)", () =>
        {
            ActionFight fight(DartList<CreatureElement> el = null)
            {
                el ??= DartList<CreatureElement>.Unmodifiable(new CreatureElement[] { CreatureElement.Plant });
                var f = new ActionFight(zoneId: 1L, wild: DartList<Fighter>.Of(new Fighter[] { new Fighter(SpellsTestLib.Mon("w0", Side.Wild, el: el)) }), seed: 1L);
                f.FirstStrikePending = false;
                f.Join("a", creature: new Fighter(SpellsTestLib.Mon("p:a:1", Side.Party, owner: "a"), owner: "a"));
                return f;
            }
            Comprobar.Test("fuego quema, hielo ralentiza, agua moja y apaga", () =>
            {
                var f = fight();
                var w = f.Fighters["w0"];
                f.PlayerHit("a", "w0", new PlayerHit(@base: 10.0, spell: Spells.Fuego, charge: 1.0));
                Comprobar.Expect(w.C.Statuses.Get(Status.Burn), 2L);
                f.PlayerHit("a", "w0", new PlayerHit(@base: 6.0, spell: Spells.Agua));
                Comprobar.Expect(w.C.Statuses.Get(Status.Burn), Comprobar.IsNull);
                Comprobar.Expect(w.C.Statuses.Get(Status.Wet), 1L);
                f.PlayerHit("a", "w0", new PlayerHit(@base: 8.0, spell: Spells.Hielo));
                Comprobar.Expect(w.Slow, Spells.SlowTime);
                f.Step(SpellsTestLib.Dt);
                Comprobar.Expect(w.Slow, Comprobar.LessThan(Spells.SlowTime));
                var tierra = new PlayerHit(@base: 8.0, spell: Spells.Tierra, poise: 3.0);
                Comprobar.Expect(PlayerHit.FromJson(tierra.ToJson()).Spell, Spells.Tierra);
            });
            Comprobar.Test("rayo en seco: encoge y carga; mojada: Tormenta ×1,5 (§17.8)", () =>
            {
                var dry = fight();
                var w = dry.Fighters["w0"];
                double d1 = dry.PlayerHit("a", "w0", new PlayerHit(@base: 10.0, spell: Spells.Rayo));
                Comprobar.Expect(w.Flinch, Spells.StunTime);
                Comprobar.Expect(w.C.Statuses.Get(Status.Charged), 1L);
                var wet = fight();
                var v = wet.Fighters["w0"];
                wet.PlayerHit("a", "w0", new PlayerHit(@base: 1.0, spell: Spells.Agua));
                double d2 = wet.PlayerHit("a", "w0", new PlayerHit(@base: 10.0, spell: Spells.Rayo));
                Comprobar.Expect(d2, Comprobar.GreaterThan(d1 * 1.4));
                Comprobar.Expect(v.C.Statuses.Get(Status.Wet), Comprobar.IsNull);
                Comprobar.Expect(v.Stagger, Comprobar.GreaterThanOrEqualTo(1.4));
            });
            Comprobar.Test("pasa por la afinidad: fuego a planta pega más que a agua", () =>
            {
                var a = fight(el: DartList<CreatureElement>.Unmodifiable(new CreatureElement[] { CreatureElement.Plant }));
                var b = fight(el: DartList<CreatureElement>.Unmodifiable(new CreatureElement[] { CreatureElement.Water }));
                var h = new PlayerHit(@base: 10.0, spell: Spells.Fuego);
                Comprobar.Expect(a.PlayerHit("a", "w0", h), Comprobar.GreaterThan(b.PlayerHit("a", "w0", h)));
            });
            Comprobar.Test("sanar y vigor a tu criatura; vigor ×1,5 a su próxima Q", () =>
            {
                var f = fight();
                var c = f.CreatureOf("a");
                c.C.Hp = 50.0;
                Comprobar.Expect(f.HealCreature("a", Spells.HealCreature), Comprobar.CloseTo(70L, 1e-9));
                Comprobar.Expect(f.Invigorate("a"), Comprobar.IsTrue);
                Comprobar.Expect(c.Vigor, Spells.VigorTime);
                Comprobar.Expect(c.BoostNext, Comprobar.IsTrue);
                var back = Fighter.FromJson(c.ToJson());
                Comprobar.Expect(back.Vigor, Spells.VigorTime);
                Comprobar.Expect(back.BoostNext, Comprobar.IsTrue);
            });
        });
        Comprobar.Group("proyectiles", () =>
        {
            Comprobar.Test("vuelan recto, tocan a una criatura y mueren al final del alcance", () =>
            {
                const double r = 12500.0;
                var bolts = new SpellBolts();
                var fuego = Spells.ById(Spells.Fuego);
                bolts.Shoot(fuego, 0.5, Vector3.Create(0.0, r + 1L, 0.0), Vector3.Create(0.0, 0.0, 1.0));
                var targets = DartList<(Vector3 Center, string Key, double Radius)>.Of(new (Vector3 Center, string Key, double Radius)[]
                {
                    (Center: Vector3.Create(0.0, r + 1L, 8.0), Key: "w1", Radius: 0.6),
                });
                string hit = default;
                for (long i = 0; i < 60 && (hit is null); i++)
                {
                    foreach ((Vector3 At, SpellBolt Bolt, string Key) h in bolts.Step(SpellsTestLib.Dt, ground: (Vector3 _1) => r, targets: targets))
                    {
                        hit = h.Key;
                    }
                }
                Comprobar.Expect(hit, "w1");
                bolts.Shoot(fuego, 0.0, Vector3.Create(0.0, r + 1L, 0.0), Vector3.Create(0.0, 0.0, 1.0), extraReach: 10.0);
                (Vector3 At, SpellBolt Bolt, string Key)? end = default;
                for (long i = 0; i < 200 && (end is null); i++)
                {
                    var hs = bolts.Step(SpellsTestLib.Dt, ground: (Vector3 _1) => r);
                    if (hs.IsNotEmpty)
                    {
                        end = (((Vector3 At, SpellBolt Bolt, string Key))(object)hs.First);
                    }
                }
                Comprobar.Expect(end.Value.Key, Comprobar.IsNull);
                // 1,4 s a 22 u/s más 10 u del bastón.
                Comprobar.Expect(end.Value.At.Z, Comprobar.CloseTo(22L * 1.4 + 10L, 0.5));
            });
        });
        Comprobar.Test("guardado y red: maná, hechizo y aura", () =>
        {
            var s = new CombatSave(mana: 42.0, spell: Spells.Rayo, aura: 10.0, auraTime: 4.0);
            var back = CombatSave.FromJson(s.ToJson());
            Comprobar.Expect(back.Mana, 42L);
            Comprobar.Expect(back.Spell, Spells.Rayo);
            Comprobar.Expect(back.Aura, 10L);
            Comprobar.Expect(back.AuraTime, 4L);
            var m = CombatNet.Spell(Spells.Curar, DartList<double>.Of(new double[] { 1.0, 2.0, 3.0 }), 0.5);
            Comprobar.Expect(m["k"], "f6hech");
            Comprobar.Expect(m.ContainsKey("z"), Comprobar.IsFalse);
        });
    }
}
