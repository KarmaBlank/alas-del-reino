import 'package:alas_del_reino/features/inventory/domain/inventory.dart';
import 'package:alas_del_reino/features/inventory/domain/item_catalog.dart';
import 'package:alas_del_reino/features/inventory/domain/recipes.dart';
import 'package:flutter_test/flutter_test.dart';

void main() {
  group('Inventario (recursos.md §4.2)', () {
    test('los materiales van a la mochila y se apilan de a 50', () {
      final inv = Inventory();
      expect(inv.add(Items.madera, 120), 0);
      expect(inv.count(Items.madera), 120);
      expect(inv.slots[Inventory.hotbarSize]!.count, 50);
      expect(inv.slots[Inventory.hotbarSize + 2]!.count, 20);
      for (var i = 0; i < Inventory.hotbarSize; i++) {
        expect(inv.slots[i], isNull);
      }
    });

    test('las herramientas van a la barra, de a una', () {
      final inv = Inventory();
      inv.add(Items.hacha, 2);
      expect(inv.slots[0], const ItemStack(Items.hacha, 1));
      expect(inv.slots[1], const ItemStack(Items.hacha, 1));
    });

    test('primero suma a pilas que ya existen, aunque estén en la barra', () {
      final inv = Inventory();
      inv.slots[3] = const ItemStack(Items.palo, 10);
      inv.add(Items.palo, 5);
      expect(inv.slots[3]!.count, 15);
    });

    test('con la mochila llena devuelve lo que no cupo', () {
      final inv = Inventory(size: 9);
      expect(inv.add(Items.piedra, 50 * 9 + 7), 7);
      expect(inv.roomFor(Items.piedra), 0);
    });

    test('quitar, mover, partir, juntar y ordenar', () {
      final inv = Inventory();
      inv.add(Items.fibra, 30);
      expect(inv.remove(Items.fibra, 40), isFalse);
      expect(inv.remove(Items.fibra, 10), isTrue);
      expect(inv.count(Items.fibra), 20);
      final from = Inventory.hotbarSize;
      final half = inv.split(from)!;
      expect(inv.slots[from]!.count + inv.slots[half]!.count, 20);
      inv.move(half, from);
      expect(inv.slots[from]!.count, 20);
      expect(inv.slots[half], isNull);
      inv.quickMove(from);
      expect(inv.slots[0]!.id, Items.fibra);
      inv
        ..add(Items.palo, 3)
        ..add(Items.baya, 2)
        ..sort();
      final ids = [
        for (var i = Inventory.hotbarSize; i < inv.size; i++)
          if (inv.slots[i] != null) inv.slots[i]!.id,
      ];
      expect(ids, [Items.palo, Items.baya]);
    });

    test('guarda y carga, y conserva ids desconocidos', () {
      final inv = Inventory()
        ..add(Items.madera, 12)
        ..slots[20] = const ItemStack('cristal_raro', 3);
      final back = Inventory()..loadJson(inv.toJson());
      expect(back.count(Items.madera), 12);
      expect(back.slots[20], const ItemStack('cristal_raro', 3));
      expect(Items.of('cristal_raro').stack, 50);
    });
  });

  group('Recetas (§7)', () {
    test('se aprenden al recoger un ingrediente', () {
      final c = Crafting();
      expect(c.learnFrom(Items.pedernal).map((r) => r.id), [Items.hacha]);
      expect(c.learnFrom(Items.pedernal), isEmpty);
      expect(c.learnFrom(Items.fibra).map((r) => r.id),
          containsAll([Items.cuerda, Items.antorcha]));
    });

    test('fabricar quita ingredientes y suma el resultado', () {
      final inv = Inventory()
        ..add(Items.palo, 3)
        ..add(Items.pedernal, 2)
        ..add(Items.fibra, 2);
      final axe = Recipes.byId(Items.hacha)!;
      expect(Crafting.craft(axe, inv, nearCampfire: false), 0);
      expect(inv.count(Items.hacha), 1);
      expect(inv.count(Items.palo), 0);
      expect(Crafting.craft(axe, inv, nearCampfire: false), isNull);
    });

    test('el arranque alcanza: hacha, fogata, antorcha y lecho', () {
      final inv = Inventory()
        ..add(Items.palo, 4)
        ..add(Items.pedernal, 2)
        ..add(Items.fibra, 10)
        ..add(Items.piedra, 5)
        ..add(Items.madera, 7)
        ..add(Items.hoja, 10);
      for (final id in [
        Items.hacha, Items.antorcha, Items.fogata, Items.cuerda, Items.cuerda,
        Items.lecho,
      ]) {
        expect(Crafting.craft(Recipes.byId(id)!, inv, nearCampfire: false),
            0, reason: id);
      }
    });
      test('bringToBar: a una casilla vacía de la barra o cambiando de lugar '
        '(tutorial_combate.md §5)', () {
      final inv = Inventory();
      inv.add(Items.madera, 5);
      expect(inv.bringToBar(Items.madera, swapWith: () => 3), 0);
      expect(inv.slots[0]!.id, Items.madera);
      expect(inv.slots[Inventory.hotbarSize], isNull);
      // Ya en la barra: la misma casilla.
      expect(inv.bringToBar(Items.madera, swapWith: () => 3), 0);
      // Sin el objeto: null.
      expect(inv.bringToBar(Items.piedra, swapWith: () => 3), isNull);

      final full = Inventory();
      expect(full.add(Items.hacha, Inventory.hotbarSize), 0);
      full.add(Items.madera, 5);
      expect(full.bringToBar(Items.madera, swapWith: () => 3), 3);
      expect(full.slots[3]!.id, Items.madera);
      expect(full.slots[Inventory.hotbarSize]!.id, Items.hacha);
      expect(full.count(Items.hacha), Inventory.hotbarSize);
    });
  });
}
