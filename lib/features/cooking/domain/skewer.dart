// La brocheta sobre la fogata (`pesca_y_cocina.md` §6.3): Dart puro.

import 'dart:math' as math;

import 'cooking.dart';

/// Un pez o un trozo de carne en un palo sobre el fuego. Tiene
/// [sides] caras alrededor del palo; la que mira al fuego se cocina más
/// rápido y la de arriba casi nada. Se gira con la rueda o con E.
///
/// Cocción de una cara: 0 crudo, ~0,5 dorado, [perfectLo]..[perfectHi]
/// en su punto, desde [burntAt] quemado.
class Skewer {
  Skewer(this.food, this.dish);

  /// Lo ensartado (id del pez o `carne`).
  final String food;

  /// Lo que sale.
  final DishDef dish;

  static const sides = 8;

  /// Segundos en llegar al punto una cara de frente al fuego.
  static const secondsFacing = 8.0;

  /// Lo que se cocina la cara de arriba (fracción de la de abajo): el
  /// calor que sube alrededor.
  static const ambient = 0.18;

  static const goldenAt = 0.45, perfectLo = 0.85, perfectHi = 1.35;
  static const burntAt = 1.55;

  /// Las caras que todavía están crudas no dejan sacarlo como plato.
  static const rawBelow = 0.6;

  /// Cocción de cada cara.
  final List<double> cook = List.filled(sides, 0);

  /// Giro del palo (rad). Con 0 la cara 0 mira al fuego (abajo).
  double angle = 0;

  /// Giro que falta dar (se da de a poco: se ve girar).
  double _turnLeft = 0;

  /// Rapidez del giro (rad/s) al girar con la rueda o la tecla.
  static const turnSpeed = 7.0;

  /// Cuánto calienta el fuego (1 lleno; 0 apagado).
  double heat = 1;

  /// Gira [radians] (positivo: hacia adelante).
  void turn(double radians) => _turnLeft += radians;

  /// Un cuarto de vuelta (E).
  void quarterTurn() => turn(math.pi / 2);

  /// Hacia dónde mira la cara [i] respecto del fuego: 1 de frente, -1
  /// arriba.
  double facing(int i) => math.cos(angle + i * 2 * math.pi / sides);

  /// Lo que calienta la cara [i] (fracción de la de frente).
  double heatOf(int i) {
    final f = math.max(0.0, facing(i));
    return ambient + (1 - ambient) * math.pow(f, 1.5).toDouble();
  }

  void step(double dt) {
    if (_turnLeft != 0) {
      final most = turnSpeed * dt;
      final d = _turnLeft.clamp(-most, most);
      angle += d;
      _turnLeft -= d;
      if (_turnLeft.abs() < 1e-6) _turnLeft = 0;
    }
    if (heat <= 0) return;
    for (var i = 0; i < sides; i++) {
      cook[i] += heatOf(i) * heat * dt / secondsFacing;
    }
  }

  double get least => cook.reduce(math.min);
  double get most => cook.reduce(math.max);

  /// La cara más cocida mirando al fuego chisporrotea y gotea grasa: más
  /// cerca de quemarse, más.
  double get sizzle {
    var s = 0.0;
    for (var i = 0; i < sides; i++) {
      if (facing(i) < 0.5) continue;
      s = math.max(s, (cook[i] / perfectLo).clamp(0.0, 1.6));
    }
    return s * heat;
  }

  /// Cómo sale si se saca ahora.
  DishGrade get grade {
    if (most >= burntAt) return DishGrade.burnt;
    if (least < rawBelow) return DishGrade.raw;
    if (least >= perfectLo && most <= perfectHi) return DishGrade.fine;
    return DishGrade.normal;
  }

  /// En qué punto está una cara (para el color y el texto).
  static Doneness donenessOf(double c) => c >= burntAt
      ? Doneness.burnt
      : c >= perfectLo
          ? Doneness.perfect
          : c >= goldenAt
              ? Doneness.golden
              : Doneness.raw;

  /// El punto de toda la pieza: la cara más quemada manda, si no la más
  /// cruda.
  Doneness get doneness => most >= burntAt
      ? Doneness.burnt
      : least >= perfectLo
          ? Doneness.perfect
          : least >= goldenAt
              ? Doneness.golden
              : Doneness.raw;

  /// Color de una cara con cocción [c] ([fish]: carne blanca de pez;
  /// si no, carne roja). RGB 0..1.
  static (double, double, double) colorOf(double c,
      {required bool fish, int? rawColor}) {
    // Crudo: el pez claro, la carne rosada; un cultivo, su propio color
    // (`fauna_por_planeta.md` §4).
    final raw = rawColor != null
        ? (
            ((rawColor >> 16) & 0xff) / 255,
            ((rawColor >> 8) & 0xff) / 255,
            (rawColor & 0xff) / 255,
          )
        : fish
            ? (0.78, 0.72, 0.70)
            : (0.78, 0.36, 0.36);
    const golden = (0.86, 0.62, 0.30);
    const perfect = (0.62, 0.36, 0.14);
    const burnt = (0.10, 0.07, 0.05);
    (double, double, double) mix(
            (double, double, double) a, (double, double, double) b, double t) =>
        (
          a.$1 + (b.$1 - a.$1) * t,
          a.$2 + (b.$2 - a.$2) * t,
          a.$3 + (b.$3 - a.$3) * t,
        );
    if (c <= goldenAt) return mix(raw, golden, (c / goldenAt).clamp(0.0, 1.0));
    if (c <= perfectLo) {
      return mix(golden, perfect, (c - goldenAt) / (perfectLo - goldenAt));
    }
    if (c <= perfectHi) return perfect;
    return mix(perfect, burnt,
        ((c - perfectHi) / (burntAt - perfectHi)).clamp(0.0, 1.0));
  }
}

enum Doneness { raw, golden, perfect, burnt }

String donenessLabel(Doneness d) => switch (d) {
      Doneness.raw => 'crudo',
      Doneness.golden => 'dorándose',
      Doneness.perfect => 'en su punto',
      Doneness.burnt => 'quemado',
    };
