import 'dart:math' as math;

import '../../building/domain/pieces.dart';
import '../../inventory/domain/item_catalog.dart';
import '../../inventory/domain/recipes.dart';

/// El objeto con el que se tiende una cinta (`cintas.md` §3).
abstract final class BeltItems {
  static const cinta = 'cinta_urdimbre';

  static const List<ItemDef> all = [
    ItemDef(cinta, 'Cinta de urdimbre', ItemKind.material),
  ];

  static const List<Recipe> recipes = [
    Recipe(
      result: cinta,
      count: 6,
      ingredients: {'fibra': 4, 'madera': 2},
      learnedBy: {'fibra'},
      group: RecipeGroup.materials,
      station: Station.loom,
      seconds: 8,
    ),
  ];
}

/// Qué es una pieza para una cinta.
enum BeltEnd { chest, drill, roller }

/// Los números de las cintas (`cintas.md` §6).
abstract final class BeltRules {
  static const speed = 1.0, spacing = 1.0;

  /// Paso fijo de la cuenta (s).
  static const step = 0.05;

  /// Lo que mide un tramo y hasta dónde te sigue la punta (u).
  static const maxSpan = 12.0, minSpan = 0.6, dropSpan = 16.0;
  static const perItem = 2.0, tieReach = 2.4;
  static final maxRise = math.sin(40 * math.pi / 180);
  static const maxBelts = 120;

  /// Cada cuánto vuelve a mirar una cinta que no encontró qué subir (s).
  static const retry = 0.5;

  /// A qué alto va la banda sobre el pie de las piezas (u).
  static const height = 0.36;

  static BeltEnd? endOf(String type) => switch (type) {
        Pieces.cofre => BeltEnd.chest,
        Pieces.taladro => BeltEnd.drill,
        Pieces.rodillo => BeltEnd.roller,
        _ => null,
      };

  static int maxTies(BeltEnd e) => e == BeltEnd.drill ? 1 : 4;

  static int costOf(double length) =>
      math.max(1, (length / perItem - 1e-9).ceil());
}
