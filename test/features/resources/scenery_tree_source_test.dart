import 'package:alas_del_reino/features/planet/domain/planet_config.dart';
import 'package:alas_del_reino/features/planet/domain/terrain_lod.dart';
import 'package:alas_del_reino/features/planet/domain/terrain_sampler.dart';
import 'package:alas_del_reino/features/resources/data/scenery_tree_source.dart';
import 'package:alas_del_reino/features/resources/domain/resource_nodes.dart';
import 'package:alas_del_reino/features/scenery/data/plant_generator.dart';
import 'package:alas_del_reino/features/scenery/data/scenery_objects.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

void main() {
  const config = PlanetConfig(seed: 42);
  final sampler = TerrainSampler(config);
  final source = SceneryTreeSource(sampler);

  test('los parches cercanos incluyen el del punto y no los lejanos', () {
    final level = sceneryPatchLevel(config);
    for (final (face, x, y) in [(0, 3, 5), (2, 100, 40), (5, 0, 0)]) {
      final key = PatchKey(face, level, x, y);
      final p = key.centerDirection * config.radius;
      final keys = source.keysAround(p, 5).toList();
      expect(keys, contains(key));
      expect(keys.length, lessThan(30));
      for (final k in keys) {
        expect(k.level, level);
        expect((k.centerDirection * config.radius).distanceTo(p),
            lessThan(400));
      }
    }
  });

  test('árboles, matas y piedras pasan a nodos con el mismo id', () {
    SceneryObject obj(SceneryObjectKind kind, PlantKind? sp) => SceneryObject(
          id: 77,
          kind: kind,
          species: sp,
          base: Vector3(0, 1, 0),
          up: Vector3(0, 1, 0),
          height: 4,
          trunkRadius: kind == SceneryObjectKind.tree ? 0.12 : 0,
          scale: 0.8,
          hasBerries: sp == PlantKind.berryBush,
        );
    final pine = nodeFromScenery(obj(SceneryObjectKind.tree, PlantKind.pine))!;
    expect(pine.id, 77);
    expect(pine.kind, NodeKind.tree);
    expect(pine.isPine, isTrue);
    // Alto y radio en unidades del mundo: la escala no se aplica dos veces.
    expect(pine.trunkRadius * pine.scale, closeTo(0.12, 1e-9));
    final oak = nodeFromScenery(obj(SceneryObjectKind.tree, PlantKind.oak))!;
    expect(oak.isPine, isFalse);
    final bush =
        nodeFromScenery(obj(SceneryObjectKind.bush, PlantKind.berryBush))!;
    expect(bush.kind, NodeKind.bush);
    expect(bush.hasBerries, isTrue);
    // Las piedras se pican (`recursos.md` §5.12): su ancho es la escala.
    final rock = nodeFromScenery(obj(SceneryObjectKind.rock, null))!;
    expect(rock.kind, NodeKind.rock);
    expect(rock.id, 77);
    expect(rock.scale, 0.8);
    expect(rock.height, 4);
  });
}
