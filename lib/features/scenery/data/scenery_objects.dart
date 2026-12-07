import 'dart:typed_data';

import 'package:vector_math/vector_math.dart';

import '../../planet/domain/planet_config.dart';
import '../../planet/domain/terrain_lod.dart';
import '../../planet/domain/terrain_sampler.dart';
import 'plant_generator.dart';
import 'rock_variants.dart';
import 'scenery_placement.dart';
import 'scenery_records.dart';
import '../domain/scenery_keepout.dart';

/// Qué es un objeto de la escenografía.
enum SceneryObjectKind { tree, bush, rock }

/// Un objeto de la escenografía v2, legible para otras features (la tala
/// y la recolección de la fase 3; `scenery_v2.md` §8).
class SceneryObject {
  const SceneryObject({
    required this.id,
    required this.kind,
    required this.species,
    required this.base,
    required this.up,
    required this.height,
    required this.trunkRadius,
    required this.scale,
    required this.hasBerries,
  });

  /// Id estable (`sceneryObjectId`): el mismo en todas las máquinas.
  final int id;
  final SceneryObjectKind kind;

  /// Especie de la planta (null en las piedras).
  final PlantKind? species;

  /// Pie en el suelo y "arriba" del objeto.
  final Vector3 base, up;

  /// Alto en el mundo (u) y radio del tronco (u; 0 en piedras y matas sin
  /// tronco).
  final double height, trunkRadius;

  /// Escala del objeto (1 = la de su variante).
  final double scale;

  /// Mata de bayas.
  final bool hasBerries;
}

/// Nivel de los parches de escenografía (dos más gruesos que los finos
/// del terreno).
int sceneryPatchLevel(PlanetConfig config) => config.maxLevel - 2;

/// Todo lo que hay en el parche [key] (del nivel [sceneryPatchLevel]),
/// con lo cercano incluido (matas y helechos). Función pura: el mismo
/// parche da siempre lo mismo.
List<SceneryObject> sceneryObjects(TerrainSampler sampler, PatchKey key,
    {PlantMeasures? measures, List<SceneryKeepout> keepouts = const []}) {
  final p = placeScenery(sampler, key,
      near: true, measures: measures, keepouts: keepouts);
  return [
    ..._decode(p.plants, p.plantIds, plant: true),
    ..._decode(p.understory, p.understoryIds, plant: true),
    ..._decode(p.rocks, p.rockIds, plant: false),
  ];
}

Iterable<SceneryObject> _decode(Float32List r, Int64List ids,
    {required bool plant}) sync* {
  for (var i = 0; i < ids.length; i++) {
    final o = i * recordStride;
    final proto = prototypeOf(r, o);
    final species = plant
        ? plantKindOf(proto)
        : null;
    assert(plant || proto < rockVariantCount);
    yield SceneryObject(
      id: ids[i],
      kind: species == null
          ? SceneryObjectKind.rock
          : species.isTree
          ? SceneryObjectKind.tree
          : SceneryObjectKind.bush,
      species: species,
      base: baseOf(r, o),
      up: upOf(r, o),
      height: r[o + 29],
      trunkRadius: r[o + 30],
      scale: scaleOf(r, o),
      hasBerries: r[o + 31] > 0.5,
    );
  }
}
