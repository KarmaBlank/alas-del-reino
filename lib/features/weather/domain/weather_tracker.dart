import 'package:vector_math/vector_math.dart';

import 'weather_field.dart';
import 'weather_state.dart';

/// El clima donde está la cámara, recalculado cada [interval] segundos
/// (`clima.md` §6: la CPU del clima ≤ 0,1 ms por cuadro) y suavizado entre
/// medidas para que nada salte.
class WeatherTracker {
  WeatherTracker(this.field, this.state);

  final WeatherField field;
  final WeatherState state;

  /// Cada cuánto se mide el clima (s).
  static const interval = 0.5;

  /// Tiempo (s) en que lo que se ve alcanza a la medida nueva.
  static const ease = 1.5;

  WeatherSample _target = WeatherSample.clear;
  WeatherSample _now = WeatherSample.clear;
  double _wait = 0;
  bool _first = true;

  /// El clima de ahora (suavizado).
  WeatherSample get current => _now;

  /// La última medida, sin suavizar.
  WeatherSample get target => _target;

  /// Avanza [dt] segundos con la cámara en [p] (altura [altitude] sobre el
  /// mar) y el reloj del mundo en [t].
  WeatherSample update(double dt, Vector3 p, double t, {double altitude = 0}) {
    _wait -= dt;
    if (_wait <= 0 || _first) {
      _wait = interval;
      _target = state.sample(field, p, t, altitude: altitude);
      if (_first) {
        _now = _target;
        _first = false;
      }
    }
    final k = (dt / ease).clamp(0.0, 1.0);
    _now = _now.lerp(_target, k);
    return _now;
  }

  /// Vuelve a medir en el próximo cuadro sin suavizar (al cargar, al
  /// teletransportarse o al forzar un clima).
  void snap() => _first = true;
}
