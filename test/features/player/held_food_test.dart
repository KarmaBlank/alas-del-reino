import 'package:alas_del_reino/features/fishing/domain/fish_catalog.dart';
import 'package:alas_del_reino/features/inventory/domain/item_catalog.dart';
import 'package:alas_del_reino/features/player/presentation/held_food.dart';
import 'package:alas_del_reino/features/resources/data/resource_meshes.dart';
import 'package:flutter_test/flutter_test.dart';

/// `primera_persona.md` §12.2: bayas y peces en la mano.
void main() {
  test('las bayas y todos los peces tienen su malla en la mano', () {
    for (final id in [Items.baya, for (final f in FishCatalog.all) f.itemId]) {
      final m = ResourceMeshes.held(id);
      expect(m, isNotNull, reason: id);
      expect(m!.indices.length, greaterThan(30), reason: id);
      // Del tamaño de lo que se empuña: cabe en la mano, se ve.
      final b = m.bounds;
      final size = b.max - b.min;
      expect(size.y, inInclusiveRange(0.025, 0.11), reason: id);
      expect(size.x, lessThan(0.06), reason: id);
      expect(HeldFood.shows(id), isTrue, reason: id);
    }
    expect(HeldFood.shows(Items.piedra), isFalse);
    expect(HeldFood.shows(null), isFalse);
  });

  test('cada pez con el color de su especie', () {
    final a = ResourceMeshes.held(FishCatalog.all[0].itemId)!;
    final b = ResourceMeshes.held(FishCatalog.all[1].itemId)!;
    expect(a.colors, isNot(equals(b.colors)));
  });

  test('el pez va de lado: plano en Z, la cabeza en el puño (+Y)', () {
    final m = ResourceMeshes.held(FishCatalog.all.first.itemId)!;
    final size = m.bounds.max - m.bounds.min;
    expect(size.z, lessThan(size.x * 0.6));
    // El ojo (el punto más oscuro) del lado de la cabeza.
    final p = m.positions, c = m.colors;
    var dark = 9.0, eyeY = 0.0;
    for (var i = 0; i < p.length ~/ 3; i++) {
      final v = c[i * 3] + c[i * 3 + 1] + c[i * 3 + 2];
      if (v < dark) {
        dark = v;
        eyeY = p[i * 3 + 1];
      }
    }
    final mid = (m.bounds.min.y + m.bounds.max.y) / 2;
    expect(eyeY, greaterThan(mid));
  });
}
