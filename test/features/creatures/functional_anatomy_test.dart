import 'package:alas_del_reino/features/creatures/domain/creature_family.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_flight.dart';
import 'package:alas_del_reino/features/creatures/domain/mount_tuning.dart';
import 'package:flutter_test/flutter_test.dart';

void main() {
  // `criaturas.md` §17.13: toda parte del cuerpo tiene una función que se
  // ve. Las alas: vuela (en la pelea, `CreatureFlight`) o montada
  // (§17.13.1, `heavy_flyer_test.dart`).
  test('toda criatura con alas vuela', () {
    final useless = [
      for (final s in codexSpecies)
        if (s.wings &&
            s.plan != BodyPlan.manta &&
            !CreatureFlight.canFly(s) &&
            !MountTuning.flies(s))
          s.name,
    ];
    expect(useless, isEmpty);
  });

  test('las que vuelan montadas son las 5 monturas de tierra con alas', () {
    final flyers = [
      for (final s in codexSpecies)
        if (s.implemented && MountTuning.flies(s)) s.number,
    ];
    expect(flyers, unorderedEquals([58, 68, 70, 134, 135]));
  });
}
