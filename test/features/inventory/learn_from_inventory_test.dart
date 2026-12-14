import 'package:alas_del_reino/features/camp/domain/test_kit.dart';
import 'package:alas_del_reino/features/combat/domain/combat_items.dart';
import 'package:alas_del_reino/features/inventory/domain/inventory.dart';
import 'package:alas_del_reino/features/inventory/domain/recipes.dart';
import 'package:flutter_test/flutter_test.dart';

/// Dueño, 2026-12-13: «la receta de la flecha nunca apareció». Solo se
/// aprendía al recoger con `receive` o al fabricar; el kit de prueba y
/// las partidas con el arco ya en la mochila no la enseñaban.
void main() {
  bool knowsArrow(Crafting c) =>
      c.knownRecipes.any((r) => r.result == CombatItems.flecha);

  test('el kit de prueba enseña la receta de la flecha', () {
    final inv = Inventory();
    for (final (id, n) in TestKit.all) {
      inv.add(id, n);
    }
    expect(inv.count(CombatItems.arco), greaterThan(0));
    final c = Crafting();
    expect(knowsArrow(c), isFalse);
    final fresh = c.learnFromInventory(inv);
    expect(knowsArrow(c), isTrue);
    expect(fresh.any((r) => r.result == CombatItems.flecha), isTrue);
  });

  test('una partida con arco y sin la receta la aprende al cargar', () {
    final saved = Inventory()..add(CombatItems.arco, 1);
    final inv = Inventory()..loadJson(saved.toJson());
    final c = Crafting();
    c.learnFromInventory(inv);
    expect(knowsArrow(c), isTrue);
    // Una sola vez: cargar de nuevo no la vuelve a anunciar.
    expect(c.learnFromInventory(inv), isEmpty);
  });

  test('lo que entra a la mochila por cualquier lado enseña', () {
    final c = Crafting();
    final inv = Inventory()
      ..onGained = (id, n) {
        c.learnFrom(id);
      };
    inv.add(CombatItems.arco, 1);
    expect(knowsArrow(c), isTrue);
  });
}
