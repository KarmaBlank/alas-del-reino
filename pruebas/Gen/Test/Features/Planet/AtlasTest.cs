// Traducido de test/features/planet/atlas_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Planet;

public static partial class AtlasTestLib
{

    /// <summary>`worldgen.md` §18: continentes y puntos de interés.</summary>
    public static void MainOf()
    {
        var config = new PlanetConfig(seed: 42L);
        WorldAtlas atlas = default;
        DartDuration buildTime = default;
        Comprobar.SetUpAll(() =>
        {
            var sw = new DartStopwatch();
            sw.Start();
            atlas = AtlasBuilder.Build(config);
            buildTime = sw.Elapsed;
            var kinds = new DartMap<LandmarkKind, long>();
            foreach (var l in atlas.Landmarks)
            {
                kinds[l.Kind] = (kinds.Get(l.Kind) ?? 0) + 1;
            }
            var sites = new DartMap<SiteKind, long>();
            foreach (var s in atlas.Sites)
            {
                sites[s.Kind] = (sites.Get(s.Kind) ?? 0) + 1;
            }
            D.Print(($"atlas: {buildTime.InMilliseconds} ms (un hilo), " + $"{atlas.Landmarks.Length} puntos {D.S(kinds)}, " + $"{atlas.Sites.Length} sitios {D.S(sites)}, " + $"continentes {D.S(D.Build(new DartList<string>(), l1_ =>
            {
                foreach (var c in atlas.Continents.Plates)
                {
                    l1_.Add(c.Character.EnumName);
                }
            }))}"));
        });
        Comprobar.Test("misma semilla, mismo atlas (byte a byte); otra semilla, otro", () =>
        {
            var again = AtlasBuilder.Build(config);
            Comprobar.Expect(again.Encode(), atlas.Encode());
            var other = AtlasBuilder.Build(config.CopyWith(seed: 7L));
            Comprobar.Expect(other.Encode(), Comprobar.IsNot(atlas.Encode()));
            // Y vuelve igual de la caché.
            var back = WorldAtlas.Decode(atlas.Encode(), config.Seed, config.Radius, atlas.Continents);
            Comprobar.Expect(back.Encode(), atlas.Encode());
        });
        Comprobar.Test("cada carácter aparece; el inicio no tiene mar abierto al lado", () =>
        {
            foreach (long seed in DartList<long>.Of(new long[] { 1L, 2L, 42L, 99L, 1234L }))
            {
                var c = new Continents(seed, startX: TerrainSampler.StartDirection.X, startY: TerrainSampler.StartDirection.Y, startZ: TerrainSampler.StartDirection.Z);
                var chars = D.Build(new DartList<ContinentCharacter>(), l2_ =>
                {
                    foreach (var p in c.Plates)
                    {
                        l2_.Add(p.Character);
                    }
                });
                foreach (var k in ContinentCharacter.Values)
                {
                    Comprobar.Expect(chars, Comprobar.Contains(k), reason: $"semilla {seed} sin {D.S(k)}");
                }
                Comprobar.Expect(chars.Where((ContinentCharacter k) => k == ContinentCharacter.Meadows), Comprobar.HasLength(1L));
                Comprobar.Expect(c.Plates[c.StartId].Character, ContinentCharacter.Meadows);
                foreach (var p in c.Plates)
                {
                    if (p.Character == ContinentCharacter.OpenSea)
                    {
                        Comprobar.Expect(c.Neighbors(p.Id, c.StartId), Comprobar.IsFalse, reason: $"semilla {seed}: mar abierto junto al inicio");
                    }
                }
                // La dirección de aparición está en el inicio.
                var s = TerrainSampler.StartDirection;
                Comprobar.Expect(c.ContinentAt(s.X, s.Y, s.Z).Id, c.StartId);
            }
        });
        Comprobar.Test("cantidades del spec y distancias mínimas", () =>
        {
            var mains = atlas.Landmarks.Where((Landmark l) => l.Parent < 0).ToList();
            Comprobar.Expect(mains.Length, Comprobar.InInclusiveRange(1000L, 3000L));
            foreach (var k in DartList<LandmarkKind>.Of(new LandmarkKind[]
            {
                LandmarkKind.Spire,
                LandmarkKind.Arch,
                LandmarkKind.Waterfall,
                LandmarkKind.FlagshipIsland,
                LandmarkKind.SeaStack,
                LandmarkKind.Canyon,
                LandmarkKind.MountainLake,
                LandmarkKind.Volcano,
            }))
            {
                Comprobar.Expect(atlas.Landmarks.Where((Landmark l) => l.Kind == k), Comprobar.IsNotEmpty, reason: $"falta {D.S(k)}");
            }
            double closest = DartDouble.Infinity;
            for (long i = 0; i < mains.Length; i++)
            {
                foreach (var o in atlas.LandmarksNear(mains[i].Direction, 600.0))
                {
                    if (o.Parent >= 0 || D.Identical(o, mains[i]))
                    {
                        continue;
                    }
                    closest = System.Math.Min(closest, atlas.Distance(mains[i].Direction, o.Direction));
                }
            }
            Comprobar.Expect(closest, Comprobar.GreaterThanOrEqualTo(AtlasBuilder.MinSpacing));
        });
        Comprobar.Test("desde lo alto se ve un punto de interés (≥ 98 %)", () =>
        {
            var sampler = new TerrainSampler(config);
            var grid = new SpatialHash(config.Radius);
            foreach (var l in atlas.Landmarks)
            {
                grid.Add(l.Id, l.X, l.Y, l.Z);
            }
            var rng = new DartRandom(5L);
            long land = 0;
            long seen = 0;
            while (land < 1500)
            {
                var d = Vector3.Create(rng.NextDouble() * 2L - 1L, rng.NextDouble() * 2L - 1L, rng.NextDouble() * 2L - 1L);
                if (d.Length2 < 0.01 || d.Length2 > 1L)
                {
                    continue;
                }
                d.Normalize();
                double h = sampler.GroundHeight(d.X, d.Y, d.Z);
                if (h <= 0L)
                {
                    continue;
                }
                land++;
                if (AtlasBuilder.Sees(d, h, atlas.Landmarks, grid, config.Radius))
                {
                    seen++;
                }
            }
            D.Print($"vista: {seen}/{land}");
            Comprobar.Expect((double)seen / land, Comprobar.GreaterThanOrEqualTo(0.98));
        });
        Comprobar.Test("sitios: 5–8 ciudades (una en el inicio), ≥ 2 ruinas por continente", () =>
        {
            var cities = atlas.Sites.Where((Site s) => (s.Kind == SiteKind.Settlement) && (s.Radius == 200)).ToList();
            Comprobar.Expect(cities.Length, Comprobar.InInclusiveRange(5L, 8L));
            long start = atlas.Continents.StartId;
            Comprobar.Expect(cities.Any((Site s) => atlas.ContinentAt(s.Direction).Id == start), Comprobar.IsTrue);
            foreach (var c in atlas.Continents.Plates)
            {
                if (c.Character == ContinentCharacter.OpenSea)
                {
                    continue;
                }
                var ruins = atlas.Sites.Where((Site s) => (s.Kind == SiteKind.Ruin) && (atlas.ContinentAt(s.Direction).Id == c.Id));
                Comprobar.Expect(ruins.Length, Comprobar.GreaterThanOrEqualTo(2L), reason: c.Name);
            }
        });
        Comprobar.Test("consultas: lo que devuelven está dentro del radio y ordenado", () =>
        {
            var l = atlas.Landmarks[D.DivInt(atlas.Landmarks.Length, 2)];
            var near = atlas.LandmarksNear(l.Direction, 2000.0);
            Comprobar.Expect(((Landmark)(object)near.First), Comprobar.Same(l));
            foreach (var o in near)
            {
                Comprobar.Expect(atlas.Distance(o.Direction, l.Direction), Comprobar.LessThanOrEqualTo(2000L));
            }
            Comprobar.Expect(atlas.NearestLandmark(l.Direction), Comprobar.Same(l));
            var sites = atlas.SitesNear(l.Direction, 3000.0);
            foreach (var s in sites)
            {
                Comprobar.Expect(atlas.Distance(s.Direction, l.Direction), Comprobar.LessThanOrEqualTo(3000L));
            }
        });
        Comprobar.Test("el terreno sigue los puntos de interés", () =>
        {
            var sampler = new TerrainSampler(config.WithAtlas(atlas));
            var bare = new TerrainSampler(config);
            double hOf(TerrainSampler s, Anchor a)
            {
                return s.Elevation(a.X, a.Y, a.Z) * config.MaxElevation;
            }
            // Una aguja sube sobre el pico.
            var spire = atlas.Landmarks.FirstWhere((Landmark l) => l.Kind == LandmarkKind.Spire);
            var top = ((Anchor)(object)spire.Anchors.First);
            Comprobar.Expect(hOf(sampler, top), Comprobar.GreaterThan(hOf(bare, top) + 15L));
            // Un lago de montaña es agua a su nivel, por encima del mar.
            var lake = atlas.Landmarks.FirstWhere((Landmark l) => (l.Kind == LandmarkKind.MountainLake) && l.Parent < 0);
            Comprobar.Expect(sampler.LakeLevel(lake.X, lake.Y, lake.Z), lake.A);
            Comprobar.Expect(sampler.Elevation(lake.X, lake.Y, lake.Z) * config.MaxElevation, Comprobar.LessThan(lake.A));
            Comprobar.Expect(lake.A, Comprobar.GreaterThan(0L));
            // Todo el borde queda sobre el nivel (el agua no se derrama), salvo la
            // salida de la cascada, que queda justo a nivel.
            var n = lake.Direction;
            Vector3 helper = (System.Math.Abs(n.Y) < 0.9) ? Vector3.Create(0.0, 1.0, 0.0) : Vector3.Create(1.0, 0.0, 0.0);
            var e1 = n.Cross(helper);
            e1.Normalize();
            var e2 = n.Cross(e1);
            e2.Normalize();
            for (long k = 0; k < 24; k++)
            {
                double ang = (k * System.Math.PI) / 12L;
                var d = (n + (((e1 * System.Math.Cos(ang)) + (e2 * System.Math.Sin(ang))) * ((lake.Radius * 0.95) / config.Radius)));
                d.Normalize();
                double h = sampler.Elevation(d.X, d.Y, d.Z) * config.MaxElevation;
                Comprobar.Expect(h, Comprobar.GreaterThan(lake.A - 0.5), reason: $"borde {k}");
            }
            // Un cañón baja el terreno.
            var canyon = atlas.Landmarks.FirstWhere((Landmark l) => l.Kind == LandmarkKind.Canyon);
            var floor = ((Anchor)(object)canyon.Anchors.First);
            Comprobar.Expect(hOf(sampler, floor), Comprobar.LessThan(hOf(bare, floor) - 10L));
        });
        Comprobar.Test("rendimiento: muestra ≤ 15 µs y consultas ≤ 20 µs", () =>
        {
            var sampler = new TerrainSampler(config.WithAtlas(atlas));
            var rng = new DartRandom(3L);
            var dirs = D.Build(new DartList<Vector3>(), l3_ =>
            {
                for (long i = 0; i < 20000; i++)
                {
                    l3_.Add((D.Also(Vector3.Create(rng.NextDouble() - 0.5, rng.NextDouble() - 0.5, rng.NextDouble() - 0.5), o4_ => { o4_.Normalize(); })));
                }
            });
            // El mejor de tres: con otros tests corriendo en paralelo, una sola
            // medida sale inflada.
            double best(System.Action run, long n)
            {
                double b = DartDouble.Infinity;
                for (long k = 0; k < 3; k++)
                {
                    var sw = new DartStopwatch();
                    sw.Start();
                    run();
                    b = System.Math.Min(b, (double)sw.ElapsedMicroseconds / n);
                }
                return b;
            }
            double perSample = best(() =>
            {
                foreach (var d in dirs)
                {
                    sampler.Sample(d.X, d.Y, d.Z);
                }
            }, dirs.Length);
            var bare = new TerrainSampler(config);
            double perBare = best(() =>
            {
                foreach (var d in dirs)
                {
                    bare.Sample(d.X, d.Y, d.Z);
                }
            }, dirs.Length);
            var queries = dirs.Take(2000L).ToList();
            double perQuery = best(() =>
            {
                foreach (var d in queries)
                {
                    atlas.LandmarksNear(d, 3000.0);
                }
            }, queries.Length);
            double perSmall = best(() =>
            {
                foreach (var d in queries)
                {
                    atlas.LandmarksNear(d, 1000.0);
                }
            }, queries.Length);
            D.Print(($"muestra {D.ToStringAsFixed(perSample, 1L)} µs " + $"(sin atlas {D.ToStringAsFixed(perBare, 1L)} µs), " + $"consulta {D.ToStringAsFixed(perQuery, 1L)} µs (3000 u), " + $"{D.ToStringAsFixed(perSmall, 1L)} µs (1000 u)"));
            // ≤ 15 µs en una PC libre (medido 5–7 µs). Con la PC ocupada por otros
            // tests todo se infla: entonces se pide que el atlas no cueste más de
            // un 60 % sobre la misma muestra sin él.
            Comprobar.Expect(perSample < 15L || perSample < perBare * 1.6, Comprobar.IsTrue, reason: $"muestra {D.S(perSample)} µs, sin atlas {D.S(perBare)} µs");
            Comprobar.Expect(perQuery, Comprobar.LessThan(20L));
        });
        Comprobar.Test("mallas: caras hacia afuera, cascada sin subir, arcos con choque", () =>
        {
            var sampler = new TerrainSampler(config.WithAtlas(atlas));
            var builder = new LandmarkMeshBuilder(sampler);
            Landmark first(LandmarkKind k)
            {
                return atlas.Landmarks.FirstWhere((Landmark l) => l.Kind == k);
            }
            foreach (var k in DartList<LandmarkKind>.Of(new LandmarkKind[] { LandmarkKind.Arch, LandmarkKind.MountainLake }))
            {
                var m = ((LandmarkMesh)(object)builder.Build(first(k)).Single);
                float[] p2 = m.Positions;
                float[] n = m.Normals;
                uint[] idx = m.Indices;
                long outward = 0;
                for (long t = 0; t < idx.Length; t += 3L)
                {
                    Vector3 v(long i)
                    {
                        return Vector3.Create((double)p2[i * 3], (double)p2[i * 3 + 1], (double)p2[i * 3 + 2]);
                    }
                    var a = v((long)idx[t]);
                    var b = v((long)idx[t + 1]);
                    var c = v((long)idx[t + 2]);
                    var face = (b - a).Cross(c - a);
                    long i0 = (long)idx[t];
                    var normal = Vector3.Create((double)n[i0 * 3], (double)n[i0 * 3 + 1], (double)n[i0 * 3 + 2]);
                    if (face.Dot(normal) > 0L)
                    {
                        outward++;
                    }
                }
                Comprobar.Expect(outward / ((double)idx.Length / 3), Comprobar.GreaterThan(0.9), reason: $"{D.S(k)}");
            }
            var arch = ((LandmarkMesh)(object)builder.Build(first(LandmarkKind.Arch)).Single);
            Comprobar.Expect(arch.Obstacles.Length, Comprobar.GreaterThan(0L));
            var fall = ((LandmarkMesh)(object)builder.Build(first(LandmarkKind.Waterfall)).Single);
            // La cinta (fila central, cada 3 vértices) nunca sube al bajar.
            float[] p = fall.Positions;
            double last = DartDouble.Infinity;
            long rows = D.DivInt(((D.DivInt(fall.Uvs.Length, 2)) - 12), 3);
            for (long r = 0; r < rows; r++)
            {
                long i = r * 3 + 1;
                double h = Vector3.Create((double)p[i * 3], (double)p[i * 3 + 1], (double)p[i * 3 + 2]).Length - config.Radius;
                Comprobar.Expect(h, Comprobar.LessThanOrEqualTo(last + 0.5));
                last = h;
            }
        });
        Comprobar.Test("copiar la config con atlas a un isolate cuesta < 0,2 ms", async () =>
        {
            var full = config.WithAtlas(atlas);
            // Lo que paga el hilo principal en cada Isolate.run es copiar lo
            // capturado: send() copia el mensaje en el acto.
            var port = new DartReceivePort();
            double best = DartDouble.Infinity;
            for (long i = 0; i < 20; i++)
            {
                var sw = new DartStopwatch();
                sw.Start();
                port.SendPort.Send(full);
                best = System.Math.Min(best, (double)sw.ElapsedMicroseconds);
            }
            port.Close();
            D.Print(($"copiar config con atlas: {D.S(best)} µs, " + $"{D.DivInt(atlas.Encode().LengthInBytes, 1024)} KB"));
            Comprobar.Expect(best, Comprobar.LessThan(200L));
            // Y el atlas copiado da el mismo terreno que el original.
            var probe = D.Build(new DartList<Vector3>(), l5_ =>
            {
                foreach (var l in atlas.Landmarks.Take(60L))
                {
                    l5_.Add(l.Direction);
                }
            });
            double sum(PlanetConfig c, DartList<Vector3> ds)
            {
                var sampler = new TerrainSampler(c);
                double t = 0.0;
                foreach (var d in ds)
                {
                    t += sampler.Elevation(d.X, d.Y, d.Z) + (c.Atlas.LakeLevel(d.X, d.Y, d.Z) ?? 0L) + c.Atlas.LandmarksNear(d, 2000.0).Length;
                }
                return t;
            }
            double there = await DartIsolate.Run(() => sum(full, probe));
            Comprobar.Expect(there, sum(full, probe));
        });
        Comprobar.Test("mallas fusionadas: una por material, índices corridos", () =>
        {
            var sampler = new TerrainSampler(config.WithAtlas(atlas));
            var builder = new LandmarkMeshBuilder(sampler);
            var arches = D.Build(new DartList<LandmarkMesh>(), l6_ =>
            {
                foreach (var l in atlas.Landmarks.Where((Landmark l2) => l2.Kind == LandmarkKind.Arch).Take(3L))
                {
                    l6_.Add(((LandmarkMesh)(object)builder.Build(l).Single));
                }
            });
            var m = LandmarkMesh.Merge(LandmarkMesh.Arch, arches);
            long verts = 0;
            long idx = 0;
            foreach (var a in arches)
            {
                verts += D.DivInt(a.Positions.Length, 3);
                idx += a.Indices.Length;
            }
            Comprobar.Expect(m.Positions.Length, verts * 3);
            Comprobar.Expect(m.Colors.Length, verts * 4);
            Comprobar.Expect(m.Uvs.Length, verts * 2);
            Comprobar.Expect(m.Indices.Length, idx);
            Comprobar.Expect(D.Wide(m.Indices).Reduce(System.Math.Max), verts - 1);
            // La segunda pieza apunta a sus propios vértices, corridos.
            long n0 = D.DivInt(arches[0].Positions.Length, 3);
            Comprobar.Expect((long)m.Indices[arches[0].Indices.Length], (long)arches[1].Indices[0] + n0);
            Comprobar.Expect((double)m.Positions[n0 * 3], (double)arches[1].Positions[0]);
        });
        Comprobar.Test("nada queda liso como mesa: relieve mínimo en ventanas de 100 u", () =>
        {
            var sampler = new TerrainSampler(config.WithAtlas(atlas));
            double r = config.Radius;
            double hAt(Vector3 d)
            {
                return sampler.Elevation(d.X, d.Y, d.Z) * 200L;
            }
            bool wet(Vector3 d)
            {
                double h = hAt(d);
                double? lake = sampler.LakeLevel(d.X, d.Y, d.Z);
                return h <= 0.5 || ((lake is not null) && h < lake.Value + 0.5);
            }
            // Desviación de la altura en una ventana de 100 u (5 × 5 muestras cada
            // 25 u), quitando la pendiente media: lo que queda es el relieve.
            double? roughness(Vector3 d)
            {
                Vector3 helper = (System.Math.Abs(d.Y) < 0.9) ? Vector3.Create(0.0, 1.0, 0.0) : Vector3.Create(1.0, 0.0, 0.0);
                var e1 = d.Cross(helper);
                e1.Normalize();
                var e2 = d.Cross(e1);
                e2.Normalize();
                DartList<double> hs = new DartList<double>();
                for (long a = -2; a <= 2; a++)
                {
                    for (long b = -2; b <= 2; b++)
                    {
                        var p = (d + (((e1 * (a * 25.0)) + (e2 * (b * 25.0))) / r));
                        p.Normalize();
                        if (wet(p))
                        {
                            return null;
                        }
                        hs.Add(hAt(p));
                    }
                }
                double mean = hs.Reduce((double a, double b) => a + b) / 25L;
                double ga = 0.0;
                double gb = 0.0;
                long i = 0;
                for (long a = -2; a <= 2; a++)
                {
                    for (long b = -2; b <= 2; b++)
                    {
                        ga += a * hs[i];
                        gb += b * hs[i];
                        i++;
                    }
                }
                ga /= 50L;
                gb /= 50L;
                double res = 0.0;
                i = 0L;
                for (long a = -2; a <= 2; a++)
                {
                    for (long b = -2; b <= 2; b++)
                    {
                        double e = hs[i] - mean - ga * a - gb * b;
                        res += e * e;
                        i++;
                    }
                }
                return System.Math.Sqrt(res / 25L);
            }
            // Puntos comunes y encima de cada tipo de punto de interés.
            DartList<(string, Vector3)> points = new DartList<(string, Vector3)>();
            var rng = new DartRandom(11L);
            while (points.Length < 2000)
            {
                var d = Vector3.Create(rng.NextDouble() * 2L - 1L, rng.NextDouble() * 2L - 1L, rng.NextDouble() * 2L - 1L);
                if (d.Length2 < 0.01 || d.Length2 > 1L)
                {
                    continue;
                }
                points.Add(("común", D.Also(d, o7_ => { o7_.Normalize(); })));
            }
            Vector3 off(Landmark l, double dist)
            {
                var n = l.Direction;
                Vector3 helper = (System.Math.Abs(n.Y) < 0.9) ? Vector3.Create(0.0, 1.0, 0.0) : Vector3.Create(1.0, 0.0, 0.0);
                var e1 = n.Cross(helper);
                e1.Normalize();
                var o8_ = (n + (e1 * (dist / r)));
                o8_.Normalize();
                return o8_;
            }
            foreach (var l in atlas.Landmarks.Take(800L))
            {
                switch (l.Kind)
                {
                    case var c9_ when c9_ == LandmarkKind.FlagshipIsland:
                        points.Add(("cima de isla", l.Direction));
                        break;
                    case var c10_ when c10_ == LandmarkKind.Volcano:
                        points.Add(("ladera de volcán", off(l, l.Radius * 0.5)));
                        break;
                    case var c11_ when c11_ == LandmarkKind.Canyon:
                        var a = ((Anchor)(object)l.Anchors.First);
                        points.Add(("fondo de cañón", a.Direction));
                        break;
                    case var c12_ when c12_ == LandmarkKind.MountainLake && (l.C > 0L):
                        points.Add(("orilla de lago", off(l, l.Radius * 1.05 + WorldAtlas.LakeBlend(l) * 0.7)));
                        break;
                    case var c13_ when c13_ == LandmarkKind.Spire:
                        points.Add(("aguja", off(l, l.Radius * 0.5)));
                        break;
                    default:
                        break;
                }
            }
            var worst = new DartMap<string, double>();
            foreach (var it14_ in points)
            {
                var kind = it14_.Item1;
                var d = it14_.Item2;
                if (wet(d))
                {
                    continue;
                }
                double? v = roughness(d);
                if (v is null)
                {
                    continue;
                }
                worst[kind] = System.Math.Min(worst.Get(kind) ?? DartDouble.Infinity, v.Value);
            }
            D.Print($"relieve mínimo (u): {D.S(D.Build(new DartMap<string, string>(), l15_ =>
            {
                foreach (var e in worst.Entries)
                {
                    l15_[((string)(object)e.Key)] = D.ToStringAsFixed(D.R(e.Value), 2L);
                }
            }))}");
            foreach (var e in worst.Entries)
            {
                Comprobar.Expect(D.R(e.Value), Comprobar.GreaterThan(0.25), reason: ((string)(object)e.Key));
            }
        });
        // `worldgen.md` §13.5: el dueño vio una columna lisa de paredes verticales
        // en medio del pasto (un farallón). Ahora sale del agua, con talud.
        Comprobar.Test("farallones e islas: sin paredes verticales y rodeados de mar", () =>
        {
            var sampler = new TerrainSampler(config.WithAtlas(atlas));
            double r = config.Radius;
            var worst = new DartMap<LandmarkKind, DartList<double>>();
            foreach (var l in atlas.Landmarks)
            {
                if ((l.Kind != LandmarkKind.SeaStack) && (l.Kind != LandmarkKind.FlagshipIsland))
                {
                    continue;
                }
                var n = l.Direction;
                Vector3 helper = (System.Math.Abs(n.Y) < 0.9) ? Vector3.Create(0.0, 1.0, 0.0) : Vector3.Create(1.0, 0.0, 0.0);
                var e1 = n.Cross(helper);
                e1.Normalize();
                var e2 = n.Cross(e1);
                e2.Normalize();
                double steepest = 0.0;
                long dry = 0;
                for (long k = 0; k < 16; k++)
                {
                    double ang = (k * System.Math.PI) / 8L;
                    var ray = (e1 * System.Math.Cos(ang)) + (e2 * System.Math.Sin(ang));
                    double? prev = default;
                    for (double t = 0.0; t <= l.Radius * 1.5; t += 1L)
                    {
                        var p = (n + (ray * (t / r)));
                        p.Normalize();
                        double h = sampler.Elevation(p.X, p.Y, p.Z) * config.MaxElevation;
                        if (prev is not null)
                        {
                            steepest = System.Math.Max(steepest, System.Math.Abs((h - prev.Value)));
                        }
                        prev = h;
                    }
                    if (prev.Value > 1L)
                    {
                        dry++;
                    }
                }
                worst.PutIfAbsent(l.Kind, () => new DartList<double>()).Add(steepest);
                if (l.Kind == LandmarkKind.SeaStack)
                {
                    Comprobar.Expect(dry, Comprobar.LessThanOrEqualTo(4L), reason: "farallón en tierra");
                    Comprobar.Expect(l.A, Comprobar.LessThanOrEqualTo(l.Radius + 1e-9));
                }
            }
            foreach (var e in worst.Entries)
            {
                ((DartList<double>)(object)e.Value).Sort();
                double median = ((DartList<double>)(object)e.Value)[D.DivInt(((DartList<double>)(object)e.Value).Length, 2)];
                D.Print(($"pendiente {((LandmarkKind)(object)e.Key).EnumName}: mediana {D.ToStringAsFixed(median, 1L)}, " + $"máxima {D.ToStringAsFixed(D.R(((DartList<double>)(object)e.Value).Last), 1L)} ({((DartList<double>)(object)e.Value).Length})"));
                bool stack = ((LandmarkKind)(object)e.Key) == LandmarkKind.SeaStack;
                Comprobar.Expect(median, Comprobar.LessThan(stack ? 4.5 : 6.0), reason: ((LandmarkKind)(object)e.Key).EnumName);
                Comprobar.Expect(D.R(((DartList<double>)(object)e.Value).Last), Comprobar.LessThan(stack ? 8.0 : 9.0), reason: ((LandmarkKind)(object)e.Key).EnumName);
            }
        });
        // `worldgen.md` §13.3: el agua nunca flota (el dueño vio en el tráiler
        // un lago «flotando», como una losa con canto, 2026-12-10).
        Comprobar.Test("sin hoyos en los lagos: la física ve el agua donde se dibuja", () =>
        {
            // `worldgen.md` §13.3 (2026-12-13): el fondo bajo el mar caía al caso
            // del mar y el agua de la física quedaba 1–2 u bajo el disco.
            var sampler = new TerrainSampler(config.WithAtlas(atlas));
            var world = new PlanetFlightWorld(sampler);
            double r0 = config.Radius;
            long lakes = 0;
            DartList<string> bad = new DartList<string>();
            foreach (var l in atlas.Landmarks)
            {
                if (l.Kind != LandmarkKind.MountainLake)
                {
                    continue;
                }
                lakes++;
                var c = l.Direction.Normalized();
                Vector3 helper = (System.Math.Abs(c.Y) < 0.9) ? Vector3.Create(0.0, 1.0, 0.0) : Vector3.Create(1.0, 0.0, 0.0);
                var e1 = c.Cross(helper);
                e1.Normalize();
                var e2 = c.Cross(e1);
                e2.Normalize();
                long low = 0;
                long holes = 0;
                long jumps = 0;
                long n = D.Ceil((l.Radius * 2L));
                double lim = l.Radius * 0.99;
                for (long i = 0; i <= n; i++)
                {
                    double? prev = default;
                    for (long j = 0; j <= n; j++)
                    {
                        double u = (-l.Radius) + i;
                        double v = (-l.Radius) + j;
                        if (u * u + v * v > lim * lim)
                        {
                            prev = null;
                            continue;
                        }
                        var d = (c + (((e1 * u) + (e2 * v)) / r0));
                        d.Normalize();
                        double floor = sampler.Elevation(d.X, d.Y, d.Z) * config.MaxElevation;
                        double surf = world.SurfaceRadius(d) - r0;
                        if (floor <= 0L)
                        {
                            low++;
                        }
                        if (floor < l.A - 0.05 && System.Math.Abs((surf - l.A)) > 0.05)
                        {
                            holes++;
                        }
                        bool wet = world.IsWater(d);
                        if ((prev is not null) && wet && System.Math.Abs((surf - prev.Value)) > 0.3)
                        {
                            jumps++;
                        }
                        prev = wet ? (double?)(surf) : (double?)(null);
                    }
                }
                if (low + holes + jumps > 0 && bad.Length < 10)
                {
                    bad.Add(($"lago {atlas.Landmarks.IndexOf(l)}: fondo bajo el mar {low}, " + $"hoyos {holes}, saltos {jumps}"));
                }
            }
            Comprobar.Expect(lakes, Comprobar.GreaterThan(300L));
            Comprobar.Expect(bad, Comprobar.IsEmpty);
        }, timeout: new Timeout(new DartDuration(minutes: 3L)));
        Comprobar.Test("ningún lago flota: la orilla rodea el agua y sin escalones", () =>
        {
            var sampler = new TerrainSampler(config.WithAtlas(atlas));
            var bare = new TerrainSampler(config);
            double r0 = config.Radius;
            long lakes = 0;
            DartList<string> floating = new DartList<string>();
            DartList<string> walls = new DartList<string>();
            foreach (var l in atlas.Landmarks)
            {
                if (l.Kind != LandmarkKind.MountainLake)
                {
                    continue;
                }
                lakes++;
                var c = l.Direction.Normalized();
                Vector3 helper = (System.Math.Abs(c.Y) < 0.9) ? Vector3.Create(0.0, 1.0, 0.0) : Vector3.Create(1.0, 0.0, 0.0);
                var e1 = c.Cross(helper);
                e1.Normalize();
                var e2 = c.Cross(e1);
                e2.Normalize();
                Vector3 at(double ang, double dist)
                {
                    var o16_ = (c + (((e1 * System.Math.Cos(ang)) + (e2 * System.Math.Sin(ang))) * (dist / r0)));
                    o16_.Normalize();
                    return o16_;
                }
                double h(TerrainSampler s, Vector3 d)
                {
                    return s.Elevation(d.X, d.Y, d.Z) * config.MaxElevation;
                }
                // El borde del disco de agua (0,995 r) y la orilla hasta 1,05 r:
                // nunca bajo el nivel (el punto más bajo de la cuenca lo contiene).
                double low = DartDouble.Infinity;
                for (long k = 0; k < 120; k++)
                {
                    double a = ((double)k / 120) * 2L * System.Math.PI;
                    foreach (double f in DartList<double>.Unmodifiable(new double[] { 0.995, 1.0, 1.025, 1.05 }))
                    {
                        low = System.Math.Min(low, h(sampler, at(a, l.Radius * f)) - l.A);
                    }
                }
                if (low < 0L)
                {
                    floating.Add($"lago r={D.Round(l.Radius)}: {D.ToStringAsFixed(low, 2L)} u");
                }
                // Ninguna pared en la cuenca ni en su franja: el suelo no salta
                // más de 4,5 u por cada u (la guarda baja 4:1 hacia la poza de una
                // cascada; el terreno sin atlas puede ser más empinado).
                double far = l.Radius * 1.05 + WorldAtlas.LakeBlend(l);
                for (long k = 0; k < 24; k++)
                {
                    double a = ((double)k / 24) * 2L * System.Math.PI;
                    double prev = h(sampler, at(a, l.Radius * 0.8));
                    double prevBare = h(bare, at(a, l.Radius * 0.8));
                    for (double dd = l.Radius * 0.8 + 1L; dd < far; dd += 1L)
                    {
                        var d = at(a, dd);
                        double now = h(sampler, d);
                        double nowBare = h(bare, d);
                        double jump = System.Math.Abs((now - prev));
                        if (jump > System.Math.Max(4.5, System.Math.Abs((nowBare - prevBare)) * 1.5 + 1L))
                        {
                            walls.Add(($"lago r={D.Round(l.Radius)} a {D.ToStringAsFixed((dd / l.Radius), 2L)} r: " + $"{D.ToStringAsFixed(jump, 1L)} u"));
                        }
                        prev = now;
                        prevBare = nowBare;
                    }
                }
            }
            Comprobar.Expect(lakes, Comprobar.GreaterThan(300L));
            Comprobar.Expect(floating, Comprobar.IsEmpty);
            Comprobar.Expect(walls, Comprobar.IsEmpty);
        }, timeout: new Timeout(new DartDuration(minutes: 3L)));
    }
}
