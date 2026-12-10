import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import '../../player/domain/traveler_body.dart';

/// El golpe por física (`recursos.md` §5.13, pedido del dueño 2026-12-09:
/// «si yo estoy suficientemente cerca y el hacha pegó al árbol, pues
/// empiezo a talarlo… y el corte tiene que originarse desde donde le está
/// pegando el hacha»). El tajo es un **barrido horizontal** de la hoja
/// alrededor del cuerpo: un arco de ±[halfArc] hacia donde miras, del
/// cuerpo hasta [reach]. Lo que la hoja cruza recibe el golpe, salga o
/// no el aviso de la E. La **altura** del tajo la da la mira: donde la
/// línea de la vista pasa por el objeto, dentro de [minHeight]–
/// [maxHeight] sobre los pies (sin mira, la cintura). Dart puro.
class ToolSweep {
  ToolSweep({
    required this.center,
    required Vector3 up,
    required Vector3 forward,
    this.eye,
    this.look,
  }) : up = up.normalized(),
       forward = _flat(forward, up.normalized());

  /// Centro del cuerpo físico del viajero.
  final Vector3 center;
  final Vector3 up;

  /// Hacia dónde va el tajo, en el plano del suelo.
  final Vector3 forward;

  /// La vista (cámara y dirección), para la altura. Null: la cintura.
  final Vector3? eye, look;

  /// Del eje del cuerpo al filo de la hoja (u).
  static const reach = 0.7;

  /// Medio arco del barrido (rad): 75° a cada lado.
  static const halfArc = 75 * math.pi / 180;

  /// Altura del tajo sobre los pies: de un poco sobre la raíz a lo que
  /// alcanza el viajero con el hacha en alto (`ChopTuning.cutMin`/`cutMax`).
  static const minHeight = 0.05, maxHeight = 0.5;

  Vector3 get feet => center - up * TravelerBody.feetBelowCenter;

  static Vector3 _flat(Vector3 f, Vector3 up) {
    final v = f - up * f.dot(up);
    return v.length2 < 1e-10 ? _any(up) : v.normalized();
  }

  static Vector3 _any(Vector3 up) =>
      up.cross(up.y.abs() < 0.9 ? Vector3(0, 1, 0) : Vector3(1, 0, 0))
        ..normalize();

  /// Altura del tajo (sobre los pies) en algo a [p]: donde la vista lo
  /// cruza, acotada.
  double heightAt(Vector3 p) {
    final e = eye, l = look;
    if (e == null || l == null) return TravelerBody.chopHeight;
    final lf = l - up * l.dot(up);
    final rel = p - e;
    final horiz = (rel - up * rel.dot(up)).length;
    final lh = lf.length;
    if (lh < 1e-4) return TravelerBody.chopHeight;
    // A la distancia de [p], la línea de la vista sube l·up por cada lh.
    final s = horiz / lh;
    final y = (e + l * s - feet).dot(up);
    return y.clamp(minHeight, maxHeight).toDouble();
  }

  /// Ángulo fuera del centro del arco de algo a [p] de radio [radius], y
  /// si el filo lo alcanza. Null si no lo toca.
  double? _offArc(Vector3 p, double radius) {
    final rel = p - center;
    final flat = rel - up * rel.dot(up);
    final d = flat.length;
    if (d - radius > reach) return null;
    if (d <= radius + 0.02) return 0; // pegado al cuerpo: siempre
    final cos = (flat.dot(forward) / d).clamp(-1.0, 1.0);
    final ang = math.acos(cos);
    // Lo ancho del objeto también cuenta (su borde entra al arco).
    final widen = math.asin((radius / d).clamp(0.0, 1.0));
    final off = ang - widen;
    if (off > halfArc) return null;
    return math.max(0.0, off);
  }

  /// Un tronco en pie (cilindro de [base] hacia [axis], radio [radius],
  /// alto [height]). Devuelve la altura del golpe sobre su base, o null.
  ToolHit? trunk(Vector3 base, Vector3 axis, double radius, double height) {
    final a = axis.normalized();
    final along = a.dot(up);
    if (along < 0.2) return null;
    // Donde el plano del tajo corta el eje del tronco.
    final h = heightAt(base + a * TravelerBody.chopHeight);
    final t = (h - (base - feet).dot(up)) / along;
    if (t < -0.05 || t > height) return null;
    final at = t.clamp(0.0, height).toDouble();
    final p = base + a * at;
    final off = _offArc(p, radius);
    if (off == null) return null;
    return ToolHit(off, at, p);
  }

  /// Algo bajo y redondo (arbusto, mata) de [radius] apoyado en [base] y
  /// de alto [height]: lo toca si el tajo pasa por su alto (con margen).
  ToolHit? round(Vector3 base, double radius, double height) {
    final h = heightAt(base);
    final rel = (base - feet).dot(up);
    if (h < rel - 0.1 || h > rel + height + 0.15) return null;
    final off = _offArc(base, radius);
    if (off == null) return null;
    return ToolHit(off, (h - rel).clamp(0.0, height).toDouble(), base);
  }

  /// Un tronco caído o un tocón: segmento [a]–[b] de radio [radius]. Lo
  /// bajo siempre se alcanza (el tajo baja a pegarle).
  ToolHit? segment(Vector3 a, Vector3 b, double radius) {
    final ab = b - a;
    final l2 = ab.length2;
    final t = l2 < 1e-10
        ? 0.0
        : ((center - a).dot(ab) / l2).clamp(0.0, 1.0).toDouble();
    final p = a + ab * t;
    final off = _offArc(p, radius);
    if (off == null) return null;
    return ToolHit(off, 0, p);
  }
}

/// Lo que tocó el tajo: qué tan fuera del centro del arco ([off], rad),
/// a qué altura sobre la base del objeto ([height]) y en qué punto.
class ToolHit {
  const ToolHit(this.off, this.height, this.point);
  final double off, height;
  final Vector3 point;
}
