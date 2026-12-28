import 'dart:math' as math;

import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../wildlife/data/part_mesh.dart';
import '../../wildlife/presentation/wild_view.dart';

/// Las riendas en tus manos mientras la aguantas (`progreso_doma.md` §3):
/// dos cuerdas que cuelgan de cada mano al costado de la cabeza. Con el
/// agarre se tensan. Las mismas en primera y tercera persona.
class ReinsView {
  ReinsView(Scene scene) {
    final m = PartMesh.tube();
    _batch = PartBatch(
      MeshGeometry.fromArrays(
        positions: m.positions,
        normals: m.normals,
        colors: m.colors,
        indices: m.indices,
        bounds: m.bounds,
        retainCpuData: false,
      ),
      PhysicallyBasedMaterial()
        ..vertexColorWeight = 1
        ..metallicFactor = 0
        ..roughnessFactor = 0.9,
      shadow: false,
    );
    scene.add(_batch.node);
  }

  late final PartBatch _batch;

  static const _segments = 10;

  /// Fibra clara, cuero y cuero negro (en luz lineal).
  static const colors = [0x8A6A2A, 0x5A2A10, 0x1C1512];

  bool _shown = false;

  void hide() {
    if (!_shown) return;
    _shown = false;
    _batch
      ..begin()
      ..end();
  }

  /// [level] 1–3; [hand] la mano 0 (izquierda) y la 1; [head] el centro de la cabeza y [side] hacia su derecha
  /// con su medio ancho; [taut] 0 flojas, 1 tensas.
  void show({
    required int level,
    required vm.Vector3 Function(int i) hand,
    required vm.Vector3 head,
    required vm.Vector3 side,
    required vm.Vector3 up,
    required double taut,
    required vm.Vector3 eye,
  }) {
    if (level <= 0) return hide();
    _shown = true;
    final rgb = colors[level - 1];
    _batch.begin();
    for (var i = 0; i < 2; i++) {
      final from = hand(i);
      final to = head + side * (i == 0 ? -1.0 : 1.0);
      final d = from.distanceTo(to);
      final sag = d * (0.16 * (1 - taut) + 0.01);
      vm.Vector3 at(double t) =>
          from + (to - from) * t - up * (4 * sag * t * (1 - t));
      final w = math.max(0.011, 0.0025 * from.distanceTo(eye));
      var a = at(0);
      for (var k = 1; k <= _segments; k++) {
        final b = at(k / _segments);
        final over = (b - a) * 0.03;
        _batch.stretch(a - over, b + over, w, rgb);
        a = b;
      }
    }
    _batch.end();
  }
}
