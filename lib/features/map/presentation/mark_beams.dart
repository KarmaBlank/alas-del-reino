import 'dart:math' as math;

import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../domain/map_marks.dart';

/// Los haces de luz de las marcas (`mapa_y_marcas.md` §5.2): una columna
/// vertical del color del ícono (el material de los santuarios), que se
/// afina con la distancia para verse como una línea y se apaga al llegar.
class MarkBeams {
  MarkBeams(this.scene) {
    for (final icon in MarkIcon.values) {
      loadFmatMaterial('assets/materials/beam.fmat').then((m) {
        final c = icon.rgb;
        m.parameters.setVec4(
          'tint',
          vm.Vector4(
            ((c >> 16) & 0xFF) / 255,
            ((c >> 8) & 0xFF) / 255,
            (c & 0xFF) / 255,
            0.55,
          ),
        );
        _mats[icon] = m;
      });
    }
  }

  final Scene scene;
  final Map<MarkIcon, PreprocessedMaterial> _mats = {};
  final Map<int, Node> _nodes = {};
  Geometry? _cylinder;

  /// Alto del haz (u).
  static const height = 300.0;

  /// A esta distancia se empieza a apagar; a [_gone], ya no está.
  static const _near = 40.0, _gone = 15.0;

  /// Ancho (radio, u) para que se vea como una línea a cualquier
  /// distancia.
  static double widthAt(double distance) => math.max(1.5, 0.004 * distance);

  /// Cada cuadro: los haces de [marks] con `beam`, vistos desde [camera].
  void update(
    List<MapMark> marks,
    vm.Vector3 camera,
    double time,
    double Function(vm.Vector3 dir) surface,
  ) {
    for (final m in _mats.values) {
      m.parameters
        ..setFloat('time', time)
        ..setVec3('camera', camera);
    }
    final want = <int>{};
    for (final mark in marks) {
      if (!mark.beam) continue;
      final mat = _mats[mark.icon];
      if (mat == null) continue;
      want.add(mark.id);
      final node = _nodes.putIfAbsent(mark.id, () {
        final n = Node(
          name: 'haz-marca',
          mesh: Mesh(
            _cylinder ??= CylinderGeometry(
              bottomRadius: 1,
              topRadius: 1,
              height: 1,
              radialSegments: 12,
              bottomCap: false,
              topCap: false,
            ),
            mat,
          ),
        )..shadowCastingMode = ShadowCastingMode.off;
        scene.add(n);
        return n;
      });
      final up = mark.dir;
      final base = up * surface(up);
      final d = (base - camera).length;
      // Al llegar se afina hasta desaparecer (no encandila).
      final t = ((d - _gone) / (_near - _gone)).clamp(0.0, 1.0);
      final w = widthAt(d) * t * t * (3 - 2 * t);
      node
        ..visible = w > 0.01
        ..position = base + up * (height / 2)
        ..rotation = vm.Quaternion.fromTwoVectors(vm.Vector3(0, 1, 0), up)
        ..scale = vm.Vector3(w, height, w);
    }
    final gone = _nodes.keys.where((id) => !want.contains(id)).toList();
    for (final id in gone) {
      scene.remove(_nodes.remove(id)!);
    }
  }

  void dispose() {
    for (final n in _nodes.values) {
      scene.remove(n);
    }
    _nodes.clear();
  }
}
