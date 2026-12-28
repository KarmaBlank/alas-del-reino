import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import '../../flight/domain/flight_input.dart';
import 'hold_on.dart';

/// Por dónde corre la salvaje mientras la aguantas (`doma_ganada.md` §3):
/// convierte los tirones de [hold] en los controles de la montura. Dart
/// puro; el mundo se pregunta con [free].
class WildRun {
  WildRun({
    required this.hold,
    required Vector3 position,
    required Vector3 forward,
    this.swims = false,
    this.takeOffAt,
    this.top = 25,
    int seed = 0,
  }) : home = position.clone(),
       heading = forward.clone(),
       _phase = (seed % 628) / 100;

  final HoldOn hold;

  /// Dónde empezó: no se aleja más de [range] u.
  final Vector3 home;

  /// Hacia dónde corre (tangente al suelo).
  Vector3 heading;

  /// La de agua se hunde en vez de corcovear.
  final bool swims;

  /// Con cuánta calma despega (null: no vuela).
  final double? takeOffAt;

  static const range = 30.0, ahead = 5.0;

  /// Hasta qué alto sube volando (u). Quien la lleva lo baja si hay
  /// nubes: dentro no se ve hacia dónde tira.
  double top;

  /// Lo más que tarda en bajar a tirarte (s, §2).
  static const landTime = 15.0;

  double _t = 0, _landing = 0, _hop = 0;
  final double _phase;

  /// Sin agarre y ya en el suelo: te tira ahora.
  bool thrown = false;

  /// Lo que te inclinas, suavizado (−1 izquierda, 1 derecha).
  double lean = 0;

  bool get flying => takeOffAt != null && hold.calm >= takeOffAt!;

  /// Un cuadro de [dt] s. [lean]: las teclas del viajero en [input];
  /// [free]: si se puede seguir hacia ese rumbo; [altitude] sobre el
  /// suelo; [airborne] si ya vuela; [aloft] si va en un salto.
  FlightInput step(
    double dt,
    FlightInput input, {
    required Vector3 position,
    required Vector3 forward,
    required bool Function(Vector3 heading) free,
    double altitude = 0,
    bool airborne = false,
    bool aloft = false,
  }) {
    _t += dt;
    lean += (input.turn - lean) * (1 - math.exp(-8 * dt));
    if (hold.result == HoldResult.going) {
      hold.step(dt, input.turn, input.pitch);
    }
    final up = position.normalized();
    if (hold.result == HoldResult.thrown) {
      // En el aire no te suelta: baja y te tira al llegar (§2).
      _landing += dt;
      if (!airborne && !aloft || _landing > landTime) thrown = true;
      return FlightInput(pitch: airborne ? -0.7 : 0, walk: Vector3.zero());
    }
    final pull = hold.phase == BuckPhase.pull ? hold.buck : null;

    // Lo que se aparta de casa manda volver; si no, un vaivén suave.
    final off = position - home;
    final flat = off - up * off.dot(up);
    var yaw = 0.5 * math.sin(_t * 0.9 + _phase);
    if (flat.length > range) {
      final side = up.cross(heading).dot(flat);
      yaw = heading.dot(flat) > -0.5 * flat.length
          ? (side > 0 ? -1.2 : 1.2)
          : 0;
    }
    if (pull == Buck.left) yaw = -2.0;
    if (pull == Buck.right) yaw = 2.0;

    if (airborne) {
      heading = forward - up * forward.dot(up);
      if (heading.length2 > 1e-9) heading.normalize();
      final climb = altitude < top * 0.7
          ? 0.35
          : altitude > top
          ? -0.3
          : 0.0;
      return FlightInput(
        turn: (yaw / 2.0).clamp(-1.0, 1.0),
        pitch: pull == Buck.stop && altitude > math.min(6, top * 0.4) ? -0.8 : climb,
        action: altitude < top && pull != Buck.stop && _t % 0.7 < 0.1,
        walk: Vector3.zero(),
      );
    }

    // En el suelo o en el agua: nunca hacia donde no puede seguir.
    if (!free(heading)) {
      yaw = 2.6;
      for (final a in const [0.7, -0.7, 1.4, -1.4, 2.2, -2.2]) {
        if (free(_turned(heading, up, a))) {
          yaw = a.sign * 2.6;
          break;
        }
      }
    }
    heading = _turned(heading, up, yaw * dt);
    final stop = pull == Buck.stop;
    _hop = stop ? _hop + dt : 0;
    return FlightInput(
      walk: heading * (stop && !swims ? 0.12 : 1),
      // Corcovea: un salto y otro.
      action: (stop && !swims && _hop % 0.45 < 0.1) || flying && _t % 0.4 < 0.2,
      descend: stop && swims,
    );
  }

  /// [v] girado [a] hacia la derecha alrededor de [up].
  static Vector3 _turned(Vector3 v, Vector3 up, double a) {
    final f = v - up * v.dot(up);
    if (f.length2 < 1e-9) return v;
    f.normalize();
    return (f * math.cos(a) + up.cross(f) * math.sin(a))..normalize();
  }
}
