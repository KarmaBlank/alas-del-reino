// Traducido de test/features/player/health_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Player;

public static partial class HealthTestLib
{

    public static void MainOf()
    {
        Comprobar.Group("Daño por caída (loop_criaturas.md §14.1)", () =>
        {
            // 1 % de la vida por metro; los primeros 3,5 m, nada.
            double at(double m)
            {
                return Health.FallDamage(m / HealthTuning.MetersPerUnit);
            }
            Comprobar.Test("saltar y bajar una loma no duele", () =>
            {
                Comprobar.Expect(Health.FallDamage(0.3), 0L);
                // un salto
                Comprobar.Expect(at(3.0), 0L);
                Comprobar.Expect(at(3.5), 0L);
            });
            Comprobar.Test("pasada la franja libre, un metro es 1 % de la vida", () =>
            {
                Comprobar.Expect(at(4.0), Comprobar.CloseTo(4L, 1e-9));
                Comprobar.Expect(at(25.0), Comprobar.CloseTo(25L, 1e-9));
                Comprobar.Expect(at(60.0), Comprobar.CloseTo(60L, 1e-9));
                Comprobar.Expect(at(100.0), Comprobar.CloseTo(100L, 1e-9));
                Comprobar.Expect(at(250.0), 100L);
            });
            Comprobar.Test("con otra vida máxima, el mismo porcentaje", () =>
            {
                var t = new HealthTuning(max: 200.0);
                Comprobar.Expect(Health.FallDamage(40L / HealthTuning.MetersPerUnit, t), Comprobar.CloseTo(80L, 1e-9));
            });
        });
        Comprobar.Group("Vida", () =>
        {
            Comprobar.Test("baja con un golpe y avisa si llegó a 0", () =>
            {
                var h = new Health();
                Comprobar.Expect(h.Hurt(40.0), Comprobar.IsFalse);
                Comprobar.Expect(h.Value, 60L);
                Comprobar.Expect(h.Hurt(80.0), Comprobar.IsTrue);
                Comprobar.Expect(h.Value, 0L);
                Comprobar.Expect(h.IsDead, Comprobar.IsTrue);
            });
            Comprobar.Test("se recupera sola tras 5 s sin daño, a 10 por segundo", () =>
            {
                var h = new Health();
                h.Hurt(50.0);
                for (long i = 0; i < 4L * 60L; i++)
                {
                    h.Step((double)1L / 60L);
                }
                Comprobar.Expect(h.Value, 50L);
                // todavía no
                for (long i = 0; i < 3L * 60L; i++)
                {
                    h.Step((double)1L / 60L);
                }
                // ~2 s recuperando.
                Comprobar.Expect(h.Value, Comprobar.CloseTo(70L, 0.5));
                for (long i = 0; i < 10L * 60L; i++)
                {
                    h.Step((double)1L / 60L);
                }
                Comprobar.Expect(h.IsFull, Comprobar.IsTrue);
                Comprobar.Expect(h.Value, 100L);
            });
            Comprobar.Test("sin vida no se recupera sola; restore la llena", () =>
            {
                var h = new Health();
                h.Hurt(100.0);
                for (long i = 0; i < 20L * 60L; i++)
                {
                    h.Step((double)1L / 60L);
                }
                Comprobar.Expect(h.IsDead, Comprobar.IsTrue);
                h.Restore();
                Comprobar.Expect(h.Value, 100L);
                Comprobar.Expect(h.IsDead, Comprobar.IsFalse);
            });
        });
        Comprobar.Group("caída que mataría (2026-12-16)", () =>
        {
            double at(double m)
            {
                return Health.FallDamage(m / HealthTuning.MetersPerUnit);
            }
            Comprobar.Test("sano, menos de 100 m no mata", () =>
            {
                var h = new Health();
                Comprobar.Expect(h.Hurt(at(99.0)), Comprobar.IsFalse);
                Comprobar.Expect(h.Value, Comprobar.CloseTo(1L, 1e-9));
            });
            Comprobar.Test("sano, 100 m o más mata", () =>
            {
                Comprobar.Expect(new Health().Hurt(at(100.0)), Comprobar.IsTrue);
                Comprobar.Expect(new Health().Hurt(at(140.0)), Comprobar.IsTrue);
            });
            Comprobar.Test("herido, una caída menor sí mata", () =>
            {
                var h = new Health();
                h.Hurt(50.0);
                Comprobar.Expect(h.Hurt(at(60.0)), Comprobar.IsTrue);
            });
            Comprobar.Test("dos caídas seguidas suman", () =>
            {
                var h = new Health();
                Comprobar.Expect(h.Hurt(at(40.0)), Comprobar.IsFalse);
                Comprobar.Expect(h.Hurt(at(70.0)), Comprobar.IsTrue);
            });
        });
    }
}
