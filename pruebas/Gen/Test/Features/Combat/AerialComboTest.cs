// Traducido de test/features/combat/aerial_combo_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Combat;

public static partial class AerialComboTestLib
{

    public static void MainOf()
    {
        const double dt = 0.016666666666666666;
        AerialCombo falling()
        {
            var o1_ = new AerialCombo();
            o1_.Step(dt, airborne: true, mounted: false);
            return o1_;
        }
        Comprobar.Test("soltarse cuenta la caída y aterrizar la termina", () =>
        {
            var a = falling();
            Comprobar.Expect(a.Falling, Comprobar.IsTrue);
            for (long i = 0; i < 30; i++)
            {
                a.Step(dt, airborne: true, mounted: false);
            }
            Comprobar.Expect(a.FallT, Comprobar.CloseTo(31L * dt, 1e-9));
            Comprobar.Expect(a.Step(dt, airborne: false, mounted: false), Comprobar.IsNull);
            Comprobar.Expect(a.Falling, Comprobar.IsFalse);
        });
        Comprobar.Test("tiempo bala: una vez por caída, con estamina y tiempo", () =>
        {
            var a = falling();
            Comprobar.Expect(a.TryBulletTime(stamina: 10.0, timeLeft: 5.0), Comprobar.IsFalse);
            Comprobar.Expect(a.TryBulletTime(stamina: 50.0, timeLeft: 0.5), Comprobar.IsFalse);
            Comprobar.Expect(a.TryBulletTime(stamina: 50.0, timeLeft: 5.0), Comprobar.IsTrue);
            Comprobar.Expect(a.TryBulletTime(stamina: 50.0, timeLeft: 5.0), Comprobar.IsFalse);
            // Otra caída: vuelve a haber.
            a.Step(dt, airborne: false, mounted: false);
            a.Step(dt, airborne: true, mounted: false);
            Comprobar.Expect(a.TryBulletTime(stamina: 50.0, timeLeft: 5.0), Comprobar.IsTrue);
            // En el suelo no hay.
            Comprobar.Expect(new AerialCombo().TryBulletTime(stamina: 100.0, timeLeft: 9.0), Comprobar.IsFalse);
        });
        Comprobar.Test("silbar: con tiempo, justo o tarde", () =>
        {
            Comprobar.Expect(falling().Whistled(4.0), Rescue.Normal);
            Comprobar.Expect(falling().Whistled(1.4), Rescue.Just);
            Comprobar.Expect(falling().Whistled(3.0, overEnemy: true), Rescue.Just);
            Comprobar.Expect(falling().Whistled(0.8), Rescue.Late);
            Comprobar.Expect(new AerialCombo().Whistled(4.0), Comprobar.IsNull);
            // El primer silbido decide.
            var a = falling();
            a.Whistled(4.0);
            Comprobar.Expect(a.Whistled(1.4), Rescue.Normal);
        });
        Comprobar.Test("el rescate justo da el +25 % al siguiente golpe, una vez", () =>
        {
            var a = falling();
            a.Whistled(1.4);
            Comprobar.Expect(a.Step(dt, airborne: false, mounted: true), Rescue.Just);
            Comprobar.Expect(a.TakeBonus(), AerialCombo.Bonus);
            Comprobar.Expect(a.TakeBonus(), 1L);
            var b = falling();
            b.Whistled(4.0);
            Comprobar.Expect(b.Step(dt, airborne: false, mounted: true), Rescue.Normal);
            Comprobar.Expect(b.TakeBonus(), 1L);
        });
        Comprobar.Test("golpe en caída: solo bajando rápido; la recompensa no pasa de 25 %", () =>
        {
            var a = falling();
            Comprobar.Expect(a.Plunging(1.0), Comprobar.IsFalse);
            Comprobar.Expect(a.Plunging(6.0), Comprobar.IsTrue);
            Comprobar.Expect(new AerialCombo().Plunging(6.0), Comprobar.IsFalse);
            a.Reward();
            a.Reward();
            Comprobar.Expect(a.TakeBonus(), Comprobar.LessThanOrEqualTo(1.25));
        });
        Comprobar.Test("embestir: nada despacio; más peso y rapidez, más daño", () =>
        {
            Comprobar.Expect(AerialCombo.RamDamage(2.0, 7.9), 0L);
            Comprobar.Expect(AerialCombo.RamDamage(2.0, 10.0), Comprobar.GreaterThan(0L));
            Comprobar.Expect(AerialCombo.RamDamage(3.0, 10.0), Comprobar.GreaterThan(AerialCombo.RamDamage(2.0, 10.0)));
        });
        Comprobar.Test("tiempo de caída: más alto, más tiempo; llega a la velocidad final", () =>
        {
            double low = AerialCombo.FallTime(5.0, 0.0);
            double high = AerialCombo.FallTime(40.0, 0.0);
            Comprobar.Expect(low, Comprobar.GreaterThan(0.5));
            Comprobar.Expect(high, Comprobar.GreaterThan(low));
            // A la velocidad final (12 u/s), 60 u más tardan ~5 s.
            Comprobar.Expect(AerialCombo.FallTime(60.0, 12.0), Comprobar.CloseTo(5L, 0.1));
            Comprobar.Expect(AerialCombo.FallTime(0.0, 3.0), 0L);
        });
        Comprobar.Test("JSON de ida y vuelta (coop)", () =>
        {
            var a = falling();
            a.TryBulletTime(stamina: 50.0, timeLeft: 5.0);
            a.Whistled(1.4);
            a.Reward();
            var b = AerialCombo.FromJson(a.ToJson());
            Comprobar.Expect(b.Falling, Comprobar.IsTrue);
            Comprobar.Expect(b.BulletUsed, Comprobar.IsTrue);
            Comprobar.Expect(b.Whistle, Rescue.Just);
            Comprobar.Expect(b.BonusReady, Comprobar.IsTrue);
            Comprobar.Expect(AerialCombo.FromJson(new DartMap<string, object>()).Falling, Comprobar.IsFalse);
        });
    }
}
