import 'package:alas_del_reino/features/building/domain/plants.dart';
import 'package:alas_del_reino/features/cooking/domain/cooking.dart';
import 'package:alas_del_reino/features/cooking/domain/stew_pot.dart';
import 'package:alas_del_reino/features/inventory/domain/item_catalog.dart';
import 'package:alas_del_reino/features/inventory/domain/recipes.dart';
import 'package:alas_del_reino/features/player/domain/hunger.dart';
import 'package:flutter_test/flutter_test.dart';

/// Cultivos que cocinan (`fauna_por_planeta.md` §4, fase F1).
void main() {
  const nuevos = [
    'pan',
    'papa_asada',
    'calabaza_asada',
    'guiso_verduras',
    'estofado',
    'sopa_calabaza',
    'pastel_frutilla',
  ];

  test('los ocho están y solo usan lo que ya existe', () {
    for (final id in nuevos) {
      final d = Dishes.byId(id);
      expect(d, isNotNull, reason: id);
      expect(Dishes.hasCrop(d!), isTrue, reason: id);
      for (final k in d.ingredients.keys) {
        expect(Items.isKnown(k), isTrue, reason: '$id: $k');
      }
      for (final g in DishGrade.values.skip(1)) {
        expect(Items.isKnown(d.idFor(g)), isTrue);
      }
    }
    // La harina: trigo en la mesa.
    final flour = Recipes.byId(Dishes.harina)!;
    expect(flour.ingredients, {'trigo_dorado': 2});
    expect(flour.station, Station.workbench);
    expect(Items.of(Dishes.harina).name, 'Harina');
  });

  test('al palo: pan, papa y calabaza; la carne y el pez como antes', () {
    expect(Dishes.forSkewer('harina', isFish: false)!.id, 'pan');
    expect(Dishes.forSkewer('papa_piedra', isFish: false)!.id, 'papa_asada');
    expect(
      Dishes.forSkewer('calabaza_sendero', isFish: false)!.id,
      'calabaza_asada',
    );
    expect(Dishes.forSkewer('carne', isFish: false)!.id, 'brocheta');
    expect(Dishes.forSkewer('trucha', isFish: true)!.id, 'pescado_asado');
    expect(Dishes.forSkewer('baya', isFish: false), isNull);
    for (final f in ['harina', 'papa_piedra', 'calabaza_sendero']) {
      expect(Dishes.rawColorOf(f), isNotNull);
    }
  });

  test('en la olla cada receta sale con lo suyo', () {
    DishDef? cook(List<String> items) {
      final p = StewPot();
      p.added.addAll(items);
      return p.recipe;
    }

    expect(
      cook(['papa_piedra', 'nabo_claro', 'cebolla_cobre'])!.id,
      'guiso_verduras',
    );
    expect(cook(['carne', 'papa_piedra', 'nabo_claro'])!.id, 'estofado');
    expect(cook(['calabaza_sendero', 'calabaza_sendero'])!.id, 'sopa_calabaza');
    expect(
      cook(['harina', 'huevo', 'leche', 'frutilla_rocio', 'frutilla_rocio'])!
          .id,
      'pastel_frutilla',
    );
    // Las de antes siguen igual.
    expect(
      cook(['carne', 'carne', 'baya', 'baya', 'baya'])!.id,
      'guiso_cazador',
    );
    // Todo lo de las recetas de olla se puede echar.
    for (final k in ['nabo_claro', 'cebolla_cobre', 'leche', 'harina']) {
      expect(Dishes.potIngredient(k), isTrue, reason: k);
    }
    expect(Dishes.potIngredient('piedra'), isFalse);
  });

  test('con cultivo llena más la saciedad', () {
    final pan = Dishes.byId('pan')!, brocheta = Dishes.byId('brocheta')!;
    expect(Dishes.hasCrop(brocheta), isFalse);
    expect(
      Dishes.fill(pan, DishGrade.normal),
      greaterThan(Dishes.fill(brocheta, DishGrade.normal)),
    );
    final a = PlayerHunger()..value = 0;
    final b = PlayerHunger()..value = 0;
    a.eatDish(Dishes.fill(pan, DishGrade.normal));
    b.eatDish(Dishes.fill(brocheta, DishGrade.normal));
    expect(a.value, greaterThan(b.value));
    // Los cultivos de la huerta, todos con su plato salvo los raros.
    for (final id in ['trigo_dorado', 'nabo_claro', 'papa_piedra']) {
      expect(Plants.of(id), isNotNull);
    }
  });
}
