import 'package:alas_del_reino/features/combat/domain/action_fight.dart';
import 'package:alas_del_reino/features/combat/domain/combat_items.dart';
import 'package:alas_del_reino/features/combat/domain/combatant.dart';
import 'package:alas_del_reino/features/combat/domain/fixed_step.dart';
import 'package:alas_del_reino/features/combat/domain/melee.dart';
import 'package:alas_del_reino/features/combat/domain/posture.dart';
import 'package:alas_del_reino/features/combat/domain/weapon_pose.dart';
import 'package:alas_del_reino/features/combat/domain/weapons.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_family.dart';
import 'package:alas_del_reino/features/player/presentation/hand_view.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// `combate.md` §17.1–17.2: espada y escudo, y mandoble.
void main() {
  const dt = CombatStep.dt;
  void hold(Melee m, double s, {bool block = false, bool attack = false}) {
    for (var i = 0; i < (s / dt).round(); i++) {
      m.step(dt, attack: attack, block: block);
    }
  }

  final shield = Weapons.of(CombatItems.espadaEscudo);
  final great = Weapons.of(CombatItems.mandoble);

  test('cada uno es de su clase y usa la izquierda', () {
    expect(shield.kind, WeaponKind.shield);
    expect(great.kind, WeaponKind.twoHand);
    expect(Weapons.of(CombatItems.espada).kind, WeaponKind.oneHand);
    expect(Weapons.of(CombatItems.arco).kind, WeaponKind.bow);
    expect(shield.kind.usesLeftHand, isTrue);
    expect(WeaponKind.oneHand.usesLeftHand, isFalse);
    expect(great.damage, greaterThan(shield.damage));
    expect(great.reach, greaterThan(shield.reach));
    expect(shield.speed, greaterThan(great.speed));
  });

  test('el escudo bloquea con la mitad de estamina y deja pasar poco', () {
    final a = Melee(shield), b = Melee(Weapons.of(CombatItems.espada));
    // Solo lo del golpe (mantener el bloqueo gasta igual con los dos).
    final spent = <double>[];
    for (final m in [a, b]) {
      hold(m, 0.4, block: true);
      final before = m.stamina.value;
      m.receive(frontal: true, weight: 1);
      spent.add(before - m.stamina.value);
    }
    final spentA = spent[0], spentB = spent[1];
    expect(spentA, closeTo(spentB * 0.5, 1e-9));
    expect(a.damageThrough(GuardResult.blocked, 20), closeTo(1, 1e-9));
  });

  test('parry: más ventana con escudo, menos con mandoble', () {
    final a = Melee(shield)..stamina.value = 100;
    hold(a, 0.2, block: true);
    expect(a.receive(frontal: true, weight: 1), GuardResult.parried);
    final b = Melee(great);
    hold(b, 0.15, block: true);
    expect(b.receive(frontal: true, weight: 1), GuardResult.blocked);
  });

  test('el mandoble gasta más por golpe y barre más ancho', () {
    final m = Melee(great);
    hold(m, 0.05, attack: true);
    hold(m, 0.05);
    expect(
      PlayerStamina.max - m.stamina.value,
      closeTo(PlayerStamina.lightCost * 1.4, 1e-9),
    );
    const p = WeaponPose(yaw: 0.9, x: 0.1);
    expect(p.withOff(0, sweep: great.sweepScale).yaw, closeTo(1.17, 1e-9));
  });

  test('el fuerte del mandoble tambalea más y viaja en la sala', () {
    final c = Combatant(
      id: 'w0',
      side: Side.wild,
      species: 1,
      seed: 1,
      level: 3,
      elements: const [CreatureElement.fire],
      maxHp: 200,
      atk: 5,
      def: 2,
      spd: 5,
      techniques: const [],
    );
    final f = ActionFight(zoneId: 1, wild: [Fighter(c)], seed: 1)
      ..firstStrikePending = false;
    f.join('a');
    const hit = PlayerHit(base: 14, heavy: true, twoHand: true);
    f.playerHit('a', 'w0', hit);
    expect(f.fighters['w0']!.stagger, closeTo(0.8, 1e-9));
    expect(PlayerHit.fromJson(hit.toJson()).twoHand, isTrue);
  });

  test('el escudo arriba queda de frente a la vista', () {
    final (arm, _, _) = HandView.guardPoses;
    final left = Quaternion.copy(arm)
      ..setValues(arm.x, -arm.y, -arm.z, arm.w);
    Vector3 face(double k) =>
        Vector3(0, 0, 1)..applyQuaternion(left * HandView.shieldInFist(k));
    expect(face(1).z, greaterThan(0.99));
    // En guardia, de tres cuartos (§18.23): girado hacia adentro.
    expect(face(0).x, greaterThan(0.2), reason: 'en guardia, hacia adentro');
    expect(face(0).z, greaterThan(0.9), reason: 'se ve el frente');
  });

  test('arco: la tensión va a la mano izquierda (§17.3)', () {
    expect(WeaponPose.bow(0.6).off, closeTo(0.6, 1e-9));
    expect(WeaponPose.bow(0).off, 0);
  });
}
