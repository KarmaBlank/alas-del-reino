import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import 'breeze.dart';

/// Hilos de viento (`clouds.md` §9): soplos blancos, cortos y curvos que
/// pasan cerca del viajero a favor del viento, como en las películas de
/// Ghibli. Pocos y espaciados: se ve que sopla, sin llamar la atención.
///
/// Aquí solo se decide dónde nace cada hilo y cuánto lleva de vida; el
/// shader (`wind_wisps.fmat`) lo dibuja y lo mueve.
class WindWisps {
  WindWisps({this.count = 8, int seed = 3}) : _rng = math.Random(seed) {
    for (var i = 0; i < count; i++) {
      // Escalonados: no nacen todos juntos.
      _born.add(-_rng.nextDouble() * 6);
      _life.add(_newLife());
      _next.add(_born[i] + _life[i] + _rest());
      _origin.add(Vector3.zero());
      _wasLive.add(false);
    }
  }

  final int count;
  final math.Random _rng;
  final List<double> _born = [];
  final List<double> _life = [];
  final List<double> _next = [];
  final List<Vector3> _origin = [];
  final List<bool> _wasLive = [];
  final List<double> _births = [];
  bool _placed = false;

  /// La vida (s) de cada hilo que empezó a verse desde la última vez, y
  /// los olvida (el soplo de `audio.md` §10.4).
  List<double> takeBirths() {
    final out = List<double>.of(_births);
    _births.clear();
    return out;
  }

  /// Por debajo de esta brisa es calma, y en calma solo esta parte de
  /// los hilos que tocaba nacer nace (0,06 hasta 2026-12-13: en calma
  /// casi nunca se veía uno; `clima.md` §11.7).
  static const calmBelow = 0.15, calmChance = 0.075;

  /// Cuánto dura un hilo y cuánto espera hasta el siguiente.
  double _newLife() => 2.6 + _rng.nextDouble() * 1.8;
  double _rest() => 0.5 + _rng.nextDouble() * 3.5;

  /// Avanza al tiempo [time]: los hilos que terminaron renacen alrededor de
  /// [center] (el viajero), del lado de donde viene el viento.
  ///
  /// [breeze]: la ráfaga que pasa (0..1); null, el reloj de `Breeze`.
  void update(double time, Vector3 center, Vector3 wind, {double? breeze}) {
    final up = center.normalized();
    final w = (wind - up * wind.dot(up));
    if (w.length2 < 1e-8) return;
    w.normalize();
    final side = up.cross(w);
    // Nacen sobre todo con la brisa (`Breeze`); en calma, de vez en
    // cuando uno suelto.
    final gust = breeze ?? Breeze.at(time);
    for (var i = 0; i < count; i++) {
      // Lejos del viajero (se fue volando) también renace.
      final far = _origin[i].distanceTo(center) > 7;
      if (!_placed || far || time >= _next[i]) {
        if (gust < calmBelow && _rng.nextDouble() > calmChance) {
          // Calma: esperar un poco y volver a probar, sin verse.
          _born[i] = time - 1e4;
          _next[i] = time + 1 + _rng.nextDouble() * 2;
          _origin[i].setFrom(center);
          continue;
        }
        // Al empezar o al quedar lejos, escalonados para que no aparezcan
        // todos a la vez.
        _born[i] = time + (!_placed || far ? _rng.nextDouble() * 3 : 0);
        _life[i] = _newLife();
        _next[i] = _born[i] +
            _life[i] +
            (gust >= calmBelow ? 0.2 + _rng.nextDouble() : _rest());
        _origin[i] = center +
            w * (-2.5 + _rng.nextDouble() * 2.5) +
            side * (-2.5 + _rng.nextDouble() * 5) +
            up * (0.1 + _rng.nextDouble() * 0.6);
      }
    }
    _placed = true;
    for (var i = 0; i < count; i++) {
      final age = (time - _born[i]) / _life[i];
      final live = age >= 0 && age < 1;
      if (live && !_wasLive[i] && _births.length < 16) _births.add(_life[i]);
      _wasLive[i] = live;
    }
  }

  /// Cada hilo: dónde nació (xyz) y su edad de 0 a 1 (w; fuera de 0..1
  /// no se ve).
  List<Vector4> active(double time) => [
    for (var i = 0; i < count; i++)
      Vector4(
        _origin[i].x,
        _origin[i].y,
        _origin[i].z,
        (time - _born[i]) / _life[i],
      ),
  ];
}
