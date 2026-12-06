import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import '../../sky/domain/day_cycle.dart';

/// La noche y el dormir (`recursos.md` §9.1, §9.3). Dart puro.
abstract final class Night {
  /// Es de noche con el sol a menos de −3° del horizonte local.
  static const sunBelow = -3 * math.pi / 180;

  /// Hora a la que se despierta.
  static const wakeHour = 6.0;

  /// Altura del sol (rad) para quien tiene "arriba" en [up].
  static double sunElevation(DayCycle cycle, Vector3 up, double seconds) {
    final s = cycle.sunDirection(seconds);
    return math.asin(s.dot(up.normalized()).clamp(-1.0, 1.0));
  }

  static bool isNight(DayCycle cycle, Vector3 up, double seconds) =>
      sunElevation(cycle, up, seconds) < sunBelow;

  /// 0 de día, 1 de noche, con una transición de ±8° de sol (unos 20 s
  /// reales al atardecer y al amanecer).
  static double factor(DayCycle cycle, Vector3 up, double seconds) {
    final e = sunElevation(cycle, up, seconds);
    final k = ((sunBelow + 4 * math.pi / 180 - e) / (8 * math.pi / 180))
        .clamp(0.0, 1.0);
    return k * k * (3 - 2 * k);
  }

  /// El tiempo del mundo al despertar: las próximas 6:00 locales en [up]
  /// (siempre hacia adelante).
  static double wakeTime(DayCycle cycle, Vector3 up, double seconds) {
    final hour = cycle.localHour(up, seconds);
    var delta = (wakeHour - hour) % 24;
    if (delta < 0) delta += 24;
    return seconds + delta / 24 * cycle.dayLength;
  }
}

/// Quién está acostado en la sala (§9.3): la noche pasa cuando **todos**
/// lo están.
class SleepVote {
  final Set<String> inBed = {};

  void set(String player, bool lying) =>
      lying ? inBed.add(player) : inBed.remove(player);

  void forget(String player) => inBed.remove(player);

  /// Todos los de [room] (incluido uno mismo) están acostados.
  bool everyone(Iterable<String> room) {
    var any = false;
    for (final p in room) {
      any = true;
      if (!inBed.contains(p)) return false;
    }
    return any;
  }

  int count(Iterable<String> room) => room.where(inBed.contains).length;
}
