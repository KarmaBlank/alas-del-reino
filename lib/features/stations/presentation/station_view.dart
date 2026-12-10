import 'dart:math' as math;

import 'package:flutter_scene/scene.dart' hide ParticleSystem;
import 'package:vector_math/vector_math.dart' as vm;

import '../../../app/render_layers.dart';
import '../../resources/presentation/particles.dart';

/// Lo que se ve de las estaciones que trabajan (`estaciones.md` §3): la
/// barra de progreso sobre la estación, el fuego y el humo del horno y
/// las chispas del yunque. Un solo sistema de partículas para todas.
class StationView {
  StationView(Scene scene) {
    root.add(particles.root);
    particles.root.layers = RenderLayers.clouds;
    for (final c in particles.root.children) {
      c.layers = RenderLayers.clouds;
    }
    _back = Node(
        name: 'estacion-barra',
        mesh: Mesh(CuboidGeometry(vm.Vector3(1, 1, 1)), _backMat))
      ..shadowCastingMode = ShadowCastingMode.off
      ..layers = RenderLayers.clouds
      ..visible = false;
    _fill = Node(
        name: 'estacion-avance',
        mesh: Mesh(CuboidGeometry(vm.Vector3(1, 1, 1)), _fillMat))
      ..shadowCastingMode = ShadowCastingMode.off
      ..layers = RenderLayers.clouds
      ..visible = false;
    root
      ..add(_back)
      ..add(_fill);
    scene.add(root);
  }

  final Node root = Node(name: 'estaciones');
  final ParticleSystem particles = ParticleSystem();
  late final Node _back, _fill;

  static final _backMat = UnlitMaterial()
    ..alphaMode = AlphaMode.blend
    ..baseColorFactor = vm.Vector4(0.12, 0.1, 0.08, 0.55);
  static final _fillMat = UnlitMaterial()
    ..baseColorFactor = vm.Vector4(1.0, 0.82, 0.4, 1);

  /// Ancho y grueso de la barra (u).
  static const barWidth = 0.22, barThick = 0.012;

  final math.Random _rng = math.Random(7);

  /// La barra de la estación más cercana que trabaja: sobre [at] (el pie
  /// de la estación) a [height] u, de cara a la [camera]. null: sin barra.
  void bar(vm.Vector3? at, vm.Vector3 up, double height, double progress,
      vm.Vector3 camera) {
    if (at == null) {
      _back.visible = false;
      _fill.visible = false;
      return;
    }
    final center = at + up * (height + 0.08);
    // De frente a la cámara, derecha con la base.
    var toCam = camera - center;
    toCam -= up * toCam.dot(up);
    if (toCam.length2 < 1e-8) toCam = vm.Vector3(1, 0, 0);
    toCam.normalize();
    final side = up.cross(toCam)..normalize();
    final rot = vm.Quaternion.fromRotation(
        vm.Matrix3.columns(side, up, toCam));
    final p = progress.clamp(0.0, 1.0).toDouble();
    _back
      ..visible = true
      ..position = center
      ..rotation = rot
      ..scale = vm.Vector3(barWidth + 0.01, barThick + 0.008, 0.004);
    _fill
      ..visible = p > 0.005
      // La parte llena crece desde la izquierda.
      ..position = center +
          side * (-(barWidth / 2) * (1 - p)) +
          toCam * 0.003
      ..rotation = rot
      ..scale = vm.Vector3(barWidth * p, barThick, 0.004);
  }

  /// La boca del horno: llamas vivas (y humo por la chimenea) a razón de
  /// [rate] 0..1 (1: trabajando; bajo: brasas).
  void kilnFire(vm.Vector3 mouth, vm.Vector3 chimney, vm.Vector3 up,
      double rate, double dt) {
    if (_rng.nextDouble() < dt * 30 * rate) {
      particles.flame(mouth, up, 0.55 + 0.35 * rate, bright: 1.2);
    }
    if (_rng.nextDouble() < dt * 6 * rate) particles.spark(mouth, up, 0.8);
    if (_rng.nextDouble() < dt * 2.5 * rate) particles.smoke(chimney, up);
  }

  /// Chispas de un martillazo en el yunque: 6–10 que saltan y caen.
  void anvilSparks(vm.Vector3 at, vm.Vector3 up) {
    particles.forgeSparks(at, up, 6 + _rng.nextInt(5));
  }

  /// Lascas de piedra en la mesa de cantero, virutas en la mesa de trabajo.
  void chips(vm.Vector3 at, vm.Vector3 up, {required bool stone}) {
    particles.chips(at, up, up,
        color: stone ? vm.Vector3(0.62, 0.6, 0.56) : null,
        count: 5,
        speed: 0.4,
        size: 0.8);
  }

  void update(double dt, vm.Vector3 camera) => particles.update(dt, camera);

  void dispose() {
    root.parent?.remove(root);
  }
}
