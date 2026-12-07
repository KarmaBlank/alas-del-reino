import 'dart:math' as math;

import 'melee.dart';

/// La pose de la mano del arma (`combate.md` §4.6), en el espacio de la
/// cámara de `HandSway` (x derecha, y arriba, z adelante; u y radianes).
/// Sale de la fase y el progreso del golpe con curvas suaves: nada de
/// animaciones grabadas. La usan la vista de mano en 1.ª persona y el
/// brazo del viajero en 3.ª.
class WeaponPose {
  const WeaponPose({
    this.x = 0,
    this.y = 0,
    this.z = 0,
    this.yaw = 0,
    this.pitch = 0,
    this.roll = 0,
  });

  final double x, y, z, yaw, pitch, roll;

  static const rest = WeaponPose();

  WeaponPose lerp(WeaponPose o, double k) => WeaponPose(
    x: x + (o.x - x) * k,
    y: y + (o.y - y) * k,
    z: z + (o.z - z) * k,
    yaw: yaw + (o.yaw - yaw) * k,
    pitch: pitch + (o.pitch - pitch) * k,
    roll: roll + (o.roll - roll) * k,
  );

  static double _smooth(double t) {
    final k = t.clamp(0.0, 1.0);
    return k * k * (3 - 2 * k);
  }

  /// El barrido con un sobretiro de 8 % y vuelta (golpe rápido).
  static double _sweep(double t) {
    final k = t.clamp(0.0, 1.0);
    final ease = 1 - math.pow(1 - k, 3).toDouble();
    return ease + 0.08 * math.sin(k * math.pi);
  }

  /// Resorte amortiguado de vuelta a reposo (1 → 0).
  static double _spring(double t) {
    final k = t.clamp(0.0, 1.0);
    return math.exp(-5 * k) * math.cos(6 * k);
  }

  /// Dónde empieza (preparado) y termina (barrido) cada golpe.
  static (WeaponPose, WeaponPose) _arc(SwingKind k) => switch (k) {
    // Derecha a izquierda.
    SwingKind.light1 => (
      const WeaponPose(x: 0.10, y: 0.05, yaw: -0.9, roll: -0.5),
      const WeaponPose(x: -0.12, y: -0.02, z: 0.06, yaw: 0.9, roll: 0.3),
    ),
    // Izquierda a derecha.
    SwingKind.light2 => (
      const WeaponPose(x: -0.10, y: 0.04, yaw: 0.9, roll: 0.5),
      const WeaponPose(x: 0.12, y: -0.03, z: 0.06, yaw: -0.8, roll: -0.3),
    ),
    // De arriba abajo.
    SwingKind.light3 => (
      const WeaponPose(y: 0.14, z: -0.03, pitch: -1.1),
      const WeaponPose(y: -0.10, z: 0.08, pitch: 0.9),
    ),
    // Fuerte: atrás y arriba, a la diagonal.
    SwingKind.heavy => (
      const WeaponPose(x: 0.12, y: 0.16, z: -0.06, yaw: -0.7, pitch: -1.0, roll: -0.6),
      const WeaponPose(x: -0.10, y: -0.10, z: 0.10, yaw: 0.7, pitch: 0.8, roll: 0.4),
    ),
  };

  static const _block = WeaponPose(x: -0.04, y: 0.06, z: 0.02, roll: 1.25);

  /// La pose de [m] ahora. [time]: reloj para el temblor de la carga.
  /// [blockKick] 0–1: el empujón de un golpe bloqueado (se apaga solo).
  static WeaponPose of(Melee m, {double time = 0, double blockKick = 0}) {
    final p = m.progress;
    switch (m.phase) {
      case MeleePhase.idle:
      case MeleePhase.staggered:
        final s = m.phase == MeleePhase.staggered ? 0.4 : 0.0;
        return WeaponPose(y: -0.03 * s, z: -0.04 * s, pitch: 0.3 * s);
      case MeleePhase.windup:
        final (from, _) = _arc(m.swing);
        return rest.lerp(from, _smooth(p));
      case MeleePhase.active:
        final (from, to) = _arc(m.swing);
        return from.lerp(to, _sweep(p));
      case MeleePhase.recover:
        final (_, to) = _arc(m.swing);
        return rest.lerp(to, _spring(p));
      case MeleePhase.charging:
        final (from, _) = _arc(SwingKind.heavy);
        final c = m.chargeNow;
        final shake = 0.004 * c * math.sin(time * 70);
        final pose = rest.lerp(from, _smooth(0.4 + 0.6 * c));
        return WeaponPose(
          x: pose.x + shake,
          y: pose.y + shake * 0.7,
          z: pose.z,
          yaw: pose.yaw,
          pitch: pose.pitch,
          roll: pose.roll,
        );
      case MeleePhase.blocking:
        final up = rest.lerp(_block, _smooth(m.t / 0.08));
        return WeaponPose(
          x: up.x,
          y: up.y,
          z: up.z - 0.04 * blockKick,
          yaw: up.yaw,
          pitch: up.pitch - 0.2 * blockKick,
          roll: up.roll,
        );
    }
  }

  /// El arco: el brazo de la cuerda se aleja con la tensión (0–1).
  static WeaponPose bow(double draw) =>
      WeaponPose(x: -0.02 * draw, z: -0.08 * draw, roll: 0.15 * draw);
}
