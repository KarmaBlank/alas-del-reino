import 'build_grid.dart';
import 'pieces.dart';
import 'wall_holes.dart';

/// Cuánto baja un pilar de piedra bajo su pie hasta el terreno
/// (`construccion_v3.md` §2.1): va en la máscara de la pieza (el pilar no
/// tiene huecos), así el pilar es una sola pieza que llega justo al suelo,
/// con su basa hundida, en vez de quedar corto en el aire o hundido de
/// más. Dart puro.
abstract final class PillarDepth {
  /// De a cuánto se guarda (u del mundo).
  static const step = 0.02;

  /// Lo más que baja: lo que se hunde un cimiento (2 niveles y 0,2).
  static const max = 2 * BuildGrid.level + 0.2;

  static final int _top = 1 + (max / step).round();

  /// El pilar, el pilote y el cimiento de celda (bajan hasta el terreno).
  static bool applies(String type) =>
      type == Pieces.pilarPiedra ||
      type == Pieces.piloteTronco ||
      type == Pieces.cimientoPiedra;

  /// La máscara para un pie a [gap] sobre el terreno (0 es «sin medir»:
  /// los pilares de antes, que bajan [max]).
  static int maskFor(double gap) => 1 + (gap.clamp(0.0, max) / step).round();

  /// Lo que baja bajo el pie, en u del mundo.
  static double depthOf(int mask) => mask <= 0 ? max : (mask - 1) * step;

  static bool valid(int mask) => mask >= 1 && mask <= _top;
}

/// La máscara de una pieza: huecos de pared (`WallHoles`) o lo que baja un
/// pilar ([PillarDepth]).
abstract final class PieceMasks {
  /// Si [mask] vale para [type] (0 siempre vale).
  static bool valid(String type, int mask) =>
      mask == 0 ||
      (PillarDepth.applies(type)
          ? PillarDepth.valid(mask)
          : WallHoles.why(type, mask) == null);

  /// Si [type] con [mask] se dibuja con una variante propia.
  static bool variant(String type, int mask) =>
      mask != 0 && valid(type, mask) &&
      (PillarDepth.applies(type) || WallHoles.holes(mask) != 0);
}
