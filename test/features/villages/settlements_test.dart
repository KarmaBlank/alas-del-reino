import 'dart:convert';
import 'dart:math' as math;
import 'dart:typed_data';

import 'package:alas_del_reino/features/building/domain/blueprints.dart';
import 'package:alas_del_reino/features/planet/domain/planet_config.dart';
import 'package:alas_del_reino/features/planet/domain/worldgen/atlas_builder.dart';
import 'package:alas_del_reino/features/villages/data/smoke_mesh.dart';
import 'package:alas_del_reino/features/villages/data/village_mesh_builder.dart';
import 'package:alas_del_reino/features/villages/domain/chatter.dart';
import 'package:alas_del_reino/features/villages/domain/folk.dart';
import 'package:alas_del_reino/features/villages/domain/routine.dart';
import 'package:alas_del_reino/features/villages/domain/village.dart';
import 'package:alas_del_reino/features/villages/domain/village_planner.dart';
import 'package:alas_del_reino/features/villages/domain/village_progress.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// `aldeas_y_liga.md` §14: asentamientos al azar, razas, ruinas y vida.
void main() {
  late PlanetConfig config;
  late VillageWorld world;
  late int planMs;

  PlanetConfig planet(int seed) {
    final bare = PlanetConfig(seed: seed);
    return bare.withAtlas(AtlasBuilder.build(bare));
  }

  setUpAll(() {
    config = planet(42);
    final sw = Stopwatch()..start();
    world = VillagePlanner.build(config);
    planMs = sw.elapsedMilliseconds;
    final kinds = <VillageKind, int>{};
    for (final v in world.villages) {
      kinds[v.kind] = (kinds[v.kind] ?? 0) + 1;
    }
    // ignore: avoid_print
    print('asentamientos: $planMs ms, $kinds, razas: '
        '${[for (final f in world.roster.all) '${f.name} (${f.fate.name})']}');
  });

  Iterable<Village> scattered() => world.villages.where(
    (v) =>
        v.kind == VillageKind.hamlet ||
        v.kind == VillageKind.town ||
        v.kind == VillageKind.metropolis,
  );

  test('razas: 1–2 extintas, ≥ 4 vivas, Llaneros vivos y 2–3 raras', () {
    for (final seed in [42, 7, 1234, 99, 2026, 5]) {
      final r = FolkRoster.of(seed);
      expect(r.extinct.length, inInclusiveRange(1, 2), reason: 'semilla $seed');
      expect(r.living.length, greaterThanOrEqualTo(4));
      expect(r.rare.length, inInclusiveRange(2, 3));
      expect(r[0].name, 'Llaneros');
      expect(r[0].alive, isTrue);
      expect({for (final f in r.all) f.name}.length, r.all.length,
          reason: 'nombres repetidos');
      for (final f in r.all) {
        expect(f.height, inInclusiveRange(0.78, 1.3));
        expect(f.girth, inInclusiveRange(0.8, 1.3));
      }
    }
    // Alguna semilla deja extinta a una de las cinco de siempre.
    final someBaseGone = [
      for (var s = 0; s < 40; s++) FolkRoster.of(s),
    ].any((r) => r.extinct.any((f) => f.base));
    expect(someBaseGone, isTrue);
  });

  test('determinista: misma semilla, mismos lugares, razas y crónicas', () {
    final again = VillagePlanner.build(config);
    expect(again.villages.length, world.villages.length);
    for (var i = 0; i < world.villages.length; i++) {
      final a = world.villages[i], b = again.villages[i];
      expect(b.name, a.name);
      expect(b.kind, a.kind);
      expect(b.folk, a.folk);
      expect(b.rumors, a.rumors);
      expect(b.people.map((p) => p.name).toList(),
          a.people.map((p) => p.name).toList());
    }
    expect([for (final c in again.chronicles) c.chapters],
        [for (final c in world.chronicles) c.chapters]);
  });

  test('otra semilla: el mismo sitio puede quedar vacío', () {
    final other = VillagePlanner.build(planet(7));
    final here = {
      for (final v in scattered()) v.x.toStringAsFixed(5),
    };
    final there = {
      for (final v in other.villages)
        if (v.kind == VillageKind.hamlet || v.kind == VillageKind.town)
          v.x.toStringAsFixed(5),
    };
    expect(here.difference(there), isNotEmpty);
  });

  test('hay caseríos y pueblos, ≤ 3 ciudades nuevas, separados', () {
    final list = scattered().toList();
    expect(list.where((v) => v.kind == VillageKind.hamlet).length,
        greaterThanOrEqualTo(10));
    expect(list.where((v) => v.kind == VillageKind.town).length,
        greaterThanOrEqualTo(5));
    expect(list.where((v) => v.kind == VillageKind.metropolis).length,
        lessThanOrEqualTo(VillagePlanner.maxCities));
    expect(list.length, lessThanOrEqualTo(VillagePlanner.maxScattered + 3));
    final all = world.villages
        .where((v) => v.kind != VillageKind.camp && v.people.length != 1)
        .toList();
    // El ermitaño (§14.3) vive a propósito junto a su ciudad muerta.
    for (final v in list.where((v) => v.people.length != 1)) {
      for (final o in all) {
        if (identical(v, o)) continue;
        expect(config.atlas!.distance(v.direction, o.direction),
            greaterThanOrEqualTo(VillagePlanner.scatterSpacing - 1));
      }
    }
    // Casi todos los pueblos tienen torre (en laderas puede no caber).
    final towns = list.where((v) => v.kind == VillageKind.town).toList();
    final withTower = towns.where(
      (v) => v.buildings.any((b) => b.kind == BuildingKind.tower),
    );
    expect(withTower.length, greaterThanOrEqualTo(towns.length * 0.8));
    // Cada uno con gente, casas y el tamaño de su clase.
    for (final v in list) {
      expect(v.people, isNotEmpty);
      final houses =
          v.buildings.where((b) => b.kind == BuildingKind.house).length;
      if (v.kind == VillageKind.town) {
        expect(v.people.any((p) => p.night), isTrue, reason: 'sereno');
      }
      if (v.kind == VillageKind.hamlet && v.people.length > 1) {
        expect(houses, inInclusiveRange(1, 6));
      }
    }
  });

  test('nadie vive donde su raza se extinguió; cada extinta deja ruinas', () {
    final roster = world.roster;
    for (final v in world.villages.where((v) => v.inhabited)) {
      if (v.people.length == 1 && v.kind == VillageKind.hamlet) continue;
      expect(roster[v.folk].alive, isTrue, reason: v.name);
      for (final p in v.people) {
        if (p.folk >= 0) expect(roster[p.folk].alive, isTrue);
      }
    }
    for (final f in roster.extinct) {
      final ruins = world.villages
          .where((v) => v.kind == VillageKind.ruin && v.folk == f.id)
          .toList();
      expect(ruins, isNotEmpty, reason: 'sin ruinas de los ${f.name}');
      final dead = ruins.first;
      expect(dead.name, world.chronicles[f.id].city);
      expect(dead.people, isEmpty);
      expect(
          dead.buildings.where((b) => b.kind == BuildingKind.stele).length, 3);
      expect(dead.buildings.any((b) => b.kind == BuildingKind.tower), isTrue);
      expect(world.chronicles[f.id].chapters, hasLength(4));
      expect(world.chronicles[f.id].fell, isNotNull);
    }
  });

  test('casas en ladera: zócalo hundido y escalones (§14.11)', () {
    var stepped = 0;
    for (final v in world.villages) {
      // Las casas de piezas se asientan como un plano del jugador (§16.1,
      // `folk_house_test.dart`): su escalera de entrada cuenta aquí.
      final pieceBuilt = {
        for (final p in v.plans)
          if (p.house != null) p.building: p,
      };
      for (final (i, b) in v.buildings.indexed) {
        if (b.kind != BuildingKind.house) continue;
        if (pieceBuilt[i] case final plan?) {
          if (plan.pieces.any((x) =>
              (x.type == 'escalera' || x.type == PlanSeat.stoneStep) &&
              x.h < 0)) {
            stepped++;
          }
          continue;
        }
        expect(b.door, lessThanOrEqualTo(b.floor + 1e-9));
        expect(b.floor - b.base, greaterThanOrEqualTo(0.35 * v.scale - 1e-9));
        final s = b.scaledDown(v.scale);
        expect(s.door, lessThanOrEqualTo(s.floor + 1e-9));
        if (b.floor - b.door >= 0.05 * v.scale) stepped++;
      }
    }
    // En el mundo de prueba hay casas en ladera con escalones.
    expect(stepped, greaterThan(10));
  });

  test('la malla sale en trozos que suman lo mismo (§14.6)', () {
    final b = VillageMeshBuilder(config.radius);
    final city = scattered().firstWhere((v) => v.kind == VillageKind.metropolis);
    final whole = b.build(city);
    final parts = b.buildParts(city);
    expect(parts.length, greaterThan(2));
    expect(parts.fold<int>(0, (n, p) => n + p.solid.vertexCount),
        whole.solid.vertexCount);
    expect(parts.fold<int>(0, (n, p) => n + p.windows.vertexCount),
        whole.windows.vertexCount);
    for (final p in parts) {
      // Un trozo: ≤ 4000 vértices más el último edificio.
      expect(p.solid.vertexCount, lessThan(6000));
    }
  });

  test('claro sin árboles y borde libre para F12 (§14.9, §14.10)', () {
    for (final v in scattered()) {
      final cr = v.clearRadius;
      for (final b in v.buildings) {
        final reach = Vector2(b.u, b.v).length;
        // Toda casa queda dentro del claro con ≥ 8 u de margen.
        expect(cr, greaterThanOrEqualTo(reach + Village.clearMargin - 1e-6));
        expect(v.clearOf(b.u, b.v, 0), isFalse);
      }
      // Pasando el borde, sin muros ni calles cerca, en algún lado.
      final edge = cr - Village.clearMargin;
      var some = false;
      for (var t = 0; t < 16 && !some; t++) {
        final a = t * math.pi / 8;
        some = v.clearOf((edge + 4) * math.cos(a), (edge + 4) * math.sin(a), 3);
      }
      expect(some, isTrue, reason: v.name);
    }
  });

  test('escala y trazado (§14.10): calles, muralla, huerta, a la medida', () {
    final cities =
        scattered().where((v) => v.kind == VillageKind.metropolis).toList();
    expect(cities, isNotEmpty);
    for (final c in cities) {
      expect(c.scale, VillageScale.k);
      expect(c.streets.length, 6);
      expect(c.buildings.where((b) => b.kind == BuildingKind.house).length,
          greaterThanOrEqualTo(25));
      expect(c.buildings.where((b) => b.kind == BuildingKind.wall).length,
          greaterThanOrEqualTo(12));
    }
    final towns = scattered().where((v) => v.kind == VillageKind.town);
    for (final t in towns) {
      expect(t.streets, hasLength(1));
      expect(t.streetWidth, greaterThan(1.5));
    }
    final hamlets = scattered()
        .where((v) => v.kind == VillageKind.hamlet && v.people.length > 1)
        .toList();
    final withGarden = hamlets.where(
      (v) => v.buildings.any((b) => b.kind == BuildingKind.garden),
    );
    expect(withGarden.length, greaterThanOrEqualTo(hamlets.length * 0.8));
    // Casas a la medida del viajero de 0,49 u: pared ≥ 1 u (puerta al
    // 62 %, más alta que él).
    for (final v in scattered()) {
      for (final b in v.buildings.where((b) => b.kind == BuildingKind.house)) {
        expect(b.height * 0.62, greaterThan(0.49), reason: v.name);
      }
    }
  });

  test('las raras viven solo en caseríos', () {
    for (final v in world.villages.where((v) => v.inhabited)) {
      if (world.roster[v.folk].fate == FolkFate.rare) {
        expect(v.kind, VillageKind.hamlet, reason: v.name);
      }
    }
  });

  test('rutina: el sereno sale de noche y el trabajador trabaja', () {
    final town = scattered().firstWhere((v) => v.people.any((p) => p.night));
    final watch = town.people.firstWhere((p) => p.night);
    final pose = VillagerPose();
    const sph = 30.0;
    Routine.pose(watch, 2, sph, pose); // las 2 de la mañana
    expect(pose.visible, isTrue);
    expect(pose.moving, isTrue, reason: 'da vueltas a la plaza');
    Routine.pose(watch, 13, sph, pose); // a mediodía duerme
    // En su casa de piezas se lo ve adentro (§16.6).
    expect(pose.visible, watch.indoors);
    expect(pose.u, closeTo(watch.home.x, 1e-4));
    final worker = town.people.firstWhere(
      (p) => p.role == VillagerRole.neighbor && !p.night,
    );
    Routine.pose(worker, 15, sph, pose);
    expect(pose.working, isTrue);
    Routine.pose(worker, 19.5, sph, pose);
    expect(pose.working, isFalse);
  });

  test('charla: no repite seguido y los rumores nombran lugares reales', () {
    final v = scattered().firstWhere((v) => v.rumors.isNotEmpty);
    final p = v.people.first;
    final lines = VillageChatter.lines(v, p, world.roster[v.folk], 10);
    expect(lines.length, greaterThanOrEqualTo(3));
    String? last;
    for (var salt = 0; salt < 30; salt++) {
      final l = VillageChatter.pick(lines, salt * 7, last);
      expect(l, isNot(last));
      last = l;
    }
    final kinds = {for (final o in world.villages) o.kindWithArticle};
    var named = 0;
    for (final o in world.villages.where((o) => o.inhabited)) {
      for (final r in o.rumors) {
        if (r.startsWith('Hay ')) {
          expect(kinds.any((k) => r.startsWith('Hay $k')), isTrue, reason: r);
          named++;
        } else if (r.startsWith('Dicen que los ')) {
          final name = r.substring(14).split(' ').first;
          expect(world.roster.extinct.map((f) => f.name), contains(name));
        }
      }
    }
    expect(named, greaterThan(10));
  });

  test('mallas: ruinas, torres y humo con caras bien orientadas', () {
    final ruin = world.villages.firstWhere((v) => v.kind == VillageKind.ruin);
    final town = scattered().firstWhere((v) => v.kind == VillageKind.town);
    for (final v in [ruin, town]) {
      final m = VillageMeshBuilder(config.radius).build(v);
      expect(m.solid.triangleCount, greaterThan(50));
      _windingMatches(m.solid, maxBad: 0.08);
    }
    final puff = SmokeMesh.puff();
    expect(puff.triangleCount, 20);
    _windingMatches(puff, maxBad: 0);
    expect(SmokeMesh.light().triangleCount, 8);
  });

  test('progreso: visitados y crónica van y vuelven, y lee lo viejo', () {
    final p = VillageProgress()
      ..visited.addAll([3, 9])
      ..lore.add('estela:120:1');
    final back = VillageProgress.fromJson(
      jsonDecode(jsonEncode(p.toJson())) as Map<String, Object?>,
    );
    expect(back.visited, {3, 9});
    expect(back.lore, {'estela:120:1'});
    final old = VillageProgress.fromJson({'insignias': [1]});
    expect(old.visited, isEmpty);
    expect(old.lore, isEmpty);
    expect(old.badges, {1});
  });

  test('armar todo tarda < 2 s', () {
    expect(planMs, lessThan(2000));
  });
}

/// El orden de los vértices de cada cara coincide con su normal (si no,
/// el motor la descarta y se ve por dentro).
void _windingMatches(VillageMesh m, {required double maxBad}) {
  final p = m.positions;
  final idx = m.indices;
  var bad = 0;
  Vector3 at(int i) => Vector3(p[i * 3], p[i * 3 + 1], p[i * 3 + 2]);
  final n = m.normals;
  for (var t = 0; t < idx.length; t += 3) {
    final a = at(idx[t]), b = at(idx[t + 1]), d = at(idx[t + 2]);
    final geo = (b - a).cross(d - a);
    final stored = Vector3(n[idx[t] * 3], n[idx[t] * 3 + 1], n[idx[t] * 3 + 2]);
    if (geo.dot(stored) < 0) bad++;
  }
  expect(bad / (idx.length / 3), lessThanOrEqualTo(maxBad));
  expect(p, isA<Float32List>());
}
