// Traducido de test/features/creatures/smooth_motion_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Creatures;

public static partial class SmoothMotionTestLib
{

    /// <summary>
    /// `combate.md` §4.6.1 y `criaturas.md` §4.5.4: giros fluidos, encarar al
    /// blanco y el retroceso de un golpe.
    /// </summary>
    public static void MainOf()
    {
        const double dt = 0.016666666666666666;
        var quad = CreatureFamilyLib.CodexSpecies.FirstWhere((SpeciesDef s) => s.Implemented && (s.LegCount == 4));
        CreatureBody make()
        {
            var b = new CreatureBody(CreatureGenome.Create(quad, 3L), position: new Vector3(default(Vector3.CtorZero)));
            for (long i = 0; i < 60; i++)
            {
                b.Step(dt);
            }
            return b;
        }
        double headingOf(Vector3 v)
        {
            return System.Math.Atan2(v.X, v.Z);
        }
        Comprobar.Test("el cuerpo gira con aceleración: sin saltos de un cuadro a otro", () =>
        {
            var b = make();
            double last = headingOf(b.Forward);
            double lastRate = 0.0;
            for (long i = 0; i < 120; i++)
            {
                // Se le pide ir hacia atrás de golpe.
                b.DesiredVelocity.SetValues(0.0, 0.0, -1.0);
                b.Step(dt);
                double h = headingOf(b.Forward);
                double d = h - last;
                if (d > System.Math.PI)
                {
                    d -= 2L * System.Math.PI;
                }
                if (d < (-System.Math.PI))
                {
                    d += 2L * System.Math.PI;
                }
                double rate = d / dt;
                double top = CreatureBody.TurnTop / System.Math.Max(0.6, b.Genome.Size);
                Comprobar.Expect(System.Math.Abs(rate), Comprobar.LessThanOrEqualTo(top + 1e-4));
                // La velocidad angular cambia como mucho lo que da la aceleración
                // (salvo al frenar justo en la meta).
                if (System.Math.Abs(rate) > 1e-3 && System.Math.Abs(lastRate) > 1e-3)
                {
                    Comprobar.Expect(System.Math.Abs((rate - lastRate)), Comprobar.LessThanOrEqualTo(CreatureBody.TurnAccel * dt * 2L + 1e-6));
                }
                last = h;
                lastRate = rate;
            }
        });
        Comprobar.Test("con faceTarget encara a su blanco aunque se mueva de lado", () =>
        {
            var b = make();
            var target = b.Center + Vector3.Create(0.0, 0.0, 6.0);
            b.FaceTarget = target;
            for (long i = 0; i < 180; i++)
            {
                // Rodea: de lado, hacia +X.
                b.DesiredVelocity.SetValues(0.8, 0.0, 0.0);
                b.Step(dt);
            }
            var to = (target - b.Center);
            to.Y = 0.0;
            var f = b.Forward.Clone();
            f.Y = 0.0;
            Comprobar.Expect(f.Normalized().Dot(to.Normalized()), Comprobar.GreaterThan(0.9));
        });
        Comprobar.Test("la cabeza no se arrastra con el cuerpo: sigue mirando lo mismo", () =>
        {
            var b = make();
            var target = b.Center + Vector3.Create(3.0, 0.5, 4.0);
            b.LookTarget = target;
            for (long i = 0; i < 60; i++)
            {
                b.Step(dt);
            }
            // El cuerpo da un giro brusco (a su derecha, dentro del cuello).
            double before = headingOf(b.Forward) + b.LookYaw;
            b.DesiredVelocity.SetValues(1.0, 0.0, 0.3);
            double worst = 0.0;
            for (long i = 0; i < 30; i++)
            {
                b.Step(dt);
                double world = headingOf(b.Forward) + b.LookYaw;
                worst = System.Math.Max(worst, System.Math.Abs((world - before)));
            }
            // La mirada en el mundo casi no se mueve (antes giraba con el cuerpo).
            Comprobar.Expect(worst, Comprobar.LessThan(0.35));
        });
        Comprobar.Test("un golpe empuja la cabeza y vuelve, sin pasarse", () =>
        {
            var b = make();
            var head0 = b.HeadPosition.Clone();
            b.Recoil(Vector3.Create(0.0, 0.0, -1.0), 0.2);
            double peak = 0.0;
            for (long i = 0; i < 40; i++)
            {
                b.Step(dt);
                peak = System.Math.Max(peak, b.RecoilOffset);
            }
            Comprobar.Expect(peak, Comprobar.InInclusiveRange(0.12, 0.24));
            Comprobar.Expect(b.RecoilOffset, Comprobar.LessThan(0.02));
            Comprobar.Expect(b.HeadPosition.DistanceTo(head0), Comprobar.LessThan(0.15));
        });
    }
}
