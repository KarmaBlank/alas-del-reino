// Traducido de test/features/combat/weapon_kinds_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Combat;

public static partial class WeaponKindsTestLib
{

    /// <summary>`combate.md` §17.1–17.2: espada y escudo, y mandoble.</summary>
    public static void MainOf()
    {
        const double dt = 0.016666666666666666;
        void hold(Melee m, double s, bool block = false, bool attack = false)
        {
            for (long i = 0; i < D.Round((s / dt)); i++)
            {
                m.Step(dt, attack: attack, block: block);
            }
        }
        var shield = Weapons.Of(CombatItems.EspadaEscudo);
        var great = Weapons.Of(CombatItems.Mandoble);
        Comprobar.Test("cada uno es de su clase y usa la izquierda", () =>
        {
            Comprobar.Expect(shield.Kind, WeaponKind.Shield);
            Comprobar.Expect(great.Kind, WeaponKind.TwoHand);
            Comprobar.Expect(Weapons.Of(CombatItems.Espada).Kind, WeaponKind.OneHand);
            Comprobar.Expect(Weapons.Of(CombatItems.Arco).Kind, WeaponKind.Bow);
            Comprobar.Expect(shield.Kind.UsesLeftHand, Comprobar.IsTrue);
            Comprobar.Expect(WeaponKind.OneHand.UsesLeftHand, Comprobar.IsFalse);
            Comprobar.Expect(great.Damage, Comprobar.GreaterThan(shield.Damage));
            Comprobar.Expect(great.Reach, Comprobar.GreaterThan(shield.Reach));
            Comprobar.Expect(shield.Speed, Comprobar.GreaterThan(great.Speed));
        });
        Comprobar.Test("el escudo bloquea con la mitad de estamina y deja pasar poco", () =>
        {
            var a = new Melee(shield);
            var b = new Melee(Weapons.Of(CombatItems.Espada));
            // Solo lo del golpe (mantener el bloqueo gasta igual con los dos).
            DartList<double> spent = new DartList<double>();
            foreach (var m in DartList<Melee>.Of(new Melee[] { a, b }))
            {
                hold(m, 0.4, block: true);
                double before = m.Stamina.Value;
                m.Receive(frontal: true, weight: 1.0);
                spent.Add(before - m.Stamina.Value);
            }
            double spentA = spent[0];
            double spentB = spent[1];
            Comprobar.Expect(spentA, Comprobar.CloseTo(spentB * 0.5, 1e-9));
            Comprobar.Expect(a.DamageThrough(GuardResult.Blocked, 20.0), Comprobar.CloseTo(1L, 1e-9));
        });
        Comprobar.Test("parry: la espada sola tiene la ventana larga; el escudo es para aguantar", () =>
        {
            var a = new Melee(Weapons.Of(CombatItems.Espada));
            a.Stamina.Value = 100.0;
            hold(a, 0.2, block: true);
            Comprobar.Expect(a.Receive(frontal: true, weight: 1.0), GuardResult.Parried);
            var c = new Melee(shield);
            hold(c, 0.2, block: true);
            Comprobar.Expect(c.Receive(frontal: true, weight: 1.0), GuardResult.Blocked);
            Comprobar.Expect(shield.BlockPass < Weapons.Of(CombatItems.Espada).BlockPass, Comprobar.IsTrue);
            var b = new Melee(great);
            hold(b, 0.15, block: true);
            Comprobar.Expect(b.Receive(frontal: true, weight: 1.0), GuardResult.Blocked);
        });
        Comprobar.Test("el mandoble gasta más por golpe y barre más ancho", () =>
        {
            var m = new Melee(great);
            hold(m, 0.05, attack: true);
            hold(m, 0.05);
            Comprobar.Expect(PlayerStamina.Max - m.Stamina.Value, Comprobar.CloseTo(PlayerStamina.LightCost * 1.4, 1e-9));
            var p = new WeaponPose(yaw: 0.9, x: 0.1);
            Comprobar.Expect(p.WithOff(0.0, sweep: great.SweepScale).Yaw, Comprobar.CloseTo(1.17, 1e-9));
        });
        Comprobar.Test("el fuerte del mandoble tambalea más y viaja en la sala", () =>
        {
            var c = new Combatant(id: "w0", side: Side.Wild, species: 1L, seed: 1L, level: 3L, elements: DartList<CreatureElement>.Unmodifiable(new CreatureElement[] { CreatureElement.Fire }), maxHp: 200L, atk: 5.0, def: 2.0, spd: 5.0, techniques: new DartList<string>());
            var f = new ActionFight(zoneId: 1L, wild: DartList<Fighter>.Of(new Fighter[] { new Fighter(c) }), seed: 1L);
            f.FirstStrikePending = false;
            f.Join("a");
            var hit = new PlayerHit(@base: 14.0, heavy: true, twoHand: true);
            f.PlayerHit("a", "w0", hit);
            Comprobar.Expect(f.Fighters["w0"].Stagger, Comprobar.CloseTo(0.8, 1e-9));
            Comprobar.Expect(PlayerHit.FromJson(hit.ToJson()).TwoHand, Comprobar.IsTrue);
        });
        Comprobar.Test("el escudo arriba queda de frente a la vista", () =>
        {
            var (arm, _, _) = HandView.GuardPoses;
            var left = Quaternion.Copy(arm);
            left.SetValues(arm.X, -arm.Y, -arm.Z, arm.W);
            Vector3 face(double k)
            {
                var o1_ = Vector3.Create(0.0, 0.0, 1.0);
                o1_.ApplyQuaternion(left * HandView.ShieldInFist(k));
                return o1_;
            }
            Comprobar.Expect(face(1.0).Z, Comprobar.GreaterThan(0.99));
            // En guardia, de tres cuartos (§18.23): girado hacia adentro.
            Comprobar.Expect(face(0.0).X, Comprobar.GreaterThan(0.2), reason: "en guardia, hacia adentro");
            Comprobar.Expect(face(0.0).Z, Comprobar.GreaterThan(0.9), reason: "se ve el frente");
        });
        Comprobar.Test("arco: la tensión va a la mano izquierda (§17.3)", () =>
        {
            Comprobar.Expect(WeaponPose.Bow(0.6).Off, Comprobar.CloseTo(0.6, 1e-9));
            Comprobar.Expect(WeaponPose.Bow(0.0).Off, 0L);
        });
    }
}
