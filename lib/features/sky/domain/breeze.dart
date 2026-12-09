/// Brisas de vez en cuando (`audio.md` §9.5, `clouds.md` §9): casi todo
/// el tiempo hay calma y cada 16 a 56 s pasa una brisa de 4 a 8 s que
/// sube y baja suave. La oyen el viento y las hojas, y los hilos de
/// viento nacen sobre todo en ella.
///
/// Es una función del tiempo del mundo (`WorldGame.worldTime`), sin
/// estado: el sonido y lo que se ve dan la misma brisa, y en el coop
/// bastaría compartir el reloj. Dart puro y sin reservar.
library;

import 'dart:math' as math;

abstract final class Breeze {
  /// Cada tramo de [slot] s tiene una brisa, en algún lugar de su medio.
  static const slot = 40.0;

  /// Margen (s) al principio y al final de cada tramo, para que dos
  /// brisas nunca queden pegadas (la calma más corta es de 16 s).
  static const margin = 8.0;

  /// Lo que dura una brisa (s).
  static const minLength = 4.0, maxLength = 8.0;

  /// Fuerza en la cumbre de la brisa.
  static const minPeak = 0.6;

  /// Cuánta brisa hay en [time] (s): 0 calma, hasta 1 en la cumbre.
  static double at(double time, {int seed = 0}) {
    final k = (time / slot).floor();
    final (start, length) = window(k, seed: seed);
    final t = (time - start) / length;
    if (t <= 0 || t >= 1) return 0;
    final peak = minPeak + (1 - minPeak) * _rand(k, 3, seed);
    // Sube y baja como un seno al cuadrado: sin esquinas.
    final s = math.sin(math.pi * t);
    return peak * s * s;
  }

  /// Dónde empieza (s) y cuánto dura la brisa del tramo [k].
  static (double, double) window(int k, {int seed = 0}) {
    final length = minLength + (maxLength - minLength) * _rand(k, 1, seed);
    final start =
        k * slot + margin + (slot - 2 * margin - length) * _rand(k, 2, seed);
    return (start, length);
  }

  /// Un número en 0..1 fijo para el tramo [k] y la tirada [i].
  static double _rand(int k, int i, int seed) {
    var x = (k * 0x9E3779B1 + i * 0x85EBCA77 + seed * 0xC2B2AE3D) & 0xffffffff;
    x ^= x >> 16;
    x = (x * 0x7FEB352D) & 0xffffffff;
    x ^= x >> 15;
    x = (x * 0x846CA68B) & 0xffffffff;
    x ^= x >> 16;
    return x / 0x100000000;
  }
}
