import 'dart:math' as math;
import 'dart:typed_data';

import 'package:alas_del_reino/features/building/data/obra_probe.dart';
import 'package:alas_del_reino/features/building/domain/build_grid.dart';
import 'package:alas_del_reino/features/building/domain/build_state.dart';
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

  test('el campamento cabe en la plaza plana', () {
    for (final p in ColossusTown.camp) {
      expect(collider.deckHeight(p.x * 1.3, p.z * 1.3), closeTo(town.deck, 1e-6));
    }
  });

  test('la malla va del piso de la plaza a la vigía, en pocos dibujos', () {
    final m = ColossusTownMesh.build();
    var lo = double.infinity, hi = -double.infinity, far = 0.0, tris = 0;
    for (final c in [...m.solid, ...m.lamps]) {
      tris += c.triangleCount;
      final p = c.positions;
      for (var i = 0; i < p.length; i += 3) {
        lo = math.min(lo, p[i + 1]);
        hi = math.max(hi, p[i + 1]);
        far = math.max(far, math.sqrt(p[i] * p[i] + p[i + 2] * p[i + 2]));
      }
    }
    // ignore: avoid_print
    print('campamento: $tris triángulos en ${m.solid.length} + '
        '${m.lamps.length} mallas, alto $lo..$hi, radio $far, '
        '${ColossusTownMesh.solids.length ~/ Obstacle.stride} choques');
    expect(m.solid.length + m.lamps.length, lessThanOrEqualTo(6));
    // Los pilotes bajan un poco dentro del caparazón.
    expect(lo, greaterThan(-1.6));
    expect(hi, inInclusiveRange(3, 5));
    expect(far, lessThan(6));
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

  test('se sube a pie: plataforma baja, puente y plataforma alta', () {
    const r = 12500.0;
    // La plaza en el polo de un planeta: el marco del cuerpo sin girar.
    final base = BuildBase(1, Vector3(0, r, 0), Vector3(0, 1, 0), '',
        east: Vector3(1, 0, 0));
    final f = base.frame;
    final all = [
      for (final (i, p) in ColossusTown.camp.indexed)
        PieceRecord(id: i, base: 1, type: p.type, x: p.x, z: p.z, h: p.h,
            yaw: p.yaw, author: '', born: 0),
    ];
    final solids = SceneryObstacles();
    final s = Float32List.fromList(ColossusTownMesh.solids);
    for (var i = 0; i < s.length; i += Obstacle.stride) {
      s[i + 1] += r;
    }
    solids.put('campamento', s);
    final yard = ProbeYard(base, all,
        ground: (d) {
          final p = f.toLocal(d * r);
          return f.toWorld(p.x, p.z, 0).length;
        },
        push: solids.push);
    (double, double) at(double cx, double cz) =>
        (cx * 0.7 - ColossusTown.halfX, cz * 0.7 - ColossusTown.halfZ);
    var (x, z) = at(1.5, -1);
    var h = 0.0;
    for (final (cx, cz, level) in const [
      (1.5, 1.5, 1), // la escalera de la entrada
      (3.3, 2.4, 1), // hacia el puente
      (7.5, 2.5, 2), // el puente y su escalera
      (10.0, 1.9, 2), // junto a la maestra
    ]) {
      final (tx, tz) = at(cx, cz);
      final dx = tx - x, dz = tz - z;
      final end = probeWalk(yard, x, z, dx, dz,
          seconds: 8, h: h, boost: false, reach: math.sqrt(dx * dx + dz * dz));
      expect(Vector2(end.x - tx, end.z - tz).length, lessThan(0.35),
          reason: 'se traba camino a ($cx, $cz): ${end.x}, ${end.z}');
      expect(end.feet, closeTo(level * BuildGrid.level, 0.1),
          reason: 'piso en ($cx, $cz)');
      (x, z, h) = (end.x, end.z, end.feet);
    }
  });

  test('el tendero y la maestra están parados en su piso, sin tocar nada', () {
    final pose = TownPose();
    final solids = SceneryObstacles()..put('c', ColossusTownMesh.solids);
    for (final i in [0, 1]) {
      town.pose(i, 0, pose);
      final top = ColossusTown.walkway.floorAt(pose.x, pose.z, pose.y + 0.05);
      expect(top, closeTo(pose.y, 0.06), reason: 'vecino $i');
      expect(solids.push(Vector3(pose.x, pose.y + 0.25, pose.z), 0.08), isNull,
          reason: 'vecino $i dentro de algo');
    }
  });
}
