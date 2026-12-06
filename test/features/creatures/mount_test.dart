import 'package:alas_del_reino/features/creatures/domain/creature_family.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_genome.dart';
import 'package:alas_del_reino/features/creatures/domain/mount_tuning.dart';
import 'package:flutter_test/flutter_test.dart';

void main() {
  CreatureGenome withStars(int number, int stars) {
    for (var seed = 0; seed < 5000; seed++) {
      final g = CreatureGenome(speciesByNumber(number)!, seed);
      if (g.statPotentials[0] == stars) return g;
    }
    throw StateError('sin individuo de $stars estrellas');
  }

  test('terrestre: tope al 65 % del aire; la peor 25 % más lenta (§4.6)', () {
    final best = MountTuning.forGenome(withStars(15, 5))!;
    final worst = MountTuning.forGenome(withStars(15, 1))!;
    expect(best.runSpeed, closeTo(MountTuning.airTop * 0.65, 1e-9));
    expect(worst.runSpeed / best.runSpeed, closeTo(0.75, 1e-9));
    // En el agua, lenta.
    expect(best.swimFactor, lessThan(0.5));
  });

  test('acuática: tope al 55 % en el agua y se arrastra en tierra', () {
    final t = MountTuning.forGenome(withStars(25, 5))!;
    expect(t.runSpeed * t.swimFactor, closeTo(MountTuning.airTop * 0.55, 1e-9));
    expect(t.waterMaxSpeed, closeTo(MountTuning.airTop * 0.55, 1e-9));
    expect(t.runSpeed, closeTo(MountTuning.airTop * 0.55 * 0.15, 1e-9));
  });

  test('las que no se montan (o vuelan) no cambian al viajero', () {
    expect(MountTuning.forGenome(CreatureGenome(speciesByNumber(13)!, 1)), isNull);
    expect(MountTuning.forGenome(CreatureGenome(speciesByNumber(2)!, 1)), isNull);
  });

  test('el lomo queda arriba del suelo', () {
    for (final n in [15, 17, 25, 26, 27]) {
      final g = CreatureGenome(speciesByNumber(n)!, 3);
      expect(MountTuning.saddleHeight(g), greaterThan(0.05));
      expect(MountTuning.forGenome(g)!.groundOffset, greaterThan(0.15));
    }
  });
}
