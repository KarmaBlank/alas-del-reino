import 'dart:math' as math;

import 'package:vector_math/vector_math.dart' as vm;

/// Apuntar el lance y leerlo (`pesca_y_cocina.md` §4.2.6): hacia dónde
/// sale, la marca de dónde caerá, el tamaño del corcho, los anillos de
/// agua y los avisos de cada final. Dart puro; la vista solo dibuja.
abstract final class CastGuide {
  /// Largo mínimo del adelante de la cámara aplanado para usarlo.
  static const minFlat = 0.05;

  /// Anillo de dónde caerá: radio base y cuánto crece con la carga (u).
  static const ringBase = 0.15, ringGrow = 0.25;

  /// Colores del anillo: agua y tierra.
  static const ringWater = 0xcfeefc, ringLand = 0xe04a3a;

  /// Escala del corcho por u de distancia a la cámara (nunca < 1).
  static const bobberPerDist = 0.3;

  /// Anillo de agua al caer: de [splashFrom] a [splashTo] u en
  /// [splashSec] s. Esperando, uno chico cada [idleEvery] s hasta
  /// [idleTo] u.
  static const splashFrom = 0.05, splashTo = 0.6, splashSec = 0.8;
  static const idleEvery = 1.5, idleTo = 0.3;

  /// Lo que dura el cartel de un final (s).
  static const noticeSec = 2.5;

  static const landText = 'Cayó en tierra: apunta al agua';
  static const escapedText = 'Se escapó… prueba otra vez';
  static const nothingText = 'Nada picó… prueba otra vez';

  /// Dirección del lance en [out]: el adelante de la cámara [camFwd]
  /// aplanado contra [up]; si queda muy corto (mira recto abajo o
  /// arriba), [bodyFwd] aplanado.
  static void direction(vm.Vector3 camFwd, vm.Vector3 bodyFwd, vm.Vector3 up,
      vm.Vector3 out) {
    out
      ..setFrom(camFwd)
      ..addScaled(up, -camFwd.dot(up));
    if (out.length < minFlat) {
      out
        ..setFrom(bodyFwd)
        ..addScaled(up, -bodyFwd.dot(up));
    }
    if (out.length2 < 1e-12) out.setFrom(bodyFwd);
    out.normalize();
  }

  /// Radio del anillo de dónde caerá con la carga [power] (0..1).
  static double ringRadius(double power) =>
      ringBase + ringGrow * power.clamp(0.0, 1.0);

  /// Escala del corcho visto a [dist] u de la cámara.
  static double bobberScale(double dist) =>
      math.max(1.0, bobberPerDist * dist);

  /// Anillo de agua [t] s después de caer: (radio, opacidad 0..1).
  static (double, double) splashRing(double t) {
    final x = (t / splashSec).clamp(0.0, 1.0);
    final ease = 1 - (1 - x) * (1 - x);
    return (splashFrom + (splashTo - splashFrom) * ease, 1 - x);
  }

  /// Anillo chico de la espera, [t] s después de caer (después del de
  /// caída): (radio, opacidad).
  static (double, double) idleRing(double t) {
    if (t < splashSec) return (0, 0);
    final x = ((t - splashSec) % idleEvery) / idleEvery;
    return (splashFrom + (idleTo - splashFrom) * x, 1 - x);
  }

  /// Texto del cartel para un final perdido por [reason] (la del
  /// minijuego).
  static String lostNotice(String reason) => switch (reason) {
        'Se fue sin picar' => escapedText,
        'Cayó en tierra' => landText,
        _ => reason,
      };
}
