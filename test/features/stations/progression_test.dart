import 'package:alas_del_reino/features/building/domain/pieces.dart';
import 'package:alas_del_reino/features/inventory/domain/recipes.dart';
import 'package:alas_del_reino/features/stations/domain/metal_items.dart';
import 'package:flutter_test/flutter_test.dart';

/// El camino de los metales sin comprar nada (`estaciones.md` §1): lo que
/// abre el hierro (el pico de cobre) no puede pedir hierro en ningún paso.
void main() {
  const iron = {MetalItems.menaHierro, MetalItems.lingoteHierro};

  test('al pico de cobre se llega sin hierro', () {
    final pick = Recipes.byId(MetalItems.picoCobre)!;
    expect(pick.station, Station.anvil);
    expect(pick.ingredients.keys.toSet().intersection(iron), isEmpty);

    final bar = Recipes.byId(MetalItems.lingoteCobre)!;
    expect(bar.ingredients.keys.toSet().intersection(iron), isEmpty);

    for (final id in [Pieces.yunque, 'horno', 'mesa']) {
      final cost = Pieces.of(id)!.cost;
      expect(cost.keys.toSet().intersection(iron), isEmpty, reason: id);
    }
  });
}
