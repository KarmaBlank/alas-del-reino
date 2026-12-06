import 'package:alas_del_reino/features/inventory/domain/inventory.dart';
import 'package:alas_del_reino/features/inventory/domain/item_catalog.dart';
import 'package:alas_del_reino/features/inventory/domain/loot_feed.dart';
import 'package:flutter_test/flutter_test.dart';

void main() {
  test('el mismo objeto seguido se suma en vez de duplicarse', () {
    final f = LootFeed()
      ..add('madera', 3, 3, 0)
      ..add('madera', 2, 5, 1);
    expect(f.entries, hasLength(1));
    expect(f.entries.single.amount, 5);
    expect(f.entries.single.total, 5);
    expect(LootFeed.pulse(f.entries.single, 1.1), greaterThan(0));
  });

  test('entra con fundido, se queda unos 3 s y se va con fundido', () {
    final f = LootFeed()..add('piedra', 1, 1, 0);
    final e = f.entries.single;
    expect(LootFeed.alpha(e, 0), 0);
    expect(LootFeed.alpha(e, 0.1), inExclusiveRange(0, 1));
    expect(LootFeed.alpha(e, 1), 1);
    expect(f.step(3), isTrue);
    expect(e.leaving, -1);
    f.step(3.3); // pasó 0,25 + 3 s
    expect(e.leaving, 3.3);
    expect(LootFeed.alpha(e, 3.5), inExclusiveRange(0, 1));
    expect(f.step(3.8), isFalse);
  });

  test('sumarle algo reinicia sus 3 s', () {
    final f = LootFeed()..add('madera', 1, 1, 0);
    f.step(3);
    f.add('madera', 1, 2, 3);
    f.step(5);
    expect(f.entries.single.leaving, -1);
  });

  test('como máximo 5: el más viejo se va rápido', () {
    final f = LootFeed();
    for (var i = 0; i < 6; i++) {
      f.add('o$i', 1, 1, i * 0.01);
    }
    final active = f.entries.where((e) => e.leaving < 0).toList();
    expect(active, hasLength(5));
    expect(f.entries.first.id, 'o0');
    expect(f.entries.first.outTime, LootFeed.evict);
    f.step(0.3);
    expect(f.entries.map((e) => e.id), isNot(contains('o0')));
  });

  test('un objeto que ya se está yendo no se suma: nace otro', () {
    final f = LootFeed()..add('madera', 1, 1, 0);
    f.step(3.3);
    f.add('madera', 2, 3, 3.31);
    expect(f.entries, hasLength(2));
  });

  test('la mochila avisa lo que entra (y solo lo que cupo)', () {
    final got = <String, int>{};
    final inv = Inventory(size: Inventory.hotbarSize + 1)
      ..onGained = (id, n) => got[id] = (got[id] ?? 0) + n;
    final cap = Items.of('madera').stack * inv.size;
    expect(inv.add('madera', cap + 4), 4);
    expect(got['madera'], cap);
    inv.add('madera', 3);
    expect(got['madera'], cap);
  });
}
