import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

/// Cómo se ve bajo el agua (`water.md` §6.1 y §6.2): la neblina y el color
/// de la imagen cuando la cámara está bajo la superficie. Todo se mezcla
/// con el fundido de entrada (0..1) que ya tenía la neblina turquesa.
///
/// Antes solo había neblina (0,12, verde azulada): el fondo a 3–5 u
/// quedaba como arena pálida bajo el sol y no se sentía estar abajo.
abstract final class UnderwaterLook {
  /// Neblina cerca de la superficie: color y densidad (exponencial; a 4 u
  /// tapa ~50 %).
  static final fogColor = Vector3(0.03, 0.2, 0.28);
  static const fogDensity = 0.17;

  /// Neblina en lo hondo ([deepAt] u bajo la superficie o más): más
  /// oscura y más espesa.
  static final deepFogColor = Vector3(0.008, 0.06, 0.13);
  static const deepFogDensity = 0.3;
  static const deepAt = 14.0;

  /// 0 en la superficie, 1 a [deepAt] u o más (suave).
  static double deepness(double depth) {
    final t = (depth / deepAt).clamp(0.0, 1.0);
    return t * t * (3 - 2 * t);
  }

  /// El color de la neblina a [depth] u bajo la superficie.
  static Vector3 fogColorAt(double depth) {
    final k = deepness(depth);
    return fogColor * (1 - k) + deepFogColor * k;
  }

  static double fogDensityAt(double depth) =>
      fogDensity + (deepFogDensity - fogDensity) * deepness(depth);

  /// Ganancia por canal: el rojo se apaga primero (como en el agua de
  /// verdad), así hasta lo cercano se ve verde azulado.
  static final gain = Vector3(0.7, 0.9, 1.0);

  /// Balance de blancos (− más frío) y viñeta que se suma.
  static const temperature = -0.25, vignette = 0.25;

  /// Cuánto baja la exposición: en la superficie y en lo hondo.
  static const dim = 0.12, deepDim = 0.35;

  static double dimAt(double depth) => dim + (deepDim - dim) * deepness(depth);

  /// Rayos de sol del motor bajo el agua (`godRays`): intensidad cerca de
  /// la superficie (se apagan hacia lo hondo) y su color.
  static const rays = 0.55;
  static final raysColor = Vector3(0.75, 1.0, 0.95);

  static double raysAt(double depth) =>
      rays * math.exp(-depth / 9) * (1 - 0.5 * deepness(depth));

  /// Fuerza de las cáusticas en el fondo (`terrain.fmat`).
  static const caustics = 1.0;
}
