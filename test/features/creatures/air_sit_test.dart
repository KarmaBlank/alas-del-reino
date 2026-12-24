import 'package:alas_del_reino/features/creatures/domain/body/creature_body.dart';
import 'package:alas_del_reino/features/creatures/domain/body/verlet_chain.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_family.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_genome.dart';
import 'package:alas_del_reino/features/creatures/domain/planet_codex.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// `criaturas.md` §4.3.4: por el aire el jinete se endereza según
/// `airAmount`, que no se prende y apaga con cada aletazo (volando,
/// «planea» va entre uno y otro: con `glideAmount` el jinete cabeceaba
/// ~27° dos veces por segundo, medido en el juego) y que también sube en
/// las planeadoras sin alas de plumas (membrana, vela).
void main() {
  final all = [...classicSpecies, ...PlanetCodex.generate(1234).species];
  final fliers = all.where((s) => s.fliesMounted).take(4);
  final gliders = all
      .where(
        (s) =>
            s.legCount == 4 &&
            s.airStyle == AirStyle.glide &&
            s.glidePart != GlidePart.shortWings,
      )
      .take(3);

  for (final s in fliers) {
    test('${s.name}: aleteando, el jinete no cabecea con cada aletazo', () {
      final b = CreatureBody(
        CreatureGenome(s, 3),
        position: Vector3.zero(),
        ground: LocalGround(),
      )..airborne = true;
      var lo = 1.0, hi = 0.0;
      for (var i = 0; i < 240; i++) {
        // Un aletazo cada 0,5 s: empuja y luego planea.
        final t = (i / 60 * 2) % 1;
        b
          ..flapDrive = t < 0.3 ? 1 - t / 0.3 : 0
          ..gliding = t >= 0.3;
        b.step(1 / 60);
        if (i >= 120) {
          if (b.airAmount < lo) lo = b.airAmount;
          if (b.airAmount > hi) hi = b.airAmount;
        }
      }
      expect(lo, greaterThan(0.9));
      expect(hi - lo, lessThan(0.05));
    });
  }

  for (final s in gliders) {
    test(
      '${s.name} (${s.glidePart.name}): planeando, el jinete se endereza',
      () {
        final b =
            CreatureBody(
                CreatureGenome(s, 3),
                position: Vector3.zero(),
                ground: LocalGround(),
              )
              ..airborne = true
              ..gliding = true;
        for (var i = 0; i < 90; i++) {
          b.step(1 / 60);
        }
        expect(b.airAmount, greaterThan(0.9));
        b.airborne = false;
        for (var i = 0; i < 90; i++) {
          b.step(1 / 60);
        }
        expect(b.airAmount, lessThan(0.1));
      },
    );
  }

  test('hay de las dos', () {
    expect(fliers, isNotEmpty);
    expect(gliders, isNotEmpty);
  });
}
