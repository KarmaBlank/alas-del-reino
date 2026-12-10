import 'package:flutter/foundation.dart';
import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../../app/render_layers.dart';
import '../../mount/data/mesh_arrays.dart';
import '../../planet/domain/planet_config.dart';
import '../data/base_border_meshes.dart';
import '../domain/base_border.dart';
import '../domain/build_state.dart';

/// El borde de las bases en el mundo (`construccion.md` §4.1): postes con
/// banderín en el perímetro de las bases cercanas y, con el martillo o la
/// azada en la mano, un anillo claro en el suelo. Una malla por base (un
/// dibujo) que se arma en un isolate cuando el radio cambia; mientras, se
/// ve la de antes.
class BaseBorderView {
  final Node root = Node(name: 'bordes-base');

  final PhysicallyBasedMaterial _postMat = PhysicallyBasedMaterial()
    ..baseColorFactor = vm.Vector4(1, 1, 1, 1)
    ..roughnessFactor = 0.9;

  final UnlitMaterial _ringMat = UnlitMaterial()
    ..alphaMode = AlphaMode.blend
    ..baseColorFactor = vm.Vector4(1.0, 0.93, 0.7, 0.42);

  final Map<int, _Border> _borders = {};

  /// Cada tanto (s) mira qué bases están cerca y qué cambió.
  static const _every = 0.5;
  double _wait = 0;

  /// Sube al limpiar: lo que llega de un isolate de antes se tira.
  int _generation = 0;

  /// [ring]: con la herramienta de obra en la mano.
  void update(double dt, BuildState state, vm.Vector3 camera,
      PlanetConfig? config,
      {required bool ring}) {
    // El anillo aparece y se va en el mismo cuadro que la herramienta.
    for (final b in _borders.values) {
      b.ring?.visible = ring;
    }
    _wait -= dt;
    if (_wait > 0 || config == null) return;
    _wait = _every;
    final seen = <int>{};
    for (final base in state.bases.values) {
      // Las obras sobre un titán viajan: sin borde (`colosales.md` §11.3).
      if (base.carrier != null) continue;
      final radius = state.radiusOf(base.id);
      if (base.center.distanceTo(camera) > radius + BaseBorder.postsRange) {
        continue;
      }
      seen.add(base.id);
      final b = _borders[base.id] ??= _Border();
      final moved = b.center == null ||
          b.center!.distanceTo(base.center) > 0.01 ||
          (b.radius - radius).abs() > 0.2;
      if (moved) {
        b
          ..center = base.center.clone()
          ..radius = radius
          ..postsRev += 1
          ..ringRev += 1;
      }
      if (b.postsShown != b.postsRev && !b.postsBuilding) {
        _build(b, base, config, ring: false);
      }
      if (ring && b.ringShown != b.ringRev && !b.ringBuilding) {
        _build(b, base, config, ring: true);
      }
    }
    for (final id in _borders.keys.toList()) {
      if (seen.contains(id)) continue;
      _drop(_borders.remove(id)!);
    }
  }

  void _build(_Border b, BuildBase base, PlanetConfig config,
      {required bool ring}) {
    final rev = ring ? b.ringRev : b.postsRev;
    final gen = _generation;
    if (ring) {
      b.ringBuilding = true;
    } else {
      b.postsBuilding = true;
    }
    final f = base.frame;
    final BaseBorderJob job = (
      config: config,
      center: [f.center.x, f.center.y, f.center.z],
      up: [f.up.x, f.up.y, f.up.z],
      east: [f.east.x, f.east.y, f.east.z],
      radius: b.radius,
      base: base.id,
      ring: ring,
    );
    final at = f.center.clone();
    compute(buildBaseBorder, job).then((m) {
      if (gen != _generation) return;
      if (ring) {
        b.ringBuilding = false;
        b.ringShown = rev;
      } else {
        b.postsBuilding = false;
        b.postsShown = rev;
      }
      if (!identical(_borders[base.id], b)) return;
      _show(b, m, at, ring: ring);
    }, onError: (Object _) {
      if (ring) {
        b.ringBuilding = false;
      } else {
        b.postsBuilding = false;
      }
    });
  }

  void _show(_Border b, MeshArrays m, vm.Vector3 at, {required bool ring}) {
    final old = ring ? b.ring : b.posts;
    if (old != null) root.remove(old);
    final node = Node(
      name: ring ? 'anillo-base' : 'postes-base',
      mesh: Mesh(
          MeshGeometry.fromArrays(
            positions: m.positions,
            normals: m.normals,
            colors: m.colors,
            indices: m.indices,
            bounds: m.bounds,
            retainCpuData: false,
          ),
          ring ? _ringMat : _postMat),
    )..position = at;
    if (ring) {
      // Como los fantasmas: sin sombra y después de las nubes.
      node
        ..shadowCastingMode = ShadowCastingMode.off
        ..layers = RenderLayers.clouds
        ..visible = false;
      b.ring = node;
    } else {
      b.posts = node;
    }
    root.add(node);
  }

  void _drop(_Border b) {
    for (final n in [b.posts, b.ring]) {
      if (n != null) root.remove(n);
    }
  }

  void clear() {
    _borders.values.forEach(_drop);
    _borders.clear();
    _wait = 0;
    _generation++;
  }
}

class _Border {
  vm.Vector3? center;
  double radius = 0;
  Node? posts, ring;
  int postsRev = 0, ringRev = 0, postsShown = -1, ringShown = -1;
  bool postsBuilding = false, ringBuilding = false;
}
