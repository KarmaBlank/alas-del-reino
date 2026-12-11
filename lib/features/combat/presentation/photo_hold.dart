/// La pausa de las fotos (`combate.md` §18.32): al escribir el nombre de
/// una captura, el combate (flechas, hechizos, chispas, anillos y luces)
/// se queda quieto un momento, para que el script que saca la pantalla
/// alcance lo que se quiso fotografiar (tarda ~0,3–0,5 s). El guion
/// tampoco avanza mientras dura. Fuera de los guiones de fotos no hace
/// nada.
abstract final class PhotoHold {
  static double _left = 0;

  /// Cuánto dura cada pausa (s).
  static const length = 1.1;

  /// Si está en pausa ahora.
  static bool get on => _left > 0;

  /// Empieza una pausa.
  static void start([double s = length]) => _left = s;

  /// El paso de tiempo del combate con el real [dt]: 0 en pausa.
  static double pass(double dt) {
    if (_left <= 0) return dt;
    _left -= dt;
    return 0;
  }
}
