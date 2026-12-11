import 'dart:typed_data';

import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../../app/render_layers.dart';
import '../../camp/data/ground_decal_mesh.dart';
import '../domain/wet_patch.dart';

class _Patch {
  _Patch(this.rule, this.at, this.node);
  final WetPatch rule;
  final vm.Vector3 at;
  final Node node;
  double builtRadius = -1;
}

/// Las manchas de tierra mojada donde cayó el agua del balde
/// (`water.md` §12.12): una mancha oscura pegada al suelo que crece
/// mientras el charco se abre y se aclara de a poco cuando el agua ya se
/// fue. Pocas (≤ [WetPatch.maxPatches]), sin sombras, una llamada cada
/// una.
class WetPatches {
  WetPatches(this.root);

  final Node root;
  final List<_Patch> _live = [];

  /// Cuántas se ven (pruebas y fotos).
  int get count => _live.length;

  static final vm.Vector3 _tint = vm.Vector3(0.1, 0.12, 0.13);

  /// Moja el suelo en [at] (sobre el suelo) a [now] s.
  void add(vm.Vector3 at, double now) {
    if (_live.length >= WetPatch.maxPatches) {
      root.remove(_live.removeAt(0).node);
    }
    final node = Node(name: 'tierra-mojada')
      ..layers = RenderLayers.clouds
      ..shadowCastingMode = ShadowCastingMode.off;
    root.add(node);
    _live.add(_Patch(WetPatch(now), at.clone(), node));
  }

  /// Avanza a [now]: [wet] dice si todavía hay agua encima de un punto;
  /// [surface] da el radio del suelo en una dirección unitaria.
  void step(double now,
      {required bool Function(vm.Vector3 at) wet,
      required double Function(vm.Vector3 dir) surface}) {
    for (final p in _live.toList()) {
      final r = p.rule;
      if (wet(p.at)) r.wetAt = now;
      if (r.done(now)) {
        root.remove(p.node);
        _live.remove(p);
        continue;
      }
      final rad = r.radius(now);
      if ((rad - p.builtRadius).abs() > 0.04) {
        p.builtRadius = rad;
        _build(p, rad, surface);
      }
      final m = p.node.mesh?.primitives.first.material;
      if (m is UnlitMaterial) {
        m.baseColorFactor =
            vm.Vector4(_tint.x, _tint.y, _tint.z, r.alpha(now));
      }
    }
  }

  void _build(_Patch p, double rad, double Function(vm.Vector3) surface) {
    final up = p.at.normalized();
    final d = GroundDecalMesh.build(
      center: p.at,
      up: up,
      major: vm.Vector3.zero(),
      rMajor: rad,
      rMinor: rad * 0.85,
      surface: surface,
      rings: 4,
      segments: 14,
      lift: 0.015,
    );
    final n = d.pos.length ~/ 3;
    final old = p.node.mesh?.primitives.first.material;
    final mat = old is UnlitMaterial
        ? old
        : (UnlitMaterial()
          ..alphaMode = AlphaMode.blend
          ..baseColorFactor = vm.Vector4(_tint.x, _tint.y, _tint.z, 0));
    p.node
      ..mesh = Mesh(
          MeshGeometry.fromArrays(
            positions: Float32List.fromList(d.pos),
            normals: Float32List.fromList(
                [for (var i = 0; i < n; i++) ...[up.x, up.y, up.z]]),
            colors: Float32List.fromList(d.col),
            indices: d.idx,
            bounds: vm.Aabb3.minMax(
                vm.Vector3.all(-rad - 0.5), vm.Vector3.all(rad + 0.5)),
            retainCpuData: false,
          ),
          mat)
      ..position = p.at.clone();
  }

  void dispose() {
    for (final p in _live) {
      root.remove(p.node);
    }
    _live.clear();
  }
}
