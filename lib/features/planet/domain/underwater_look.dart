import 'package:vector_math/vector_math.dart';

/// Cómo se ve bajo el agua (`water.md` §6.1): la neblina y el color de la
/// imagen cuando la cámara está bajo la superficie. Todo se mezcla con el
/// fundido de entrada (0..1) que ya tenía la neblina turquesa.
///
/// Antes solo había neblina (0,12, verde azulada): el fondo a 3–5 u
/// quedaba como arena pálida bajo el sol y no se sentía estar abajo.
abstract final class UnderwaterLook {
  /// Neblina: color y densidad (exponencial; a 4 u tapa ~55 %).
  static final fogColor = Vector3(0.02, 0.17, 0.27);
  static const fogDensity = 0.2;

  /// Ganancia por canal: el rojo se apaga primero (como en el agua de
  /// verdad), así hasta lo cercano se ve verde azulado.
  static final gain = Vector3(0.7, 0.9, 1.0);

  /// Balance de blancos (− más frío) y viñeta que se suma.
  static const temperature = -0.25, vignette = 0.25;

  /// Cuánto baja la exposición.
  static const dim = 0.12;
}
