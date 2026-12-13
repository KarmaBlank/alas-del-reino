import 'dart:typed_data';

import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../resources/data/resource_meshes.dart';
import '../../resources/domain/planted_trees.dart';
import '../../resources/domain/resource_nodes.dart';
import '../../resources/domain/world_changes.dart';
import '../../scenery/data/plant_generator.dart';
import '../../scenery/data/scenery_placement.dart';
import '../../scenery/data/scenery_records.dart';
import '../../scenery/presentation/scenery_piece.dart';
import '../../scenery/presentation/scenery_renderer.dart';

/// Los árboles plantados (`recursos.md` §5.16) en el mundo: el brote
/// (una malla chica, la dibuja `CampView`) y el arbolito y el árbol con
/// **la misma malla y el mismo registro** que los de la escenografía
/// (mismo vaivén del viento, misma tala). El adulto es además un nodo de
/// árbol ([near]) y choca como los del mundo.
class PlantedTreesView implements ResourceNodeSource {
  PlantedTreesView(this.worldSeed, this._world) {
    SceneryRenderer.plantedRecords = _recordOf;
  }

  final int worldSeed;

  /// El estado del mundo (cambia al entrar a otro mundo en coop).
  final WorldChanges Function() _world;
  WorldChanges get world => _world();
  final Node root = Node(name: 'plantados');

  /// Hasta dónde se dibujan (u).
  static const showRange = 150.0;

  /// El registro del adulto de cada plantado (se arma una vez).
  final Map<int, _Adult> _adults = {};

  /// Lo que se dibuja de cada uno.
  final Map<int, _Shown> _shown = {};

  /// Las formas sólidas ya puestas.
  final Set<int> _solid = {};

  double _age = 0;

  /// Sube cuando un plantado llega a adulto (o deja de haber): quien
  /// guarda los nodos cercanos los vuelve a pedir.
  int revision = 0;
  int _adultCount = 0;

  void dispose() {
    if (identical(SceneryRenderer.plantedRecords, _recordOf)) {
      SceneryRenderer.plantedRecords = null;
    }
    final r = SceneryRenderer.current;
    for (final id in _solid) {
      r?.obstacles.remove(_solidKey(id));
    }
    _solid.clear();
    for (final s in _shown.values) {
      s.piece.dispose(root);
    }
    _shown.clear();
  }

  Float32List? _recordOf(int id) =>
      PlantedIds.isPlanted(id) ? _adultOf(id)?.record : null;

  _Adult? _adultOf(int id) {
    final have = _adults[id];
    if (have != null) return have;
    final t = world.planted[id];
    final r = SceneryRenderer.current;
    if (t == null || r == null) return null;
    final kind = PlantKind.values[t.kind.clamp(0, PlantKind.willow.index)];
    final seed = (id ^ (worldSeed * 7919)) & 0x3fffffff;
    final made = plantedTreeRecord(
      r.measures,
      kind,
      t.position,
      t.up,
      t.yaw,
      seed,
    );
    final rec = made.record;
    final proto = prototypeOf(rec, 0);
    final height = rec[29];
    final a = _Adult(
      rec,
      made.solids,
      ResourceNode(
        id: id,
        kind: NodeKind.tree,
        species: TreeSeeds.nodeSpeciesOf(t.kind),
        base: t.position,
        up: t.up,
        height: height,
        trunkRadius: rec[30],
        stemTop: height * plantStemShare(worldSeed, proto),
      ),
      proto,
    );
    return _adults[id] = a;
  }

  /// Los adultos cerca de [p] como nodos de árbol (la tala, §5.3).
  @override
  Iterable<ResourceNode> near(vm.Vector3 p, double radius) sync* {
    final r2 = radius * radius;
    for (final t in world.planted.values) {
      if (t.position.distanceToSquared(p) > r2) continue;
      if (!t.isAdult(_age)) continue;
      final a = _adultOf(t.id);
      if (a != null) yield a.node;
    }
  }

  /// Un cuadro: [age] es el reloj del mundo, [at] donde está el jugador.
  /// Devuelve los brotes a dibujar (id → matriz con su tamaño).
  Map<int, vm.Matrix4> update(double age, vm.Vector3 at) {
    _age = age;
    var adults = 0;
    for (final t in world.planted.values) {
      if (t.isAdult(age)) adults++;
    }
    if (adults != _adultCount) {
      _adultCount = adults;
      revision++;
    }
    final r = SceneryRenderer.current;
    final sprouts = <int, vm.Matrix4>{};
    final seen = <int>{};
    const r2 = showRange * showRange;
    for (final t in world.planted.values) {
      if (t.position.distanceToSquared(at) > r2) continue;
      final look = t.look(age);
      if (look.sprout > 0.001) {
        final (x, u, z) = frameAround(t.up, t.yaw);
        final k = look.sprout * ResourceMeshes.sproutScale;
        sprouts[t.id] = vm.Matrix4.columns(
          vm.Vector4(x.x * k, x.y * k, x.z * k, 0),
          vm.Vector4(u.x * k, u.y * k, u.z * k, 0),
          vm.Vector4(z.x * k, z.y * k, z.z * k, 0),
          vm.Vector4(t.position.x, t.position.y, t.position.z, 1),
        );
      }
      if (r == null) continue;
      // Talado: el tocón y el rebrote, como los del mundo (§5.6).
      final p = world.presenceOf(t.id, age);
      var k = look.tree;
      if (p.show == NodeShow.stump || p.show == NodeShow.gone) k = 0;
      if (p.show == NodeShow.growing) k *= p.growth;
      // Mientras tiene muesca o cae, lo dibuja la tala.
      if (r.cuts.hides(t.id)) k = 0;
      final adult = k > 0 ? _adultOf(t.id) : null;
      if (adult == null) continue;
      seen.add(t.id);
      final mesh = r.cuts.meshOf(adult.proto);
      if (mesh == null) continue;
      var s = _shown[t.id];
      if (s == null) {
        // La pieza es una capa con una sola malla: su prototipo es el 0.
        final rec = Float32List.fromList(adult.record)..[28] = 0;
        s = _shown[t.id] = _Shown(
          SceneryPiece(r.cuts.material, mesh, rec, root, 'plantado'),
        );
        s.scale = -1;
      }
      if ((s.scale - k).abs() > 0.002) {
        s.scale = k;
        s.piece.place(_scaled(adult.record, k));
      }
      // Choca solo el árbol entero y en pie.
      final solid = k >= 0.999 && p.show == NodeShow.present;
      if (solid && _solid.add(t.id)) {
        r.obstacles.put(_solidKey(t.id), adult.solids);
      } else if (!solid && _solid.remove(t.id)) {
        r.obstacles.remove(_solidKey(t.id));
      }
    }
    for (final id in _shown.keys.toList()) {
      if (seen.contains(id)) continue;
      _shown.remove(id)!.piece.dispose(root);
      if (_solid.remove(id)) r?.obstacles.remove(_solidKey(id));
    }
    // Lo que ya no existe (o se fue lejos) suelta su registro.
    _adults.removeWhere((id, _) => !world.planted.containsKey(id));
    return sprouts;
  }

  static Object _solidKey(int id) => ('plantado', id);

  /// La matriz del registro achicada [k] alrededor de su pie.
  static vm.Matrix4 _scaled(Float32List rec, double k) {
    final m = vm.Matrix4.fromList(rec.sublist(0, 16));
    for (var i = 0; i < 12; i++) {
      if (i % 4 == 3) continue;
      m.storage[i] *= k;
    }
    return m;
  }
}

class _Adult {
  _Adult(this.record, this.solids, this.node, this.proto);
  final Float32List record, solids;
  final ResourceNode node;
  final int proto;
}

class _Shown {
  _Shown(this.piece);
  final SceneryPiece piece;
  double scale = 0;
}
