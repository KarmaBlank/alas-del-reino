// Traducido de test/features/combat/weapon_hand_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Combat;

public static partial class WeaponHandTestLib
{

    /// <summary>
    /// `combate.md` §4.6: la mano de la vista sigue la pose del arma (x
    /// derecha, y arriba, z adelante).
    /// </summary>
    public static void MainOf()
    {
        // Hacia dónde apunta la punta del arma con la pose [w].
        Vector3 tip(WeaponPose w)
        {
            var o1_ = Vector3.Create(0.0, -1.0, 0.0);
            o1_.ApplyQuaternion(HandView.WeaponArm(w) * HandView.ItemInFist);
            return o1_;
        }
        WeaponPose at(SwingKind k, MeleePhase phase, double progress)
        {
            var m = new Melee();
            m.Swing = k;
            m.Phase = phase;
            var (wu, a, r) = Melee.Timings.Get(k).Value;
            m.T = progress * ((double)(phase switch
            {
                var c2_ when c2_ == MeleePhase.Windup => wu,
                var c3_ when c3_ == MeleePhase.Active => a,
                _ => r,
            }));
            return WeaponPose.Of(m);
        }
        Comprobar.Test("en reposo, la guardia: punta arriba y adelante", () =>
        {
            var t = tip(WeaponPose.Rest);
            Comprobar.Expect(t.Y, Comprobar.GreaterThan(0.6));
            Comprobar.Expect(t.Z, Comprobar.GreaterThan(0.3));
        });
        Comprobar.Test("tendida y sin giro, la punta va al frente; el giro + a la izquierda", () =>
        {
            var t = tip(new WeaponPose(extend: 1.0));
            Comprobar.Expect(t.Z, Comprobar.GreaterThan(0.9));
            Comprobar.Expect(tip(new WeaponPose(extend: 1.0, yaw: 0.9)).X, Comprobar.LessThan(-0.5));
            Comprobar.Expect(tip(new WeaponPose(extend: 1.0, pitch: 0.9)).Y, Comprobar.LessThan(-0.5));
            Comprobar.Expect(tip(new WeaponPose(roll: 1.2)).X, Comprobar.LessThan(-0.5));
        });
        // Dónde se ve la punta (dirección desde el ojo).
        Vector3 seen(WeaponPose w)
        {
            return HandView.BladeInView(w).Item2;
        }
        Comprobar.Test(("el débil 1 barre en diagonal: de arriba a la derecha a abajo a la " + "izquierda, de canto (§18.24)"), () =>
        {
            for (long i = 0; i <= 10; i++)
            {
                var w = at(SwingKind.Light1, MeleePhase.Active, (double)i / 10);
                // La hoja nunca de punta a la cámara ni de frente: cruza la vista.
                Comprobar.Expect(tip(w).Z, Comprobar.InInclusiveRange(0.05, 0.65), reason: $"paso {i}");
            }
            var from = seen(at(SwingKind.Light1, MeleePhase.Windup, 1.0));
            var mid = seen(WeaponPose.SwingFrame(SwingKind.Light1, 0.5));
            var to = seen(at(SwingKind.Light1, MeleePhase.Active, 1.0));
            Comprobar.Expect(from.X, Comprobar.GreaterThan(0.25));
            Comprobar.Expect(from.Y, Comprobar.GreaterThan(0.25));
            Comprobar.Expect(to.X, Comprobar.LessThan(-0.25));
            Comprobar.Expect(to.Y, Comprobar.LessThan(-0.2));
            // A media pasada, la punta pasa junto a la mira.
            Comprobar.Expect(System.Math.Abs(mid.X) + System.Math.Abs(mid.Y), Comprobar.LessThan(0.3));
            var a = at(SwingKind.Light1, MeleePhase.Windup, 1.0);
            var b = at(SwingKind.Light1, MeleePhase.Active, 1.0);
            Comprobar.Expect(a.X - b.X, Comprobar.GreaterThan(0.1), reason: "la mano también");
        });
        Comprobar.Test("el débil 2 vuelve: de arriba a la izquierda a abajo a la derecha", () =>
        {
            var from = seen(at(SwingKind.Light2, MeleePhase.Windup, 1.0));
            var to = seen(at(SwingKind.Light2, MeleePhase.Active, 1.0));
            Comprobar.Expect(from.X, Comprobar.LessThan(-0.25));
            Comprobar.Expect(from.Y, Comprobar.GreaterThan(0.25));
            Comprobar.Expect(to.X, Comprobar.GreaterThan(0.2));
            Comprobar.Expect(to.Y, Comprobar.LessThan(-0.08));
        });
        Comprobar.Test("el débil 3 es una estocada: la punta al frente y la mano sale", () =>
        {
            var from = at(SwingKind.Light3, MeleePhase.Windup, 1.0);
            var to = at(SwingKind.Light3, MeleePhase.Active, 1.0);
            Comprobar.Expect(tip(from).Z, Comprobar.GreaterThan(0.9));
            Comprobar.Expect(tip(to).Z, Comprobar.GreaterThan(0.9));
            Comprobar.Expect(to.Z - from.Z, Comprobar.GreaterThan(0.2), reason: "se tiende al frente");
        });
        Comprobar.Test("al terminar el reposo vuelve a la guardia", () =>
        {
            var end = at(SwingKind.Light1, MeleePhase.Recover, 1.0);
            var g = tip(WeaponPose.Rest);
            Comprobar.Expect(tip(end).DistanceTo(g), Comprobar.LessThan(0.15));
        });
        Comprobar.Test("el arco: tensado atrás y al centro; al soltar, tirón adelante", () =>
        {
            var drawn = WeaponPose.Bow(1.0);
            Comprobar.Expect(drawn.Z, Comprobar.LessThan(-0.05));
            Comprobar.Expect(drawn.X, Comprobar.LessThan(0L));
            var shot = WeaponPose.Bow(0.0, release: 1.0);
            Comprobar.Expect(shot.Z, Comprobar.GreaterThan(0.03));
            Comprobar.Expect(WeaponPose.Bow(0.0).Z, 0L);
        });
    }
}
