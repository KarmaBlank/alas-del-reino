import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

/// Un aro de viento (`coop_loop.md` §3): se pasa cruzando su plano por
/// dentro.
class RaceRing {
  RaceRing(this.center, this.normal);

  final Vector3 center;

  /// Hacia dónde se cruza (sentido de la carrera).
  final Vector3 normal;

  /// Radio del aro. Generoso: el ave mide 2–4 u de punta a punta.
  static const radius = 4.5;
}

/// Un circuito cerrado de aros alrededor de un punto de salida. Sale solo
/// de la salida, el frente y el terreno: con el mismo planeta, todos
/// arman el mismo circuito.
class RaceCourse {
  RaceCourse._(this.rings, this.start, this.forward);

  final List<RaceRing> rings;

  /// Centro de la línea de salida (en el aire) y hacia dónde se sale.
  final Vector3 start;
  final Vector3 forward;

  static const ringCount = 10;

  /// Largo del circuito: un óvalo de ~150 × 90 u con curvas en S, a
  /// 12–24 u sobre el suelo (unos 40 s volando).
  static const length = 150.0, width = 90.0;

  /// Altura de la salida sobre el suelo.
  static const startHeight = 14.0;

  /// [groundRadius]: distancia del centro del planeta al suelo en esa
  /// dirección (normalizada).
  factory RaceCourse.around({
    required Vector3 position,
    required Vector3 forward,
    required double Function(Vector3 dir) groundRadius,
  }) {
    final up = position.normalized();
    final f = (forward - up * forward.dot(up)).normalized();
    final r = up.cross(f)..normalize();
    final base = position.length;

    // Un punto del óvalo en el plano tangente: a = 0 es la salida.
    Vector3 flat(double a) =>
        up * base +
        f * (length / 2 * (1 - math.cos(a))) +
        r * (width / 2 * math.sin(a) + 18 * math.sin(3 * a));

    // Lo sube sobre el suelo más alto de alrededor (sin aros en la roca).
    Vector3 lift(Vector3 p, double height) {
      final dir = p.normalized();
      final side = dir.cross(f).normalized();
      var ground = groundRadius(dir);
      for (final o in [f * 8, f * -8, side * 8, side * -8]) {
        ground = math.max(ground, groundRadius((p + o).normalized()));
      }
      return dir * (ground + height);
    }

    double heightAt(double a) => 18 + 6 * math.sin(2 * a + 1);
    Vector3 at(double a) => lift(flat(a), heightAt(a));

    final rings = <RaceRing>[];
    for (var k = 1; k <= ringCount; k++) {
      final a = 2 * math.pi * k / ringCount;
      final c = at(a);
      final tangent = (at(a + 0.02) - at(a - 0.02))..normalize();
      rings.add(RaceRing(c, tangent));
    }
    final start = lift(flat(0), startHeight);
    return RaceCourse._(rings, start, f);
  }

  /// Dónde va el jugador [slot] en la línea de salida (de a dos, uno al
  /// lado del otro, detrás de la línea).
  Vector3 slot(int slot) {
    final up = start.normalized();
    final r = up.cross(forward)..normalize();
    final side = (slot.isEven ? -1 : 1) * 3.0;
    final back = 4.0 + 5.0 * (slot ~/ 2);
    return start + r * side - forward * back;
  }

  /// Si ir de [from] a [to] cruza el aro [i] por dentro y en su sentido.
  bool crosses(int i, Vector3 from, Vector3 to) {
    final ring = rings[i];
    final s0 = (from - ring.center).dot(ring.normal);
    final s1 = (to - ring.center).dot(ring.normal);
    if (!(s0 < 0 && s1 >= 0)) return false;
    final t = s0 / (s0 - s1);
    final hit = from + (to - from) * t;
    return hit.distanceTo(ring.center) <= RaceRing.radius * 1.2;
  }
}

/// El avance de un jugador: qué aro le toca y sus tiempos.
class RaceProgress {
  RaceProgress(this.course);

  final RaceCourse course;

  /// El próximo aro (== cantidad de aros: terminó).
  int next = 0;

  /// Tiempo al pasar cada aro (segundos desde la largada).
  final List<double> splits = [];

  bool get finished => next >= course.rings.length;
  double? get finishTime => finished ? splits.last : null;

  /// Se movió de [from] a [to] en el tiempo [time] de carrera. Devuelve
  /// el aro que pasó, o `null`. Saltarse un aro no descalifica: hay que
  /// volver a él (los de más adelante no cuentan).
  int? advance(Vector3 from, Vector3 to, double time) {
    if (finished) return null;
    if (!course.crosses(next, from, to)) return null;
    splits.add(time);
    return next++;
  }

  /// Distancia al próximo aro (para ordenar a los que van en el mismo).
  double distanceToNext(Vector3 at) =>
      finished ? 0 : at.distanceTo(course.rings[next].center);
}

/// Reglas de la carrera (`coop_loop.md` §3): impulso al pasar un aro, más
/// para el último (ayuda suave), y rebufo detrás de otro.
abstract final class RaceRules {
  /// Rapidez que da pasar un aro (u/s).
  static const ringBoost = 4.0;

  /// Extra para el que va último (si hay más de uno corriendo).
  static const lastBoost = 2.5;

  static double boostFor({required int place, required int racers}) =>
      ringBoost + (racers > 1 && place == racers ? lastBoost : 0);

  /// Rebufo: hasta este largo detrás de otro.
  static const draftRange = 14.0;

  /// Aceleración máxima del rebufo (u/s²), pegado detrás.
  static const draftAccel = 4.0;

  /// Aceleración por ir detrás de alguno de [others], volando hacia
  /// [forward] desde [me]: más fuerte cuanto más cerca y más alineado.
  static double draft(Vector3 me, Vector3 forward, Iterable<Vector3> others) {
    var best = 0.0;
    for (final o in others) {
      final d = o - me;
      final dist = d.length;
      if (dist < 1.5 || dist > draftRange) continue;
      final align = d.dot(forward) / dist;
      if (align < 0.85) continue;
      final strength = (1 - dist / draftRange) * (align - 0.85) / 0.15;
      best = math.max(best, strength);
    }
    return draftAccel * best.clamp(0.0, 1.0);
  }

  /// El lugar (1 = primero) de quien lleva [next] aros y está a [dist] del
  /// próximo, entre [others] (aros, distancia). Los que terminaron se
  /// ordenan aparte por tiempo.
  static int placeOf(
    ({int next, double dist}) me,
    Iterable<({int next, double dist})> others,
  ) {
    var place = 1;
    for (final o in others) {
      if (o.next > me.next || (o.next == me.next && o.dist < me.dist)) {
        place++;
      }
    }
    return place;
  }
}

/// Cuenta regresiva: «3», «2», «1», «¡Ya!» (y nada después de 1 s).
String? countdownLabel(double secondsToStart) {
  if (secondsToStart > 3) return null;
  if (secondsToStart > 0) return '${secondsToStart.ceil()}';
  if (secondsToStart > -1) return '¡Ya!';
  return null;
}

/// «1:05,3»
String formatRaceTime(double seconds) {
  final s = math.max(0.0, seconds);
  final m = s ~/ 60;
  final rest = s - m * 60;
  final whole = rest.floor();
  final tenth = ((rest - whole) * 10).floor();
  return '$m:${whole.toString().padLeft(2, '0')},$tenth';
}
