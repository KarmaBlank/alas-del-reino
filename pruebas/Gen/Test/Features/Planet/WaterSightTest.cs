// Traducido de test/features/planet/water_sight_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Planet;

public static partial class WaterSightTestLib
{

    /// <summary>
    /// `rendimiento.md` §10.13: el reflejo solo se dibuja si puede verse agua,
    /// y nunca se apaga con agua a la vista.
    /// </summary>
    public static void MainOf()
    {
        const double radius = 12500.0;
        const long segments = 128;
        float[] cap = OceanBuilderLib.BuildOceanCap(radius: radius, rings: 220L).Positions;
        long n = D.DivInt(cap.Length, 3);
        // El casquete en su lugar: el polo en (0, radio, 0).
        float[] frame = (D.Also(Matrix4.Identity(), o1_ => { o1_.SetTranslationRaw(0.0, radius, 0.0); })).Storage;
        WaterSight sight(System.Func<double, double, bool> wet, double swell = 0.0)
        {
            return WaterSight.Of(positions: cap, seabed: DartTyped.Float32ListFromList(D.Build(new DartList<double>(), l2_ =>
            {
                for (long i = 0; i < n; i++)
                {
                    l2_.Add(wet((double)cap[i * 3], (double)cap[i * 3 + 2]) ? 5.0 : -5.0);
                }
            })), swell: D.Also(new float[n], o3_ => { o3_.FillRange(0L, n, swell); }), frame: D.Wide(frame), radius: radius, segments: segments);
        }
        var eye = Vector3.Create(0.0, radius + 3L, 0.0);
        const double half = 0.9;
        Comprobar.Test("sin agua, o con el agua a la espalda, no se ve", () =>
        {
            Comprobar.Expect(sight((double _1, double _2) => false).Sees(eye, Vector3.Create(1.0, 0.0, 0.0), half, 600.0), Comprobar.IsFalse);
            var lake = sight((double x, double z) => x > 80L && x < 200L && System.Math.Abs(z) < 60L);
            Comprobar.Expect(lake.Sees(eye, Vector3.Create(1.0, 0.0, 0.0), half, 600.0), Comprobar.IsTrue);
            Comprobar.Expect(lake.Sees(eye, Vector3.Create(-1.0, 0.0, 0.0), half, 600.0), Comprobar.IsFalse);
        });
        Comprobar.Test("tapada no se ve; más allá del horizonte tampoco", () =>
        {
            var lake = sight((double x, double z) => x > 80L && x < 200L && System.Math.Abs(z) < 60L);
            Comprobar.Expect(lake.Sees(eye, Vector3.Create(1.0, 0.0, 0.0), half, 600.0, hides: (double _1, double _2, double _3, double _4, double _5, double _6) => true), Comprobar.IsFalse);
            Comprobar.Expect(lake.Sees(eye, Vector3.Create(1.0, 0.0, 0.0), half, 60.0), Comprobar.IsFalse);
        });
        Comprobar.Test("ningún punto de agua en la vista queda sin contar", () =>
        {
            var r = new DartRandom(9L);
            for (long t = 0; t < 40; t++)
            {
                double cx = (r.NextDouble() - 0.5) * 500L;
                double cz = (r.NextDouble() - 0.5) * 500L;
                double size = 2L + r.NextDouble() * 60L;
                bool wet(double x, double z)
                {
                    return (x - cx) * (x - cx) + (z - cz) * (z - cz) < size * size;
                }
                var s = sight(wet);
                double a = r.NextDouble() * 2L * System.Math.PI;
                var forward = Vector3.Create(System.Math.Cos(a), -0.1, System.Math.Sin(a));
                forward.Normalize();
                bool seen = false;
                for (long i = 0; i < n && (!seen); i++)
                {
                    double x = (double)cap[i * 3];
                    double z = (double)cap[i * 3 + 2];
                    if ((!wet(x, z)) || x * x + z * z > 590L * 590L)
                    {
                        continue;
                    }
                    var p = Vector3.Create(x, (double)cap[i * 3 + 1] + radius, z) - eye;
                    if (System.Math.Acos(D.Clamp((double)(p.Normalized().Dot(forward)), -1.0, 1.0)) < half)
                    {
                        seen = true;
                    }
                }
                if (seen)
                {
                    Comprobar.Expect(s.Sees(eye, forward, half, 600.0), Comprobar.IsTrue);
                }
            }
        });
        Comprobar.Test("cuesta poco", () =>
        {
            var s = sight((double _1, double _2) => true);
            var sw = new DartStopwatch();
            sw.Start();
            for (long i = 0; i < 2000; i++)
            {
                s.Sees(eye, Vector3.Create(1.0, 0.0, 0.0), half, 900.0, hides: (double _1, double _2, double _3, double _4, double _5, double _6) => true);
            }
            D.Print($"{s.Count} bloques, {D.ToStringAsFixed(((double)sw.ElapsedMicroseconds / 2000), 1L)} µs");
            Comprobar.Expect((double)sw.ElapsedMicroseconds / 2000, Comprobar.LessThan(300L));
        });
    }
}
