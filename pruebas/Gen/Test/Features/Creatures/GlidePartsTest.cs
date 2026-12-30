// Traducido de test/features/creatures/glide_parts_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Creatures;

public static partial class GlidePartsTestLib
{

    /// <summary>
    /// [p] (en el mundo de [rest]) llevado por la articulación [j] de [rest]
    /// a [now]: como lo dibuja la malla con piel (un hueso por vértice).
    /// </summary>
    public static Vector3 _skin(double[] rest, double[] now, long j, Vector3 p)
    {
        long o = j * 12;
        Vector3 axis(double[] f, long k)
        {
            return Vector3.Create(f[o + k], f[o + k + 1], f[o + k + 2]);
        }
        var d = p - axis(rest, 0L);
        var x = axis(rest, 3L);
        var y = axis(rest, 6L);
        var z = axis(rest, 9L);
        double lx = d.Dot(x) / x.Length2;
        double ly = d.Dot(y) / y.Length2;
        double lz = d.Dot(z) / z.Length2;
        return axis(now, 0L) + (axis(now, 3L) * lx) + (axis(now, 6L) * ly) + (axis(now, 9L) * lz);
    }

    /// <summary>
    /// `criaturas.md` §20.4 y §4.3.3: las partes de planeo (membrana, vela)
    /// se abren planeando y siguen al cuerpo; ninguna montura del aire suelta
    /// las patas a su rapidez de verdad (hasta el tope con impulso).
    /// </summary>
    public static void MainOf()
    {
        DartList<SpeciesDef> air = new DartList<SpeciesDef>();
        foreach (long seed in DartList<long>.Unmodifiable(new long[] { 7L, 42L, 1234L }))
        {
            var c = PlanetCodex.Generate(seed);
            air.AddAll(D.Build(new DartList<SpeciesDef>(), l1_ =>
            {
                l1_.AddAll(c.Species);
                l1_.AddAll(c.Legends.Map((System.Func<Legend, SpeciesDef>)((Legend l) => l.Species)));
            }).Where((SpeciesDef s) => MountTuning.Flies(s) || MountTuning.Glides(s)));
        }
        Comprobar.Test("hay de cada parte", () =>
        {
            foreach (var part in GlidePart.Values.Skip(1L))
            {
                Comprobar.Expect(air.Where((SpeciesDef s) => s.GlidePart == part), Comprobar.IsNotEmpty, reason: part.EnumName);
            }
        });
        foreach (var s in air)
        {
            var g = CreatureGenome.Create(s, 1L);
            var t = MountTuning.ForGenome(g);
            // La más rápida que va en el aire: el tope con impulso volando, la
            // picada planeando.
            double top = MountTuning.Flies(s) ? t.MaxSpeed : System.Math.Max(t.GlideDiveSpeed, t.GlideSpeed);
            Comprobar.Test(($"{s.Name} ({s.GlidePart.EnumName}): a {D.ToStringAsFixed(top, 1L)} u/s " + "las patas y la membrana no se despegan"), () =>
            {
                var b = new CreatureBody(g, position: new Vector3(default(Vector3.CtorZero)), ground: new LocalGround());
                double[] rest = DartTyped.Float64ListFromList(b.Frames);
                var planted = D.Build(new DartList<Vector3>(), l2_ =>
                {
                    foreach (var f in b.Feet)
                    {
                        l2_.Add(f.Planted.Clone());
                    }
                });
                for (long i = 0; i < 30; i++)
                {
                    b.Step((double)1L / 60L);
                }
                double restReach = 0.0;
                foreach (var f in b.Feet)
                {
                    restReach = System.Math.Max(restReach, f.Position.DistanceTo(b.Center));
                }
                // La membrana: de la mitad de la caña a la vértebra del medio, como
                // la dibuja `CreatureMesh._membrane`.
                DartList<(long, Vector3, long, Vector3, double)> membrane = new DartList<(long, Vector3, long, Vector3, double)>();
                if ((s.GlidePart == GlidePart.Membrane) && (b.Feet.Length == 4))
                {
                    var a = b.LegAnchors;
                    long mid = D.Round(((double)(D.Ceil(D.R(a.First)) + D.Floor(D.R(a.Last))) / 2));
                    foreach (long l in DartList<long>.Unmodifiable(new long[] { 0L, 1L, 2L, 3L }))
                    {
                        long thigh = b.Joints.IndexWhere((JointDef j) => (j.Kind == JointKind.Thigh) && (j.Chain == l));
                        long o = (thigh + 1) * 12;
                        var knee = Vector3.Create(rest[o], rest[o + 1], rest[o + 2]);
                        var leg = knee + ((planted[l] - knee) * ((l < 2) ? 0.55 : 0.45));
                        long mo = mid * 12;
                        var flank = Vector3.Create(rest[mo], rest[mo + 1], rest[mo + 2]);
                        membrane.Add((thigh + 1, leg, mid, flank, leg.DistanceTo(flank)));
                    }
                }
                b.Teleport(b.Center + Vector3.Create(0.0, 60.0, 0.0));
                b.Airborne = true;
                b.Gliding = MountTuning.Glides(s);
                double far = 0.0;
                double jump = 0.0;
                double stretch = 0.0;
                DartList<Vector3> prev = new DartList<Vector3>();
                for (long i = 0; i < 360; i++)
                {
                    double time = (double)i / 60;
                    b.DesiredVelocity.SetValues(System.Math.Min(top, 4L + 6L * time), -1.2, 0.0);
                    b.Step((double)1L / 60L);
                    if (time < 1L)
                    {
                        continue;
                    }
                    var rel = D.Build(new DartList<Vector3>(), l3_ =>
                    {
                        foreach (var f in b.Feet)
                        {
                            l3_.Add(f.Position - b.Center);
                        }
                    });
                    for (long l = 0; l < rel.Length; l++)
                    {
                        far = System.Math.Max(far, rel[l].Length);
                        if (prev.IsNotEmpty)
                        {
                            jump = System.Math.Max(jump, rel[l].DistanceTo(prev[l]));
                        }
                    }
                    prev.Clear();
                    prev.AddAll(rel);
                    foreach (var it4_ in membrane)
                    {
                        long jl = it4_.Item1;
                        var leg = it4_.Item2;
                        long jf = it4_.Item3;
                        var flank = it4_.Item4;
                        double d0 = it4_.Item5;
                        double d = GlidePartsTestLib._skin(rest, b.Frames, jl, leg).DistanceTo(GlidePartsTestLib._skin(rest, b.Frames, jf, flank));
                        stretch = System.Math.Max(stretch, d / d0);
                    }
                }
                Comprobar.Expect(far, Comprobar.LessThan(restReach * 1.5), reason: s.Name);
                Comprobar.Expect(jump, Comprobar.LessThan(g.LegLength * 0.06), reason: s.Name);
                if (membrane.IsNotEmpty)
                {
                    // Abierta se estira, pero no se despega (antes de tensarse más del
                    // doble se rompería la piel).
                    Comprobar.Expect(stretch, Comprobar.LessThan(2.0), reason: $"{s.Name}: membrana {D.ToStringAsFixed(stretch, 2L)}×");
                }
            });
            if (s.GlidePart == GlidePart.Membrane)
            {
                Comprobar.Test($"{s.Name}: planeando abre las patas hacia el costado", () =>
                {
                    var b = new CreatureBody(g, position: new Vector3(default(Vector3.CtorZero)), ground: new LocalGround());
                    for (long i = 0; i < 30; i++)
                    {
                        b.Step((double)1L / 60L);
                    }
                    double spread()
                    {
                        var up = Vector3.Create(0.0, 1.0, 0.0);
                        var fwd = (b.Spine.Point(0L) - b.Spine.Point(b.Spine.Count - 1));
                        fwd.Normalize();
                        var right = up.Cross(fwd);
                        right.Normalize();
                        double w = 0.0;
                        foreach (var f in b.Feet)
                        {
                            w = System.Math.Max(w, System.Math.Abs((f.Position - b.Center).Dot(right)));
                        }
                        return w;
                    }
                    double standing = spread();
                    b.Teleport(b.Center + Vector3.Create(0.0, 60.0, 0.0));
                    b.Airborne = true;
                    b.Gliding = true;
                    for (long i = 0; i < 180; i++)
                    {
                        b.DesiredVelocity.SetValues(8.0, -1.2, 0.0);
                        b.Step((double)1L / 60L);
                    }
                    Comprobar.Expect(spread(), Comprobar.GreaterThan(standing + 0.4 * g.LegLength), reason: s.Name);
                });
            }
            if (s.GlidePart == GlidePart.RibSail)
            {
                Comprobar.Test($"{s.Name}: la vela se abre planeando y se pliega al flanco", () =>
                {
                    var b = new CreatureBody(g, position: new Vector3(default(Vector3.CtorZero)), ground: new LocalGround());
                    long sail = b.Joints.IndexWhere((JointDef j) => (j.Kind == JointKind.Sail) && (j.Side == 1));
                    Comprobar.Expect(sail, Comprobar.GreaterThan(0L));
                    Vector3 ribs()
                    {
                        long o = sail * 12;
                        return Vector3.Create(b.Frames[o + 9], b.Frames[o + 10], b.Frames[o + 11]);
                    }
                    for (long i = 0; i < 60; i++)
                    {
                        b.Step((double)1L / 60L);
                    }
                    var fwd = (b.Spine.Point(0L) - b.Spine.Point(b.Spine.Count - 1));
                    fwd.Normalize();
                    Comprobar.Expect(b.PartOpen, Comprobar.LessThan(0.05));
                    Comprobar.Expect(ribs().Dot(fwd), Comprobar.LessThan(-0.8), reason: "plegada, atrás");
                    b.Airborne = true;
                    b.Gliding = true;
                    for (long i = 0; i < 120; i++)
                    {
                        b.Step((double)1L / 60L);
                    }
                    Comprobar.Expect(b.PartOpen, Comprobar.GreaterThan(0.95));
                    Comprobar.Expect(System.Math.Abs(ribs().Dot(fwd)), Comprobar.LessThan(0.3), reason: "abierta, afuera");
                });
            }
            Comprobar.Test($"{s.Name}: la malla se arma (cerca y lejos)", () =>
            {
                Comprobar.Expect(new CreatureMesh(g).Main, Comprobar.IsNotNull);
                Comprobar.Expect(new CreatureMesh(g, reduced: true).Main, Comprobar.IsNotNull);
            });
        }
    }
}
