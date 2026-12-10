import 'dart:math' as math;

import 'package:vector_math/vector_math.dart' as vm;

import 'trailer_plan.dart';

/// La subida del tráiler v2 (`trailer.md` §3): sale tierra adentro, sube
/// atravesando nubes, en lo alto da la vuelta y queda mirando al lago,
/// encima de una nube alta (la caída la cruza). En el plano, una curva de
/// Bézier cuadrática; en alto, la curva de [TrailerPlan.climbAltitude].
class ClimbPath {
  ClimbPath({
    required this.p0,
    required this.p1,
    required this.p2,
    required this.fromAlt,
    required this.radius,
    this.toAlt = TrailerPlan.releaseAboveSea,
  });

  /// Puntos de control en el planeta (a nivel del mar).
  final vm.Vector3 p0, p1, p2;
  final double fromAlt, toAlt, radius;

  /// Dónde va el ave con [k] 0..1.
  vm.Vector3 at(double k) {
    final s = _along(k);
    final dir = (p0 * ((1 - s) * (1 - s)) +
            p1 * (2 * (1 - s) * s) +
            p2 * (s * s))
        .normalized();
    return dir * (radius + altitude(k));
  }

  double altitude(double k) =>
      fromAlt + (toAlt - fromAlt) * TrailerPlan.smooth(k);

  /// El avance por la curva: arranca y termina suave, como la altura.
  static double _along(double k) {
    final c = k.clamp(0.0, 1.0);
    return 0.5 * c + 0.5 * TrailerPlan.smooth(c);
  }

  /// Hacia dónde va en el plano con [k] (unitario).
  vm.Vector3 heading(double k) {
    final a = at(math.max(0, k - 0.01)), b = at(math.min(1, k + 0.01));
    final up = at(k).normalized();
    final d = b - a;
    final f = d - up * d.dot(up);
    if (f.length2 < 1e-10) {
      return ((p1 - p0) - up * (p1 - p0).dot(up))..normalize();
    }
    return f..normalize();
  }

  /// La mejor subida desde [start] (en el mundo): entre rumbos tierra
  /// adentro ([away], lo contrario de donde mira el lago), la que más
  /// nube cruza subiendo y deja más nube alta debajo del punto donde se
  /// suelta, un poco a favor del sol ([sunFlat], unitario). [low] y
  /// [high]: densidad de las dos capas en un punto a un tiempo (segundos
  /// desde ahora).
  static ({ClimbPath path, double clouds, double below}) plan({
    required vm.Vector3 start,
    required vm.Vector3 away,
    required vm.Vector3 sunFlat,
    required double radius,
    required double seconds,
    required double Function(vm.Vector3 p, double t) low,
    required double Function(vm.Vector3 p, double t) high,
  }) {
    final up = start.normalized();
    final e1 = _tangent(up), e2 = up.cross(e1)..normalize();
    final base = up * radius;
    final fromAlt = start.length - radius;
    ({ClimbPath path, double clouds, double below})? best;
    var bestScore = -1e9;
    for (var i = 0; i < 24; i++) {
      final a = i / 24 * 2 * math.pi;
      final h = e1 * math.cos(a) + e2 * math.sin(a);
      if (h.dot(away) < 0.35) continue;
      final side = up.cross(h)..normalize();
      for (final reach in const [260.0, 360.0, 460.0]) {
        for (final turn in const [-1.0, 1.0]) {
          final path = ClimbPath(
            p0: base,
            p1: base + h * (reach * 1.15),
            p2: base + h * (reach * 0.55) + side * (reach * 0.45 * turn),
            fromAlt: fromAlt,
            radius: radius,
          );
          var clouds = 0.0;
          for (var s = 1; s <= 40; s++) {
            final k = s / 40;
            final p = path.at(k);
            final t = k * seconds;
            clouds += math.max(low(p, t), high(p, t));
          }
          // Lo que cruza al caer: la columna bajo donde se suelta.
          final top = path.at(1);
          final dir = top.normalized();
          var below = 0.0;
          for (var alt = 360.0; alt <= 640; alt += 20) {
            below += high(dir * (radius + alt), seconds + 2);
          }
          for (var alt = 60.0; alt <= 170; alt += 15) {
            below += 0.5 * low(dir * (radius + alt), seconds + 6);
          }
          final sun = math.max(0.0, h.dot(sunFlat));
          final score = clouds + 1.2 * below + 1.5 * sun;
          if (score > bestScore) {
            bestScore = score;
            best = (path: path, clouds: clouds, below: below);
          }
        }
      }
    }
    return best!;
  }

  static vm.Vector3 _tangent(vm.Vector3 up) {
    final a = up.x.abs() < 0.9 ? vm.Vector3(1, 0, 0) : vm.Vector3(0, 1, 0);
    return (a - up * a.dot(up))..normalize();
  }
}
