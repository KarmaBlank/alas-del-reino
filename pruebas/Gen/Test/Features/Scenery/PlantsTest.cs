// Traducido de test/features/scenery/plants_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Scenery;

public static partial class PlantsTestLib
{

    /// <summary>
    /// Árboles, arbustos, impostores y reparto de la escenografía v2
    /// (`docs/specs/scenery_v2.md`).
    /// </summary>
    public static void MainOf()
    {
        var config = new PlanetConfig(seed: 42L);
        Comprobar.Group("plantas", () =>
        {
            var plants = D.Build(new DartMap<PlantKind, PlantVariant>(), l1_ =>
            {
                foreach (var k in PlantKind.Values)
                {
                    l1_[k] = PlantGeneratorLib.BuildPlant(k, config.Seed, 0L);
                }
            });
            Comprobar.Test("la misma semilla da la misma planta", () =>
            {
                var again = PlantGeneratorLib.BuildPlant(PlantKind.Oak, config.Seed, 0L);
                Comprobar.Expect(again.Lod0.Positions, plants[PlantKind.Oak].Lod0.Positions);
                Comprobar.Expect(again.Lod1.Indices, plants[PlantKind.Oak].Lod1.Indices);
                Comprobar.Expect(PlantGeneratorLib.BuildPlant(PlantKind.Oak, config.Seed, 1L).Lod0.Positions, Comprobar.IsNot(plants[PlantKind.Oak].Lod0.Positions));
            });
            Comprobar.Test("presupuesto de triángulos (§3)", () =>
            {
                foreach (var it2_ in plants.Entries)
                {
                    var k = it2_.Key;
                    var p = it2_.Value;
                    if (k.IsTree)
                    {
                        // Los facetados (vegetacion_matematica.md §3.16): el sauce, con
                        // sus tiras, es el que más lleva (2 854–3 258 en el LOD0).
                        Comprobar.Expect(p.Lod0.TriangleCount, Comprobar.LessThanOrEqualTo(9000L), reason: k.EnumName);
                        // El LOD1 facetado tiene más triángulos que el de tarjetas
                        // (sauce 619–648) pero pinta menos píxeles y sin recorte.
                        Comprobar.Expect(p.Lod1.TriangleCount, Comprobar.LessThanOrEqualTo((k == PlantKind.Pine) ? 400L : 700L), reason: k.EnumName);
                    }
                    else
                    {
                        // Las bayas suman unos 70; los domos de las masas, unos 150.
                        // §25: racimos tipo nube (≤ 700, como §24.3).
                        Comprobar.Expect(p.Lod0.TriangleCount, Comprobar.LessThanOrEqualTo(700L), reason: k.EnumName);
                        Comprobar.Expect(p.Lod1.TriangleCount, Comprobar.LessThanOrEqualTo(100L), reason: k.EnumName);
                    }
                    Comprobar.Expect(p.Lod0.TriangleCount, Comprobar.GreaterThan(p.Lod1.TriangleCount));
                }
            });
            Comprobar.Test("las hojas miran hacia afuera de la copa", () =>
            {
                foreach (var it3_ in plants.Entries)
                {
                    var k = it3_.Key;
                    var p = it3_.Value;
                    var m = p.Lod0;
                    long leaves = 0;
                    long @out = 0;
                    for (long i = 0; i < m.VertexCount; i++)
                    {
                        if (!PlantsTestLib._anyLeaf((double)m.Colors[i * 4 + 3]))
                        {
                            continue;
                        }
                        // Las faldas del pino y los domos (§18) tienen cara de abajo.
                        if (PlantsTestLib._solidLeaf(m, i))
                        {
                            continue;
                        }
                        leaves++;
                        var away = m.Position(i) - p.CrownCenter;
                        if (m.Normal(i).Dot(away) > 0L)
                        {
                            @out++;
                        }
                    }
                    // La mata seca es solo ramitas. Los árboles son facetados (§3.16
                    // de vegetacion_matematica.md, `facet_tree_test`): piezas cerradas.
                    if ((k == PlantKind.DryBush) || k.IsTree)
                    {
                        continue;
                    }
                    Comprobar.Expect(leaves, Comprobar.GreaterThan(0L), reason: k.EnumName);
                    Comprobar.Expect((double)@out / leaves, Comprobar.GreaterThan(0.75), reason: k.EnumName);
                }
            });
            Comprobar.Test("los árboles tienen tronco y ramas; las bayas, en su mata", () =>
            {
                foreach (var it4_ in plants.Entries)
                {
                    var k = it4_.Key;
                    var p = it4_.Value;
                    long bark = 0;
                    for (long i = 0; i < p.Lod0.VertexCount; i++)
                    {
                        if (System.Math.Abs(((double)p.Lod0.Colors[i * 4 + 3] - SurfaceMark.Bark)) < 0.01)
                        {
                            bark++;
                        }
                    }
                    // El pino WW: tronco cono de 6 caras (7 vértices).
                    if (k.IsTree)
                    {
                        Comprobar.Expect(bark, Comprobar.GreaterThan((k == PlantKind.Pine) ? 6L : 50L), reason: k.EnumName);
                    }
                    Comprobar.Expect(p.Berries, k == PlantKind.BerryBush, reason: k.EnumName);
                }
            });
            Comprobar.Test("la copa son racimos de doble cara, recortados con borde de hoja", () =>
            {
                foreach (var it5_ in plants.Entries)
                {
                    var k = it5_.Key;
                    var p = it5_.Value;
                    if (k == PlantKind.DryBush)
                    {
                        continue;
                    }
                    // Los árboles son facetados (§3.16 de vegetacion_matematica.md):
                    // piezas cerradas, no tarjetas gemelas.
                    if (k.IsTree)
                    {
                        continue;
                    }
                    var m = p.Lod0;
                    var faces = new DartSet<string>();
                    long leafTris = 0;
                    for (long t = 0; t < m.Indices.Length; t += 3L)
                    {
                        long a = (long)m.Indices[t];
                        long b = (long)m.Indices[t + 1];
                        long c = (long)m.Indices[t + 2];
                        if (!PlantsTestLib._anyLeaf((double)m.Colors[a * 4 + 3]))
                        {
                            continue;
                        }
                        if (PlantsTestLib._solidLeaf(m, a))
                        {
                            continue;
                        }
                        leafTris++;
                        faces.Add($"{a},{b},{c}");
                    }
                    Comprobar.Expect(leafTris, Comprobar.GreaterThan(0L), reason: k.EnumName);
                    // Cada triángulo de hoja tiene su gemelo al revés.
                    for (long t = 0; t < m.Indices.Length; t += 3L)
                    {
                        long a = (long)m.Indices[t];
                        long b = (long)m.Indices[t + 1];
                        long c = (long)m.Indices[t + 2];
                        if (!PlantsTestLib._anyLeaf((double)m.Colors[a * 4 + 3]))
                        {
                            continue;
                        }
                        if (PlantsTestLib._solidLeaf(m, a))
                        {
                            continue;
                        }
                        Comprobar.Expect(faces.Contains($"{a},{c},{b}") || faces.Contains($"{c},{b},{a}") || faces.Contains($"{b},{a},{c}"), Comprobar.IsTrue, reason: k.EnumName);
                    }
                }
            });
            Comprobar.Test("recortes de hojas: ni llenos ni vacíos, y variados", () =>
            {
                foreach (long shape in DartList<long>.Of(new long[] { LeafShape.Cluster, LeafShape.Needles, LeafShape.Frond }))
                {
                    DartList<double> fills = new DartList<double>();
                    for (long seed = 0; seed < MeshArraysLib2.LeafSeeds; seed++)
                    {
                        long kept = 0;
                        const long n = 40;
                        for (long j = 0; j < n; j++)
                        {
                            for (long i = 0; i < n; i++)
                            {
                                var (u, v) = MeshArraysLib2.LeafUv(((i + 0.5) / n) * 2L - 1L, ((j + 0.5) / n) * 2L - 1L, shape, seed);
                                if (MeshArraysLib2.LeafKeeps(u, v))
                                {
                                    kept++;
                                }
                            }
                        }
                        fills.Add((double)kept / (n * n));
                    }
                    foreach (double f in fills)
                    {
                        Comprobar.Expect(f, Comprobar.InInclusiveRange(0.2, 0.75), reason: $"forma {shape}");
                    }
                }
                // Las esquinas nunca: el borde de la tarjeta no se ve.
                Comprobar.Expect(MeshArraysLib2.LeafKeeps(0.99, 0.99), Comprobar.IsFalse);
                Comprobar.Expect(MeshArraysLib2.LeafKeeps(0.0, 0.0), Comprobar.IsTrue);
            });
            Comprobar.Test("las medidas baratas coinciden con la malla", () =>
            {
                foreach (var k in PlantKind.Values)
                {
                    (Vector3 CrownCenter, Vector3 CrownRadii, double Height, double TrunkRadius) m = PlantGeneratorLib.MeasurePlant(k, config.Seed, 0L);
                    var p = plants[k];
                    Comprobar.Expect(m.Height, Comprobar.CloseTo(p.Height, 1e-6), reason: k.EnumName);
                    Comprobar.Expect(m.TrunkRadius, Comprobar.CloseTo(p.TrunkRadius, 1e-6), reason: k.EnumName);
                    // La copa real de un árbol, cerca del alto de la especie (los
                    // racimos de hojas sobresalen algo).
                    if (!k.IsTree)
                    {
                        continue;
                    }
                    double top = 0.0;
                    for (long i = 0; i < p.Lod0.VertexCount; i++)
                    {
                        top = System.Math.Max(top, p.Lod0.Position(i).Y);
                    }
                    Comprobar.Expect(top, Comprobar.CloseTo(p.Height, p.Height * 0.25), reason: k.EnumName);
                }
            });
            Comprobar.Test("hoja ancha: la copa son 6–12 masas (§16.1)", () =>
            {
                foreach (var k in DartList<PlantKind>.Of(new PlantKind[]
                {
                    PlantKind.TallForest,
                    PlantKind.Oak,
                    PlantKind.Birch,
                    PlantKind.Willow,
                }))
                {
                    Comprobar.Expect(plants[k].Masses, Comprobar.InInclusiveRange(6L, 12L), reason: k.EnumName);
                }
            });
            // El pino del juego tiene los pisos del de frondas §3.11 (12–18),
            // facetados (§3.16).
            Comprobar.Test("pinos: sus pisos; la variante 1 más baja", () =>
            {
                var straight = PlantGeneratorLib.BuildPlant(PlantKind.Pine, config.Seed, 0L);
                var crooked = PlantGeneratorLib.BuildPlant(PlantKind.Pine, config.Seed, 1L);
                var tiers = Comprobar.InInclusiveRange(12L, 18L);
                Comprobar.Expect(straight.Tiers, tiers);
                Comprobar.Expect(crooked.Tiers, tiers);
                Comprobar.Expect(crooked.Height, Comprobar.LessThan(straight.Height));
                // Cuánto se corre del eje la punta del tronco.
                double offTop(PlantVariant p)
                {
                    double top = -1.0;
                    double off = 0.0;
                    var m = p.Lod0;
                    for (long i = 0; i < m.VertexCount; i++)
                    {
                        if (System.Math.Abs(((double)m.Colors[i * 4 + 3] - SurfaceMark.Bark)) > 0.01)
                        {
                            continue;
                        }
                        var q = m.Position(i);
                        if (q.Y > top)
                        {
                            top = q.Y;
                            off = System.Math.Sqrt(q.X * q.X + q.Z * q.Z);
                        }
                    }
                    return off;
                }
                // El pino WW es recto: ≤ 3°.
                Comprobar.Expect(offTop(crooked) / crooked.Height, Comprobar.LessThan(System.Math.Tan((3L * System.Math.PI) / 180L)));
            });
            Comprobar.Test("tronco caído: corteza, musgo y acostado (§16.3)", () =>
            {
                var p = plants[PlantKind.Log];
                long bark = 0;
                long moss = 0;
                for (long i = 0; i < p.Lod0.VertexCount; i++)
                {
                    double mark = (double)p.Lod0.Colors[i * 4 + 3];
                    if (System.Math.Abs((mark - SurfaceMark.Bark)) < 0.01)
                    {
                        bark++;
                    }
                    if (System.Math.Abs((mark - SurfaceMark.Leaves)) < 0.01)
                    {
                        moss++;
                    }
                }
                Comprobar.Expect(bark, Comprobar.GreaterThan(30L));
                Comprobar.Expect(moss, Comprobar.GreaterThan(0L));
                Comprobar.Expect(p.CrownRadii.X, Comprobar.GreaterThan(p.Height * 2L));
                Comprobar.Expect(p.Kind.IsTree, Comprobar.IsFalse);
            });
            Comprobar.Test("alturas: dosel de 9–14 u (§3), matas bajas", () =>
            {
                foreach (var it6_ in plants.Entries)
                {
                    var k = it6_.Key;
                    var p = it6_.Value;
                    if (k == PlantKind.TallForest)
                    {
                        Comprobar.Expect(p.Height, Comprobar.InInclusiveRange(9L, 14L));
                    }
                    if (!k.IsTree)
                    {
                        Comprobar.Expect(p.Height, Comprobar.LessThan(2.5), reason: k.EnumName);
                    }
                }
            });
        });
        Comprobar.Group("impostores", () =>
        {
            Comprobar.Test("cada vista se reconoce desde su dirección", () =>
            {
                for (long f = 0; f < ImpostorBakerLib.ImpostorFrames; f++)
                {
                    Comprobar.Expect(ImpostorBakerLib.ImpostorFrameFor(ImpostorBakerLib.ImpostorViewDir(f)), f);
                }
                // Casi desde arriba: la vista de arriba.
                Comprobar.Expect(ImpostorBakerLib.ImpostorFrameFor(Vector3.Create(0.1, 1.0, 0.0)), ImpostorBakerLib.ImpostorFrames - 1);
            });
            Comprobar.Test("los ejes de cada vista: de mano derecha y mirando a la cámara", () =>
            {
                for (long f = 0; f < ImpostorBakerLib.ImpostorFrames; f++)
                {
                    var d = ImpostorBakerLib.ImpostorViewDir(f);
                    var (right, up) = ImpostorBakerLib.ImpostorAxes(d);
                    Comprobar.Expect(System.Math.Abs(right.Dot(up)), Comprobar.LessThan(1e-6));
                    Comprobar.Expect(right.Cross(up).Dot(d), Comprobar.CloseTo(1L, 1e-6));
                }
            });
            Comprobar.Test("todas las vistas pintan la planta, con normales hacia la vista", () =>
            {
                var oak = PlantGeneratorLib.BuildPlant(PlantKind.Oak, config.Seed, 0L);
                var atlas = ImpostorBakerLib.BakeImpostors(DartList<PlantVariant>.Of(new PlantVariant[] { oak }), frame: 24L);
                Comprobar.Expect(atlas.Tiles, Comprobar.HasLength(1L));
                for (long f = 0; f < ImpostorBakerLib.ImpostorFrames; f++)
                {
                    var d = ImpostorBakerLib.ImpostorViewDir(f);
                    long fx = (D.Mod(f, ImpostorBakerLib.ImpostorFramesPerSide)) * atlas.Frame;
                    long fy = (D.DivInt(f, ImpostorBakerLib.ImpostorFramesPerSide)) * atlas.Frame;
                    long covered = 0;
                    double facing = 0.0;
                    for (long y = 0; y < atlas.Frame; y++)
                    {
                        for (long x = 0; x < atlas.Frame; x++)
                        {
                            long q = ((fy + y) * atlas.Width + fx + x) * 4;
                            if ((long)atlas.Color[q + 3] < 128)
                            {
                                continue;
                            }
                            covered++;
                            var n = Vector3.Create(((double)(long)atlas.Normal[q] / 255) * 2L - 1L, ((double)(long)atlas.Normal[q + 1] / 255) * 2L - 1L, ((double)(long)atlas.Normal[q + 2] / 255) * 2L - 1L);
                            facing += n.Dot(d);
                        }
                    }
                    long area = atlas.Frame * atlas.Frame;
                    Comprobar.Expect(covered, Comprobar.GreaterThan(area * 0.15), reason: $"vista {f}");
                    // El roble de planos (§26.5) lleva en cada plano la luz de su masa
                    // mezclada con la de la copa: de costado, del lado de las masas
                    // de atrás, las normales miran más arriba que a la vista (0,12–
                    // 0,2), igual que en la malla. Que miren hacia la vista, no atrás.
                    Comprobar.Expect(facing / covered, Comprobar.GreaterThan((System.Math.Abs(d.Y) < 0.1) ? 0.1 : 0.3), reason: $"vista {f}: {D.S(facing / covered)}");
                }
            });
            Comprobar.Test("la copa es una masa: sin huecos sueltos rodeados de hojas", () =>
            {
                // De lejos un hueco de un píxel en la copa se veía como puntitos.
                var oak = PlantGeneratorLib.BuildPlant(PlantKind.Oak, config.Seed, 0L);
                var atlas = ImpostorBakerLib.BakeImpostors(DartList<PlantVariant>.Of(new PlantVariant[] { oak }), frame: 64L);
                bool solid(long x, long y)
                {
                    return (long)atlas.Color[(y * atlas.Width + x) * 4 + 3] >= 128;
                }
                for (long f = 0; f < ImpostorBakerLib.ImpostorFrames; f++)
                {
                    long fx = (D.Mod(f, ImpostorBakerLib.ImpostorFramesPerSide)) * atlas.Frame;
                    long fy = (D.DivInt(f, ImpostorBakerLib.ImpostorFramesPerSide)) * atlas.Frame;
                    long pinholes = 0;
                    for (long y = 1; y < atlas.Frame - 1; y++)
                    {
                        for (long x = 1; x < atlas.Frame - 1; x++)
                        {
                            if (solid(fx + x, fy + y))
                            {
                                continue;
                            }
                            long around = 0;
                            for (long j = -1; j <= 1; j++)
                            {
                                for (long i = -1; i <= 1; i++)
                                {
                                    if (((i != 0) || (j != 0)) && solid(fx + x + i, fy + y + j))
                                    {
                                        around++;
                                    }
                                }
                            }
                            if (around >= 7)
                            {
                                pinholes++;
                            }
                        }
                    }
                    Comprobar.Expect(pinholes, 0L, reason: $"vista {f}");
                }
            });
        });
        Comprobar.Group("reparto", () =>
        {
            var sampler = new TerrainSampler(config);
            long level = SceneryObjectsLib.SceneryPatchLevel(config);
            var measures = SceneryPlacementLib.MeasureAllPlants(config.Seed);
            DartList<PatchKey> find(System.Func<Biome, bool> wanted, long count)
            {
                var rng = new DartRandom(7L);
                long n = D.Shl(1L, level);
                DartList<PatchKey> @out = new DartList<PatchKey>();
                for (long i = 0; i < 20000 && @out.Length < count; i++)
                {
                    var k = new PatchKey(rng.NextInt(6L), level, rng.NextInt(n), rng.NextInt(n));
                    var d = k.CenterDirection;
                    if (wanted(sampler.Sample(d.X, d.Y, d.Z).Biome))
                    {
                        @out.Add(k);
                    }
                }
                return @out;
            }
            double area(PatchKey k)
            {
                var a = k.Direction(k.U0, k.V0).Normalized();
                var b = k.Direction(k.U0 + k.Size, k.V0).Normalized();
                var c = k.Direction(k.U0, k.V0 + k.Size).Normalized();
                return (b - a).Length * (c - a).Length * config.Radius * config.Radius;
            }
            Comprobar.Test("el mismo parche da siempre lo mismo", () =>
            {
                var k = ((PatchKey)(object)find((Biome b2) => b2 == Biome.Forest, 1L).Single);
                var a = SceneryPlacementLib.PlaceScenery(sampler, k, near: true, measures: measures);
                var b = SceneryPlacementLib.PlaceScenery(sampler, k, near: true, measures: measures);
                Comprobar.Expect(b.Plants, a.Plants);
                Comprobar.Expect(b.PlantIds, a.PlantIds);
                Comprobar.Expect(b.Understory, a.Understory);
                Comprobar.Expect(b.Obstacles, a.Obstacles);
                // Lejos: el mismo dosel, sin sotobosque ni formas sólidas.
                var far = SceneryPlacementLib.PlaceScenery(sampler, k, near: false, measures: measures);
                Comprobar.Expect(far.Plants, a.Plants);
                Comprobar.Expect(far.Rocks, a.Rocks);
                Comprobar.Expect(far.UnderstoryCount, 0L);
                Comprobar.Expect(far.Obstacles, Comprobar.IsEmpty);
            });
            Comprobar.Test("hay bosque cerrado (≥ 0,03 árboles por u²) y sotobosque", () =>
            {
                double best = 0.0;
                long under = 0;
                foreach (var k in find((Biome b) => b == Biome.Forest, 12L))
                {
                    var p = SceneryPlacementLib.PlaceScenery(sampler, k, near: true, measures: measures);
                    best = System.Math.Max(best, p.PlantCount / area(k));
                    under += p.UnderstoryCount;
                }
                Comprobar.Expect(best, Comprobar.GreaterThanOrEqualTo(0.03));
                Comprobar.Expect(under, Comprobar.GreaterThan(0L));
            });
            Comprobar.Test("el bosque trae troncos caídos, con su forma sólida (§16.3)", () =>
            {
                long logs = 0;
                foreach (var k in find((Biome b) => b == Biome.Forest, 12L))
                {
                    var p = SceneryPlacementLib.PlaceScenery(sampler, k, near: true, measures: measures);
                    var ids = p.UnderstoryIds.ToSet();
                    for (long i = 0; i < p.UnderstoryCount; i++)
                    {
                        long proto = D.Round((double)p.Understory[i * SceneryRecordsLib.RecordStride + 28]);
                        if (PlantGeneratorLib.PlantKindOf(proto) != PlantKind.Log)
                        {
                            continue;
                        }
                        logs++;
                        Comprobar.Expect(p.ObstacleIds, Comprobar.Contains(p.UnderstoryIds[i]));
                    }
                    Comprobar.Expect(ids, Comprobar.HasLength(p.UnderstoryCount));
                }
                Comprobar.Expect(logs, Comprobar.GreaterThan(0L));
            });
            Comprobar.Test("ids únicos y de su parche; registros válidos", () =>
            {
                foreach (var k in find((Biome b) => (b == Biome.Forest) || (b == Biome.Hills), 4L))
                {
                    var p = SceneryPlacementLib.PlaceScenery(sampler, k, near: true, measures: measures);
                    var ids = D.Build(new DartList<long>(), l7_ =>
                    {
                        l7_.AddAll(p.PlantIds);
                        l7_.AddAll(p.UnderstoryIds);
                        l7_.AddAll(p.RockIds);
                    });
                    Comprobar.Expect(ids.ToSet(), Comprobar.HasLength(ids.Length));
                    foreach (long id in ids)
                    {
                        Comprobar.Expect(SceneryRecordsLib.SceneryPatchOf(id, level), k);
                    }
                    for (long o = 0; o < p.Plants.Length; o += SceneryRecordsLib.RecordStride)
                    {
                        var m = Matrix4.FromList(D.Wide(p.Plants.Sublist(o, o + 16)));
                        Comprobar.Expect(m.Determinant(), Comprobar.GreaterThan(0L));
                        Comprobar.Expect(SceneryRecordsLib.BaseOf(p.Plants, o).Length, Comprobar.GreaterThan(config.Radius));
                        long proto = SceneryRecordsLib.PrototypeOf(p.Plants, o);
                        Comprobar.Expect(PlantGeneratorLib.PlantKindOf(proto).IsTree, Comprobar.IsTrue);
                        Comprobar.Expect((double)p.Plants[o + 18], SceneryPlacementLib.TreeOutEnd);
                    }
                    for (long o = 0; o < p.Understory.Length; o += SceneryRecordsLib.RecordStride)
                    {
                        long proto = SceneryRecordsLib.PrototypeOf(p.Understory, o);
                        Comprobar.Expect(PlantGeneratorLib.PlantKindOf(proto).IsTree, Comprobar.IsFalse);
                    }
                    Comprobar.Expect(p.ObstacleIds.Length * Obstacle.Stride, p.Obstacles.Length);
                }
            });
            Comprobar.Test("nada bajo el agua", () =>
            {
                foreach (var k in find((Biome b) => b == Biome.DeepSea, 3L))
                {
                    var p = SceneryPlacementLib.PlaceScenery(sampler, k, near: true, measures: measures);
                    Comprobar.Expect(p.PlantCount + p.RockCount + p.UnderstoryCount, 0L);
                }
            });
            Comprobar.Test("sceneryObjects: lo mismo que el reparto, legible", () =>
            {
                var k = ((PatchKey)(object)find((Biome b) => b == Biome.Forest, 1L).Single);
                var p = SceneryPlacementLib.PlaceScenery(sampler, k, near: true, measures: measures);
                var objects = SceneryObjectsLib.SceneryObjects(sampler, k, measures: measures);
                Comprobar.Expect(objects, Comprobar.HasLength(p.PlantCount + p.UnderstoryCount + p.RockCount));
                var trees = objects.Where((SceneryObject o) => o.Kind == SceneryObjectKind.Tree);
                Comprobar.Expect(trees.Map((SceneryObject o) => o.Id), p.PlantIds);
                foreach (var t in trees)
                {
                    Comprobar.Expect(t.Species.IsTree, Comprobar.IsTrue);
                    Comprobar.Expect(t.Height, Comprobar.GreaterThan(2L));
                    Comprobar.Expect(t.TrunkRadius, Comprobar.GreaterThan(0L));
                    Comprobar.Expect(t.Up.Dot(t.Base.Normalized()), Comprobar.GreaterThan(0.95));
                }
                foreach (var o in objects.Where((SceneryObject o2) => o2.Kind == SceneryObjectKind.Rock))
                {
                    Comprobar.Expect(o.Species, Comprobar.IsNull);
                }
            });
        });
        Comprobar.Group("look de la referencia (§17)", () =>
        {
            bool keeps(long shape, double x, double y)
            {
                var (u, v) = MeshArraysLib2.LeafUv(x, y, shape, 3L);
                return MeshArraysLib2.LeafKeeps(u, v);
            }
            Comprobar.Test("abanico de pino: angosto en la base, ancho afuera y dentado", () =>
            {
                double width(double x)
                {
                    double w = 0.0;
                    for (double y = 0.0; y < 1L; y += 0.01)
                    {
                        if (keeps(LeafShape.Fan, x, y))
                        {
                            w = y;
                        }
                    }
                    return w;
                }
                Comprobar.Expect(width(-0.95), Comprobar.LessThan(0.4));
                Comprobar.Expect(width(0.2), Comprobar.GreaterThan(0.45));
                // Dientes: el ancho sube y cae a saltos a lo largo de la pluma.
                long drops = 0;
                double last = width(-0.6);
                for (double x = -0.58; x < 0.6; x += 0.02)
                {
                    double w = width(x);
                    if (w < last - 0.08)
                    {
                        drops++;
                    }
                    last = w;
                }
                Comprobar.Expect(drops, Comprobar.GreaterThanOrEqualTo(3L));
            });
            Comprobar.Test("racimo: hojas en punta alrededor (no un círculo)", () =>
            {
                double minR = 9.0;
                double maxR = 0.0;
                for (long k = 0; k < 360; k++)
                {
                    double a = (k * System.Math.PI) / 180L;
                    double r = 0.0;
                    while (r < 1.2 && keeps(LeafShape.Cluster, r * System.Math.Cos(a), r * System.Math.Sin(a)))
                    {
                        r += 0.01;
                    }
                    minR = System.Math.Min(minR, r);
                    maxR = System.Math.Max(maxR, r);
                }
                Comprobar.Expect(maxR - minR, Comprobar.GreaterThan(0.25));
            });
            Comprobar.Test("verde vivo y tronco marrón rojizo", () =>
            {
                foreach (var k in DartList<PlantKind>.Of(new PlantKind[] { PlantKind.Oak, PlantKind.TallForest, PlantKind.Pine }))
                {
                    var m = PlantGeneratorLib.BuildPlant(k, config.Seed, 0L).Lod0;
                    double g = 0.0;
                    double r = 0.0;
                    long leaves = 0;
                    double br = 0.0;
                    double bg = 0.0;
                    long barks = 0;
                    for (long i = 0; i < m.VertexCount; i++)
                    {
                        double mark = (double)m.Colors[i * 4 + 3];
                        if (System.Math.Abs((mark - SurfaceMark.Leaves)) < 0.01 || System.Math.Abs((mark - SurfaceMark.FacetLeaves)) < 0.001)
                        {
                            r += (double)m.Colors[i * 4];
                            g += (double)m.Colors[i * 4 + 1];
                            leaves++;
                        }
                        else if (System.Math.Abs((mark - SurfaceMark.CardLeaves)) < 0.01)
                        {
                            // Roble (§26.5): el color es el del vértice por el del atlas.
                            var (ar, ag) = PlantsTestLib._atlasMean();
                            r += (double)m.Colors[i * 4] * ar;
                            g += (double)m.Colors[i * 4 + 1] * ag;
                            leaves++;
                        }
                        else if (System.Math.Abs((mark - SurfaceMark.Bark)) < 0.01)
                        {
                            br += (double)m.Colors[i * 4];
                            bg += (double)m.Colors[i * 4 + 1];
                            barks++;
                        }
                    }
                    // El verde manda sobre el rojo (nada de oliva amarillento). El
                    // pino (§25, la foto del dueño): verde grisáceo apagado y tronco
                    // gris pardo, no rojizo.
                    bool pine = k == PlantKind.Pine;
                    // El roble de §26.5 (aprobado por el dueño): lima arriba al sol,
                    // así que algo más de rojo (verde ≥ 1,4 × rojo), y tronco marrón
                    // cálido, no tan rojizo como el de §17.
                    bool oak = k == PlantKind.Oak;
                    Comprobar.Expect(g / leaves, Comprobar.GreaterThan((((pine || oak) ? 1.4 : 2.5) * r) / leaves), reason: k.EnumName);
                    Comprobar.Expect(br / barks, Comprobar.GreaterThan(((pine ? 1.1 : oak ? 1.4 : 2.0) * bg) / barks), reason: k.EnumName);
                    if (pine)
                    {
                        Comprobar.Expect(br / barks, Comprobar.LessThan((1.6 * bg) / barks), reason: k.EnumName);
                    }
                }
            });
            Comprobar.Test("los pinos llevan placas facetadas, no tarjetas (§3.16)", () =>
            {
                var p = PlantGeneratorLib.BuildPlant(PlantKind.Pine, config.Seed, 0L);
                foreach (var m in DartList<MeshArraysOfMeshArrays>.Of(new MeshArraysOfMeshArrays[] { p.Lod0, p.Lod1 }))
                {
                    long plates = 0;
                    for (long i = 0; i < m.VertexCount; i++)
                    {
                        double a = (double)m.Colors[i * 4 + 3];
                        Comprobar.Expect(SurfaceMark.IsCard(a), Comprobar.IsFalse);
                        if (System.Math.Abs((a - SurfaceMark.FacetLeaves)) < 0.001)
                        {
                            plates++;
                        }
                    }
                    Comprobar.Expect(plates, Comprobar.GreaterThan((m == p.Lod0) ? 600L : 150L));
                }
            });
        });
        Comprobar.Group("pisos y domos (§18)", () =>
        {
            Comprobar.Test("el pino: placas con cara de arriba clara y de abajo hacia el suelo (§3.16)", () =>
            {
                var p = PlantGeneratorLib.BuildPlant(PlantKind.Pine, config.Seed, 0L);
                foreach (var m in DartList<MeshArraysOfMeshArrays>.Of(new MeshArraysOfMeshArrays[] { p.Lod0, p.Lod1 }))
                {
                    long up = 0;
                    long down = 0;
                    double light = 0.0;
                    double dark = 0.0;
                    for (long i = 0; i < m.VertexCount; i++)
                    {
                        if (System.Math.Abs(((double)m.Colors[i * 4 + 3] - SurfaceMark.FacetLeaves)) > 0.001)
                        {
                            continue;
                        }
                        double l = (double)m.Colors[i * 4] + (double)m.Colors[i * 4 + 1] + (double)m.Colors[i * 4 + 2];
                        if (m.Normal(i).Y > 0.3)
                        {
                            up++;
                            light += l;
                        }
                        if (m.Normal(i).Y < (-0.3))
                        {
                            down++;
                            dark += l;
                        }
                    }
                    // Vértices compartidos por placa (§3.16): la mayoría mira arriba o
                    // de lado; los de abajo son pocos, pero oscuros.
                    Comprobar.Expect(up, Comprobar.GreaterThan(40L));
                    // De lejos (LOD1), la placa es un antiprisma de tapas planas.
                    if (m == p.Lod1)
                    {
                        continue;
                    }
                    Comprobar.Expect(down, Comprobar.GreaterThan(4L));
                    // Abajo, verde hondo oscuro.
                    Comprobar.Expect(dark / down, Comprobar.LessThan((0.8 * light) / up));
                }
            });
            Comprobar.Test("hoja ancha y matas: racimos tipo nube y tarjetas en el borde (§25)", () =>
            {
                // Los árboles ya son facetados (§3.16 de vegetacion_matematica.md):
                // quedan las matas.
                foreach (var k in DartList<PlantKind>.Of(new PlantKind[] { PlantKind.RoundBush }))
                {
                    var m = PlantGeneratorLib.BuildPlant(k, config.Seed, 0L).Lod0;
                    long solid = 0;
                    long cards = 0;
                    for (long i = 0; i < m.VertexCount; i++)
                    {
                        if (System.Math.Abs(((double)m.Colors[i * 4 + 3] - SurfaceMark.Leaves)) > 0.01)
                        {
                            continue;
                        }
                        if (PlantsTestLib._solidLeaf(m, i))
                        {
                            solid++;
                        }
                        else
                        {
                            cards++;
                        }
                    }
                    // §25: el volumen lo dan las bolitas (geometría); las tarjetas,
                    // menos y más chicas, dan la textura de hojitas del borde.
                    // La mata: una sola cáscara redonda (boj podado) y muchas hojitas.
                    Comprobar.Expect(solid, Comprobar.GreaterThan(k.IsTree ? 300L : 30L), reason: k.EnumName);
                    Comprobar.Expect(cards, Comprobar.GreaterThan(150L), reason: k.EnumName);
                }
            });
            Comprobar.Test("mata redonda en el lenguaje del roble (§3.15): núcleo y pocas matas grandes del atlas del roble", () =>
            {
                var p = PlantGeneratorLib.BuildPlant(PlantKind.RoundBush, config.Seed, 0L);
                var m = p.Lod0;
                long clumps = 0;
                long core = 0;
                for (long i = 0; i < m.VertexCount; i++)
                {
                    double a = (double)m.Colors[i * 4 + 3];
                    if (System.Math.Abs((a - SurfaceMark.CardLeaves)) < 0.001)
                    {
                        clumps++;
                    }
                    if (System.Math.Abs((a - SurfaceMark.Plain)) < 0.001)
                    {
                        core++;
                    }
                }
                Comprobar.Expect(core, 6L);
                Comprobar.Expect(clumps, Comprobar.GreaterThan(0L));
                // Una cúpula de 36 matas: menos de 300 triángulos (antes ~80
                // rosetas de hojitas en domos).
                Comprobar.Expect(m.TriangleCount, Comprobar.LessThan(300L));
                // Las matas usan casillas de mata del atlas del roble.
                for (long i = 0; i < m.VertexCount; i++)
                {
                    if (System.Math.Abs(((double)m.Colors[i * 4 + 3] - SurfaceMark.CardLeaves)) > 0.001)
                    {
                        continue;
                    }
                    double u = LeafAtlasLib.CardAtlasCoord((double)m.Uvs[i * 2]);
                    double v = LeafAtlasLib.CardAtlasCoord((double)m.Uvs[i * 2 + 1]);
                    long tile = D.Floor((v * PlantGeneratorLib.OakClumpAtlas.Tiles)) * PlantGeneratorLib.OakClumpAtlas.Tiles + D.Floor((u * PlantGeneratorLib.OakClumpAtlas.Tiles));
                    Comprobar.Expect(tile, Comprobar.LessThan(PlantGeneratorLib.OakClumpAtlas.ClumpVariants));
                }
            }, skip: !PlantGeneratorLib.WwDomeBush);
            Comprobar.Test("mata de bayas: la misma cúpula y su fruta asomada en la superficie (§3.15)", () =>
            {
                var p = PlantGeneratorLib.BuildPlant(PlantKind.BerryBush, config.Seed, 0L);
                Comprobar.Expect(p.Berries, Comprobar.IsTrue);
                var f = p.BerryMesh;
                // 6–8 racimos de 3 bayas de 8 triángulos.
                Comprobar.Expect(f.TriangleCount, Comprobar.InInclusiveRange(6L * 24L, 8L * 24L));
                // Sobre la cúpula: a 0,9–1,1 de su radio desde el centro (en
                // unidades de la elipse), nada por debajo del ecuador bajo.
                double h = PlantGeneratorLib.MeasurePlant(PlantKind.BerryBush, config.Seed, 0L).Height * PlantGeneratorLib.WwBushScale;
                for (long i = 0; i < f.VertexCount; i++)
                {
                    double x = (double)f.Positions[i * 3] / (0.5 * h);
                    double y = ((double)f.Positions[i * 3 + 1] - 0.46 * h) / (0.48 * h);
                    double z = (double)f.Positions[i * 3 + 2] / (0.5 * h);
                    Comprobar.Expect(System.Math.Sqrt(x * x + y * y + z * z), Comprobar.InInclusiveRange(0.85, 1.15));
                    Comprobar.Expect(y, Comprobar.GreaterThan(-0.3));
                }
            }, skip: !PlantGeneratorLib.WwDomeBush);
            Comprobar.Test("el recorte deja entera la geometría sólida de hojas", () =>
            {
                foreach (var k in DartList<PlantKind>.Of(new PlantKind[] { PlantKind.Pine, PlantKind.Oak }))
                {
                    var m = PlantGeneratorLib.BuildPlant(k, config.Seed, 0L).Lod1;
                    for (long i = 0; i < m.VertexCount; i++)
                    {
                        if (!PlantsTestLib._solidLeaf(m, i))
                        {
                            continue;
                        }
                        Comprobar.Expect(MeshArraysLib2.LeafKeeps((double)m.Uvs[i * 2], (double)m.Uvs[i * 2 + 1]), Comprobar.IsTrue);
                    }
                }
            });
        });
    }

    /// <summary>Hoja de geometría (falda o domo, §18): uv en el centro del racimo.</summary>
    public static bool _solidLeaf(MeshArraysOfMeshArrays m, long i)
    {
        if (System.Math.Abs(((double)m.Colors[i * 4 + 3] - SurfaceMark.Leaves)) > 0.01)
        {
            return false;
        }
        double u = (double)m.Uvs[i * 2];
        double v = (double)m.Uvs[i * 2 + 1];
        return System.Math.Abs((u - 4 * D.Floor(((u + 2L) / 4L)))) < 1e-4 && System.Math.Abs((v - 4 * D.Floor(((v + 2L) / 4L)))) < 1e-4;
    }

    /// <summary>Hoja de tarjeta (0,9) o de plano con atlas (0,85, el roble de §26.5).</summary>
    public static bool _anyLeaf(double mark)
    {
        return System.Math.Abs((mark - SurfaceMark.Leaves)) < 0.01 || System.Math.Abs((mark - SurfaceMark.CardLeaves)) < 0.01;
    }

    /// <summary>Rojo y verde medios de lo cubierto del atlas de matas del roble.</summary>
    public static (double, double) _atlasMean()
    {
        byte[] px = PlantGeneratorLib.OakClumpAtlas.Rgba;
        double r = 0.0;
        double g = 0.0;
        long n = 0;
        for (long i = 0; i < px.Length; i += 4L)
        {
            if ((long)px[i + 3] < 128)
            {
                continue;
            }
            r += (double)(long)px[i] / 255;
            g += (double)(long)px[i + 1] / 255;
            n++;
        }
        return (r / n, g / n);
    }
}
