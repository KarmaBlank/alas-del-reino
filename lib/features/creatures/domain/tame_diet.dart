// Domar con su comida (`criaturas.md` §17.12): qué tipo de comida es cada
// objeto, qué cultivo o pez raro pide cada especie rara y la pista del
// Códice. Dominio puro.

import '../../building/domain/plants.dart';
import '../../farm/domain/farm_items.dart';
import '../../fishing/domain/fish_catalog.dart';
import '../../inventory/domain/item_catalog.dart';
import '../../cooking/domain/cooking.dart';
import 'creature_family.dart';
import 'mount_class.dart';

/// Lo que pide una especie rara: un objeto concreto y su pista.
class Craving {
  const Craving(this.item, this.hint);

  /// El id del objeto (cultivo o pez).
  final String item;

  /// Qué le gusta, en palabras del mundo («los peces dorados de los
  /// ríos»).
  final String hint;
}

/// Cómo le cae una comida a una especie.
enum Taste {
  /// La que pide (la rara) o la de su tipo favorito (la común): +20.
  loved,

  /// A medias, +10: la favorita cruda de una grande o un plato cualquiera
  /// de una gigante (`progreso_doma.md` §4).
  half,

  /// Le queda chica: la gigante quiere un plato. No suma ni gasta.
  small,

  /// Otra comida (solo las comunes): +5.
  liked,

  /// La huele y no la quiere (la rara con otra comida): no suma ni gasta.
  refused,
}

abstract final class TameDiet {
  static String _fish(String id) =>
      FishCatalog.all.firstWhere((f) => f.id == id).itemId;

  /// Qué tipo de comida es [item] (null: no se come). Las semillas de
  /// sembrar no cuentan: en la mano siembran.
  static Food? foodOf(String? item) {
    if (item == null) return null;
    if (FishCatalog.isFish(item)) return Food.fish;
    return _foods[item];
  }

  static const Map<String, Food> _foods = {
    Items.baya: Food.berries,
    'arandano_sombra': Food.berries,
    'frutilla_rocio': Food.berries,
    'calabaza_sendero': Food.fruit,
    'nabo_claro': Food.fruit,
    'papa_piedra': Food.fruit,
    'cebolla_cobre': Food.fruit,
    'trigo_dorado': Food.seeds,
    FarmItems.trufa: Food.mushrooms,
    'seta_reloj': Food.mushrooms,
    'helecho_dulce': Food.kelp,
    'flor_cristal': Food.honey,
    'flor_runica': Food.honey,
    'rosa_reloj': Food.honey,
  };

  /// Las especies raras y lo que piden (§17.12), por número.
  static final Map<int, Craving> cravings = {
    2: const Craving('frutilla_rocio', 'las frutas rojas que piden rocío'),
    4: Craving(_fish('atun'), 'los peces grandes de mar abierto'),
    15: const Craving('trigo_dorado', 'el grano dorado de la huerta'),
    25: Craving(_fish('lenguado'), 'los peces chatos de las bahías'),
    38: const Craving(
      'arandano_sombra',
      'las bayas azules que crecen a la sombra',
    ),
    42: Craving(
      _fish('farol'),
      'los peces de agua fría y honda, los que brillan',
    ),
    68: const Craving('trigo_dorado', 'el grano dorado de la huerta'),
    70: Craving(_fish('atun'), 'los peces grandes de mar abierto'),
    112: const Craving(
      'calabaza_sendero',
      'las calabazas grandes de la huerta',
    ),
    116: Craving(_fish('pez_luna'), 'los peces que pican de noche en los ríos'),
    124: Craving(_fish('carpa_dorada'), 'los peces dorados de los ríos'),
    130: const Craving('flor_cristal', 'las flores que brillan como hielo'),
    134: Craving(_fish('atun'), 'los peces grandes de mar abierto'),
  };

  static Craving? cravingOf(SpeciesDef s) => cravings[s.number];

  static bool isRare(SpeciesDef s) => cravings.containsKey(s.number);

  /// Cómo le cae [item] a [s].
  /// [grown]: adulta (la cría come como una chica).
  static Taste taste(SpeciesDef s, String item, {bool grown = true}) {
    final c = cravings[s.number];
    if (c != null) return item == c.item ? Taste.loved : Taste.refused;
    final size = grown ? MountClass.of(s) : null;
    final dish = Dishes.ofItem(item)?.$2;
    if (dish != null) {
      if (dish == DishGrade.burnt || dish == DishGrade.raw) {
        return size == MountClass.giant ? Taste.small : Taste.liked;
      }
      return size == MountClass.giant && dish != DishGrade.fine
          ? Taste.half
          : Taste.loved;
    }
    final f = foodOf(item);
    if (f == null) return Taste.refused;
    if (size == MountClass.giant) return Taste.small;
    if (f != s.favorite) return Taste.liked;
    return size == MountClass.large ? Taste.half : Taste.loved;
  }

  /// Si [item] es de lo que más le gusta, aunque le sume poco.
  static bool isFavorite(SpeciesDef s, String item) {
    final c = cravings[s.number];
    return c != null ? item == c.item : foodOf(item) == s.favorite;
  }

  /// Lo que hay que llevarle para que se deje montar (null: su comida).
  static String? mealFor(SpeciesDef s) => isRare(s)
      ? null
      : switch (MountClass.of(s)) {
          MountClass.large => 'un plato cocinado',
          MountClass.giant => 'un plato en su punto',
          _ => null,
        };

  /// La pista de la ficha antes de conocerla: «Le gustan …».
  static String hint(SpeciesDef s) {
    final c = cravings[s.number];
    if (c != null) return 'Le gustan ${c.hint}';
    return 'Le gustan ${_category(s.favorite)}';
  }

  /// Lo exacto, al conocerla: el objeto (rara) o el tipo (común).
  static String favoriteLabel(SpeciesDef s) {
    final c = cravings[s.number];
    if (c != null) return nameOf(c.item);
    return _category(s.favorite);
  }

  /// El nombre del objeto [item] (pez o cultivo).
  static String nameOf(String item) {
    final f = FishCatalog.byItem(item);
    if (f != null) return f.name;
    final p = Plants.of(item);
    if (p != null) return p.name;
    return item;
  }

  static String _category(Food f) => switch (f) {
    Food.berries => 'las bayas',
    Food.fruit => 'las frutas y verduras de la huerta',
    Food.fish => 'los peces',
    Food.seeds => 'los granos',
    Food.kelp => 'las hojas tiernas',
    Food.mushrooms => 'los hongos',
    Food.honey => 'las flores con néctar',
  };
}
