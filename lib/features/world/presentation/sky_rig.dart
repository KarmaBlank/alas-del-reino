import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

/// Cielo y sol para un mundo redondo.
///
/// El cielo físico del motor supone que "arriba" es siempre +Y. En un planeta,
/// arriba es la dirección desde el centro hacia ti, así que cada cuadro se
/// rota el cielo (`environmentTransform`) para que su +Y coincida con tu
/// arriba local. El sol queda fijo en el mundo: al rodear el planeta ves
/// atardeceres y noches de verdad.
class SkyRig {
  SkyRig(this.scene, {required vm.Vector3 sunDirection})
    : sunDirection = sunDirection.normalized() {
    // Cielo de degradado: estilizado y predecible, con colores elegidos a
    // mano. Bajo el horizonte usa casi el mismo tono que el horizonte, porque
    // desde el aire el horizonte real del planeta queda más abajo.
    _sky = GradientSkySource(
      sunDirection: this.sunDirection,
      zenithColor: vm.Vector3(0.10, 0.27, 0.68),
      horizonColor: vm.Vector3(0.55, 0.70, 0.90),
      groundColor: vm.Vector3(0.42, 0.55, 0.74),
      sunColor: vm.Vector3(6.0, 5.2, 4.0),
      sunSharpness: 900,
    );
    _light = DirectionalLight(
      direction: -this.sunDirection,
      intensity: 3.0,
      castsShadow: true,
      shadowMaxDistance: 60,
      shadowSoftness: 0.15,
    );
    scene
      ..skybox = Skybox(_sky)
      // La luz ambiental se re-hornea cada medio segundo: la altura del sol
      // cambia despacio mientras viajas.
      ..skyEnvironment = SkyEnvironment(
        _sky,
        refresh: SkyEnvironmentRefresh.interval,
        interval: const Duration(milliseconds: 500),
      )
      ..directionalLight = _light;
  }

  final Scene scene;

  /// Dirección hacia el sol, en coordenadas del mundo.
  final vm.Vector3 sunDirection;

  late final GradientSkySource _sky;
  late final DirectionalLight _light;

  static final vm.Vector3 _yUp = vm.Vector3(0, 1, 0);

  /// Orienta el cielo para quien está parado con su "arriba" en [localUp].
  void update(vm.Vector3 localUp) {
    final up = localUp.normalized();
    // Rotación mundo → cielo que lleva el arriba local a +Y.
    final toSky = vm.Quaternion.fromTwoVectors(up, _yUp).asRotationMatrix();
    scene.environmentTransform = toSky;
    _sky.sunDirection = toSky.transformed(sunDirection);

    // Luz directa según la altura del sol en el cielo local.
    final elevation = sunDirection.dot(up);
    final day = _smoothstep(-0.08, 0.12, elevation);
    final golden = 1 - _smoothstep(0.0, 0.35, elevation);
    _light
      ..intensity = 3.0 * day
      ..color = vm.Vector3(1.0, 0.96 - 0.25 * golden, 0.9 - 0.45 * golden)
      ..castsShadow = day > 0.05;
  }

  static double _smoothstep(double e0, double e1, double x) {
    final t = ((x - e0) / (e1 - e0)).clamp(0.0, 1.0);
    return t * t * (3 - 2 * t);
  }
}
