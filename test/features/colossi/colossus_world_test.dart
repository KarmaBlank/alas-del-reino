import 'dart:math' as math;

import 'package:alas_del_reino/features/colossi/data/colossus_mesh.dart';
import 'package:alas_del_reino/features/colossi/domain/colossus_collider.dart';
import 'package:alas_del_reino/features/colossi/domain/colossus_kinds.dart';
import 'package:alas_del_reino/features/colossi/domain/colossus_pathfinder.dart';
import 'package:alas_del_reino/features/colossi/domain/colossus_plan.dart';
import 'package:alas_del_reino/features/colossi/domain/colossus_steer.dart';
import 'package:alas_del_reino/features/colossi/domain/colossus_walker.dart';
import 'package:alas_del_reino/features/colossi/domain/protected_zones.dart';
import 'package:alas_del_reino/features/colossi/domain/terrain_cost_map.dart';
import 'package:alas_del_reino/features/planet/domain/planet_config.dart';
import 'package:alas_del_reino/features/planet/domain/terrain_sampler.dart';
import 'package:alas_del_reino/features/planet/domain/worldgen/atlas_builder.dart';
import 'package:alas_del_reino/features/scenery/domain/scenery_obstacles.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

const _r = 12500.0;

/// Una ruta recta por el ecuador de [length] u (un punto cada 50 u).
ColossusRoute _straight([double length = 4000]) {
  final n = (length / 50).ceil();
  return ColossusRoute([
    for (var i = 0; i <= n; i++)
      Vector3(math.cos(i * 50 / _r), 0, math.sin(i * 50 / _r)),
  ], _r);
}

double _flat(Vector3 d) => _r;

/// Si alguna forma empuja a una esfera de [radius] en [p].
bool _pushed(List<double> data, Vector3 p, double radius) {
  for (var i = 0; i < data.length; i += Obstacle.stride) {
    final o = Obstacle(
      Vector3(data[i], data[i + 1], data[i + 2]),
      Vector3(data[i + 3], data[i + 4], data[i + 5]),
      data[i + 6],
      halfLength: data[i + 7],
      squash: data[i + 8],
    );
    if (o.push(p, radius) != null) return true;
  }
  return false;
}

void main() {
  group('Lomo y choque (colosales.md §9.1)', () {
    late ColossusWalker w;
    late ColossusCollider c;
    const kind = ColossusKind.tortuga;

    setUp(() {
      w = ColossusWalker(_straight(), _flat, scale: kind.scale);
      for (var i = 0; i < 30 * 30; i++) {
        w.update(ColossusWalker.step);
      }
      c = ColossusCollider(kind)..update(w);
    });

    test('es un poco más grande: ~250 u de alto', () {
      expect(kind.height, closeTo(250, 1));
      final pose = c.pose!;
      final top = c.deckHeight(0, 0)!;
      expect(
        top,
        closeTo(kind.plazaY * kind.scale + ColossusCollider.skin, 1e-6),
      );
      // El lomo, en el mundo, sobre el suelo a la altura de la plaza.
      final r = c.deckRadius(pose.origin.normalized())!;
      expect(r - _r, closeTo(top, 3));
    });

    test('la plaza es plana y del tamaño de una base grande', () {
      final s = kind.scale;
      final h0 = c.deckHeight(0, 0)!;
      final rx = kind.shellW * kind.plaza * s,
          rz = kind.shellL * kind.plaza * s;
      expect(rx, greaterThan(70));
      expect(rz, greaterThan(100));
      for (final (x, z) in [
        (rx * 0.9, 0.0),
        (0.0, rz * 0.9),
        (-rx * 0.6, rz * 0.6),
      ]) {
        expect(c.deckHeight(x, z), closeTo(h0, 1e-6));
      }
      // Afuera de la plaza el lomo baja hacia el borde.
      final out = c.deckHeight(0, kind.shellL * 0.85 * s)!;
      expect(out, lessThan(h0 - 20));
      // Más allá de lo caminable: pared (no hay suelo).
      expect(c.deckHeight(0, kind.shellL * 0.97 * s), isNull);
    });

    test('el lomo no empuja a quien camina arriba, el costado sí', () {
      final data = c.obstacles(w);
      final pose = c.pose!;
      final s = kind.scale;
      var checked = 0;
      for (var i = -8; i <= 8; i++) {
        for (var j = -8; j <= 8; j++) {
          final x = i / 8 * kind.shellW * s, z = j / 8 * kind.shellL * s;
          if (kind.radial(x / s, z / s) > 0.85) continue;
          final h = c.deckHeight(x, z)!;
          final p = pose.toWorld(Vector3(x, h + 0.25, z));
          expect(_pushed(data, p, 0.2), isFalse, reason: '($x, $z)');
          checked++;
        }
      }
      expect(checked, greaterThan(100));
      // Contra el costado, bajo el borde (el vientre): choca. Sobre el
      // borde, lo de adentro sube al lomo (`ColossusCollider.above`).
      final side = pose.toWorld(
        Vector3(kind.shellW * 0.9 * s, kind.rimY * 0.6 * s, 0),
      );
      expect(c.above(pose.toWorld(Vector3(kind.shellW * 0.5 * s,
          kind.rimY * s + 2, 0))), isTrue);
      expect(_pushed(data, side, 0.2), isTrue);
      // Junto a un pie: choca con la pata.
      final foot = w.foot(0) + w.up * 20;
      expect(_pushed(data, foot, 0.2), isTrue);
      // Lejos: nada.
      expect(_pushed(data, pose.toWorld(Vector3(600, 5, 0)), 0.2), isFalse);
    });

    test('quien va parado en el lomo se mueve con él', () {
      final before = c.pose!;
      final p = before.toWorld(Vector3(10, c.deckHeight(10, -20)!, -20));
      expect(c.above(p), isTrue);
      for (var i = 0; i < 5 * 30; i++) {
        w.update(ColossusWalker.step);
      }
      c.update(w);
      final q = c.carry(p, before);
      final moved = q.distanceTo(p);
      expect(moved, inInclusiveRange(10, 20)); // ~3 u/s × 5 s
      final l0 = before.toLocal(p), l1 = c.pose!.toLocal(q);
      expect(l1.distanceTo(l0), lessThan(1e-2));
      expect(c.above(q), isTrue);
      // Bajo la panza, no está «arriba».
      expect(c.above(c.pose!.toWorld(Vector3(0, 5, 0))), isFalse);
    });
  });

  group('Rumbo: se desvía de lo importante (§9.2)', () {
    final route = _straight();
    Vector3 onRoute(double s, double side) {
      final p = route.at(s);
      final right = p.cross(Vector3(0, 0, 0)..setValues(-p.z, 0, p.x));
      return (p + right.normalized() * (side / _r))..normalize();
    }

    test('sin nada adelante, sigue', () {
      final far = ProtectedZone.at(onRoute(3000, 0), 40);
      expect(ColossusSteer.detour(route, 0, [far], 175), isNull);
      final aside = ProtectedZone.at(onRoute(400, 600), 40);
      expect(ColossusSteer.detour(route, 0, [aside], 175), isNull);
    });

    test('una base en el camino: rodea por el otro lado y vuelve', () {
      const half = 175.0;
      final base = ProtectedZone.at(onRoute(500, 30), 40);
      final d = ColossusSteer.detour(route, 100, [base], half)!;
      // Sale de donde está y llega a donde iba.
      expect(d.at(0).distanceTo(route.at(100)), lessThan(1e-4));
      expect(d.at(d.length).distanceTo(route.at(route.length)), lessThan(1e-4));
      // Nunca pasa más cerca que el radio + medio ancho.
      final c = Vector3(base.x, base.y, base.z);
      for (var s = 0.0; s <= d.length; s += 5) {
        final gap = math.acos(d.at(s).dot(c).clamp(-1.0, 1.0)) * _r;
        expect(gap, greaterThan(base.radius + half), reason: 's = $s');
      }
      // Determinista.
      final again = ColossusSteer.detour(route, 100, [base], half)!;
      expect(again.points.length, d.points.length);
      for (var i = 0; i < d.points.length; i++) {
        expect(again.points[i], d.points[i]);
      }
    });

    test('si un lado no se puede pisar, va por el otro', () {
      final base = ProtectedZone.at(onRoute(500, 0), 40);
      final d = ColossusSteer.detour(route, 0, [base], 175)!;
      final mid = d.at(d.length * 0.13);
      final side = mid.dot(Vector3(0, 1, 0)).sign; // el ecuador: y = 0
      bool walkable(Vector3 v) => v.y * side <= 1e-6;
      final other = ColossusSteer.detour(
        route,
        0,
        [base],
        175,
        walkable: walkable,
      )!;
      expect(other.at(other.length * 0.13).y.sign, -side);
      // Encerrado de los dos lados: no hay desvío.
      expect(
        ColossusSteer.detour(
          route,
          0,
          [base],
          175,
          walkable: (v) => v.y.abs() < 1e-4,
        ),
        isNull,
      );
    });

    test('mira cada 6 s y su estado va y vuelve por JSON', () {
      final base = ProtectedZone.at(onRoute(500, 0), 40);
      final s = ColossusSteer(halfWidth: 175);
      expect(s.update(0, route, 0, [base]), isNotNull);
      expect(s.update(3, route, 0, [base]), isNull); // aún no mira
      expect(s.update(6.5, route, 0, [base]), isNotNull);
      expect(s.detours, 2);
      final back = ColossusSteer.fromJson(s.toJson(), 175);
      expect(back.toJson(), s.toJson());
    });
  });

  group('Especies (§9.4)', () {
    test('cada una con su malla, dentro del presupuesto', () {
      for (final k in ColossusKind.values) {
        final near = ColossusMesh(kind: k),
            far = ColossusMesh(kind: k, reduced: true);
        // ignore: avoid_print
        print(
          '${k.label}: ${near.arrays.triangleCount} / '
          '${far.arrays.triangleCount} triángulos',
        );
        expect(
          near.arrays.triangleCount,
          inInclusiveRange(k.fins ? 3000 : 4000, 20000),
        );
        expect(far.arrays.triangleCount, lessThan(2000));
        final p = near.arrays.positions;
        for (var i = 1; i < p.length; i += 3) {
          expect(p[i], lessThan(k.topY + 40));
        }
        expect(ColossusKind.byName(k.name), k);
      }
    });

    test('semilla 42: hay colosales en otros continentes', () {
      var config = const PlanetConfig(seed: 42);
      final atlas = AtlasBuilder.build(config);
      config = config.withAtlas(atlas);
      final map = TerrainCostMap.build(
        config,
        zones: ProtectedZones.fromAtlas(atlas),
      );
      final start = TerrainSampler.startDirection.normalized();
      final home = map.continents[map.cellOf(start.x, start.y, start.z)];
      final others = [
        for (final t in ColossusPlan.lands(map, 42, home)) (t.kind, t.route),
      ];
      // ignore: avoid_print
      print(
        'otros colosales: ${[for (final (k, r) in others) '${k.label} ${r.length.round()} u']}',
      );
      expect(others, isNotEmpty);
      for (final (_, r) in others) {
        final p = r.points.first;
        expect(map.continents[map.cellOf(p.x, p.y, p.z)], isNot(home));
      }
      // Lejos uno del otro (cada uno en su corredor).
      if (others.length >= 2) {
        final a = others[0].$2.points.first, b = others[1].$2.points.first;
        expect(math.acos(a.dot(b).clamp(-1.0, 1.0)) * _r, greaterThan(1000));
      }
      final again = ColossusPlan.lands(map, 42, home);
      expect(again.length, others.length);
    });
  });
}
