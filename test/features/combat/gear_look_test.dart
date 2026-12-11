import 'package:alas_del_reino/features/combat/domain/combat_items.dart';
import 'package:alas_del_reino/features/combat/domain/gear_look.dart';
import 'package:flutter_test/flutter_test.dart';

/// Lo puesto sobre el viajero y el mensaje del coop (`combate.md` §18.34).
void main() {
  test('sin nada puesto no se ve nada encima', () {
    expect(GearLook.of(null, null), GearLook.none);
    expect(GearLook.of(null, null).tone, isNull);
  });

  test('cada armadura tiene su tono y sus piezas', () {
    final looks = [for (final a in CombatItems.armors) GearLook.of(a, null)];
    for (final l in looks) {
      expect(l, isNot(GearLook.none));
    }
    // Todas distintas: se reconoce cuál lleva el otro.
    expect(looks.toSet().length, looks.length);
    expect(GearLook.of(CombatItems.mantoPlumas, null).cape, isTrue);
  });

  test('el complemento pone el dije', () {
    final t = CombatItems.trinkets.first;
    expect(GearLook.of(null, t).pendant, isTrue);
    expect(GearLook.of(CombatItems.cotaCuero, t).pendant, isTrue);
    expect(GearLook.of(CombatItems.cotaCuero, null).pendant, isFalse);
  });

  test('el mensaje del coop va y vuelve', () {
    final a = CombatItems.armors.first, t = CombatItems.trinkets.first;
    expect(GearLook.read(GearLook.message(a, t)), (a, t));
    expect(GearLook.read(GearLook.message(null, null)), (null, null));
  });

  test('ids desconocidos no se leen', () {
    expect(GearLook.read({'k': 'f7equipo', 'a': 'espada', 't': 3}),
        (null, null));
  });
}
