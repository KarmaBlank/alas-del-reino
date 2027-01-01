// Traducido de test/features/creatures/codex_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Creatures;

public static partial class CodexTestLib
{

    /// <summary>`criaturas.md` §16: el resto del Códice.</summary>
    public static void MainOf()
    {
        var made = D.Build(new DartList<SpeciesDef>(), l1_ =>
        {
            foreach (var s in CreatureFamilyLib.CodexSpecies)
            {
                if (s.Implemented && (s.Plan != BodyPlan.Bird))
                {
                    l1_.Add(s);
                }
            }
        });
        Comprobar.Test("13 familias: 11 especies cada una (#001–#143), todas con tierra", () =>
        {
            foreach (var f in CreatureFamilyId.Values)
            {
                var list = CreatureFamilyLib.CodexSpecies.Where((SpeciesDef s) => s.Family == f).ToList();
                Comprobar.Expect(list.Length, 11L, reason: f.EnumName);
                Comprobar.Expect(CreatureRegions.Homes[f], Comprobar.IsNotEmpty, reason: f.EnumName);
                Comprobar.Expect(list.Every((SpeciesDef s) => s.Habitats.IsNotEmpty), Comprobar.IsTrue);
                // Cada familia nueva tiene al menos una montura.
                if (f.Index >= CreatureFamilyId.Frost.Index)
                {
                    Comprobar.Expect(list.Any((SpeciesDef s) => s.Rideable), Comprobar.IsTrue, reason: f.EnumName);
                }
            }
        });
        Comprobar.Test("las crías crecen hacia una especie de su familia", () =>
        {
            foreach (var s in CreatureFamilyLib.CodexSpecies)
            {
                long? a = s.Adult;
                if (a is null)
                {
                    continue;
                }
                var adult = CreatureFamilyLib.SpeciesByNumber(a.Value);
                Comprobar.Expect(adult.Family, s.Family, reason: s.Name);
                Comprobar.Expect(adult.MaxSize, Comprobar.GreaterThan(s.MaxSize), reason: s.Name);
            }
        });
        Comprobar.Test("cada especie arma su cuerpo y su malla, dentro del presupuesto", () =>
        {
            long biggest = 0;
            foreach (var s in made)
            {
                var g = CreatureGenome.Create(s, 11L);
                var near = new CreatureMesh(g);
                var far = new CreatureMesh(g, reduced: true);
                long tris = near.Main.TriangleCount + near.Glow.TriangleCount;
                long farTris = far.Main.TriangleCount + far.Glow.TriangleCount;
                biggest = System.Math.Max(biggest, tris);
                Comprobar.Expect(tris, Comprobar.LessThanOrEqualTo(CreatureMesh.Budget(s.Number)), reason: s.Name);
                Comprobar.Expect(farTris, Comprobar.LessThan(tris), reason: s.Name);
                Comprobar.Expect(near.Body.Joints.Length, Comprobar.LessThanOrEqualTo(64L), reason: s.Name);
            }
            D.Print($"{made.Length} especies; la malla más grande: {biggest} triángulos");
        });
        Comprobar.Test("cada especie camina y corre sin romperse (nada de NaN ni saltos)", () =>
        {
            foreach (var s in made)
            {
                var b = new CreatureBody(CreatureGenome.Create(s, 5L), position: new Vector3(default(Vector3.CtorZero)));
                double v = (s.LegCount > 0) ? 2.2 : 1.0;
                for (long i = 0; i < 150; i++)
                {
                    b.DesiredVelocity.SetValues(0.0, 0.0, ((i < 90) ? (double)(1L) : (double)(v)) * s.MaxSize);
                    b.Step((double)1L / 60L);
                }
                for (long k = 0; k < b.Frames.Length; k++)
                {
                    Comprobar.Expect(double.IsFinite(b.Frames[k]), Comprobar.IsTrue, reason: s.Name);
                }
                var c = b.Center;
                for (long j = 0; j < b.Joints.Length; j++)
                {
                    var p = Vector3.Create(b.Frames[j * 12], b.Frames[j * 12 + 1], b.Frames[j * 12 + 2]);
                    Comprobar.Expect(p.DistanceTo(c), Comprobar.LessThan(s.MaxSize * 6L + 1L), reason: $"{s.Name}: articulación {j}");
                }
            }
        });
        Comprobar.Test("alas de plumas: plegadas quietas, abiertas al galope", () =>
        {
            var s = CreatureFamilyLib.SpeciesByNumber(68L);
            // Caballo alado
            Comprobar.Expect(s.Wings, Comprobar.IsTrue);
            var b = new CreatureBody(CreatureGenome.Create(s, 3L), position: new Vector3(default(Vector3.CtorZero)));
            long wing = b.Joints.IndexWhere((JointDef j) => (j.Kind == JointKind.Wing) && (j.Side == 1));
            Comprobar.Expect(wing, Comprobar.GreaterThan(0L));
            double outward()
            {
                var z = Vector3.Create(b.Frames[wing * 12 + 9], b.Frames[wing * 12 + 10], b.Frames[wing * 12 + 11]);
                var right = Vector3.Create(0.0, 1.0, 0.0).Cross(b.Forward);
                right.Normalize();
                return z.Dot(right);
            }
            for (long i = 0; i < 60; i++)
            {
                b.Step((double)1L / 60L);
            }
            double rest = outward();
            for (long i = 0; i < 180; i++)
            {
                b.DesiredVelocity.SetValues(0.0, 0.0, 4L * s.MaxSize);
                b.Step((double)1L / 60L);
            }
            Comprobar.Expect(outward(), Comprobar.GreaterThan(rest + 0.3));
        });
        Comprobar.Test("a saltos: al trotar van juntas las traseras", () =>
        {
            var p = new StepPlanner(legCount: 4L, legLength: 1.0, bounds: true);
            p.Gait = Gait.Trot;
            Comprobar.Expect(p.Blockers(2L), DartList<long>.Of(new long[] { 0L, 1L }));
            var q = new StepPlanner(legCount: 4L, legLength: 1.0);
            q.Gait = Gait.Trot;
            Comprobar.Expect(q.Blockers(2L), DartList<long>.Of(new long[] { 0L, 3L }));
        });
        Comprobar.Test("la variante rara sin paleta propia sale clara y dorada", () =>
        {
            var s = CreatureFamilyLib.SpeciesByNumber(35L);
            Comprobar.Expect(s.RarePalette, Comprobar.IsNull);
            for (long seed = 0; seed < 4000; seed++)
            {
                var g = CreatureGenome.Create(s, seed);
                if (!g.Rare)
                {
                    continue;
                }
                Comprobar.Expect(g.Palette.Base, Comprobar.IsNot(s.Palette.Base));
                Comprobar.Expect(g.Palette.Glow, Comprobar.IsNotNull);
                return;
            }
            Comprobar.Fail("ninguna rara en 4000 semillas");
        });
    }
}
