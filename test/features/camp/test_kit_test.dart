import 'package:alas_del_reino/features/creatures/domain/creature_family.dart';
import 'package:alas_del_reino/features/camp/domain/test_kit.dart';
import 'package:alas_del_reino/features/inventory/domain/inventory.dart';
import 'package:alas_del_reino/features/inventory/domain/item_catalog.dart';
import 'package:flutter_test/flutter_test.dart';

void main() {
  test('--prueba: la barra son 8 herramientas y todo es un objeto real', () {
    expect(TestKit.hotbar.length, Inventory.hotbarSize);
    for (final (id, n) in TestKit.all) {
      expect(Items.isKnown(id), isTrue, reason: id);
      expect(n, greaterThan(0), reason: id);
    }
  });

  test('--prueba: todo entra en la mochila y la barra queda en orden', () {
    final inv = Inventory(size: TestKit.bagSize);
    for (final (id, n) in TestKit.all) {
      expect(inv.add(id, n), 0, reason: id);
    }
    for (var i = 0; i < TestKit.hotbar.length; i++) {
      expect(inv.slots[i]?.id, TestKit.hotbar[i].$1);
    }
    expect(inv.slots.where((s) => s == null).length, greaterThanOrEqualTo(4),
        reason: 'queda lugar para juntar');
    expect(TestKit.bagSize % 8, 0, reason: 'filas completas');
  });

  test('--prueba: hay una criatura hecha para domar', () {
    expect(TestKit.companionSpecies().implemented, isTrue);
  });

  test('--prueba: la criatura de V se monta en tierra (guia.md §6)', () {
    expect(TestKit.companionSpecies().mount, MountKind.land);
  });
}
