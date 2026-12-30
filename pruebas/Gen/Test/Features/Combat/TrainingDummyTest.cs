// Traducido de test/features/combat/training_dummy_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Combat;

public static partial class TrainingDummyTestLib
{

    public static void MainOf()
    {
        Comprobar.Group("muñeco de práctica (§18.5)", () =>
        {
            Comprobar.Test("cada golpe da su número con la misma cuenta y nunca se cansa", () =>
            {
                var d = new TrainingDummy();
                Comprobar.Expect(d.Hit(new PlayerHit(@base: 10.0)), 10L);
                Comprobar.Expect(d.Hit(new PlayerHit(@base: 10.0, mult: 1.4)), 14L);
                for (long i = 0; i < 2000; i++)
                {
                    d.Hit(new PlayerHit(@base: 500.0, mult: 3.0));
                    d.Step((double)1L / 60L);
                }
                // Sigue recibiendo (no cansado) y anota solo los últimos 20.
                Comprobar.Expect(d.Hit(new PlayerHit(@base: 7.0)), 7L);
                Comprobar.Expect(d.Hits, Comprobar.HasLength(20L));
                Comprobar.Expect((((double At, long Damage, bool Reaction))(object)d.Hits.Last).Damage, 7L);
            });
            Comprobar.Test("nunca se tambalea ni quiebra, así el número no cambia solo", () =>
            {
                var d = new TrainingDummy();
                d.Hit(new PlayerHit(@base: 10.0, poise: 100.0, heavy: true, charge: 1.0));
                d.Step((double)1L / 60L);
                Comprobar.Expect(d.Hit(new PlayerHit(@base: 10.0)), 10L);
            });
            Comprobar.Test("las reacciones se ven: mojado y luego rayo es Tormenta ×1,5", () =>
            {
                var d = new TrainingDummy();
                d.Hit(new PlayerHit(@base: 1.0, spell: Spells.Agua));
                Comprobar.Expect(d.Statuses, Comprobar.Contains(Status.Wet));
                long storm = d.Hit(new PlayerHit(@base: 10.0, spell: Spells.Rayo));
                Comprobar.Expect(storm, 15L);
                Comprobar.Expect((((double At, long Damage, bool Reaction))(object)d.Hits.Last).Reaction, Comprobar.IsTrue);
            });
            Comprobar.Test("se calma: sin golpes por 4 s se le van los estados", () =>
            {
                var d = new TrainingDummy();
                d.Hit(new PlayerHit(@base: 1.0, spell: Spells.Agua));
                for (long i = 0; i < 60L * 5L; i++)
                {
                    d.Step((double)1L / 60L);
                }
                Comprobar.Expect(d.Statuses, Comprobar.IsEmpty);
                Comprobar.Expect(d.Clock, Comprobar.CloseTo(5L, 1e-6));
            });
        });
    }
}
