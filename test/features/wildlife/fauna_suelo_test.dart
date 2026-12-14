import 'dart:math' as math;

import 'package:alas_del_reino/features/wildlife/domain/animal_agent.dart';
import 'package:alas_del_reino/features/wildlife/domain/game_animals.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// Un planeta de radio 12 500 con lomas: ondas de 3 u de alto y ~12 u de
/// largo (más empinadas que las del juego) alrededor del polo.
class _Hills implements AnimalGround {
  static const r = 12500.0;
  int calls = 0;

  /// Sin suelo mallado dentro de este casquete (NaN), si no es null.
  Vector3? hole;

  @override
  double floorRadius(Vector3 d) {
    calls++;
    if (hole != null && d.angleTo(hole!) * r < 2) return double.nan;
    final x = d.x * r, z = d.z * r;
    return r + 1.5 * math.sin(x * 0.5) * math.cos(z * 0.45) + 1.5;
  }

  @override
  bool isWater(Vector3 d) => false;
}

/// El suelo exacto en la dirección de [p].
double _floor(_Hills h, Vector3 p) {
  final saved = h.hole;
  h.hole = null;
  final f = h.floorRadius(p.normalized());
  h.hole = saved;
  return f;
}

/// Lomas que además saben el suelo de cada animal (sus pies).
class _HillsAt extends _Hills implements AnimalGroundAt {
  final List<double> feet = [];
  @override
  double floorRadiusAt(Vector3 d, double f) {
    feet.add(f);
    return floorRadius(d);
  }
}

void main() {
  test('con suelo por animal, pregunta con la altura de sus pies', () {
    final g = _HillsAt();
    final a = AnimalAgent(
      id: 6,
      def: Animals.deer,
      home: Vector3(0, _Hills.r, 0),
      size: 1,
      seed: 3,
    );
    final player = Vector3.zero();
    for (var i = 0; i < 120; i++) {
      player
        ..setFrom(a.position)
        ..addScaled(a.heading, -1.2);
      a.step(1 / 60, player, 5, g);
    }
    expect(g.feet, isNotEmpty);
    // Sus pies, cerca de la superficie (no los del viajero ni 0).
    for (final f in g.feet) {
      expect(f, closeTo(_Hills.r + 1.5, 3.1));
    }
  });

  group('suelo de la fauna (fauna_por_planeta.md §8.1)', () {
    test('huyendo por las lomas nunca queda 0,01 u bajo el suelo', () {
      for (final def in [Animals.rabbit, Animals.deer, Animals.aurochs]) {
        for (final hz in [30.0, 60.0, 144.0]) {
          final hills = _Hills();
          final g = hills;
          final home = Vector3(0, _Hills.r, 0);
          final a = AnimalAgent(id: 3, def: def, home: home, size: 1, seed: 11);
          // El jugador encima: huye y sigue huyendo 20 s.
          final player = Vector3(0.5, _Hills.r + 2, 0.3);
          var worst = 0.0, moved = 0.0;
          final last = a.position.clone();
          for (var i = 0; i < (20 * hz).round(); i++) {
            player
              ..setFrom(a.position)
              ..addScaled(a.heading, -1.2);
            a.step(1 / hz, player, 5, g);
            moved += a.position.distanceTo(last);
            last.setFrom(a.position);
            final below = _floor(hills, a.position) - a.position.length;
            if (below > worst) worst = below;
          }
          expect(moved, greaterThan(40), reason: '${def.name} huyó');
          expect(worst, lessThan(0.01), reason: '${def.name} a $hz Hz');
        }
      }
    });

    test('quieto no pregunta el suelo; moviéndose, una vez por paso', () {
      final hills = _Hills();
      final g = hills;
      final a = AnimalAgent(
        id: 4,
        def: Animals.deer,
        home: Vector3(0, _Hills.r, 0),
        size: 1,
        seed: 5,
      );
      // Huyendo: una consulta por paso (a lo sumo).
      final player = Vector3.zero();
      for (var i = 0; i < 300; i++) {
        player
          ..setFrom(a.position)
          ..addScaled(a.heading, -1.2);
        a.step(1 / 60, player, 5, g);
      }
      expect(hills.calls, lessThanOrEqualTo(301));
      // Echado a dormir lejos de todo: no pregunta más.
      player.setValues(0, -_Hills.r, 0);
      for (var i = 0; i < 60 * 60; i++) {
        a.step(1 / 60, player, 0, g, night: 1);
      }
      final before = hills.calls;
      for (var i = 0; i < 600; i++) {
        a.step(1 / 60, player, 0, g, night: 1);
      }
      expect(hills.calls - before, lessThan(10));
    });

    test('sin suelo mallado no entra: da la vuelta', () {
      final hills = _Hills();
      final g = hills;
      final home = Vector3(0, _Hills.r, 0);
      final a = AnimalAgent(
        id: 5,
        def: Animals.deer,
        home: home,
        size: 1,
        seed: 9,
      );
      // El hueco, 4 u adelante de hacia donde huye.
      final player = Vector3.zero();
      player
        ..setFrom(a.position)
        ..addScaled(a.heading, -1.2);
      a.step(1 / 60, player, 5, g);
      hills.hole = (a.position + a.heading * 4).normalized();
      for (var i = 0; i < 600; i++) {
        player
          ..setFrom(a.position)
          ..addScaled(a.heading, -1.2);
        a.step(1 / 60, player, 5, g);
        final d = a.position.normalized().angleTo(hills.hole!) * _Hills.r;
        expect(d, greaterThanOrEqualTo(1.5), reason: 'paso $i');
        expect(a.position.length.isFinite, isTrue);
      }
    });
  });
}
