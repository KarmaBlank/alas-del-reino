import 'dart:math' as math;

import 'melee.dart';

/// La pose de la mano del arma (`combate.md` §4.6), en el espacio de la
/// cámara de `HandSway` (x derecha, y arriba, z adelante; u y radianes).
/// Giro positivo lleva la punta a la izquierda, cabeceo positivo la baja
/// y alabeo positivo la inclina a la izquierda (`HandView.weapon`).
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
    this.extend = 0,
    this.off = 0,
  });

  final double x, y, z, yaw, pitch, roll;

  /// Cuánto se tiende el arma (0 guardia, punta arriba; 1 golpe, mango
  /// adelante): sube en la preparación, es 1 en el golpe y vuelve con el
  /// resorte.
  final double extend;

  /// La mano izquierda (§17): cuánto sube el escudo, la tensión del arco
  /// o la carga del hechizo (0–1).
  final double off;

  /// Esta pose con [off] y el barrido ×[sweep] (el mandoble, §17.2).
  WeaponPose withOff(double off, {double sweep = 1}) => WeaponPose(
    x: x * sweep,
    y: y,
    z: z,
    yaw: yaw * sweep,
    pitch: pitch,
    roll: roll,
    extend: extend,
    off: off,
  );

  static const rest = WeaponPose();

  /// Esta pose desplazada (el rebote del arma y el desacomodo al recibir,
  /// §4.6.1).
  WeaponPose nudged({double dy = 0, double dz = 0, double dPitch = 0}) =>
      dy == 0 && dz == 0 && dPitch == 0
      ? this
      : WeaponPose(
          x: x,
          y: y + dy,
          z: z + dz,
          yaw: yaw,
          pitch: pitch + dPitch,
          roll: roll,
          extend: extend,
          off: off,
        );

  WeaponPose lerp(WeaponPose o, double k) => WeaponPose(
    x: x + (o.x - x) * k,
    y: y + (o.y - y) * k,
    z: z + (o.z - z) * k,
    yaw: yaw + (o.yaw - yaw) * k,
    pitch: pitch + (o.pitch - pitch) * k,
    roll: roll + (o.roll - roll) * k,
    extend: extend + (o.extend - extend) * k,
    off: off + (o.off - off) * k,
  );

  static double _smooth(double t) {
    final k = t.clamp(0.0, 1.0);
    return k * k * (3 - 2 * k);
  }

  /// El barrido (§18.8): curva pareja (suavizado cúbico) con un leve
  /// adelanto, así el arco se ve cruzar en vez de saltar en un cuadro.
  static double _sweep(double t) {
    final k = t.clamp(0.0, 1.0);
    return k * k * (3 - 2 * k) + 0.06 * math.sin(k * math.pi);
  }

  /// Resorte amortiguado de vuelta a reposo (1 → 0).
  static double _spring(double t) {
    final k = t.clamp(0.0, 1.0);
    return math.exp(-5 * k) * math.cos(6 * k);
  }

  /// Dónde empieza (preparado) y termina (barrido) cada golpe.
  static (WeaponPose, WeaponPose) _arc(SwingKind k) => switch (k) {
    // Derecha a izquierda. Preparado (§18.10): la hoja de costado,
    // levantada arriba a la derecha (punta ≈ (0,70; 0,69; 0,22)), a la
    // vista entera; no de punta hacia la cámara.
    SwingKind.light1 => (
      const WeaponPose(
        x: 0.12,
        y: 0.1,
        z: -0.03,
        yaw: -0.8,
        pitch: -0.2,
        roll: -0.8,
        extend: 0.3,
      ),
      const WeaponPose(
        x: -0.14,
        y: -0.02,
        z: 0.06,
        yaw: 1.15,
        roll: 0.3,
        extend: 1,
      ),
    ),
    // Izquierda a derecha. Preparado: la hoja de costado, arriba a la
    // izquierda (punta ≈ (−0,65; 0,71; 0,27)).
    SwingKind.light2 => (
      const WeaponPose(
        x: -0.1,
        y: 0.1,
        z: -0.03,
        yaw: 0.6,
        pitch: -0.3,
        roll: 0.4,
        extend: 0.3,
      ),
      const WeaponPose(
        x: 0.14,
        y: -0.03,
        z: 0.06,
        yaw: -1.1,
        roll: -0.3,
        extend: 1,
      ),
    ),
    // Estocada: se recoge atrás y sale recta al frente (§4.2).
    SwingKind.light3 => (
      const WeaponPose(x: 0.02, y: 0.02, z: -0.09, pitch: -0.12, extend: 1),
      const WeaponPose(x: -0.05, y: 0.01, z: 0.17, pitch: 0.06, extend: 1),
    ),
    // Fuerte: atrás y arriba, a la diagonal.
    SwingKind.heavy => (
      const WeaponPose(
        x: 0.12,
        y: 0.16,
        z: -0.06,
        yaw: -0.7,
        pitch: -1.0,
        roll: -0.6,
        extend: 1,
      ),
      const WeaponPose(
        x: -0.10,
        y: -0.10,
        z: 0.10,
        yaw: 0.7,
        pitch: 0.8,
        roll: 0.4,
        extend: 1,
      ),
    ),
  };

  /// El golpe [k] a [p] (0–1) de su pasada (la fase activa), para las
  /// fotos (`combate.md` §18.23).
  static WeaponPose swingFrame(SwingKind k, double p) {
    final (from, to) = _arc(k);
    final pose = from.lerp(to, _sweep(p));
    final e = _smooth(p * 3);
    return WeaponPose(
      x: pose.x,
      y: pose.y,
      z: pose.z,
      yaw: pose.yaw,
      pitch: pose.pitch,
      roll: pose.roll,
      extend: from.extend + (to.extend - from.extend) * e,
    );
  }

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
        final pose = from.lerp(to, _sweep(p));
        // El brazo se estira en el primer tercio (§18.10): la hoja baja
        // del preparado y cruza el centro ya tendida.
        final e = _smooth(p * 3);
        return WeaponPose(
          x: pose.x,
          y: pose.y,
          z: pose.z,
          yaw: pose.yaw,
          pitch: pose.pitch,
          roll: pose.roll,
          extend: from.extend + (to.extend - from.extend) * e,
          off: pose.off,
        );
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
          extend: pose.extend,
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

  /// El arco: con la tensión (0–1) la mano va al centro, sube y se aleja
  /// hacia atrás; [release] (1 → 0 en [bowReleaseTime] tras soltar) es el
  /// tirón hacia adelante del tiro. Con el arco, [extend] lleva [release]
  /// tal cual: la vista arma con él el seguimiento de la mano al soltar
  /// (`combate.md` §18.17; en [z] llegaba ×0,05 y no se veía).
  static WeaponPose bow(double draw, {double release = 0}) => WeaponPose(
    x: -0.05 * draw,
    y: 0.02 * draw,
    z: -0.08 * draw + 0.05 * release,
    pitch: -0.25 * release,
    roll: 0.15 * draw,
    extend: release,
    off: draw,
  );

  /// Cuánto dura el tirón del arco al soltar (s).
  static const bowReleaseTime = 0.25;
}
