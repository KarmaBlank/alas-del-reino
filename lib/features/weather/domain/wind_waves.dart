import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

/// Las olas de la brisa (`clima.md` §11.7, TABLERO 17): bandas que corren
/// por el prado a favor del viento, siempre (también en calma, más
/// suaves), y que mecen el pasto y las copas al pasar. Las ráfagas de
/// [WindField] van encima.
///
/// En el planeta, el rumbo del viento proyectado en el suelo cambia de un
/// lugar a otro, y a 12 500 u del centro la GPU no tiene precisión para
/// `dot(posición, rumbo)`. Así que las olas se miden **relativas a la
/// cámara**, sobre el rumbo del suelo de ahí ([axis]), y la fase de la
/// cámara se acumula aquí en doble precisión a medida que se mueve
/// ([advance]). Al moverse, la ola de un punto fijo no salta (prueba
/// `wind_waves_test.dart`).
///
/// El shader (`grass_tiles.fmat` y `scenery.fmat`, `BreezeWave`) hace la
/// misma cuenta que [at].
class WindWaves {
  /// Número de onda (rad/u) y pulsación (rad/s) de la ola principal: cada
  /// ~21 u, corre a 5 u/s.
  static const k1 = 0.3, w1 = 1.5;

  /// La marejada que la hace subir y bajar (cada ~110 u, más lenta).
  static const k2 = 0.057, w2 = 0.45;

  /// De costado: la ola no es una raya recta de lado a lado (cada ~80 u).
  static const k3 = 0.078;

  /// El rumbo del viento en el suelo de la cámara (unitario).
  final Vector3 axis = Vector3(1, 0, 0);

  /// El costado (unitario, en el suelo).
  final Vector3 side = Vector3(0, 0, 1);

  /// Fases en la cámara (rad, ya en 0..2π): principal, marejada, costado.
  double phase1 = 0, phase2 = 0, phase3 = 0;

  // Lo andado a favor del viento y de costado (doble precisión).
  double _along = 0, _across = 0;
  Vector3? _last;

  /// Avanza a la cámara [camera] al tiempo [time] con el rumbo del mundo
  /// [wind] (el de las nubes).
  void advance(Vector3 camera, double time, Vector3 wind) {
    final up = camera.normalized();
    final w = wind - up * wind.dot(up);
    if (w.length2 > 1e-10) {
      w.normalize();
      axis.setFrom(w);
      side.setFrom(up.cross(w)..normalize());
    }
    final last = _last;
    if (last != null) {
      final d = camera - last;
      // Un salto grande (teletransporte): empezar de nuevo no se nota.
      if (d.length < 500) {
        _along += d.dot(axis);
        _across += d.dot(side);
      }
    }
    _last = camera.clone();
    phase1 = _wrap(k1 * _along - w1 * time);
    phase2 = _wrap(k2 * _along - w2 * time);
    phase3 = _wrap(k3 * _across);
  }

  /// La ola (0..1) en [rel], la posición relativa a la cámara.
  double at(Vector3 rel) => valueAt(rel.dot(axis), rel.dot(side),
      phase1, phase2, phase3);

  /// La misma cuenta que `BreezeWave` del shader: [along] y [across] en u
  /// desde la cámara.
  static double valueAt(
      double along, double across, double p1, double p2, double p3) {
    final bend = math.sin(k3 * across + p3) * 1.6;
    final band = math.sin(k1 * along + p1 + bend);
    final crest = _smooth(-0.1, 1.0, band);
    final swell = 0.5 + 0.5 * math.sin(k2 * along + p2 + 0.5 * bend);
    return crest * crest * (0.35 + 0.65 * swell);
  }

  /// Cuánto se nota la ola con el viento de fondo [base] (0..1): en calma
  /// también corre, más suave.
  static double amplitude(double base) => 0.45 + 0.55 * _smooth(0, 0.6, base);

  static double _wrap(double a) {
    const tau = 2 * math.pi;
    final r = a % tau;
    return r < 0 ? r + tau : r;
  }

  static double _smooth(double a, double b, double x) {
    final t = ((x - a) / (b - a)).clamp(0.0, 1.0);
    return t * t * (3 - 2 * t);
  }
}
