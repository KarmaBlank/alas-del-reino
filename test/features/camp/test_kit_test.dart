import 'package:alas_del_reino/features/building/domain/blueprints.dart';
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

  test('--prueba: alcanza para cualquier plano entero, con cimiento '
      '(guia.md §6)', () {
    final kit = <String, int>{};
    for (final (id, n) in TestKit.all) {
      kit[id] = (kit[id] ?? 0) + n;
    }
    // Llano y en pendiente (hasta donde el plano todavía va).
    for (final slope in [0.0, 0.05, 0.1, 0.15, 0.2, 0.3, 0.45]) {
      for (final bp in Blueprints.all) {
        for (var q = 0; q < 4; q++) {
          for (final (sx, sz) in [
            (slope, 0.0),
            (0.0, slope),
            (-slope, slope),
            (slope, slope),
          ]) {
            final seat =
                PlanSeat.seat(bp, q, 0, 0, (x, z) => sx * x + sz * z);
            if (seat.why != null) continue;
            for (final e in Blueprint.costOf(seat.pieces).entries) {
              expect(kit[e.key] ?? 0, greaterThanOrEqualTo(e.value),
                  reason: '${bp.id} giro $q pendiente ($sx, $sz): ${e.key}');
            }
          }
        }
      }
    }
  });

  test('--prueba: hay una criatura hecha para domar', () {
    expect(TestKit.companionSpecies().implemented, isTrue);
  });

  test('--prueba: la criatura de V se monta en tierra (guia.md §6)', () {
    expect(TestKit.companionSpecies().mount, MountKind.land);
  });
}
