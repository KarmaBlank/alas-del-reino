import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

/// A quién le pega la montura (`combate.md` §9.2). Dart puro.
///
/// En 3.ª persona montado la cámara no mira lo que tienes pegado al
/// costado: el cono no se mide desde la cámara sino desde la montura,
/// en el plano del suelo, y es ancho. Lo que está casi encima (a menos de
/// [close] u de su borde) recibe siempre, y si en el cono no hay nadie
/// pero sí al alcance, apunta solo a la más cercana.
abstract final class MountAim {
  /// Lo que está a menos de esto del borde de la montura recibe siempre.
  static const close = 1.2;

  /// Medio ángulo del cono (desde la montura, hacia donde mira la
  /// cámara, en el suelo).
  static const halfCone = 45 * math.pi / 180;

  /// Los índices de [targets] (centro y radio) que reciben el golpe desde
  /// [from] (centro de la montura, [mountRadius] su medio cuerpo) con
  /// alcance [reach] (u desde el centro), mirando a [look].
  static List<int> pick(
    Vector3 from,
    Vector3 look,
    List<(Vector3, double)> targets,
    double reach, {
    double mountRadius = 0,
    double cone = halfCone,
  }) {
    final up = from.normalized();
    Vector3 flat(Vector3 v) => v - up * v.dot(up);
    final fwd = flat(look);
    final hasFwd = fwd.length2 > 1e-8;
    if (hasFwd) fwd.normalize();
    final inReach = <int>[];
    final out = <int>[];
    for (var i = 0; i < targets.length; i++) {
      final (c, r) = targets[i];
      final gap = c.distanceTo(from) - r;
      if (gap > reach) continue;
      inReach.add(i);
      if (gap - mountRadius <= close) {
        out.add(i);
        continue;
      }
      final to = flat(c - from);
      if (!hasFwd || to.length2 < 1e-8) {
        out.add(i);
        continue;
      }
      if (to.normalized().dot(fwd) >= math.cos(cone)) out.add(i);
    }
    if (out.isEmpty && inReach.isNotEmpty) {
      inReach.sort((a, b) => (targets[a].$1.distanceTo(from) - targets[a].$2)
          .compareTo(targets[b].$1.distanceTo(from) - targets[b].$2));
      out.add(inReach.first);
    }
    return out;
  }
}
