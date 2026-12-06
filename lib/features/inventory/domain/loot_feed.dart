import 'dart:math' as math;

/// Un aviso de botín (`recursos.md` §8.2): «+N Nombre» y el total.
class LootEntry {
  LootEntry(this.id, this.amount, this.total, this.born) : bumped = born;
  final String id;
  int amount, total;

  /// Cuándo nació y cuándo se le sumó algo por última vez.
  final double born;
  double bumped;

  /// Cuándo empezó a irse (-1: todavía no) y cuánto tarda.
  double leaving = -1, outTime = LootFeed.fadeOut;
}

/// La pila de avisos de botín, abajo a la izquierda (§8.2). Dart puro:
/// el reloj lo da quien la usa.
class LootFeed {
  static const maxShown = 5;
  static const fadeIn = 0.25, hold = 3.0, fadeOut = 0.4, evict = 0.2;
  static const pulseTime = 0.3;

  /// De la más vieja (arriba) a la más nueva (abajo).
  final List<LootEntry> entries = [];

  /// Entró [n] de [id]; ahora llevas [total].
  void add(String id, int n, int total, double now) {
    if (n <= 0) return;
    for (final e in entries) {
      if (e.id == id && e.leaving < 0) {
        e
          ..amount += n
          ..total = total
          ..bumped = now;
        return;
      }
    }
    var active = entries.where((e) => e.leaving < 0).length;
    for (final e in entries) {
      if (active < maxShown) break;
      if (e.leaving >= 0) continue;
      e
        ..leaving = now
        ..outTime = evict;
      active--;
    }
    entries.add(LootEntry(id, n, total, now));
  }

  /// Avanza al tiempo [now]: los que cumplieron sus 3 s empiezan a irse
  /// y los que ya se fueron salen. true si queda algo que dibujar.
  bool step(double now) {
    for (final e in entries) {
      if (e.leaving < 0 && now - e.bumped > fadeIn + hold) e.leaving = now;
    }
    entries.removeWhere((e) => e.leaving >= 0 && now - e.leaving >= e.outTime);
    return entries.isNotEmpty;
  }

  /// Opacidad de [e] (0–1), con entrada y salida suaves.
  static double alpha(LootEntry e, double now) {
    final a = ((now - e.born) / fadeIn).clamp(0.0, 1.0);
    final b = e.leaving < 0
        ? 1.0
        : 1 - ((now - e.leaving) / e.outTime).clamp(0.0, 1.0);
    final t = a * b;
    return t * t * (3 - 2 * t);
  }

  /// Pulso al sumarse (0–1, se apaga en [pulseTime]).
  static double pulse(LootEntry e, double now) {
    if (e.bumped == e.born) return 0;
    return math.max(0, 1 - (now - e.bumped) / pulseTime);
  }
}
