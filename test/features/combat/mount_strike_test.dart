import 'package:alas_del_reino/features/combat/domain/mount_controls.dart';
import 'package:alas_del_reino/features/combat/domain/mount_moves.dart';
import 'package:alas_del_reino/features/combat/domain/techniques.dart';
import 'package:alas_del_reino/features/creatures/domain/mount_strike.dart';
import 'package:flutter_test/flutter_test.dart';

/// `combate.md` §9.1: el golpe montado se ve y se lee en pantalla.
void main() {
  test('el golpe prepara hacia atrás, pega rápido y vuelve a cero', () {
    expect(MountStrike.swing(0), 0);
    expect(MountStrike.swing(MountStrike.windupEnd), closeTo(-0.3, 1e-9));
    expect(MountStrike.swing(MountStrike.strikeEnd), closeTo(1, 1e-9));
    expect(MountStrike.swing(1), 0);
    // El golpe (de −0,3 a 1) es más rápido que el preparar y el volver.
    const strike = MountStrike.strikeEnd - MountStrike.windupEnd;
    expect(strike, lessThan(MountStrike.windupEnd));
    expect(strike, lessThan(1 - MountStrike.strikeEnd));
  });

  test('cada golpe mueve el cuerpo a su modo y termina quieto', () {
    for (final k in MountStrikeKind.values) {
      final s = MountStrike(k);
      var surge = 0.0, dip = 0.0, bob = 0.0;
      while (!s.done) {
        s.step(1 / 60);
        final p = s.pose(1.5);
        surge = surge > p.surge ? surge : p.surge;
        dip = dip > p.dip ? dip : p.dip;
        bob = bob > p.bob.abs() ? bob : p.bob.abs();
        expect(p.pitch.abs(), lessThan(0.2), reason: '$k');
      }
      final end = s.pose(1.5);
      expect(end.surge.abs() + end.dip + end.bob.abs(), lessThan(1e-9));
      // Se ve: algo se mueve más de 0,2 u en una montura de tamaño 1,5.
      expect([surge, dip, bob].reduce((a, b) => a > b ? a : b),
          greaterThan(0.2), reason: '$k');
      if (k == MountStrikeKind.ram) expect(surge, greaterThan(1.2));
      if (k == MountStrikeKind.stomp) expect(bob, greaterThan(0.3));
    }
  });

  test('qué golpe hace cada tecla y técnica', () {
    expect(MountControls.strikeFor(MountMove.basic, TechniqueKind.basic),
        MountStrikeKind.bite);
    expect(MountControls.strikeFor(MountMove.second, TechniqueKind.area),
        MountStrikeKind.stomp);
    expect(MountControls.strikeFor(MountMove.second, TechniqueKind.strike),
        MountStrikeKind.shot);
    expect(MountControls.strikeFor(MountMove.charged, TechniqueKind.charge),
        MountStrikeKind.ram);
    expect(MountControls.strikeFor(MountMove.charged, TechniqueKind.basic),
        MountStrikeKind.ram);
    for (final k in MountStrikeKind.values) {
      final (_, pitch) = MountControls.kickFor(k);
      expect(pitch, inInclusiveRange(0.01, 0.05));
    }
  });

  test('el HUD montado: la montura pega con clic, clic der. y Q', () {
    final s = MountControls.slots(
      basic: 'Mordisco',
      second: 'Pisotón',
      charged: 'Embestida',
      basicLeft: 0.35,
      basicFull: 0.7,
      secondLeft: 0,
      secondFull: 4,
      charge: 0.5,
    );
    expect([for (final x in s) x.key], ['Clic', 'Clic der.', 'Q', 'Ctrl']);
    expect(s[0].label, 'Mordisco');
    expect(s[0].ready, closeTo(0.5, 1e-9));
    expect(s[1].ready, 1);
    expect(s[2].ready, 0.5);
  });

  test('con arco o tajo el clic es del jinete', () {
    final bow = MountControls.slots(rider: 'arco', second: 'Pisotón', charged: 'Embestida');
    expect(bow[0].label, 'Tu arco');
    expect(bow[1].label, 'Apuntar');
    final cut = MountControls.slots(rider: 'tajo', second: 'Pisotón', charged: 'Embestida');
    expect(cut[0].label, 'Tu tajo');
    expect(cut[1].label, 'Pisotón');
    // Sin segunda técnica no hay clic derecho que mostrar.
    final plain = MountControls.slots(basic: 'Mordisco');
    expect([for (final x in plain) x.key], ['Clic', 'Ctrl']);
  });
}
