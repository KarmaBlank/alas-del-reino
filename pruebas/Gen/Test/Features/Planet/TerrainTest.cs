// Traducido de test/features/planet/terrain_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Planet;

public static partial class TerrainTestLib
{

    public static void MainOf()
    {
        Comprobar.Test("agua más cercana del casquete (para apagar el reflejo)", () =>
        {
            // rendimiento.md §7.1: sin agua antes del horizonte no hay reflejo.
            var cap = OceanBuilderLib.BuildOceanCap(radius: 12500.0, rings: 60L, segments: 16L);
            long n = D.DivInt(cap.Positions.Length, 3);
            float[] dry = new float[n];
            Comprobar.Expect(OceanBuilderLib.NearestWaterArc(cap.Positions, dry, 12500.0), DartDouble.Infinity);
            // Agua solo en el anillo 40: su arco es la distancia.
            float[] wet = new float[n];
            for (long j = 0; j < 16; j++)
            {
                wet[40L * 16L + j] = (float)(5.0);
            }
            double y = (double)cap.Positions[40L * 16L * 3L + 1L];
            double arc = System.Math.Acos((y + 12500L) / 12500L) * 12500L;
            Comprobar.Expect(OceanBuilderLib.NearestWaterArc(cap.Positions, wet, 12500.0), Comprobar.CloseTo(arc, 0.5));
        });
        var config = new PlanetConfig(seed: 42L);
        var sampler = new TerrainSampler(config);
        const long res = 8;
        const long surfaceVertices = 81;
        Comprobar.Group("buildTerrainPatch", () =>
        {
            var key = new PatchKey(2L, 3L, 5L, 1L);
            var mesh = TerrainPatchBuilderLib.BuildTerrainPatch(sampler, key, res);
            Comprobar.Test("rejilla más falda", () =>
            {
                Comprobar.Expect(mesh.VertexCount, surfaceVertices + 4 * res);
                Comprobar.Expect(mesh.Colors.Length, mesh.VertexCount * 4);
                foreach (long i in mesh.Indices)
                {
                    Comprobar.Expect(i, Comprobar.LessThan(mesh.VertexCount));
                }
            });
            Comprobar.Test("los triángulos de la superficie miran hacia afuera", () =>
            {
                float[] p = mesh.Positions;
                // Solo la superficie: la falda es de doble cara a propósito.
                for (long t = 0; t < res * res * 6; t += 3L)
                {
                    long a = (long)mesh.Indices[t] * 3;
                    long b = (long)mesh.Indices[t + 1] * 3;
                    long c = (long)mesh.Indices[t + 2] * 3;
                    var e1 = Vector3.Create((double)p[b] - (double)p[a], (double)p[b + 1] - (double)p[a + 1], (double)p[b + 2] - (double)p[a + 2]);
                    var e2 = Vector3.Create((double)p[c] - (double)p[a], (double)p[c + 1] - (double)p[a + 1], (double)p[c + 2] - (double)p[a + 2]);
                    var center = Vector3.Create((double)p[a], (double)p[a + 1], (double)p[a + 2]);
                    Comprobar.Expect(e1.Cross(e2).Dot(center), Comprobar.GreaterThan(0L), reason: $"tri {D.DivInt(t, 3)}");
                }
            });
            Comprobar.Test("las normales apuntan hacia afuera", () =>
            {
                float[] p = mesh.Positions;
                float[] n = mesh.Normals;
                for (long v = 0; v < mesh.VertexCount; v++)
                {
                    double dot = (double)p[v * 3] * (double)n[v * 3] + (double)p[v * 3 + 1] * (double)n[v * 3 + 1] + (double)p[v * 3 + 2] * (double)n[v * 3 + 2];
                    Comprobar.Expect(dot, Comprobar.GreaterThan(0L));
                }
            });
            Comprobar.Test("dos parches vecinos comparten borde y normales (sin costuras)", () =>
            {
                var right = TerrainPatchBuilderLib.BuildTerrainPatch(sampler, new PatchKey(2L, 3L, 6L, 1L), res);
                for (long j = 0; j <= res; j++)
                {
                    long a = (j * (res + 1) + res) * 3;
                    // borde derecho del primero
                    long b = (j * (res + 1)) * 3;
                    // borde izquierdo del segundo
                    for (long c = 0; c < 3; c++)
                    {
                        Comprobar.Expect((double)right.Positions[b + c], Comprobar.CloseTo((double)mesh.Positions[a + c], 1e-3));
                        Comprobar.Expect((double)right.Normals[b + c], Comprobar.CloseTo((double)mesh.Normals[a + c], 1e-3));
                    }
                }
            });
            Comprobar.Test("la misma semilla da el mismo parche; otra semilla, otro", () =>
            {
                var again = TerrainPatchBuilderLib.BuildTerrainPatch(sampler, key, res);
                Comprobar.Expect(again.Positions, mesh.Positions);
                var other = TerrainPatchBuilderLib.BuildTerrainPatch(new TerrainSampler(config.CopyWith(seed: 7L)), key, res);
                Comprobar.Expect(other.Positions, Comprobar.IsNot(mesh.Positions));
            });
        });
        Comprobar.Group("TerrainLod", () =>
        {
            var lod = new TerrainLod(radius: config.Radius, maxLevel: config.MaxLevel, maxElevation: config.MaxElevation);
            // Área en coordenadas de cara: las hojas deben cubrir las 6 caras
            // exactamente una vez (sin huecos ni parches encimados).
            double coverage(DartSet<PatchKey> leaves)
            {
                return leaves.Fold(0.0, (double s, PatchKey k) => s + k.Size * k.Size);
            }
            Comprobar.Test("juntar parches de a 4 da un cuarto de draws con el mismo detalle", () =>
            {
                // rendimiento.md §7: un nivel menos, la mitad de splitFactor y el
                // doble de resolución por parche.
                var merged = new TerrainLod(radius: config.Radius, maxLevel: config.MaxLevel - 1, splitFactor: 1.1, maxElevation: config.MaxElevation);
                foreach (double alt in DartList<double>.Of(new double[] { 2.0, 40.0, 150.0 }))
                {
                    var camera = Vector3.Create(0.3, config.Radius + alt, 0.2);
                    var before = lod.Leaves(camera);
                    var after = merged.Leaves(camera);
                    Comprobar.Expect(coverage(after), Comprobar.CloseTo(6L * 4L, 1e-9));
                    Comprobar.Expect(after.Length, Comprobar.LessThan(before.Length * 0.4), reason: $"altura {D.S(alt)}: {before.Length} → {after.Length}");
                    // La zona con el detalle más fino mide lo mismo (64 parches finos
                    // de antes = 16 juntados).
                    double fineArea(DartSet<PatchKey> s, long level)
                    {
                        return coverage(s.Where((PatchKey k) => k.Level == level).ToSet());
                    }
                    Comprobar.Expect(fineArea(after, config.MaxLevel - 1), Comprobar.CloseTo(fineArea(before, config.MaxLevel), 1e-12));
                }
            });
            Comprobar.Test(("anillos de resolución: entero cerca, mitad y cuarto lejos " + "(rendimiento.md §7.3)"), () =>
            {
                const long m = 3;
                const long full = 256;
                var merged = new TerrainLod(radius: config.Radius, maxLevel: config.MaxLevel - m, splitFactor: 2.2 / (D.Shl(1L, m)), maxElevation: config.MaxElevation, merge: m);
                long top = merged.MaxLevel;
                Comprobar.Expect(merged.Resolution(top, full), full);
                Comprobar.Expect(merged.Resolution(top - 1, full), full);
                Comprobar.Expect(merged.Resolution(top - 2, full), D.DivInt(full, 2));
                Comprobar.Expect(merged.Resolution(top - 3, full), D.DivInt(full, 4));
                Comprobar.Expect(merged.Resolution(0L, full), D.DivInt(full, 4));
                Comprobar.Expect(merged.Resolution(0L, full, rings: false), full);
                foreach (double alt in DartList<double>.Of(new double[] { 2.0, 40.0, 150.0 }))
                {
                    var camera = Vector3.Create(0.3, 1.0, 0.2).Normalized() * (config.Radius + alt);
                    var leaves = merged.Leaves(camera);
                    long verts(bool rings)
                    {
                        return leaves.Fold(0L, (long s, PatchKey k) =>
                        {
                            long r = merged.Resolution(k.Level, full, rings: rings);
                            return s + (r + 1) * (r + 1);
                        });
                    }
                    // Lo que queda bajo la cámara, entero.
                    var below = leaves.FirstWhere((PatchKey k) => k.Level >= top - 1 && k.CenterDirection.DistanceTo(camera.Normalized()) < (merged.WorldSize(k.Level) / config.Radius));
                    Comprobar.Expect(merged.Resolution(below.Level, full), full);
                    // Menos de la mitad de los vértices.
                    Comprobar.Expect(verts(true), Comprobar.LessThan(verts(false) * 0.5), reason: $"altura {D.S(alt)}: {verts(false)} → {verts(true)}");
                }
            });
            Comprobar.Test("juntando 4² y 4³, bajo la cámara sigue el detalle más fino (§4.8)", () =>
            {
                // Con el corte medido al centro del parche grande, con 4³ la
                // cámara quedaba «lejos» aunque estuviera encima: parches de nivel
                // 1–2 con vértices cada ~38 u.
                foreach (long m in DartList<long>.Of(new long[] { 2L, 3L }))
                {
                    var merged = new TerrainLod(radius: config.Radius, maxLevel: config.MaxLevel - m, splitFactor: 2.2 / (D.Shl(1L, m)), maxElevation: config.MaxElevation, merge: m);
                    foreach (var dir in DartList<Vector3>.Of(new Vector3[]
                    {
                        Vector3.Create(0.3, 0.8, 0.5),
                        Vector3.Create(-0.7, 0.2, 0.68),
                        Vector3.Create(0.01, -0.99, 0.12),
                    }))
                    {
                        foreach (double alt in DartList<double>.Of(new double[] { 2.0, 40.0 }))
                        {
                            var camera = dir.Normalized() * (config.Radius + alt);
                            var leaves = merged.Leaves(camera);
                            Comprobar.Expect(coverage(leaves), Comprobar.CloseTo(6L * 4L, 1e-9));
                            // El parche bajo la cámara: el de centro más cercano.
                            var up = camera.Normalized();
                            var under = leaves.Reduce((PatchKey a, PatchKey b) => (a.CenterDirection.DistanceTo(up) < b.CenterDirection.DistanceTo(up)) ? a : b);
                            Comprobar.Expect(under.Level, config.MaxLevel - m, reason: $"merge {m}, {D.S(dir)} a {D.S(alt)} u: nivel {under.Level}");
                        }
                    }
                }
            });
            Comprobar.Test("lo que queda tras el horizonte no se subdivide", () =>
            {
                var camera = Vector3.Create(0.0, config.Radius + 2L, 0.0);
                var leaves = lod.Leaves(camera);
                // Del otro lado del planeta todo es tosco.
                var farSide = leaves.Where((PatchKey k) => k.CenterDirection.Y < (-0.2));
                Comprobar.Expect(farSide.Every((PatchKey k) => k.Level <= 1), Comprobar.IsTrue);
            });
            Comprobar.Test("desde lejos, pocos parches toscos", () =>
            {
                var leaves = lod.Leaves(Vector3.Create(0.0, 0.0, config.Radius * 6L));
                Comprobar.Expect(leaves.Length, Comprobar.LessThanOrEqualTo(30L));
                Comprobar.Expect(coverage(leaves), Comprobar.CloseTo(6L * 4L, 1e-9));
            });
            Comprobar.Test("a ras del suelo, máximo detalle cerca y cobertura completa", () =>
            {
                var camera = Vector3.Create(0.3, 0.8, 0.5).Normalized() * (config.Radius + 2L);
                var leaves = lod.Leaves(camera);
                Comprobar.Expect(coverage(leaves), Comprobar.CloseTo(6L * 4L, 1e-9));
                Comprobar.Expect(leaves.Map((PatchKey k) => k.Level), Comprobar.Contains(config.MaxLevel));
                // Con el planeta de radio 12 500 (dos niveles más) salen ~405.
                Comprobar.Expect(leaves.Length, Comprobar.LessThan(450L));
                // El parche bajo la cámara es de los más finos.
                var under = leaves.Reduce((PatchKey a, PatchKey b) => (a.CenterDirection.DistanceTo(camera.Normalized()) < b.CenterDirection.DistanceTo(camera.Normalized())) ? a : b);
                Comprobar.Expect(under.Level, config.MaxLevel);
            });
        });
        Comprobar.Group("TerrainSampler", () =>
        {
            Comprobar.Test("hay mar y tierra, y la altura queda en rango", () =>
            {
                var biomes = new DartSet<Biome>();
                long land = 0;
                long total = 0;
                for (long i = 0; i < 40; i++)
                {
                    for (long j = 0; j < 40; j++)
                    {
                        double x = ((double)i / 20) - 1L;
                        double y = ((double)j / 20) - 1L;
                        double z2 = 1L - x * x - y * y;
                        if (z2 < 0L)
                        {
                            continue;
                        }
                        foreach (double z in DartList<double>.Of(new double[] { System.Math.Sqrt(z2), -System.Math.Sqrt(z2) }))
                        {
                            var s = sampler.Sample(x, y, z);
                            Comprobar.Expect(s.Elevation, Comprobar.InInclusiveRange(-1L, 1L));
                            biomes.Add(s.Biome);
                            total++;
                            if (s.Elevation > 0L)
                            {
                                land++;
                            }
                        }
                    }
                }
                double landRatio = (double)land / total;
                Comprobar.Expect(landRatio, Comprobar.InExclusiveRange(0.2, 0.85));
                Comprobar.Expect(biomes, Comprobar.ContainsAll(DartList<object>.Of(new object[] { Biome.ShallowSea, Biome.Beach, Biome.Meadow })));
            });
        });
        Comprobar.Group("Oleaje", () =>
        {
            // Recorre el planeta y separa el agua en mar abierto y lagos.
            var rng = new DartRandom(5L);
            DartList<Vector3> sea = new DartList<Vector3>();
            DartList<Vector3> lakes = new DartList<Vector3>();
            while (sea.Length < 40 || lakes.Length < 10)
            {
                var d = Vector3.Create(rng.NextDouble() * 2L - 1L, rng.NextDouble() * 2L - 1L, rng.NextDouble() * 2L - 1L);
                if (d.Length2 < 0.01 || d.Length2 > 1L)
                {
                    continue;
                }
                d.Normalize();
                double e = sampler.Elevation(d.X, d.Y, d.Z);
                if (e > 0L)
                {
                    continue;
                }
                double s = sampler.Swell(d.X, d.Y, d.Z);
                // Mar hondo: más de 8 unidades bajo el agua.
                if (e * config.MaxElevation < (-8L) && sea.Length < 40)
                {
                    sea.Add(d);
                }
                // Un lago es agua hundida en tierra firme: su forma grande es tierra.
                if ((s == 0) && lakes.Length < 10)
                {
                    lakes.Add(d);
                }
            }
            Comprobar.Test("los lagos quedan quietos y el mar abierto se mueve", () =>
            {
                foreach (var d in sea)
                {
                    Comprobar.Expect(sampler.Swell(d.X, d.Y, d.Z), 1L, reason: "mar hondo: oleaje");
                }
                Comprobar.Expect(lakes, Comprobar.IsNotEmpty);
                // La física coincide: sobre un lago el agua no sube ni baja; en el
                // mar abierto sí.
                var world = new PlanetFlightWorld(sampler);
                double range(Vector3 d)
                {
                    double lo = DartDouble.Infinity;
                    double hi = -DartDouble.Infinity;
                    for (double t = 0.0; t < 20L; t += 0.5)
                    {
                        world.Time = t;
                        double r = world.SurfaceRadius(d);
                        lo = System.Math.Min(lo, r);
                        hi = System.Math.Max(hi, r);
                    }
                    return hi - lo;
                }
                foreach (var d in lakes)
                {
                    Comprobar.Expect(range(d), 0L);
                }
                Comprobar.Expect(sea.Map(range).Reduce(System.Math.Max), Comprobar.GreaterThan(0.1));
            });
            Comprobar.Test("sobre lo bajo las olas no tapan la playa (water.md §17)", () =>
            {
                Comprobar.Expect(SeaWaves.Shore(0.0), 0L);
                Comprobar.Expect(SeaWaves.Shore(-1.0), 0L);
                Comprobar.Expect(SeaWaves.Shore(3.0), 1L);
                Comprobar.Expect(SeaWaves.Shore(1.5), Comprobar.CloseTo(0.5, 1e-9));
                // En calma la ola apagada no pasa la mitad de la hondura (con
                // tormenta la recorta [SeaWaves.shoreCap]).
                var calm = SeaWaves.Calm();
                for (double d = 0.0; d <= 3L; d += 0.05)
                {
                    Comprobar.Expect(calm.MaxHeight * SeaWaves.Shore(d), Comprobar.LessThan(0.5 * d + 1e-9), reason: $"hondura {D.S(d)}");
                }
                // La física igual: agua de menos de 1,5 u en el mar abierto, en
                // calma y con tormenta, nunca sube más de media hondura.
                var world = new PlanetFlightWorld(sampler);
                double r = config.Radius;
                var rng2 = new DartRandom(9L);
                long found = 0;
                for (long i = 0; i < 400000 && found < 30; i++)
                {
                    var d = Vector3.Create(rng2.NextDouble() * 2L - 1L, rng2.NextDouble() * 2L - 1L, rng2.NextDouble() * 2L - 1L);
                    if (d.Length2 < 0.01 || d.Length2 > 1L)
                    {
                        continue;
                    }
                    d.Normalize();
                    double depth = (-sampler.Elevation(d.X, d.Y, d.Z)) * config.MaxElevation;
                    if (depth <= 0L || depth > 1.5)
                    {
                        continue;
                    }
                    if (sampler.Swell(d.X, d.Y, d.Z) < 0.2)
                    {
                        continue;
                    }
                    found++;
                    foreach (double s in DartList<double>.Of(new double[] { 0.0, 1.0 }))
                    {
                        world.Waves.Storm = s;
                        for (double t = 0.0; t < 20L; t += 0.5)
                        {
                            world.Time = t;
                            Comprobar.Expect(world.SurfaceRadius(d) - r, Comprobar.LessThan(0.5 * depth + 1e-6), reason: $"hondura {D.S(depth)}, tormenta {D.S(s)}");
                        }
                    }
                }
                world.Waves.Storm = 0.0;
                Comprobar.Expect(found, Comprobar.GreaterThan(0L), reason: "agua baja con oleaje");
            });
            Comprobar.Test("el mar se dibuja de lejos a cerca (water.md §19)", () =>
            {
                const long segments = 16;
                var m = OceanBuilderLib.BuildOceanCap(radius: 1000.0, rings: 12L, segments: segments);
                long ring(long tri)
                {
                    return D.DivInt((long)m.Indices[tri * 3], segments);
                }
                long count = D.DivInt(m.Indices.Length, 3);
                for (long t = 1; t < count; t++)
                {
                    Comprobar.Expect(ring(t), Comprobar.LessThanOrEqualTo(ring(t - 1) + 1));
                }
                Comprobar.Expect(ring(0L), Comprobar.GreaterThan(ring(count - 1)));
            });
            Comprobar.Test("el casquete del mar calcula su oleaje rápido", () =>
            {
                var cap = OceanBuilderLib.BuildOceanCap(radius: config.Radius);
                var frame = Matrix4.Identity();
                frame.SetTranslation(((Vector3)(object)sea.First) * config.Radius);
                var watch = new DartStopwatch();
                watch.Start();
                float[] swell = OceanBuilderLib.OceanSwell(sampler, cap.Positions, D.Wide(frame.Storage));
                watch.Stop();
                Comprobar.Expect(swell.Length, D.DivInt(cap.Positions.Length, 3));
                Comprobar.Expect(D.Wide(swell).Every((double v) => v >= 0L && v <= 1L), Comprobar.IsTrue);
                // Corre en otro hilo, pero debe alcanzar a seguir a la cámara.
                Comprobar.Expect(watch.ElapsedMilliseconds, Comprobar.LessThan(400L));
                D.Print($"oleaje del casquete: {watch.ElapsedMilliseconds} ms");
            });
        });
    }
}
