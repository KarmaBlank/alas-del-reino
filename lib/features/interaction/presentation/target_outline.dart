import 'dart:math' as math;
import 'dart:typed_data';

import 'package:flutter_scene/scene.dart' hide ParticleSystem;
import 'package:vector_math/vector_math.dart' as vm;

import '../../../app/render_layers.dart';

/// El brillo de borde del objetivo único (`recursos.md` §5.1): un aro de
/// luz cálida, suave por dentro y por fuera, siempre de cara a la cámara,
/// que rodea la silueta de lo que la E va a usar.
///
/// Dos nodos como máximo (el que entra y el que sale con fundido): 2
/// draws de un material sin luz, sin sombra y sin reflejo. Sin objetivo
/// no se dibuja nada.
class TargetOutline {
  TargetOutline(this.scene) {
    final geo = _ringGeometry();
    _a = _Slot(geo);
    _b = _Slot(geo);
    for (final s in [_a, _b]) {
      scene.add(s.node);
    }
  }

  final Scene scene;
  late _Slot _a, _b;

  /// Segundos para encender y para apagar (§5.1).
  static const fadeIn = 0.2, fadeOut = 0.15;

  /// Cuánto más grande que el objeto va la cresta del aro.
  static const _grow = 1.08;

  /// Alfa máximo: sutil, nunca opaco.
  static const _maxAlpha = 0.42;

  /// Sin aro (las tomas para las redes, `trailer.md` §6.2.1).
  static bool hidden = false;

  double _clock = 0;

  /// El que se enciende ([_a]) y el que se apaga ([_b]).
  _Slot get _on => _a;

  /// Sigue al objetivo [key] en [point] de tamaño [radius] (null: sin
  /// objetivo). Se llama cada cuadro.
  void update(
    double dt, {
    required Object? key,
    required vm.Vector3? point,
    required double radius,
    required vm.Vector3 camera,
  }) {
    _clock += dt;
    if (hidden) key = null;
    if (key != _on.key) {
      if (key != null && key == _b.key) {
        // Volvió al de recién: se cruza el fundido sin saltos.
        _swap();
      } else {
        // El de ahora pasa a apagarse; el nuevo nace en 0.
        _swap();
        _a
          ..key = key
          ..alpha = 0
          ..placed = false;
      }
    }
    if (key != null && point != null && point.x.isFinite) {
      _a.target(point, radius);
      _a.alpha = math.min(1, _a.alpha + dt / fadeIn);
    } else {
      _a.alpha = math.max(0, _a.alpha - dt / fadeOut);
    }
    _b.alpha = math.max(0, _b.alpha - dt / fadeOut);
    if (_b.alpha <= 0) _b.key = null;
    _a.draw(dt, camera, _clock);
    _b.draw(dt, camera, _clock);
  }

  void _swap() {
    final t = _a;
    _a = _b;
    _b = t;
  }

  void dispose() {
    for (final s in [_a, _b]) {
      scene.remove(s.node);
    }
  }

  /// Un anillo plano en XY (normal +Z) de radio 1, fino: la cresta en 1 y
  /// bordes que se desvanecen hacia 0,9 y 1,12.
  static MeshGeometry _ringGeometry() {
    const segments = 40;
    const radii = [0.9, 1.0, 1.12];
    const alphas = [0.0, 1.0, 0.0];
    final pos = <double>[], nor = <double>[], col = <double>[];
    for (var r = 0; r < radii.length; r++) {
      for (var k = 0; k < segments; k++) {
        final t = k * 2 * math.pi / segments;
        pos.addAll([math.cos(t) * radii[r], math.sin(t) * radii[r], 0]);
        nor.addAll([0, 0, 1]);
        col.addAll([1, 1, 1, alphas[r]]);
      }
    }
    final idx = <int>[];
    for (var r = 0; r < radii.length - 1; r++) {
      final o = r * segments, p = o + segments;
      for (var k = 0; k < segments; k++) {
        final n = (k + 1) % segments;
        // Las dos caras: el aro siempre mira a la cámara, pero así no
        // depende del sentido del giro.
        idx.addAll([o + k, o + n, p + k, o + n, p + n, p + k]);
        idx.addAll([o + k, p + k, o + n, o + n, p + k, p + n]);
      }
    }
    return MeshGeometry.fromArrays(
      positions: Float32List.fromList(pos),
      normals: Float32List.fromList(nor),
      colors: Float32List.fromList(col),
      indices: idx,
      bounds: vm.Aabb3.minMax(vm.Vector3(-1.4, -1.4, -0.1),
          vm.Vector3(1.4, 1.4, 0.1)),
      retainCpuData: false,
    );
  }
}

class _Slot {
  _Slot(MeshGeometry geo)
      : material = UnlitMaterial()
          ..alphaMode = AlphaMode.blend
          ..baseColorFactor = vm.Vector4(1, 0.88, 0.6, 0) {
    node = Node(name: 'objetivo-borde', mesh: Mesh(geo, material))
      ..shadowCastingMode = ShadowCastingMode.off
      // Fuera del reflejo del agua (como lo demás de la fase 3).
      ..layers = RenderLayers.clouds
      ..visible = false;
  }

  final UnlitMaterial material;
  late final Node node;
  Object? key;
  double alpha = 0;
  bool placed = false;
  final vm.Vector3 _pos = vm.Vector3.zero(), _want = vm.Vector3.zero();

  // De trabajo: sin reservar memoria en cada cuadro.
  final vm.Vector3 _toCam = vm.Vector3.zero(),
      _at = vm.Vector3.zero(),
      _scale = vm.Vector3.zero();
  final vm.Quaternion _rot = vm.Quaternion.identity();
  final vm.Matrix4 _m = vm.Matrix4.identity();
  static final vm.Vector3 _zAxis = vm.Vector3(0, 0, 1);
  double _radius = 0.1, _wantRadius = 0.1;

  void target(vm.Vector3 point, double radius) {
    _want.setFrom(point);
    _wantRadius = math.max(0.03, radius);
    if (!placed) {
      placed = true;
      _pos.setFrom(_want);
      _radius = _wantRadius;
    }
  }

  void draw(double dt, vm.Vector3 camera, double clock) {
    if (alpha <= 0.001) {
      if (node.visible) node.visible = false;
      return;
    }
    // Sigue al objetivo con suavidad (los puntos llegan a 20 Hz).
    final k = 1 - math.exp(-18 * dt);
    _pos.x += (_want.x - _pos.x) * k;
    _pos.y += (_want.y - _pos.y) * k;
    _pos.z += (_want.z - _pos.z) * k;
    _radius += (_wantRadius - _radius) * k;
    final toCam = _toCam
      ..setFrom(camera)
      ..sub(_pos);
    final dist = toCam.length;
    if (dist < 1e-5) return;
    toCam.scale(1 / dist);
    // El aro va detrás del objeto (lejos de la cámara): el propio objeto
    // lo tapa donde se cruzan y solo se ve el borde alrededor de la
    // silueta, sin cubrir el cuerpo. Se agranda para verse del mismo
    // tamaño desde la cámara.
    final back = math.min(_radius * 0.9, dist * 0.5);
    _at
      ..setFrom(_pos)
      ..addScaled(toCam, -back);
    final persp = (dist + back) / dist;
    // Respira apenas, para que se lea como luz y no como calcomanía.
    final s = _radius *
        TargetOutline._grow *
        persp *
        (1 + 0.03 * math.sin(clock * 3));
    final smooth = alpha * alpha * (3 - 2 * alpha);
    material.baseColorFactor
        .setValues(1, 0.9, 0.65, TargetOutline._maxAlpha * smooth);
    _setFromTwo(_rot, toCam);
    _scale.setValues(s, s, s);
    _m.setFromTranslationRotationScale(_at, _rot, _scale);
    node
      ..visible = true
      ..localTransform = _m;
  }

  /// Gira +Z hasta [to] (unitario) sin reservar memoria.
  static void _setFromTwo(vm.Quaternion q, vm.Vector3 to) {
    // q = (Z × to, 1 + Z·to), normalizado; con to ≈ −Z, media vuelta en X.
    final w = 1 + to.dot(_zAxis);
    if (w < 1e-6) {
      q.setValues(1, 0, 0, 0);
      return;
    }
    q.setValues(-to.y, to.x, 0, w);
    q.normalize();
  }
}
