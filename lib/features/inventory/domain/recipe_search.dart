import '../../storage/domain/storage_category.dart';
import 'item_catalog.dart';
import 'recipes.dart';

/// El buscador de recetas (`inventario.md` §2.1): sin distinguir
/// mayúsculas ni tildes, por el nombre de lo que se fabrica y por sus
/// ingredientes («palo» muestra todo lo que usa palos). Todas las palabras
/// tienen que aparecer. Dart puro.
abstract final class RecipeSearch {
  /// El texto donde se busca: nombre, ingredientes y sus ids.
  static String haystack(Recipe r) => StorageQuery.fold(
    [
      Items.of(r.result).name,
      r.result,
      for (final id in r.ingredients.keys) ...[Items.of(id).name, id],
    ].join(' '),
  );

  static List<String> _words(String query) =>
      StorageQuery.fold(query)
          .split(RegExp(r'\s+'))
          .where((w) => w.isNotEmpty)
          .toList();

  /// Si [r] pasa la búsqueda [query] (vacía: todas).
  static bool matches(Recipe r, String query) {
    final words = _words(query);
    if (words.isEmpty) return true;
    final text = haystack(r);
    return words.every(text.contains);
  }

  /// Las de [recipes] que pasan [query], en su orden.
  static List<Recipe> filter(List<Recipe> recipes, String query) {
    if (_words(query).isEmpty) return recipes;
    return [
      for (final r in recipes)
        if (matches(r, query)) r,
    ];
  }
}
