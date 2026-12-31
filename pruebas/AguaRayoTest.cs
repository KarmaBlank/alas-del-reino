#nullable disable
using Worldloom.Features.Combat.Domain;
using Worldloom.Features.Creatures.Domain;

namespace Worldloom.Test;

/// <summary>El rayo corre por el agua y los números dicen de qué fue (`combate_v3.md` §6.1, §7.2).</summary>
public static class AguaRayoTestLib
{
    public static void MainOf()
    {
        Comprobar.Test("de cerca llega más que de lejos y se corta", () =>
        {
            Comprobar.Expect(ActionFight.ShockAt(0), ActionFight.ShockNear);
            Comprobar.Expect(ActionFight.ShockAt(3) > ActionFight.ShockAt(9), Comprobar.IsTrue);
            Comprobar.Expect(ActionFight.ShockAt(ActionFight.ShockReach), 0.0);
        });
        Comprobar.Test("la etiqueta va y vuelve; vacía o rara no rompe", () =>
        {
            Comprobar.Expect(ActionFight.ReadTag("").Element, Comprobar.IsNull);
            Comprobar.Expect(ActionFight.ReadTag("99|1").Element, Comprobar.IsNull);
            var (e, a) = ActionFight.ReadTag($"{CreatureElement.Fire.Index}|-1");
            Comprobar.Expect(e, CreatureElement.Fire);
            Comprobar.Expect(a, -1);
        });
        Comprobar.Test("un rayo a una que está en el agua llega a las demás que la tocan, no a la seca", () =>
        {
            var f = Features.Combat.ActionFightTestLib.FightOf(n: 3);
            for (int i = 0; i < 3; i++) { f.Fighters[$"w{i}"].C.Hp = 900; f.Fighters[$"w{i}"].InWater = i < 2; }
            f.Players["a"].InWater = true;
            f.Events.Clear();
            f.PlayerHit("a", "w0", new PlayerHit(@base: 30.0, poise: 1.0, charge: 1.0, spell: Spells.Rayo));
            Comprobar.Expect(f.Fighters["w1"].C.Hp < 900, Comprobar.IsTrue);
            Comprobar.Expect(f.Fighters["w2"].C.Hp, 900.0);
            Comprobar.Expect(900 - f.Fighters["w0"].C.Hp > 900 - f.Fighters["w1"].C.Hp, Comprobar.IsTrue);
            // A ti también te llega, poco.
            Comprobar.Expect(f.Events.Any(e => e.Kind == FightEventKind.Shock && e.Target == "j:a" && e.Value is > 0 and <= 20), Comprobar.IsTrue);
            // El número lleva su elemento.
            Comprobar.Expect(f.Events.Any(e => e.Kind == FightEventKind.Hit && ActionFight.ReadTag(e.Text).Element == CreatureElement.Wind), Comprobar.IsTrue);
        });
        Comprobar.Test("en tierra el rayo no salta", () =>
        {
            var f = Features.Combat.ActionFightTestLib.FightOf(n: 2);
            double had = f.Fighters["w1"].C.Hp;
            f.PlayerHit("a", "w0", new PlayerHit(@base: 5.0, poise: 1.0, charge: 0.5, spell: Spells.Rayo));
            Comprobar.Expect(f.Fighters["w1"].C.Hp, had);
        });
        Comprobar.Test("el agua moja en un segundo y el rayo le pega más", () =>
        {
            double Hit(bool wet)
            {
                var f = Features.Combat.ActionFightTestLib.FightOf();
                f.Fighters["w0"].InWater = wet;
                Features.Combat.ActionFightTestLib.Run(f, 1.1);
                f.Fighters["w0"].C.Hp = 900;
                f.PlayerHit("a", "w0", new PlayerHit(@base: 30.0, poise: 1.0, charge: 0.5, spell: Spells.Rayo));
                return 900 - f.Fighters["w0"].C.Hp;
            }
            Comprobar.Expect(Hit(true) > Hit(false) * 1.4, Comprobar.IsTrue);
        });
    }
}
