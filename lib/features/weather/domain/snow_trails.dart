import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

/// Un tramo de huella en la nieve (`clima.md` §10.8): de [a] a [b], de
/// ancho [width] (u, medio ancho), hecho al tiempo [time] (el último
/// paso). Los angostos (el viajero) se dibujan como pisadas; los anchos
/// (criaturas, el ave posada), como surco.
class SnowTrail {
  SnowTrail(this.a, this.b, this.width, this.time);
  final Vector3 a;
  Vector3 b;
  final double width;
  double time;

  double get length => (b - a).length;
}

/// Las huellas recientes en la nieve: pocas ([capacity]) y cerca de la
/// cámara, para que el shader del terreno baje la nieve ahí. Cada cosa
/// que pisa ([step]) alarga su tramo abierto hasta [maxLength] o hasta
/// doblar; al levantarse (vuela, nada) se cierra. La nieve que cae las
/// va rellenando: se borran a los [refill] s (más rápido si nieva).
///
/// Es solo dibujo, de cada PC: los demás se ven porque sus posiciones ya
/// llegan por la red; no viaja nada nuevo.
class SnowTrails {
  /// Tramos como mucho (los uniformes del shader, `terrain.fmat`).
  static const capacity = 16;

  /// Largo máximo de un tramo (u) y paso mínimo para alargarlo.
  static const maxLength = 1.2, minStep = 0.04;

  /// Más que esto de giro (coseno) cierra el tramo y abre otro.
  static const bendCos = 0.94;

  /// Un salto más largo que esto (teletransporte, red) no deja huella.
  static const maxJump = 1.5;

  /// Segundos hasta rellenarse sin nevar y nevando fuerte.
  static const refill = 150.0, refillSnowing = 35.0;

  final List<SnowTrail> trails = [];
  final Map<Object, SnowTrail> _open = {};
  final Map<Object, Vector3> _last = {};

  /// [id] está en [p]: si [touching] (pisa nieve), deja huella de medio
  /// ancho [width]; si no, se cierra su tramo.
  void step(
    Object id,
    Vector3 p, {
    required double width,
    required bool touching,
    required double time,
  }) {
    final last = _last[id];
    _last[id] = p.clone();
    if (!touching || last == null || (p - last).length > maxJump) {
      _open.remove(id);
      return;
    }
    final open = _open[id];
    if (open != null && trails.contains(open)) {
      final moved = (p - open.b).length;
      if (moved < minStep) {
        open.time = time;
        return;
      }
      final dirOld = open.b - open.a;
      final dirNew = p - open.b;
      final straight =
          dirOld.length2 < 1e-8 ||
          dirOld.normalized().dot(dirNew.normalized()) > bendCos;
      if (straight && (p - open.a).length <= maxLength) {
        open
          ..b = p.clone()
          ..time = time;
        return;
      }
      // Dobló o ya es largo: el tramo nuevo empieza donde acabó el otro.
      _start(id, open.b.clone(), p, width, time);
      return;
    }
    if ((p - last).length < minStep) {
      _start(id, last.clone(), last.clone(), width, time);
      return;
    }
    _start(id, last.clone(), p, width, time);
  }

  void _start(Object id, Vector3 a, Vector3 b, double width, double time) {
    final t = SnowTrail(a, b.clone(), width, time);
    trails.add(t);
    _open[id] = t;
    if (trails.length > capacity) {
      final old = trails.removeAt(0);
      _open.removeWhere((_, v) => identical(v, old));
    }
  }

  /// Olvida a [id] (se fue del mundo).
  void forget(Object id) {
    _open.remove(id);
    _last.remove(id);
  }

  /// Cuánto se nota cada tramo (1 recién hecho, 0 ya relleno) con [snowing]
  /// (0..1) cayendo.
  static double freshness(SnowTrail t, double time, {double snowing = 0}) {
    final span = refill + (refillSnowing - refill) * snowing.clamp(0.0, 1.0);
    return (1 - (time - t.time) / span).clamp(0.0, 1.0);
  }

  /// Borra los rellenos y los que quedaron a más de [far] u de [camera].
  void prune(
    double time,
    Vector3 camera, {
    double snowing = 0,
    double far = 60,
  }) {
    trails.removeWhere(
      (t) =>
          freshness(t, time, snowing: snowing) <= 0 ||
          (t.b - camera).length > far,
    );
    _open.removeWhere((_, v) => !trails.contains(v));
  }

  /// Cuánto bajó la nieve en [p] (0..1): dentro de algún tramo, su
  /// frescura (lo mismo que dibuja el shader, sin el dibujo de pisadas).
  double pressedAt(Vector3 p, double time, {double snowing = 0}) {
    var best = 0.0;
    for (final t in trails) {
      final ab = t.b - t.a;
      final l2 = ab.length2;
      final u = l2 < 1e-10 ? 0.0 : ((p - t.a).dot(ab) / l2).clamp(0.0, 1.0);
      final d = (t.a + ab * u - p).length;
      if (d > t.width) continue;
      best = math.max(best, freshness(t, time, snowing: snowing));
    }
    return best;
  }
}
