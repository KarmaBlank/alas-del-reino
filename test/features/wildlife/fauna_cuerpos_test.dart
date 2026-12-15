import 'dart:math' as math;

import 'package:alas_del_reino/features/creatures/domain/body/creature_body.dart';
import 'package:alas_del_reino/features/creatures/domain/body/leg_ik.dart';
import 'package:alas_del_reino/features/creatures/domain/body_fit.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_family.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_genome.dart';
import 'package:alas_del_reino/features/wildlife/domain/fauna_bridge.dart';
import 'package:alas_del_reino/features/wildlife/domain/fauna_hitbox.dart';
import 'package:alas_del_reino/features/wildlife/domain/fauna_species.dart';
import 'package:alas_del_reino/features/wildlife/domain/game_animals.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// F3a (`fauna_por_planeta.md` §6): la fauna con el generador y la
/// animación de las criaturas.
const _kinds = [
  AnimalKind.deer,
  AnimalKind.aurochs,
  AnimalKind.sheep,
  AnimalKind.goat,
  AnimalKind.pig,
  AnimalKind.boar,
];

/// Aves de corral (paso (d)).
const _birds = [AnimalKind.hen, AnimalKind.pheasant];

CreatureBody _body(AnimalKind k) => CreatureBody(
  CreatureGenome(FaunaSpecies.of(k)!, FaunaSpecies.meshSeed),
  position: Vector3.zero(),
);

void main() {
  group('Perfil de fauna', () {
    test('cada animal de pezuña con la cruz a su altura real', () {
      for (final k in _kinds) {
        final b = _body(k);
        for (var i = 0; i < 120; i++) {
          b.step(1 / 60);
        }
        expect(b.genome.species.foot, FootStyle.hoof, reason: k.name);
        // La cruz: el lomo del pecho más su radio.
        final at = b.legAnchors.first.round();
        final top = b.spine.point(at).y + b.spine.radii[at];
        expect(
          top,
          closeTo(FaunaSpecies.withers(k), FaunaSpecies.withers(k) * 0.15),
          reason: k.name,
        );
      }
    });

    test('fuera del Códice y una especie fija por animal', () {
      for (final k in _kinds) {
        final s = FaunaSpecies.of(k)!;
        expect(s.number, greaterThanOrEqualTo(FaunaSpecies.firstNumber));
        expect(identical(FaunaSpecies.of(k), s), isTrue);
      }
      expect(FaunaSpecies.of(AnimalKind.crab), isNull);
    });

    test('la pata de pezuña tiene caña y el cerdo es pesado', () {
      final b = _body(AnimalKind.deer);
      expect(b.joints.where((j) => j.kind == JointKind.cannon).length, 4);
      expect(
        BodyFit.heaviness(FaunaSpecies.of(AnimalKind.pig)!),
        greaterThan(BodyFit.heaviness(FaunaSpecies.of(AnimalKind.deer)!)),
      );
    });
  });

  group('Oveja esquilada', () {
    test('mismo tamaño y esqueleto, sin lana; los demás no cambian', () {
      final wool = FaunaSpecies.of(AnimalKind.sheep)!;
      final shorn = FaunaSpecies.shornOf(AnimalKind.sheep)!;
      expect(wool.coat, CoatStyle.wool);
      expect(shorn.coat, CoatStyle.short);
      expect(shorn.minSize, wool.minSize);
      final a = CreatureBody(CreatureGenome(wool, 1), position: Vector3.zero());
      final b = CreatureBody(
        CreatureGenome(shorn, 1),
        position: Vector3.zero(),
      );
      expect(b.joints.length, a.joints.length);
      expect(b.frames.length, a.frames.length);
      expect(
        identical(FaunaSpecies.shornOf(AnimalKind.deer), FaunaSpecies.of(AnimalKind.deer)),
        isTrue,
      );
    });
  });

  group('Caja de golpe', () {
    test('cubre cabeza, cruz, grupa y pezuñas; no el aire sobre el lomo', () {
      for (final k in [..._kinds, ..._birds]) {
        final b = _body(k);
        for (var i = 0; i < 120; i++) {
          b.step(1 / 60);
        }
        final s = FaunaHitbox.of(b);
        final f = b.frames;
        final head = Vector3(f[0], f[1], f[2]);
        final n = b.spine.count;
        final rump = b.spine.point(n - 1);
        final withers = b.spine.point(b.legAnchors.first.round());
        expect(FaunaHitbox.distance(s, head), lessThan(0), reason: k.name);
        expect(FaunaHitbox.distance(s, rump), lessThan(0), reason: k.name);
        expect(FaunaHitbox.distance(s, withers), lessThan(0), reason: k.name);
        for (final foot in b.feet) {
          // Un poco sobre el suelo: la caña o el dedo.
          final p = foot.planted + Vector3(0, b.genome.legLength * 0.15, 0);
          expect(FaunaHitbox.distance(s, p), lessThan(0), reason: k.name);
        }
        final above =
            withers + Vector3(0, b.spine.radii.reduce(math.max) * 2.5, 0);
        expect(FaunaHitbox.distance(s, above), greaterThan(0), reason: k.name);
      }
    });
  });

  group('Aves de corral', () {
    test('bípedas, pata de ave de tres huesos y el lomo a su altura', () {
      for (final k in _birds) {
        final b = _body(k);
        for (var i = 0; i < 120; i++) {
          b.step(1 / 60);
        }
        expect(b.genome.species.plan, BodyPlan.biped, reason: k.name);
        expect(b.taloned, isTrue, reason: k.name);
        expect(b.feet.length, 2, reason: k.name);
        expect(
          b.joints.where((j) => j.kind == JointKind.cannon).length,
          2,
          reason: k.name,
        );
        final at = b.legAnchors.first.round();
        final top = b.spine.point(at).y + b.spine.radii[at];
        expect(
          top,
          closeTo(FaunaSpecies.withers(k), FaunaSpecies.withers(k) * 0.2),
          reason: k.name,
        );
        // El cuello sube: la cabeza más alta que el lomo.
        expect(b.neckLift, greaterThan(0), reason: k.name);
      }
    });

    test('al caminar alterna los pies: nunca los dos en el aire', () {
      for (final k in _birds) {
        final b = _body(k);
        final g = b.genome;
        var both = 0, steps = 0;
        for (var i = 0; i < 600; i++) {
          b.desiredVelocity.setValues(0, 0, 0.5 * g.legLength);
          b.step(1 / 60);
          if (i < 60) continue;
          if (b.feet.every((f) => f.swinging)) both++;
          steps++;
        }
        expect(both / steps, lessThan(0.05), reason: k.name);
      }
    });
  });

  group('Marchas', () {
    test('los pies apoyados no patinan', () {
      for (final k in [..._kinds, ..._birds]) {
        final b = _body(k);
        final g = b.genome;
        // Paso, trote y galope: en largos de pata por segundo (leg_ik).
        for (final v in [0.5, 1.3, 2.4]) {
          final was = [for (final f in b.feet) f.planted.clone()];
          final wasSwing = [for (final f in b.feet) f.swinging];
          var worst = 0.0;
          for (var i = 0; i < 240; i++) {
            b.desiredVelocity.setValues(0, 0, v * g.legLength);
            b.step(1 / 60);
            for (var l = 0; l < b.feet.length; l++) {
              final f = b.feet[l];
              if (!f.swinging && !wasSwing[l]) {
                worst = math.max(worst, f.planted.distanceTo(was[l]));
              }
              was[l].setFrom(f.planted);
              wasSwing[l] = f.swinging;
            }
          }
          expect(worst, lessThan(1e-6), reason: '${k.name} a $v');
        }
      }
    });

    test('al trote las diagonales van juntas y los pares de lado, no', () {
      final b = _body(AnimalKind.deer);
      final g = b.genome;
      var together = 0, sides = 0, n = 0;
      for (var i = 0; i < 600; i++) {
        b.desiredVelocity.setValues(0, 0, 1.3 * g.legLength);
        b.step(1 / 60);
        if (i < 240 || b.gait != Gait.trot) continue;
        final s = [for (final f in b.feet) f.swinging];
        n++;
        // 0 y 1 manos (izq., der.); 2 y 3 patas (izq., der.).
        if (s[0] == s[3] && s[1] == s[2]) together++;
        if (s[0] && s[2]) sides++;
      }
      expect(n, greaterThan(60), reason: 'llega al trote');
      expect(together / n, greaterThan(0.7));
      expect(sides / n, lessThan(0.15));
    });
  });

  group('Puente cerebro → cuerpo', () {
    test('el cuerpo sigue al animal en una vuelta sin quedarse atrás', () {
      final b = _body(AnimalKind.deer);
      final a = FaunaInput(1, AnimalKind.deer);
      // El planeta: el suelo lejos, arriba el +Y (el cuerpo de prueba
      // tiene suelo plano en y = 0).
      const r = 1.5;
      var worst = 0.0;
      for (var i = 0; i < 600; i++) {
        final t = i / 60 * 0.4;
        a
          ..position.setValues(math.sin(t) * r, 0, math.cos(t) * r)
          ..heading.setValues(math.cos(t), 0, -math.sin(t))
          ..speed = 0.4 * r;
        FaunaBridge.drive(a, b);
        b.step(1 / 60);
        if (i > 120) {
          final c = b.center..y = 0;
          worst = math.max(worst, c.distanceTo(a.position));
        }
      }
      expect(worst, lessThan(0.15));
    });

    // `criaturas.md` §5.2.4 (0.5.4: «se van teletransportando paso a
    // paso»): arranca mirando al jugador y huye hacia atrás a 5 u/s.
    for (final k in [..._kinds, ..._birds]) {
      test('${k.name} huye corriendo de frente, sin saltos', () {
        final b = _body(k);
        final a = FaunaInput(1, k);
        final away = Vector3(0, 0, -1);
        var snaps = 0;
        var top = 0.0;
        var before = b.center.clone();
        for (var i = 0; i < 240; i++) {
          final t = i / 60;
          final speed = math.min(5.0, 5 * t / 0.25);
          a
            ..heading.setFrom(away)
            ..speed = speed
            ..position.setFrom(away * (5 * math.max(0, t - 0.12)));
          FaunaBridge.drive(a, b);
          b.step(1 / 60);
          final c = b.center..y = 0;
          final jump = c.distanceTo(before..y = 0);
          if (jump > 0.5) snaps++;
          before = c.clone();
          if (i > 120) {
            top = math.max(top, b.velocity.length);
            // De frente: el cuerpo mira hacia donde corre.
            expect(b.forward.dot(away), greaterThan(0.8),
                reason: 'cuadro $i');
          }
        }
        expect(snaps, lessThanOrEqualTo(1), reason: 'saltos del cuerpo');
        expect(top, greaterThan(3.5), reason: 'nunca llega a correr');
      });
    }

    test('come, duerme y al morir cae de lado', () {
      expect(
        FaunaBridge.gestureOf(dead: false, sleep: 0, speed: 0, headDown: 1),
        BodyGesture.eat,
      );
      expect(
        FaunaBridge.gestureOf(dead: false, sleep: 1, speed: 0, headDown: 0),
        BodyGesture.sleep,
      );
      expect(
        FaunaBridge.gestureOf(dead: true, sleep: 0, speed: 0, headDown: 0),
        BodyGesture.die,
      );
      expect(
        FaunaBridge.gestureOf(dead: false, sleep: 0, speed: 1, headDown: 1),
        BodyGesture.stand,
      );
      // Muerto: el lomo queda de costado (el «arriba» del pecho casi
      // horizontal) y el cuerpo, junto al suelo.
      for (final k in [..._kinds, ..._birds]) {
        final b = _body(k);
        for (var i = 0; i < 60; i++) {
          b.step(1 / 60);
        }
        b.gesture = BodyGesture.die;
        for (var i = 0; i < 120; i++) {
          b.step(1 / 60);
        }
        final f = b.frames;
        final m = b.legAnchors.first.round();
        final chestUp = Vector3(f[m * 12 + 6], f[m * 12 + 7], f[m * 12 + 8])
          ..normalize();
        expect(chestUp.y.abs(), lessThan(0.35), reason: k.name);
        final y = f[m * 12 + 1];
        var r = 0.0;
        for (final x in b.spine.radii) {
          r = math.max(r, x);
        }
        expect(y, lessThan(r * 2.2), reason: k.name);
        // Los pies no quedan bajo el suelo.
        for (var j = 0; j < b.joints.length; j++) {
          expect(f[j * 12 + 1], greaterThan(-r * 0.5), reason: k.name);
        }
      }
    });
  });
}
