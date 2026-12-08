import 'package:alas_del_reino/features/combat/domain/body_arms.dart';
import 'package:alas_del_reino/features/combat/domain/melee.dart';
import 'package:alas_del_reino/features/combat/domain/weapon_pose.dart';
import 'package:alas_del_reino/features/combat/domain/weapons.dart';
import 'package:alas_del_reino/features/player/domain/arm_ik.dart';
import 'package:alas_del_reino/features/player/presentation/hand_view.dart';
import 'package:flutter_test/flutter_test.dart';

ArmGoal rightFor(WeaponPose p) {
  final (h, b) = HandView.bladeForBody(p);
  return BodyArms.right(h, b);
}

WeaponPose swingAt(SwingKind k, MeleePhase ph, double t) => WeaponPose.of(
      Melee(Weapons.of('espada'))
        ..swing = k
        ..phase = ph
        ..t = t,
    );

void main() {
  test('en guardia: la mano delante del pecho y la hoja arriba (§17.9)', () {
    final g = rightFor(WeaponPose.rest);
    expect(g.hand.z, greaterThan(0.03), reason: 'adelante');
    expect(g.hand.x, lessThan(0), reason: 'a la derecha (+X es la izquierda)');
    expect(g.along!.y, greaterThan(0.3), reason: 'la punta arriba');
  });

  test('el tajo 1 va de arriba a la derecha hacia la izquierda', () {
    final from = rightFor(swingAt(SwingKind.light1, MeleePhase.windup, 1e9));
    final to = rightFor(swingAt(SwingKind.light1, MeleePhase.active, 1e9));
    expect(from.hand.x, lessThan(to.hand.x), reason: 'de derecha a izquierda');
    // La hoja barre: cambia bastante de dirección.
    expect(from.along!.dot(to.along!), lessThan(0.5));
    // Y siempre al alcance (a lo más un poco más que el brazo).
    for (final g in [from, to]) {
      expect(g.hand.distanceTo(BodyArms.rightShoulder),
          lessThan(ArmIk.upper + ArmIk.lower + 0.05));
    }
  });

  test('arco: la izquierda tendida a la mira, la derecha a la mejilla', () {
    final twist = BodyArms.twist(WeaponKind.bow, off: 1);
    expect(twist, lessThan(0), reason: 'de lado, el hombro izquierdo al frente');
    final aim = BodyArms.aim(0, twist);
    final (r, l) = BodyArms.bow(aim, 1);
    expect(r.hand.distanceTo(BodyArms.cheek), lessThan(1e-6));
    expect((l.hand - BodyArms.leftShoulder).normalized().dot(aim), greaterThan(0.95));
    final (r0, _) = BodyArms.bow(aim, 0);
    // Suelta, en la cuerda: detrás del agarre lo que hondo la curva
    // (§18.17).
    expect(r0.hand.distanceTo(l.hand - aim * BodyArms.bowBrace), lessThan(1e-6),
        reason: 'suelta, en la cuerda');
    // Mirar abajo baja la mira.
    expect(BodyArms.aim(0.5, 0).y, lessThan(-0.4));
  });

  test('escudo arriba al cubrirse; el mandoble con las dos manos', () {
    final r = rightFor(WeaponPose.rest);
    final low = BodyArms.left(WeaponKind.shield, r, 0)!;
    final high = BodyArms.left(WeaponKind.shield, r, 1)!;
    expect(high.hand.y, greaterThan(low.hand.y + 0.03));
    expect(high.hand.z, greaterThan(low.hand.z));
    final two = BodyArms.left(WeaponKind.twoHand, r, 0)!;
    expect(two.hand.distanceTo(r.hand), closeTo(0.022, 1e-6));
    expect(BodyArms.left(WeaponKind.oneHand, r, 0), isNull);
    final cast = BodyArms.left(WeaponKind.caster, r, 1)!;
    expect(cast.hand.z, greaterThan(0.06), reason: 'la palma al frente');
  });
}
