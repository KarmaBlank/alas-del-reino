import 'dart:math' as math;

import 'package:vector_math/vector_math.dart' as vm;

/// Apuntar el lance y leerlo (`pesca_y_cocina.md` §4.2.6): hacia dónde
/// sale, la marca de dónde caerá, el tamaño del corcho, los anillos de
/// agua y los avisos de cada final. Dart puro; la vista solo dibuja.
abstract final class CastGuide {
  /// Largo mínimo del adelante de la cámara aplanado para usarlo.
  static const minFlat = 0.05;

  /// Anillo de dónde caerá: radio base y cuánto crece con la carga (u).
  static const ringBase = 0.25, ringGrow = 0.35;

  /// Puntos del anillo (el último repite el primero).
  static const ringPoints = 24;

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

  /// Alcance del lance (u en el suelo desde el viajero, §4.2.7): el
  /// mínimo y el tope con la carga llena.
  static const minReach = 1.5, maxReach = 14.0;

  /// Paso del rayo de la mira y bisecciones contra la superficie.
  static const rayStep = 0.25, raySplits = 6;

  /// Hondura máxima para pescar parado en el agua (u, la cintura).
  static const wadeMaxDepth = 0.12;

  /// Alcance con la carga [power] (0..1).
  static double reach(double power) =>
      minReach + (maxReach - minReach) * power.clamp(0.0, 1.0);

  /// Se puede pescar: a pie, tocando suelo y, si estás en el agua, con
  /// hondura ≤ [wadeMaxDepth] (§4.2.7).
  static bool canFish(
          {required bool onFoot,
          required bool grounded,
          required bool inWater,
          required double depth}) =>
      onFoot && grounded && (!inWater || depth <= wadeMaxDepth);

  /// Dónde cae el corcho (§4.2.7), en [out] (un punto; la vista lo baja
  /// a la superficie). Rayo desde [eye] por [look] (unitario) contra
  /// [surface] (radio de la superficie por dirección unitaria); [from]
  /// es el viajero, [bodyFwd] su adelante y [up] su arriba.
  static void target(
      vm.Vector3 eye,
      vm.Vector3 look,
      vm.Vector3 from,
      vm.Vector3 bodyFwd,
      vm.Vector3 up,
      double power,
      double Function(vm.Vector3 unitDir) surface,
      vm.Vector3 out) {
    final r = reach(power);
    final flat = vm.Vector3.zero();
    direction(look, bodyFwd, up, flat);
    final hit = vm.Vector3.zero();
    if (_ray(eye, look, from, up, r, surface, hit)) {
      final d = _flat(hit, from, up);
      if (d >= minReach) {
        out.setFrom(hit);
        return;
      }
      // Muy cerca (mirando a los pies): a 1,5 u hacia donde pegó.
      final dir = (hit - from)..addScaled(up, -(hit - from).dot(up));
      if (dir.length2 > 1e-12) flat.setFrom(dir.normalized());
      out
        ..setFrom(from)
        ..addScaled(flat, minReach);
      return;
    }
    out
      ..setFrom(from)
      ..addScaled(flat, r);
  }

  static double _flat(vm.Vector3 p, vm.Vector3 from, vm.Vector3 up) {
    final v = p - from;
    return (v..addScaled(up, -v.dot(up))).length;
  }

  /// Marcha el rayo hasta pasar el alcance [r] (en el suelo): true y el
  /// punto en [out] si pega en la superficie antes.
  static bool _ray(vm.Vector3 eye, vm.Vector3 look, vm.Vector3 from,
      vm.Vector3 up, double r, double Function(vm.Vector3) surface,
      vm.Vector3 out) {
    bool below(vm.Vector3 p) => p.length <= surface(p.normalized());
    final p = vm.Vector3.zero();
    var lo = 0.0;
    // Más allá de esto el punto ya pasó el alcance en el suelo.
    final maxT = eye.distanceTo(from) + r + 2;
    for (var t = rayStep; t <= maxT; t += rayStep) {
      p
        ..setFrom(eye)
        ..addScaled(look, t);
      if (below(p)) {
        var hi = t;
        for (var i = 0; i < raySplits; i++) {
          final mid = (lo + hi) / 2;
          p
            ..setFrom(eye)
            ..addScaled(look, mid);
          if (below(p)) {
            hi = mid;
          } else {
            lo = mid;
          }
        }
        out
          ..setFrom(eye)
          ..addScaled(look, hi);
        return _flat(out, from, up) <= r;
      }
      lo = t;
    }
    return false;
  }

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
