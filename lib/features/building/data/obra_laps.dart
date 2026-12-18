/// Lo que tardó cada etapa de las obras (y de las casas de aldea) desde la
/// última vez que alguien lo leyó (`construccion_v3.md` §10, «Sin
/// tirones»): la prueba de obra lo lee cada cuadro y guarda el del cuadro
/// peor. Dart puro; si nadie lo lee, solo suma.
abstract final class ObraLaps {
  static final Map<String, double> _ms = {};
  static final Stopwatch _clock = Stopwatch()..start();

  /// Suma [ms] a la etapa [name].
  static void add(String name, double ms) =>
      _ms[name] = (_ms[name] ?? 0) + ms;

  /// Corre [fn] y suma lo que tardó a [name].
  static T time<T>(String name, T Function() fn) {
    final from = _clock.elapsedMicroseconds;
    try {
      return fn();
    } finally {
      add(name, (_clock.elapsedMicroseconds - from) / 1000);
    }
  }

  /// Lo acumulado desde la última lectura (y empieza de cero).
  static Map<String, double> take() {
    final out = Map.of(_ms);
    _ms.clear();
    return out;
  }
}
