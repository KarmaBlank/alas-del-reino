// Traducido de test/features/combat/arm_dummy_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Combat;

public static partial class ArmDummyTestLib
{

    public static void MainOf()
    {
        const double dt = 0.016666666666666666;
        const double strike = 0.175;
        Comprobar.Test("pega cada 3 s exactos mientras estás cerca (a mitad del barrido)", () =>
        {
            var a = new ArmDummy();
            DartList<double> hits = new DartList<double>();
            for (long i = 1; i <= 60L * 10L; i++)
            {
                if (a.Step(dt, awake: true))
                {
                    hits.Add(i * dt);
                }
            }
            Comprobar.Expect(hits.Length, 3L);
            for (long k = 0; k < hits.Length; k++)
            {
                Comprobar.Expect(hits[k], Comprobar.CloseTo(3.0 * (k + 1) + strike, dt));
            }
        });
        Comprobar.Test("avisa 0,6 s antes: se alza rápido y se queda arriba; después barre", () =>
        {
            var a = new ArmDummy();
            double warnedAt = -1.0;
            double upAt = -1.0;
            for (long i = 1; i <= 179; i++)
            {
                a.Step(dt, awake: true);
                if (warnedAt < 0L && a.Warning > 0L)
                {
                    warnedAt = i * dt;
                }
                if (upAt < 0L && a.Raise >= 1L)
                {
                    upAt = i * dt;
                }
            }
            Comprobar.Expect(warnedAt, Comprobar.CloseTo(3.0 - ArmDummy.Windup, 2L * dt));
            Comprobar.Expect(upAt - warnedAt, Comprobar.LessThan(0.2));
            Comprobar.Expect(a.Raise, 1L);
            a.Step(2L * dt, awake: true);
            Comprobar.Expect(a.Swing, Comprobar.GreaterThan(0L));
            Comprobar.Expect(a.Raise, 0L);
            // Sin aviso, el brazo cuelga quieto.
            for (long i = 0; i < 60; i++)
            {
                a.Step(dt, awake: true);
            }
            Comprobar.Expect(a.Raise, 0L);
            Comprobar.Expect(a.Swing, 0L);
        });
        Comprobar.Test("una esquiva en el aviso cuenta; una a deshora, no", () =>
        {
            var a = new ArmDummy();
            // A deshora (quieto, lejos del golpe): no cuenta.
            a.Step(1.0, awake: true);
            a.NoteDodge();
            Comprobar.Expect(a.DodgeSeen, Comprobar.IsFalse);
            // Durante el aviso: cuenta para este golpe.
            a.Step(1.7, awake: true);
            Comprobar.Expect(a.Warning, Comprobar.GreaterThan(0L));
            a.NoteDodge();
            Comprobar.Expect(a.DodgeSeen, Comprobar.IsTrue);
        });
        Comprobar.Test("un golpe que ya avisó sigue aunque te alejes (la esquiva cuenta)", () =>
        {
            var a = new ArmDummy();
            a.Step(2.7, awake: true);
            Comprobar.Expect(a.Warning, Comprobar.GreaterThan(0L));
            a.NoteDodge();
            bool struck = false;
            for (long i = 0; i < 40; i++)
            {
                // Esquivó hacia atrás: ya no está cerca.
                if (a.Step(dt, awake: false))
                {
                    struck = true;
                }
            }
            Comprobar.Expect(struck, Comprobar.IsTrue);
            Comprobar.Expect(a.DodgeSeen, Comprobar.IsTrue);
            // Después del barrido, lejos, se queda quieto.
            for (long i = 0; i < 30; i++)
            {
                a.Step(dt, awake: false);
            }
            Comprobar.Expect(a.T, 0L);
        });
        Comprobar.Test("si te alejas se queda quieto y empieza de nuevo", () =>
        {
            var a = new ArmDummy();
            // Antes del aviso.
            for (long i = 0; i < 100; i++)
            {
                a.Step(dt, awake: true);
            }
            Comprobar.Expect(a.Step(dt, awake: false), Comprobar.IsFalse);
            Comprobar.Expect(a.Raise, 0L);
            double first = -1.0;
            for (long i = 1; i <= 240; i++)
            {
                if (a.Step(dt, awake: true) && first < 0L)
                {
                    first = i * dt;
                }
            }
            Comprobar.Expect(first, Comprobar.CloseTo(3.0 + strike, dt));
        });
    }
}
