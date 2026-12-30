// Traducido de test/features/creatures/animation_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Creatures;

public static partial class AnimationTestLib
{
    public const double _dt = 0.016666666666666666;

    public static CreatureBody _body(long n)
    {
        return new CreatureBody(CreatureGenome.Create(CreatureFamilyLib.SpeciesByNumber(n), 3L), position: new Vector3(default(Vector3.CtorZero)));
    }

    public static Vector3 _jointPos(CreatureBody b, long j)
    {
        return Vector3.Create(b.Frames[j * 12], b.Frames[j * 12 + 1], b.Frames[j * 12 + 2]);
    }

    public static Vector3 _jointY(CreatureBody b, long j)
    {
        return Vector3.Create(b.Frames[j * 12 + 6], b.Frames[j * 12 + 7], b.Frames[j * 12 + 8]);
    }

    public static void MainOf()
    {
        Comprobar.Group("Animación con peso (criaturas.md §4.5)", () =>
        {
            Comprobar.Test("al arrancar el anca baja; al frenar baja el pecho", () =>
            {
                var b = AnimationTestLib._body(17L);
                for (long i = 0; i < 60; i++)
                {
                    b.Step(AnimationTestLib._dt);
                }
                long n = b.Spine.Count;
                double pitch()
                {
                    return b.Spine.Point(0L).Y - b.Spine.Point(n - 1).Y;
                }
                double rest = pitch();
                double start = rest;
                for (long i = 0; i < 30; i++)
                {
                    b.DesiredVelocity.SetValues(0.0, 0.0, 2.5 * b.Genome.Size);
                    b.Step(AnimationTestLib._dt);
                    if (i == 25)
                    {
                        start = pitch();
                    }
                }
                for (long i = 0; i < 120; i++)
                {
                    b.DesiredVelocity.SetValues(0.0, 0.0, 2.5 * b.Genome.Size);
                    b.Step(AnimationTestLib._dt);
                }
                double brake = rest;
                for (long i = 0; i < 20; i++)
                {
                    b.DesiredVelocity.SetZero();
                    b.Step(AnimationTestLib._dt);
                    if (i == 12)
                    {
                        brake = pitch();
                    }
                }
                Comprobar.Expect(start, Comprobar.GreaterThan(brake), reason: $"arranca {D.S(start)}, frena {D.S(brake)}");
            });
            Comprobar.Test("se inclina hacia dentro de la curva", () =>
            {
                var b = AnimationTestLib._body(17L);
                for (long i = 0; i < 4L * 60L; i++)
                {
                    double t = i * AnimationTestLib._dt;
                    // Curva hacia la derecha (+X) a buena velocidad.
                    double v = 2.5 * b.Genome.Size;
                    b.DesiredVelocity.SetValues(System.Math.Sin(t * 0.8) * v, 0.0, System.Math.Cos(t * 0.8) * v);
                    b.Step(AnimationTestLib._dt);
                }
                Comprobar.Expect(b.Bank, Comprobar.GreaterThan(0.03));
                // El eje Y del lomo se inclina hacia la derecha del cuerpo.
                long mid = D.DivInt(b.Spine.Count, 2);
                var right = Vector3.Create(0.0, 1.0, 0.0).Cross(b.Forward);
                right.Normalize();
                Comprobar.Expect(AnimationTestLib._jointY(b, mid).Dot(right), Comprobar.GreaterThan(0.02));
            });
            Comprobar.Test("las orejas se van atrás al correr y vuelven en reposo", () =>
            {
                var b = AnimationTestLib._body(13L);
                var ears = D.Build(new DartList<long>(), l1_ =>
                {
                    for (long j = 0; j < b.Joints.Length; j++)
                    {
                        if (b.Joints[j].Kind == JointKind.Ear)
                        {
                            l1_.Add(j);
                        }
                    }
                });
                Comprobar.Expect(ears, Comprobar.HasLength(2L));
                long head = b.Joints.IndexWhere((JointDef j) => j.Kind == JointKind.Head);
                double tilt()
                {
                    // Cuánto se echa atrás la oreja respecto de la cabeza.
                    var ey = AnimationTestLib._jointY(b, ears[0]);
                    var hz = Vector3.Create(b.Frames[head * 12 + 9], b.Frames[head * 12 + 10], b.Frames[head * 12 + 11]);
                    return -ey.Dot(hz);
                }
                for (long i = 0; i < 60; i++)
                {
                    b.Step(AnimationTestLib._dt);
                }
                double calm = tilt();
                for (long i = 0; i < 90; i++)
                {
                    b.DesiredVelocity.SetValues(0.0, 0.0, 3L * b.Genome.Size);
                    b.Step(AnimationTestLib._dt);
                }
                Comprobar.Expect(tilt(), Comprobar.GreaterThan(calm + 0.05));
                Comprobar.Expect(AnimationTestLib._jointPos(b, ears[0]).DistanceTo(AnimationTestLib._jointPos(b, head)), Comprobar.LessThan(b.Genome.Size));
            });
            Comprobar.Test("en reposo mira alrededor sin que nadie se lo pida", () =>
            {
                var b = AnimationTestLib._body(13L);
                var dirs = new DartSet<string>();
                for (long i = 0; i < 12L * 60L; i++)
                {
                    b.Step(AnimationTestLib._dt);
                    if ((D.Mod(i, 60)) == 0)
                    {
                        long h = b.Joints.IndexWhere((JointDef j) => j.Kind == JointKind.Head);
                        dirs.Add(D.ToStringAsFixed(b.Frames[h * 12 + 9], 1L));
                    }
                }
                Comprobar.Expect(dirs.Length, Comprobar.GreaterThan(2L));
            });
            Comprobar.Test("al llevarte montado, el lomo sube y baja con los pasos", () =>
            {
                var b = AnimationTestLib._body(15L);
                double lo = 0.0;
                double hi = 0.0;
                for (long i = 0; i < 4L * 60L; i++)
                {
                    b.DesiredVelocity.SetValues(0.0, 0.0, 2L * b.Genome.Size);
                    b.Step(AnimationTestLib._dt);
                    if (i > 60)
                    {
                        lo = System.Math.Min(lo, b.RiderBob);
                        hi = System.Math.Max(hi, b.RiderBob);
                    }
                }
                Comprobar.Expect(hi - lo, Comprobar.GreaterThan(0.002 * b.Genome.Size));
                Comprobar.Expect(lo, Comprobar.GreaterThan((-0.1) * b.Genome.Size), reason: "suave");
            });
            Comprobar.Test("los andares no saltan de uno a otro en el borde", () =>
            {
                const double leg = 1.0;
                Comprobar.Expect(StepPlanner.GaitFor(0.81, leg), Gait.Trot);
                // Ya trotando, a 0,78 sigue trotando; caminando, a 0,82 sigue igual.
                Comprobar.Expect(StepPlanner.GaitFor(0.78, leg, Gait.Trot), Gait.Trot);
                Comprobar.Expect(StepPlanner.GaitFor(0.82, leg, Gait.Walk), Gait.Walk);
                Comprobar.Expect(StepPlanner.GaitFor(0.7, leg, Gait.Trot), Gait.Walk);
                Comprobar.Expect(StepPlanner.GaitFor(1.75, leg, Gait.Gallop), Gait.Gallop);
            });
        });
    }
}
