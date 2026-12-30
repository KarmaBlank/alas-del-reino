// Traducido de test/features/creatures/body_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Creatures;

public static partial class BodyTestLib
{

    public static CreatureGenome _g(long number, long seed = 1)
    {
        return CreatureGenome.Create(CreatureFamilyLib.SpeciesByNumber(number), seed);
    }

    public static void MainOf()
    {
        Comprobar.Group("Cadena de Verlet (§4.2)", () =>
        {
            Comprobar.Test("no se estira más de 2 % ni pasa bajo el suelo", () =>
            {
                var c = new VerletChain(segmentLengths: DartList<double>.Filled(8L, 0.1), radii: DartList<double>.Filled(9L, 0.02), maxBend: 0.8);
                c.LayOut(Vector3.Create(0.0, 1.0, 0.0), Vector3.Create(1.0, 0.0, 0.0));
                var ground = new LocalGround();
                for (long i = 0; i < 600; i++)
                {
                    c.SetRoot(System.Math.Sin(i * 0.05) * 0.5, 1.0, System.Math.Cos(i * 0.03) * 0.5);
                    c.Step((double)1L / 60L, ground);
                }
                Comprobar.Expect(System.Math.Abs((c.MeasuredLength() - c.RestLength)) / c.RestLength, Comprobar.LessThan(0.02));
                for (long i = 0; i < c.Count; i++)
                {
                    Comprobar.Expect(c.Pos[i * 3 + 1], Comprobar.GreaterThanOrEqualTo(0.02 - 1e-9));
                }
            });
            Comprobar.Test("respeta el ángulo máximo entre tramos", () =>
            {
                var c = new VerletChain(segmentLengths: DartList<double>.Filled(5L, 0.2), radii: DartList<double>.Filled(6L, 0.01), maxBend: 0.3, gravity: 0.0);
                c.LayOut(Vector3.Create(0.0, 2.0, 0.0), Vector3.Create(1.0, 0.0, 0.0));
                // Un tirón brusco de la raíz.
                c.SetRoot(0.0, 3.0, 1.0);
                c.Step((double)1L / 60L, new LocalGround());
                for (long i = 2; i < c.Count; i++)
                {
                    var a = c.Point(i - 1) - c.Point(i - 2);
                    var b = c.Point(i) - c.Point(i - 1);
                    double ang = System.Math.Acos(D.Clamp((double)a.Normalized().Dot(b.Normalized()), -1L, 1L));
                    Comprobar.Expect(ang, Comprobar.LessThanOrEqualTo(0.3 + 1e-6));
                }
            });
        });
        Comprobar.Group("IK de dos huesos (§4.3)", () =>
        {
            Comprobar.Test("alcanza un objetivo alcanzable con error < 1 mm", () =>
            {
                var hip = Vector3.Create(0.0, 1.0, 0.0);
                var target = Vector3.Create(0.3, 0.2, 0.1);
                var knee = LegIkLib.SolveTwoBone(hip, target, 0.6, 0.5, Vector3.Create(0.0, 0.0, 1.0));
                Comprobar.Expect((knee - hip).Length, Comprobar.CloseTo(0.6, 1e-6));
                Comprobar.Expect((target - knee).Length, Comprobar.CloseTo(0.5, 1e-3));
                // Dobla hacia el polo.
                Comprobar.Expect(knee.Z, Comprobar.GreaterThan(0L));
            });
            Comprobar.Test("un objetivo lejano estira la pata sin NaN", () =>
            {
                var knee = LegIkLib.SolveTwoBone(new Vector3(default(Vector3.CtorZero)), Vector3.Create(0.0, -10.0, 0.0), 0.5, 0.5, Vector3.Create(0.0, -1.0, 0.0));
                Comprobar.Expect(double.IsNaN(knee.X) || double.IsNaN(knee.Y) || double.IsNaN(knee.Z), Comprobar.IsFalse);
                Comprobar.Expect(knee.Y, Comprobar.CloseTo(-0.5, 1e-3));
            });
        });
        Comprobar.Group("Pasos planificados (§4.3)", () =>
        {
            Comprobar.Test("el andar cambia con la velocidad", () =>
            {
                Comprobar.Expect(StepPlanner.GaitFor(0.2, 0.5), Gait.Walk);
                Comprobar.Expect(StepPlanner.GaitFor(0.6, 0.5), Gait.Trot);
                Comprobar.Expect(StepPlanner.GaitFor(1.5, 0.5), Gait.Gallop);
            });
            Comprobar.Test(("un zorro al trote nunca tiene más de 2 pies en el aire y los " + "apoyados no se deslizan"), () =>
            {
                var body = new CreatureBody(BodyTestLib._g(14L));
                double speed = body.Genome.LegLength * 1.2;
                // trote
                body.DesiredVelocity.SetValues(0.0, 0.0, speed);
                var planted = new DartMap<long, Vector3>();
                long maxAir = 0;
                for (long i = 0; i < 600; i++)
                {
                    body.Step((double)1L / 60L);
                    maxAir = System.Math.Max(maxAir, StepPlanner.Airborne(body.Feet));
                    for (long l = 0; l < body.Feet.Length; l++)
                    {
                        var f = body.Feet[l];
                        if (f.Swinging)
                        {
                            planted.Remove(l);
                        }
                        else
                        {
                            var was = planted[l];
                            if (was is not null)
                            {
                                Comprobar.Expect(f.Planted.DistanceTo(was), Comprobar.LessThan(1e-9));
                            }
                            planted[l] = f.Planted.Clone();
                        }
                    }
                }
                Comprobar.Expect(maxAir, Comprobar.LessThanOrEqualTo(2L));
                Comprobar.Expect(body.Gait, Gait.Trot);
                // Avanzó y sigue de pie.
                Comprobar.Expect(body.Center.Z, Comprobar.GreaterThan(speed * 10L * 0.8));
                Comprobar.Expect(body.Center.Y, Comprobar.GreaterThan(body.Genome.LegLength * 0.5));
            });
        });
        Comprobar.Group("Cuerpo entero", () =>
        {
            foreach (long number in DartList<long>.Of(new long[] { 12L, 13L, 15L, 16L, 17L, 23L, 24L, 25L, 26L, 27L }))
            {
                Comprobar.Test($"#{number} se simula 10 s sin NaN", () =>
                {
                    var ground = new LocalGround(waterHeight: (number >= 23) ? 3.0 : 0.0);
                    var body = new CreatureBody(BodyTestLib._g(number), position: Vector3.Create(0.0, (number >= 23 && (number != 26)) ? 1.5 : 0.0, 0.0), ground: ground);
                    body.LookTarget = Vector3.Create(2.0, 1.0, 2.0);
                    for (long i = 0; i < 600; i++)
                    {
                        double t = (double)i / 60;
                        body.DesiredVelocity.SetValues(System.Math.Sin(t) * body.Genome.Size, 0.0, System.Math.Cos(t) * body.Genome.Size);
                        body.Step((double)1L / 60L);
                    }
                    foreach (double v in body.Frames)
                    {
                        Comprobar.Expect(double.IsFinite(v), Comprobar.IsTrue);
                    }
                    Comprobar.Expect(body.Frames.Length, body.Joints.Length * 12);
                });
            }
            Comprobar.Test("el nivel B tiene menos articulaciones", () =>
            {
                var a = new CreatureBody(BodyTestLib._g(15L));
                var b = new CreatureBody(BodyTestLib._g(15L), reduced: true);
                Comprobar.Expect(b.Joints.Length, Comprobar.LessThan(a.Joints.Length));
                Comprobar.Expect(a.Joints.Length, Comprobar.LessThanOrEqualTo(64L));
            });
            Comprobar.Test("mismo resultado con cualquier ritmo de cuadros (paso fijo)", () =>
            {
                DartList<double> run(double frameDt)
                {
                    var body = new CreatureBody(BodyTestLib._g(13L));
                    body.DesiredVelocity.SetValues(0.3, 0.0, 0.2);
                    double acc = 0.0;
                    for (double t = 0.0; t < 3L; t += frameDt)
                    {
                        acc += frameDt;
                        while (acc >= ((double)1L / 60L))
                        {
                            body.Step((double)1L / 60L);
                            acc -= (double)1L / 60L;
                        }
                    }
                    return body.Frames.Sublist(0L, 3L);
                }
                var a = run((double)1L / 30L);
                var b = run((double)1L / 144L);
                for (long i = 0; i < 3; i++)
                {
                    Comprobar.Expect(a[i], Comprobar.CloseTo(b[i], 0.05));
                }
            });
        });
    }
}
