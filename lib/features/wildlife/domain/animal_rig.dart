import 'dart:math' as math;

import 'game_animals.dart';

/// Papel de una pieza en la animación (`pesca_y_cocina.md` §3.3).
enum PartRole { body, head, leg, legSide, tail, wing }

/// Una pieza de un animal: un elipsoide (radios en múltiplos del largo)
/// colgado de un pivote. Unidades del animal: x derecha, y arriba, z
/// adelante; todo × largo.
class PartDef {
  const PartDef(
    this.role, {
    this.px = 0,
    required this.py,
    this.pz = 0,
    this.ox = 0,
    this.oy = 0,
    this.oz = 0,
    required this.rx,
    required this.ry,
    required this.rz,
    this.slot = 0,
    this.phase = 0,
    this.pitch = 0,
    this.roll = 0,
  });

  final PartRole role;

  /// Pivote (cadera, cuello) y centro del elipsoide desde el pivote.
  final double px, py, pz, ox, oy, oz;
  final double rx, ry, rz;

  /// Color: 0 base, 1 segundo, 2 acento.
  final int slot;

  /// Fase del paso (0–1) para las patas.
  final double phase;

  /// Giro fijo (rad) en X y en Z.
  final double pitch, roll;

  PartDef mirror() => PartDef(role,
      px: -px,
      py: py,
      pz: pz,
      ox: -ox,
      oy: oy,
      oz: oz,
      rx: rx,
      ry: ry,
      rz: rz,
      slot: slot,
      phase: phase,
      pitch: pitch,
      roll: -roll);
}

/// La pose de una pieza en un cuadro (en u, en el marco del animal).
/// Orientación: Y(yaw) · X(pitch) · Z(roll), escalada por (sx, sy, sz).
class PartPose {
  double x = 0, y = 0, z = 0, yaw = 0, pitch = 0, roll = 0;
  double sx = 1, sy = 1, sz = 1;
  int slot = 0;
}

/// Las piezas de cada especie y su animación por fórmula (§3.3).
abstract final class AnimalRig {
  static List<PartDef> _pair(PartDef d) => [d, d.mirror()];

  static final Map<AnimalKind, List<PartDef>> parts = {
    AnimalKind.rabbit: [
      const PartDef(PartRole.body, py: 0.3, rx: 0.2, ry: 0.2, rz: 0.3),
      const PartDef(PartRole.head,
          py: 0.4, pz: 0.2, oy: 0.1, oz: 0.12, rx: 0.13, ry: 0.13, rz: 0.16),
      ..._pair(const PartDef(PartRole.head,
          px: 0, py: 0.4, pz: 0.2, ox: 0.06, oy: 0.3, oz: 0.06,
          rx: 0.035, ry: 0.15, rz: 0.025, pitch: -0.3)),
      const PartDef(PartRole.tail,
          py: 0.35, pz: -0.3, rx: 0.07, ry: 0.07, rz: 0.07, slot: 1),
      ..._pair(const PartDef(PartRole.leg,
          px: 0.12, py: 0.25, pz: -0.12, oy: -0.12, oz: 0.04,
          rx: 0.06, ry: 0.11, rz: 0.14)),
      ..._pair(const PartDef(PartRole.leg,
          px: 0.08, py: 0.2, pz: 0.16, oy: -0.1,
          rx: 0.04, ry: 0.1, rz: 0.04, phase: 0.5)),
    ],
    AnimalKind.deer: [
      const PartDef(PartRole.body, py: 0.62, rx: 0.16, ry: 0.17, rz: 0.4),
      const PartDef(PartRole.body,
          py: 0.56, rx: 0.13, ry: 0.12, rz: 0.32, slot: 1),
      const PartDef(PartRole.head,
          py: 0.72, pz: 0.32, oy: 0.13, oz: 0.05,
          rx: 0.07, ry: 0.18, rz: 0.07, pitch: 0.35),
      const PartDef(PartRole.head,
          py: 0.72, pz: 0.32, oy: 0.3, oz: 0.14,
          rx: 0.07, ry: 0.08, rz: 0.15),
      ..._pair(const PartDef(PartRole.head,
          px: 0, py: 0.72, pz: 0.32, ox: 0.08, oy: 0.37, oz: 0.08,
          rx: 0.06, ry: 0.025, rz: 0.03)),
      ..._pair(const PartDef(PartRole.head,
          px: 0, py: 0.72, pz: 0.32, ox: 0.04, oy: 0.46, oz: 0.07,
          rx: 0.015, ry: 0.12, rz: 0.015, slot: 2, roll: -0.4)),
      const PartDef(PartRole.tail,
          py: 0.68, pz: -0.4, oy: 0.02, rx: 0.04, ry: 0.06, rz: 0.04, slot: 1),
      ..._pair(const PartDef(PartRole.leg,
          px: 0.1, py: 0.55, pz: 0.3, oy: -0.27,
          rx: 0.04, ry: 0.28, rz: 0.04)),
      ..._pair(const PartDef(PartRole.leg,
          px: 0.1, py: 0.55, pz: -0.3, oy: -0.27,
          rx: 0.04, ry: 0.28, rz: 0.04, phase: 0.5)),
    ],
    AnimalKind.boar: [
      const PartDef(PartRole.body, py: 0.36, rx: 0.2, ry: 0.23, rz: 0.42),
      const PartDef(PartRole.body,
          py: 0.52, pz: 0.05, rx: 0.05, ry: 0.1, rz: 0.3, slot: 1),
      const PartDef(PartRole.head,
          py: 0.36, pz: 0.36, oy: -0.02, oz: 0.14,
          rx: 0.13, ry: 0.13, rz: 0.18),
      const PartDef(PartRole.head,
          py: 0.36, pz: 0.36, oy: -0.06, oz: 0.32,
          rx: 0.06, ry: 0.055, rz: 0.05, slot: 1),
      ..._pair(const PartDef(PartRole.head,
          px: 0, py: 0.36, pz: 0.36, ox: 0.05, oy: -0.08, oz: 0.28,
          rx: 0.012, ry: 0.03, rz: 0.012, slot: 2, pitch: -0.6)),
      ..._pair(const PartDef(PartRole.head,
          px: 0, py: 0.36, pz: 0.36, ox: 0.08, oy: 0.1, oz: 0.06,
          rx: 0.04, ry: 0.06, rz: 0.02)),
      const PartDef(PartRole.tail,
          py: 0.4, pz: -0.42, oy: -0.04, rx: 0.015, ry: 0.05, rz: 0.015),
      ..._pair(const PartDef(PartRole.leg,
          px: 0.11, py: 0.22, pz: 0.27, oy: -0.12,
          rx: 0.05, ry: 0.13, rz: 0.05)),
      ..._pair(const PartDef(PartRole.leg,
          px: 0.11, py: 0.22, pz: -0.27, oy: -0.12,
          rx: 0.05, ry: 0.13, rz: 0.05, phase: 0.5)),
    ],
    AnimalKind.pheasant: [
      const PartDef(PartRole.body, py: 0.42, rx: 0.19, ry: 0.19, rz: 0.3),
      ..._pair(const PartDef(PartRole.wing,
          px: 0.15, py: 0.45, rx: 0.05, ry: 0.13, rz: 0.24, slot: 2)),
      const PartDef(PartRole.head,
          py: 0.55, pz: 0.2, oy: 0.2, oz: 0.06,
          rx: 0.09, ry: 0.12, rz: 0.09, slot: 1),
      const PartDef(PartRole.head,
          py: 0.55, pz: 0.2, oy: 0.2, oz: 0.16,
          rx: 0.025, ry: 0.025, rz: 0.05, slot: 2),
      const PartDef(PartRole.tail,
          py: 0.5, pz: -0.25, oy: 0.04, oz: -0.32,
          rx: 0.035, ry: 0.03, rz: 0.38, pitch: -0.35),
      const PartDef(PartRole.leg,
          px: 0.06, py: 0.26, pz: 0.02, oy: -0.13,
          rx: 0.02, ry: 0.13, rz: 0.02, slot: 2),
      const PartDef(PartRole.leg,
          px: -0.06, py: 0.26, pz: 0.02, oy: -0.13,
          rx: 0.02, ry: 0.13, rz: 0.02, slot: 2, phase: 0.5),
    ],
    AnimalKind.crab: [
      const PartDef(PartRole.body, py: 0.28, rx: 0.5, ry: 0.18, rz: 0.35),
      ..._pair(const PartDef(PartRole.head,
          px: 0.12, py: 0.45, pz: 0.25, rx: 0.04, ry: 0.08, rz: 0.04,
          slot: 2)),
      ..._pair(const PartDef(PartRole.head,
          px: 0.4, py: 0.3, pz: 0.35, oz: 0.12,
          rx: 0.16, ry: 0.1, rz: 0.14, slot: 1)),
      for (final (z, ph) in const [(-0.2, 0.0), (0.0, 0.5), (0.2, 0.0)])
        ..._pair(PartDef(PartRole.legSide,
            px: 0.4, py: 0.25, pz: z, ox: 0.25, oy: -0.1,
            rx: 0.25, ry: 0.035, rz: 0.035, roll: -0.4, phase: ph)),
    ],
  };

  /// Cuántas piezas tiene la especie.
  static int count(AnimalKind k) => parts[k]!.length;

  /// Escribe la pose de cada pieza en [out] (tantas como [count]).
  /// [len] es el largo del animal (u), [walk] su paso de caminar y [t] el
  /// reloj (s).
  static void pose(
    AnimalDef def, {
    required double len,
    required double speed,
    required double gait,
    required double headDown,
    required double alertness,
    required double t,
    required List<PartPose> out,
  }) {
    final list = parts[def.kind]!;
    final walkK = (speed / def.walkSpeed).clamp(0.0, 1.0);
    final runK = ((speed - def.walkSpeed) /
            math.max(0.01, def.fleeSpeed - def.walkSpeed))
        .clamp(0.0, 1.0);
    final amp = 0.45 * walkK + 0.35 * runK;
    final cyc = 2 * math.pi * gait;
    // El conejo salta; los demás se mecen un poco.
    final bounce = def.kind == AnimalKind.rabbit
        ? (math.sin(cyc / 2)).abs() * 0.35 * walkK
        : (math.sin(cyc * 2)).abs() * 0.03 * walkK;
    final headPitch = headDown * 0.9 - alertness * 0.25;
    final bob = def.kind == AnimalKind.pheasant
        ? math.sin(cyc) * 0.05 * walkK
        : 0.0;

    for (var i = 0; i < list.length; i++) {
      final d = list[i];
      final o = out[i];
      var pitch = d.pitch, roll = d.roll;
      var ox = d.ox, oy = d.oy, oz = d.oz;
      var py = d.py + bounce;
      switch (d.role) {
        case PartRole.head:
          pitch += headPitch;
          oz += bob;
        case PartRole.leg:
          pitch += math.sin(cyc + d.phase * 2 * math.pi) * amp;
          py -= bounce; // las patas siguen en el suelo
        case PartRole.legSide:
          roll += math.sin(cyc + d.phase * 2 * math.pi) * amp * 0.6 *
              (d.px >= 0 ? 1 : -1);
          py -= bounce;
        case PartRole.tail:
          pitch += -alertness * 0.8 + math.sin(t * 3 + d.pz) * 0.08;
        case PartRole.wing:
          roll += runK * math.sin(t * 30) * 0.5 * (d.px >= 0 ? -1 : 1);
        case PartRole.body:
          break;
      }
      if (d.role == PartRole.legSide) {
        // Patas de costado: giran en Z alrededor de su cadera.
        final c = math.cos(roll), s = math.sin(roll);
        final rx = ox * c - oy * s;
        oy = ox * s + oy * c;
        ox = rx;
      }
      // Centro = pivote + X(pitch del pivote) · desplazamiento.
      final pp = switch (d.role) {
        PartRole.head => headPitch,
        PartRole.legSide => 0.0,
        _ => pitch - d.pitch,
      };
      final c = math.cos(pp), s = math.sin(pp);
      final ry = oy * c - oz * s;
      final rz = oy * s + oz * c;
      o
        ..x = (d.px + ox) * len
        ..y = (py + ry) * len
        ..z = (d.pz + rz) * len
        ..yaw = 0
        ..pitch = pitch
        ..roll = roll
        ..sx = d.rx * len
        ..sy = d.ry * len
        ..sz = d.rz * len
        ..slot = d.slot;
    }
  }

  /// Un pez de tres piezas (cabeza, cuerpo, cola) que ondula a lo largo
  /// (§5.1). [len] en u; [swim] 0–1 (más rápido, más ondulación).
  static void fishPose(double len, double t, double swim, List<PartPose> out) {
    const zs = [0.32, 0.0, -0.36];
    const rs = [
      (0.12, 0.16, 0.2),
      (0.14, 0.2, 0.3),
      (0.03, 0.17, 0.14),
    ];
    final freq = 6 + 8 * swim;
    for (var i = 0; i < 3; i++) {
      final along = i / 2; // 0 cabeza, 1 cola
      final a = (0.05 + 0.3 * along) * (0.4 + swim);
      final ph = t * freq - along * 2.2;
      final o = out[i];
      final (rx, ry, rz) = rs[i];
      o
        ..x = math.sin(ph) * a * 0.3 * len
        ..y = 0
        ..z = zs[i] * len
        ..yaw = math.cos(ph) * a
        ..pitch = 0
        ..roll = 0
        ..sx = rx * len
        ..sy = ry * len
        ..sz = rz * len
        ..slot = i == 2 ? 1 : 0;
    }
  }
}
