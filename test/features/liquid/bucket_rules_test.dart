import 'package:alas_del_reino/features/farm/domain/plots.dart';
import 'package:alas_del_reino/features/liquid/domain/bucket_rules.dart';
import 'package:flutter_test/flutter_test.dart';

void main() {
  test('vacío: el aviso dice cómo llenarlo según lo que miras', () {
    String? h(BucketAim a) => BucketRules.hint(full: false, aim: a);
    expect(h(BucketAim.naturalWater), 'Clic  Llenar el balde');
    expect(h(BucketAim.cellWater), 'Clic  Llenar el balde');
    // Si el clic no hace nada, no hay aviso (`ui.md` R11).
    for (final a in [
      BucketAim.none,
      BucketAim.ground,
      BucketAim.crops,
      BucketAim.fewWater,
      BucketAim.farWater,
    ]) {
      expect(h(a), isNull, reason: '$a');
    }
  });

  test('lleno: riega la huerta y si no se vacía siempre', () {
    String? h(BucketAim a) => BucketRules.hint(full: true, aim: a);
    expect(h(BucketAim.crops), 'Clic  Regar la huerta con el balde');
    expect(h(BucketAim.naturalWater), 'Clic  Vaciar el balde en el agua');
    for (final a in [
      BucketAim.none,
      BucketAim.ground,
      BucketAim.cellWater,
      BucketAim.fewWater,
      BucketAim.farWater,
    ]) {
      expect(h(a), 'Clic  Vaciar el balde', reason: '$a');
    }
  });

  test('un balde moja 5 × 5 de huerta, la regadera 3 × 3 por carga', () {
    final sq = PlotRules.bucketSquare((4, -2));
    expect(sq.length, BucketRules.cropSide * BucketRules.cropSide);
    expect(sq.toSet().length, sq.length);
    expect(sq, contains((2, -4)));
    expect(sq, contains((6, 0)));
    expect(sq.toSet().containsAll(PlotRules.waterSquare((4, -2))), isTrue);
  });
}
