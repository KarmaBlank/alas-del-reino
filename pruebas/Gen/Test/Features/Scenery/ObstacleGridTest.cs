// Traducido de test/features/scenery/obstacle_grid_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Scenery;

public static partial class ObstacleGridTestLib
{

    /// <summary>
    /// `rendimiento.md` §10.13: preguntar por casillas empuja exactamente lo
    /// mismo que revisar todas las formas.
    /// </summary>
    public static void MainOf()
    {
        Comprobar.Test("por casillas da lo mismo que revisarlas todas", () =>
        {
            var r = new DartRandom(3L);
            double span(double a)
            {
                return (r.NextDouble() - 0.5) * 2L * a;
            }
            long hits = 0;
            for (long world = 0; world < 12; world++)
            {
                var up = (D.Also(Vector3.Create(span(1.0), span(1.0), span(1.0)), o1_ => { o1_.Normalize(); }));
                var center = up * 12500.0;
                var o = new SceneryObstacles();
                o.RockHulls = RockVariantsLib.BuildRockHulls(42L);
                for (long patch = 0; patch < 3; patch++)
                {
                    DartList<double> @out = new DartList<double>();
                    for (long i = 0; i < 160; i++)
                    {
                        var at = center + Vector3.Create(span(22.0), span(22.0), span(22.0));
                        var lean = (up + Vector3.Create(span(0.5), span(0.5), span(0.5)));
                        lean.Normalize();
                        switch (r.NextInt(4L))
                        {
                            case 0:
                                Obstacle.Rock(at, lean, 0.3 + r.NextDouble() * 3L, r.NextInt(3L), r.NextDouble() * 6L).WriteTo(@out);
                                break;
                            case 1:
                                // Copa achatada o estirada.
                                new Obstacle(at, lean, 0.5 + r.NextDouble() * 2L, squash: 0.4 + r.NextDouble()).WriteTo(@out);
                                break;
                            case 2:
                                // Una viga acostada.
                                new Obstacle(at, D.Also(Vector3.Create(span(1.0), span(1.0), span(1.0)), o2_ => { o2_.Normalize(); }), 0.1, halfLength: r.NextDouble() * 5L).WriteTo(@out);
                                break;
                            default:
                                new Obstacle(at, lean, 0.05 + r.NextDouble() * 0.4, halfLength: r.NextDouble() * 3L).WriteTo(@out);
                                break;
                        }
                    }
                    o.Put(patch, DartTyped.Float32ListFromList(@out));
                }
                for (long q = 0; q < 1500; q++)
                {
                    var p = center + Vector3.Create(span(25.0), span(25.0), span(25.0));
                    double radius = DartList<double>.Of(new double[] { 0.01, 0.1, 0.45, 1.2, 1.3, 2.0 })[r.NextInt(6L)];
                    o.UseGrid = false;
                    var a = o.Push(p, radius);
                    o.UseGrid = true;
                    var b = o.Push(p, radius);
                    Comprobar.Expect((b is { } t3_ ? t3_.Storage : default(float[])), (a is { } t4_ ? t4_.Storage : default(float[])), reason: $"mundo {world}, {D.S(p)} r={D.S(radius)}");
                    if (a is not null)
                    {
                        hits++;
                    }
                }
            }
            Comprobar.Expect(hits, Comprobar.GreaterThan(1000L));
        });
        Comprobar.Test("cuánto cuesta en un bosque", () =>
        {
            var r = new DartRandom(5L);
            var o = new SceneryObstacles();
            DartList<double> @out = new DartList<double>();
            for (long i = 0; i < 900; i++)
            {
                new Obstacle(Vector3.Create((r.NextDouble() - 0.5) * 120L, 12500.0, (r.NextDouble() - 0.5) * 120L), Vector3.Create(0.0, 1.0, 0.0), 0.2, halfLength: 1.5).WriteTo(@out);
            }
            o.Put("bosque", DartTyped.Float32ListFromList(@out));
            double us(bool grid)
            {
                o.UseGrid = grid;
                var sw = new DartStopwatch();
                sw.Start();
                for (long i = 0; i < 20000; i++)
                {
                    o.Push(Vector3.Create((D.Mod(i, 100)) - 50.0, 12500.0, (D.Mod((D.DivInt(i, 100)), 100)) - 50.0), 0.1);
                }
                return (double)sw.ElapsedMicroseconds / 20000;
            }
            us(false);
            us(true);
            double all = us(false);
            double cells = us(true);
            D.Print(($"todas {D.ToStringAsFixed(all, 2L)} µs, por casillas " + $"{D.ToStringAsFixed(cells, 2L)} µs"));
            Comprobar.Expect(cells, Comprobar.LessThan(all / 3L));
        });
    }
}
