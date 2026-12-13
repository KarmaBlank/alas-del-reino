import 'dart:io';
import 'dart:math' as math;
import 'dart:typed_data';

import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../../app/render_layers.dart';
import '../../sky/domain/cloud_field.dart';
import '../domain/rain_box.dart';
import 'shelter_uniforms.dart';

/// Lluvia y nieve alrededor de la cámara (`clima.md` §10.3): una sola malla
/// fija de [drops] rectángulos que mueve `rain.fmat`. Una llamada de
/// dibujo; sin lluvia el nodo no se dibuja.
class RainRenderer {
  RainRenderer._(this._material, this.root);

  /// Gotas en la caja (con lluvia plena se ven todas).
  static const drops = 6000;

  static Future<RainRenderer> create() async {
    final material = await loadFmatMaterial('assets/materials/rain.fmat');
    final box = RainBox().size;
    final positions = Float32List(drops * 4 * 3);
    final normals = Float32List(drops * 4 * 3);
    final colors = Float32List(drops * 4 * 4);
    final indices = Uint32List(drops * 6);
    // Siempre las mismas gotas (no importa la semilla del mundo: es solo
    // el dibujo de la lluvia).
    final rnd = math.Random(1234);
    for (var i = 0; i < drops; i++) {
      final x = rnd.nextDouble() * box, y = rnd.nextDouble() * box;
      final z = rnd.nextDouble() * box;
      final seed = rnd.nextDouble(), seed2 = rnd.nextDouble();
      for (var k = 0; k < 4; k++) {
        final v = i * 4 + k;
        positions
          ..[v * 3] = x
          ..[v * 3 + 1] = y
          ..[v * 3 + 2] = z;
        normals[v * 3 + 1] = 1;
        colors
          ..[v * 4] = k < 2 ? 0 : 1
          ..[v * 4 + 1] = k.isEven ? -1 : 1
          ..[v * 4 + 2] = seed
          ..[v * 4 + 3] = seed2;
      }
      final b = i * 4;
      indices.setAll(i * 6, [b, b + 1, b + 2, b + 1, b + 3, b + 2]);
    }
    final data = MeshData.build(
      positions: positions,
      normals: normals,
      colors: colors,
      indices: indices,
    );
    final node = Node(
      name: 'rain',
      mesh: Mesh(MeshGeometry.fromMeshData(data), material),
    )
      ..shadowCastingMode = ShadowCastingMode.off
      // Fuera del espejo del agua (como las nubes).
      ..layers = RenderLayers.clouds
      ..visible = false;
    return RainRenderer._(material, node);
  }

  /// `WL_GOTAS_FUERTES=1`: gotas opacas, solo para revisar en fotos
  /// dónde caen (`clima.md` §10.11).
  static final bool _strong =
      Platform.environment['WL_GOTAS_FUERTES'] == '1';

  final PreprocessedMaterial _material;
  final RainBox _box = RainBox();

  /// El nodo (la malla va de 0 a B; se pone en la esquina de la caja para
  /// que el recorte por vista la encuentre).
  final Node root;

  final vm.Vector3 _lastCamera = vm.Vector3.zero();
  bool _hasLast = false;
  final vm.Vector3 _camVel = vm.Vector3.zero();

  /// Avanza la lluvia: [rain] y [snow] 0..1, [wind] 0..1 (el viento del
  /// clima), [color] la luz que reciben las gotas (cielo), [hidden] la
  /// apaga (bajo el agua).
  void update({
    ShelterUniforms? shelter,
    required double dt,
    required double time,
    required vm.Vector3 camera,
    required double rain,
    required double snow,
    required double wind,
    required vm.Vector3 color,
    bool hidden = false,
  }) {
    final amount = math.max(rain, snow);
    final on = amount > 0.01 && !hidden;
    root.visible = on;
    // La velocidad de la cámara (para estirar las gotas al volar).
    if (_hasLast && dt > 0) {
      final v = (camera - _lastCamera)..scale(1 / dt);
      // Un salto (teletransporte, cambio de cámara) no cuenta.
      if (v.length > 80) v.setZero();
      _camVel.setFrom(_camVel + (v - _camVel) * math.min(1.0, dt * 8));
    }
    _lastCamera.setFrom(camera);
    _hasLast = true;
    if (!on) return;
    // Bajo techo no caen (`clima.md` §10.11).
    shelter?.applyTo(_material);
    final up = camera.normalized();
    final snowy = amount > 0 ? snow / amount : 0.0;
    final fall = RainBox.rainFall +
        (RainBox.snowFall - RainBox.rainFall) * snowy;
    // El viento del clima, a favor del de las nubes y sin componente
    // vertical; los copos se lo llevan más.
    final w = CloudField.wind - up * CloudField.wind.dot(up);
    if (w.length2 > 0) w.normalize();
    w.scale((0.3 + 1.6 * wind) * (1 + snowy));
    _box.update(dt, up, w, fall);
    final rel = _box.velocity - _camVel;
    final box = _box.size;
    root.localTransform =
        vm.Matrix4.translation(camera - vm.Vector3.all(box / 2));
    // Lluvia fina: pocas gotas y tenues; tormenta: todas.
    final shown = math.min(1.0, 0.15 + 0.85 * amount);
    _material.parameters
      ..setVec3('center', camera)
      ..setVec3('shift', _box.shift(camera))
      ..setVec3('velocity', rel)
      ..setVec4(
          'params', vm.Vector4(box, shown, snowy, RainBox.streak(rel.length)))
      ..setVec4(
          'tint',
          vm.Vector4(color.x, color.y, color.z,
              math.min(1.0, (0.22 + 0.2 * amount) * (_strong ? 3 : 1))))
      ..setFloat('time', time);
  }
}
