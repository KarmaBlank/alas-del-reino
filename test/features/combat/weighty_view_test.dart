import 'package:alas_del_reino/features/combat/domain/melee.dart';
import 'package:alas_del_reino/features/combat/domain/weapons.dart';
import 'package:alas_del_reino/features/combat/domain/weighty_view.dart';
import 'package:flutter_test/flutter_test.dart';

/// La vista a lo largo de un golpe entero, en 60 pasos por fase.
List<CombatLean> swing(WeaponKind w, SwingKind k, {double charge = 0}) => [
      for (final ph in [MeleePhase.windup, MeleePhase.active, MeleePhase.recover])
        for (var i = 0; i <= 60; i++)
          WeightyView.of(
            kind: w,
            phase: ph,
            swing: k,
            progress: i / 60,
            charge: charge,
          ),
    ];

void main() {
  test('el tajo a dos manos inclina la vista y cruza de lado (§18.11)', () {
    final v = swing(WeaponKind.twoHand, SwingKind.light1);
    final rolls = v.map((l) => l.roll);
    expect(rolls.reduce((a, b) => a > b ? a : b), greaterThan(0.04));
    expect(rolls.reduce((a, b) => a < b ? a : b), lessThan(-0.06));
    // Termina derecha.
    expect(v.last.roll.abs(), lessThan(1e-9));
    expect(v.last.push, 0);
    // La de una mano, mucho menos.
    final one = swing(WeaponKind.oneHand, SwingKind.light1);
    final maxOne = one.map((l) => l.roll.abs()).reduce((a, b) => a > b ? a : b);
    expect(maxOne, lessThan(0.5 * 0.0699));
  });

  test('el fuerte se recoge y después empuja la cámara al frente', () {
    final v = swing(WeaponKind.twoHand, SwingKind.heavy, charge: 1);
    final push = v.map((l) => l.push).toList();
    expect(push.reduce((a, b) => a < b ? a : b), lessThan(-0.02));
    final most = push.reduce((a, b) => a > b ? a : b);
    expect(most, greaterThan(0.1));
    // Nunca tanto que la cámara salga del margen del cuerpo (§18.10).
    expect(most, lessThanOrEqualTo(0.12));
    expect(v.any((l) => l.pitch > 0.03), isTrue, reason: 'cabecea al bajar');
    final charging = WeightyView.of(
      kind: WeaponKind.oneHand,
      phase: MeleePhase.charging,
      swing: SwingKind.heavy,
      progress: 0.5,
      charge: 1,
    );
    expect(charging.push, lessThan(0));
  });

  test('sin saltos: cada paso cambia poco', () {
    for (final w in [WeaponKind.oneHand, WeaponKind.shield, WeaponKind.twoHand]) {
      for (final k in SwingKind.values) {
        final v = swing(w, k, charge: 1);
        for (var i = 1; i < v.length; i++) {
          // Entre fases el progreso salta de 1 a 0: se permite poco.
          expect((v[i].roll - v[i - 1].roll).abs(), lessThan(0.03),
              reason: '$w $k $i');
          expect((v[i].push - v[i - 1].push).abs(), lessThan(0.03),
              reason: '$w $k $i');
        }
      }
    }
  });

  test('bastón y reposo: la vista quieta', () {
    for (final ph in MeleePhase.values) {
      final l = WeightyView.of(
        kind: WeaponKind.caster,
        phase: ph,
        swing: SwingKind.heavy,
        progress: 0.5,
        charge: 1,
      );
      expect([l.roll, l.pitch, l.push], [0, 0, 0]);
    }
    for (final ph in [MeleePhase.idle, MeleePhase.blocking, MeleePhase.staggered]) {
      expect(
        WeightyView.of(
          kind: WeaponKind.twoHand,
          phase: ph,
          swing: SwingKind.light1,
          progress: 0.5,
        ).roll,
        0,
      );
    }
  });

  test('sonido en capas: la capa grave crece con el peso', () {
    final l1 = ImpactLayers.thump(SwingKind.light1, WeaponKind.oneHand);
    final h = ImpactLayers.thump(SwingKind.heavy, WeaponKind.oneHand, charge: 1);
    final h2 = ImpactLayers.thump(SwingKind.heavy, WeaponKind.twoHand, charge: 1);
    expect(h.gain, greaterThan(l1.gain * 2));
    expect(h2.gain, greaterThanOrEqualTo(h.gain));
    expect(h2.pitch, lessThan(h.pitch));
    expect(
      ImpactLayers.swish(SwingKind.light1, WeaponKind.twoHand).pitch,
      lessThan(ImpactLayers.swish(SwingKind.light1, WeaponKind.oneHand).pitch),
    );
    expect(ImpactLayers.received(GuardResult.parried, 1), isNull);
    expect(
      ImpactLayers.received(GuardResult.guardBroken, 1)!.gain,
      greaterThan(ImpactLayers.received(GuardResult.blocked, 1)!.gain),
    );
  });
}
