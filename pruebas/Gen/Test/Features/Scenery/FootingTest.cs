// Traducido de test/features/scenery/footing_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Scenery;

public static partial class FootingTestLib
{

    /// <summary>
    /// Nada flota (`scenery_v2.md` §2, §3.15 de vegetacion_matematica.md):
    /// sobre terreno real, el punto más bajo de la base de cada objeto queda
    /// bajo el suelo más bajo de su huella (12 muestras en el borde; el
    /// reparto usa 6). La cúpula, además, 0,15 de su alto (el dueño la vio
    /// flotar el 2026-12-17, con el hueco oscuro debajo).
    /// </summary>
    public static void MainOf()
    {
        var config = new PlanetConfig(seed: 42L);
        var sampler = new TerrainSampler(config);
        long level = config.MaxLevel - 2;
        var measures = SceneryPlacementLib.MeasureAllPlants(config.Seed);
        double top = config.MaxElevation;
        double ground(Vector3 dir)
        {
            return config.Radius + sampler.Sample(dir.X, dir.Y, dir.Z).Elevation * top;
        }
        DartList<PatchKey> find(System.Func<Biome, bool> wanted, long count)
        {
            var rng = new DartRandom(7L);
            long n = D.Shl(1L, level);
            DartList<PatchKey> @out = new DartList<PatchKey>();
            while (@out.Length < count)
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
        // Lo más bajo de la malla de cada prototipo (en su modelo): solo la
        // geometría que está donde está (núcleo, corteza, hojas de malla). Las
        // tarjetas que miran a la cámara guardan su centro, no su borde.
        var bottoms = new DartMap<long, double>();
        double meshBottom(long proto)
        {
            return bottoms.PutIfAbsent(proto, () =>
            {
                var kind = PlantGeneratorLib.PlantKindOf(proto);
                long variant = proto - PlantGeneratorLib.PlantPrototype(kind, 0L);
                var p = PlantGeneratorLib.BuildPlant(kind, config.Seed, variant).Lod0;
                double low = DartDouble.Infinity;
                for (long i = 0; i < (D.DivInt(p.Positions.Length, 3)); i++)
                {
                    double a = (double)p.Colors[i * 4 + 3];
                    if (a > 0.8 && a < 0.875)
                    {
                        continue;
                    }
                    low = System.Math.Min(low, (double)p.Positions[i * 3 + 1]);
                }
                return low;
            });
        }
        // Cuánto queda enterrado el punto más bajo de cada registro bajo el
        // suelo más bajo de su huella (u; negativo: flota), con su alto.
        IEnumerable<(double Buried, double Height, PlantKind Kind)> footing(float[] r)
        {
            for (long off = 0; off < r.Length; off += SceneryRecordsLib.RecordStride)
            {
                long proto = D.Round((double)r[off + 28]);
                var kind = PlantGeneratorLib.PlantKindOf(proto);
                var up = Vector3.Create((double)r[off + 4], (double)r[off + 5], (double)r[off + 6]);
                double sy = up.Length;
                var x = Vector3.Create((double)r[off], (double)r[off + 1], (double)r[off + 2]);
                double scale = x.Length;
                var @base = Vector3.Create((double)r[off + 12], (double)r[off + 13], (double)r[off + 14]);
                long variant = proto - PlantGeneratorLib.PlantPrototype(kind, 0L);
                (Vector3 CrownCenter, Vector3 CrownRadii, double Height, double TrunkRadius) m = PlantGeneratorLib.MeasurePlant(kind, config.Seed, variant);
                double radius = SceneryPlacementLib.PlantFootprint(kind, m, scale);
                double low = @base.Length + meshBottom(proto) * sy;
                var u = up.Normalized();
                var (a, _, b) = SceneryRecordsLib.FrameAround(u, 0.0);
                double floor = DartDouble.Infinity;
                for (long k = 0; k < 12; k++)
                {
                    double t = (k * System.Math.PI) / 6L;
                    var q = @base + (((a * System.Math.Cos(t)) + (b * System.Math.Sin(t))) * radius);
                    floor = System.Math.Min(floor, ground(q.Normalized()));
                }
                bool dome = PlantGeneratorLib.IsDomeBush(kind);
                yield return (Buried: floor - low, Height: dome ? m.Height * PlantGeneratorLib.WwBushScale * sy : m.Height * sy, Kind: kind);
            }
        }
        Comprobar.Test("las cúpulas (mata redonda y de bayas) quedan 0,15·H bajo su huella", () =>
        {
            long seen = 0;
            foreach (var k in find((Biome b) => (b == Biome.Meadow) || (b == Biome.Hills) || (b == Biome.Forest), 40L))
            {
                var patch = SceneryPlacementLib.PlaceScenery(sampler, k, near: true, measures: measures);
                foreach ((double Buried, double Height, PlantKind Kind) f in footing(patch.Understory))
                {
                    if (!PlantGeneratorLib.IsDomeBush(f.Kind))
                    {
                        continue;
                    }
                    seen++;
                    Comprobar.Expect(f.Buried, Comprobar.GreaterThanOrEqualTo(0.15 * f.Height - 0.02), reason: ($"{f.Kind.EnumName}: {D.ToStringAsFixed(f.Buried, 3L)} u " + $"(alto {D.ToStringAsFixed(f.Height, 2L)})"));
                }
            }
            Comprobar.Expect(seen, Comprobar.GreaterThan(20L));
        }, skip: !PlantGeneratorLib.WwDomeBush);
        Comprobar.Test("el resto del sotobosque y los árboles (pino incluido) no flotan", () =>
        {
            var kinds = new DartSet<PlantKind>();
            foreach (var k in find((Biome b) => (b == Biome.Forest) || (b == Biome.ColdForest) || (b == Biome.Hills) || (b == Biome.Meadow), 12L))
            {
                var patch = SceneryPlacementLib.PlaceScenery(sampler, k, near: true, measures: measures);
                foreach ((double Buried, double Height, PlantKind Kind) f in D.Build(new DartList<(double Buried, double Height, PlantKind Kind)>(), l1_ =>
                {
                    l1_.AddAll(footing(patch.Plants));
                    l1_.AddAll(footing(patch.Understory));
                }))
                {
                    kinds.Add(f.Kind);
                    Comprobar.Expect(f.Buried, Comprobar.GreaterThanOrEqualTo(0L), reason: $"{f.Kind.EnumName}: {D.ToStringAsFixed(f.Buried, 3L)} u");
                }
            }
            Comprobar.Expect(kinds, Comprobar.Contains(PlantKind.Pine));
        });
        Comprobar.Test("las rocas (con musgo o no) no flotan en su huella", () =>
        {
            var rockBottoms = D.Build(new DartList<double>(), l2_ =>
            {
                foreach (var v in RockVariantsLib.BuildRockVariants(config.Seed))
                {
                    l2_.Add(D.Build(new DartList<double>(), l3_ =>
                    {
                        for (long i = 1; i < v.Lod0.Positions.Length; i += 3L)
                        {
                            l3_.Add((double)v.Lod0.Positions[i]);
                        }
                    }).Reduce(System.Math.Min));
                }
            });
            long seen = 0;
            foreach (var k in find((Biome b) => (b == Biome.Hills) || (b == Biome.Forest), 10L))
            {
                float[] r = SceneryPlacementLib.PlaceScenery(sampler, k, near: false, measures: measures).Rocks;
                for (long off = 0; off < r.Length; off += SceneryRecordsLib.RecordStride)
                {
                    var up = Vector3.Create((double)r[off + 4], (double)r[off + 5], (double)r[off + 6]);
                    double width = up.Length;
                    var @base = Vector3.Create((double)r[off + 12], (double)r[off + 13], (double)r[off + 14]);
                    double low = @base.Length + rockBottoms[D.Round((double)r[off + 28])] * width;
                    var (a, _, b) = SceneryRecordsLib.FrameAround(up.Normalized(), 0.0);
                    double floor = DartDouble.Infinity;
                    for (long k2 = 0; k2 < 12; k2++)
                    {
                        double t = (k2 * System.Math.PI) / 6L;
                        var q = @base + (((a * System.Math.Cos(t)) + (b * System.Math.Sin(t))) * (0.9 * width));
                        floor = System.Math.Min(floor, ground(q.Normalized()));
                    }
                    seen++;
                    Comprobar.Expect(floor - low, Comprobar.GreaterThanOrEqualTo(0L), reason: $"roca de ancho {D.ToStringAsFixed(width, 2L)}");
                }
            }
            Comprobar.Expect(seen, Comprobar.GreaterThan(20L));
        });
        Comprobar.Test("el helecho se hunde lo que flotan sus frondas", () =>
        {
            for (long v = 0; v < PlantGeneratorLib.PlantVariantsOf(PlantKind.Fern); v++)
            {
                var p = PlantGeneratorLib.BuildPlant(PlantKind.Fern, config.Seed, v);
                double lo = DartDouble.Infinity;
                for (long i = 1; i < p.Lod0.Positions.Length; i += 3L)
                {
                    lo = System.Math.Min(lo, (double)p.Lod0.Positions[i]);
                }
                Comprobar.Expect(lo / p.Height, Comprobar.LessThanOrEqualTo(SceneryPlacementLib.FernFloat));
                Comprobar.Expect(lo / p.Height, Comprobar.GreaterThan(SceneryPlacementLib.FernFloat - 0.05), reason: "que no quede enterrado de más");
            }
        });
    }
}
