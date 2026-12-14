/// Partes finas del cuadro para `--medir` (`rendimiento.md` §4.4): un
/// sistema marca sus tramos y el juego los suma a las partes del cuadro.
/// Sin medir ([sink] null) no hace nada más que leer el reloj.
abstract final class SubLaps {
  /// A dónde van los tramos (null: no se mide).
  static void Function(String name, double ms)? sink;

  static final Stopwatch _clock = Stopwatch()..start();
  static int _from = 0;

  /// Empieza a contar.
  static void start() {
    if (sink == null) return;
    _from = _clock.elapsedMicroseconds;
  }

  /// Cierra el tramo [name] (desde [start] o la marca anterior).
  static void mark(String name) {
    final s = sink;
    if (s == null) return;
    final now = _clock.elapsedMicroseconds;
    s(name, (now - _from) / 1000);
    _from = now;
  }
}
