// Traducido de test/features/planet/terrain_horizon_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Planet;

public static partial class TerrainHorizonTestLib
{

    /// <summary>
    /// `rendimiento.md` §10.11: lo que el horizonte da por tapado, un rayo fino
    /// también lo ve tapado, desde cualquier ojo aceptado.
    /// </summary>
    public static void MainOf()
    {
        var config = new PlanetConfig(seed: 7L);
        var sampler = new TerrainSampler(config);
        double ground(double x, double y, double z)
        {
            return config.Radius + sampler.Elevation(x, y, z) * config.MaxElevation;
        }
        bool rayBlocked(Vector3 eye, Vector3 p)
        {
            double len = eye.DistanceTo(p);
            long n = System.Math.Max(40L, D.ToInt((double)len / 1.5));
            for (long i = 1; i < n; i++)
            {
                var at = eye + ((p - eye) * ((double)i / n));
                double r = at.Length;
                if (ground(at.X / r, at.Y / r, at.Z / r) > r)
                {
                    return true;
                }
            }
            return false;
        }
        Vector3 near(DartRandom r, Vector3 up, double from, double to)
        {
            var side = (D.Also(Vector3.Create(r.NextDouble() - 0.5, r.NextDouble() - 0.5, r.NextDouble() - 0.5), o1_ => { o1_.Normalize(); })).Cross(up);
            side.Normalize();
            double o = (from + (to - from) * r.NextDouble()) / config.Radius;
            return (up * System.Math.Cos(o)) + (side * System.Math.Sin(o));
        }
        Comprobar.Test("nada visible se da por tapado", () =>
        {
            var r = new DartRandom(7L);
            long hidden = 0;
            long asked = 0;
            long wrong = 0;
            for (long place = 0; place < 24; place++)
            {
                Vector3 up = default;
                do
                {
                    var o2_ = Vector3.Create(r.NextDouble() - 0.5, r.NextDouble() - 0.5, r.NextDouble() - 0.5);
                    o2_.Normalize();
                    up = o2_;
                }
                while (sampler.Elevation(up.X, up.Y, up.Z) < 0.01);
                var eye = up * (ground(up.X, up.Y, up.Z) + 1L + r.NextDouble() * 12L);
                double slack = 0.6 + r.NextDouble() * 5L;
                var h = TerrainHorizon.Build(eye: eye, slack: slack, radius: config.Radius, ground: ground);
                for (long i = 0; i < 160; i++)
                {
                    var d = near(r, up, 20.0, 1500.0);
                    double half = 0.5 + r.NextDouble() * 6L;
                    var at = d * (ground(d.X, d.Y, d.Z) + half);
                    asked++;
                    if (!h.Hides(at.X - half, at.Y - half, at.Z - half, at.X + half, at.Y + half, at.Z + half))
                    {
                        continue;
                    }
                    hidden++;
                    // Desde un ojo corrido, hacia las esquinas y el medio de la caja.
                    for (long k = 0; k < 9; k++)
                    {
                        var off = (D.Also(Vector3.Create(r.NextDouble() - 0.5, r.NextDouble() - 0.5, r.NextDouble() - 0.5), o3_ => { o3_.Normalize(); })) * (slack * r.NextDouble());
                        Vector3 p = (k == 8) ? at : at + Vector3.Create(((k & 1) == 0) ? -half : half, ((k & 2) == 0) ? -half : half, ((k & 4) == 0) ? -half : half);
                        var from = eye + off;
                        double fr = from.Length;
                        if (ground(from.X / fr, from.Y / fr, from.Z / fr) > fr)
                        {
                            continue;
                        }
                        if (!rayBlocked(from, p))
                        {
                            wrong++;
                        }
                    }
                }
            }
            D.Print($"tapadas {hidden} de {asked}, mal {wrong}");
            Comprobar.Expect(wrong, 0L);
            Comprobar.Expect(hidden, Comprobar.GreaterThan(D.DivInt(asked, 10)));
        });
        Comprobar.Test("el margen cubre lo que el terreno dibujado baja de la fórmula", () =>
        {
            var lod = new TerrainLod(radius: 12500.0, maxLevel: 7L, splitFactor: 2.2 / 8L, maxElevation: 200.0, merge: 3L);
            var r = new DartRandom(5L);
            double worst = 0.0;
            for (long place = 0; place < 60; place++)
            {
                var up = Vector3.Create(r.NextDouble() - 0.5, r.NextDouble() - 0.5, r.NextDouble() - 0.5);
                up.Normalize();
                var eye = up * (D.Clamp((double)ground(up.X, up.Y, up.Z), 12500L, 13000L) + 1.6);
                var leaves = lod.Leaves(eye, detail: 2.2);
                for (long i = 0; i < 1500; i++)
                {
                    double s = 8L * D.Pow(60L, r.NextDouble());
                    var d = near(r, up, s, s);
                    // Lo que usa el horizonte: lo más bajo entre direcciones vecinas.
                    double turn = (2L * System.Math.PI) / TerrainHorizon.Bins;
                    double used = ground(d.X, d.Y, d.Z);
                    foreach (double t in DartList<double>.Of(new double[] { -turn, turn }))
                    {
                        var q = Quaternion.AxisAngle(up, t).Rotated(d);
                        used = System.Math.Min(used, ground(q.X, q.Y, q.Z));
                    }
                    (long Face, double U, double V) f = VoxelGrid.FaceUv(d);
                    PatchKey k = default;
                    for (long l = 0; l <= 7; l++)
                    {
                        long n = D.Shl(1L, l);
                        k = new PatchKey(f.Face, l, D.Clamp(D.Floor((((f.U + 1L) / 2L) * n)), 0L, n - 1), D.Clamp(D.Floor((((f.V + 1L) / 2L) * n)), 0L, n - 1));
                        if (leaves.Contains(k))
                        {
                            break;
                        }
                    }
                    double w = k.Size / lod.Resolution(k.Level, 256L);
                    double fi = (f.U - k.U0) / w;
                    double fj = (f.V - k.V0) / w;
                    long a = D.Floor(fi);
                    long b = D.Floor(fj);
                    double x = fi - a;
                    double y = fj - b;
                    double h(long p, long q)
                    {
                        var v = k.Direction(k.U0 + (a + p) * w, k.V0 + (b + q) * w);
                        return ground(v.X, v.Y, v.Z);
                    }
                    // El más bajo de los dos cortes posibles de la celda.
                    double h00 = h(0L, 0L);
                    double h10 = h(1L, 0L);
                    double h01 = h(0L, 1L);
                    double h11 = h(1L, 1L);
                    double one = (x > y) ? h00 + x * (h10 - h00) + y * (h11 - h10) : h00 + y * (h01 - h00) + x * (h11 - h01);
                    double two = (x + y < 1L) ? h00 + x * (h10 - h00) + y * (h01 - h00) : h11 + (1L - x) * (h01 - h11) + (1L - y) * (h10 - h11);
                    double low = used - System.Math.Min(one, two);
                    worst = System.Math.Max(worst, low / TerrainHorizon.Margin(s));
                }
            }
            D.Print($"usa {D.Round((worst * 100L))} % del margen");
            Comprobar.Expect(worst, Comprobar.LessThan(1L));
        });
        Comprobar.Test("lo cavado no tapa y lo cercano siempre se dibuja", () =>
        {
            // Un muro redondo de 40 u de alto a 60–80 u.
            const double flat = 12500.0;
            var eye = Vector3.Create(0.0, flat + 2L, 0.0);
            double wall(double x, double y, double z)
            {
                double s = System.Math.Acos(D.Clamp((double)y, -1L, 1L)) * flat;
                return (s > 55L && s < 85L) ? flat + 40L : flat;
            }
            TerrainHorizon of(double[] holes = null)
            {
                return TerrainHorizon.Build(eye: eye, slack: 3.0, radius: flat, ground: wall, holes: holes);
            }
            bool hides(TerrainHorizon h2, double x, double r = 2.0)
            {
                return h2.Hides(x - r, flat - r, -r, x + r, flat + r, r);
            }
            var h = of();
            Comprobar.Expect(hides(h, 200.0), Comprobar.IsTrue);
            Comprobar.Expect(hides(h, -200.0), Comprobar.IsTrue);
            Comprobar.Expect(hides(h, 30.0), Comprobar.IsFalse);
            Comprobar.Expect(h.Hides(-300.0, flat - 2L, -300.0, 300.0, flat + 2L, 300.0), Comprobar.IsFalse);
            var cut = of(DartTyped.Float64ListFromList(D.Build(new DartList<double>(), l4_ =>
            {
                for (double x = 50.0; x < 90L; x += 2L)
                {
                    l4_.AddAll(DartList<double>.Of(new double[] { x, flat, 0.0 }));
                }
            })));
            Comprobar.Expect(hides(cut, 200.0), Comprobar.IsFalse);
            Comprobar.Expect(hides(cut, -200.0), Comprobar.IsTrue);
        });
        Comprobar.Test("cuánto cuesta", () =>
        {
            var up = Vector3.Create(0.3, 0.5, 0.8);
            up.Normalize();
            var eye = up * (ground(up.X, up.Y, up.Z) + 2L);
            TerrainHorizon h = default;
            var w = new DartStopwatch();
            w.Start();
            for (long i = 0; i < 10; i++)
            {
                h = TerrainHorizon.Build(eye: eye, slack: 4.0, radius: config.Radius, ground: ground);
            }
            double build = (double)w.ElapsedMicroseconds / 10000;
            w.Reset();
            long n = 0;
            for (long i = 0; i < 200000; i++)
            {
                double x = eye.X + 200L + (D.Mod(i, 300));
                if (h.Hides(x, eye.Y, eye.Z, x + 4L, eye.Y + 4L, eye.Z + 4L))
                {
                    n++;
                }
            }
            D.Print(($"armar {D.S(build)} ms · preguntar " + $"{D.ToStringAsFixed(((double)w.ElapsedMicroseconds / 200000), 3L)} µs ({n})"));
        });
    }
}
