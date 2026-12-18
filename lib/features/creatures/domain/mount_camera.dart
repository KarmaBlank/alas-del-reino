import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import 'body/creature_body.dart';

/// La cámara en 3.ª persona montado en una criatura (`criaturas.md`
/// §7.3.3): tan lejos que se vea entera con el jinete (como el ave) y que
/// quede detrás de la grupa y de la cola, nunca dentro del cuerpo.
///
/// `FollowCamera` se pone a 1,3 × tamaño detrás del jinete y 0,5 × tamaño
/// encima (con la rueda en ×1). Dart puro.
class MountCamera {
  /// El tamaño de cámara a pie (`TravelerBody.cameraSize`): el piso.
  static const footSize = 1.8;

  /// Distancia de la cámara detrás del jinete por unidad de tamaño.
  static const behind = 1.3;

  /// Aire que queda entre la cámara y lo último del cuerpo (u).
  static const margin = 0.7;

  /// Cuánto del largo de la cola cuenta hacia atrás: se curva y se alza.
  static const tailShare = 0.6;

  /// Lo que se extiende el cuerpo detrás de la silla (u, en reposo): la
  /// columna desde la silla hasta la grupa más parte de la cola más larga.
  static double rearReach(CreatureBody b) {
    final spine = b.spine;
    final at = b.saddleAt;
    var rear = 0.0;
    for (var i = 0; i < spine.count - 1; i++) {
      // Tramo i → i+1; solo lo que queda detrás de la silla.
      final from = math.max(at, i.toDouble());
      final share = ((i + 1) - from).clamp(0.0, 1.0);
      rear += spine.lengths[i] * share;
    }
    var tail = 0.0;
    for (final t in b.tails) {
      tail = math.max(tail, t.restLength);
    }
    return rear + spine.radii.last + tail * tailShare;
  }

  /// Tope para las nadadoras sin patas (§7.3.6): la cola va en el agua,
  /// detrás y abajo, y con la silla en el cuello la cámara cerca no la
  /// toca; así queda centrada en el jinete y no a 7 u (antes, ~5 × 1,3).
  static const swimmerCap = 2.5;

  /// Campo de visión vertical de la cámara en 3.ª persona
  /// (`FollowCamera._baseFov`, 50°) y cuánto de él ocupa la criatura.
  static const fovY = 50 * math.pi / 180, fill = 0.85;

  /// Altura de los ojos del jinete sobre la silla (u): el ancla que mira
  /// la cámara.
  static const riderEyes = 0.3;

  /// Distancia de la cámara al jinete por unidad de tamaño
  /// (`FollowCamera`: 1,3 atrás y 0,5 arriba).
  static final double perSize = math.sqrt(behind * behind + 0.25);

  /// Pantalla ancha: el campo horizontal sale del vertical con 16:9.
  static const aspect = 16 / 9;

  /// Los puntos que tienen que verse montado en [b] (en reposo): cada
  /// eslabón de la columna y de las colas, con su radio hacia afuera, y
  /// los pies en el suelo bajo la silla. [eye]: los ojos del jinete.
  static List<(Vector3, double)> _points(CreatureBody b, Vector3 eye) {
    final up = b.ground.normal;
    final out = <(Vector3, double)>[];
    final spine = b.spine;
    for (var i = 0; i < spine.count; i++) {
      out.add((spine.point(i), spine.radii[i]));
    }
    for (final t in b.tails) {
      for (var i = 0; i < t.count; i++) {
        out.add((t.point(i), t.radii[i]));
      }
    }
    final h = (eye - b.ground.point).dot(up);
    out.add((eye - up * h, 0.0));
    return out;
  }

  /// Si con tamaño de cámara [size] todo [b] cabe en [fill] del campo
  /// de visión, mirando hacia [fwd].
  static bool _fits(
    CreatureBody b,
    double size,
    Vector3 eye,
    Vector3 fwd,
    List<(Vector3, double)> pts,
  ) {
    final up = b.ground.normal;
    final cam = eye - fwd * (behind * size) + up * (0.5 * size);
    final dir = (eye - cam)..normalize();
    final right = dir.cross(up)..normalize();
    final camUp = right.cross(dir)..normalize();
    final tv = math.tan(0.5 * fovY * fill);
    final th = math.tan(math.atan(math.tan(0.5 * fovY) * aspect) * fill);
    for (final (p, r) in pts) {
      final v = p - cam;
      final along = v.dot(dir);
      if (along < r + 0.2) return false;
      if ((v.dot(camUp).abs() + r) / along > tv) return false;
      if ((v.dot(right).abs() + r) / along > th) return false;
    }
    return true;
  }

  /// El tamaño más chico con el que la criatura entera, con el jinete,
  /// cabe en pantalla (`criaturas.md` §7.3.3, dueño obra-v3: «tiene que
  /// verse completa la criatura con el jinete, como el ave»).
  static double frameFor(CreatureBody b) {
    final up = b.ground.normal;
    final eye = b.saddleSpine..addScaled(up, b.saddleGirth + riderEyes);
    final f = b.forward - up * b.forward.dot(up);
    final fwd = f.length2 > 1e-8 ? f.normalized() : Vector3(1, 0, 0);
    final pts = _points(b, eye);
    var lo = 0.5, hi = 20.0;
    if (!_fits(b, hi, eye, fwd, pts)) return hi;
    for (var k = 0; k < 24; k++) {
      final mid = 0.5 * (lo + hi);
      if (_fits(b, mid, eye, fwd, pts)) {
        hi = mid;
      } else {
        lo = mid;
      }
    }
    return hi;
  }

  /// El tamaño que se le pasa a `FollowCamera.update` montado en [b].
  static double sizeFor(CreatureBody b) {
    final rule = math.max(
      math.max(footSize, (rearReach(b) + margin) / behind),
      frameFor(b),
    );
    final s = b.genome.species;
    final swimmer = s.aquatic && s.legCount == 0;
    return swimmer ? math.min(rule, swimmerCap) : rule;
  }
}
