#nullable disable
using System.Collections.Generic;
using Worldloom.Features.Combat.Domain;
using Worldloom.Features.Creatures.Domain;
using Worldloom.Features.Inventory.Domain;
namespace Worldloom.Test;

/// <summary>Arcos y flechas que se juegan distinto (`combate_v3.md` §3 y §4).</summary>
public static partial class FlechasTestLib
{
    const double R = 1000.0;
    const double Dt = 1.0 / 120.0;

    /// <summary>Daño por segundo tensando a tope 30 s, con su estamina.</summary>
    static (double Dps, int Shots) Hold(string id)
    {
        var b = new BowDraw { Form = id };
        var st = new PlayerStamina();
        double power = BowTiers.Of(id).Value.Damage, dmg = 0, held = 0;
        int n = 0;
        for (int i = 0; i < 3600; i++)
        {
            st.Step(Dt);
            bool hold = !st.Exhausted && held < BowForm.FullTime(id) + Dt;
            held = hold ? held + Dt : 0;
            if (b.Step(Dt, attack: hold, stamina: st) is { } d) { dmg += ArrowFlight.DamageFor(d) * power; n++; }
        }
        return (dmg / 30.0, n);
    }

    /// <summary>Un tiro recto por una fila de blancos: a cuáles toca.</summary>
    static List<string> Row(string bow, double draw, ArrowKind kind, out Arrow arrow)
    {
        var f = new ArrowFlight();
        var from = Vector3.Create(0.0, R + 5.0, 0.0);
        arrow = f.Shoot(from, Vector3.Create(1.0, 0.05, 0.0), draw, bow: BowTiers.Of(bow), kind: kind);
        var targets = DartList<(Vector3 Center, string Key, double Radius)>.Of(new (Vector3, string, double)[]
        {
            (Vector3.Create(4.0, R + 5.1, 0.0), "a", 0.6), (Vector3.Create(8.0, R + 5.1, 0.0), "b", 0.6), (Vector3.Create(12.0, R + 5.0, 0.0), "c", 0.9),
        });
        var got = new List<string>();
        for (int i = 0; i < 600; i++)
            foreach (var h in f.Step(Dt, ground: _ => R, targets: targets))
                if (h.Key is not null) got.Add(h.Key);
        return got;
    }

    public static void MainOf()
    {
        Comprobar.Test("el corto tira más seguido y sostiene el mismo daño que el largo", () =>
        {
            foreach (var (largo, corto) in new[] { (CombatItems.Arco, BowForm.Short), (CombatItems.ArcoCobre, BowForm.ShortCopper), (CombatItems.ArcoHierro, BowForm.ShortIron) })
            {
                var a = Hold(largo); var b = Hold(corto);
                Comprobar.Expect((double)b.Shots, Comprobar.GreaterThan(a.Shots * 1.3));
                Comprobar.Expect(b.Dps / a.Dps, Comprobar.GreaterThan(0.85), reason: corto + " " + b.Dps / a.Dps);
                Comprobar.Expect(b.Dps / a.Dps, Comprobar.LessThan(1.15), reason: corto + " " + b.Dps / a.Dps);
                Comprobar.Expect(BowForm.Move(corto), Comprobar.GreaterThan(BowForm.Move(largo)));
                Comprobar.Expect(BowTiers.Of(corto).Value.MaxSpeed, Comprobar.LessThan(BowTiers.Of(largo).Value.MaxSpeed));
            }
        });
        Comprobar.Test("el largo a tope atraviesa a uno y se clava en el siguiente; flojo o corto, no", () =>
        {
            var hit = Row(CombatItems.ArcoHierro, 1.0, ArrowKind.Normal, out var a);
            Comprobar.Expect(string.Join(",", hit), "a,b");
            Comprobar.Expect(a.StuckTo, "b");
            Comprobar.Expect(string.Join(",", Row(CombatItems.ArcoHierro, 0.8, ArrowKind.Normal, out _)), "a");
            Comprobar.Expect(string.Join(",", Row(BowForm.ShortIron, 1.0, ArrowKind.Normal, out _)), "a");
        });
        Comprobar.Test("la de fuego sale encendida y todas viajan enteras por el coop", () =>
        {
            foreach (var k in ArrowKind.All)
            {
                var a = new ArrowFlight().Shoot(Vector3.Create(0.0, R, 0.0), Vector3.Create(1.0, 0.0, 0.0), 1.0, bow: BowTiers.Of(CombatItems.Arco), kind: k);
                Comprobar.Expect(a.Burning, k.Fire);
                var b = Arrow.FromJson(a.ToJson());
                Comprobar.Expect(b.Kind == k && b.Pierce && b.Burning == k.Fire, Comprobar.IsTrue, reason: k.Id);
                Comprobar.Expect(ArrowKind.All[k.Index] == k, Comprobar.IsTrue);
            }
            Comprobar.Expect(ArrowKind.Of("flecha_de_otra_version") == ArrowKind.Normal, Comprobar.IsTrue);
        });
        Comprobar.Test("la R pasa solo por las que llevas, y al acabarse una sale la que quede", () =>
        {
            var bag = new Dictionary<string, long> { [CombatItems.Flecha] = 3, [ArrowKind.FireId] = 1 };
            long count(string id) => bag.TryGetValue(id, out var n) ? n : 0;
            Comprobar.Expect(ArrowKind.Next(null, 1, count).Id, ArrowKind.FireId);
            Comprobar.Expect(ArrowKind.Next(ArrowKind.FireId, 1, count).Id, CombatItems.Flecha);
            Comprobar.Expect(ArrowKind.Next(CombatItems.Flecha, -1, count).Id, ArrowKind.FireId);
            bag[ArrowKind.FireId] = 0;
            Comprobar.Expect(ArrowKind.Ready(ArrowKind.FireId, count).Id, CombatItems.Flecha);
            bag.Clear();
            Comprobar.Expect(ArrowKind.Ready(null, count) is null && ArrowKind.Next(null, 1, count) is null, Comprobar.IsTrue);
        });
        Comprobar.Test("la silbadora hace ir a la curiosa, la tímida solo mira y no te ven mientras", () =>
        {
            foreach (var (t, goes) in new[] { (Temperament.Curious, true), (Temperament.Territorial, true), (Temperament.Shy, false) })
            {
                var b = new CreatureBrain(t, ActiveTime.Always, new Vector3(default(Vector3.CtorZero)), 1.0, 7);
                var at = Vector3.Create(0.0, 0.0, 12.0);
                // Yo, quieto y a la vista, del otro lado.
                var me = DartList<PlayerSighting>.Of(new PlayerSighting[] { new PlayerSighting(Vector3.Create(8.0, 0.0, 0.0), PlayerMotion.Still) });
                b.Hear(at);
                b.Decide(0.1, new Vector3(default(Vector3.CtorZero)), Vector3.Create(1.0, 0.0, 0.0), me);
                Comprobar.Expect(b.LookAt.Z, Comprobar.GreaterThan(11.0));
                Comprobar.Expect(b.DesiredVelocity.Z > 0.1, goes, reason: t.EnumName);
                for (int i = 0; i < 75; i++) b.Decide(0.1, new Vector3(default(Vector3.CtorZero)), Vector3.Create(1.0, 0.0, 0.0), me);
                Comprobar.Expect(b.NoiseLeft, 0.0);
                Comprobar.Expect(b.LookAt is null || b.LookAt.X > 7.0, Comprobar.IsTrue, reason: "vuelve a fijarse en mí");
            }
        });
        Comprobar.Test("la coraza para de frente lo flojo; fuerte, por detrás o abierta, entra", () =>
        {
            var at = Vector3.Create(0.0, R, 0.0);
            var ahead = Vector3.Create(1.0, 0.0, 0.0);
            bool front = Carapace.InFront(at, ahead, Vector3.Create(3.0, R + 0.5, 0.5));
            Comprobar.Expect(front, Comprobar.IsTrue);
            Comprobar.Expect(Carapace.InFront(at, ahead, Vector3.Create(-3.0, R, 0.0)), Comprobar.IsFalse);
            Comprobar.Expect(Carapace.InFront(at, ahead, Vector3.Create(0.0, R, 3.0)), Comprobar.IsFalse, reason: "de costado entra");
            PlayerHit arrow(ArrowKind k) => new PlayerHit(@base: 10.0, poise: 1.5, arrow: true).Scaled(1.0, k.Poise);
            PlayerHit blow(string id) => new PlayerHit(@base: 10.0, poise: Weapons.Of(id).Poise);
            foreach (var weak in new[] { arrow(ArrowKind.Normal), blow(CombatItems.Espada), blow(CombatItems.EspadaEscudo) })
            {
                Comprobar.Expect(Carapace.Stops(weak, front, false), Comprobar.IsTrue);
                Comprobar.Expect(Carapace.Stops(weak, false, false), Comprobar.IsFalse);
                Comprobar.Expect(Carapace.Stops(weak, front, true), Comprobar.IsFalse);
            }
            foreach (var strong in new[] { arrow(ArrowKind.Heavy), blow(CombatItems.Maza), blow(CombatItems.Mandoble), blow("pico_piedra"), new PlayerHit(@base: 5.0, spell: Spells.Agua) })
                Comprobar.Expect(Carapace.Stops(strong, front, false), Comprobar.IsFalse);
            Comprobar.Expect(Carapace.Has(DartList<CreatureElement>.Of(new CreatureElement[] { CreatureElement.Stone })), Comprobar.IsTrue);
            Comprobar.Expect(Carapace.Has(DartList<CreatureElement>.Of(new CreatureElement[] { CreatureElement.Fire, CreatureElement.Stone })), Comprobar.IsFalse);
        });
        Comprobar.Test("todo lo nuevo se puede hacer, tiene uso escrito y va en la mano", () =>
        {
            foreach (var id in new[] { BowForm.Short, BowForm.ShortCopper, BowForm.ShortIron, ArrowKind.HeavyId, ArrowKind.FireId, ArrowKind.WhistleId })
            {
                Comprobar.Expect(Recipes.All.Any((Recipe r) => r.Result == id), Comprobar.IsTrue, reason: id);
                Comprobar.Expect(string.IsNullOrEmpty(ItemUse.Of(id)), Comprobar.IsFalse, reason: id);
            }
            Comprobar.Expect(Weapons.Of(BowForm.Short).IsBow, Comprobar.IsTrue);
        });
    }
}
