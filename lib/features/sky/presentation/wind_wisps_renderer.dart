import 'dart:typed_data';

import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../../app/render_layers.dart';
import '../domain/cloud_field.dart';
import '../domain/wind_wisps.dart';

/// Dibuja los hilos de viento de [WindWisps] (`clouds.md` §9). La malla es
/// fija (una tira por hilo) y la mueve `wind_wisps.fmat`.
class WindWispsRenderer {
  WindWispsRenderer._(this._material, this.root);

  static const _segments = 28;

  static Future<WindWispsRenderer> create() async {
    final material = await loadFmatMaterial('assets/materials/wind_wisps.fmat');
    material.parameters.setVec3('wind', CloudField.wind);
    const count = 8;
    const perWisp = (_segments + 1) * 2;
    final positions = Float32List(count * perWisp * 3);
    final normals = Float32List(count * perWisp * 3);
    final colors = Float32List(count * perWisp * 4);
    final indices = <int>[];
    for (var i = 0; i < count; i++) {
      for (var k = 0; k <= _segments; k++) {
        for (var side = 0; side < 2; side++) {
          final v = i * perWisp + k * 2 + side;
          normals[v * 3 + 1] = 1;
          colors
            ..[v * 4] = i.toDouble()
            ..[v * 4 + 1] = k / _segments
            ..[v * 4 + 2] = side == 0 ? -1 : 1
            ..[v * 4 + 3] = 1;
        }
        if (k < _segments) {
          final b = i * perWisp + k * 2;
          indices.addAll([b, b + 1, b + 2, b + 1, b + 3, b + 2]);
        }
      }
    }
    final data = MeshData.build(
      positions: positions,
      normals: normals,
      colors: colors,
      indices: Uint32List.fromList(indices),
    );
    final node =
        Node(
            name: 'wind-wisps',
            mesh: Mesh(MeshGeometry.fromMeshData(data), material),
          )
          ..shadowCastingMode = ShadowCastingMode.off
          ..layers = RenderLayers.clouds;
    return WindWispsRenderer._(material, node);
  }

  final PreprocessedMaterial _material;
  final WindWisps _wisps = WindWisps();

  /// Se pone sobre el viajero (el shader calcula cada punto en el mundo).
  final Node root;

  /// Fuerza con la que se ven ahora (0..1).
  double strength = 0;

  /// Solo `--foto-vuelo` (`criaturas.md` §20.9.6): la misma foto sin los
  /// hilos, para saber si una raya es un hilo o parte de la montura.
  static bool debugHidden = false;

  /// Vida (s) de los hilos que empezaron a verse (`audio.md` §10.4).
  List<double> takeBirths() => _wisps.takeBirths();

  /// [strength]: 0..1 (de noche y muy arriba se apagan). [breeze]: la
  /// ráfaga del clima (0..1); null, el reloj de `Breeze` (`audio.md` §9.5).
  void update({
    required double time,
    required vm.Vector3 player,
    required vm.Vector3 camera,
    required double strength,
    double? breeze,
  }) {
    root.localTransform = vm.Matrix4.translation(player);
    root.visible = strength > 0.01 && !debugHidden;
    this.strength = strength;
    _wisps.update(time, player, CloudField.wind, breeze: breeze);
    final active = _wisps.active(time);
    _material.parameters
      ..setVec3('camera', camera)
      ..setFloat('strength', strength);
    for (var i = 0; i < active.length; i++) {
      _material.parameters.setVec4('wisp$i', active[i]);
    }
  }
}
