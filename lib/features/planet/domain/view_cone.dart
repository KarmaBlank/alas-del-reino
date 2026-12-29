import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

/// Lo que la cámara puede ver, como un cono (`rendimiento.md` §10.15): para
/// no mover hueso por hueso un cuerpo que nadie ve. Cuenta también la
/// cámara reflejada en el agua (la misma mirada con el alto al revés).
class ViewCone {
  /// [half]: la media diagonal de la pantalla (rad).
  ViewCone(this.eye, Vector3 forward, double half)
      : _forward = forward.normalized(),
        _half = half + margin {
    final up = eye.normalized();
    _mirrored = _forward - up * (2 * _forward.dot(up));
  }

  /// Lo que puede girar la cámara en el cuadro, más la sacudida (rad).
  static const margin = 10 * math.pi / 180;

  final Vector3 eye;
  final Vector3 _forward;
  late final Vector3 _mirrored;
  final double _half;

  /// Si una bola de radio [radius] en [center] queda entera fuera.
  bool hides(Vector3 center, double radius) {
    final to = center - eye;
    final d = to.length;
    if (d <= radius * 1.5) return false;
    final limit = _half + math.asin(radius / d);
    if (limit >= math.pi) return false;
    final c = math.cos(limit) * d;
    return to.dot(_forward) < c && to.dot(_mirrored) < c;
  }
}
