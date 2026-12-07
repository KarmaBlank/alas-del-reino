import 'package:alas_del_reino/features/combat/domain/action_fight.dart';
import 'package:alas_del_reino/features/combat/domain/elements.dart';
import 'package:alas_del_reino/features/combat/domain/spells.dart';
import 'package:alas_del_reino/features/combat/domain/training_dummy.dart';
import 'package:flutter_test/flutter_test.dart';

void main() {
  group('muñeco de práctica (§18.5)', () {
    test('cada golpe da su número con la misma cuenta y nunca se cansa', () {
      final d = TrainingDummy();
      expect(d.hit(const PlayerHit(base: 10)), 10);
      expect(d.hit(const PlayerHit(base: 10, mult: 1.4)), 14);
      for (var i = 0; i < 2000; i++) {
        d
          ..hit(const PlayerHit(base: 500, mult: 3))
          ..step(1 / 60);
      }
      // Sigue recibiendo (no cansado) y anota solo los últimos 20.
      expect(d.hit(const PlayerHit(base: 7)), 7);
      expect(d.hits, hasLength(20));
      expect(d.hits.last.damage, 7);
    });

    test('nunca se tambalea ni quiebra, así el número no cambia solo', () {
      final d = TrainingDummy();
      d.hit(const PlayerHit(base: 10, poise: 100, heavy: true, charge: 1));
      d.step(1 / 60);
      expect(d.hit(const PlayerHit(base: 10)), 10);
    });

    test('las reacciones se ven: mojado y luego rayo es Tormenta ×1,5', () {
      final d = TrainingDummy();
      d.hit(const PlayerHit(base: 1, spell: Spells.agua));
      expect(d.statuses, contains(Status.wet));
      final storm = d.hit(const PlayerHit(base: 10, spell: Spells.rayo));
      expect(storm, 15);
      expect(d.hits.last.reaction, isTrue);
    });

    test('se calma: sin golpes por 4 s se le van los estados', () {
      final d = TrainingDummy();
      d.hit(const PlayerHit(base: 1, spell: Spells.agua));
      for (var i = 0; i < 60 * 5; i++) {
        d.step(1 / 60);
      }
      expect(d.statuses, isEmpty);
      expect(d.clock, closeTo(5, 1e-6));
    });
  });
}
