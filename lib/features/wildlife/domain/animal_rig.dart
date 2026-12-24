import 'dart:math' as math;

import 'game_animals.dart';

/// Papel de una pieza en la animación (`pesca_y_cocina.md` §3.3).
/// [ear]: cuelga de la cabeza y se mueve sola (alerta, huida, temblor).
/// [detail]: pieza chica que se deja de dibujar lejos (§13.6).
enum PartRole { body, head, ear, leg, legSide, tail, wing }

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
      ..._pair(const PartDef(PartRole.ear,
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
      ..._pair(const PartDef(PartRole.ear,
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
      ..._pair(const PartDef(PartRole.ear,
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
    // Uro (§13.1): grande y pesado, giba, cuernos hacia arriba y afuera.
    AnimalKind.aurochs: [
      const PartDef(PartRole.body, py: 0.55, rx: 0.2, ry: 0.22, rz: 0.42),
      const PartDef(PartRole.body,
          py: 0.68, pz: 0.16, rx: 0.15, ry: 0.14, rz: 0.22),
      const PartDef(PartRole.body,
          py: 0.48, pz: 0.02, rx: 0.15, ry: 0.13, rz: 0.3, slot: 1),
      const PartDef(PartRole.head,
          py: 0.62, pz: 0.38, oy: -0.04, oz: 0.12,
          rx: 0.1, ry: 0.11, rz: 0.16, pitch: 0.2),
      const PartDef(PartRole.head,
          py: 0.62, pz: 0.38, oy: -0.09, oz: 0.25,
          rx: 0.07, ry: 0.06, rz: 0.06, slot: 1),
      ..._pair(const PartDef(PartRole.head,
          px: 0, py: 0.62, pz: 0.38, ox: 0.11, oy: 0.06, oz: 0.08,
          rx: 0.1, ry: 0.022, rz: 0.022, slot: 2, roll: 0.5)),
      ..._pair(const PartDef(PartRole.ear,
          px: 0, py: 0.62, pz: 0.38, ox: 0.11, oy: -0.01, oz: 0.04,
          rx: 0.05, ry: 0.02, rz: 0.03)),
      const PartDef(PartRole.tail,
          py: 0.62, pz: -0.42, oy: -0.12, rx: 0.015, ry: 0.14, rz: 0.015),
      const PartDef(PartRole.tail,
          py: 0.62, pz: -0.42, oy: -0.27, rx: 0.03, ry: 0.04, rz: 0.03,
          slot: 2),
      ..._pair(const PartDef(PartRole.leg,
          px: 0.12, py: 0.42, pz: 0.27, oy: -0.2,
          rx: 0.05, ry: 0.21, rz: 0.05)),
      ..._pair(const PartDef(PartRole.leg,
          px: 0.12, py: 0.42, pz: -0.27, oy: -0.2,
          rx: 0.055, ry: 0.21, rz: 0.055, phase: 0.5)),
    ],
    // Zorro (§13.1): hocico fino, orejas paradas y cola tupida.
    AnimalKind.fox: [
      const PartDef(PartRole.body, py: 0.3, rx: 0.12, ry: 0.12, rz: 0.34),
      const PartDef(PartRole.body,
          py: 0.27, pz: 0.17, rx: 0.1, ry: 0.1, rz: 0.12, slot: 1),
      const PartDef(PartRole.head,
          py: 0.36, pz: 0.3, oy: 0.05, oz: 0.06,
          rx: 0.11, ry: 0.1, rz: 0.12),
      const PartDef(PartRole.head,
          py: 0.36, pz: 0.3, oy: 0.02, oz: 0.19,
          rx: 0.045, ry: 0.04, rz: 0.1, slot: 1),
      const PartDef(PartRole.head,
          py: 0.36, pz: 0.3, oy: 0.03, oz: 0.29,
          rx: 0.018, ry: 0.016, rz: 0.016, slot: 2),
      ..._pair(const PartDef(PartRole.ear,
          px: 0, py: 0.36, pz: 0.3, ox: 0.06, oy: 0.15, oz: 0.03,
          rx: 0.04, ry: 0.08, rz: 0.02)),
      const PartDef(PartRole.tail,
          py: 0.34, pz: -0.32, oy: -0.06, oz: -0.22,
          rx: 0.08, ry: 0.08, rz: 0.25, pitch: -0.35),
      const PartDef(PartRole.tail,
          py: 0.34, pz: -0.32, oy: -0.2, oz: -0.44,
          rx: 0.05, ry: 0.05, rz: 0.08, slot: 1, pitch: -0.35),
      ..._pair(const PartDef(PartRole.leg,
          px: 0.07, py: 0.2, pz: 0.2, oy: -0.1,
          rx: 0.03, ry: 0.11, rz: 0.03, slot: 2)),
      ..._pair(const PartDef(PartRole.leg,
          px: 0.07, py: 0.2, pz: -0.2, oy: -0.1,
          rx: 0.035, ry: 0.11, rz: 0.035, slot: 2, phase: 0.5)),
    ],
    // Granja (`granja.md` §5.1). Gallina: redonda, cresta roja y cola
    // corta alzada; cabecea al caminar como el faisán.
    AnimalKind.hen: [
      const PartDef(PartRole.body, py: 0.4, rx: 0.2, ry: 0.2, rz: 0.26),
      ..._pair(const PartDef(PartRole.wing,
          px: 0.15, py: 0.42, rx: 0.05, ry: 0.12, rz: 0.2, slot: 1)),
      const PartDef(PartRole.head,
          py: 0.52, pz: 0.16, oy: 0.18, oz: 0.05,
          rx: 0.09, ry: 0.1, rz: 0.09),
      const PartDef(PartRole.head,
          py: 0.52, pz: 0.16, oy: 0.3, oz: 0.05,
          rx: 0.02, ry: 0.06, rz: 0.07, slot: 2),
      const PartDef(PartRole.head,
          py: 0.52, pz: 0.16, oy: 0.1, oz: 0.12,
          rx: 0.025, ry: 0.04, rz: 0.02, slot: 2),
      const PartDef(PartRole.head,
          py: 0.52, pz: 0.16, oy: 0.17, oz: 0.15,
          rx: 0.025, ry: 0.02, rz: 0.04, slot: 1),
      const PartDef(PartRole.tail,
          py: 0.48, pz: -0.22, oy: 0.1, oz: -0.04,
          rx: 0.03, ry: 0.13, rz: 0.08, pitch: -0.5, slot: 1),
      const PartDef(PartRole.leg,
          px: 0.06, py: 0.24, pz: 0.02, oy: -0.12,
          rx: 0.02, ry: 0.12, rz: 0.02, slot: 1),
      const PartDef(PartRole.leg,
          px: -0.06, py: 0.24, pz: 0.02, oy: -0.12,
          rx: 0.02, ry: 0.12, rz: 0.02, slot: 1, phase: 0.5),
    ],
    // Oveja: vellón grande (las dos primeras piezas: se achican al
    // esquilarla), cara y patas oscuras.
    AnimalKind.sheep: [
      const PartDef(PartRole.body, py: 0.5, rx: 0.24, ry: 0.24, rz: 0.4),
      const PartDef(PartRole.body,
          py: 0.62, pz: 0.04, rx: 0.19, ry: 0.15, rz: 0.3),
      const PartDef(PartRole.head,
          py: 0.58, pz: 0.36, oy: 0.02, oz: 0.1,
          rx: 0.09, ry: 0.11, rz: 0.14, pitch: 0.3, slot: 1),
      const PartDef(PartRole.head,
          py: 0.58, pz: 0.36, oy: 0.11, oz: 0.05,
          rx: 0.09, ry: 0.07, rz: 0.09),
      ..._pair(const PartDef(PartRole.ear,
          px: 0, py: 0.58, pz: 0.36, ox: 0.1, oy: 0.04, oz: 0.06,
          rx: 0.07, ry: 0.02, rz: 0.03, slot: 1)),
      const PartDef(PartRole.tail,
          py: 0.52, pz: -0.4, oy: -0.04, rx: 0.05, ry: 0.07, rz: 0.05),
      ..._pair(const PartDef(PartRole.leg,
          px: 0.11, py: 0.32, pz: 0.24, oy: -0.17,
          rx: 0.035, ry: 0.17, rz: 0.035, slot: 1)),
      ..._pair(const PartDef(PartRole.leg,
          px: 0.11, py: 0.32, pz: -0.24, oy: -0.17,
          rx: 0.035, ry: 0.17, rz: 0.035, slot: 1, phase: 0.5)),
    ],
    // Cabra: flaca, cuernos hacia atrás y barba.
    AnimalKind.goat: [
      const PartDef(PartRole.body, py: 0.52, rx: 0.15, ry: 0.17, rz: 0.36),
      const PartDef(PartRole.body,
          py: 0.46, rx: 0.12, ry: 0.11, rz: 0.28, slot: 1),
      const PartDef(PartRole.head,
          py: 0.64, pz: 0.32, oy: 0.06, oz: 0.08,
          rx: 0.07, ry: 0.09, rz: 0.13, pitch: 0.2),
      const PartDef(PartRole.head,
          py: 0.64, pz: 0.32, oy: -0.06, oz: 0.14,
          rx: 0.02, ry: 0.06, rz: 0.02, slot: 1),
      ..._pair(const PartDef(PartRole.head,
          px: 0, py: 0.64, pz: 0.32, ox: 0.04, oy: 0.16, oz: -0.02,
          rx: 0.015, ry: 0.1, rz: 0.015, slot: 2, pitch: -0.7, roll: -0.2)),
      ..._pair(const PartDef(PartRole.ear,
          px: 0, py: 0.64, pz: 0.32, ox: 0.09, oy: 0.07, oz: 0.05,
          rx: 0.06, ry: 0.015, rz: 0.025)),
      const PartDef(PartRole.tail,
          py: 0.6, pz: -0.36, oy: 0.05, rx: 0.02, ry: 0.06, rz: 0.02,
          pitch: -0.6),
      ..._pair(const PartDef(PartRole.leg,
          px: 0.09, py: 0.38, pz: 0.24, oy: -0.2,
          rx: 0.03, ry: 0.2, rz: 0.03, slot: 1)),
      ..._pair(const PartDef(PartRole.leg,
          px: 0.09, py: 0.38, pz: -0.24, oy: -0.2,
          rx: 0.03, ry: 0.2, rz: 0.03, slot: 1, phase: 0.5)),
    ],
    // Cerdo trufero: redondo, hocico chato, orejas caídas y cola rizada.
    AnimalKind.pig: [
      const PartDef(PartRole.body, py: 0.34, rx: 0.22, ry: 0.22, rz: 0.42),
      const PartDef(PartRole.head,
          py: 0.36, pz: 0.36, oy: 0, oz: 0.12,
          rx: 0.14, ry: 0.13, rz: 0.15),
      const PartDef(PartRole.head,
          py: 0.36, pz: 0.36, oy: -0.03, oz: 0.27,
          rx: 0.06, ry: 0.05, rz: 0.04, slot: 2),
      ..._pair(const PartDef(PartRole.ear,
          px: 0, py: 0.36, pz: 0.36, ox: 0.08, oy: 0.11, oz: 0.07,
          rx: 0.05, ry: 0.015, rz: 0.05, pitch: 0.5)),
      const PartDef(PartRole.tail,
          py: 0.4, pz: -0.42, oy: 0.03, oz: -0.03,
          rx: 0.03, ry: 0.03, rz: 0.03, slot: 2),
      ..._pair(const PartDef(PartRole.leg,
          px: 0.11, py: 0.2, pz: 0.24, oy: -0.1,
          rx: 0.045, ry: 0.11, rz: 0.045, slot: 1)),
      ..._pair(const PartDef(PartRole.leg,
          px: 0.11, py: 0.2, pz: -0.24, oy: -0.1,
          rx: 0.045, ry: 0.11, rz: 0.045, slot: 1, phase: 0.5)),
    ],
  };

  /// Cuántas piezas tiene la especie.
  static int count(AnimalKind k) => parts[k]!.length;

  /// Cuadrúpedos con paso de 4 tiempos al caminar y galope al huir.
  static bool _quadruped(AnimalKind k) =>
      k == AnimalKind.deer ||
      k == AnimalKind.boar ||
      k == AnimalKind.aurochs ||
      k == AnimalKind.fox ||
      k == AnimalKind.sheep ||
      k == AnimalKind.goat ||
      k == AnimalKind.pig;

  /// Fase (0–1) de una pata de cuadrúpedo: al caminar, secuencia lateral
  /// (atrás izq., delante izq., atrás der., delante der.); al galopar, las
  /// de delante casi juntas y las de atrás casi juntas (§13.5).
  static double _legPhase(PartDef d, double runK) {
    final front = d.pz > 0, left = d.px < 0;
    final walk = front ? (left ? 0.25 : 0.75) : (left ? 0.0 : 0.5);
    final gallop = (front ? 0.0 : 0.5) + (left ? 0.0 : 0.1);
    // Mezcla por el camino corto del círculo.
    var delta = gallop - walk;
    delta -= delta.roundToDouble();
    return walk + delta * runK;
  }

  /// Escribe la pose de cada pieza en [out] (tantas como [count]).
  /// [len] es el largo del animal (u), [gait] su paso y [t] el reloj (s).
  /// [lookYaw]: giro de la cabeza (+ a la derecha); [sleep]: echado (0–1);
  /// [crouch]: agachado antes de huir (0–1) (§13.5).
  static void pose(
    AnimalDef def, {
    required double len,
    required double speed,
    required double gait,
    required double headDown,
    required double alertness,
    required double t,
    required List<PartPose> out,
    double lookYaw = 0,
    double sleep = 0,
    double crouch = 0,
  }) {
    final list = parts[def.kind]!;
    final walkK = (speed / def.walkSpeed).clamp(0.0, 1.0);
    final runK = ((speed - def.walkSpeed) /
            math.max(0.01, def.fleeSpeed - def.walkSpeed))
        .clamp(0.0, 1.0);
    final quad = _quadruped(def.kind);
    final heavy = def.kind == AnimalKind.aurochs;
    final amp = (0.45 * walkK + 0.35 * runK) * (heavy ? 0.8 : 1);
    final cyc = 2 * math.pi * gait;
    // Peso: el cuerpo sube y baja con cada paso (dos veces por ciclo al
    // caminar, una al galopar); el conejo y el zorro saltan al huir.
    final hop = def.kind == AnimalKind.rabbit ||
        (def.kind == AnimalKind.fox && runK > 0);
    final bounce = def.kind == AnimalKind.rabbit
        ? (math.sin(cyc / 2)).abs() * 0.35 * walkK
        : (math.sin(cyc * 2)).abs() * (heavy ? 0.04 : 0.03) * walkK * (1 - runK) +
            (hop ? (math.sin(cyc)).abs() * 0.12 : math.sin(cyc).abs() * 0.06) *
                runK;
    // Respira: el torso se ensancha un 2 % (más lento dormido).
    final breath =
        1 + 0.02 * math.sin(t * (sleep > 0.5 ? 1.6 : 2.6 + 2 * runK));
    // Echado: el cuerpo baja hasta casi apoyar el vientre.
    final drop = sleep * 0.55 + crouch * 0.06;
    final headPitch = headDown * 0.9 - alertness * 0.25 + sleep * 0.35;
    final bob = def.kind == AnimalKind.pheasant || def.kind == AnimalKind.hen
        ? math.sin(cyc) * 0.05 * walkK
        : 0.0;
    // Cabeceo al caminar (cuadrúpedos) y temblor de orejas a ratos.
    final nod = quad ? math.sin(cyc * 2) * 0.06 * walkK : 0.0;
    final twitch = math.pow(math.max(0.0, math.sin(t * 0.7)), 40).toDouble() *
        math.sin(t * 40);
    final earBack = math.max(runK, sleep);
    final cy = math.cos(lookYaw), sy = math.sin(lookYaw);

    for (var i = 0; i < list.length; i++) {
      final d = list[i];
      final o = out[i];
      var pitch = d.pitch, roll = d.roll, yaw = 0.0;
      var ox = d.ox, oy = d.oy, oz = d.oz;
      var py = d.py + bounce;
      var sx = d.rx, syk = d.ry, sz = d.rz;
      var pivotPitch = 0.0;
      var turnsWithHead = false;
      switch (d.role) {
        case PartRole.head:
          pitch += headPitch + nod;
          pivotPitch = headPitch + nod;
          oz += bob;
          py -= drop * d.py * 0.7;
          turnsWithHead = true;
        case PartRole.ear:
          pivotPitch = headPitch + nod;
          // Paradas en alerta, hacia atrás al huir y al dormir.
          pitch += headPitch + nod + alertness * 0.15 - earBack * 0.9;
          roll += (d.px + d.ox >= 0 ? -1 : 1) *
              (twitch * 0.3 * (1 - sleep) + earBack * 0.25);
          py -= drop * d.py * 0.7;
          turnsWithHead = true;
        case PartRole.leg:
          final ph = quad ? _legPhase(d, runK) : d.phase;
          final a = cyc + ph * 2 * math.pi;
          pitch += math.sin(a) * amp * (1 - sleep);
          // La pata se acorta al levantarse (rodilla), y se pliega echada.
          final lift = math.max(0.0, math.cos(a)) * amp * (1 - sleep);
          syk *= 1 - 0.25 * lift - 0.45 * sleep - 0.08 * crouch;
          oy *= 1 - 0.25 * lift - 0.45 * sleep - 0.08 * crouch;
          pitch += sleep * (d.pz > 0 ? 1.3 : -1.3);
          pivotPitch = pitch - d.pitch;
          // Las patas siguen en el suelo; el salto del conejo y del zorro
          // sí las levanta (si no, el cuerpo subía sin ellas).
          py -= (hop ? 0 : bounce) + drop * d.py * 0.6;
        case PartRole.legSide:
          roll += math.sin(cyc + d.phase * 2 * math.pi) * amp * 0.6 *
              (d.px >= 0 ? 1 : -1);
          py -= bounce;
        case PartRole.tail:
          // Se mueve sola, se alza al huir y se recoge al dormir (+ alza la
          // punta: atrás si cuelga, arriba si va hacia atrás).
          pitch += alertness * 0.5 +
              runK * 0.7 -
              sleep * 0.5 +
              math.sin(t * 3 + d.pz) * 0.08 +
              twitch * 0.2;
          yaw = math.sin(t * 1.7 + d.pz * 3) * 0.15 * (1 - runK);
          pivotPitch = pitch - d.pitch;
          py -= drop * d.py;
        case PartRole.wing:
          roll += runK * math.sin(t * 30) * 0.5 * (d.px >= 0 ? -1 : 1);
          py -= drop * d.py;
        case PartRole.body:
          sx *= breath;
          syk *= breath;
          py -= drop * d.py;
      }
      if (d.role == PartRole.legSide) {
        // Patas de costado: giran en Z alrededor de su cadera.
        final c = math.cos(roll), s = math.sin(roll);
        final rx = ox * c - oy * s;
        oy = ox * s + oy * c;
        ox = rx;
      }
      // Centro = pivote + Y(yaw)·X(pitch del pivote)·desplazamiento.
      final c = math.cos(pivotPitch), s = math.sin(pivotPitch);
      final ry = oy * c - oz * s;
      var rz = oy * s + oz * c;
      if (yaw != 0) {
        final cyw = math.cos(yaw), syw = math.sin(yaw);
        final nx = ox * cyw + rz * syw;
        rz = -ox * syw + rz * cyw;
        ox = nx;
      }
      if (turnsWithHead && lookYaw != 0) {
        final nx = ox * cy + rz * sy;
        rz = -ox * sy + rz * cy;
        ox = nx;
        yaw += lookYaw;
      }
      o
        ..x = (d.px + ox) * len
        ..y = (py + ry) * len
        ..z = (d.pz + rz) * len
        ..yaw = yaw
        ..pitch = pitch
        ..roll = roll
        ..sx = sx * len
        ..sy = syk * len
        ..sz = sz * len
        ..slot = d.slot;
    }
  }

  /// Inclinación de todo el cuerpo (rad): [roll] hacia adentro de la curva
  /// y [pitch] (+ nariz abajo) que cabecea al galopar (§13.5).
  static ({double roll, double pitch}) bodyTilt(AnimalDef def,
      {required double speed, required double gait, required double turnRate}) {
    final runK = ((speed - def.walkSpeed) /
            math.max(0.01, def.fleeSpeed - def.walkSpeed))
        .clamp(0.0, 1.0);
    final lean = (turnRate * speed / def.fleeSpeed * 0.18).clamp(-0.35, 0.35);
    final rock = _quadruped(def.kind) || def.kind == AnimalKind.rabbit
        ? math.cos(2 * math.pi * gait) * 0.12 * runK
        : 0.0;
    return (roll: lean, pitch: rock);
  }

  /// Un pez de tres piezas (cabeza, cuerpo, cola) que ondula a lo largo
  /// (§5.1). [len] en u; [swim] 0–1 (más rápido, más ondulación).
  /// Piezas del pez sacado que se muestra delante de la cámara
  /// (`pesca_y_cocina.md` §4.2.8): de perfil, alto y delgado, con cola
  /// en horqueta, aletas, ojos y panza clara. Ranuras: 0 cuerpo, 1 panza,
  /// 2 aletas, 3 ojo, 4 pupila.
  static const trophyParts = 13;

  static void trophyFishPose(double len, double t, List<PartPose> out) {
    var i = 0;
    void put(double x, double y, double z, double sx, double sy, double sz,
        int slot, {double yaw = 0, double pitch = 0}) {
      out[i++]
        ..x = x * len
        ..y = y * len
        ..z = z * len
        ..yaw = yaw
        ..pitch = pitch
        ..roll = 0
        ..sx = sx * len
        ..sy = sy * len
        ..sz = sz * len
        ..slot = slot;
    }

    // Coleteo: la cola va de lado.
    final wag = math.sin(t * 12) * 0.35;
    final tx = math.sin(wag) * 0.1;
    put(0, 0, 0.02, 0.09, 0.19, 0.42, 0); // cuerpo
    put(0, -0.06, 0.05, 0.085, 0.12, 0.32, 1); // panza
    put(0, 0, 0.32, 0.085, 0.15, 0.16, 0); // cabeza
    put(tx * 0.5, 0, -0.36, 0.05, 0.08, 0.1, 0, yaw: wag * 0.5); // pedúnculo
    put(tx, 0.08, -0.47, 0.015, 0.13, 0.07, 2, yaw: wag, pitch: -0.6);
    put(tx, -0.08, -0.47, 0.015, 0.13, 0.07, 2, yaw: wag, pitch: 0.6);
    put(0, 0.19, 0.0, 0.015, 0.08, 0.18, 2, pitch: -0.25); // dorsal
    for (final sd in const [-1.0, 1.0]) {
      put(sd * 0.09, -0.04, 0.18, 0.01, 0.05, 0.08, 2, pitch: 0.4);
      put(sd * 0.072, 0.04, 0.38, 0.035, 0.035, 0.035, 3);
      put(sd * 0.095, 0.04, 0.39, 0.02, 0.02, 0.02, 4);
    }
  }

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
