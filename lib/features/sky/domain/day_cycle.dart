import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

/// El ciclo de día y noche (`lighting.md` §2).
///
/// El sol gira alrededor del planeta con un reloj determinista: el mismo
/// tiempo del mundo da el mismo sol para todos los jugadores.
class DayCycle {
  const DayCycle({
    this.dayLength = 24 * 60,
    this.startHour = 8.5,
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
}
