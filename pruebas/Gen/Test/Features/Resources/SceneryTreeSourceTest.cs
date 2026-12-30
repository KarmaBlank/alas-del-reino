// Traducido de test/features/resources/scenery_tree_source_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Resources;

public static partial class SceneryTreeSourceTestLib
{

    public static void MainOf()
    {
        var config = new PlanetConfig(seed: 42L);
        var sampler = new TerrainSampler(config);
        var source = new SceneryTreeSource(sampler);
        Comprobar.Test("los parches cercanos incluyen el del punto y no los lejanos", () =>
        {
            long level = SceneryObjectsLib.SceneryPatchLevel(config);
            foreach (var it1_ in DartList<(long, long, long)>.Of(new (long, long, long)[] { (0L, 3L, 5L), (2L, 100L, 40L), (5L, 0L, 0L) }))
            {
                long face = it1_.Item1;
                long x = it1_.Item2;
                long y = it1_.Item3;
                var key = new PatchKey(face, level, x, y);
                var p = key.CenterDirection * config.Radius;
                var keys = source.KeysAround(p, 5.0).ToList();
                Comprobar.Expect(keys, Comprobar.Contains(key));
                Comprobar.Expect(keys.Length, Comprobar.LessThan(30L));
                foreach (var k in keys)
                {
                    Comprobar.Expect(k.Level, level);
                    Comprobar.Expect((k.CenterDirection * config.Radius).DistanceTo(p), Comprobar.LessThan(400L));
                }
            }
        });
        Comprobar.Test("árboles, matas y piedras pasan a nodos con el mismo id", () =>
        {
            SceneryObject obj(SceneryObjectKind kind, PlantKind sp)
            {
                return new SceneryObject(id: 77L, kind: kind, species: sp, @base: Vector3.Create(0.0, 1.0, 0.0), up: Vector3.Create(0.0, 1.0, 0.0), height: 4.0, trunkRadius: (kind == SceneryObjectKind.Tree) ? 0.12 : 0.0, scale: 0.8, hasBerries: sp == PlantKind.BerryBush);
            }
            var pine = SceneryTreeSourceLib.NodeFromScenery(obj(SceneryObjectKind.Tree, PlantKind.Pine));
            Comprobar.Expect(pine.Id, 77L);
            Comprobar.Expect(pine.Kind, NodeKind.Tree);
            Comprobar.Expect(pine.IsPine, Comprobar.IsTrue);
            // Alto y radio en unidades del mundo: la escala no se aplica dos veces.
            Comprobar.Expect(pine.TrunkRadius * pine.Scale, Comprobar.CloseTo(0.12, 1e-9));
            var oak = SceneryTreeSourceLib.NodeFromScenery(obj(SceneryObjectKind.Tree, PlantKind.Oak));
            Comprobar.Expect(oak.IsPine, Comprobar.IsFalse);
            var bush = SceneryTreeSourceLib.NodeFromScenery(obj(SceneryObjectKind.Bush, PlantKind.BerryBush));
            Comprobar.Expect(bush.Kind, NodeKind.Bush);
            Comprobar.Expect(bush.HasBerries, Comprobar.IsTrue);
            // Las piedras se pican (`recursos.md` §5.12): su ancho es la escala.
            var rock = SceneryTreeSourceLib.NodeFromScenery(obj(SceneryObjectKind.Rock, null));
            Comprobar.Expect(rock.Kind, NodeKind.Rock);
            Comprobar.Expect(rock.Id, 77L);
            Comprobar.Expect(rock.Scale, 0.8);
            Comprobar.Expect(rock.Height, 4L);
        });
    }
}
