// Traducido de test/features/creatures/creature_cadence_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Creatures;

public static partial class CreatureCadenceTestLib
{
    public const double _dt = 0.016666666666666666;

    /// <summary>Lo medido corriendo derecho a [speed] u/s, después de 3 s.</summary>
    public static (double Cycles, double Flight, long MaxUp, double Speed) _run(CreatureGenome g, double speed)
    {
        var b = new CreatureBody(g, position: new Vector3(default(Vector3.CtorZero)), ground: new LocalGround());
        var pl = b.Planner;
        long t0 = 0;
        double x0 = 0.0;
        long air = 0;
        long n = 0;
        long maxUp = 0;
        const long warm = 180;
        const long meas = 360;
        for (long i = 0; i < warm + meas; i++)
        {
            b.DesiredVelocity.SetValues(0.0, 0.0, speed);
            b.LookTarget = b.HeadPosition + Vector3.Create(0.0, 0.0, 5.0);
            b.Step(CreatureCadenceTestLib._dt);
            if (i == warm)
            {
                t0 = pl.Touchdowns;
                x0 = b.Center.Z;
            }
            if (i > warm)
            {
                long up = b.Feet.Where((FootState f) => f.Swinging).Length;
                maxUp = System.Math.Max(maxUp, up);
                if (up == b.Feet.Length)
                {
                    air++;
                }
                n++;
            }
        }
        foreach (double x in b.Frames)
        {
            Comprobar.Expect(double.IsFinite(x), Comprobar.IsTrue, reason: g.Species.Name);
        }
        return (Cycles: ((double)(pl.Touchdowns - t0) / b.Feet.Length) / (meas * CreatureCadenceTestLib._dt), Flight: (double)air / n, MaxUp: maxUp, Speed: (b.Center.Z - x0) / (meas * CreatureCadenceTestLib._dt));
    }

    /// <summary>
    /// Correr no es caminar rápido (`criaturas.md` §4.3.1): la rapidez sale de
    /// la zancada; la cadencia sube a lo más 20–30 % con el doble de rapidez.
    /// </summary>
    public static void MainOf()
    {
        var legged = D.Build(new DartList<SpeciesDef>(), l1_ =>
        {
            foreach (var s in CreatureFamilyLib.CodexSpecies)
            {
                if (s.Implemented && s.LegCount >= 2 && (s.Plan != BodyPlan.Bird) && (!s.Aquatic))
                {
                    l1_.Add(s);
                }
            }
        });
        Comprobar.Test("la regla: al doble de rapidez, la cadencia × 1,2–1,3", () =>
        {
            var p = new StepPlanner(legCount: 4L, legLength: 1.0);
            foreach (double v in DartList<double>.Of(new double[] { 1.0, 1.5, 2.5 }))
            {
                Comprobar.Expect(p.CyclesFor(2L * v) / p.CyclesFor(v), Comprobar.InInclusiveRange(1.2, 1.3));
                Comprobar.Expect(p.StrideFor(2L * v) / p.StrideFor(v), Comprobar.GreaterThan(1.5));
            }
            // Continua en el borde del paso.
            Comprobar.Expect(p.CyclesFor(0.8001), Comprobar.CloseTo(p.CyclesFor(0.8), 1e-3));
        });
        Comprobar.Test("en el cuerpo: medida, cadencia contenida y zancada larga", () =>
        {
            DartList<string> lines = new DartList<string>();
            foreach (var s in legged)
            {
                var g = CreatureGenome.Create(s, 3L);
                var t = MountTuning.ForGenome(g);
                // La rapidez de correr montada (o 3 largos de pata por segundo).
                double run = (t is { } t2_ ? ((double?)t2_.RunSpeed) : default(double?)) ?? (3L * g.LegLength);
                (double Cycles, double Flight, long MaxUp, double Speed) half = CreatureCadenceTestLib._run(g, run / 2L);
                (double Cycles, double Flight, long MaxUp, double Speed) full = CreatureCadenceTestLib._run(g, run);
                double ratio = full.Cycles / half.Cycles;
                lines.Add(($"{s.Name} (pata {D.ToStringAsFixed(g.LegLength, 2L)}): {D.ToStringAsFixed(half.Speed, 1L)}→" + $"{D.ToStringAsFixed(full.Speed, 1L)} u/s, " + $"{D.ToStringAsFixed(half.Cycles, 2L)}→{D.ToStringAsFixed(full.Cycles, 2L)} " + $"ciclos/s (×{D.ToStringAsFixed(ratio, 2L)}), en el aire " + $"{D.Round((full.Flight * 100L))} %"));
                Comprobar.Expect(ratio, Comprobar.LessThan((1.4 * full.Speed) / (2L * half.Speed)), reason: ((string)(object)lines.Last));
                // Nunca más de ~3 ciclos por segundo (6 pasos por pata y segundo era
                // el «pasito, pasito» del dueño).
                Comprobar.Expect(full.Cycles, Comprobar.LessThan(9L), reason: ((string)(object)lines.Last));
            }
            D.Print(lines.Join("\n"));
        });
        Comprobar.Test("al galope, las de cuatro patas tienen fase en el aire", () =>
        {
            foreach (var s in legged.Where((SpeciesDef s2) => s2.LegCount == 4))
            {
                var g = CreatureGenome.Create(s, 3L);
                (double Cycles, double Flight, long MaxUp, double Speed) r = CreatureCadenceTestLib._run(g, 3.2 * g.LegLength);
                Comprobar.Expect(r.Flight, Comprobar.GreaterThan(0.04), reason: s.Name);
            }
        });
    }
}
