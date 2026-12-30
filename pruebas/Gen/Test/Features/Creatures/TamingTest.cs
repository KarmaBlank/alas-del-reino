// Traducido de test/features/creatures/taming_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Creatures;

public static partial class TamingTestLib
{

    /// <summary>Doma v2 y ficha de la criatura (`criaturas.md` §17).</summary>
    public static void MainOf()
    {
        var rideable = CreatureFamilyLib.CodexSpecies.FirstWhere((SpeciesDef s) => s.Implemented && (s.Mount == MountKind.Land));
        var small = CreatureFamilyLib.CodexSpecies.FirstWhere((SpeciesDef s) => s.Implemented && (s.Mount == MountKind.None));
        Companion pal(SpeciesDef s, long level = 1, double bond = 60.0)
        {
            var o1_ = new Companion(genome: CreatureGenome.Create(s, 7L), name: s.Name, level: level);
            o1_.Bond = bond;
            return o1_;
        }
        DartMap<string, object> roundTrip(DartMap<string, object> j)
        {
            return (D.AsMap<object, object>(D.JsonDecode(D.JsonEncode(j)))).Cast<string, object>();
        }
        Comprobar.Group("Corazones y comida (§17.1, §17.2)", () =>
        {
            Comprobar.Test("5 corazones de 20", () =>
            {
                Comprobar.Expect(Hearts.Of(0.0), 0L);
                Comprobar.Expect(Hearts.Of(39.9), 1L);
                Comprobar.Expect(Hearts.Of(60.0), 3L);
                Comprobar.Expect(Hearts.Of(100.0), 5L);
                Comprobar.Expect(Hearts.Progress(50.0), Comprobar.CloseTo(0.5, 1e-9));
            });
            Comprobar.Test("tres favoritas la dejan domable; te sigue 45 s", () =>
            {
                var s = new TrustState();
                for (long i = 0; i < 3; i++)
                {
                    Comprobar.Expect(s.Ready, Comprobar.IsFalse);
                    TrustRules.Feed(s, Food.Honey, Food.Honey);
                    Comprobar.Expect(s.Following, Comprobar.IsTrue);
                    TrustRules.Tick(s, Temperament.Curious, new TrustContext(distance: 4.0), TrustRules.FoodCooldown);
                }
                Comprobar.Expect(s.Hearts, 3L);
                Comprobar.Expect(s.Ready, Comprobar.IsTrue);
                TrustRules.Tick(s, Temperament.Curious, new TrustContext(distance: 4.0), TrustRules.FollowTime);
                Comprobar.Expect(s.Following, Comprobar.IsFalse);
            });
            Comprobar.Test("deja de seguirte lejos; que corras a su lado no la espanta", () =>
            {
                var far = new TrustState();
                TrustRules.Feed(far, Food.Fish, Food.Fish);
                TrustRules.Tick(far, Temperament.Curious, new TrustContext(distance: 40.0), 0.1);
                Comprobar.Expect(far.Following, Comprobar.IsFalse);
                var shy = new TrustState();
                TrustRules.Feed(shy, Food.Fish, Food.Fish);
                var r = TrustRules.Tick(shy, Temperament.Shy, new TrustContext(distance: 5.0, abrupt: true), 0.1);
                Comprobar.Expect(r, TrustReaction.None);
                Comprobar.Expect(shy.Following, Comprobar.IsTrue);
            });
            Comprobar.Test("el cerebro sigue a quien le dio de comer, fuera de su terreno", () =>
            {
                var b = new CreatureBrain(temperament: Temperament.Territorial, active: ActiveTime.Always, home: new Vector3(default(Vector3.CtorZero)), size: 1.0, seed: 3L);
                var me = Vector3.Create(60.0, 0.0, 0.0);
                // lejos de su territorio (30 u)
                b.Trail = me;
                var pos = Vector3.Create(45.0, 0.0, 0.0);
                b.Decide(0.1, pos, Vector3.Create(1.0, 0.0, 0.0), new DartList<PlayerSighting>());
                Comprobar.Expect(b.State, Comprobar.IsNot(BrainStateOfCreatureBrain.Wander));
                Comprobar.Expect(b.DesiredVelocity.X, Comprobar.GreaterThan(0L));
                // Ya a su lado: se queda quieta.
                b.Decide(0.1, Vector3.Create(58.0, 0.0, 0.0), Vector3.Create(1.0, 0.0, 0.0), new DartList<PlayerSighting>());
                Comprobar.Expect(b.DesiredVelocity.Length, 0L);
            });
        });
        Comprobar.Group("Vínculo de la compañera (§17.3, §17.4)", () =>
        {
            Comprobar.Test("rendida tras pelear empieza en 2 corazones; por comida, en 3", () =>
            {
                Comprobar.Expect(Hearts.Of(BondRules.Yielded), 2L);
                Comprobar.Expect(Hearts.Of(BondRules.Start), 3L);
            });
            Comprobar.Test("comida, pelea y tiempo suben el vínculo; nunca pasa de 100", () =>
            {
                var c = pal(rideable, bond: 60.0);
                Comprobar.Expect(BondRules.Feed(c, rideable.Favorite), BondRules.FavoriteFood);
                Comprobar.Expect(BondRules.Feed(c, rideable.Favorite, sinceLast: 2.0), 0L);
                c.GainXp(10L);
                Comprobar.Expect(c.Bond, Comprobar.CloseTo(60L + 4L + 3L, 1e-9));
                BondRules.TimeOut(c, 120.0);
                Comprobar.Expect(c.Bond, Comprobar.CloseTo(68L, 1e-9));
                BondRules.TimeOut(c, 1e6);
                Comprobar.Expect(c.Bond, 100L);
            });
            Comprobar.Test("nivel tope 30", () =>
            {
                var c = pal(small, level: 29L);
                var up = c.GainXp(100000L);
                Comprobar.Expect(up, DartList<long>.Of(new long[] { 30L }));
                Comprobar.Expect(c.Level, Companion.MaxLevel);
                Comprobar.Expect(c.XpToNext, 0L);
                Comprobar.Expect(c.GainXp(50L), Comprobar.IsEmpty);
            });
        });
        Comprobar.Group("Mejoras (§17.6)", () =>
        {
            Comprobar.Test("un punto por nivel y tope por corazones", () =>
            {
                var c = pal(small, level: 4L, bond: 40.0);
                // 3 puntos, 2 corazones
                Comprobar.Expect(c.UpgradePoints, 3L);
                Comprobar.Expect(c.Raise(CreatureStat.Strength), Comprobar.IsTrue);
                Comprobar.Expect(c.Raise(CreatureStat.Strength), Comprobar.IsTrue);
                Comprobar.Expect(c.Raise(CreatureStat.Strength), Comprobar.IsFalse);
                // tope 2 ♥
                Comprobar.Expect(c.Raise(CreatureStat.Guard), Comprobar.IsTrue);
                Comprobar.Expect(c.Raise(CreatureStat.Speed), Comprobar.IsFalse);
                // sin puntos
                Comprobar.Expect(c.UpgradePoints, 0L);
                var b = CompanionBoosts.Of(c);
                Comprobar.Expect(b.Damage, Comprobar.CloseTo(1.10, 1e-9));
                Comprobar.Expect(b.DamageTaken, Comprobar.CloseTo(0.95, 1e-9));
            });
        });
        Comprobar.Group("Equipo (§17.7, `fauna_por_planeta.md` §5)", () =>
        {
            Comprobar.Test("la silla solo en montables; devuelve lo que se quitó", () =>
            {
                var c = pal(rideable);
                var (ok, old) = c.Equip(GearItems.SillaCuero);
                Comprobar.Expect(ok, Comprobar.IsTrue);
                Comprobar.Expect(old, Comprobar.IsNull);
                var (ok2, old2) = c.Equip(GearItems.SillaViaje);
                Comprobar.Expect(ok2, Comprobar.IsTrue);
                Comprobar.Expect(old2, GearItems.SillaCuero);
                var s = pal(small);
                Comprobar.Expect(s.Equip(GearItems.SillaCuero).Item1, Comprobar.IsFalse);
                Comprobar.Expect(s.Equip(GearItems.Cascabel).Item1, Comprobar.IsTrue);
                Comprobar.Expect(CompanionBoosts.Of(s).AbilityCharge, Comprobar.CloseTo(1.2, 1e-9));
                Comprobar.Expect(s.Unequip(GearSlot.Amulet), GearItems.Cascabel);
                Comprobar.Expect(s.Unequip(GearSlot.Amulet), Comprobar.IsNull);
            });
            Comprobar.Test("peto de escamas: menos daño, algo más lenta", () =>
            {
                var c = pal(rideable);
                c.Equip(GearItems.PetoEscamas);
                var b = CompanionBoosts.Of(c);
                Comprobar.Expect(b.DamageTaken, Comprobar.CloseTo(0.8, 1e-9));
                Comprobar.Expect(b.Speed, Comprobar.CloseTo(0.95, 1e-9));
            });
        });
        Comprobar.Group("Ficha para el menú (§17.9)", () =>
        {
            Comprobar.Test("progreso, corazones, casillas, mejoras y habilidades", () =>
            {
                var c = pal(rideable, level: 6L, bond: 70.0);
                c.Xp = 30L;
                var s = CompanionSheet.Of(c);
                Comprobar.Expect(s.LevelProgress, Comprobar.CloseTo((double)30L / 120L, 1e-9));
                Comprobar.Expect(s.Hearts, 3L);
                Comprobar.Expect(s.HeartsLabel, "♥♥♥♡♡");
                // Silla, alforjas y dos amuletos (`fauna_por_planeta.md` §5).
                Comprobar.Expect(s.Slots, Comprobar.HasLength(4L));
                Comprobar.Expect(((SlotView)(object)s.Slots.First).Usable, Comprobar.IsTrue);
                Comprobar.Expect(((SlotView)(object)s.Slots.First).Options, Comprobar.IsNotEmpty);
                Comprobar.Expect(s.Points, 5L);
                Comprobar.Expect(s.Upgrades.Every((UpgradeView u) => (u.Cap == 3) && u.CanRaise), Comprobar.IsTrue);
                Comprobar.Expect(s.NextTechniques.Map(((long Level, string Name) t) => t.Level), Comprobar.EveryElement(10L));
                var abilities = s.Abilities;
                Comprobar.Expect(abilities, Comprobar.IsNotEmpty);
                foreach (var a in abilities)
                {
                    Comprobar.Expect(a.What, Comprobar.IsNotEmpty);
                    Comprobar.Expect(a.Helps, Comprobar.IsNotEmpty);
                }
                var uses = D.Build(new DartSet<AbilityUse>(), l2_ =>
                {
                    foreach (var a in abilities)
                    {
                        l2_.AddAll(a.Uses);
                    }
                });
                Comprobar.Expect(uses, Comprobar.ContainsAll(AbilityUse.Values));
                Comprobar.Expect(((FieldAbility)(object)s.FieldAbilities.First).Ready, Comprobar.IsTrue);
                // la monta
            });
            Comprobar.Test("una que no se monta: sin usos montados ni silla", () =>
            {
                var s = CompanionSheet.Of(pal(small));
                Comprobar.Expect(((SlotView)(object)s.Slots.First).Usable, Comprobar.IsFalse);
                Comprobar.Expect(((SlotView)(object)s.Slots.First).Options, Comprobar.IsEmpty);
                var uses = D.Build(new DartSet<AbilityUse>(), l3_ =>
                {
                    foreach (var a in s.Abilities)
                    {
                        l3_.AddAll(a.Uses);
                    }
                });
                Comprobar.Expect(uses.Contains(AbilityUse.MountedPrimary), Comprobar.IsFalse);
                Comprobar.Expect(uses, Comprobar.Contains(AbilityUse.Release));
            });
        });
        Comprobar.Group("Guardado (§17.10)", () =>
        {
            Comprobar.Test("ida y vuelta por JSON", () =>
            {
                var c = pal(rideable, level: 5L, bond: 55.0);
                c.Equip(GearItems.SillaJuncos);
                c.Equip(GearItems.CintaRoja);
                c.Raise(CreatureStat.Vigor);
                var back = Companion.FromJson(roundTrip(c.ToJson()));
                Comprobar.Expect(back.Bond, 55L);
                Comprobar.Expect(back.Upgrades.Rank(CreatureStat.Vigor), 1L);
                Comprobar.Expect(back.Gear.Saddle, GearItems.SillaJuncos);
                Comprobar.Expect(((string)(object)back.Gear.Amulets.First), GearItems.CintaRoja);
            });
            Comprobar.Test("partida vieja: 3 corazones, sin mejoras ni equipo", () =>
            {
                var j = pal(small).ToJson();
                j.Remove("bond");
                j.Remove("up");
                j.Remove("gear");
                var back = Companion.FromJson(roundTrip(j));
                Comprobar.Expect(back.Hearts, 3L);
                Comprobar.Expect(back.Upgrades.Spent, 0L);
                Comprobar.Expect(back.Gear.IsEmpty, Comprobar.IsTrue);
            });
        });
    }
}
