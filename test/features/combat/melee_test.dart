import 'package:alas_del_reino/features/combat/domain/combat_items.dart';
import 'package:alas_del_reino/features/combat/domain/fixed_step.dart';
import 'package:alas_del_reino/features/combat/domain/melee.dart';
import 'package:alas_del_reino/features/combat/domain/posture.dart';
import 'package:alas_del_reino/features/combat/domain/weapon_pose.dart';
import 'package:alas_del_reino/features/combat/domain/weapons.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

const dt = CombatStep.dt;

/// Corre [m] [seconds] con los botones dados; junta los golpes.
List<MeleeStrike> run(
  Melee m,
  double seconds, {
  bool attack = false,
  bool block = false,
}) {
  final out = <MeleeStrike>[];
  final n = (seconds / dt).round();
  for (var i = 0; i < n; i++) {
    final s = m.step(dt, attack: attack, block: block);
    if (s != null) out.add(s);
  }
  return out;
}

/// Un clic corto (0,05 s apretado y se suelta).
List<MeleeStrike> click(Melee m) => [
  ...run(m, 0.05, attack: true),
  ...run(m, dt),
];

void main() {
  group('paso fijo', () {
    test('reparte el tiempo en pasos iguales', () {
      final s = CombatStep();
      var n = 0;
      for (var i = 0; i < 30; i++) {
        n += s.take(1 / 30);
      }
      expect(n, closeTo(60, 1));
    });

    test('el mismo combo da lo mismo a 30 y a 144 FPS', () {
      List<SwingKind> play(double frame) {
        final m = Melee(Weapons.of(CombatItems.espada));
        final step = CombatStep();
        final out = <SwingKind>[];
        var t = 0.0;
        while (t < 1.6) {
          final held = (t % 0.3) < 0.05;
          for (var i = step.take(frame); i > 0; i--) {
            final s = m.step(dt, attack: held, block: false);
            if (s != null) out.add(s.kind);
          }
          t += frame;
        }
        return out;
      }

      expect(play(1 / 30), play(1 / 144));
    });
  });

  group('combo débil (§4.2)', () {
    test('tres golpes encolados: 1, 2 y 3', () {
      final m = Melee(Weapons.of(CombatItems.espada));
      final hits = <MeleeStrike>[];
      hits.addAll(click(m));
      hits.addAll(run(m, 0.1));
      hits.addAll(click(m)); // encola durante el golpe o el reposo
      hits.addAll(run(m, 0.3));
      hits.addAll(click(m));
      hits.addAll(run(m, 1.0));
      expect(hits.map((h) => h.kind), [
        SwingKind.light1,
        SwingKind.light2,
        SwingKind.light3,
      ]);
      expect(hits.last.damageMult, 1.4);
      expect(hits.last.poiseMult, 1.6);
    });

    test('sin clic en 0,45 s vuelve al golpe 1', () {
      final m = Melee();
      final first = [...click(m), ...run(m, 1.0)];
      final again = [...click(m), ...run(m, 0.5)];
      expect(first.single.kind, SwingKind.light1);
      expect(again.single.kind, SwingKind.light1);
    });

    test('un arma lenta tarda más en cortar', () {
      double timeToStrike(String id) {
        final m = Melee(Weapons.of(id));
        m.step(dt, attack: true, block: false);
        var t = 0.0;
        while (m.step(dt, attack: false, block: false) == null) {
          t += dt;
          if (t > 2) break;
        }
        return t;
      }

      expect(timeToStrike(CombatItems.maza),
          greaterThan(timeToStrike(CombatItems.espada)));
    });
  });

  group('golpe fuerte (§4.3)', () {
    test('mantener carga y soltar da un fuerte', () {
      final m = Melee(Weapons.of(CombatItems.espada));
      run(m, 0.5, attack: true);
      expect(m.phase, MeleePhase.charging);
      expect(m.moveFactor, 0.6);
      final hits = [...run(m, dt), ...run(m, 1)];
      expect(hits.single.kind, SwingKind.heavy);
      expect(hits.single.damageMult, greaterThan(2.2));
      expect(hits.single.poiseMult, 3);
    });

    test('a tope (0,9 s) hace +50 %', () {
      final m = Melee();
      run(m, 1.0, attack: true);
      final hits = [...run(m, dt), ...run(m, 1)];
      expect(hits.single.charge, 1);
      expect(hits.single.damageMult, closeTo(3.3, 1e-9));
    });

    test('menos de 0,28 s es un débil', () {
      final m = Melee();
      final hits = [...run(m, 0.2, attack: true), ...run(m, 1)];
      expect(hits.single.kind, SwingKind.light1);
    });
  });

  group('bloqueo y parry (§4.4)', () {
    test('parry en los primeros 0,18 s', () {
      final m = Melee(Weapons.of(CombatItems.espada));
      run(m, 0.1, block: true);
      expect(m.receive(frontal: true, weight: 1), GuardResult.parried);
    });

    test('más tarde es bloqueo y deja pasar el % del arma', () {
      final m = Melee(Weapons.of(CombatItems.espada));
      run(m, 0.4, block: true);
      final r = m.receive(frontal: true, weight: 1);
      expect(r, GuardResult.blocked);
      expect(m.damageThrough(r, 10), closeTo(2, 1e-9));
      // Mantener el bloqueo también gasta (3/s, §4.1).
      expect(
        m.stamina.value,
        closeTo(
          PlayerStamina.max -
              PlayerStamina.blockCost -
              PlayerStamina.blockHold * 0.4,
          0.1,
        ),
      );
    });

    test('por la espalda no se bloquea', () {
      final m = Melee();
      run(m, 0.4, block: true);
      expect(m.receive(frontal: false, weight: 1), GuardResult.hit);
      expect(m.phase, MeleePhase.staggered);
    });

    test('spamear el bloqueo no da ventana de parry', () {
      final m = Melee();
      run(m, 0.1, block: true);
      run(m, 0.1); // suelta
      run(m, 0.05, block: true); // vuelve antes de 0,35 s
      expect(m.receive(frontal: true, weight: 1), GuardResult.blocked);
    });

    test('sin estamina, un golpe bloqueado rompe la guardia', () {
      final m = Melee();
      run(m, 0.4, block: true);
      GuardResult? last;
      for (var i = 0; i < 12; i++) {
        last = m.receive(frontal: true, weight: 1);
        if (last == GuardResult.guardBroken) break;
      }
      expect(last, GuardResult.guardBroken);
      expect(m.guardBroken, isTrue);
      // Con la guardia rota no se bloquea.
      run(m, 0.3, block: true);
      expect(m.phase, MeleePhase.staggered);
    });
  });

  test('la esquiva corta el reposo y la carga, no el golpe (§17.8)', () {
    final m = Melee(Weapons.of(CombatItems.espada));
    run(m, 0.02, attack: true);
    run(m, 0.02);
    while (m.phase != MeleePhase.recover) {
      m.step(CombatStep.dt, attack: false, block: false);
    }
    m.dodged();
    expect(m.phase, MeleePhase.idle);
    final h = Melee(Weapons.of(CombatItems.espada));
    run(h, 0.02, attack: true);
    run(h, 0.02);
    expect(h.phase, MeleePhase.windup);
    h.dodged();
    expect(h.phase, MeleePhase.windup, reason: 'la preparación no se corta');
  });

  group('estamina (§4.1)', () {
    test('atacar, cargar y esquivar la gastan; vuelve sola', () {
      final m = Melee(Weapons.of(CombatItems.espada));
      run(m, 0.05, attack: true);
      run(m, 0.05);
      expect(m.stamina.value, PlayerStamina.max - PlayerStamina.lightCost);
      m.dodged();
      expect(
        m.stamina.value,
        PlayerStamina.max - PlayerStamina.lightCost - PlayerStamina.dodgeCost,
      );
      run(m, 3);
      expect(m.stamina.value, PlayerStamina.max);
    });

    test('la estocada cuesta más y el fuerte según la carga', () {
      expect(PlayerStamina.thrustCost, greaterThan(PlayerStamina.lightCost));
      expect(PlayerStamina.heavyCost(0), PlayerStamina.heavyBase);
      expect(PlayerStamina.heavyCost(1), closeTo(24, 1e-9));
    });

    test('cargar el fuerte gasta mientras; agotado sale con lo que tenía', () {
      final m = Melee(Weapons.of(CombatItems.espada));
      run(m, 0.6, attack: true);
      expect(m.phase, MeleePhase.charging);
      expect(m.stamina.value, lessThan(PlayerStamina.max - 2));
      m.stamina.value = 0.5;
      run(m, 0.1, attack: true);
      expect(m.phase, isNot(MeleePhase.charging));
      expect(m.charge, greaterThan(0));
    });

    test('mantener el bloqueo baja la estamina y no la recupera', () {
      final m = Melee(Weapons.of(CombatItems.espada));
      m.stamina.spend(50);
      run(m, 2, block: true);
      expect(m.stamina.value, lessThan(50));
      expect(m.stamina.value, closeTo(50 - PlayerStamina.blockHold * 2, 0.1));
    });

    test('agotado camina al 70 %', () {
      final m = Melee(Weapons.of(CombatItems.espada));
      m.stamina.spend(PlayerStamina.max);
      expect(m.moveFactor, closeTo(PlayerStamina.exhaustedWalk, 1e-9));
    });

    test('agotado no ataca ni esquiva hasta volver a 30', () {
      final m = Melee(Weapons.of(CombatItems.espada));
      m.stamina.spend(PlayerStamina.max);
      expect(m.stamina.exhausted, isTrue);
      expect(m.canDodge, isFalse);
      run(m, 0.05, attack: true);
      run(m, 0.05);
      expect(m.phase, MeleePhase.idle, reason: 'no sale el golpe');
      run(m, 0.7 + 0.9); // espera y recupera ~31
      expect(m.stamina.exhausted, isFalse);
      expect(m.canDodge, isTrue);
    });

    test('con lo que quede, el golpe sale', () {
      final m = Melee(Weapons.of(CombatItems.espada));
      m.stamina.spend(PlayerStamina.max - 4);
      run(m, 0.05, attack: true);
      run(m, 0.05);
      expect(m.phase, isNot(MeleePhase.idle));
      expect(m.stamina.value, 0);
      expect(m.stamina.exhausted, isTrue);
    });

    test('el parry la devuelve', () {
      final s = PlayerStamina()..spend(50);
      s.parry();
      expect(s.value, 50 + PlayerStamina.parryRefund);
    });
  });

  group('postura de la salvaje (§4.1)', () {
    test('se quiebra al llenarse y el tope sube', () {
      final w = WildPosture(4);
      final max0 = w.max;
      expect(w.add(max0 - 1), isFalse);
      expect(w.add(2), isTrue);
      expect(w.value, 0);
      expect(w.max, closeTo(max0 * 1.25, 1e-9));
    });
  });

  group('armas (§4.5)', () {
    test('cualquier cosa en la mano tiene perfil', () {
      expect(Weapons.of(null).id, '');
      expect(Weapons.of('baya').damage, 3);
      expect(Weapons.of('hacha_piedra').choppingTool, isTrue);
      expect(Weapons.of(CombatItems.arco).isBow, isTrue);
    });

    test('arco del golpe: alcance y cono', () {
      final w = Weapons.of(CombatItems.espada);
      final eye = Vector3.zero(), look = Vector3(0, 0, 1);
      expect(Weapons.inArc(w, eye, look, Vector3(0, 0, 2), 0.4), isTrue);
      expect(Weapons.inArc(w, eye, look, Vector3(0, 0, 3), 0.4), isFalse);
      expect(Weapons.inArc(w, eye, look, Vector3(0, 0, -1.5), 0.4), isFalse);
      final spear = Weapons.of(CombatItems.lanza);
      expect(Weapons.inArc(spear, eye, look, Vector3(1.5, 0, 1.2), 0.3), isFalse);
    });
  });

  group('pose procedural (§4.6)', () {
    test('cambia con la fase y vuelve a reposo', () {
      final m = Melee();
      expect(WeaponPose.of(m).yaw, 0);
      m.step(dt, attack: true, block: false);
      m.step(dt, attack: false, block: false);
      run(m, 0.06);
      expect(WeaponPose.of(m).yaw, isNot(0));
      run(m, 1);
      expect(WeaponPose.of(m).yaw, 0);
    });
  });
}
