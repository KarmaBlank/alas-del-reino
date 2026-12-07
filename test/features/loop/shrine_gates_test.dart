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

/// Puntos del anillo de [g].
Iterable<Vector3> _ring(ShrineGate g) sync* {
  final a = g.axis.cross(Vector3(0.31, 0.77, 0.56))..normalize();
  final b = g.axis.cross(a)..normalize();
  for (var i = 0; i < 24; i++) {
    final t = i / 24 * 2 * math.pi;
    yield g.center + (a * math.cos(t) + b * math.sin(t)) * g.radius;
  }
}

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

  group('Santuarios (coop_loop.md §4.1)', () {
    final home = Vector3(0.2, 1, 0.1)..normalize();
    final hills = ShrineField(
      seed: 7,
      seaRadius: _sea,
      surfaceRadius: _hills,
      home: home,
    );
    final rough = ShrineField(
      seed: 7,
      seaRadius: _sea,
      surfaceRadius: _rough,
      home: home,
    );
    final all = [
      ...hills.near(home * _sea, 9000),
      ...rough.near(home * _sea, 9000),
    ];
    double Function(Vector3) groundOf(Shrine s) =>
        hills.near(s.position, 1).any((t) => t.id == s.id) ? _hills : _rough;

    test('siempre 3, y ninguno se mete en el suelo', () {
      expect(all.length, greaterThan(20));
      for (final s in all) {
        final ground = groundOf(s);
        expect(s.gates.length, 3);
        for (final g in s.gates) {
          final sink = s.kind == ShrineKind.tierra
              ? ShrineField.gateSink + 0.1
              : -1.0; // los de vuelo: al menos 1 u sobre el suelo
          for (final p in _ring(g)) {
            final top = ground(p.normalized());
            expect(
              p.length,
              greaterThan(top - sink),
              reason: '${s.kind} ${s.id}',
            );
          }
        }
      }
    });

    test('cerca del inicio son de tierra; hay de las dos clases', () {
      final near = hills.near(home * _sea, 2000);
      expect(near, isNotEmpty);
      for (final s in near) {
        expect(s.kind, ShrineKind.tierra);
      }
      final kinds = {for (final s in hills.near(home * _sea, 9000)) s.kind};
      expect(kinds, {ShrineKind.vuelo, ShrineKind.tierra});
    });

    test('a pie: dar la vuelta corriendo pasa las 3 puertas a tiempo', () {
      for (final s in all.where((s) => s.kind == ShrineKind.tierra)) {
        final ground = groundOf(s);
        final up = s.position.normalized();
        final c0 = s.gates[0].ground! - s.position;
        final x = (c0 - up * c0.dot(up))..normalize();
        final y = up.cross(x)..normalize();
        final lit = LanternRules(3, window: s.window);
        const speed = 4.2, dt = 1 / 60.0;
        var t = 0.0;
        Vector3? last;
        var awake = false;
        // Arranca justo antes de la primera puerta y da una vuelta.
        for (var a = -0.1; a < 2 * math.pi && !awake; t += dt) {
          a += speed * dt / ShrineField.groundRing;
          final flat =
              (x * math.cos(a) + y * math.sin(a)) * ShrineField.groundRing;
          final d = (s.position + flat).normalized();
          final p = d * (ground(d) + 0.15);
          if (last != null) {
            for (var i = 0; i < 3; i++) {
              if (s.gates[i].crossed(last, p, slack: s.slack)) {
                awake = lit.light(i, t) || awake;
              }
            }
          }
          last = p;
        }
        expect(awake, isTrue, reason: 'santuario ${s.id}');
        expect(t, lessThan(s.window));
      }
    });

    test('volando por el centro de cada aro cuenta', () {
      for (final s in all.where((s) => s.kind == ShrineKind.vuelo)) {
        for (final g in s.gates) {
          final a = g.center - g.axis * 3, b = g.center + g.axis * 3;
          expect(g.crossed(a, b, slack: s.slack), isTrue);
          // Pasando por arriba, no.
          final over = g.center.normalized() * (g.radius + 3);
          expect(g.crossed(a + over, b + over, slack: s.slack), isFalse);
        }
        expect(s.window, 8);
      }
    });

    test('misma semilla, mismos santuarios', () {
      final again = ShrineField(
        seed: 7,
        seaRadius: _sea,
        surfaceRadius: _hills,
        home: home,
      );
      for (final s in hills.near(home * _sea, 6000)) {
        final t = again.near(s.position, 1).single;
        expect(t.id, s.id);
        expect(t.kind, s.kind);
        for (var i = 0; i < 3; i++) {
          expect(t.gates[i].center, s.gates[i].center);
        }
      }
    });
  });

  group('Pedestal firme (§4.2)', () {
    final up = Vector3(0.3, 0.8, 0.5)..normalize();
    final s = Shrine(
      id: 1,
      kind: ShrineKind.tierra,
      position: up * (_sea + 20),
      gates: [],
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
      home: home,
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
        home: home,
      );
      expect(
        dry.near(home * _sea, 7000).where((s) => s.kind == ShrineKind.agua),
        isEmpty,
      );
    });

    test('los aros asoman del agua y el fondo queda debajo', () {
      for (final s in water) {
        expect(s.gates.length, 3);
        for (final g in s.gates) {
          final up = g.center.normalized();
          expect((g.center + up * g.radius).length, greaterThan(_sea + 1));
          for (final p in _ring(g)) {
            expect(p.length, greaterThan(bed(p.normalized()) + 0.9));
          }
        }
        expect(s.window, 32);
      }
    });

    test('nadando por arriba o buceando por abajo pasa a tiempo', () {
      for (final depth in [0.1, 2.6]) {
        for (final s in water) {
          final up = s.position.normalized();
          final c0 = s.gates[0].center - up * _sea;
          final x = (c0 - up * c0.dot(up))..normalize();
          final y = up.cross(x)..normalize();
          final lit = LanternRules(3, window: s.window);
          const speed = 4.2 * 0.55, dt = 1 / 30.0;
          var t = 0.0, awake = false;
          Vector3? last;
          for (var a = -0.1; a < 2 * math.pi && !awake; t += dt) {
            a += speed * dt / ShrineField.waterRing;
            final flat =
                (x * math.cos(a) + y * math.sin(a)) * ShrineField.waterRing;
            final p = (up * _sea + flat).normalized() * (_sea - depth);
            if (last != null) {
              for (var i = 0; i < 3; i++) {
                if (s.gates[i].crossed(last, p, slack: s.slack)) {
                  awake = lit.light(i, t) || awake;
                }
              }
            }
            last = p;
          }
          expect(awake, isTrue, reason: 'hondo $depth, santuario ${s.id}');
          expect(t, lessThan(s.window));
        }
      }
    });
  });
}
