import 'package:alas_del_reino/features/combat/data/combat_store.dart';
import 'package:alas_del_reino/features/combat/domain/combat_items.dart';
import 'package:alas_del_reino/features/combat/domain/equipment.dart';
import 'package:alas_del_reino/features/mount/domain/ride.dart';
import 'package:flutter_test/flutter_test.dart';

/// `combate.md` §12: lo que se guarda y la migración del ave.
void main() {
  test('sin dato: la partida vieja conserva su ave; la nueva, salvaje', () {
    final s = CombatSave();
    expect(s.birdStatus(oldGame: true), BirdStatus.tame);
    expect(s.birdStatus(oldGame: false), BirdStatus.wild);
  });

  test('lo guardado manda', () {
    for (final b in BirdStatus.values) {
      final s = CombatSave(bird: CombatSave.birdName(b));
      expect(s.birdStatus(oldGame: b != BirdStatus.tame), b);
    }
  });

  test('ida y vuelta JSON', () {
    final s = CombatSave(
      equipment: Equipment(armor: CombatItems.cotaCuero),
      hp: {12: 30.5},
      bird: 'salvaje',
    );
    final back = CombatSave.fromJson(s.toJson());
    expect(back.equipment.armor, CombatItems.cotaCuero);
    expect(back.hp, {12: 30.5});
    expect(back.bird, 'salvaje');
    expect(s.toJson()['v'], 2);
  });
}
