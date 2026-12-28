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
    // Tajos en diagonal (`combate.md` §18.24): la hoja de canto cruza la
    // pantalla; la punta va de una esquina de arriba, pasa por la mira y
    // sale por la esquina contraria de abajo, y la mano baja de la orilla
    // derecha al borde de abajo. La hoja nunca apunta de frente (no
    // «empuja un palo»): su avance hacia el fondo queda ≤ 0,6.
    // Débil 1: de arriba a la derecha a abajo a la izquierda.
    SwingKind.light1 => (
      const WeaponPose(
        x: -0.01,
        y: 0.09,
        z: -0.05,
        yaw: -0.14,
        pitch: -0.51,
        roll: -0.02,
        extend: 0.45,
      ),
      const WeaponPose(
        x: -0.13,
        y: 0.04,
        z: -0.06,
        yaw: 0.83,
        pitch: 0.05,
        roll: 0.8,
        extend: 0.36,
      ),
    ),
    // Débil 2, de vuelta: de arriba a la izquierda a abajo a la derecha.
    SwingKind.light2 => (
      const WeaponPose(
        x: -0.23,
        y: 0.06,
        z: -0.03,
        yaw: -0.05,
        pitch: -0.7,
        roll: 0.21,
        extend: 0.39,
      ),
      const WeaponPose(
        x: 0.05,
        y: 0.01,
        z: -0.01,
        yaw: 0.11,
        pitch: -0.62,
        roll: 0.98,
        extend: 0.2,
      ),
    ),
    // Estocada: se recoge atrás y sale recta al frente (§4.2).
    SwingKind.light3 => (
      const WeaponPose(x: 0.02, y: 0.02, z: -0.09, pitch: -0.12, extend: 1),
      const WeaponPose(x: -0.05, y: 0.01, z: 0.17, pitch: 0.06, extend: 1),
    ),
    // Fuerte: de arriba casi vertical, la punta del borde de arriba a
    // abajo a la izquierda pasando por la mira (§18.24).
    SwingKind.heavy => (
      const WeaponPose(
        x: -0.04,
        y: 0.11,
        z: -0.06,
        yaw: -0.55,
        pitch: -0.88,
        roll: 0.52,
        extend: 0.35,
      ),
      const WeaponPose(
        x: -0.09,
        y: 0.04,
        z: -0.06,
        yaw: 0.41,
        pitch: 0.02,
        roll: 0.9,
        extend: 0.01,
      ),
    ),
  };

  /// El golpe [k] a [p] (0–1) de su pasada (la fase activa), para las
  /// fotos (`combate.md` §18.23).
  static WeaponPose swingFrame(SwingKind k, double p) => _active(k, p);

  /// La pasada [p] (0–1) del golpe [k]. Los tajos (§18.24) barren todo
  /// junto con la curva; la estocada se tiende en el primer tercio.
  static WeaponPose _active(SwingKind k, double p) {
    final (from, to) = _arc(k);
    final pose = from.lerp(to, _sweep(p));
    // El brazo se estira a mitad del tajo (`golpes_reales.md` §3.2): sin
    // esto la hoja que se ve no pasaba de 0,34 u del ojo y no llegaba a
    // ningún cuerpo.
    if (k != SwingKind.light3) {
      return pose.nudged(dz: slashReach * math.sin(math.pi * p.clamp(0.0, 1.0)));
    }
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

  /// Cuánto se estira el brazo a mitad de un tajo.
  static const slashReach = 0.26;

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
        return _active(m.swing, p);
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
