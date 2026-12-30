// Traducido de test/features/scenery/openings_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Scenery;


public partial class OpeningsTestNone : SurfaceOpenings
{

    public bool AnyNear(double x, double y, double z, double reach)
    {
        return false;
    }

    public bool OpenAt(double x, double y, double z, double ground)
    {
        return false;
    }
}

/// <summary>Todo abierto desde x = [from] (u) en adelante.</summary>
public partial class Beyond : SurfaceOpenings
{
    public readonly double From;

    public Beyond(double from)
    {
        this.From = from;
    }

    public bool AnyNear(double x, double y, double z, double reach)
    {
        return true;
    }

    public bool OpenAt(double x, double y, double z, double ground)
    {
        return x >= From;
    }
}
public static partial class OpeningsTestLib
{

    /// <summary>
    /// Nada flota sobre las bocas (el dueño, 2026-12-17: árboles, matas y un
    /// piso de pasto colgado cruzando una grieta). `scenery_v2.md` §2,
    /// `grass_v2.md`.
    /// </summary>
    public static void MainOf()
    {
        var config = new PlanetConfig(seed: 42L);
        double sea = config.Radius;
        var sampler = new TerrainSampler(config);
        double top = config.MaxElevation;
        var @base = DigBase.Of(config);
        var world = new CaveWorldV3(new CaveGeology(42L, sea), (double x, double y, double z) =>
        {
            (long Face, double U, double V) uv = VoxelGrid.FaceUv(Vector3.Create(x, y, z).Normalized());
            (Biome Biome, LinearColor Color, double Radius, bool Wet) g = @base.At(uv.Face, uv.U, uv.V);
            return g.Wet ? sea : g.Radius;
        });
        var @field = new CaveField(42L, sea);
        @field.V3 = world;
        // Las bocas v3 y los barrancos (`cuevas_v3.md` §5.2), sin depender de
        // `ALAS_CUEVAS_V3`.
        var openings = new CaveSurfaceOpenings(new CaveSurface(42L, @field, (Vector3 d) =>
        {
            (long Face, double U, double V) uv = VoxelGrid.FaceUv(d);
            (Biome Biome, LinearColor Color, double Radius, bool Wet) g = @base.At(uv.Face, uv.U, uv.V);
            return g.Wet ? sea : g.Radius;
        }));
        double ground(Vector3 d)
        {
            return config.Radius + sampler.Sample(d.X, d.Y, d.Z).Elevation * top;
        }
        // Las bocas de las primeras regiones con boca (como cave_open_test).
        DartList<Vector3> mouths = new DartList<Vector3>();
        for (long t = 0; mouths.Length < 8 && t < 300; t++)
        {
            (long, long, long) r = (D.Mod(t, 6), 4 + (D.Mod((t * 7), 40)), 4 + (D.Mod((t * 13), 40)));
            foreach ((double, double, double) m in world.Network(r.Item1, r.Item2, r.Item3).Mouths)
            {
                mouths.Add(Vector3.Create(m.Item1, m.Item2, m.Item3).Normalized());
            }
        }
        Comprobar.Test("ni árbol, ni mata, ni roca con su huella sobre una boca", () =>
        {
            Comprobar.Expect(mouths.Length, Comprobar.GreaterThanOrEqualTo(6L));
            long level = SceneryObjectsLib.SceneryPatchLevel(config);
            var measures = SceneryPlacementLib.MeasureAllPlants(config.Seed);
            var keys = new DartSet<PatchKey>();
            foreach (var m in mouths)
            {
                (long Face, double U, double V) uv = VoxelGrid.FaceUv(m);
                double size = (double)2 / (D.Shl(1L, level));
                long x = D.Floor(((uv.U + 1L) / size));
                long y = D.Floor(((uv.V + 1L) / size));
                for (long dx = -1; dx <= 1; dx++)
                {
                    for (long dy = -1; dy <= 1; dy++)
                    {
                        long n = D.Shl(1L, level);
                        if (x + dx < 0 || y + dy < 0 || x + dx >= n || y + dy >= n)
                        {
                            continue;
                        }
                        keys.Add(new PatchKey(uv.Face, level, x + dx, y + dy));
                    }
                }
            }
            long placed = 0;
            long without = 0;
            foreach (var k in keys)
            {
                var p = SceneryPlacementLib.PlaceScenery(sampler, k, near: true, measures: measures, openings: openings);
                var all = SceneryPlacementLib.PlaceScenery(sampler, k, near: true, measures: measures, openings: new OpeningsTestNone());
                placed += p.Plants.Length + p.Understory.Length + p.Rocks.Length;
                without += all.Plants.Length + all.Understory.Length + all.Rocks.Length;
                foreach (var it1_ in DartList<(float[], bool)>.Of(new (float[], bool)[]
                {
                    (p.Plants, false),
                    (p.Understory, false),
                    (p.Rocks, true),
                }))
                {
                    var r = it1_.Item1;
                    bool rock = it1_.Item2;
                    for (long off = 0; off < r.Length; off += SceneryRecordsLib.RecordStride)
                    {
                        var xa = Vector3.Create((double)r[off], (double)r[off + 1], (double)r[off + 2]);
                        var up = Vector3.Create((double)r[off + 4], (double)r[off + 5], (double)r[off + 6]);
                        var at = Vector3.Create((double)r[off + 12], (double)r[off + 13], (double)r[off + 14]);
                        double radius = default;
                        if (rock)
                        {
                            radius = 0.9 * up.Length;
                        }
                        else
                        {
                            long proto = D.Round((double)r[off + 28]);
                            var kind = PlantGeneratorLib.PlantKindOf(proto);
                            (Vector3 CrownCenter, Vector3 CrownRadii, double Height, double TrunkRadius) m = PlantGeneratorLib.MeasurePlant(kind, config.Seed, proto - PlantGeneratorLib.PlantPrototype(kind, 0L));
                            radius = SceneryPlacementLib.PlantFootprint(kind, m, xa.Length);
                        }
                        var (e1, _, e2) = SceneryRecordsLib.FrameAround(up.Normalized(), 0.0);
                        for (long s = 0; s <= 12; s++)
                        {
                            double a = (s * System.Math.PI) / 6L;
                            Vector3 q = (s == 12) ? at : at + (((e1 * System.Math.Cos(a)) + (e2 * System.Math.Sin(a))) * radius);
                            var d = q.Normalized();
                            Comprobar.Expect(openings.OpenAt(d.X, d.Y, d.Z, ground(d)), Comprobar.IsFalse, reason: ($"{(rock ? "roca" : PlantGeneratorLib.PlantKindOf(D.Round((double)r[off + 28])).EnumName)} " + "sobre una boca"));
                        }
                    }
                }
            }
            // El filtro hizo algo (si no, el test no prueba nada).
            Comprobar.Expect(placed, Comprobar.LessThan(without));
        });
        Comprobar.Test("desde adentro de la grieta: ninguna brizna ni flor con aire debajo", () =>
        {
            var grid = new GrassTileGrid(radius: config.Radius, maxLevel: config.MaxLevel, patchResolution: config.PatchResolution);
            double quadSize = ((config.Radius * (System.Math.PI / 2L)) / (D.Shl(1L, config.MaxLevel))) / config.PatchResolution;
            var mesh = GrassTileMeshLib.BuildGrassTileMesh(quadSize: quadSize);
            // Las raíces de todas las briznas y flores de la tesela (a, b).
            var roots = D.Build(new DartSet<(double, double)>(), l2_ =>
            {
                for (long v = 0; v < mesh.VertexCount; v++)
                {
                    l2_.Add(((double)mesh.Positions[v * 3], (double)mesh.Positions[v * 3 + 2]));
                }
            });
            long overAir = 0;
            long tiles = 0;
            long masked = 0;
            foreach (var m in mouths)
            {
                foreach ((double Distance, long Id) t in grid.Around(m * sea, CaveWorldV3.MouthRadius + 3L))
                {
                    float[] d = GrassTileDataLib.BuildGrassTile(sampler, grid, t.Id, openings: openings);
                    // Sin máscara, para tener el suelo de la tesela.
                    float[] raw = GrassTileDataLib.BuildGrassTile(sampler, grid, t.Id);
                    if (raw is null)
                    {
                        continue;
                    }
                    tiles++;
                    long mask = (d is null) ? 0xFFFFL : D.Floor((double)d[25]);
                    if (mask != 0)
                    {
                        masked++;
                    }
                    var origin = Vector3.Create((double)raw[12], (double)raw[13], (double)raw[14]);
                    var along = Vector3.Create((double)raw[0], (double)raw[1], (double)raw[2]);
                    var up = Vector3.Create((double)raw[4], (double)raw[5], (double)raw[6]);
                    var across = Vector3.Create((double)raw[8], (double)raw[9], (double)raw[10]);
                    var h = D.Build(new DartList<double>(), l3_ =>
                    {
                        for (long k = 0; k < 9; k++)
                        {
                            l3_.Add((double)raw[16 + k]);
                        }
                    });
                    foreach (var it4_ in roots)
                    {
                        double a = it4_.Item1;
                        double b = it4_.Item2;
                        var p = GrassTileDataLib.GrassGroundAt(origin, along, across, up, h, a, b);
                        if (!openings.OpenAt(p.X, p.Y, p.Z, p.Length))
                        {
                            continue;
                        }
                        overAir++;
                        long ci = System.Math.Min(D.Floor((a * 2L)), 3L);
                        long cj = System.Math.Min(D.Floor((b * 2L)), 3L);
                        Comprobar.Expect(mask & (D.Shl(1L, (cj * 4 + ci))), Comprobar.IsNot(0L), reason: $"brizna en ({D.S(a)}, {D.S(b)}) de la tesela {t.Id} sobre el aire");
                    }
                }
            }
            D.Print(($"{tiles} teselas junto a {mouths.Length} bocas, {masked} con " + $"máscara, {overAir} raíces sobre el aire (todas apagadas)"));
            Comprobar.Expect(overAir, Comprobar.GreaterThan(0L));
        });
        Comprobar.Test("ni mata, ni rama, ni guijarro que se recoge sobre una boca", () =>
        {
            var small = new SmallNodeField(sampler);
            long kept = 0;
            long all = 0;
            long hanging = 0;
            var keys = D.Build(new DartSet<long>(), l5_ =>
            {
                foreach (var m in mouths)
                {
                    l5_.AddAll(small.ChunkKeysAround(m * sea, CaveWorldV3.MouthRadius + 3L));
                }
            });
            foreach (long k in keys)
            {
                kept += small.BuildNow(k, openings: openings).Length;
                var raw = small.BuildNow(k, openings: new OpeningsTestNone());
                all += raw.Length;
                foreach (var n in raw)
                {
                    var d = n.Base.Normalized();
                    if (openings.OpenAt(d.X, d.Y, d.Z, ground(d)))
                    {
                        hanging++;
                    }
                }
                foreach (var n in small.BuildNow(k, openings: openings))
                {
                    var d = n.Base.Normalized();
                    Comprobar.Expect(openings.OpenAt(d.X, d.Y, d.Z, ground(d)), Comprobar.IsFalse, reason: $"{n.Kind.EnumName} sobre una boca");
                }
            }
            D.Print($"{all} cosas en {keys.Length} trozos: {hanging} colgaban; quedan {kept}");
            Comprobar.Expect(hanging, Comprobar.GreaterThan(0L));
            Comprobar.Expect(all - kept, Comprobar.GreaterThanOrEqualTo(hanging));
        });
        Comprobar.Test("un hueco que empieza en la tesela de al lado apaga el borde", () =>
        {
            // Llano: el hueco empieza 0,1 u más allá del borde a = 2.
            var origin = Vector3.Create(0.0, sea, 0.0);
            long mask = GrassTileDataLib.GrassOpenMask(new Beyond(2.1), origin, Vector3.Create(1.0, 0.0, 0.0), Vector3.Create(0.0, 0.0, 1.0), Vector3.Create(0.0, 1.0, 0.0), DartList<double>.Filled(9L, 0.0));
            for (long cj = 0; cj < 4; cj++)
            {
                Comprobar.Expect(mask & (D.Shl(1L, (cj * 4 + 3))), Comprobar.IsNot(0L), reason: $"borde, fila {cj}");
                Comprobar.Expect(mask & (D.Shl(1L, (cj * 4))), 0L, reason: $"lejos, fila {cj}");
            }
        });
        Comprobar.Test("la densidad y la máscara van juntas sin perderse", () =>
        {
            float[] v = new float[1L];
            v[0] = (float)(GrassTileDataLib.PackGrassDensity(0.73, 0xFFFEL));
            Comprobar.Expect(D.Floor((double)v[0]), 0xFFFEL);
            Comprobar.Expect((double)v[0] - D.Floor((double)v[0]), Comprobar.CloseTo(0.73, (double)1L / 256L));
        });
    }
}
