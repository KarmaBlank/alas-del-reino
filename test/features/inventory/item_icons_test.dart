import 'package:alas_del_reino/features/inventory/domain/item_catalog.dart';
import 'package:alas_del_reino/features/inventory/domain/item_icon_sdf.dart';
import 'package:alas_del_reino/features/inventory/presentation/icon_atlas.dart';
import 'package:flutter_test/flutter_test.dart';

/// `iconografia.md` §3.4.
void main() {
  test('cada fórmula entra en su celda y es de un objeto real', () {
    final known = {for (final d in Items.all) d.id};
    const n = 32;
    ItemIconSdf.rasterAll(n).forEach((id, px) {
      expect(known, contains(id));
      var ink = 0;
      for (var y = 0; y < n; y++) {
        for (var x = 0; x < n; x++) {
          final a = px[(y * n + x) * 4 + 3];
          if (a > 0) ink++;
          final edge = x == 0 || y == 0 || x == n - 1 || y == n - 1;
          if (edge) expect(a, lessThan(128), reason: '$id toca el borde');
        }
      }
      expect(ink / (n * n), inInclusiveRange(0.15, 0.85), reason: id);
    });
  });

  testWidgets('ningún objeto queda con su inicial', (t) async {
    await t.runAsync(IconAtlas.load);
    expect(IconAtlas.withoutIcon, isEmpty);
  });
}
