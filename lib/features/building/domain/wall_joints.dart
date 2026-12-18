import 'dart:math' as math;

import 'build_grid.dart';
import 'build_state.dart';
import 'pieces.dart';
import 'wall_holes.dart';

/// Paredes apiladas (`construccion_v3.md` §2.4): una pared con otra justo
/// arriba o justo abajo, en el mismo borde, se ve como una sola pared
/// continua. El marco (la solera de abajo y la viga de arriba) va solo
/// donde la pared termina. Dart puro.
abstract final class WallJoints {
  /// Hay pared justo arriba (sin viga) / justo abajo (sin solera).
  static const above = 1, below = 2;

  /// Las piezas que llevan marco arriba o abajo y lo pierden al apilarse.
  static const trimmed = {
    Pieces.pared,
    Pieces.mediaPared,
    Pieces.ventana,
    Pieces.puerta,
  };

  /// Lo que cuenta como pared arriba o abajo: toda pared, ventana,
  /// puerta, arco, marco o hastial de borde (no cercas ni vigas).
  static bool stacks(String type) =>
      WallHoles.canHole(type) ||
      Pieces.frames.containsKey(type) ||
      const {
        Pieces.ventana,
        Pieces.puerta,
        Pieces.hastial,
        Pieces.hastialLadrillo,
        Pieces.hastialTroncos,
        Pieces.hastialSillar,
        Pieces.hastialAdobe,
        Pieces.ventanaSillar,
        Pieces.ventanaLadrillo,
        Pieces.ventanaRedonda,
        Pieces.puertaRedonda,
        Pieces.arco,
      }.contains(type);

  /// El alto de la pieza (u del mundo): un nivel, o medio en las medias.
  static double heightOf(String type) =>
      WallHoles.canHole(type) && WallHoles.rowsOf(type) == 2
          ? BuildGrid.level / 2
          : BuildGrid.level;

  /// Las uniones de las piezas de [trimmed] entre [pieces] (de una obra):
  /// id → [above] | [below]; las que no tienen ninguna no están.
  static Map<int, int> of(Iterable<PieceRecord> pieces) {
    const eps = 0.03;
    // Por borde (x, z redondeados): lo que apila ahí.
    final byEdge = <(int, int), List<PieceRecord>>{};
    (int, int) key(PieceRecord p) =>
        ((p.x / 0.05).round(), (p.z / 0.05).round());
    final walls = [
      for (final p in pieces)
        if (stacks(p.type)) p,
    ];
    for (final p in walls) {
      (byEdge[key(p)] ??= []).add(p);
    }
    final out = <int, int>{};
    for (final p in walls) {
      if (!trimmed.contains(p.type)) continue;
      final top = p.h + heightOf(p.type);
      var j = 0;
      for (final q in byEdge[key(p)]!) {
        if (identical(q, p) || q.id == p.id) continue;
        if ((q.x - p.x).abs() > eps || (q.z - p.z).abs() > eps) continue;
        // El mismo borde: paralelas (de a 180°).
        if (math.sin(q.yaw - p.yaw).abs() > 0.1) continue;
        if ((q.h - top).abs() < eps) j |= above;
        if ((q.h + heightOf(q.type) - p.h).abs() < eps) j |= below;
      }
      if (j != 0) out[p.id] = j;
    }
    return out;
  }
}
