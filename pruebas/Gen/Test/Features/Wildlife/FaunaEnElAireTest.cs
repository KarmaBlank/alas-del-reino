// Traducido de test/features/wildlife/fauna_en_el_aire_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Wildlife;


public partial class Land : AnimalGround
{
    public System.Func<double, double, double> Height;

    public Land(System.Func<double, double, double> height)
    {
        this.Height = height;
    }

    public double FloorRadius(Vector3 d)
    {
        return FaunaEnElAireTestLib._r + Height(d.X * FaunaEnElAireTestLib._r, d.Z * FaunaEnElAireTestLib._r);
    }

    public bool IsWater(Vector3 d)
    {
        return false;
    }

    public Vector3 At(Vector3 p)
    {
        var d = p.Normalized();
        return d * FloorRadius(d);
    }
}
public static partial class FaunaEnElAireTestLib
{
    /// <summary>
    /// «Están flotando animales y caminan en el aire» (dueño, 2026-12-29;
    /// `fauna_por_planeta.md` §8.5).
    /// </summary>
    public const double _r = 12500.0;

    public static AnimalAgent _agent(AnimalDef def, Land g, long seed = 1)
    {
        return new AnimalAgent(id: seed, def: def, home: g.At(Vector3.Create(0.0003 * seed, 1.0, 0.0002 * seed)), size: 1.0, seed: seed);
    }

    public static CreatureBody _body(AnimalAgent a, Land g)
    {
        LocalGround patch(Vector3 p, double reach)
        {
            return LocalGround.Fit(p, g.At, up: p.Normalized(), reach: reach);
        }
        var o1_ = new CreatureBody(CreatureGenome.Create(FaunaSpecies.Of(a.Def.Kind), FaunaSpecies.MeshSeed), position: a.Position, heading: a.Heading, ground: patch(a.Position, 0.6));
        o1_.FootQuery = g.At;
        o1_.GroundSource = patch;
        return o1_;
    }

    public static double _above(CreatureBody b, Land g)
    {
        return b.Center.Length - g.FloorRadius(b.Center.Normalized());
    }

    public static void MainOf()
    {
        Comprobar.Test("las aves y el conejo huyendo por lomas empinadas van por el suelo", () =>
        {
            foreach (var def in DartList<AnimalDef>.Of(new AnimalDef[] { Animals.Hen, Animals.Pheasant, Animals.Rabbit }))
            {
                foreach (long hz in DartList<long>.Of(new long[] { 60L, 30L, 15L }))
                {
                    double worst = 0.0;
                    double deep = 0.0;
                    for (long seed = 1; seed <= 4; seed++)
                    {
                        var g = new Land((double x, double z) => 5L * System.Math.Sin(x * 0.3) * System.Math.Cos(z * 0.3));
                        var a = FaunaEnElAireTestLib._agent(def, g, seed: seed);
                        var b = FaunaEnElAireTestLib._body(a, g);
                        var input = new FaunaInput(1L, def.Kind);
                        var me = new Vector3(default(Vector3.CtorZero));
                        for (long i = 0; i < 40L * 60L; i++)
                        {
                            // Perseguido 5 s, tranquilo 5 s.
                            if (D.IsEven((D.DivInt(i, 300))))
                            {
                                me.SetFrom(a.Position);
                                me.AddScaled(a.Heading, -1.2);
                            }
                            else
                            {
                                me.SetValues(0.0, -FaunaEnElAireTestLib._r, 0.0);
                            }
                            if (D.IsEven(i))
                            {
                                a.Step((double)1L / 30L, me, 5.0, g);
                            }
                            FaunaBridge.Drive(FaunaBridge.FromAgent(a, input), b);
                            if ((D.Mod(i, (D.DivInt(60, hz)))) == 0)
                            {
                                b.Step((double)1 / hz);
                            }
                            worst = System.Math.Max(worst, FaunaEnElAireTestLib._above(b, g));
                            deep = System.Math.Min(deep, FaunaEnElAireTestLib._above(b, g));
                        }
                    }
                    // Antes: 1,3–1,7 u arriba y 2,7 u bajo tierra.
                    Comprobar.Expect(worst, Comprobar.LessThan(0.45), reason: $"{def.Name} a {hz} Hz");
                    Comprobar.Expect(deep, Comprobar.GreaterThan(-0.05), reason: $"{def.Name} a {hz} Hz");
                }
            }
        });
        Comprobar.Test("en una pared de cordillera el cuerpo va pegado al suelo", () =>
        {
            var report = new System.Text.StringBuilder(); double worstAll = 0;
            foreach (double deg in new[] { 30.0, 45, 55, 62, 68, 74 })
            {
                double tan = System.Math.Tan(deg * System.Math.PI / 180), worst = 0, sum = 0; int n = 0;
                foreach (var def in new[] { Animals.Hen, Animals.Rabbit, Animals.Deer, Animals.Sheep })
                for (long seed = 1; seed <= 3; seed++)
                {
                    var g = new Land((x, z) => x * tan + 0.3 * System.Math.Sin(z * 0.7));
                    var a = _agent(def, g, seed); var b = _body(a, g); var input = new FaunaInput(1L, def.Kind); var me = new Vector3(default(Vector3.CtorZero));
                    for (long i = 0; i < 30 * 60; i++)
                    {
                        if (i / 300 % 2 == 0) { me.SetFrom(a.Position); me.AddScaled(a.Heading, -1.2); } else me.SetValues(0, -_r, 0);
                        if (i % 2 == 0) a.Step(1 / 30.0, me, 5, g);
                        FaunaBridge.Drive(FaunaBridge.FromAgent(a, input), b); b.Step(1 / 60.0);
                        // Lo lejos que queda de la pared misma, no en vertical.
                        double off = System.Math.Abs(_above(b, g)) * System.Math.Cos(deg * System.Math.PI / 180) - b.RestHeight;
                        worst = System.Math.Max(worst, off); sum += System.Math.Max(0, off); n++;
                    }
                }
                report.Append($"{deg:0}°: peor {worst:0.00}, media {sum / n:0.00}; "); worstAll = System.Math.Max(worstAll, worst);
            }
            if (System.Environment.GetEnvironmentVariable("WL_INFORME") is { } path) System.IO.File.WriteAllText(path + ".pared", report.ToString());
            Comprobar.Expect(worstAll, Comprobar.LessThan(0.45), reason: report.ToString());
        });
        Comprobar.Test("un cuerpo que quedó en el aire baja, también quieto", () =>
        {
            var g = new Land((double x, double z) => 0.0);
            var a = FaunaEnElAireTestLib._agent(Animals.Hen, g);
            var b = FaunaEnElAireTestLib._body(a, g);
            var input = FaunaBridge.FromAgent(a, new FaunaInput(1L, a.Def.Kind));
            // Antes se quedaba ahí para siempre.
            b.Teleport(b.Center + (b.Center.Normalized() * 2.0));
            for (long i = 0; i < 60; i++)
            {
                FaunaBridge.Drive(input, b);
                b.Step((double)1L / 60L);
            }
            Comprobar.Expect(FaunaEnElAireTestLib._above(b, g), Comprobar.LessThan(0.15));
        });
        Comprobar.Test("si le sacan el suelo a uno dormido, cae", () =>
        {
            var g = new Land((double x, double z) => 0.0);
            var a = FaunaEnElAireTestLib._agent(Animals.Hen, g);
            var far = Vector3.Create(0.0, -FaunaEnElAireTestLib._r, 0.0);
            for (long i = 0; i < 30L * 60L; i++)
            {
                a.Step((double)1L / 30L, far, 0.0, g, night: 1.0);
            }
            g.Height = (double x, double z) => -3.0;
            for (long i = 0; i < 30L * 3L; i++)
            {
                a.Step((double)1L / 30L, far, 0.0, g, night: 1.0);
            }
            Comprobar.Expect(a.Position.Length, Comprobar.CloseTo(FaunaEnElAireTestLib._r - 3L, 0.05));
        });
        Comprobar.Test("huyendo no cruza el borde de un pozo ni sube su pared", () =>
        {
            // Pozos de pared vertical cada 14 u.
            double pits(double x, double z)
            {
                double px = ((x / 14L) - D.Round((x / 14L))) * 14L;
                double pz = ((z / 14L) - D.Round((z / 14L))) * 14L;
                return (px * px + pz * pz < 12L) ? -6.0 : 0.0;
            }
            for (long seed = 1; seed <= 6; seed++)
            {
                var g = new Land(pits);
                var a = FaunaEnElAireTestLib._agent(Animals.Deer, g, seed: seed);
                var me = new Vector3(default(Vector3.CtorZero));
                double start = g.FloorRadius(a.Position.Normalized());
                double moved = 0.0;
                var last = a.Position.Clone();
                for (long i = 0; i < 30L * 30L; i++)
                {
                    me.SetFrom(a.Position);
                    me.AddScaled(a.Heading, -1.2);
                    a.Step((double)1L / 30L, me, 5.0, g);
                    moved += a.Position.DistanceTo(last);
                    last.SetFrom(a.Position);
                    Comprobar.Expect(a.Position.Length, Comprobar.CloseTo(start, 0.05));
                }
                Comprobar.Expect(moved, Comprobar.GreaterThan(10L), reason: "no se queda trabado");
            }
        });
    }
}
