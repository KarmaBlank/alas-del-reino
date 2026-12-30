// Traducido de test/features/villages/guardian_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Villages;

public static partial class GuardianTestLib
{

    public static void MainOf()
    {
        Comprobar.Group("Guardián de santuario (aldeas_y_liga.md §9.4)", () =>
        {
            Comprobar.Test("en reposo mira alrededor; al acercarte se alza, se sacude y te mira", () =>
            {
                var m = new GuardianMood(144L);
                var yaws = new DartSet<double>();
                for (long i = 0; i < 60L * 20L; i++)
                {
                    var w2 = m.Step((double)1L / 60L, 100.0, 0.0);
                    Comprobar.Expect(w2.Resting, Comprobar.IsTrue);
                    Comprobar.Expect(w2.LookAtPlayer, Comprobar.IsFalse);
                    yaws.Add(w2.IdleYaw);
                }
                Comprobar.Expect(yaws.Length, Comprobar.GreaterThan(2L), reason: "cambia adónde mira");
                long noticed = 0;
                long shakes = 0;
                for (long i = 0; i < 60L * 3L; i++)
                {
                    var w2 = m.Step((double)1L / 60L, 20.0, 1.0);
                    if (w2.Noticed)
                    {
                        noticed++;
                    }
                    if (w2.Shake)
                    {
                        shakes++;
                    }
                }
                Comprobar.Expect(noticed, 1L);
                Comprobar.Expect(shakes, 1L);
                Comprobar.Expect(m.State, GuardianState.Watch);
                var w = m.Step((double)1L / 60L, 20.0, 1.0);
                Comprobar.Expect(w.LookAtPlayer, Comprobar.IsTrue);
                Comprobar.Expect(w.Resting, Comprobar.IsFalse);
                Comprobar.Expect(w.FacePlayer, Comprobar.IsTrue);
                Comprobar.Expect(m.Step((double)1L / 60L, 20.0, 0.1).FacePlayer, Comprobar.IsFalse);
            });
            Comprobar.Test("con histéresis: vuelve a echarse solo lejos", () =>
            {
                var m = new GuardianMood(1L);
                for (long i = 0; i < 200; i++)
                {
                    m.Step((double)1L / 60L, 20.0, 0.0);
                }
                m.Step((double)1L / 60L, 35.0, 0.0);
                Comprobar.Expect(m.State, GuardianState.Watch);
                m.Step((double)1L / 60L, 50.0, 0.0);
                Comprobar.Expect(m.State, GuardianState.Rest);
            });
        });
        Comprobar.Test("las patas vuelven al suelo de verdad estando quieta (§4.7)", () =>
        {
            var g = CreatureGenome.Create(CreatureFamilyLib.SpeciesByNumber(15L), 3L);
            // El suelo real está 0,4 u más arriba que donde se apoyó al aparecer.
            var body = new CreatureBody(g, position: new Vector3(default(Vector3.CtorZero)));
            body.FootQuery = (Vector3 p) => Vector3.Create(p.X, 0.4, p.Z);
            for (long i = 0; i < 60; i++)
            {
                body.Step((double)1L / 60L);
            }
            // La pata que quedó estirada ya buscó sola el suelo real
            // (`criaturas.md` §5.2.6): se piden las que faltan.
            long left = 0;
            foreach (var f in body.Feet)
            {
                left += (System.Math.Abs(f.Planted.Y - 0.4) > 1e-6) ? 1L : 0L;
            }
            Comprobar.Expect(left, Comprobar.GreaterThan(0L));
            Comprobar.Expect(body.SettleFeet(), left);
            body.Ground.Point.SetValues(0.0, 0.4, 0.0);
            for (long i = 0; i < 120; i++)
            {
                body.Step((double)1L / 60L);
            }
            foreach (var f in body.Feet)
            {
                Comprobar.Expect(f.Planted.Y, Comprobar.CloseTo(0.4, 1e-6));
            }
            Comprobar.Expect(body.SettleFeet(), 0L);
        });
    }
}
