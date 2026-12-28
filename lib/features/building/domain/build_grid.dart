import 'dart:math' as math;

import 'base_grid.dart';
import 'pieces.dart';

/// Adónde apunta el martillo, en el marco de la base (`construccion.md`
/// §3): el punto golpeado (x, h, z), la normal de la cara (nx, ny, nz) y
/// si fue el terreno o una pieza.
typedef BuildAim = ({
  double x,
  double h,
  double z,
  double nx,
  double ny,
  double nz,
  bool ground,
});

/// Dónde cae una pieza: punto, alto del pie, giro, nivel y la clave del
/// lugar que ocupa (null: libre, no ocupa lugar de la grilla).
typedef Placement = ({
  double x,
  double z,
  double h,
  double yaw,
  int level,
  String? slot,
  bool free,
});

/// La grilla 3D de v2 (§3): celdas de 0,4 u y niveles de 0,42 u desde el
/// centro de la base. Dart puro.
abstract final class BuildGrid {
  static const cell = BaseRules.cell;
  static const level = BaseRules.wallHeight;

  /// Paso del giro sin grilla (15°).
  static const freeYawStep = 0.2617993877991494;

  /// El nivel de un pie a la altura [h].
  static int levelOf(double h) => (h / level + 1e-6).floor();

  /// El nivel más cercano a un suelo de alto [ground] (un poco hacia abajo:
  /// el terreno puede asomar unos centímetros, mejor que flotar).
  static int groundLevel(double ground) => ((ground - 0.06) / level).round();

  /// La clave del lugar de [def] en (x, z, yaw) del nivel [lvl], o null
  /// si no ocupa lugar (libres, establo, corral, caminos sueltos).
  static String? slotOf(PieceDef def, double x, double z, double yaw,
      int lvl) {
    if (def.isPath) {
      final i = (x / cell).floor(), j = (z / cell).floor();
      return 'p:$i:$j';
    }
    switch (def.snap) {
      case Snap.free:
        return null;
      case Snap.vertex:
        // Las grandes (establo, corral) chocan por su radio.
        if (def.modelRadius > 0.3) return null;
        final i = (x / cell).round(), j = (z / cell).round();
        return 'v:$i:$j:$lvl';
      case Snap.cell:
      case Snap.edge:
        final s = GridSnap.snap(def, x, z, yaw).slot;
        if (s == null) return null;
        // La viga tiene su lugar en el borde, aparte del de la pared
        // (`construccion_v3.md` §3): la faja que separa dos pisos.
        return isBeam(def) ? '$s:$lvl:v' : '$s:$lvl';
    }
  }

  /// Las vigas de borde: derechas y diagonales.
  static bool isBeam(PieceDef def) =>
      def.snap == Snap.edge &&
      (def.id == Pieces.vigaMadera ||
          def.id == Pieces.vigaTroncos ||
          def.id == Pieces.vigaDiagonal ||
          def.id == Pieces.vigaDiagonal45);

  /// La clave del lugar de una pieza ya puesta (de su alto): para las de
  /// v1, el nivel sale de `h` (estaban a ras del suelo: nivel 0).
  static String? slotOfPlaced(PieceDef def, double x, double z, double yaw,
          double h, {bool free = false}) =>
      free ? null : slotOf(def, x, z, yaw, groundLevel(h + 0.06));

  /// Encaja [def] donde apunta [aim] con el giro pedido [yaw].
  ///
  /// - Con [grid]: celda, borde o esquina del nivel que toca (§3). Si
  ///   apunta a una pieza, va del lado de la cara que mira; si apunta al
  ///   terreno, al nivel más cercano a ese suelo.
  /// - Sin [grid]: el punto exacto, con el giro de a 15°.
  ///
  /// [groundAt] da el alto del terreno en (x, z) (para los caminos, que
  /// siempre van pegados a él, y los muebles con grilla).
  static Placement place(
    PieceDef def,
    BuildAim aim,
    double yaw, {
    required bool grid,
    required double Function(double x, double z) groundAt,
  }) {
    // Un pelín del lado de afuera de la cara que se mira.
    const eps = 0.02;
    final px = aim.x + aim.nx * eps,
        ph = aim.h + aim.ny * eps,
        pz = aim.z + aim.nz * eps;

    if (def.isPath) {
      if (!grid) {
        final y = (yaw / freeYawStep).round() * freeYawStep;
        return (
          x: px,
          z: pz,
          h: groundAt(px, pz),
          yaw: y,
          level: 0,
          slot: null,
          free: true,
        );
      }
      final i = (px / cell).floor(), j = (pz / cell).floor();
      final x = (i + 0.5) * cell, z = (j + 0.5) * cell;
      return (
        x: x,
        z: z,
        h: groundAt(x, z),
        yaw: GridSnap.quarter(yaw) * math.pi / 2,
        level: 0,
        slot: 'p:$i:$j',
        free: false,
      );
    }

    if (!grid) {
      final y = (yaw / freeYawStep).round() * freeYawStep;
      // Contra una cara de costado, la pieza se aparta medio grosor; desde
      // abajo, cuelga.
      final side = math.sqrt(aim.nx * aim.nx + aim.nz * aim.nz);
      final half = switch (def.snap) {
        Snap.cell => cell / 2,
        Snap.edge => 0.03 * BaseRules.scale,
        _ => math.max(def.radius, 0.03),
      };
      var h = aim.h;
      if (aim.ny < -0.5) h -= def.height;
      return (
        x: aim.x + (side > 0.5 ? aim.nx / side * half : 0),
        z: aim.z + (side > 0.5 ? aim.nz / side * half : 0),
        h: h,
        yaw: y,
        level: levelOf(h + 0.01),
        slot: null,
        free: true,
      );
    }

    // Con grilla.
    if (def.snap == Snap.free) {
      // Muebles: a 0,1 u, sobre lo que se mira (no van por niveles).
      final x = (px / 0.1).round() * 0.1, z = (pz / 0.1).round() * 0.1;
      final step = def.yawStep;
      return (
        x: x,
        z: z,
        h: aim.ground ? groundAt(x, z) : aim.h,
        yaw: (yaw / step).round() * step,
        level: levelOf(aim.h + 0.01),
        slot: null,
        free: false,
      );
    }
    final lvl = aim.ground ? groundLevel(aim.h) : levelOf(ph);
    final s = GridSnap.snap(def, px, pz, yaw);
    return (
      x: s.x,
      z: s.z,
      h: lvl * level,
      // En v2 toda pieza de celda gira de a 90° (escaleras, lomas; los
      // suelos y bloques giran la veta). El lugar no cambia con el giro.
      yaw: def.snap == Snap.cell
          ? GridSnap.quarter(yaw) * math.pi / 2 +
              // La pared diagonal va de esquina a esquina (v3 §2.1).
              (def.layer == CellLayer.diagonal ? math.pi / 4 : 0)
          : s.yaw,
      level: lvl,
      slot: slotOf(def, s.x, s.z, s.yaw, lvl),
      free: false,
    );
  }

  /// La misma colocación un nivel más arriba (si el lugar está ocupado, el
  /// martillo prueba encima: mirar una pared pone la de arriba).
  static Placement up(PieceDef def, Placement p) {
    final lvl = p.level + 1;
    return (
      x: p.x,
      z: p.z,
      h: lvl * level,
      yaw: p.yaw,
      level: lvl,
      slot: slotOf(def, p.x, p.z, p.yaw, lvl),
      free: p.free,
    );
  }
}
