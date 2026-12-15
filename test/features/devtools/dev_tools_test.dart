import 'package:alas_del_reino/features/combat/domain/combat_items.dart';
import 'package:alas_del_reino/features/creatures/domain/gear.dart';
import 'package:alas_del_reino/features/devtools/domain/dev_tools.dart';
import 'package:alas_del_reino/features/flight/domain/flight_physics.dart';
import 'package:alas_del_reino/features/inventory/domain/item_catalog.dart';
import 'package:alas_del_reino/features/inventory/domain/recipes.dart';
import 'package:alas_del_reino/features/player/domain/health.dart';
import 'package:flutter_test/flutter_test.dart';

/// `herramientas_dev.md` (dueño, 2026-12-15).
void main() {
  tearDown(DevTools.reset);

  test('apagado por defecto y nada prendido', () {
    expect(DevTools.enabled, isFalse);
    expect(DevTools.anyCheat, isFalse);
    expect(DevTools.available(guest: false), isFalse);
  });

  test('como invitado no está disponible', () {
    DevTools.enabled = true;
    expect(DevTools.available(guest: true), isFalse);
    expect(DevTools.available(guest: false), isTrue);
    DevTools.enabled = false;
  });

  test('cada objeto del juego cae en una categoría y el buscador lo halla',
      () {
    final all = DevTools.items('', DevCategory.all);
    expect(all.length, Items.all.length);
    var sum = 0;
    for (final c in DevCategory.values.skip(1)) {
      sum += DevTools.items('', c).length;
    }
    expect(sum, Items.all.length, reason: 'cada uno en una sola categoría');
    expect(DevTools.categoryOf(Items.of(CombatItems.arco)), DevCategory.weapons);
    expect(DevTools.categoryOf(Items.of(GearItems.silla)), DevCategory.gear);
    expect(DevTools.items('MADERA', DevCategory.all).map((d) => d.id),
        contains(Items.madera));
    expect(DevTools.fold('Árbol Ñandú'), 'arbol nandu');
  });

  test('clic da 1; Mayús, el montón entero', () {
    final d = Items.of(Items.madera);
    expect(DevTools.amountFor(d, shift: false), 1);
    expect(DevTools.amountFor(d, shift: true), d.stack);
  });

  test('sin daño, volar libre y recetas: en memoria y se apagan', () {
    final h = Health();
    final full = h.value;
    DevTools.noDamage = true;
    expect(h.hurt(999), isFalse);
    expect(h.value, full);
    DevTools.freeFly = true;
    expect(FlightPhysics.devFly, isTrue);
    DevTools.allRecipes = true;
    final c = Crafting();
    expect(c.knownRecipes.length, Recipes.all.length);
    DevTools.reset();
    expect(DevTools.anyCheat, isFalse);
    expect(h.hurt(1), isFalse);
    expect(h.value, full - 1);
    expect(c.knownRecipes.length, lessThan(Recipes.all.length));
  });
}
