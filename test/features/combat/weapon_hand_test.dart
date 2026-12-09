import 'package:alas_del_reino/features/combat/domain/melee.dart';
import 'package:alas_del_reino/features/combat/domain/weapon_pose.dart';
import 'package:alas_del_reino/features/player/presentation/hand_view.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// `combate.md` §4.6: la mano de la vista sigue la pose del arma (x
/// derecha, y arriba, z adelante).
void main() {
  // Hacia dónde apunta la punta del arma con la pose [w].
  Vector3 tip(WeaponPose w) =>
      Vector3(0, -1, 0)
        ..applyQuaternion(HandView.weaponArm(w) * HandView.itemInFist);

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

  test('en reposo, la guardia: punta arriba y adelante', () {
    final t = tip(WeaponPose.rest);
    expect(t.y, greaterThan(0.6));
    expect(t.z, greaterThan(0.3));
  });

  test('tendida y sin giro, la punta va al frente; el giro + a la izquierda',
      () {
    final t = tip(const WeaponPose(extend: 1));
    expect(t.z, greaterThan(0.9));
    expect(tip(const WeaponPose(extend: 1, yaw: 0.9)).x, lessThan(-0.5));
    expect(tip(const WeaponPose(extend: 1, pitch: 0.9)).y, lessThan(-0.5));
    expect(tip(const WeaponPose(roll: 1.2)).x, lessThan(-0.5));
  });

  // Dónde se ve la punta (dirección desde el ojo).
  Vector3 seen(WeaponPose w) => HandView.bladeInView(w).$2;

  test('el débil 1 barre en diagonal: de arriba a la derecha a abajo a la '
      'izquierda, de canto (§18.24)', () {
    for (var i = 0; i <= 10; i++) {
      final w = at(SwingKind.light1, MeleePhase.active, i / 10);
      // La hoja nunca de punta a la cámara ni de frente: cruza la vista.
      expect(tip(w).z, inInclusiveRange(0.05, 0.65), reason: 'paso $i');
    }
    final from = seen(at(SwingKind.light1, MeleePhase.windup, 1));
    final mid = seen(WeaponPose.swingFrame(SwingKind.light1, 0.5));
    final to = seen(at(SwingKind.light1, MeleePhase.active, 1));
    expect(from.x, greaterThan(0.25));
    expect(from.y, greaterThan(0.25));
    expect(to.x, lessThan(-0.25));
    expect(to.y, lessThan(-0.25));
    // A media pasada, la punta pasa junto a la mira.
    expect(mid.x.abs() + mid.y.abs(), lessThan(0.3));
    final a = at(SwingKind.light1, MeleePhase.windup, 1);
    final b = at(SwingKind.light1, MeleePhase.active, 1);
    expect(a.x - b.x, greaterThan(0.15), reason: 'la mano también');
  });

  test('el débil 2 vuelve: de arriba a la izquierda a abajo a la derecha', () {
    final from = seen(at(SwingKind.light2, MeleePhase.windup, 1));
    final to = seen(at(SwingKind.light2, MeleePhase.active, 1));
    expect(from.x, lessThan(-0.25));
    expect(from.y, greaterThan(0.25));
    expect(to.x, greaterThan(0.25));
    expect(to.y, lessThan(-0.1));
  });

  test('el débil 3 es una estocada: la punta al frente y la mano sale', () {
    final from = at(SwingKind.light3, MeleePhase.windup, 1);
    final to = at(SwingKind.light3, MeleePhase.active, 1);
    expect(tip(from).z, greaterThan(0.9));
    expect(tip(to).z, greaterThan(0.9));
    expect(to.z - from.z, greaterThan(0.2), reason: 'se tiende al frente');
  });

  test('al terminar el reposo vuelve a la guardia', () {
    final end = at(SwingKind.light1, MeleePhase.recover, 1);
    final g = tip(WeaponPose.rest);
    expect(tip(end).distanceTo(g), lessThan(0.15));
  });

  test('el arco: tensado atrás y al centro; al soltar, tirón adelante', () {
    final drawn = WeaponPose.bow(1);
    expect(drawn.z, lessThan(-0.05));
    expect(drawn.x, lessThan(0));
    final shot = WeaponPose.bow(0, release: 1);
    expect(shot.z, greaterThan(0.03));
    expect(WeaponPose.bow(0).z, 0);
  });
}
