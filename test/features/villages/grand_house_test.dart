import 'dart:math' as math;

import 'package:alas_del_reino/features/building/data/obra_probe.dart';
import 'package:alas_del_reino/features/building/data/piece_records.dart';
import 'package:alas_del_reino/features/building/domain/build_state.dart';
import 'package:alas_del_reino/features/building/domain/pieces.dart';
import 'package:alas_del_reino/features/planet/domain/worldgen/atlas_builder.dart';
import 'package:alas_del_reino/features/planet/domain/planet_config.dart';
import 'package:alas_del_reino/features/scenery/domain/scenery_obstacles.dart';
import 'package:alas_del_reino/features/villages/data/folk_records.dart';
import 'package:alas_del_reino/features/villages/domain/folk_house.dart';
import 'package:alas_del_reino/features/villages/domain/village.dart';
import 'package:alas_del_reino/features/villages/domain/village_planner.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// Las casas con carácter en las aldeas (`aldeas_y_liga.md` §17.4).
void main() {
  const r = 12500.0;
  const ids = [FolkHouses.farm, FolkHouses.inn, FolkHouses.sage, FolkHouses.forge];
  final grounds = <(String, double Function(double, double))>[
    ('llano', (u, v) => 5.0),
    ('loma hacia el frente', (u, v) => 5 + 0.12 * u),
    ('loma hacia el fondo', (u, v) => 5 - 0.12 * u),
    ('loma de costado', (u, v) => 5 + 0.1 * v),
  ];

  for (final id in ids) {
    for (final (gname, ground) in grounds) {
      test('$id en $gname: se entra, se llega adentro y se sale', () {
        final plan = FolkHouses.grand(
            id: id, u: 0, v: 0, yaw: 0, heightAt: ground)!;
        final hs = plan.house!;
        final base = BuildBase(1, Vector3(0, r, 0), Vector3(0, 1, 0), '',
            east: Vector3(1, 0, 0));
        final f = base.frame;
        double g(double x, double z) {
          final (u, v) = plan.uvOf(x, z);
          return ground(u, v) - plan.h0;
        }

        final pieces = [
          for (final (i, p) in plan.pieces.indexed)
            PieceRecord(id: i + 1, base: 1, type: p.type, x: p.x, z: p.z,
                h: p.h, yaw: p.yaw, author: '', born: 0),
        ];
        final solids = SceneryObstacles();
        void setDoor(bool open) => solids.put('casa',
            PieceRecords.solids(base, pieces,
                open: {if (open) hs.door + 1}, groundAt: g));
        final yard = ProbeYard(base, pieces,
            ground: (d) {
              final p = f.toLocal(d * (r + 6));
              return f.toWorld(p.x, p.z, g(p.x, p.z)).length;
            },
            push: solids.push);
        final o = hs.outside, t = hs.threshold, st = hs.stand;
        setDoor(true);
        final into = probeWalk(yard, o.x, o.z, 0, 1,
            seconds: 7, h: o.h, boost: false, reach: t.z - o.z + 0.5);
        expect(into.z, greaterThan(t.z + 0.35),
            reason: 'no entra: ${into.x}, ${into.z}, pies ${into.feet}');
        expect(into.feet, closeTo(0, 0.08), reason: 'no pisa el piso');
        final dx = st.x - into.x, dz = st.z - into.z;
        final len = math.sqrt(dx * dx + dz * dz);
        final there = probeWalk(yard, into.x, into.z, dx, dz,
            seconds: 3, h: 0, boost: false, reach: math.max(0.02, len - 0.05));
        expect(math.sqrt(math.pow(there.x - st.x, 2) + math.pow(there.z - st.z, 2)),
            lessThan(0.2), reason: 'se traba adentro');
        final out = probeWalk(yard, st.x, st.z, t.x - st.x, t.z - st.z,
            seconds: 5, h: 0, boost: false);
        expect(out.z, lessThan(t.z - 0.3), reason: 'no sale');
        setDoor(false);
        final shut = probeWalk(yard, o.x, o.z, 0, 1,
            seconds: 7, h: o.h, boost: false);
        expect(shut.z, lessThan(t.z), reason: 'atraviesa la hoja');
      });
    }

    test('$id: toda puerta tiene hoja y lo del patio toca el suelo', () {
      final plan = FolkHouses.grand(
          id: id, u: 0, v: 0, yaw: 0, heightAt: (u, v) => 5 + 0.1 * v)!;
      final hs = plan.house!;
      for (final i in [hs.door, ...hs.otherDoors]) {
        expect(PieceRecords.leafIds, contains(plan.pieces[i].type));
      }
      for (final p in plan.pieces.where((p) => p.type == Pieces.vallaTablas)) {
        final (_, v) = plan.uvOf(p.x, p.z);
        expect(p.h, lessThanOrEqualTo(5 + 0.1 * v - plan.h0 + 1e-6));
      }
    });
  }

  group('en el mundo de la semilla 42', () {
    late VillageWorld world;
    setUpAll(() {
      final bare = PlanetConfig(seed: 42);
      world = VillagePlanner.build(bare.withAtlas(AtlasBuilder.build(bare)));
    });

    test('hay de las cuatro, y ninguna pisa a otra casa', () {
      final n = <String, int>{};
      var towns = 0, none = 0;
      for (final v in world.villages) {
        if (v.plans.isEmpty) continue;
        final houses = [for (final p in v.plans) if (p.house != null) p];
        final grand = houses.where((p) => p.house!.grand != null).toList();
        if (v.kind != VillageKind.hamlet && houses.isNotEmpty) {
          towns++;
          if (grand.isEmpty) none++;
        }
        for (final a in grand) {
          n[a.house!.grand!] = (n[a.house!.grand!] ?? 0) + 1;
          final hs = a.house!;
          for (final b in houses) {
            if (identical(a, b)) continue;
            // Ninguna pieza de la otra dentro de esta huella.
            for (final p in b.pieces) {
              final (u, w) = b.uvOf(p.x, p.z);
              final du = u - a.u, dv = w - a.v;
              final sn = math.sin(a.yaw), cs = math.cos(a.yaw);
              final x = du * sn - dv * cs, z = -du * cs - dv * sn;
              expect(x.abs() < hs.halfWidth && z.abs() < hs.halfDepth, isFalse,
                  reason: '${v.name}: ${p.type} dentro de ${hs.grand}');
            }
          }
        }
      }
      // ignore: avoid_print
      print('con carácter: $n en $towns aldeas (sin ninguna: $none)');
      for (final id in ids) {
        expect(n[id] ?? 0, greaterThan(3), reason: id);
      }
    });

    test('los techos tapan la lluvia y el patio no', () {
      final v = world.villages.firstWhere(
          (v) => v.plans.any((p) => p.house?.grand == FolkHouses.farm));
      final i = v.plans.indexWhere((p) => p.house?.grand == FolkHouses.farm);
      final b = FolkBuilt(v, i, v.plans[i], r);
      final hs = b.house!;
      final inn = b.base.frame.toWorld(hs.stand.x, hs.stand.z, 0.3);
      expect(b.roofTop(inn.normalized()), isNotNull);
      expect(b.inRoof(inn), isFalse, reason: 'la cámara cabe adentro');
      expect(b.floorCovers(inn), isTrue);
      // El huerto: la esquina de atrás a la derecha de la huella.
      final yard = b.base.frame
          .toWorld(hs.halfWidth - 0.4, hs.halfDepth - 0.4, 0);
      expect(b.roofTop(yard.normalized()), isNull);
      expect(b.floorCovers(yard), isFalse);
    });
  });
}
