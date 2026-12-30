// Traducido de test/core/head_aim_test.dart.
#nullable disable
namespace Worldloom.Test.Core;

public static partial class HeadAimTestLib
{

    /// <summary>`criaturas.md` §4.5.5: la cabeza no gira a lo loco.</summary>
    public static void MainOf()
    {
        const double eps = 1e-9;
        // 60 s con metas al azar que cambian a ratos y a veces cada cuadro;
        // ni el ángulo ni la velocidad angular pasan del tope.
        void soak(HeadAim aim, double hz, long seed)
        {
            var rnd = new DartRandom(seed);
            var l = aim.Limits;
            double dt = 1L / hz;
            double wy = 0.0;
            double wp = 0.0;
            double hold = 0.0;
            for (long i = 0; i < D.Round((60L * hz)); i++)
            {
                hold -= dt;
                if (hold <= 0L)
                {
                    wy = (rnd.NextDouble() * 2L - 1L) * System.Math.PI * 1.2;
                    wp = (rnd.NextDouble() * 2L - 1L) * 1.5;
                    hold = (rnd.NextDouble() < 0.3) ? 0.0 : rnd.NextDouble() * 1.5;
                }
                double py = aim.Yaw;
                double pp = aim.Pitch;
                aim.Step(dt, wantYaw: wy + (rnd.NextDouble() - 0.5) * 0.2, wantPitch: wp, bodyTurn: (rnd.NextDouble() - 0.5) * 0.02);
                Comprobar.Expect(System.Math.Abs(aim.Yaw), Comprobar.LessThanOrEqualTo(l.YawMax + eps));
                Comprobar.Expect(aim.Pitch, Comprobar.LessThanOrEqualTo(l.PitchUp + eps));
                Comprobar.Expect(aim.Pitch, Comprobar.GreaterThanOrEqualTo((-l.PitchDown) - eps));
                Comprobar.Expect(aim.AngularSpeed, Comprobar.LessThanOrEqualTo(l.MaxSpeed + eps));
                // Lo que se movió en el paso, sin contar el giro del cuerpo.
                double dy = aim.Yaw - py;
                double dp = aim.Pitch - pp;
                Comprobar.Expect(System.Math.Sqrt(dy * dy + dp * dp) / dt, Comprobar.LessThanOrEqualTo(l.MaxSpeed + (0.02 / dt)));
            }
        }
        Comprobar.Test("60 s de metas al azar: nunca pasa los topes, a 60, 30 y 15 Hz", () =>
        {
            foreach (double hz in DartList<double>.Of(new double[] { 60.0, 30.0, 15.0, 7.0 }))
            {
                foreach (double size in DartList<double>.Of(new double[] { 0.4, 1.0, 3.0 }))
                {
                    var aim = new HeadAim(new HeadLimits(yawMax: 1.4).Scaled(size));
                    soak(aim, hz, D.Round((hz * 10L + size * 7L)));
                }
            }
        });
        Comprobar.Test("a 15 Hz no oscila: llega a la meta y se queda", () =>
        {
            var aim = new HeadAim(new HeadLimits(yawMax: 1.4));
            for (long i = 0; i < 30; i++)
            {
                aim.Step((double)1L / 15L, wantYaw: 1.0);
            }
            Comprobar.Expect(aim.Yaw, Comprobar.CloseTo(1.0, 1e-3));
            Comprobar.Expect(aim.AngularSpeed, Comprobar.LessThan(1e-2));
            // Sin pasarse en el camino (resorte crítico).
            var b = new HeadAim(new HeadLimits(yawMax: 1.4));
            double most = 0.0;
            for (long i = 0; i < 60; i++)
            {
                b.Step((double)1L / 15L, wantYaw: 1.0);
                most = System.Math.Max(most, b.Yaw);
            }
            Comprobar.Expect(most, Comprobar.LessThanOrEqualTo(1.0 + 1e-6));
        });
        Comprobar.Test("da lo mismo el paso: 60 Hz y 15 Hz terminan igual", () =>
        {
            var a = new HeadAim(new HeadLimits(yawMax: 1.4));
            var b = new HeadAim(new HeadLimits(yawMax: 1.4));
            for (long i = 0; i < 60; i++)
            {
                a.Step((double)1L / 60L, wantYaw: 0.8, wantPitch: 0.3);
            }
            for (long i = 0; i < 15; i++)
            {
                b.Step((double)1L / 15L, wantYaw: 0.8, wantPitch: 0.3);
            }
            Comprobar.Expect(b.Yaw, Comprobar.CloseTo(a.Yaw, 1e-3));
            Comprobar.Expect(b.Pitch, Comprobar.CloseTo(a.Pitch, 1e-3));
        });
        Comprobar.Test("meta detrás que cruza ±180°: no salta de un tope al otro", () =>
        {
            var aim = new HeadAim(new HeadLimits(yawMax: 1.4));
            for (long i = 0; i < 60; i++)
            {
                aim.Step((double)1L / 60L, wantYaw: 1.2);
            }
            // Detrás, temblando entre +179° y −179°.
            for (long i = 0; i < 300; i++)
            {
                double w = System.Math.PI - 0.02 + (D.IsEven(i) ? (double)(0L) : (double)(0.04));
                aim.Step((double)1L / 60L, wantYaw: w);
                Comprobar.Expect(aim.Yaw, Comprobar.GreaterThan(1.0));
            }
            // Del otro lado y claramente adelante: ahora sí cambia.
            for (long i = 0; i < 120; i++)
            {
                aim.Step((double)1L / 60L, wantYaw: -1.0);
            }
            Comprobar.Expect(aim.Yaw, Comprobar.CloseTo(-1.0, 1e-2));
        });
        Comprobar.Test("dos metas que se alternan a 10 Hz no la hacen ir y venir", () =>
        {
            var aim = new HeadAim(new HeadLimits(yawMax: 1.4));
            long swings = 0;
            long lastSign = 0;
            for (long i = 0; i < 600; i++)
            {
                double w = D.IsEven((D.DivInt(i, 6))) ? 1.1 : -1.1;
                aim.Step((double)1L / 60L, wantYaw: w);
                long s = (aim.Yaw > 0.5) ? 1L : ((aim.Yaw < (-0.5)) ? -1L : 0L);
                if ((s != 0) && (s != lastSign))
                {
                    swings++;
                    lastSign = s;
                }
            }
            Comprobar.Expect(swings, Comprobar.LessThanOrEqualTo(1L));
        });
        Comprobar.Test("una meta que tiembla poco no mueve la cabeza", () =>
        {
            var aim = new HeadAim(new HeadLimits(yawMax: 1.4));
            for (long i = 0; i < 120; i++)
            {
                aim.Step((double)1L / 60L, wantYaw: 0.5);
            }
            var rnd = new DartRandom(4L);
            double most = 0.0;
            for (long i = 0; i < 600; i++)
            {
                aim.Step((double)1L / 60L, wantYaw: 0.5 + (rnd.NextDouble() - 0.5) * 0.06);
                most = System.Math.Max(most, aim.AngularSpeed);
            }
            Comprobar.Expect(most, Comprobar.LessThan(1e-3));
        });
        Comprobar.Test("el cuello hace parte del giro y la cabeza el resto", () =>
        {
            var aim = new HeadAim(new HeadLimits(yawMax: 1.4, neckShare: 0.5));
            for (long i = 0; i < 120; i++)
            {
                aim.Step((double)1L / 60L, wantYaw: 1.2);
            }
            Comprobar.Expect(aim.NeckYaw, Comprobar.CloseTo(0.6, 1e-3));
            Comprobar.Expect(aim.HeadYaw, Comprobar.CloseTo(0.6, 1e-3));
        });
        Comprobar.Test("las grandes giran más lento, con un piso", () =>
        {
            var l = new HeadLimits(yawMax: 1.4);
            Comprobar.Expect(l.Scaled(0.5).MaxSpeed, l.MaxSpeed);
            Comprobar.Expect(l.Scaled(4.0).MaxSpeed, Comprobar.CloseTo(System.Math.PI, 1e-9));
            Comprobar.Expect(l.Scaled(100.0).MaxSpeed, Comprobar.CloseTo(System.Math.PI * 0.75, 1e-9));
            Comprobar.Expect(l.Scaled(100.0).Omega, 6L);
        });
        Comprobar.Test("criaturas a 15 Hz con metas al azar 60 s: dentro de sus topes", () =>
        {
            var picks = D.Build(new DartList<SpeciesDef>(), l1_ =>
            {
                foreach (var plan in BodyPlan.Values)
                {
                    if (plan != BodyPlan.Bird)
                    {
                        l1_.AddAll(CreatureFamilyLib.CodexSpecies.Where((SpeciesDef s) => s.Implemented && (s.Plan == plan)).Take(1L));
                    }
                }
            });
            Comprobar.Expect(picks, Comprobar.IsNotEmpty);
            foreach (var s in picks)
            {
                foreach (double hz in DartList<double>.Of(new double[] { 60.0, 15.0 }))
                {
                    var b = new CreatureBody(CreatureGenome.Create(s, 2L), position: new Vector3(default(Vector3.CtorZero)));
                    var l = b.HeadLimits;
                    var rnd = new DartRandom(D.Hash(s.Name));
                    double hold = 0.0;
                    double dt = 1L / hz;
                    for (long i = 0; i < D.Round((60L * hz)); i++)
                    {
                        hold -= dt;
                        if (hold <= 0L)
                        {
                            double a = rnd.NextDouble() * 2L * System.Math.PI;
                            b.LookTarget = (rnd.NextDouble() < 0.15) ? (Vector3)(null) : (Vector3)(b.Center + (Vector3.Create(System.Math.Sin(a), rnd.NextDouble() * 2L - 1L, System.Math.Cos(a)) * (1L + rnd.NextDouble() * 6L)));
                            b.DesiredVelocity.SetValues((rnd.NextDouble() < 0.5) ? 0.0 : rnd.NextDouble() - 0.5, 0.0, rnd.NextDouble() - 0.5);
                            hold = rnd.NextDouble() * 1.2;
                        }
                        b.Step(dt);
                        Comprobar.Expect(System.Math.Abs(b.LookYaw), Comprobar.LessThanOrEqualTo(l.YawMax + eps));
                        Comprobar.Expect(b.LookPitch, Comprobar.LessThanOrEqualTo(l.PitchUp + eps));
                        Comprobar.Expect(b.LookPitch, Comprobar.GreaterThanOrEqualTo((-l.PitchDown) - eps));
                        Comprobar.Expect(b.HeadAim.AngularSpeed, Comprobar.LessThanOrEqualTo(l.MaxSpeed + eps), reason: $"{s.Name} a {D.S(hz)} Hz");
                    }
                }
            }
        });
    }
}
