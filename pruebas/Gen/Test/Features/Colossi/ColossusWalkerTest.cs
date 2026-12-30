// Traducido de test/features/colossi/colossus_walker_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Colossi;

public static partial class ColossusWalkerTestLib
{
    public const double _r = 12500.0;

    /// <summary>Una ruta por el ecuador con una curva suave, sobre suelo ondulado.</summary>
    public static ColossusRoute _route()
    {
        DartList<Vector3> pts = new DartList<Vector3>();
        for (long i = 0; i <= 40; i++)
        {
            double a = i * 0.004;
            // ~50 u por punto
            double lat = 0.02 * System.Math.Sin(i * 0.15);
            pts.Add(D.Also(Vector3.Create(System.Math.Cos(a) * System.Math.Cos(lat), System.Math.Sin(lat), System.Math.Sin(a) * System.Math.Cos(lat)), o1_ => { o1_.Normalize(); }));
        }
        return new ColossusRoute(pts, ColossusWalkerTestLib._r);
    }

    public static double _ground(Vector3 d)
    {
        return ColossusWalkerTestLib._r + 6L * System.Math.Sin(d.X * 900L) + 4L * System.Math.Cos(d.Z * 700L + d.Y * 300L);
    }

    public static void MainOf()
    {
        Comprobar.Group("Colosal que camina (colosales.md §7)", () =>
        {
            Comprobar.Test("el pie apoyado no se desliza", () =>
            {
                var w = new ColossusWalker(ColossusWalkerTestLib._route(), ColossusWalkerTestLib._ground);
                var planted = DartList<Vector3>.Filled(4L, null);
                long checks = 0;
                for (long i = 0; i < 60L * 30L; i++)
                {
                    w.Update(ColossusWalker.Step);
                    for (long k = 0; k < 4; k++)
                    {
                        if (w.Swinging(k))
                        {
                            planted[k] = null;
                        }
                        else if (planted[k] is null)
                        {
                            planted[k] = w.Foot(k).Clone();
                        }
                        else
                        {
                            Comprobar.Expect(w.Foot(k).DistanceTo(planted[k]), Comprobar.LessThan(0.01), reason: $"pata {k}, paso {i}");
                            checks++;
                        }
                    }
                }
                Comprobar.Expect(checks, Comprobar.GreaterThan(1000L));
            });
            Comprobar.Test("una pisada por pata cada ciclo y nunca dos patas en el aire", () =>
            {
                var w = new ColossusWalker(ColossusWalkerTestLib._route(), ColossusWalkerTestLib._ground);
                // Ya a velocidad de crucero.
                for (long i = 0; i < 30L * 30L; i++)
                {
                    w.Update(ColossusWalker.Step);
                }
                w.Footfalls.Clear();
                double t0 = w.Travel;
                while (w.Travel - t0 < ColossusWalker.Stride * 2L)
                {
                    w.Update(ColossusWalker.Step);
                    long air = 0;
                    for (long k = 0; k < 4; k++)
                    {
                        if (w.Swinging(k))
                        {
                            air++;
                        }
                    }
                    Comprobar.Expect(air, Comprobar.LessThanOrEqualTo(1L));
                }
                Comprobar.Expect(w.Footfalls.Length, Comprobar.InInclusiveRange(7L, 9L));
            });
            Comprobar.Test("avanza a 3 u/s por la ruta y gira despacio", () =>
            {
                var w = new ColossusWalker(ColossusWalkerTestLib._route(), ColossusWalkerTestLib._ground);
                for (long i = 0; i < 15L * 30L; i++)
                {
                    w.Update(ColossusWalker.Step);
                }
                double d0 = w.Distance;
                var h0 = w.Heading.Clone();
                for (long i = 0; i < 10L * 30L; i++)
                {
                    w.Update(ColossusWalker.Step);
                }
                Comprobar.Expect((w.Distance - d0) / 10L, Comprobar.CloseTo(3L, 0.15));
                double turned = System.Math.Acos(D.Clamp((double)h0.Dot(w.Heading), -1.0, 1.0));
                Comprobar.Expect(turned, Comprobar.LessThanOrEqualTo(ColossusWalker.MaxTurn * 10L + 0.01));
                // El cuerpo va sobre el suelo, a la altura de las caderas.
                var up = w.Center.Normalized();
                double h = w.Center.Length - ColossusWalkerTestLib._ground(up);
                Comprobar.Expect(h, Comprobar.CloseTo(ColossusShape.HipHeight, 15L));
            });
            Comprobar.Test("las patas llegan a sus pies (IK) y los marcos son ortonormales", () =>
            {
                var w = new ColossusWalker(ColossusWalkerTestLib._route(), ColossusWalkerTestLib._ground);
                for (long i = 0; i < 40L * 30L; i++)
                {
                    w.Update(ColossusWalker.Step);
                }
                double[] f = w.Frames;
                for (long j = 0; j < ColossusShape.JointCount; j++)
                {
                    var x = Vector3.Create(f[j * 12 + 3], f[j * 12 + 4], f[j * 12 + 5]);
                    var y = Vector3.Create(f[j * 12 + 6], f[j * 12 + 7], f[j * 12 + 8]);
                    var z = Vector3.Create(f[j * 12 + 9], f[j * 12 + 10], f[j * 12 + 11]);
                    Comprobar.Expect(x.Length, Comprobar.CloseTo(1L, 1e-3), reason: $"articulación {j}");
                    Comprobar.Expect(System.Math.Abs(x.Dot(y)), Comprobar.LessThan(1e-3));
                    Comprobar.Expect(System.Math.Abs(y.Dot(z)), Comprobar.LessThan(1e-3));
                    Comprobar.Expect(x.Cross(y).Dot(z), Comprobar.GreaterThan(0.99), reason: "diestro");
                }
                for (long k = 0; k < 4; k++)
                {
                    long sh = ColossusShape.Thigh(k) + 1;
                    var knee = Vector3.Create(f[sh * 12], f[sh * 12 + 1], f[sh * 12 + 2]);
                    var y = Vector3.Create(f[sh * 12 + 6], f[sh * 12 + 7], f[sh * 12 + 8]);
                    var end = knee + (y * ColossusShape.Lower);
                    Comprobar.Expect(end.DistanceTo(w.Foot(k)), Comprobar.LessThan(1L), reason: $"pata {k}");
                }
            });
            Comprobar.Test("reposo: cuerpo en el origen, de pie sobre y = 0", () =>
            {
                double[] rest = ColossusWalker.RestFrames();
                Comprobar.Expect(rest[1], Comprobar.CloseTo(ColossusShape.HipHeight, 0.2));
                Comprobar.Expect(System.Math.Abs(rest[0]) + System.Math.Abs(rest[2]), Comprobar.LessThan(0.2));
                // Ejes del cuerpo: los del mundo.
                Comprobar.Expect(rest[3], Comprobar.CloseTo(1L, 1e-3));
                Comprobar.Expect(rest[7], Comprobar.CloseTo(1L, 1e-3));
                Comprobar.Expect(rest[11], Comprobar.CloseTo(1L, 1e-3));
                for (long k = 0; k < 4; k++)
                {
                    long sh = ColossusShape.Thigh(k) + 1;
                    double footY = rest[sh * 12 + 1] + rest[sh * 12 + 7] * ColossusShape.Lower;
                    Comprobar.Expect(footY, Comprobar.CloseTo(0L, 0.3), reason: $"pata {k}");
                }
            });
            Comprobar.Test("mallas: cerca detallada, lejos liviana, mismas articulaciones", () =>
            {
                var near = new ColossusMesh();
                var far = new ColossusMesh(reduced: true);
                D.Print(($"colosal: {near.Arrays.TriangleCount} triángulos cerca, " + $"{far.Arrays.TriangleCount} lejos"));
                Comprobar.Expect(near.Arrays.TriangleCount, Comprobar.InInclusiveRange(4000L, 20000L));
                Comprobar.Expect(far.Arrays.TriangleCount, Comprobar.LessThan(2000L));
                foreach (var m in DartList<ColossusMesh>.Of(new ColossusMesh[] { near, far }))
                {
                    Comprobar.Expect(m.Arrays.JointOfVertex.Every((long j) => j >= 0 && j < ColossusShape.JointCount), Comprobar.IsTrue);
                    // Ningún vértice bajo el suelo ni más alto que el caparazón.
                    var p = m.Arrays.Positions;
                    for (long i = 1; i < p.Length; i += 3L)
                    {
                        Comprobar.Expect(p[i], Comprobar.GreaterThan(-1L));
                        Comprobar.Expect(p[i], Comprobar.LessThan(ColossusShape.Height + 25L));
                    }
                }
                var data = ColossusMeshData.Build();
                Comprobar.Expect(data.Near.Length, near.Arrays.VertexCount * 26);
            });
        });
    }
}
