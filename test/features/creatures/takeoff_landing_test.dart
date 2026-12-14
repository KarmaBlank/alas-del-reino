import 'dart:math' as math;

import 'package:alas_del_reino/features/creatures/domain/body/creature_body.dart';
import 'package:alas_del_reino/features/creatures/domain/body/verlet_chain.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_family.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_genome.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

import 'ground_contact_test.dart' show groundAt, hills, sink, lastPart;

final _up = Vector3(0, 1, 0);

CreatureBody _make(SpeciesDef s, Vector3 at) =>
    CreatureBody(
        CreatureGenome(s, 5),
        position: at,
        ground: LocalGround.fit(at, groundAt, up: _up),
      )
      ..footQuery = groundAt
      ..groundSource = (p, reach) =>
          LocalGround.fit(p, groundAt, up: _up, reach: reach);

/// Altura del medio del lomo sobre el suelo real.
double _back(CreatureBody b) {
  final m = b.spine.point(b.spine.count ~/ 2);
  return m.y - hills(m.x, m.z);
}

/// Lo más lejos del suelo que queda un pie (u, + arriba).
double _feetGap(CreatureBody b) {
  var most = 0.0;
  for (final f in b.feet) {
    final p = f.position;
    most = math.max(most, (p.y - hills(p.x, p.z)).abs());
  }
  return most;
}

/// `criaturas.md` §4.7.1 con el vuelo de `combate.md` §18.19: despegar y
/// aterrizar sin hundirse ni quedar flotando.
void main() {
  final flyers = codexSpecies
      .where((s) => s.implemented && s.wings && s.legCount > 0)
      .toList();

  test('hay voladoras con patas', () => expect(flyers, isNotEmpty));

  for (final hz in [60.0, 15.0]) {
    test('despega, vuela sobre lomas y aterriza sana a $hz Hz', () {
      final dt = 1 / hz;
      for (final s in flyers) {
        final rnd = math.Random(s.name.hashCode);
        final start = Vector3(rnd.nextDouble() * 80, 0, rnd.nextDouble() * 80)
          ..y = 0;
        start.y = hills(start.x, start.z);
        final b = _make(s, start);
        var phase = '';
        void run(double seconds, void Function(double t) drive) {
          for (var i = 0; i < (seconds * hz).round(); i++) {
            drive(i * dt);
            b.step(dt);
            if (b.speed < 0.2 && !b.airborne) b.settleFeet();
            final d = sink(b);
            expect(
              d,
              lessThanOrEqualTo(0.02),
              reason:
                  '${s.name} $phase t=${(i * dt).toStringAsFixed(2)}: '
                  '$lastPart',
            );
          }
        }

        // Posada.
        phase = 'posada';
        run(1, (_) => b.desiredVelocity.setZero());
        final rest = _back(b);
        // Despega: arriba y adelante.
        b.airborne = true;
        phase = 'despegue';
        run(1.5, (_) => b.desiredVelocity.setValues(0, 4, 5));
        expect(_back(b), greaterThan(rest + 1), reason: '${s.name} despega');
        // Vuela rozando las lomas y baja.
        phase = 'vuelo';
        run(2, (_) => b.desiredVelocity.setValues(3, -2.5, 6));
        phase = 'rasante';
        run(3, (_) {
          final c = b.center;
          final over = c.y - hills(c.x, c.z);
          b.desiredVelocity.setValues(0, (0.8 - over) * 3, 1);
        });
        // Aterriza y se queda quieta.
        b.airborne = false;
        phase = 'aterrizaje';
        run(4, (_) => b.desiredVelocity.setZero());
        expect(_feetGap(b), lessThan(0.03), reason: '${s.name}: pies al suelo');
        final again = _make(s, b.center..y = hills(b.center.x, b.center.z));
        for (var i = 0; i < hz; i++) {
          again.step(dt);
        }
        // Ni flotando ni hundida: a la altura de pie de una posada ahí.
        // Sobre las lomas el lomo sigue al promedio de los pies, y los pies
        // de la que aterriza no caen donde los de la recién puesta: el
        // margen crece con el largo del cuerpo (los de pezuña son más
        // largos, `fauna_por_planeta.md` §6).
        expect(
          _back(b),
          closeTo(
            _back(again),
            0.05 * math.max(1, s.maxSize) + 0.04 * b.genome.spineLength,
          ),
          reason: '${s.name}: altura de pie al aterrizar',
        );
      }
    });
  }
}
