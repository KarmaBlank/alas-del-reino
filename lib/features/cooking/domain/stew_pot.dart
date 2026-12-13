// La olla sobre la fogata (`pesca_y_cocina.md` §6.4): Dart puro.

import 'dart:math' as math;

import 'cooking.dart';

/// Una olla colgada sobre el fuego. Se echan los ingredientes a mano, de a
/// uno; se cocina sola y hay que revolver: si pasa mucho sin revolver, se
/// pega al fondo. El color va del agua clara al del plato, y el vapor sube
/// con la cocción.
///
/// Cocción: 0 recién echado; listo desde [readyAt], en su punto entre
/// [readyAt] y [perfectHi]; desde [overAt] se pasa (sale quemado).
class StewPot {
  StewPot({this.isFish = _noFish});

  static bool _noFish(String id) => false;

  /// Si un id es un pez (para `#pez`).
  final bool Function(String id) isFish;

  /// Lo echado, en orden.
  final List<String> added = [];

  double cook = 0;

  /// Lo pegado al fondo (0..1).
  double stuck = 0;

  /// Segundos desde la última revuelta.
  double sinceStir = 0;

  /// Giro de la cuchara (rad): para verla dar vueltas.
  double spoon = 0;

  /// Cuánto calienta el fuego (1 lleno).
  double heat = 1;

  static const maxItems = 8;

  /// Segundos en estar listo desde el primer ingrediente, a fuego lleno.
  static const secondsToReady = 18.0;

  static const readyAt = 1.0, perfectHi = 1.4, overAt = 1.9;

  /// Sin revolver, después de esto empieza a pegarse.
  static const stickAfter = 7.0;

  /// Lo que se pega por segundo sin revolver.
  static const stickRate = 0.08;

  /// Pegado desde esto, sale quemado; hasta [fineStuck], puede salir fino.
  static const burntStuck = 0.5, fineStuck = 0.12;

  /// Un ingrediente frío baja la cocción esta fracción.
  static const coolPerItem = 0.15;

  bool get isEmpty => added.isEmpty;
  bool get full => added.length >= maxItems;

  /// Echa [item]. false si ya está llena.
  bool add(String item) {
    if (full) return false;
    added.add(item);
    cook = math.max(0, cook - coolPerItem);
    return true;
  }

  /// Una revuelta (la cuchara da una vuelta).
  void stir([double radians = math.pi / 2]) {
    spoon += radians;
    sinceStir = 0;
  }

  void step(double dt) {
    if (isEmpty || heat <= 0) return;
    cook += heat * dt / secondsToReady;
    sinceStir += dt;
    if (sinceStir > stickAfter) {
      stuck = math.min(1, stuck + stickRate * heat * dt);
    }
  }

  /// Cuántos de [key] (id o `#pez`) hay echados.
  int countOf(String key) => key == Dishes.fishTag
      ? added.where(isFish).length
      : added.where((a) => a == key).length;

  /// El plato que se arma con lo echado: el de la olla cuyos
  /// ingredientes estén todos, el que use más. null si ninguno.
  DishDef? get recipe {
    DishDef? best;
    var bestN = 0;
    for (final d in Dishes.all) {
      if (d.method != CookMethod.pot) continue;
      final ok = d.ingredients.entries.every((e) => countOf(e.key) >= e.value);
      if (!ok) continue;
      final n = d.ingredients.values.fold(0, (a, b) => a + b);
      if (n > bestN) {
        best = d;
        bestN = n;
      }
    }
    return best;
  }

  /// Lo echado que no es de la receta (lo que sobra).
  int get extras {
    final d = recipe;
    if (d == null) return added.length;
    final n = d.ingredients.values.fold(0, (a, b) => a + b);
    return added.length - n;
  }

  /// Cómo sale si se sirve ahora.
  DishGrade get grade {
    if (recipe == null || cook < readyAt) return DishGrade.raw;
    if (stuck >= burntStuck || cook >= overAt) return DishGrade.burnt;
    if (cook <= perfectHi && stuck <= fineStuck && extras == 0) {
      return DishGrade.fine;
    }
    return DishGrade.normal;
  }

  /// Lo que falta para la receta más cercana (para el aviso), o vacío.
  Map<String, int> get missing {
    Map<String, int>? best;
    for (final d in Dishes.all) {
      if (d.method != CookMethod.pot) continue;
      final need = <String, int>{};
      for (final e in d.ingredients.entries) {
        final left = e.value - countOf(e.key);
        if (left > 0) need[e.key] = left;
      }
      final have = d.ingredients.keys.any((k) => countOf(k) > 0);
      if (!have) continue;
      if (best == null || _sum(need) < _sum(best)) best = need;
    }
    return best ?? const {};
  }

  static int _sum(Map<String, int> m) => m.values.fold(0, (a, b) => a + b);

  /// Vapor (0..1): sube con la cocción.
  double get steam => isEmpty ? 0 : (cook / readyAt).clamp(0.15, 1.0) * heat;

  /// Color del caldo (RGB 0..1): del agua al del plato, y más oscuro si se
  /// pega o se pasa.
  (double, double, double) get color {
    const water = (0.55, 0.62, 0.66);
    final d = recipe;
    final c = d?.color ?? 0xFF9A8A6A;
    final target = (
      ((c >> 16) & 0xFF) / 255,
      ((c >> 8) & 0xFF) / 255,
      (c & 0xFF) / 255,
    );
    final t = isEmpty ? 0.0 : (cook / readyAt).clamp(0.0, 1.0);
    var r = water.$1 + (target.$1 - water.$1) * t;
    var g = water.$2 + (target.$2 - water.$2) * t;
    var b = water.$3 + (target.$3 - water.$3) * t;
    final dark = math.max(stuck / burntStuck,
            ((cook - perfectHi) / (overAt - perfectHi)).clamp(0.0, 1.0))
        .clamp(0.0, 1.0) *
        0.6;
    r *= 1 - dark;
    g *= 1 - dark;
    b *= 1 - dark;
    return (r, g, b);
  }

  /// Vacía la olla (al servir).
  void clear() {
    added.clear();
    cook = 0;
    stuck = 0;
    sinceStir = 0;
  }
}
