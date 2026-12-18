import 'dart:math' as math;

import 'package:alas_del_reino/features/building/data/obra_probe.dart';
import 'package:alas_del_reino/features/building/data/piece_meshes.dart';
import 'package:alas_del_reino/features/building/data/piece_records.dart';
import 'package:alas_del_reino/features/building/domain/blueprints.dart';
import 'package:alas_del_reino/features/building/domain/build_state.dart';
import 'package:alas_del_reino/features/building/domain/pieces.dart';
import 'package:alas_del_reino/features/building/domain/pillar_depth.dart';
import 'package:alas_del_reino/features/planet/domain/planet_config.dart';
import 'package:alas_del_reino/features/planet/domain/worldgen/atlas_builder.dart';
import 'package:alas_del_reino/features/scenery/domain/scenery_obstacles.dart';
import 'package:alas_del_reino/features/villages/domain/culture.dart';
import 'package:alas_del_reino/features/villages/domain/folk_house.dart';
import 'package:alas_del_reino/features/villages/domain/routine.dart';
import 'package:alas_del_reino/features/villages/domain/village.dart';
import 'package:alas_del_reino/features/villages/domain/village_planner.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// `aldeas_y_liga.md` §16: casas de aldea hechas con piezas de
/// construcción, que se asientan sin flotar ni enterrarse y en las que se
/// entra caminando.
void main() {
  const r = 12500.0;
  const c = FolkHouses.c;

  // Las casas que se prueban: cada estilo, cada ancho y la de dos pisos.
  final kinds = [
    for (final s in FolkStyle.values)
      for (final w in [3, 4, 5]) (s, w, false),
    for (final s in FolkStyle.values) (s, 4, true),
  ];

  // Suelos: llano, lomas hacia cada lado (hasta 0,35) y con baches.
  final grounds = <(String, double Function(double u, double v))>[
    ('llano', (u, v) => 5.0),
    ('loma 0,2 hacia el frente', (u, v) => 5 + 0.2 * u),
    ('loma 0,35 hacia el fondo', (u, v) => 5 - 0.35 * u),
    ('loma 0,3 de costado', (u, v) => 5 + 0.3 * v),
    ('loma en diagonal con baches',
        (u, v) => 5 + 0.2 * u - 0.15 * v + 0.08 * math.sin(5 * u) * math.cos(4 * v)),
  ];

  test('cada pieza es del sistema de construcción (o el lecho)', () {
    final ids = {for (final p in Pieces.all) p.id};
    for (final (s, w, two) in kinds) {
      final lay = FolkHouses.layout(w, s, twoStory: two);
      for (final p in lay.plan.pieces) {
        expect(ids, contains(p.type), reason: '$s $w: ${p.type}');
      }
      // Una puerta con hoja, en el frente, que gira hacia adentro.
      final door = lay.plan.pieces[lay.door];
      expect(Pieces.of(door.type)!.use, PieceUse.door);
      expect(PieceRecords.leafIds, contains(door.type));
      expect(door.z, 0);
      // Adentro: lecho, mesa, banco, cofre y farol.
      final types = {for (final p in lay.plan.pieces) p.type};
      expect(types, containsAll([
        Pieces.mesaComer,
        Pieces.banco,
        Pieces.cofre,
        Pieces.farol,
      ]));
      expect(lay.bed.x, inExclusiveRange(0, lay.plan.width * c));
      expect(lay.bed.z, inExclusiveRange(0, FolkHouses.depth * c));
    }
  });

  test('la hoja abierta queda adentro de la casa', () {
    for (final (s, w, two) in kinds) {
      final lay = FolkHouses.layout(w, s, twoStory: two);
      final door = lay.plan.pieces[lay.door];
      final base = BuildBase(1, Vector3(0, r, 0), Vector3(0, 1, 0), '',
          east: Vector3(1, 0, 0));
      final rec = PieceRecord(
          id: 1,
          base: 1,
          type: door.type,
          x: door.x,
          z: door.z,
          h: door.h,
          yaw: door.yaw,
          author: '',
          born: 0);
      final m = PieceRecords.matrix(base, rec, scale: rec.def.scale)
        ..multiply(PieceMeshes.leafPose(rec.type, open: true));
      // El centro de la hoja (a media hoja del gozne, en modelo).
      final mid = m.transformed3(Vector3(PieceMeshes.doorOpen, 0.15, 0));
      final local = base.frame.toLocal(mid);
      expect(local.z, greaterThan(0.05), reason: '$s $w: abre hacia afuera');
    }
  });

  for (final (name, ground) in grounds) {
    test('asentada en $name: no flota ni se entierra', () {
      for (final (s, w, two) in kinds) {
        for (final yaw in [0.0, 1.1, math.pi]) {
          final plan = FolkHouses.seat(
              u: 0.4, v: -0.3, yaw: yaw, width: w, style: s,
              heightAt: ground, twoStory: two)!;
          final house = plan.house!;
          double g(double x, double z) {
            final (u, v) = plan.uvOf(x, z);
            return ground(u, v) - plan.h0;
          }

          // El piso sobre todo el terreno de la huella.
          final hw = house.halfWidth, hd = house.halfDepth;
          for (var i = 0; i <= 10; i++) {
            for (var j = 0; j <= 10; j++) {
              final x = -hw + 2 * hw * i / 10, z = -hd + 2 * hd * j / 10;
              expect(g(x, z), lessThan(0.001),
                  reason: '$name $s $w: el terreno atraviesa el piso');
            }
          }
          // Bajo cada celda del piso, cimiento hasta el suelo.
          final floorCells = [
            for (final p in plan.pieces)
              if (Pieces.of(p.type)!.snap == Snap.cell && p.h.abs() < 0.01 &&
                  p.type != Pieces.escalera &&
                  p.type != PlanSeat.stoneStep)
                p,
          ];
          expect(floorCells, isNotEmpty);
          for (final cellPiece in floorCells) {
            final low = [
              for (final (dx, dz) in [(0.0, 0.0), (-1.0, -1.0), (1.0, -1.0),
                (-1.0, 1.0), (1.0, 1.0)])
                g(cellPiece.x + dx * c / 2, cellPiece.z + dz * c / 2),
            ].reduce(math.min);
            // Bloques o el cimiento de celda (v3), que sin máscara baja
            // lo más ([PillarDepth.max]).
            final blocks = plan.pieces.where((p) =>
                (p.type == PlanSeat.foundation ||
                    p.type == PlanSeat.stoneFooting) &&
                (p.x - cellPiece.x).abs() < 1e-6 &&
                (p.z - cellPiece.z).abs() < 1e-6);
            // Sobre pilares (§8 de `construccion_v3.md`, loma alta): un
            // pilar en cada esquina, que sin máscara baja lo más.
            final posts = plan.pieces.where((p) =>
                p.type == Pieces.pilarPiedra &&
                (p.x - cellPiece.x).abs() < c / 2 + 1e-6 &&
                (p.z - cellPiece.z).abs() < c / 2 + 1e-6);
            if (blocks.isEmpty && posts.isNotEmpty) {
              expect(posts.length, 4, reason: '$name $s $w: pilares');
              for (final p in posts) {
                expect(p.h - PillarDepth.max - g(p.x, p.z),
                    lessThanOrEqualTo(PlanSeat.gap + 1e-6),
                    reason: '$name $s $w: pilar corto');
              }
              continue;
            }
            final bottom = blocks.isEmpty
                ? 0.0
                : blocks
                    .map((p) => p.type == PlanSeat.stoneFooting
                        ? p.h - PillarDepth.max
                        : p.h)
                    .reduce(math.min);
            expect(bottom - low, lessThanOrEqualTo(PlanSeat.gap + 1e-6),
                reason: '$name $s $w: celda en el aire');
          }
          // Puerta alta: escalera de entrada.
          final door = plan.pieces[house.door];
          final out = g(door.x, door.z - c / 2);
          if (-out > PlanSeat.doorStep) {
            expect(plan.pieces.any((p) => p.type == PlanSeat.stoneStep &&
                p.z < door.z), isTrue, reason: '$name $s $w: sin escalera');
          }
        }
      }
    });
  }

  test('la plaza del pozo: cada pieza apoyada en su suelo', () {
    for (final (name, ground) in grounds) {
      final plaza = FolkHouses.plaza(ground);
      expect(plaza.pieces.where((p) => p.type == Pieces.muroBajo), hasLength(4));
      for (final p in plaza.pieces) {
        final (u, v) = plaza.uvOf(p.x, p.z);
        final g = ground(u, v) - plaza.h0;
        expect(p.h, lessThanOrEqualTo(g + 1e-6), reason: '$name ${p.type} flota');
        expect(p.h, greaterThan(g - 0.4), reason: '$name ${p.type} enterrada');
      }
    }
  });

  test('se entra caminando por la puerta abierta; cerrada no pasa', () {
    for (final (gname, ground) in grounds) {
      for (final (s, w, two) in kinds) {
        final plan = FolkHouses.seat(
            u: 0, v: 0, yaw: 0, width: w, style: s,
            heightAt: ground, twoStory: two)!;
        final house = plan.house!;
        final base = BuildBase(1, Vector3(0, r, 0), Vector3(0, 1, 0), '',
            east: Vector3(1, 0, 0));
        final f = base.frame;
        double g(double x, double z) {
          final (u, v) = plan.uvOf(x, z);
          return ground(u, v) - plan.h0;
        }

        final pieces = [
          for (final (i, p) in plan.pieces.indexed)
            PieceRecord(
                id: i + 1,
                base: 1,
                type: p.type,
                x: p.x,
                z: p.z,
                h: p.h,
                yaw: p.yaw,
                author: '',
                born: 0),
        ];
        final doorId = house.door + 1;
        final solids = SceneryObstacles();
        void setDoor(bool open) => solids.put(
            'casa',
            PieceRecords.solids(base, pieces,
                open: {if (open) doorId}, groundAt: g));
        final yard = ProbeYard(base, pieces,
            ground: (d) {
              final p = f.toLocal(d * (r + 6));
              return f.toWorld(p.x, p.z, g(p.x, p.z)).length;
            },
            push: solids.push);
        final o = house.outside, t = house.threshold, st = house.stand;
        // Desde afuera, derecho hacia la puerta y adentro.
        setDoor(true);
        final inWalk = probeWalk(yard, o.x, o.z, 0, 1,
            seconds: 4, h: o.h, boost: false, reach: t.z - o.z + 0.5);
        expect(inWalk.z, greaterThan(t.z + 0.35),
            reason: '$gname $s $w ${two ? 'alta' : ''}: no entra '
                '(quedó en ${inWalk.x.toStringAsFixed(2)}, '
                '${inWalk.z.toStringAsFixed(2)})');
        expect(inWalk.feet, closeTo(0, 0.08),
            reason: '$gname $s $w: adentro no pisa el piso');
        // Hasta el lecho (al lado): de la entrada al punto del aldeano.
        final dx = st.x - inWalk.x, dz = st.z - inWalk.z;
        final toBed = probeWalk(yard, inWalk.x, inWalk.z, dx, dz,
            seconds: 3, h: 0, boost: false,
            reach: math.sqrt(dx * dx + dz * dz) - 0.05);
        expect(math.sqrt(math.pow(toBed.x - st.x, 2) + math.pow(toBed.z - st.z, 2)),
            lessThan(0.15), reason: '$gname $s $w: se traba adentro');
        // Y vuelve a salir.
        final outWalk = probeWalk(yard, st.x, st.z, t.x - st.x, t.z - st.z,
            seconds: 4, h: 0, boost: false);
        expect(outWalk.z, lessThan(t.z - 0.3),
            reason: '$gname $s $w: no sale');
        // Cerrada no pasa.
        setDoor(false);
        final shut = probeWalk(yard, o.x, o.z, 0, 1,
            seconds: 4, h: o.h, boost: false);
        expect(shut.z, lessThan(t.z), reason: '$gname $s $w: atraviesa la hoja');
      }
    }
  });

  test('el marco de la casa y el plano de la aldea coinciden', () {
    final dir = Vector3(0.3, 0.8, -0.52)..normalize();
    final village = Village(
      id: 1,
      name: 'Prueba',
      kind: VillageKind.town,
      culture: CultureId.westEurope,
      continentId: 0,
      x: dir.x,
      y: dir.y,
      z: dir.z,
      ground: 5,
      radius: 20,
      buildings: const [],
      people: const [],
      level: 5,
    );
    final plan = FolkHouses.seat(
        u: 3, v: -2, yaw: 0.7, width: 4, style: FolkStyle.brick,
        heightAt: (u, v) => 5)!;
    final frame = plan.frame(village, r);
    for (final (x, z) in [(0.0, 0.0), (1.2, -0.5), (-1.4, 0.7)]) {
      final (u, v) = plan.uvOf(x, z);
      final a = frame.toWorld(x, z).normalized();
      final b = village.at(u, v, r);
      expect(a.distanceTo(b) * r, lessThan(0.002));
    }
    // El frente (−z) mira hacia +f (yaw).
    final front = frame.toWorld(0, -1) - frame.toWorld(0, 0);
    final (e1, e2) = village.basis;
    final f = e1 * math.cos(0.7) + e2 * math.sin(0.7);
    expect(front.normalized().dot(f), greaterThan(0.999));
  });

  group('en el mundo de la semilla 42', () {
    late VillageWorld world;
    setUpAll(() {
      final bare = PlanetConfig(seed: 42);
      world = VillagePlanner.build(bare.withAtlas(AtlasBuilder.build(bare)));
    });

    test('las casas con gente son de piezas y no se pisan', () {
      var houses = 0, twoStory = 0;
      for (final v in world.villages) {
        final plans = [for (final p in v.plans) if (p.house != null) p];
        houses += plans.length;
        twoStory += plans.where((p) => p.house!.floors == 2).length;
        for (final p in plans) {
          expect(v.buildings[p.building].kind, BuildingKind.house);
        }
        // Las huellas (con la escalera de entrada) no se cruzan.
        for (var i = 0; i < plans.length; i++) {
          for (var j = i + 1; j < plans.length; j++) {
            final a = plans[i], b = plans[j];
            final d = math.sqrt(math.pow(a.u - b.u, 2) + math.pow(a.v - b.v, 2));
            final ra = a.house!.halfWidth, rb = b.house!.halfWidth;
            expect(d, greaterThan(math.max(ra, rb) * 0.9),
                reason: '${v.name}: casas $i y $j encimadas');
          }
        }
      }
      // ignore: avoid_print
      print('casas de piezas: $houses ($twoStory de dos pisos)');
      expect(houses, greaterThan(200));
      expect(twoStory, greaterThan(5));
    });

    test('pueblos y caseríos con plaza del pozo; el pueblo con faroles', () {
      for (final v in world.villages) {
        // La choza del último de una raza es una casa sola (§14.3).
        final hermit = v.kind == VillageKind.hamlet && v.people.length == 1;
        if (!hermit &&
            (v.kind == VillageKind.hamlet ||
                v.kind == VillageKind.town ||
                v.kind == VillageKind.metropolis)) {
          expect(v.wellPlaza, isTrue, reason: v.name);
        }
        if (v.kind == VillageKind.town) {
          expect(
              v.plans.any((p) => p.pieces.any((x) => x.type == Pieces.farol) &&
                  p.house == null && !p.pieces.any((x) => x.type == Pieces.losas)),
              isTrue,
              reason: '${v.name}: sin faroles');
        }
      }
    });

    test('el aldeano entra y sale por la puerta y se lo ve adentro', () {
      var checked = 0;
      for (final v in world.villages) {
        for (final p in v.people) {
          // El sereno trabaja de noche (§14.4).
          if (!p.indoors || p.night) continue;
          checked++;
          // De noche llega a su casa y se lo sigue viendo.
          final pose = VillagerPose();
          Routine.pose(p, 3, 60, pose, pace: Routine.speed * v.scale);
          expect(pose.visible, isTrue);
          expect(pose.u, closeTo(p.home.x, 1e-4));
          // El camino de la noche termina umbral → adentro.
          final back = p.legs[2];
          final n = back.length ~/ 3;
          expect(back[(n - 1) * 3], closeTo(p.home.x, 1e-4));
        }
      }
      expect(checked, greaterThan(100));
    });

    test('mismo mundo, mismas casas', () {
      final bare = PlanetConfig(seed: 42);
      final again =
          VillagePlanner.build(bare.withAtlas(AtlasBuilder.build(bare)));
      for (var i = 0; i < world.villages.length; i++) {
        final a = world.villages[i].plans, b = again.villages[i].plans;
        expect(b.length, a.length);
        for (var j = 0; j < a.length; j++) {
          expect(b[j].pieces.length, a[j].pieces.length);
          expect(b[j].h0, a[j].h0);
          expect(b[j].pieces.first.type, a[j].pieces.first.type);
        }
      }
    });
  });

}
