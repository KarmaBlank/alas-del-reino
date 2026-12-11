import 'dart:typed_data';

import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../camp/presentation/camp_view.dart' show noReflection;
import '../../resources/data/scenery_tree_source.dart';
import '../../resources/domain/resource_nodes.dart';
import '../../world/data/planet_flight_world.dart';
import '../domain/leaf_drift.dart';
import '../domain/wind_field.dart';

/// El planeta como mundo de las hojas: suelo y agua del vuelo. La
/// corriente es cero hasta que Granja exponga la suya (`clima.md` §11.6).
class PlanetLeafWorld implements LeafWorld {
  PlanetLeafWorld(this.world);
  final PlanetFlightWorld world;

  /// La corriente del agua en un punto (u/s); null: quieta.
  static vm.Vector3 Function(vm.Vector3 p)? current;

  @override
  double surfaceRadius(vm.Vector3 dir) => world.surfaceRadius(dir);

  @override
  bool isWater(vm.Vector3 dir) => world.isWater(dir);

  @override
  vm.Vector3 currentAt(vm.Vector3 p) => current?.call(p) ?? vm.Vector3.zero();
}

/// Dibuja las hojas y briznas de [LeafDrift] (`clima.md` §11.6): una sola
/// malla instanciada sin luz (una hojita de dos caras), con el color
/// apagado de noche. Los árboles cercanos salen del mismo reparto que la
/// escenografía, una vez por segundo.
class LeafDriftRenderer {
  LeafDriftRenderer(this.world, {int capacity = 128})
      : drift = LeafDrift(capacity: capacity),
        _leafWorld = PlanetLeafWorld(world),
        _trees = SceneryTreeSource(world.sampler) {
    _mesh = InstancedMesh(geometry: _leafGeo(), material: _mat);
    for (var i = 0; i < capacity; i++) {
      _mesh.addInstance(_zero, color: vm.Vector4.zero());
    }
    root.add(Node(name: 'hojas-instancias')
      ..addComponent(InstancedMeshComponent(_mesh))
      ..shadowCastingMode = ShadowCastingMode.off
      ..layers = noReflection);
  }

  final PlanetFlightWorld world;
  final LeafDrift drift;
  final PlanetLeafWorld _leafWorld;
  final SceneryTreeSource _trees;
  final Node root = Node(name: 'hojas');
  late final InstancedMesh _mesh;

  /// `--sin-hojas`: apagadas (para comparar).
  static bool enabled = true;

  /// Hasta dónde se buscan árboles (u) y cuántos como mucho.
  static const treeRange = 9.0, maxTrees = 24;

  late final UnlitMaterial _mat = UnlitMaterial()
    ..alphaMode = AlphaMode.blend
    ..baseColorFactor = vm.Vector4(1, 1, 1, 1);

  static final _zero = vm.Matrix4.zero();
  final vm.Matrix4 _m = vm.Matrix4.identity();
  final vm.Vector4 _c = vm.Vector4.zero();
  final vm.Quaternion _q = vm.Quaternion.identity();
  final vm.Vector3 _s = vm.Vector3.zero();

  List<LeafSource> _sources = const [];
  double _treeClock = 1e9;

  /// Colores de hoja (verde, amarillo, naranja) y de brizna.
  static final _tints = [
    vm.Vector3(0.34, 0.55, 0.2),
    vm.Vector3(0.78, 0.68, 0.22),
    vm.Vector3(0.8, 0.42, 0.16),
  ];
  static final _grass = vm.Vector3(0.45, 0.66, 0.26);

  /// Calidad (`render_quality.md`): menos hojas en Baja.
  set low(bool v) {
    drift
      ..maxActive = v ? 48 : drift.capacity
      ..maxResting = v ? 24 : 56
      ..maxAir = v ? 16 : 28
      ..maxBlades = v ? 4 : 8;
  }

  /// Avanza y dibuja. [wind] el viento del clima en la cámara y [gustAt]
  /// la ráfaga en un punto; [light] 0..1 cuánto las alumbra (de noche
  /// casi nada).
  void update(
    double dt, {
    required vm.Vector3 camera,
    required WindSample wind,
    required double Function(vm.Vector3 p) gustAt,
    required double light,
    bool visible = true,
  }) {
    if (!enabled || !visible) {
      if (root.visible) root.visible = false;
      return;
    }
    root.visible = true;
    _treeClock += dt;
    if (_treeClock > 1) {
      _treeClock = 0;
      _sources = _near(camera);
    }
    drift.update(dt,
        camera: camera,
        world: _leafWorld,
        sources: _sources,
        wind: wind,
        gustAt: gustAt);
    _draw(light);
  }

  List<LeafSource> _near(vm.Vector3 camera) {
    final list = <ResourceNode>[];
    for (final n in _trees.near(camera, treeRange)) {
      if (n.kind == NodeKind.tree || n.kind == NodeKind.bush) list.add(n);
    }
    if (list.length > maxTrees) {
      list.sort((a, b) => a.base
          .distanceToSquared(camera)
          .compareTo(b.base.distanceToSquared(camera)));
      list.removeRange(maxTrees, list.length);
    }
    return [
      for (final n in list)
        LeafSource(n.base, n.up, n.height, bush: n.kind == NodeKind.bush),
    ];
  }

  void _draw(double light) {
    final shade = 0.22 + 0.78 * light;
    for (var i = 0; i < drift.capacity; i++) {
      final l = drift.leaves[i];
      final a = l.alpha;
      if (a <= 0.002) {
        _mesh.setInstanceTransform(i, _zero);
        continue;
      }
      final up = l.pos.normalized();
      if (l.mode == LeafMode.air) {
        _q.setAxisAngle(l.axis, l.spin);
      } else {
        // Acostada en el suelo o el agua, girada sobre su arriba.
        final lay = vm.Quaternion.fromTwoVectors(vm.Vector3(0, 0, 1), up);
        _q
          ..setAxisAngle(up, l.spin)
          ..setFrom(_q * lay);
      }
      if (l.grass) {
        _s.setValues(0.0035, 0.022, 1);
      } else {
        _s.setValues(0.011, 0.014, 1);
      }
      _m.setFromTranslationRotationScale(l.pos, _q, _s);
      _mesh.setInstanceTransform(i, _m);
      final col = l.grass ? _grass : _tints[l.tint];
      // Más oscura en el suelo (a la sombra del pasto) y en el agua.
      final k = shade * (l.mode == LeafMode.air ? 1.0 : 0.85);
      _mesh.setInstanceColor(
          i, _c..setValues(col.x * k, col.y * k, col.z * k, a));
    }
  }

  /// Una hojita en el plano XY: rombo alargado (punta arriba), las dos
  /// caras.
  static MeshGeometry _leafGeo() {
    const pts = [
      0.0, 0.5, 0.0, //
      -0.5, 0.0, 0.0, //
      0.0, -0.5, 0.0, //
      0.5, 0.0, 0.0, //
    ];
    final pos = <double>[...pts, ...pts];
    final nor = <double>[
      for (var i = 0; i < 4; i++) ...[0.0, 0.0, 1.0],
      for (var i = 0; i < 4; i++) ...[0.0, 0.0, -1.0],
    ];
    final col = <double>[for (var i = 0; i < 8; i++) ...[1.0, 1.0, 1.0, 1.0]];
    return MeshGeometry.fromArrays(
      positions: Float32List.fromList(pos),
      normals: Float32List.fromList(nor),
      colors: Float32List.fromList(col),
      indices: const [0, 1, 2, 0, 2, 3, 4, 6, 5, 4, 7, 6],
      bounds:
          vm.Aabb3.minMax(vm.Vector3(-0.5, -0.5, -0.05), vm.Vector3(0.5, 0.5, 0.05)),
      retainCpuData: false,
    );
  }

  /// Para las fotos: cuántas vuelan, en el suelo y en el agua.
  String get census {
    var air = 0, ground = 0, water = 0;
    for (final l in drift.leaves) {
      switch (l.mode) {
        case LeafMode.air:
          air++;
        case LeafMode.ground:
          ground++;
        case LeafMode.water:
          water++;
        case LeafMode.off:
          break;
      }
    }
    return '$air en el aire, $ground en el suelo, $water en el agua';
  }
}
