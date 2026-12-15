import 'package:alas_del_reino/features/guide/domain/combat_course.dart';
import 'package:flutter_test/flutter_test.dart';

/// Recorre el circuito con [s] como lo haría un jugador y devuelve los
/// segundos simulados (a ritmo humano: un golpe por s, el brazo cada 3 s).
double _run(CombatCourse c, CourseStyle s) {
  var t = 0.0;
  c.pick(s);
  t += 10; // caminar al armero y elegir
  var guard = 0;
  while (!c.over && guard++ < 500) {
    switch (c.step) {
      case CourseStep.pick:
        fail('no avanzó de elegir');
      case CourseStep.attack:
        c.hit(CourseHit(target: !s.melee, arrow: s == CourseStyle.bow,
            spell: s == CourseStyle.staff));
        t += s.melee ? 0.6 : 2;
      case CourseStep.heavy:
        c.hit(CourseHit(
          target: !s.melee,
          heavy: s.melee,
          arrow: s == CourseStyle.bow,
          spell: s == CourseStyle.staff,
          charge: 1,
        ));
        t += 3;
      case CourseStep.dodge:
        // A la diana del pecho; cada 3 s el brazo avisa y se esquiva.
        c.hit(CourseHit(target: true, arrow: s == CourseStyle.bow,
            spell: s == CourseStyle.staff));
        t += 1;
        c.arm(ArmOutcome.dodged);
        t += 1;
      case CourseStep.defend:
        switch (s) {
          case CourseStyle.shield:
          case CourseStyle.twoHand:
            c.arm(ArmOutcome.blocked);
            c.arm(ArmOutcome.blocked);
            c.arm(ArmOutcome.parried);
            t += 9;
          case CourseStyle.bow:
            c.hit(const CourseHit(target: true, arrow: true, distance: 9));
            t += 2;
          case CourseStyle.staff:
            c.hit(const CourseHit(target: true, spell: true, charge: 1));
            t += 2.5;
            if (!c.over && c.step == CourseStep.defend) {
              c.arm(ArmOutcome.barrier);
              t += 3;
            }
        }
      case CourseStep.bars:
        c.tick(0.25);
        t += 0.25;
    }
  }
  return t;
}

void main() {
  group('CombatCourse', () {
    for (final s in CourseStyle.values) {
      test('${s.label}: un recorrido termina en ≤ 3 min', () {
        final c = CombatCourse();
        final t = _run(c, s);
        expect(c.done, isTrue);
        expect(c.skipped, isFalse);
        expect(t, lessThanOrEqualTo(180));
      });
    }

    test('el combo cuenta con muñeco en cuerpo a cuerpo, no con la diana', () {
      final c = CombatCourse()..pick(CourseStyle.shield);
      expect(c.step, CourseStep.attack);
      for (var i = 0; i < 5; i++) {
        c.hit(const CourseHit(target: true, arrow: true));
      }
      expect(c.step, CourseStep.attack);
      c.hit(const CourseHit(target: false));
      c.hit(const CourseHit(target: false));
      expect(c.hit(const CourseHit(target: false)), isTrue);
      expect(c.step, CourseStep.heavy);
    });

    test('el fuerte pide carga ≥ 50 %; el arco, tensión a tope', () {
      final m = CombatCourse(step: CourseStep.heavy, style: CourseStyle.twoHand);
      expect(m.hit(const CourseHit(target: false, heavy: true, charge: 0.3)),
          isFalse);
      expect(m.hit(const CourseHit(target: false, heavy: true, charge: 0.5)),
          isTrue);
      final b = CombatCourse(step: CourseStep.heavy, style: CourseStyle.bow);
      expect(b.hit(const CourseHit(target: true, arrow: true, charge: 0.8)),
          isFalse);
      expect(b.hit(const CourseHit(target: true, arrow: true, charge: 1)),
          isTrue);
    });

    test('paso 4: 3 golpes a la diana y esquivar el brazo, con contador',
        () {
      final c = CombatCourse(step: CourseStep.dodge, style: CourseStyle.shield);
      expect(c.progress(), 'Diana 0/3  ·  Esquiva 0/1');
      final card = c.card();
      expect(card.title,
          'Pega 3 veces a la diana · esquiva el brazo cuando brille');
      // Esquivar solo no alcanza; si el brazo te pega, no se pierde nada.
      expect(c.arm(ArmOutcome.dodged), isFalse);
      c.arm(ArmOutcome.hit);
      expect(c.progress(), 'Diana 0/3  ·  Esquiva 1/1');
      final rev = c.revision;
      c.hit(const CourseHit(target: false)); // un muñeco de paja: no
      expect(c.revision, rev);
      c.hit(const CourseHit(target: true));
      expect(c.revision, rev + 1);
      c.hit(const CourseHit(target: true));
      expect(c.progress(), 'Diana 2/3  ·  Esquiva 1/1');
      expect(c.hit(const CourseHit(target: true)), isTrue);
      expect(c.step, CourseStep.defend);
    });

    test('paso 4 con arco: las flechas a la diana también cuentan', () {
      final c = CombatCourse(step: CourseStep.dodge, style: CourseStyle.bow);
      for (var i = 0; i < 3; i++) {
        c.hit(const CourseHit(target: true, arrow: true, distance: 5));
      }
      expect(c.step, CourseStep.dodge);
      expect(c.arm(ArmOutcome.dodged), isTrue);
      expect(c.step, CourseStep.defend);
    });

    test('cada paso tiene título, texto y teclas', () {
      for (final s in CourseStyle.values) {
        for (final st in CourseStep.values) {
          final card = CombatCourse(step: st, style: s).card();
          expect(card.title, isNotEmpty);
          expect(card.body, isNotEmpty);
          expect(card.keys, isNotEmpty);
          // Nada de la diana «del fondo»: está en el pecho del muñeco.
          expect(card.body, isNot(contains('fondo')));
        }
      }
    });

    test('el arco se defiende desde lejos: de cerca no cuenta', () {
      final c = CombatCourse(step: CourseStep.defend, style: CourseStyle.bow);
      for (var i = 0; i < 5; i++) {
        c.hit(const CourseHit(target: true, arrow: true, distance: 4));
      }
      c.arm(ArmOutcome.dodged);
      expect(c.step, CourseStep.defend);
      // Un bloqueo no le sirve al arco.
      c.arm(ArmOutcome.blocked);
      for (var i = 0; i < 3; i++) {
        c.hit(const CourseHit(target: true, arrow: true, distance: 8));
      }
      expect(c.step, CourseStep.bars);
    });

    test('la Barrera solo cuenta para el bastón', () {
      final c = CombatCourse(step: CourseStep.defend, style: CourseStyle.shield);
      c.arm(ArmOutcome.barrier);
      c.arm(ArmOutcome.barrier);
      c.arm(ArmOutcome.barrier);
      expect(c.step, CourseStep.defend);
    });

    test('F2 lo salta y ya no avanza', () {
      final c = CombatCourse()..pick(CourseStyle.shield);
      c.skip();
      expect(c.over, isTrue);
      expect(c.skipped, isTrue);
      expect(c.hit(const CourseHit(target: false)), isFalse);
    });

    group('el armero', () {
      test('durante el circuito cambiar es libre', () {
        final c = CombatCourse();
        expect(c.pick(CourseStyle.bow)?.take, isNull);
        final r = c.pick(CourseStyle.staff);
        expect(r?.give, CourseStyle.staff);
        expect(r?.take, CourseStyle.bow);
        expect(c.pick(CourseStyle.shield), isNotNull);
        expect(c.swapUsed, isFalse);
        expect(c.pick(CourseStyle.shield), isNull, reason: 'ya lo tienes');
      });

      test('después del circuito, un solo cambio', () {
        final c = CombatCourse()..pick(CourseStyle.bow);
        c.skip();
        expect(c.pick(CourseStyle.twoHand)?.take, CourseStyle.bow);
        expect(c.swapUsed, isTrue);
        expect(c.canPick(CourseStyle.bow), isFalse);
        expect(c.pick(CourseStyle.bow), isNull);
      });

      test('un guardado viejo elige uno y cambia uno', () {
        final c = CombatCourse.fromJson(null);
        expect(c.legacy, isTrue);
        expect(c.active, isFalse);
        expect(c.pick(CourseStyle.shield)?.take, isNull);
        expect(c.swapUsed, isFalse);
        expect(c.pick(CourseStyle.staff)?.take, CourseStyle.shield);
        expect(c.pick(CourseStyle.bow), isNull);
      });

      test('dos jugadores: cada uno el suyo, el armero no se agota', () {
        final a = CombatCourse()..pick(CourseStyle.bow);
        final b = CombatCourse()..pick(CourseStyle.bow);
        expect(a.style, CourseStyle.bow);
        expect(b.style, CourseStyle.bow);
      });
    });

    test('JSON de ida y vuelta', () {
      final c = CombatCourse()..pick(CourseStyle.staff);
      c.hit(const CourseHit(target: true, spell: true));
      final d = CombatCourse.fromJson(c.toJson());
      expect(d.step, CourseStep.attack);
      expect(d.style, CourseStyle.staff);
      expect(d.active, isTrue);
      final e = CombatCourse.fromJson((CombatCourse()
            ..pick(CourseStyle.bow)
            ..skip()
            ..pick(CourseStyle.shield))
          .toJson());
      expect(e.skipped, isTrue);
      expect(e.swapUsed, isTrue);
      expect(e.style, CourseStyle.shield);
    });

    test('una guía nueva sin combate no es un guardado viejo', () {
      expect(CombatCourse.fromJson(null, fresh: true).active, isTrue);
    });

    test('cada paso tiene su tarjeta', () {
      for (final s in [null, ...CourseStyle.values]) {
        for (final st in CourseStep.values) {
          final card = CombatCourse(step: st, style: s).card();
          expect(card.title, isNotEmpty);
          expect(card.keys, isNotEmpty);
        }
      }
    });
  });
}
