// Traducido de test/features/loop/shrine_gates_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Loop;

public static partial class ShrineGatesTestLib
{
    public const double _sea = 12500.0;

    /// <summary>Lomas suaves (hay llanos) más un rizo áspero que hace laderas.</summary>
    public static double _hills(Vector3 d)
    {
        return ShrineGatesTestLib._sea + 25L + 18L * System.Math.Sin(d.X * 40L) * System.Math.Cos(d.Z * 37L) + 6L * System.Math.Sin(d.Y * 300L + d.X * 210L);
    }

    /// <summary>Cerros empinados: los aros de vuelo quedan en laderas.</summary>
    public static double _rough(Vector3 d)
    {
        return ShrineGatesTestLib._sea + 60L + 45L * System.Math.Sin(d.X * 900L) * System.Math.Cos(d.Z * 850L);
    }

    public static void MainOf()
    {
        Comprobar.Test("ShrineFrame coincide con la matriz del motor (no con rotated)", () =>
        {
            var rng = new DartRandom(3L);
            for (long k = 0; k < 50; k++)
            {
                var up = Vector3.Create(rng.NextDouble() - 0.5, rng.NextDouble() - 0.5, rng.NextDouble() - 0.5);
                up.Normalize();
                var pos = up * ShrineGatesTestLib._sea;
                var world = pos + Vector3.Create(rng.NextDouble() * 40L - 20L, rng.NextDouble() * 40L - 20L, rng.NextDouble() * 40L - 20L);
                var q = Quaternion.FromTwoVectors(Vector3.Create(0.0, 1.0, 0.0), up);
                var node = Matrix4.Compose(pos, q, Vector3.All(1.0));
                var local = ShrineFrame.ToLocal(world - pos, up);
                Comprobar.Expect(node.Transformed3(local).DistanceTo(world), Comprobar.LessThan(1e-2));
                Comprobar.Expect(ShrineFrame.ToWorld(local, up).DistanceTo(world - pos), Comprobar.LessThan(1e-3));
                // Y local es arriba.
                Comprobar.Expect(ShrineFrame.ToWorld(Vector3.Create(0.0, 1.0, 0.0), up).DistanceTo(up), Comprobar.LessThan(1e-5));
            }
        });
        Comprobar.Group("ShrineGate: pasar es cruzar el anillo", () =>
        {
            var g = new ShrineGate(Vector3.Create(0.0, 0.0, 0.0), Vector3.Create(1.0, 0.0, 0.0), 4.0);
            Comprobar.Test("por el medio cuenta; por el costado o sin cruzar, no", () =>
            {
                Comprobar.Expect(g.Crossed(Vector3.Create(-1.0, 0.0, 0.0), Vector3.Create(1.0, 1.0, 0.0)), Comprobar.IsTrue);
                Comprobar.Expect(g.Crossed(Vector3.Create(-1.0, 3.5, 0.0), Vector3.Create(0.5, 3.5, 0.0)), Comprobar.IsTrue);
                Comprobar.Expect(g.Crossed(Vector3.Create(-1.0, 7.0, 0.0), Vector3.Create(1.0, 7.0, 0.0)), Comprobar.IsFalse);
                Comprobar.Expect(g.Crossed(Vector3.Create(-3.0, 0.0, 0.0), Vector3.Create(-1.0, 0.0, 0.0)), Comprobar.IsFalse);
                Comprobar.Expect(g.Crossed(Vector3.Create(0.0, -2.0, 1.0), Vector3.Create(0.0, 2.0, 1.0)), Comprobar.IsFalse);
                // A 300 u/s (un tramo de 10 u por cuadro) también.
                Comprobar.Expect(g.Crossed(Vector3.Create(-5.0, 1.0, 1.0), Vector3.Create(5.0, 1.0, 1.0)), Comprobar.IsTrue);
                // Para un lado y para el otro.
                Comprobar.Expect(g.Crossed(Vector3.Create(1.0, 0.0, 0.0), Vector3.Create(-1.0, 0.0, 0.0)), Comprobar.IsTrue);
            });
        });
        Comprobar.Group("Santuarios: llegar y ya (santuarios_y_mazmorras.md §2.1)", () =>
        {
            var home = Vector3.Create(0.2, 1.0, 0.1);
            home.Normalize();
            ShrineField make(System.Func<Vector3, double> g)
            {
                return new ShrineField(seed: 7L, seaRadius: ShrineGatesTestLib._sea, surfaceRadius: g);
            }
            var hills = make(ShrineGatesTestLib._hills);
            var rough = make(ShrineGatesTestLib._rough);
            var all = D.Build(new DartList<Shrine>(), l1_ =>
            {
                l1_.AddAll(hills.Near(home * ShrineGatesTestLib._sea, 9000.0));
                l1_.AddAll(rough.Near(home * ShrineGatesTestLib._sea, 9000.0));
            });
            Comprobar.Test("hay de sobra, sobre el suelo y de varias clases", () =>
            {
                Comprobar.Expect(all.Length, Comprobar.GreaterThan(20L));
                Comprobar.Expect(D.Build(new DartSet<ShrineKind>(), l2_ =>
                {
                    foreach (var s in all)
                    {
                        l2_.Add(s.Kind);
                    }
                }).Length, Comprobar.GreaterThan(1L));
                foreach (var s in hills.Near(home * ShrineGatesTestLib._sea, 9000.0))
                {
                    Comprobar.Expect(s.Position.Length, Comprobar.CloseTo(ShrineGatesTestLib._hills(s.Position.Normalized()), 1L));
                }
            });
            Comprobar.Test("las cimas son lo más alto de alrededor", () =>
            {
                var tops = all.Where((Shrine s) => s.Kind == ShrineKind.Cima);
                Comprobar.Expect(tops, Comprobar.IsNotEmpty);
                foreach (var s in tops)
                {
                    System.Func<Vector3, double> g = hills.Near(s.Position, 1.0).IsNotEmpty ? (System.Func<Vector3, double>)(ShrineGatesTestLib._hills) : (System.Func<Vector3, double>)(ShrineGatesTestLib._rough);
                    var up = s.Position.Normalized();
                    var a = up.Cross(Vector3.Create(0.3, 1.0, 0.2)).Normalized();
                    var b = up.Cross(a);
                    long lower = 0;
                    for (long k = 0; k < 16; k++)
                    {
                        double t = ((double)k / 16) * 2L * System.Math.PI;
                        var d = (s.Position + (((a * System.Math.Cos(t)) + (b * System.Math.Sin(t))) * 140.0)).Normalized();
                        if (g(d) < s.Position.Length)
                        {
                            lower++;
                        }
                    }
                    Comprobar.Expect(lower, Comprobar.GreaterThanOrEqualTo(12L), reason: $"{s.Id}");
                }
            });
            Comprobar.Test("llegar despierta: a pie, volando rápido y no de lejos", () =>
            {
                var s = all.FirstWhere((Shrine s2) => s2.Kind != ShrineKind.Agua);
                var up = s.Position.Normalized();
                var a = up.Cross(Vector3.Create(1.0, 0.0, 0.0)).Normalized();
                Vector3 at(double x, double h = 0.3)
                {
                    return s.Position + (a * x) + (up * h);
                }
                Comprobar.Expect(s.Reached(at(8.0), at(7.0), ShrineGatesTestLib._sea), Comprobar.IsFalse);
                Comprobar.Expect(s.Reached(at(6.0), at(5.2), ShrineGatesTestLib._sea), Comprobar.IsTrue);
                // Quieto encima.
                Comprobar.Expect(s.Reached(at(0.0, 1.0), at(0.0, 1.0), ShrineGatesTestLib._sea), Comprobar.IsTrue);
                // En un cuadro lento pasa de largo: cuenta igual.
                Comprobar.Expect(s.Reached(at(-20.0), at(20.0), ShrineGatesTestLib._sea), Comprobar.IsTrue);
                Comprobar.Expect(s.Reached(at(-20.0, 12.0), at(20.0, 12.0), ShrineGatesTestLib._sea), Comprobar.IsFalse);
            });
            Comprobar.Test("misma semilla, mismos santuarios", () =>
            {
                var again = make(ShrineGatesTestLib._hills);
                foreach (var s in hills.Near(home * ShrineGatesTestLib._sea, 6000.0))
                {
                    var t = ((Shrine)(object)again.Near(s.Position, 1.0).Single);
                    Comprobar.Expect(t.Id, s.Id);
                    Comprobar.Expect(t.Kind, s.Kind);
                    Comprobar.Expect(t.Position, s.Position);
                }
            });
        });
        Comprobar.Group("Pedestal firme (§4.2)", () =>
        {
            var up = Vector3.Create(0.3, 0.8, 0.5);
            up.Normalize();
            var s = new Shrine(id: 1L, kind: ShrineKind.Llano, position: up * (ShrineGatesTestLib._sea + 20L));
            var (a, b) = (up.Cross(Vector3.Create(1.0, 0.0, 0.0)).Normalized(), up.Cross(up.Cross(Vector3.Create(1.0, 0.0, 0.0))).Normalized());
            Vector3 at(double x, double y, double h)
            {
                return s.Position + (a * x) + (b * y) + (up * h);
            }
            Comprobar.Test("arriba es un plano: misma altura en todo el disco", () =>
            {
                foreach (var it3_ in DartList<(double, double)>.Of(new (double, double)[] { (0.0, 0.0), (2.0, 0.0), (-1.5, 1.5), (0.3, -2.4) }))
                {
                    double x = it3_.Item1;
                    double y = it3_.Item2;
                    var dir = at(x, y, 0.0).Normalized();
                    double r = ShrinePedestal.FloorAt(s, dir).Value;
                    double h = ((dir * r) - s.Position).Dot(up);
                    Comprobar.Expect(h, Comprobar.CloseTo(ShrinePedestal.Top, 1e-3), reason: $"({D.S(x)}, {D.S(y)})");
                }
                // Fuera del disco, nada.
                Comprobar.Expect(ShrinePedestal.FloorAt(s, at(3.5, 0.0, 0.0).Normalized()), Comprobar.IsNull);
            });
            Comprobar.Test("quien va encima no es empujado; de costado, sí", () =>
            {
                const double body = 0.15;
                const double offset = 0.12;
                var side = new Obstacle(s.Position, up, ShrinePedestal.SideRadius, squash: ShrinePedestal.SideTop / ShrinePedestal.SideRadius);
                foreach (var it4_ in DartList<(double, double)>.Of(new (double, double)[] { (0.0, 0.0), (2.5, 0.0), (0.0, -2.5), (1.8, 1.8) }))
                {
                    double x = it4_.Item1;
                    double y = it4_.Item2;
                    var p = at(x, y, ShrinePedestal.Top + offset);
                    Comprobar.Expect(side.Push(p, body), Comprobar.IsNull, reason: $"({D.S(x)}, {D.S(y)})");
                    Comprobar.Expect(ShrinePedestal.Above(s, p), Comprobar.IsTrue);
                }
                Comprobar.Expect(side.Push(at(2.95, 0.0, 0.2), body), Comprobar.IsNotNull);
                // A su lado en el suelo no cuenta como encima.
                Comprobar.Expect(ShrinePedestal.Above(s, at(1.0, 0.0, 0.1)), Comprobar.IsFalse);
                Comprobar.Expect(ShrinePedestal.Above(s, at(3.0, 0.0, 1.0)), Comprobar.IsFalse);
            });
        });
        Comprobar.Group("Santuarios de agua (§4.3)", () =>
        {
            var home = Vector3.Create(0.1, 1.0, 0.3);
            home.Normalize();
            // Una isla: tierra alta al centro, costa a 1,5–4,5 km y mar hondo.
            double bed(Vector3 d)
            {
                return ShrineGatesTestLib._sea + 30L - System.Math.Acos(D.Clamp((double)d.Dot(home), -1.0, 1.0)) * ShrineGatesTestLib._sea * 0.02;
            }
            double surface(Vector3 d)
            {
                return System.Math.Max(bed(d), ShrineGatesTestLib._sea);
            }
            var @field = new ShrineField(seed: 3L, seaRadius: ShrineGatesTestLib._sea, surfaceRadius: surface, seabed: bed);
            var water = @field.Near(home * ShrineGatesTestLib._sea, 7000.0).Where((Shrine s) => s.Kind == ShrineKind.Agua).ToList();
            Comprobar.Test("hay en la costa, no en el mar hondo", () =>
            {
                Comprobar.Expect(water, Comprobar.IsNotEmpty);
                foreach (var s in water)
                {
                    double depth = ShrineGatesTestLib._sea - s.Position.Length;
                    Comprobar.Expect(depth, Comprobar.InInclusiveRange(ShrineField.MinDepth - 0.01, ShrineField.MaxDepth + 0.01));
                }
                // Sin fondo (seabed null), ninguno.
                var dry = new ShrineField(seed: 3L, seaRadius: ShrineGatesTestLib._sea, surfaceRadius: surface);
                Comprobar.Expect(dry.Near(home * ShrineGatesTestLib._sea, 7000.0).Where((Shrine s) => s.Kind == ShrineKind.Agua), Comprobar.IsEmpty);
            });
            Comprobar.Test("se llega nadando por arriba o buceando, no volando alto", () =>
            {
                foreach (var s in water)
                {
                    var up = s.Position.Normalized();
                    var a = up.Cross(Vector3.Create(1.0, 0.0, 0.0)).Normalized();
                    bool pass(double h)
                    {
                        return s.Reached((up * (ShrineGatesTestLib._sea + h)) - (a * 9.0), (up * (ShrineGatesTestLib._sea + h)) + (a * 9.0), ShrineGatesTestLib._sea);
                    }
                    Comprobar.Expect(pass(-0.1), Comprobar.IsTrue);
                    Comprobar.Expect(pass(-4.0), Comprobar.IsTrue);
                    Comprobar.Expect(pass(20.0), Comprobar.IsFalse);
                }
            });
        });
    }
}
