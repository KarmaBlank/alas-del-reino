import 'dart:math' as math;
import 'dart:typed_data';

import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../../app/render_layers.dart';

/// Rayitas de viento que pasan junto a la cámara a toda velocidad
/// (`flight.md`). Las mueve `assets/materials/wind_lines.fmat`; aquí solo
/// se arma la malla una vez y se le pasa cada cuadro qué tan rápido vas.
class WindLines {
  WindLines._(this._material, this.root);

  static const _count = 48;

  static Future<WindLines> create() async {
    final material = await loadFmatMaterial(
      'assets/materials/wind_lines.fmat',
    );
    final rng = math.Random(11);
    final positions = Float32List(_count * 4 * 3);
    final normals = Float32List(_count * 4 * 3);
    final colors = Float32List(_count * 4 * 4);
    final indices = <int>[];
    for (var i = 0; i < _count; i++) {
      // En un anillo alrededor de la mirada (el centro queda libre para
      // ver al viajero), empezando delante de la cámara.
      final angle = rng.nextDouble() * 2 * math.pi;
      final radius = 0.9 + rng.nextDouble() * 2.6;
      final x = math.cos(angle) * radius;
      final y = math.sin(angle) * radius * 0.7;
      const z = 10.0;
      final seed = rng.nextDouble();
      for (var k = 0; k < 4; k++) {
        final v = i * 4 + k;
        positions
          ..[v * 3] = x
          ..[v * 3 + 1] = y
          ..[v * 3 + 2] = z;
        normals[v * 3 + 2] = -1;
        colors
          ..[v * 4] = seed
          ..[v * 4 + 1] = k < 2 ? 0 : 1 // punta / cola
          ..[v * 4 + 2] = k.isEven ? -1 : 1 // lado
          ..[v * 4 + 3] = 1;
      }
      final b = i * 4;
      indices.addAll([b, b + 1, b + 2, b + 1, b + 3, b + 2]);
    }
    final data = MeshData.build(
      positions: positions,
      normals: normals,
      colors: colors,
      indices: Uint32List.fromList(indices),
    );
    final node =
        Node(
            name: 'wind-lines',
            mesh: Mesh(MeshGeometry.fromMeshData(data), material),
          )
          ..shadowCastingMode = ShadowCastingMode.off
          // Fuera del espejo del agua, como las nubes.
          ..layers = RenderLayers.clouds;
    return WindLines._(material, node);
  }

  final PreprocessedMaterial _material;

  /// Va pegada a la cámara.
  final Node root;

  /// [camera] es la transformación de la cámara en el mundo (mira a +Z);
  /// [speed01] 0 a rapidez de crucero, 1 a la máxima.
  void update({
    required vm.Matrix4 camera,
    required double time,
    required double speed01,
  }) {
    root.localTransform = camera;
    final forward = camera.transform3(vm.Vector3(0, 0, 1)) -
        camera.getTranslation();
    final right = camera.transform3(vm.Vector3(1, 0, 0)) -
        camera.getTranslation();
    // Solo se notan pasando cierta rapidez (y nunca de golpe).
    final strength = ((speed01 - 0.3) / 0.7).clamp(0.0, 1.0);
    root.visible = strength > 0.001;
    _material.parameters
      ..setFloat('time', time)
      ..setFloat('strength', strength)
      ..setVec3('flow', -forward.normalized())
      ..setVec3('side', right.normalized());
  }
}
