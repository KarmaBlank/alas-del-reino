import 'dart:math' as math;
import 'dart:typed_data';

import 'package:alas_del_reino/features/creatures/domain/body/creature_body.dart';
import 'package:alas_del_reino/features/creatures/domain/body/verlet_chain.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_brain.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_family.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_genome.dart';
import 'package:alas_del_reino/features/creatures/domain/trust.dart';
import 'package:alas_del_reino/features/wildlife/domain/ambient_rig.dart';
import 'package:alas_del_reino/features/wildlife/domain/animal_rig.dart';
import 'package:alas_del_reino/features/wildlife/domain/pond_life.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// Doma en el agua y patos a escala (`criaturas.md` §6.1.1).
void main() {
  final guardian = codexSpecies.firstWhere((s) => s.number == 27);

  group('Nadar es acercarse con calma (§6.1.1)', () {
    test('quieto, despacio, rápido: nunca brusco', () {
      expect(TrustRules.swimMotion(0), PlayerMotion.still);
      // Nado normal en la superficie (2,2 × 0,55 ≈ 1,2 u/s): con calma.
      expect(TrustRules.swimMotion(1.2), PlayerMotion.crouched);
      // Nado rápido (4,2 × 0,55 ≈ 2,3 u/s): caminar, no asusta.
      expect(TrustRules.swimMotion(2.3), PlayerMotion.walking);
      // Buceando a su paso normal (1,4 u/s): con calma; rápido (2,2), no.
      expect(TrustRules.swimMotion(1.4, diving: true), PlayerMotion.crouched);
      expect(TrustRules.swimMotion(2.2, diving: true), PlayerMotion.walking);
    });

    test('nadando despacio a 5 u, la territorial llega a 3 corazones', () {
      final s = TrustState();
      final motion = TrustRules.swimMotion(1.2);
      var secs = 0.0;
      while (!s.ready && secs < 120) {
        TrustRules.tick(
          s,
          guardian.temperament,
          TrustContext(
            distance: 5,
            crouched: motion == PlayerMotion.crouched,
            abrupt: motion == PlayerMotion.running,
          ),
          0.1,
        );
        secs += 0.1;
      }
      expect(s.ready, isTrue);
      expect(secs, lessThan(60));
    });

    test('con peces, tres bastan (la favorita del guardián)', () {
      expect(guardian.favorite, Food.fish);
      final s = TrustState();
      for (var i = 0; i < 3; i++) {
        TrustRules.feed(s, Food.fish, guardian.favorite);
        TrustRules.tick(
          s,
          guardian.temperament,
          const TrustContext(distance: 5),
          10.5,
        );
      }
      expect(s.ready, isTrue);
    });
  });

  group('Alcance al cuerpo, en 3D (§6.1.1)', () {
    test('el guardián a media agua queda a tiro de H desde la superficie', () {
      final g = CreatureGenome(guardian, 4242);
      // Agua de 5 u: la acuática salvaje nada a media agua.
      final b = CreatureBody(
        g,
        position: Vector3(0, 2.5, 0),
        heading: Vector3(1, 0, 0),
        ground: LocalGround(waterHeight: 5),
      );
      for (var i = 0; i < 60 * 3; i++) {
        b.step(1 / 60);
      }
      final c = b.center;
      // El viajero flota justo encima de su lomo.
      final me = Vector3(c.x, 5.12, c.z);
      final gap = TrustRules.bodyGap(b.spine.pos, b.spine.radii, me);
      expect(gap, lessThan(TrustRules.bondReach));
      expect(gap, lessThan(c.distanceTo(me)));
    });

    test('la distancia es al borde del eslabón más cercano', () {
      final pos = Float64List.fromList([0, 0, 0, 4, 0, 0]);
      final radii = Float64List.fromList([1, 0.5]);
      expect(
        TrustRules.bodyGap(pos, radii, Vector3(4, 2, 0)),
        closeTo(1.5, 1e-9),
      );
      expect(
        TrustRules.bodyGap(pos, radii, Vector3(0, 0, 3)),
        closeTo(2, 1e-9),
      );
    });
  });

  test('el pato mide como uno real junto al viajero (~0,49 u)', () {
    // Lo que se ve de pico a cola, con las piezas de su pose.
    final parts = List.generate(AmbientRig.duckParts, (_) => PartPose());
    AmbientRig.duckPose(Duck.size, 0.5, 0, 0, 0, 0, parts);
    var lo = double.infinity, hi = -double.infinity;
    for (final p in parts) {
      if (p.sz <= 0) continue;
      lo = math.min(lo, p.z - p.sz);
      hi = math.max(hi, p.z + p.sz);
    }
    // Un ánade real: 50–65 cm; el viajero ~1,7 m.
    expect((hi - lo) / 0.49, inInclusiveRange(50 / 170, 65 / 170));
    final d = Duck(id: 1, home: Vector3(0, 100, 0), seed: 1);
    expect(d.length, Duck.size);
  });
}
