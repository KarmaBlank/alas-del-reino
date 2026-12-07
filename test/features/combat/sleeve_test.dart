import 'package:alas_del_reino/features/combat/domain/melee.dart';
import 'package:alas_del_reino/features/combat/domain/weapon_pose.dart';
import 'package:alas_del_reino/features/player/presentation/hand_view.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// `combate.md` §18.7: la manga nunca se estira por la vista.
void main() {
  WeaponPose at(SwingKind k, MeleePhase phase, double progress) {
    final m = Melee()
      ..swing = k
      ..phase = phase;
    final (wu, a, r) = Melee.timings[k]!;
    m.t = progress *
        switch (phase) {
          MeleePhase.windup => wu,
          MeleePhase.active => a,
          _ => r,
        };
    return WeaponPose.of(m);
  }

  test('en todo golpe y fase, el antebrazo queda abajo a la derecha', () {
    for (final k in SwingKind.values) {
      for (final ph in MeleePhase.values) {
        for (var i = 0; i <= 20; i++) {
          final arm = HandView.weaponArm(at(k, ph, i / 20));
          final fixed = HandView.sleeveFix(arm) * arm;
          final e = Vector3(0, 0, -1)..applyQuaternion(fixed);
          expect(
            HandView.sleeveMargin(e),
            greaterThanOrEqualTo(-1e-6),
            reason: '$k $ph ${i / 20}: codo $e',
          );
          // El arma, con el inverso en el puño, apunta igual que antes.
          final tip = Vector3(0, -1, 0)
            ..applyQuaternion(arm * HandView.itemInFist);
          final tip2 = Vector3(0, -1, 0)
            ..applyQuaternion(
                fixed * (fixed.conjugated() * arm * HandView.itemInFist));
          expect((tip - tip2).length, lessThan(1e-6));
        }
      }
    }
  });

  test('en guardia no corrige nada', () {
    final arm = HandView.weaponArm(WeaponPose.rest);
    final fix = HandView.sleeveFix(arm);
    expect(fix.w.abs(), closeTo(1, 1e-9));
  });
}
