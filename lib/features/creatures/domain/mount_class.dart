import '../../inventory/domain/item_catalog.dart';
import '../../inventory/domain/recipes.dart';
import 'creature_family.dart';
import 'mount_tuning.dart';
import 'planet_codex.dart';

/// Las cuatro clases de montura de un mundo (`progreso_doma.md` §2), por
/// su puesto en tamaño: todos los mundos tienen la misma escalera.
enum MountClass {
  small('Chica', 0, 1),
  medium('Mediana', 150, 0.3),
  large('Grande', 700, 0.15),
  giant('Gigante', 1500, 0.05);

  const MountClass(this.label, this.nearRadius, this.nearWeight);
  final String label;

  /// A menos de esto del inicio (u) es rara: pesa × [nearWeight] (§5).
  final double nearRadius, nearWeight;

  /// Las que se montan del Códice activo, por número.
  static Map<int, MountClass> _of = const {};
  static int _generation = -1;

  /// Hasta qué parte de la lista ordenada llega cada clase: con 32, 9
  /// chicas, 11 medianas, 8 grandes y 4 gigantes.
  static const _until = [0.28, 0.625, 0.875];

  /// La clase de [s], o null si no se monta (o es un ave: §7).
  static MountClass? of(SpeciesDef s) {
    if (!s.rideable || s.mount == MountKind.air) return null;
    if (_generation != PlanetCodex.generation) {
      _of = rank(PlanetCodex.active.species);
      _generation = PlanetCodex.generation;
    }
    // Las legendarias no están en la lista: gigantes (§1).
    return _of[s.number] ?? MountClass.giant;
  }

  static double _size(SpeciesDef s) => s.minSize + s.maxSize;

  /// Reparte las clases entre las que se montan de [species]. Las aves
  /// del jugador no cuentan: tienen su propia prueba.
  static Map<int, MountClass> rank(List<SpeciesDef> species) {
    final m = [
      for (final s in species)
        if (s.rideable && s.implemented && s.mount != MountKind.air) s,
    ]..sort((a, b) {
      final c = _size(a).compareTo(_size(b));
      return c != 0 ? c : a.number.compareTo(b.number);
    });
    final cut = [for (final u in _until) (m.length * u).round()];
    return {
      for (var i = 0; i < m.length; i++)
        m[i].number: i < cut[0]
            ? small
            : i < cut[1]
            ? medium
            : i < cut[2]
            ? large
            : giant,
    };
  }

  /// Cuánto pesa en el reparto a [distance] u del inicio (§5).
  static double weightAt(SpeciesDef s, double distance) {
    final c = of(s);
    return c == null || distance >= c.nearRadius ? 1 : c.nearWeight;
  }
}

/// El nivel de una salvaje (`progreso_doma.md` §5): sube con lo lejos que
/// está del inicio y con su clase.
abstract final class WildLevel {
  static const max = 20;

  static int of(int seed, SpeciesDef? s, double distance) {
    final far = (distance / 400).floor().clamp(0, 12);
    final c = s == null ? 0 : MountClass.of(s)?.index ?? 0;
    return (2 + seed.abs() % 3 + far + 2 * c).clamp(2, max);
  }
}

/// Las riendas (`progreso_doma.md` §3): van en la mochila, no se gastan y
/// al subirte se usa la mejor.
abstract final class Reins {
  static const fibra = 'riendas_fibra';
  static const cobre = 'riendas_cobre';
  static const hierro = 'riendas_hierro';

  /// De la peor a la mejor: la que está en el puesto i sirve hasta la
  /// clase i + 1.
  static const ids = [fibra, cobre, hierro];

  static const List<ItemDef> items = [
    ItemDef(fibra, 'Riendas de fibra', ItemKind.material, stack: 1),
    ItemDef(cobre, 'Riendas de cobre', ItemKind.material, stack: 1),
    ItemDef(hierro, 'Riendas de hierro', ItemKind.material, stack: 1),
  ];

  static const List<Recipe> recipes = [
    Recipe(
      result: fibra,
      ingredients: {'fibra': 6, 'cuerda': 2},
      learnedBy: {'cuerda'},
      group: RecipeGroup.mounts,
    ),
    Recipe(
      result: cobre,
      ingredients: {'lingote_cobre': 2, 'cuero': 2, 'cuerda': 2},
      learnedBy: {'lingote_cobre'},
      group: RecipeGroup.mounts,
      station: Station.anvil,
      seconds: 12,
    ),
    Recipe(
      result: hierro,
      ingredients: {'lingote_hierro': 3, 'cuero': 3, cobre: 1},
      learnedBy: {'lingote_hierro'},
      group: RecipeGroup.mounts,
      station: Station.anvil,
      seconds: 14,
    ),
  ];

  /// La mejor que llevas, 0–3 (0: ninguna). [count]: cuántas hay de un
  /// objeto en la mochila.
  static int best(int Function(String id) count) {
    for (var i = ids.length; i > 0; i--) {
      if (count(ids[i - 1]) > 0) return i;
    }
    return 0;
  }

  /// Las que pide [s]: su clase, y una más si vuela (tope hierro).
  static int needed(SpeciesDef s) {
    final c = MountClass.of(s);
    if (c == null) return 0;
    return (c.index + (MountTuning.flies(s) ? 1 : 0)).clamp(0, ids.length);
  }

  /// Las del ave del inicio (§1).
  static const forBird = 2;

  /// Cuántas clases te faltan.
  static int missing(int have, int need) => have >= need ? 0 : need - have;

  static String nameOf(int level) => switch (level) {
    0 => 'sin riendas',
    1 => 'riendas de fibra',
    2 => 'riendas de cobre',
    _ => 'riendas de hierro',
  };
}
