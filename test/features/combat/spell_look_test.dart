import 'package:alas_del_reino/features/combat/domain/spell_look.dart';
import 'package:alas_del_reino/features/combat/domain/spells.dart';
import 'package:alas_del_reino/features/player/presentation/hand_view.dart';
import 'package:flutter_test/flutter_test.dart';

/// Los efectos de los hechizos (`combate.md` §18.31).
void main() {
  test('cada hechizo que se lanza tiene su efecto (la Barrera no)', () {
    for (final s in Spells.all) {
      final l = SpellLook.of(s.id);
      if (s.kind == SpellKind.defense) {
        expect(l, isNull, reason: s.id);
      } else {
        expect(l, isNotNull, reason: s.id);
      }
    }
  });

  test('los de daño tienen forma de su elemento y distinta entre sí', () {
    final shapes = {
      for (final id in [Spells.fuego, Spells.hielo, Spells.agua, Spells.rayo,
          Spells.tierra])
        SpellLook.of(id)!.shape,
    };
    expect(shapes, hasLength(5));
  });

  test('un hechizo suma como mucho 60 chispas y una luz breve', () {
    for (final s in Spells.all) {
      final l = SpellLook.of(s.id);
      if (l == null) continue;
      expect(SpellLook.budget(l), lessThanOrEqualTo(60), reason: s.id);
      expect(l.motes, lessThanOrEqualTo(SpellLook.maxMotes), reason: s.id);
      expect(l.lightTime, lessThanOrEqualTo(0.5), reason: s.id);
      expect(l.ring, inInclusiveRange(0.5, 2.0), reason: s.id);
    }
  });

  test('la carga junta más motas cuanto más cargada', () {
    expect(SpellLook.chargeRate(0), 12);
    expect(SpellLook.chargeRate(1), 30);
    expect(SpellLook.chargeRate(0.5), greaterThan(SpellLook.chargeRate(0.2)));
    // Las motas de la mano se cierran hacia la luz.
    expect(HandView.moteOrbit(1), lessThan(HandView.moteOrbit(0)));
    expect(HandView.moteOrbit(1), greaterThan(0));
  });

  test('el destello al soltar sube rápido y se apaga en 0,2 s', () {
    expect(SpellLook.flashScale(-1), 0);
    expect(SpellLook.flashScale(0.05), closeTo(1, 1e-9));
    expect(SpellLook.flashScale(0.1),
        allOf(greaterThan(0), lessThan(1)));
    expect(SpellLook.flashScale(SpellLook.flashTime), 0);
  });

  test('el retroceso crece con la carga', () {
    final (s0, l0) = SpellLook.kick(0);
    final (s1, l1) = SpellLook.kick(1);
    expect(s1, greaterThan(s0));
    expect(l1, greaterThan(l0));
    expect(l1, lessThan(0.06));
  });

  // §18.32: impactos que se leen.
  test('cada impacto se infla en una cúpula visible y breve', () {
    for (final s in Spells.all) {
      final l = SpellLook.of(s.id);
      if (l == null) continue;
      expect(l.dome, inInclusiveRange(0.4, 1.2), reason: s.id);
      expect(l.domeTime, inInclusiveRange(0.15, 0.6), reason: s.id);
    }
  });

  test('el rayo cae en tramos y el hielo brota en astillas, dentro del tope',
      () {
    expect(SpellLook.of(Spells.rayo)!.extra, greaterThanOrEqualTo(6));
    expect(SpellLook.of(Spells.hielo)!.extra, greaterThanOrEqualTo(5));
    expect(SpellLook.of(Spells.fuego)!.extra, 0);
    for (final s in Spells.all) {
      final l = SpellLook.of(s.id);
      if (l == null) continue;
      expect(SpellLook.budget(l), lessThanOrEqualTo(60), reason: s.id);
    }
  });

  test('al soltar se abre un círculo chico delante de la mano', () {
    expect(SpellLook.castRing, inInclusiveRange(0.1, 0.4));
    expect(SpellLook.castRingTime, inInclusiveRange(0.15, 0.5));
  });
}
