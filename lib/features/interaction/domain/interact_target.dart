// Un solo objetivo de interacción por cuadro (`recursos.md` §5.1), a la
// manera de Ecos del Tiempo: cada sistema ofrece candidatos y aquí se
// elige uno; la E actúa solo sobre él.

import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

/// Algo que la E puede usar: un nodo, un objeto suelto, un mueble, un
/// aldeano, la compañera o el ave.
class InteractOffer {
  InteractOffer({
    required this.key,
    required this.point,
    required this.radius,
    required this.reach,
    required this.label,
    required this.name,
    required this.act,
    this.shyNear,
  });

  /// Tímida (el ave, `mount.md` §15): si no es null, cede ante cualquier
  /// otro objetivo en el cono, salvo que la mires de frente (su centro
  /// en el cono, sin descontar su tamaño) y el viajero esté a ≤ esto de
  /// su punto. Así recoger y accionar le ganan a «Montar».
  final double? shyNear;

  /// Identidad estable entre cuadros (para no parpadear y para el
  /// contorno). Dos ofertas con la misma clave son el mismo objetivo.
  final Object key;

  /// Centro de lo que se mira (y del contorno).
  final Vector3 point;

  /// Tamaño (u): se descuenta del ángulo y da el ancho del contorno.
  final double radius;

  /// Hasta dónde llega su acción: distancia del viajero al borde
  /// (distancia al punto menos [radius]).
  final double reach;

  /// El aviso con la acción («E  Recoger rama»).
  final String label;

  /// El nombre a secas, para cuando está lejos («Rama»).
  final String name;

  /// Hace la acción. true si la atendió.
  final bool Function() act;

  /// Si el viajero (en [traveler]) llega a usarlo.
  bool inReach(Vector3 traveler) =>
      traveler.distanceTo(point) - radius <= reach;
}

/// Elige el objetivo único (§5.1).
abstract final class InteractPicker {
  /// Medio ángulo del cono desde el centro de la vista (15° en total).
  static const halfAngle = 7.5 * math.pi / 180;

  /// Más lejos que esto del viajero no entra.
  static const maxRange = 3.5;

  /// El de antes sigue mientras esté a menos de esto del mejor.
  static const keepMargin = 1 * math.pi / 180;

  /// Cuándo se busca objetivo (§5.1): a pie en el suelo, todo; a pie
  /// nadando, solo lo de los otros sistemas (montar a la compañera
  /// acuática, `criaturas.md` §7.3.6), sin recoger ni sentarse.
  /// Montado, cayendo o en el aire: nada.
  static ({bool any, bool own}) gate({
    required bool onFoot,
    required bool grounded,
    required bool inWater,
  }) {
    if (!onFoot) return (any: false, own: false);
    if (inWater) return (any: true, own: false);
    return (any: grounded, own: grounded);
  }

  /// Cuánto se aparta [o] del centro de la vista (radianes, ya
  /// descontado su tamaño), o null si no entra en el cono o el alcance.
  static double? offCenter(
    InteractOffer o, {
    required Vector3 eye,
    required Vector3 forward,
    required Vector3 traveler,
  }) =>
      offCenterAt(o.point, o.radius,
          eye: eye, forward: forward, traveler: traveler);

  /// Lo mismo que [offCenter] para un punto [point] de tamaño [radius]
  /// (sin armar la oferta: para filtrar muchos candidatos sin basura).
  static double? offCenterAt(
    Vector3 point,
    double radius, {
    required Vector3 eye,
    required Vector3 forward,
    required Vector3 traveler,
  }) {
    final tx = point.x - traveler.x,
        ty = point.y - traveler.y,
        tz = point.z - traveler.z;
    final reach = maxRange + radius;
    if (tx * tx + ty * ty + tz * tz > reach * reach) return null;
    final rx = point.x - eye.x, ry = point.y - eye.y, rz = point.z - eye.z;
    final dist = math.sqrt(rx * rx + ry * ry + rz * rz);
    if (!dist.isFinite) return null;
    if (dist <= radius) return 0; // la cámara está dentro: de frente.
    final along = (rx * forward.x + ry * forward.y + rz * forward.z) / dist;
    if (along <= 0) return null; // detrás de la cámara
    final angle = math.acos(along.clamp(-1.0, 1.0));
    final size = math.asin((radius / dist).clamp(0.0, 1.0));
    final off = math.max(0.0, angle - size);
    return off <= halfAngle ? off : null;
  }

  /// El más centrado de [offers]; si empatan en el centro, el más cercano
  /// a la cámara. [previous]: la clave del objetivo de antes.
  static InteractOffer? pick(
    Iterable<InteractOffer> offers, {
    required Vector3 eye,
    required Vector3 forward,
    required Vector3 traveler,
    Object? previous,
  }) {
    // Primero sin las tímidas que no se miran de frente; si no queda
    // nada, con ellas (§15: «si no hay nada más que hacer»).
    return _pick(offers, eye, forward, traveler, previous, shy: false) ??
        _pick(offers, eye, forward, traveler, previous, shy: true);
  }

  /// Si [o] cuenta como de frente y cerca (o no es tímida).
  static bool _bold(InteractOffer o, Vector3 eye, Vector3 forward,
      Vector3 traveler) {
    final near = o.shyNear;
    if (near == null) return true;
    if (traveler.distanceTo(o.point) > near) return false;
    return offCenterAt(o.point, 0,
            eye: eye, forward: forward, traveler: traveler) !=
        null;
  }

  static InteractOffer? _pick(
    Iterable<InteractOffer> offers,
    Vector3 eye,
    Vector3 forward,
    Vector3 traveler,
    Object? previous, {
    required bool shy,
  }) {
    InteractOffer? best, kept;
    var bestOff = double.infinity, bestDist = double.infinity;
    var keptOff = double.infinity;
    for (final o in offers) {
      if (!shy && !_bold(o, eye, forward, traveler)) continue;
      final off = offCenter(o,
          eye: eye, forward: forward, traveler: traveler);
      if (off == null) continue;
      final d = eye.distanceTo(o.point);
      if (previous != null && o.key == previous) {
        kept = o;
        keptOff = off;
      }
      if (off < bestOff - 1e-9 || (off <= bestOff + 1e-9 && d < bestDist)) {
        best = o;
        bestOff = off;
        bestDist = d;
      }
    }
    if (kept != null && keptOff <= bestOff + keepMargin) return kept;
    return best;
  }
}
