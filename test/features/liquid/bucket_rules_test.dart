import 'package:alas_del_reino/features/farm/domain/plots.dart';
import 'package:alas_del_reino/features/liquid/domain/bucket_rules.dart';
import 'package:flutter_test/flutter_test.dart';

void main() {
  test('vacío: el aviso dice cómo llenarlo según lo que miras', () {
    String h(BucketAim a) => BucketRules.hint(full: false, aim: a);
    expect(h(BucketAim.naturalWater), 'Clic  Llenar el balde');
    expect(h(BucketAim.cellWater), 'Clic  Llenar el balde');
    expect(h(BucketAim.fewWater), 'Hay muy poca agua para llenarlo');
    expect(h(BucketAim.farWater), 'Acércate al agua para llenar el balde');
    for (final a in [BucketAim.none, BucketAim.ground, BucketAim.crops]) {
      expect(h(a), 'Balde vacío: mira el agua de cerca para llenarlo',
          reason: '$a');
    }
  });

  test('lleno: riega la huerta, se vacía en el agua o en el suelo', () {
    String h(BucketAim a) => BucketRules.hint(full: true, aim: a);
    expect(h(BucketAim.crops), 'Clic  Regar la huerta con el balde');
    expect(h(BucketAim.naturalWater), 'Clic  Vaciar el balde en el agua');
    for (final a in [
      BucketAim.ground,
      BucketAim.cellWater,
      BucketAim.fewWater,
    ]) {
      expect(h(a), 'Clic  Vaciar el balde aquí', reason: '$a');
    }
    for (final a in [BucketAim.none, BucketAim.farWater]) {
      expect(h(a), startsWith('Balde lleno: mira el suelo'), reason: '$a');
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
