import 'dart:async';

import 'package:vector_math/vector_math.dart';

import '../../../core/workers/worker_pool.dart';
import '../../planet/domain/terrain_lod.dart';
import '../../planet/domain/terrain_sampler.dart';
import '../../scenery/data/plant_generator.dart';
import '../../scenery/data/scenery_objects.dart';
import '../domain/resource_nodes.dart';
import '../../guide/data/practice_site.dart';
import '../../loop/data/home_shrine.dart';
import '../../scenery/domain/scenery_keepout.dart';

/// Árboles y arbustos de la escenografía v2 como nodos de recursos
/// (`recursos.md` §3): sale del mismo reparto que se dibuja
/// (`sceneryObjects`), con el mismo id. Cada parche se arma una vez, en
/// un isolate; mientras no llega, no da nada de ese parche.
class SceneryTreeSource implements ResourceNodeSource {
  SceneryTreeSource(this.sampler) : level = sceneryPatchLevel(sampler.config);

  final TerrainSampler sampler;
  final int level;

  final Map<PatchKey, List<ResourceNode>> _patches = {};
  final Set<PatchKey> _pending = {};

  /// Sube cuando llega un parche nuevo.
  int revision = 0;

  @override
  Iterable<ResourceNode> near(Vector3 p, double radius) sync* {
    final r2 = radius * radius;
    for (final key in keysAround(p, radius)) {
      final list = _patches[key];
      if (list == null) {
        _build(key);
        continue;
      }
      for (final n in list) {
        if (n.base.distanceToSquared(p) <= r2) yield n;
      }
    }
  }

  /// Olvida los parches lejanos (memoria).
  void forgetFar(Vector3 p, double keep) {
    final r = sampler.config.radius;
    _patches.removeWhere(
        (k, _) => (k.centerDirection * r).distanceTo(p) > keep);
  }

  /// Los parches del nivel de la escenografía que tocan la esfera de
  /// radio [radius] alrededor de [p]: se baja desde las 6 caras y solo se
  /// entra a los que pueden tocarla.
  Iterable<PatchKey> keysAround(Vector3 p, double radius) sync* {
    final r = sampler.config.radius;
    final todo = [for (var f = 0; f < 6; f++) PatchKey(f, 0, 0, 0)];
    while (todo.isNotEmpty) {
      final k = todo.removeLast();
      final c = k.centerDirection * r;
      var reach = 0.0;
      for (final (u, v) in [
        (k.u0, k.v0),
        (k.u0 + k.size, k.v0),
        (k.u0, k.v0 + k.size),
        (k.u0 + k.size, k.v0 + k.size),
      ]) {
        final d = (k.direction(u, v) * r).distanceTo(c);
        if (d > reach) reach = d;
      }
      // Margen por el relieve (lomas de hasta unas decenas de u).
      if (c.distanceTo(p) > reach + radius + 60) continue;
      if (k.level == level) {
        yield k;
      } else {
        todo.addAll(k.children);
      }
    }
  }

  void _build(PatchKey key) {
    if (!_pending.add(key)) return;
    // El claro de práctica y los asentamientos (`aldeas_y_liga.md` §14.10).
    final keepouts = [
      ...PracticeSite.keepoutsOf(sampler),
            ...HomeShrine.keepoutsOf(sampler),
      ...SceneryClearings.all,
    ];
    unawaited(WorkerPool.shared.run(
            _buildPatch, (sampler: sampler, key: key, keepouts: keepouts))
        .then((list) {
      _pending.remove(key);
      _patches[key] = list;
      revision++;
    }, onError: (Object _) => _pending.remove(key)));
  }
}

List<ResourceNode> _buildPatch(
  ({TerrainSampler sampler, PatchKey key, List<SceneryKeepout> keepouts}) job,
) => [
      for (final o
          in sceneryObjects(job.sampler, job.key, keepouts: job.keepouts))
        ?nodeFromScenery(o),
    ];

/// Un objeto de la escenografía como nodo. El pino es la especie 0
/// (resina). Las piedras se pican (`recursos.md` §5.12): alto = su cima
/// sobre el suelo, `scale` = su ancho.
ResourceNode? nodeFromScenery(SceneryObject o) {
  if (o.kind == SceneryObjectKind.rock) {
    return ResourceNode(
      id: o.id,
      kind: NodeKind.rock,
      base: o.base,
      up: o.up,
      height: o.height,
      trunkRadius: 0,
      scale: o.scale,
    );
  }
  final species = o.species;
  // Los troncos caídos aún no son recurso (`scenery_v2.md` §16.3).
  if (species == null || species == PlantKind.log) return null;
  final tree = o.kind == SceneryObjectKind.tree;
  if (tree && o.trunkRadius <= 0) return null;
  return ResourceNode(
    id: o.id,
    kind: tree ? NodeKind.tree : NodeKind.bush,
    species: species == PlantKind.pine ? 0 : species.index + 1,
    base: o.base,
    up: o.up,
    height: o.height,
    // Alto y radio ya vienen en unidades del mundo.
    trunkRadius: tree ? o.trunkRadius : 0.05,
    stemTop: tree ? o.stemTop : 0,
    scale: tree ? 1 : o.scale,
    hasBerries: o.hasBerries,
  );
}
