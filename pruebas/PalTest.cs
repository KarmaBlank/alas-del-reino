#nullable disable
namespace Worldloom.Test;

/// <summary>Domar, dar de comer, llevarla en la mochila y pelear con ella.</summary>
public static class PalTestLib
{
    static void Is(bool ok) => Comprobar.Expect(ok, Comprobar.IsTrue);

    public static void MainOf()
    {
        Comprobar.Test("comer: sale de tu mano, muerde tres veces, se acaba y recién ahí se llenan los corazones", () =>
        {
            Is(FeedGesture.Flight(0).Way == 0 && FeedGesture.Flight(FeedGesture.Toss).Way == 1 && FeedGesture.Flight(FeedGesture.Toss).Arc < 1e-9);
            Comprobar.Expect(FeedGesture.Bites, 3);
            double left = 2; int taken = 0;
            for (double t = 0; t <= FeedGesture.Shown; t += 0.02)
            {
                Is(FeedGesture.Left(t) <= left + 1e-9); left = FeedGesture.Left(t);
                Is(FeedGesture.Taken(t) >= taken); taken = FeedGesture.Taken(t);
                if (t < FeedGesture.End) Is(FeedGesture.Fill(t, 0.2, 0.6) == 0.2);
            }
            Is(taken == 3 && left < 1e-6);
            Is(System.Math.Abs(FeedGesture.Fill(FeedGesture.Shown, 0.2, 0.6) - 0.6) < 1e-9 && FeedGesture.Alpha(FeedGesture.Shown) < 1e-9);
        });
        Comprobar.Test("el cuerpo dice si quiere lo que llevas", () =>
        {
            foreach (var s in CreatureFamilyLib.CodexSpecies)
            {
                Is(BodyTalk.MoodFor(s, null) == FoodMood.None);
                if (TameDiet.Taste(s, "baya") == Taste.Loved) Is(BodyTalk.MoodFor(s, "baya") == FoodMood.Wants);
            }
            Is(BodyTalk.Ears(FoodMood.Wants) != BodyTalk.Ears(FoodMood.Refuses));
        });
        Comprobar.Test("con el grupo lleno, la nueva se queda contigo y otra le deja el lugar", () =>
        {
            Companion C(int i) => new(genome: CreatureGenome.Create(CreatureFamilyLib.CodexSpecies[i], 100 + i), name: $"c{i}");
            var party = new CompanionParty();
            for (int i = 0; i < 4; i++) party.Add(C(i));
            var fresh = C(5);
            party.Add(fresh); party.OutIndex = null; party.Equip(fresh);
            Is(party.Party.Contains(fresh) && party.Party.Length == 4 && party.Stable.Length == 1);
        });
        Comprobar.Test("el retrato de cada especie se ve y no toca los bordes", () =>
        {
            foreach (int i in new[] { 0, 7, 20 })
            {
                var px = Portrait.Of(CreatureGenome.Create(CreatureFamilyLib.CodexSpecies[i], 100 + i));
                int full = 0, edge = 0, n = Portrait.Side;
                for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
                    if (px[(y * n + x) * 4 + 3] > 128) { full++; if (x == 0 || y == 0 || x == n - 1 || y == n - 1) edge++; }
                Is(full > n * n / 12 && edge == 0);
            }
        });
        Comprobar.Test("¡a esa!: va por la que le mandas aunque otra esté más cerca", () =>
        {
            var f = ActionFightTestLib.FightOf(n: 3, companion: true);
            var p = f.Fighters["p:a:1"];
            Is(f.Order("a", "w2") == PalDuty.Sent);
            ActionFightTestLib.Run(f, 0.3);
            Comprobar.Expect(p.Target, "w2");
            Is(Fighter.FromJson(p.ToJson()).Ordered == "w2");
            f.PlayerHit("a", "w0", new PlayerHit(@base: 1.0));
            ActionFightTestLib.Run(f, 0.3);
            Comprobar.Expect(p.Target, "w2");
        });
        Comprobar.Test("¡conmigo!: se queda a tu lado sin atacar, y vuelve a pelear sola", () =>
        {
            var f = ActionFightTestLib.FightOf(companion: true);
            var p = f.Fighters["p:a:1"];
            Is(f.Order("a", null) == PalDuty.Heel);
            int hits = 0;
            ActionFightTestLib.Run(f, ActionFight.HeelTime - 1, e => { if (e.Actor == "p:a:1" && e.Kind == FightEventKind.Windup) hits++; });
            Is(hits == 0 && p.Pos.DistanceTo(f.Players["a"].Pos) < 3);
            Is(p.Duty == PalDuty.Heel);
            ActionFightTestLib.Run(f, 1.2);
            Is(p.Duty == PalDuty.Alone);
            f.Order("a", null);
            Is(f.Order("a", null) == PalDuty.Alone);
        });
        Comprobar.Test("suelta sola su habilidad: enseguida si tú la tambaleas; si no, tras esperarte", () =>
        {
            double When(bool open)
            {
                var f = ActionFightTestLib.FightOf(ambush: true, companion: true);
                f.Fighters["w0"].C.Hp = 5000;
                f.Fighters["p:a:1"].Charge = 1.0;
                if (open) f.GuardOutcome("a", "w0", GuardResult.Parried);
                double t = 0, at = -1;
                for (; t < 9 && at < 0; t += 0.05) ActionFightTestLib.Run(f, 0.05, e => { if (e.Kind == FightEventKind.Ability) at = t; });
                return at;
            }
            double quick = When(true), alone = When(false);
            Is(quick is > 0 and < 1.6);
            Is(alone > ActionFight.ComboWait - 0.2 && alone < 8);
        });
        Comprobar.Test("sin niveles: ganar da cariño, no fuerza, y nadie pierde la que tenía", () =>
        {
            var g = CreatureGenome.Create(CreatureFamilyLib.CodexSpecies[0], 100);
            var c = new Companion(genome: g, name: "c", bond: 40);
            var one = PalStats.Of(c);
            BondRules.FightWon(c);
            Is(c.Bond > 40);
            var after = PalStats.Of(c);
            Is(after.MaxHp == one.MaxHp && after.Atk == one.Atk);
            // Igual de fuerte que una salvaje con el mismo cuerpo.
            Comprobar.Expect(c.Strength, BodyGrade.Of(g));
            Is(one.Atk == Combatant.FromGenome("w", Side.Wild, g, level: BodyGrade.Of(g)).Atk);
            // Una que ya era de nivel 20 conserva su fuerza.
            var old = c.ToJson(); old["lv"] = 20L;
            var kept = Companion.FromJson(old);
            Comprobar.Expect(kept.Strength, 20L);
            Is(PalStats.Of(kept).MaxHp > one.MaxHp && PalStats.Of(kept).Atk > one.Atk);
        });
    }
}
