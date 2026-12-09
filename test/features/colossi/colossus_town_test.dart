import 'dart:math' as math;

import 'package:alas_del_reino/features/colossi/data/colossus_town_mesh.dart';
import 'package:alas_del_reino/features/colossi/domain/colossus_collider.dart';
import 'package:alas_del_reino/features/colossi/domain/colossus_kinds.dart';
import 'package:alas_del_reino/features/colossi/domain/colossus_town.dart';
import 'package:alas_del_reino/features/scenery/domain/scenery_obstacles.dart';
import 'package:alas_del_reino/features/villages/domain/village.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// El pueblo del lomo (`colosales.md` §10.3).
void main() {
  const kind = ColossusKind.tortuga;
  final town = ColossusTown.of(kind, 42)!;
  final collider = ColossusCollider(kind);

  test('solo la tortuga lleva pueblo, y es el mismo cada vez', () {
    for (final k in ColossusKind.values) {
      expect(ColossusTown.of(k, 42) == null, !k.hasTown);
    }
    final again = ColossusTown.of(kind, 42)!;
    expect(again.village.name, town.village.name);
    expect(again.village.culture, town.village.culture);
    for (var i = 0; i < town.village.buildings.length; i++) {
      final a = town.village.buildings[i], b = again.village.buildings[i];
      expect((a.u, a.v, a.yaw, a.width), (b.u, b.v, b.yaw, b.width));
    }
    expect(
      [for (final p in town.village.people) p.name],
      [for (final p in again.village.people) p.name],
    );
    expect(town.village.name, startsWith('Lomo de '));
    final kinds = town.village.buildings.map((b) => b.kind).toList();
    expect(kinds.where((k) => k == BuildingKind.market), hasLength(1));
    expect(kinds.where((k) => k == BuildingKind.sage), hasLength(1));
    expect(kinds.where((k) => k == BuildingKind.house), hasLength(8));
    final roles = town.village.people.map((p) => p.role).toList();
    expect(roles, [
      VillagerRole.trader,
      VillagerRole.sage,
      VillagerRole.neighbor,
      VillagerRole.neighbor,
      VillagerRole.neighbor,
    ]);
    expect(town.village.people.map((p) => p.id).toSet(), hasLength(5));
  });

  test('las casas no se pisan y todo cae en la plaza plana', () {
    final solids = town.solids;
    for (var i = 0; i < solids.length; i++) {
      for (var j = i + 1; j < solids.length; j++) {
        final a = solids[i], b = solids[j];
        final gap = Vector2(
          a.center.x - b.center.x,
          a.center.z - b.center.z,
        ).length;
        expect(
          gap,
          greaterThan(a.radius + b.radius - 0.15),
          reason: '$i con $j',
        );
      }
      final s = solids[i];
      for (var k = 0; k < 8; k++) {
        final a = k * math.pi / 4;
        final x = s.center.x + math.cos(a) * (s.radius + 1);
        final z = s.center.z + math.sin(a) * (s.radius + 1);
        expect(collider.deckHeight(x, z), closeTo(town.deck, 1e-6));
      }
    }
  });

  test('la malla queda sobre la plaza, en ≤ 8 u del centro', () {
    final m = ColossusTownMesh.build(kind, 42)!;
    expect(m.solid.triangleCount, greaterThan(200));
    expect(m.windows.triangleCount, greaterThan(0));
    var lo = double.infinity, hi = -double.infinity, far = 0.0;
    final p = m.solid.positions;
    for (var i = 0; i < p.length; i += 3) {
      lo = math.min(lo, p[i + 1]);
      hi = math.max(hi, p[i + 1]);
      far = math.max(far, math.sqrt(p[i] * p[i] + p[i + 2] * p[i + 2]));
    }
    // ignore: avoid_print
    print(
      'pueblo: ${m.solid.triangleCount} triángulos, alto $lo..$hi, '
      'radio $far',
    );
    expect(lo, greaterThan(-0.25)); // el zócalo apenas bajo el piso
    expect(hi, lessThan(3));
    expect(far, lessThan(8));
    // Cada casa, donde dice el dominio (x, z) = (−v, −u).
    final b = town.village.buildings.first;
    final c = ColossusTown.toBody(b.u, b.v, 0);
    var near = 0;
    for (var i = 0; i < p.length; i += 3) {
      final dx = p[i] - c.x, dz = p[i + 2] - c.z;
      if (dx * dx + dz * dz < 0.36 && p[i + 1] > 0.1) near++;
    }
    expect(near, greaterThan(10));
  });

  test('la gente: tendero y maestra quietos; los vecinos van y vuelven', () {
    final pose = TownPose();
    for (final i in [0, 1]) {
      town.pose(i, 0, pose);
      final a = Vector2(pose.x, pose.z);
      town.pose(i, 23.5, pose);
      expect(Vector2(pose.x, pose.z).distanceTo(a), lessThan(1e-9));
      expect(pose.moving, isFalse);
    }
    for (final i in [2, 3, 4]) {
      var moved = false, still = false;
      final start = Vector2.zero();
      town.pose(i, 0, pose);
      start.setValues(pose.x, pose.z);
      for (var t = 0.0; t < ColossusTown.cycle; t += 0.5) {
        town.pose(i, t, pose);
        if (pose.moving) moved = true;
        if (!pose.moving) still = true;
        // Nunca sale de la plaza.
        expect(math.sqrt(pose.x * pose.x + pose.z * pose.z), lessThan(7));
      }
      expect(moved && still, isTrue);
      town.pose(i, ColossusTown.cycle, pose);
      expect(Vector2(pose.x, pose.z).distanceTo(start), lessThan(1e-6));
    }
  });

  test('se choca contra una casa, no en la calle', () {
    // Marco del cuerpo = el mundo (pose identidad), para mirar en local.
    final pose = ColossusPose(
      Vector3.zero(),
      Vector3(1, 0, 0),
      Vector3(0, 1, 0),
      Vector3(0, 0, 1),
    );
    final obstacles = [
      for (final s in town.solids)
        Obstacle(
          pose.toWorld(s.center),
          pose.up,
          s.radius,
          squash: s.height / s.radius,
        ),
    ];
    bool pushed(Vector3 p) => obstacles.any((o) => o.push(p, 0.15) != null);
    final h = town.village.buildings[3];
    final wall = ColossusTown.toBody(h.u, h.v, town.deck + 0.2);
    expect(pushed(wall), isTrue);
    // Entre la pieza del centro y la tienda: calle libre.
    final m = town.village.buildings[0];
    final street = ColossusTown.toBody(m.u * 0.5, m.v * 0.5, town.deck + 0.2);
    expect(pushed(street), isFalse);
  });
}
