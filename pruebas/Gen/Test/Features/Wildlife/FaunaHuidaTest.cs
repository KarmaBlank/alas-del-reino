// Traducido de test/features/wildlife/fauna_huida_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Wildlife;

public static partial class FaunaHuidaTestLib
{
    /// <summary>
    /// Huir a su medida, sin partes sueltas ni desaparecer
    /// (`criaturas.md` §5.2.5, `fauna_por_planeta.md` §8.3).
    /// </summary>
    public static readonly DartList<AnimalDef> _all = D.Build(new DartList<AnimalDef>(), l1_ =>
    {
        l1_.AddAll(Animals.All);
        l1_.Add(Animals.Hen);
        l1_.Add(Animals.Sheep);
        l1_.Add(Animals.Goat);
        l1_.Add(Animals.Pig);
    });

    /// <summary>
    /// Corre 5 s y devuelve lo más que se estiró un hueso de pata y un tramo
    /// del lomo (fracción de su largo).
    /// </summary>
    public static (double, double) _run(AnimalDef def, double amp, double fps)
    {
        double hill(double z2)
        {
            return amp * System.Math.Sin(z2 * 0.5);
        }
        Vector3 at(Vector3 p2)
        {
            return Vector3.Create(p2.X, hill(p2.Z), p2.Z);
        }
        var b = new CreatureBody(CreatureGenome.Create(FaunaSpecies.Of(def.Kind), FaunaSpecies.MeshSeed), position: new Vector3(default(Vector3.CtorZero)));
        b.FootQuery = at;
        b.GroundSource = (Vector3 p2, double r) => LocalGround.Fit(p2, at, up: Vector3.Create(0.0, 1.0, 0.0), reach: r);
        var (su, sl, _) = CreatureBody.LegShares(b.ThreeBone);
        double leg = b.Genome.LegLength;
        var a = new FaunaInput(1L, def.Kind);
        var clock = new StepClockOfCreatureLod(1L);
        double z = 0.0;
        double bone = 0.0;
        double back = 0.0;
        Vector3 p(long j)
        {
            return Vector3.Create(b.Frames[j * 12], b.Frames[j * 12 + 1], b.Frames[j * 12 + 2]);
        }
        for (long i = 0; i < 5L * fps; i++)
        {
            a.Speed = System.Math.Min(def.FleeSpeed, a.Speed + ((def.FleeSpeed * 6L) / fps));
            z += a.Speed / fps;
            a.Position.SetValues(0.0, hill(z), z);
            a.Heading.SetValues(0.0, 0.0, 1.0);
            FaunaBridge.Drive(a, b);
            long n = clock.Advance(1L / fps, 60.0);
            for (long s = 0; s < n; s++)
            {
                b.Step((double)1L / 60L);
            }
            if (i < fps)
            {
                continue;
            }
            for (long j = 0; j < b.Joints.Length; j++)
            {
                if (b.Joints[j].Kind != JointKind.Thigh)
                {
                    continue;
                }
                bone = System.Math.Max(bone, (p(j).DistanceTo(p(j + 1)) / (leg * su)) - 1L);
                if (b.ThreeBone)
                {
                    bone = System.Math.Max(bone, (p(j + 1).DistanceTo(p(j + 2)) / (leg * sl)) - 1L);
                }
            }
            for (long k = 1; k < b.Spine.Count; k++)
            {
                double d = b.Spine.Point(k).DistanceTo(b.Spine.Point(k - 1));
                back = System.Math.Max(back, (d / b.Spine.Lengths[k - 1]) - 1L);
            }
        }
        return (bone, back);
    }

    public static void MainOf()
    {
        Comprobar.Test("huyendo, ninguna pata se despega ni se parte el lomo", () =>
        {
            foreach (var def in FaunaHuidaTestLib._all)
            {
                if (FaunaSpecies.Of(def.Kind) is null)
                {
                    continue;
                }
                foreach (double amp in DartList<double>.Of(new double[] { 0.0, 0.8, 1.5 }))
                {
                    foreach (double fps in DartList<double>.Of(new double[] { 60.0, 25.0 }))
                    {
                        var (bone, back) = FaunaHuidaTestLib._run(def, amp, fps);
                        var why = $"{def.Name} loma {D.S(amp)} a {D.S(fps)}";
                        Comprobar.Expect(bone, Comprobar.LessThan(0.05), reason: $"pata: {why}");
                        Comprobar.Expect(back, Comprobar.LessThan(0.45), reason: $"lomo: {why}");
                    }
                }
            }
        });
        Comprobar.Test("un paso corto se suaviza entero; uno largo, casi nada", () =>
        {
            var p = new StepPlanner(legCount: 4L, legLength: 0.2);
            Comprobar.Expect(p.SoftFor(0.1), 1L);
            // El atraso queda en [swingLag] patas sin importar la zancada.
            foreach (double far in DartList<double>.Of(new double[] { 0.5, 1.5, 4.0 }))
            {
                Comprobar.Expect(p.SoftFor(far) * 0.0962 * far, Comprobar.CloseTo(StepPlanner.SwingLag * 0.2, 1e-9));
            }
        });
        Comprobar.Test("corriendo se alcanza a todos (4,2 u/s) y nadie huye al paso", () =>
        {
            foreach (var d in FaunaHuidaTestLib._all)
            {
                Comprobar.Expect(d.FleeSpeed, Comprobar.LessThan(4.2), reason: d.Name);
                Comprobar.Expect(d.FleeSpeed, Comprobar.GreaterThan(d.WalkSpeed * 1.8), reason: d.Name);
            }
        });
        Comprobar.Test("no desaparece junto al jugador aunque su casa quede lejos", () =>
        {
            foreach (bool homeNear in DartList<bool>.Of(new bool[] { true, false }))
            {
                Comprobar.Expect(WildSpawner.Leaves(2.0, 36.0, homeNear: homeNear), Comprobar.IsFalse);
                Comprobar.Expect(WildSpawner.Leaves(36.0, 36.0, homeNear: homeNear), Comprobar.IsFalse);
                Comprobar.Expect(WildSpawner.Leaves(60.0, 36.0, homeNear: homeNear), Comprobar.IsTrue);
            }
            Comprobar.Expect(WildSpawner.Leaves(43.0, 36.0, homeNear: false), Comprobar.IsTrue);
        });
        Comprobar.Test("dibujo simple: al saltar, las patas suben con el cuerpo", () =>
        {
            foreach (var d in DartList<AnimalDef>.Of(new AnimalDef[] { Animals.Rabbit, Animals.Fox }))
            {
                var parts = AnimalRig.Parts[d.Kind];
                var @out = D.Build(new DartList<PartPose>(), l2_ =>
                {
                    foreach (var _ in parts)
                    {
                        l2_.Add(new PartPose());
                    }
                });
                double gapAt(double gait)
                {
                    AnimalRig.Pose(d, len: 1.0, speed: d.FleeSpeed, gait: gait, headDown: 0.0, alertness: 0.0, t: 0.0, @out: @out);
                    var body = @out[0];
                    double worst = -1.0;
                    for (long i = 0; i < parts.Length; i++)
                    {
                        if (parts[i].Role != PartRole.Leg)
                        {
                            continue;
                        }
                        double top = @out[i].Y + @out[i].Sy * System.Math.Cos(@out[i].Pitch);
                        worst = System.Math.Max(worst, (body.Y - body.Sy) - top);
                    }
                    return worst;
                }
                for (double g = 0.0; g < 2L; g += 0.05)
                {
                    Comprobar.Expect(gapAt(g), Comprobar.LessThan(0.02), reason: $"{d.Name} paso {D.S(g)}");
                }
            }
        });
        Comprobar.Test("el ritmo de patas no se dispara", () =>
        {
            foreach (var d in FaunaHuidaTestLib._all)
            {
                var a = new AnimalAgent(id: 1L, def: d, home: Vector3.Create(0.0, 100.0, 0.0), size: 1.0, seed: 1L);
                Comprobar.Expect(d.FleeSpeed / a.StrideAt(d.FleeSpeed), Comprobar.LessThan(6.5), reason: d.Name);
                // La zancada sale de la rapidez, no es fija (§8.6).
                Comprobar.Expect(a.StrideAt(d.FleeSpeed), Comprobar.GreaterThan(a.StrideAt(d.WalkSpeed)), reason: d.Name);
            }
        });
    }
}
