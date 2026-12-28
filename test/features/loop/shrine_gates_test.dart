import 'dart:math' as math;

import 'package:alas_del_reino/features/loop/domain/shrine_field.dart';
import 'package:alas_del_reino/features/scenery/domain/scenery_obstacles.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

const _sea = 12500.0;

/// Lomas suaves (hay llanos) más un rizo áspero que hace laderas.
double _hills(Vector3 d) =>
    _sea +
    25 +
    18 * math.sin(d.x * 40) * math.cos(d.z * 37) +
    6 * math.sin(d.y * 300 + d.x * 210);

/// Cerros empinados: los aros de vuelo quedan en laderas.
double _rough(Vector3 d) =>
    _sea + 60 + 45 * math.sin(d.x * 900) * math.cos(d.z * 850);

void main() {
  test('ShrineFrame coincide con la matriz del motor (no con rotated)', () {
    final rng = math.Random(3);
    for (var k = 0; k < 50; k++) {
      final up = Vector3(
        rng.nextDouble() - 0.5,
        rng.nextDouble() - 0.5,
        rng.nextDouble() - 0.5,
      )..normalize();
      final pos = up * _sea;
      final world =
          pos +
          Vector3(
            rng.nextDouble() * 40 - 20,
            rng.nextDouble() * 40 - 20,
            rng.nextDouble() * 40 - 20,
          );
      final q = Quaternion.fromTwoVectors(Vector3(0, 1, 0), up);
      final node = Matrix4.compose(pos, q, Vector3.all(1));
      final local = ShrineFrame.toLocal(world - pos, up);
      expect(node.transformed3(local).distanceTo(world), lessThan(1e-2));
      expect(
        ShrineFrame.toWorld(local, up).distanceTo(world - pos),
        lessThan(1e-3),
      );
      // Y local es arriba.
      expect(
        ShrineFrame.toWorld(Vector3(0, 1, 0), up).distanceTo(up),
        lessThan(1e-5),
      );
    }
  });

  group('ShrineGate: pasar es cruzar el anillo', () {
    final g = ShrineGate(Vector3(0, 0, 0), Vector3(1, 0, 0), 4);
    test('por el medio cuenta; por el costado o sin cruzar, no', () {
      expect(g.crossed(Vector3(-1, 0, 0), Vector3(1, 1, 0)), isTrue);
      expect(g.crossed(Vector3(-1, 3.5, 0), Vector3(0.5, 3.5, 0)), isTrue);
      expect(g.crossed(Vector3(-1, 7, 0), Vector3(1, 7, 0)), isFalse);
      expect(g.crossed(Vector3(-3, 0, 0), Vector3(-1, 0, 0)), isFalse);
      expect(g.crossed(Vector3(0, -2, 1), Vector3(0, 2, 1)), isFalse);
      // A 300 u/s (un tramo de 10 u por cuadro) también.
      expect(g.crossed(Vector3(-5, 1, 1), Vector3(5, 1, 1)), isTrue);
      // Para un lado y para el otro.
      expect(g.crossed(Vector3(1, 0, 0), Vector3(-1, 0, 0)), isTrue);
    });
  });

  group('Santuarios: llegar y ya (santuarios_y_mazmorras.md §2.1)', () {
    final home = Vector3(0.2, 1, 0.1)..normalize();
    ShrineField make(double Function(Vector3) g) =>
        ShrineField(seed: 7, seaRadius: _sea, surfaceRadius: g);
    final hills = make(_hills), rough = make(_rough);
    final all = [
      ...hills.near(home * _sea, 9000),
      ...rough.near(home * _sea, 9000),
    ];

    test('hay de sobra, sobre el suelo y de varias clases', () {
      expect(all.length, greaterThan(20));
      expect({for (final s in all) s.kind}.length, greaterThan(1));
      for (final s in hills.near(home * _sea, 9000)) {
        expect(s.position.length, closeTo(_hills(s.position.normalized()), 1));
      }
    });

    test('las cimas son lo más alto de alrededor', () {
      final tops = all.where((s) => s.kind == ShrineKind.cima);
      expect(tops, isNotEmpty);
      for (final s in tops) {
        final g = hills.near(s.position, 1).isNotEmpty ? _hills : _rough;
        final up = s.position.normalized();
        final a = up.cross(Vector3(0.3, 1, 0.2)).normalized();
        final b = up.cross(a);
        var lower = 0;
        for (var k = 0; k < 16; k++) {
          final t = k / 16 * 2 * math.pi;
          final d = (s.position + (a * math.cos(t) + b * math.sin(t)) * 140)
              .normalized();
          if (g(d) < s.position.length) lower++;
        }
        expect(lower, greaterThanOrEqualTo(12), reason: '${s.id}');
      }
    });

    test('llegar despierta: a pie, volando rápido y no de lejos', () {
      final s = all.firstWhere((s) => s.kind != ShrineKind.agua);
      final up = s.position.normalized();
      final a = up.cross(Vector3(1, 0, 0)).normalized();
      Vector3 at(double x, [double h = 0.3]) => s.position + a * x + up * h;
      expect(s.reached(at(8), at(7), _sea), isFalse);
      expect(s.reached(at(6), at(5.2), _sea), isTrue);
      // Quieto encima.
      expect(s.reached(at(0, 1), at(0, 1), _sea), isTrue);
      // En un cuadro lento pasa de largo: cuenta igual.
      expect(s.reached(at(-20), at(20), _sea), isTrue);
      expect(s.reached(at(-20, 12), at(20, 12), _sea), isFalse);
    });

    test('misma semilla, mismos santuarios', () {
      final again = make(_hills);
      for (final s in hills.near(home * _sea, 6000)) {
        final t = again.near(s.position, 1).single;
        expect(t.id, s.id);
        expect(t.kind, s.kind);
        expect(t.position, s.position);
      }
    });
  });

  group('Pedestal firme (§4.2)', () {
    final up = Vector3(0.3, 0.8, 0.5)..normalize();
    final s = Shrine(
      id: 1,
      kind: ShrineKind.llano,
      position: up * (_sea + 20),
    );
    final (a, b) = (
      up.cross(Vector3(1, 0, 0)).normalized(),
      up.cross(up.cross(Vector3(1, 0, 0))).normalized(),
    );
    Vector3 at(double x, double y, double h) =>
        s.position + a * x + b * y + up * h;

    test('arriba es un plano: misma altura en todo el disco', () {
      for (final (x, y) in [(0.0, 0.0), (2.0, 0.0), (-1.5, 1.5), (0.3, -2.4)]) {
        final dir = at(x, y, 0).normalized();
        final r = ShrinePedestal.floorAt(s, dir)!;
        final h = (dir * r - s.position).dot(up);
        expect(h, closeTo(ShrinePedestal.top, 1e-3), reason: '($x, $y)');
      }
      // Fuera del disco, nada.
      expect(ShrinePedestal.floorAt(s, at(3.5, 0, 0).normalized()), isNull);
    });

    test('quien va encima no es empujado; de costado, sí', () {
      const body = 0.15, offset = 0.12;
      final side = Obstacle(
        s.position,
        up,
        ShrinePedestal.sideRadius,
        squash: ShrinePedestal.sideTop / ShrinePedestal.sideRadius,
      );
      for (final (x, y) in [(0.0, 0.0), (2.5, 0.0), (0.0, -2.5), (1.8, 1.8)]) {
        final p = at(x, y, ShrinePedestal.top + offset);
        expect(side.push(p, body), isNull, reason: '($x, $y)');
        expect(ShrinePedestal.above(s, p), isTrue);
      }
      expect(side.push(at(2.95, 0, 0.2), body), isNotNull);
      // A su lado en el suelo no cuenta como encima.
      expect(ShrinePedestal.above(s, at(1, 0, 0.1)), isFalse);
      expect(ShrinePedestal.above(s, at(3, 0, 1.0)), isFalse);
    });
  });

  group('Santuarios de agua (§4.3)', () {
    final home = Vector3(0.1, 1, 0.3)..normalize();
    // Una isla: tierra alta al centro, costa a 1,5–4,5 km y mar hondo.
    double bed(Vector3 d) =>
        _sea + 30 - math.acos(d.dot(home).clamp(-1.0, 1.0)) * _sea * 0.02;
    double surface(Vector3 d) => math.max(bed(d), _sea);
    final field = ShrineField(
      seed: 3,
      seaRadius: _sea,
      surfaceRadius: surface,
      seabed: bed,
    );
    final water = field
        .near(home * _sea, 7000)
        .where((s) => s.kind == ShrineKind.agua)
        .toList();

    test('hay en la costa, no en el mar hondo', () {
      expect(water, isNotEmpty);
      for (final s in water) {
        final depth = _sea - s.position.length;
        expect(
          depth,
          inInclusiveRange(
            ShrineField.minDepth - 0.01,
            ShrineField.maxDepth + 0.01,
          ),
        );
      }
      // Sin fondo (seabed null), ninguno.
      final dry = ShrineField(
        seed: 3,
        seaRadius: _sea,
        surfaceRadius: surface,
      );
      expect(
        dry.near(home * _sea, 7000).where((s) => s.kind == ShrineKind.agua),
        isEmpty,
      );
    });

    test('se llega nadando por arriba o buceando, no volando alto', () {
      for (final s in water) {
        final up = s.position.normalized();
        final a = up.cross(Vector3(1, 0, 0)).normalized();
        bool pass(double h) => s.reached(up * (_sea + h) - a * 9,
            up * (_sea + h) + a * 9, _sea);
        expect(pass(-0.1), isTrue);
        expect(pass(-4), isTrue);
        expect(pass(20), isFalse);
      }
    });
  });
}
