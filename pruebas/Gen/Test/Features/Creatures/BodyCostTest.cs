// Traducido de test/features/creatures/body_cost_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Creatures;

public static partial class BodyCostTestLib
{

    /// <summary>
    /// Costo por cuadro de las criaturas (`criaturas.md` §10.3): reparto de
    /// los pasos entre cuadros y un micro-benchmark del cuerpo con la
    /// selección de LOD real.
    /// </summary>
    public static void MainOf()
    {
        Comprobar.Test("las lejanas no dan el paso todas en el mismo cuadro", () =>
        {
            var clocks = D.Build(new DartList<StepClockOfCreatureLod>(), l1_ =>
            {
                for (long i = 0; i < 30; i++)
                {
                    l1_.Add(new StepClockOfCreatureLod(CreatureGenomeLib.MixSeed(i, 77L)));
                }
            });
            DartList<long> perFrame = new DartList<long>();
            for (long f = 0; f < 600; f++)
            {
                long n = 0;
                foreach (var c in clocks)
                {
                    n += c.Advance((double)1L / 60L, 15.0);
                }
                perFrame.Add(n);
            }
            perFrame.Sort();
            long total = perFrame.Fold(0L, (long a, long b) => a + b);
            Comprobar.Expect((double)total / 600, Comprobar.CloseTo((double)(30L * 15L) / 60L, 0.1));
            // Sin desfase serían 30 en un cuadro y 0 en los otros tres.
            Comprobar.Expect(D.L(perFrame.Last), Comprobar.LessThanOrEqualTo(14L));
            Comprobar.Expect(perFrame[D.Floor((600L * 0.95))], Comprobar.LessThanOrEqualTo(12L));
        });
        Comprobar.Test("el reloj no se espiraliza y se queda quieto a 0 Hz", () =>
        {
            var c = new StepClockOfCreatureLod(5L);
            Comprobar.Expect(c.Advance(1.0, 60.0), 4L);
            Comprobar.Expect(c.Acc, Comprobar.LessThan((double)1L / 60L));
            Comprobar.Expect(c.Advance((double)1L / 60L, 0.0), 0L);
            Comprobar.Expect(c.Alpha, 1L);
        });
        Comprobar.Test("30 criaturas variadas: pasos y poses por cuadro (p95)", () =>
        {
            var species = D.Build(new DartList<SpeciesDef>(), l2_ =>
            {
                foreach (var s in CreatureFamilyLib.CodexSpecies)
                {
                    if (s.Implemented && (s.Plan != BodyPlan.Bird))
                    {
                        l2_.Add(s);
                    }
                }
            });
            DartList<CreatureBody> bodies = new DartList<CreatureBody>();
            DartList<LodCandidate> lods = new DartList<LodCandidate>();
            DartList<StepClockOfCreatureLod> clocks = new DartList<StepClockOfCreatureLod>();
            DartList<double[]> shown = new DartList<double[]>();
            for (long i = 0; i < 30; i++)
            {
                var s = species[D.Mod((i * 37), species.Length)];
                var b = new CreatureBody(CreatureGenome.Create(s, i), position: new Vector3(default(Vector3.CtorZero)));
                bodies.Add(b);
                // De 4 a 110 u: casi todas cerca, como en un prado lleno.
                lods.Add(new LodCandidate(distance: 4L + i * 3.6));
                clocks.Add(new StepClockOfCreatureLod(CreatureGenomeLib.MixSeed(i, 3L)));
                shown.Add(new double[b.Frames.Length]);
            }
            CreatureLod.Select(lods);
            void frame(long f)
            {
                for (long i = 0; i < bodies.Length; i++)
                {
                    var b = bodies[i];
                    b.DesiredVelocity.SetValues(0.0, 0.0, D.IsEven(((D.DivInt(f, 90)) + i)) ? 0.0 : 0.8);
                    double hz = lods[i].Hz;
                    long n = clocks[i].Advance((double)1L / 60L, hz);
                    for (long k = 0; k < n; k++)
                    {
                        b.Step(1L / hz);
                    }
                    // Como la presentación: > 30 Hz cada cuadro; si no, al dar paso.
                    if (hz > 30L || n > 0)
                    {
                        b.InterpolatedFrames((hz > 30L) ? clocks[i].Alpha : 1.0, shown[i]);
                    }
                }
            }
            for (long f = 0; f < 240; f++)
            {
                frame(f);
                // calentar el JIT
            }
            DartList<long> times = new DartList<long>();
            var sw = new DartStopwatch();
            for (long f = 0; f < 600; f++)
            {
                sw.Reset();
                sw.Start();
                frame(f);
                sw.Stop();
                times.Add(sw.ElapsedMicroseconds);
            }
            times.Sort();
            double p50 = (double)times[300] / 1000;
            double p95 = (double)times[570] / 1000;
            double steps = CreatureLod.StepsPerFrame(lods);
            D.Print(($"criaturas: {D.ToStringAsFixed(steps, 1L)} pasos/cuadro, " + $"p50 {D.ToStringAsFixed(p50, 3L)} ms, p95 {D.ToStringAsFixed(p95, 3L)} ms " + "(JIT de prueba; en release es menos)"));
            Comprobar.Expect(steps, Comprobar.LessThanOrEqualTo(17.5));
            // Holgado: la prueba corre en JIT y con otras cosas en la PC.
            Comprobar.Expect(p95, Comprobar.LessThan(3.0));
        });
    }
}
