import 'dart:math' as math;

import 'package:alas_del_reino/features/combat/domain/combat_items.dart';
import 'package:alas_del_reino/features/combat/domain/hit_parts.dart';
import 'package:alas_del_reino/features/combat/domain/melee.dart';
import 'package:alas_del_reino/features/combat/domain/real_blade.dart';
import 'package:alas_del_reino/features/combat/domain/weapon_pose.dart';
import 'package:alas_del_reino/features/combat/domain/weapons.dart';
import 'package:alas_del_reino/features/player/domain/traveler_body.dart';
import 'package:alas_del_reino/features/player/presentation/hand_view.dart';
import 'package:alas_del_reino/features/resources/data/resource_meshes.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// `golpes_reales.md` §3: pega la hoja que se ve, con un paso corto.
void main() {
  const melees = [
    CombatItems.espada,
    CombatItems.espadaEscudo,
    CombatItems.mandoble,
    CombatItems.lanza,
    CombatItems.maza,
  ];

  test('el largo de cada arma es el de su malla en la mano', () {
    for (final id in [...melees, CombatItems.baston, CombatItems.varita]) {
      final p = ResourceMeshes.held(id)!.positions;
      var low = 0.0;
      for (var i = 1; i < p.length; i += 3) {
        low = math.min(low, p[i].toDouble());
      }
      final seen = -low *
          TravelerBody.scale *
          HandView.handScale *
          HandView.viewItemScale.y;
      expect(RealBlade.length(id), closeTo(seen, 0.02), reason: id);
    }
  });

  /// Un tajo de [k] contra un cuerpo cuyo frente está a [front] u, con el
  /// paso corto de por medio, a [hz] pasos por segundo.
  ({double gap, double step})? hit(
      WeaponProfile w, SwingKind k, double front, double hz) {
    const r = 0.35;
    final long = RealBlade.length(w.id);
    final m = Melee(w)
      ..swing = k
      ..phase = MeleePhase.active;
    final body = <PartSphere>[
      (part: BodyPart.torso, center: Vector3(0, -0.12, front + r), radius: r),
    ];
    final whole = m.phaseDuration;
    final step = SwingStep.need(
      blade: [
        for (var i = 0; i <= 6; i++)
          HandView.bladeInEye(WeaponPose.of(m..t = whole * i / 6), long),
      ],
      dir: Vector3(0, 0, 1),
      parts: body,
      most: SwingStep.most(w),
    );
    if (step == null) return null;
    final at = Vector3(0, 0, step);
    (Vector3, Vector3) blade(double t) {
      m.t = t;
      final (a, b) = HandView.bladeInEye(WeaponPose.of(m), long);
      return (a + at, b + at);
    }

    var (a0, b0) = blade(0);
    for (var t = 1 / hz; t < whole + 1 / hz; t += 1 / hz) {
      final (a1, b1) = blade(math.min(t, whole));
      final got = RealBlade.sweep(a0: a0, b0: b0, a1: a1, b1: b1, parts: body);
      if (got != null) {
        return (gap: got.at.distanceTo(body.first.center) - r, step: step);
      }
      a0 = a1;
      b0 = b1;
    }
    return null;
  }

  test('en el alcance, todo golpe toca el cuerpo con la hoja que se ve', () {
    for (final id in melees) {
      final w = Weapons.of(id);
      for (final k in SwingKind.values) {
        for (final front in [0.35, 0.6, 0.9, 1.05]) {
          for (final hz in [60.0, 120.0]) {
            final h = hit(w, k, front, hz);
            expect(h, isNotNull, reason: '$id $k a $front u, $hz Hz');
            expect(h!.gap, lessThanOrEqualTo(0.03), reason: '$id $k $front');
            expect(h.step, lessThanOrEqualTo(SwingStep.most(w)));
          }
        }
      }
    }
  });

  test('más allá no hay golpe ni paso', () {
    for (final id in melees) {
      expect(hit(Weapons.of(id), SwingKind.light1, 3, 120), isNull);
    }
  });

  test('a un costado no se avanza', () {
    final w = Weapons.of(CombatItems.espada);
    final m = Melee(w)..phase = MeleePhase.active;
    final step = SwingStep.need(
      blade: [
        for (var i = 0; i <= 6; i++)
          HandView.bladeInEye(
            WeaponPose.of(m..t = m.phaseDuration * i / 6),
            RealBlade.length(w.id),
          ),
      ],
      dir: Vector3(0, 0, 1),
      parts: [
        (part: BodyPart.torso, center: Vector3(1.2, 0, 1), radius: 0.35),
      ],
      most: SwingStep.most(w),
    );
    expect(step, isNull);
  });
}
