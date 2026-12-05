import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

/// El ciclo de día y noche (`lighting.md` §2).
///
/// El sol gira alrededor del planeta con un reloj determinista: el mismo
/// tiempo del mundo da el mismo sol para todos los jugadores.
class DayCycle {
  const DayCycle({
    this.dayLength = 24 * 60,
    this.startHour = 7.4,
    this.axialTilt = 0.35,
  });

  /// Segundos que dura un día completo.
  final double dayLength;

  /// Hora (0–24) con la que empieza el mundo, en el meridiano de
  /// referencia (donde aparece el viajero).
  final double startHour;

  /// Inclinación del eje: el sol no pasa siempre por el ecuador.
  final double axialTilt;

  /// Dirección (unitaria) hacia el sol al tiempo [seconds], vista desde el
  /// centro del planeta.
  Vector3 sunDirection(double seconds) {
    final hours = startHour + seconds / dayLength * 24;
    // A las 12 el sol está sobre el meridiano de referencia (+X); a las 0,
    // del otro lado.
    final angle = (hours - 12) / 24 * 2 * math.pi;
    final d = Vector3(math.cos(angle), 0, math.sin(angle));
    return Quaternion.axisAngle(Vector3(0, 0, 1), axialTilt).rotated(d)
      ..normalize();
  }

  /// Hora del día (0–24) en el meridiano de referencia.
  double hourAt(double seconds) => (startHour + seconds / dayLength * 24) % 24;

  /// Hora local (0–24) para quien está parado con su "arriba" en [up]: las
  /// 12 cuando el sol pasa por su meridiano.
  double localHour(Vector3 up, double seconds) {
    // Se deshace la inclinación del eje: el sol gira en el plano XZ.
    final u = Quaternion.axisAngle(Vector3(0, 0, 1), -axialTilt).rotated(up);
    final place = math.atan2(u.z, u.x);
    final sun = (startHour + seconds / dayLength * 24 - 12) / 24 * 2 * math.pi;
    return (12 + (sun - place) / (2 * math.pi) * 24) % 24;
  }

  /// El tiempo del mundo más cercano a [seconds] en que en [up] son las
  /// [hour] (para el selector de hora: se mueve lo menos posible).
  double secondsForLocalHour(Vector3 up, double seconds, double hour) {
    var delta = (hour - localHour(up, seconds)) % 24;
    if (delta > 12) delta -= 24;
    return seconds + delta / 24 * dayLength;
  }
}
