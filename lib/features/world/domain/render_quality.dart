import 'dart:math' as math;

/// Calidad gráfica (`render_quality.md`): resolución interna del 3D y
/// pasos de las nubes. Dart puro.
enum QualityMode {
  auto('Automática'),
  high('Alta'),
  medium('Media'),
  low('Baja');

  const QualityMode(this.label);
  final String label;

  static QualityMode parse(String? s) =>
      values.firstWhere((m) => m.name == s, orElse: () => QualityMode.auto);
}

/// Los escalones de resolución (1 = nativa). Las nubes dan pasos más
/// largos cuanto más baja (menos muestras por píxel).
abstract final class QualityLevels {
  static const scales = [1.0, 0.85, 0.7, 0.6, 0.5];

  static double scaleFor(QualityMode m) => switch (m) {
        QualityMode.high || QualityMode.auto => 1.0,
        QualityMode.medium => 0.7,
        QualityMode.low => 0.5,
      };

  /// Multiplicador del paso del rayo de las nubes para una escala.
  static double cloudStepFor(double scale) =>
      1.0 + (1.0 - scale).clamp(0.0, 0.5) * 2.0;
}

/// Baja la resolución cuando los FPS no llegan y la sube con cuidado
/// cuando sobran (`render_quality.md` §2).
class AutoQuality {
  /// Por debajo de esto, se baja un escalón.
  static const lowFps = 50.0;

  /// Por encima (casi 60 con vsync), se prueba subir.
  static const highFps = 58.5;

  /// Al abrir: el mundo carga y los primeros cuadros no cuentan.
  static const warmup = 6.0;

  int _level = 0;
  double _time = 0;
  double _low = 0;
  double _high = 0;
  double _cooldown = 0;

  /// Después de una subida que hizo caer los FPS: no volver a probar en
  /// un rato (evita el sube y baja).
  double _noRaise = 0;
  double _sinceRaise = 1e9;

  /// ¿Sirvió bajar? (`render_quality.md` §2.1). Los FPS antes de bajar,
  /// los medidos después y cuánto se esperó.
  static const gain = 1.06, verifyFor = 1.5, holdFirst = 20.0, holdMost = 120.0;
  double _before = 0, _lowSum = 0, _after = 0, _afterTime = 0;
  bool _checking = false;
  double _noLower = 0, _hold = holdFirst;

  int get level => _level;
  double get scale => QualityLevels.scales[_level];

  /// Una muestra de [fps] promediada en [dt] segundos. [loading]: el
  /// mundo se está generando (no cuenta). Devuelve si cambió la escala.
  bool sample(double fps, double dt, {bool loading = false}) {
    _time += dt;
    _cooldown -= dt;
    _noRaise -= dt;
    _noLower -= dt;
    _sinceRaise += dt;
    if (loading || _time < warmup) {
      _low = 0;
      _lowSum = 0;
      _high = 0;
      _checking = false;
      return false;
    }
    // Con la escala nueva ya asentada: si los FPS no subieron, el límite es
    // el procesador y dibujar menos píxeles solo desenfoca. Se deshace.
    if (_checking && _cooldown <= 0) {
      _after += fps * dt;
      _afterTime += dt;
      if (_afterTime < verifyFor) return false;
      _checking = false;
      if (_after / _afterTime < _before * gain) {
        _level--;
        _noLower = _hold;
        _hold = math.min(holdMost, _hold * 2);
        _reset(2.5);
        return true;
      }
      _hold = holdFirst;
    }
    _lowSum = fps < lowFps ? _lowSum + fps * dt : 0;
    _low = fps < lowFps ? _low + dt : 0;
    _high = fps > highFps ? _high + dt : 0;
    if (_low >= 1.5 &&
        _cooldown <= 0 &&
        _noLower <= 0 &&
        _level < QualityLevels.scales.length - 1) {
      if (_sinceRaise < 8) _noRaise = 90;
      _level++;
      _before = _lowSum / _low;
      _after = 0;
      _afterTime = 0;
      _checking = true;
      _reset(2.5);
      return true;
    }
    if (_high >= 12 && _cooldown <= 0 && _noRaise <= 0 && _level > 0) {
      _level--;
      _sinceRaise = 0;
      _reset(4);
      return true;
    }
    return false;
  }

  void _reset(double cooldown) {
    _low = 0;
    _lowSum = 0;
    _high = 0;
    _cooldown = cooldown;
  }
}
