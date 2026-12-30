// Traducido de test/features/scenery/canopy_and_cache_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Scenery;

public static partial class CanopyAndCacheTestLib
{

    /// <summary>`scenery_v2.md` §19: alfombra de copas y caché de impostores.</summary>
    public static void MainOf()
    {
        Comprobar.Group("alfombra de copas", () =>
        {
            Comprobar.Test("bosque tapa, prado poco, agua y roca nada", () =>
            {
                // Un punto cualquiera del mundo: la densidad cambia con el ruido,
                // así que se busca el máximo en una línea.
                double forest = 0.0;
                double meadow = 0.0;
                for (long k = 0; k < 400; k++)
                {
                    var p2 = Vector3.Create(12500.0, k * 37.0, k * 11.0);
                    forest = (forest < SceneryPlacementLib.CanopyCover(p2, Biome.Forest, 20.0).Cover) ? SceneryPlacementLib.CanopyCover(p2, Biome.Forest, 20.0).Cover : forest;
                    double m = SceneryPlacementLib.CanopyCover(p2, Biome.Meadow, 20.0).Cover;
                    if (m > meadow)
                    {
                        meadow = m;
                    }
                }
                Comprobar.Expect(forest, Comprobar.GreaterThan(0.95));
                Comprobar.Expect(meadow, Comprobar.LessThan(forest));
                var p = Vector3.Create(12500.0, 0.0, 0.0);
                Comprobar.Expect(SceneryPlacementLib.CanopyCover(p, Biome.Forest, 0.5).Cover, 0L, reason: "orilla");
                Comprobar.Expect(SceneryPlacementLib.CanopyCover(p, Biome.Rock, 50.0).Cover, 0L);
                Comprobar.Expect(SceneryPlacementLib.CanopyCover(p, Biome.DeepSea, 50.0).Cover, 0L);
            });
            Comprobar.Test("los pinares se marcan como pino", () =>
            {
                var p = Vector3.Create(12500.0, 300.0, 40.0);
                Comprobar.Expect(SceneryPlacementLib.CanopyCover(p, Biome.ColdForest, 30.0).Pine, Comprobar.GreaterThan(0.5));
                Comprobar.Expect(SceneryPlacementLib.CanopyCover(p, Biome.Forest, 30.0).Pine, 0L);
            });
            Comprobar.Test("el terreno lleva la cobertura en el uv, con la marca de terreno", () =>
            {
                var sampler = new TerrainSampler(new PlanetConfig(seed: 42L));
                var key = new PatchKey(2L, 3L, 5L, 1L);
                var plain = TerrainPatchBuilderLib.BuildTerrainPatch(sampler, key, 8L);
                Comprobar.Expect(plain.Uvs, Comprobar.IsNull);
                var mesh = TerrainPatchBuilderLib.BuildTerrainPatch(sampler, key, 8L, canopy: (Vector3 p, TerrainSample s, double h) => SceneryPlacementLib.CanopyCover(p, s.Biome, h));
                float[] uv = mesh.Uvs;
                Comprobar.Expect(uv.Length, mesh.VertexCount * 2);
                for (long i = 0; i < mesh.VertexCount; i++)
                {
                    Comprobar.Expect((double)uv[i * 2], Comprobar.InInclusiveRange(0L, 1L));
                    Comprobar.Expect((double)uv[i * 2 + 1], Comprobar.InInclusiveRange(10L, 11L));
                }
                // La forma no cambia por llevar el uv.
                Comprobar.Expect(mesh.Positions, plain.Positions);
            });
        });
        Comprobar.Group("caché de impostores", () =>
        {
            var trees = D.Build(new DartList<PlantVariant>(), l1_ =>
            {
                foreach (var p in PlantGeneratorLib.BuildPlantVariants(7L))
                {
                    if (p.Kind.IsTree)
                    {
                        l1_.Add(p);
                    }
                }
            }).Take(2L).ToList();
            Comprobar.Test("ida y vuelta en bytes", () =>
            {
                var a = ImpostorBakerLib.BakeImpostors(trees, frame: 16L);
                var b = ImpostorCacheLib.DecodeImpostorAtlas(ImpostorCacheLib.EncodeImpostorAtlas(a));
                Comprobar.Expect(DartList<long>.Of(new long[] { b.Width, b.Height, b.Frame }), DartList<long>.Of(new long[] { a.Width, a.Height, a.Frame }));
                Comprobar.Expect(b.Color, a.Color);
                Comprobar.Expect(b.Normal, a.Normal);
                Comprobar.Expect(b.Tiles.Length, a.Tiles.Length);
                Comprobar.Expect(b.Tiles[1].X, a.Tiles[1].X);
                Comprobar.Expect(b.Tiles[1].Radius, Comprobar.CloseTo(a.Tiles[1].Radius, 1e-4));
                Comprobar.Expect(ImpostorCacheLib.DecodeImpostorAtlas(ImpostorCacheLib.EncodeImpostorAtlas(a).Sublist(0L, 30L)), Comprobar.IsNull);
            });
            Comprobar.Test("la segunda vez lee el disco y da lo mismo", () =>
            {
                var dir = DartDirectory.SystemTemp.CreateTempSync("impostores");
                Comprobar.AddTearDown(() => { dir.DeleteSync(recursive: true); });
                var first = ImpostorCacheLib.BakeImpostorsCached(trees, frame: 16L, dir: dir);
                Comprobar.Expect(D.WhereType<DartFile>(dir.ListSync()).Length, 1L);
                var second = ImpostorCacheLib.BakeImpostorsCached(trees, frame: 16L, dir: dir);
                Comprobar.Expect(second.Color, first.Color);
                Comprobar.Expect(second.Normal, first.Normal);
            });
            Comprobar.Test("caché corrupta, a medias o vieja: se rehornea y nunca da negro", () =>
            {
                var dir = DartDirectory.SystemTemp.CreateTempSync("impostores");
                Comprobar.AddTearDown(() => { dir.DeleteSync(recursive: true); });
                var good = ImpostorCacheLib.BakeImpostorsCached(trees, frame: 16L, dir: dir);
                Comprobar.Expect(ImpostorCacheLib.ImpostorAtlasLooksRight(good), Comprobar.IsTrue);
                var file = ((DartFile)(object)D.WhereType<DartFile>(dir.ListSync()).Single);
                byte[] bytes = file.ReadAsBytesSync();
                var damaged = new DartMap<string, DartList<long>>
                {
                    { "a medias", D.Wide(bytes.Sublist(0L, D.DivInt(bytes.Length, 2))) },
                    { "vacía", new DartList<long>() },
                    { "corrupta", D.Also(D.Build(new DartList<long>(), l3_ =>
                    {
                        l3_.AddAll(D.Wide(bytes));
                    }), o2_ => { o2_[bytes.Length - 100] ^= 0xffL; }) },
                    { "negra", D.Wide(((System.Func<byte[]>)(() =>
                    {
                        var a = ImpostorCacheLib.DecodeImpostorAtlas(DartTyped.Uint8ListFromList(bytes));
                        a.Color.SetAll(0L, D.Build(new DartList<long>(), l4_ =>
                        {
                            for (long i = 0; i < a.Color.Length; i++)
                            {
                                l4_.Add(((D.Mod(i, 4)) == 3) ? (long)a.Color[i] : 0L);
                            }
                        }));
                        return ImpostorCacheLib.EncodeImpostorAtlas(a);
                    }))()) },
                    { "vieja", D.Also(D.Build(new DartList<long>(), l6_ =>
                    {
                        l6_.AddAll(D.Wide(bytes));
                    }), o5_ => { o5_[7] ^= 0x01L; }) },
                };
                foreach (var it7_ in damaged.Entries)
                {
                    var why = it7_.Key;
                    var data = it7_.Value;
                    file.WriteAsBytesSync(data);
                    var again = ImpostorCacheLib.BakeImpostorsCached(trees, frame: 16L, dir: dir);
                    Comprobar.Expect(ImpostorCacheLib.ImpostorAtlasLooksRight(again), Comprobar.IsTrue, reason: why);
                    Comprobar.Expect(again.Color, good.Color, reason: why);
                    // Y quedó una caché buena en el disco.
                    Comprobar.Expect(ImpostorCacheLib.DecodeImpostorAtlas(file.ReadAsBytesSync(), frame: 16L, tiles: trees.Length), Comprobar.IsNotNull, reason: why);
                }
            });
            Comprobar.Test("no se usa una caché de otra vista o de otros árboles", () =>
            {
                byte[] a = ImpostorCacheLib.EncodeImpostorAtlas(ImpostorBakerLib.BakeImpostors(trees, frame: 16L));
                Comprobar.Expect(ImpostorCacheLib.DecodeImpostorAtlas(a, frame: 16L, tiles: trees.Length), Comprobar.IsNotNull);
                Comprobar.Expect(ImpostorCacheLib.DecodeImpostorAtlas(a, frame: 32L), Comprobar.IsNull);
                Comprobar.Expect(ImpostorCacheLib.DecodeImpostorAtlas(a, tiles: trees.Length + 1), Comprobar.IsNull);
            });
            Comprobar.Test("la huella cambia si cambia el árbol o la vista", () =>
            {
                long h = ImpostorCacheLib.ImpostorFingerprint(trees, 16L);
                Comprobar.Expect(ImpostorCacheLib.ImpostorFingerprint(trees, 16L), h);
                Comprobar.Expect(ImpostorCacheLib.ImpostorFingerprint(trees, 32L), Comprobar.IsNot(h));
                Comprobar.Expect(ImpostorCacheLib.ImpostorFingerprint(trees.Reversed.ToList(), 16L), Comprobar.IsNot(h));
                var other = D.Build(new DartList<PlantVariant>(), l8_ =>
                {
                    foreach (var p in PlantGeneratorLib.BuildPlantVariants(8L))
                    {
                        if (p.Kind.IsTree)
                        {
                            l8_.Add(p);
                        }
                    }
                }).Take(2L).ToList();
                Comprobar.Expect(ImpostorCacheLib.ImpostorFingerprint(other, 16L), Comprobar.IsNot(h));
            });
        });
    }
}
