import 'dart:math' as math;

import 'package:alas_del_reino/features/creatures/domain/body/creature_body.dart';
import 'package:alas_del_reino/features/creatures/domain/body/verlet_chain.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_family.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_genome.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

const _dt = 1 / 60;

/// Altura del lomo (eslabón del medio) sobre el suelo.
double _back(CreatureBody b) {
  final m = b.spine.point(b.spine.count ~/ 2);
  return b.ground.heightOf(m.x, m.y, m.z);
}

/// Lo más que cuelgan los pies bajo el lomo, en lo dibujado (u).
double _hang(CreatureBody b) {
  final back = _back(b) + b.lift;
  var most = 0.0;
  for (final f in b.feet) {
    final p = f.position;
    most = math.max(most, back - (b.ground.heightOf(p.x, p.y, p.z) + b.lift));
  }
  return most;
}

/// Salto procedural en todas (`criaturas.md` §4.3.2): empuja con las
/// traseras, recoge las patas en el aire, las estira al caer y el cuerpo
/// carga el peso al aterrizar.
void main() {
  final legged = [
    for (final s in codexSpecies)
      if (s.implemented &&
          s.legCount >= 2 &&
          s.plan != BodyPlan.bird &&
          !s.aquatic)
        s,
  ];

  test('hay de patas', () => expect(legged, isNotEmpty));

  for (final run in [false, true]) {
    test('salta ${run ? 'corriendo' : 'quieta'}: impulso, patas recogidas, '
        'aterriza con peso', () {
      for (final s in legged) {
        final g = CreatureGenome(s, 2);
        final b = CreatureBody(
          g,
          position: Vector3.zero(),
          ground: LocalGround(),
        );
        final speed = run ? 2.5 * g.legLength : 0.0;
        void drive() {
          b.desiredVelocity.setValues(0, 0, speed);
          b.lookTarget = b.headPosition + Vector3(0, 0, 5);
        }

        for (var i = 0; i < 90; i++) {
          drive();
          b.step(_dt);
        }
        final standHang = _hang(b);
        final standBack = _back(b);
        // Un salto de 0,7 s, tan alto como media pata.
        const air = 0.7;
        final top = 0.5 * g.legLength;
        var pushOk = true, tuck = -double.infinity, lowest = double.infinity;
        for (var i = 0; i < (air / _dt).round() + 60; i++) {
          final t = i * _dt;
          b.lift = t < air ? 4 * top * (t / air) * (1 - t / air) : 0;
          drive();
          b.step(_dt);
          for (final x in b.frames) {
            expect(x.isFinite, isTrue, reason: s.name);
          }
          if (b.leaping && t < CreatureBody.pushTime * 0.8) {
            // Empuja: una trasera sigue en el suelo (en lo dibujado).
            final f = b.feet.last.position;
            final h = b.ground.heightOf(f.x, f.y, f.z) + b.lift;
            if (h.abs() > 0.02 * g.size + 0.005) pushOk = false;
          }
          if (t > 0.2 && t < 0.35) {
            // Recogidas: cada pie sube respecto de su pose de pie (de pie,
            // a ras del suelo; colgando como antes, igual).
            var least = double.infinity;
            for (final f in b.feet) {
              final p = f.position;
              least = math.min(least, b.ground.heightOf(p.x, p.y, p.z));
            }
            tuck = math.max(tuck, least);
          }
          if (t > air) lowest = math.min(lowest, _back(b));
        }
        expect(pushOk, isTrue, reason: '${s.name}: impulso');
        // Subiendo, las patas recogidas: cuelgan menos que de pie.
        expect(
          tuck,
          greaterThan(0.15 * standHang),
          reason: '${s.name}: recoge',
        );
        // Aterriza: el lomo baja un poco y los pies quedan en el suelo. Las
        // de vientre a ras (comadrejas, lagartos) no tienen dónde bajar.
        final belly = b.spine.radii[b.spine.count ~/ 2];
        if (standBack > 1.6 * belly) {
          expect(
            lowest,
            lessThan(standBack - 0.05 * standHang),
            reason: '${s.name}: carga el peso',
          );
        }
        expect(b.leaping, isFalse);
        // Las apoyadas, en el suelo (corriendo, alguna va en su paso).
        for (final f in b.feet.where((f) => !f.swinging)) {
          final p = f.position;
          expect(
            b.ground.heightOf(p.x, p.y, p.z).abs(),
            lessThan(0.03 * g.size + 0.01),
            reason: '${s.name}: pies al suelo',
          );
        }
      }
    });
  }

  // Salto alto como el del juego (~2 patas, 0,9 s): el lomo no se empina.
  // Antes la cabeza subía con las patas recogidas y el cuerpo se paraba
  // como un canguro (hasta 69° el Ciervo de cedro).
  for (final run in [false, true]) {
    test(
      'salta alto ${run ? 'corriendo' : 'quieta'}: el lomo no se empina',
      () {
        for (final s in legged) {
          final g = CreatureGenome(s, 2);
          final b = CreatureBody(
            g,
            position: Vector3.zero(),
            ground: LocalGround(),
          );
          final speed = run ? 2.5 * g.legLength : 0.0;
          void drive() {
            b.desiredVelocity.setValues(0, 0, speed);
            b.lookTarget = b.headPosition + Vector3(0, 0, 5);
          }

          // Inclinación de la cabeza a la cola respecto del suelo (°).
          double pitch() {
            final d = b.spine.point(0) - b.spine.point(b.spine.count - 1);
            return math.atan2(d.y, math.sqrt(d.x * d.x + d.z * d.z)) *
                180 /
                math.pi;
          }

          for (var i = 0; i < 120; i++) {
            drive();
            b.step(_dt);
          }
          final rest = pitch();
          const air = 0.9;
          final top = 2 * g.legLength;
          var worst = 0.0;
          for (var i = 0; i < (air / _dt).round() + 60; i++) {
            final t = i * _dt;
            b.lift = t < air ? 4 * top * (t / air) * (1 - t / air) : 0;
            drive();
            b.step(_dt);
            worst = math.max(worst, (pitch() - rest).abs());
          }
          // Las monturas, casi planas; las chicas de columna corta exageran
          // cualquier diferencia de altura.
          final mount =
              s.mount == MountKind.land || s.mount == MountKind.amphibious;
          expect(worst, lessThan(mount ? 12 : 20), reason: s.name);
        }
      },
    );
  }
}
