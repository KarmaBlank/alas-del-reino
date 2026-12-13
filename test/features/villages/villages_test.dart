import 'dart:convert';
import 'dart:math' as math;

import 'package:alas_del_reino/features/creatures/data/creature_mesh.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_genome.dart';
import 'package:alas_del_reino/features/inventory/domain/inventory.dart';
import 'package:alas_del_reino/features/planet/domain/planet_config.dart';
import 'package:alas_del_reino/features/planet/domain/terrain_sampler.dart';
import 'package:alas_del_reino/features/planet/domain/worldgen/atlas_builder.dart';
import 'package:alas_del_reino/features/planet/domain/worldgen/continents.dart';
import 'package:alas_del_reino/features/villages/data/person_mesh.dart';
import 'package:alas_del_reino/features/villages/data/village_mesh_builder.dart';
import 'package:alas_del_reino/features/villages/domain/duel.dart';
import 'package:alas_del_reino/features/villages/domain/legendaries.dart';
import 'package:alas_del_reino/features/villages/domain/routine.dart';
import 'package:alas_del_reino/features/villages/domain/village.dart';
import 'package:alas_del_reino/features/villages/domain/village_planner.dart';
import 'package:alas_del_reino/features/villages/domain/village_progress.dart';
import 'package:alas_del_reino/features/villages/domain/village_rules.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// `aldeas_y_liga.md` §13.
void main() {
  const bare = PlanetConfig(seed: 42);
  late PlanetConfig config;
  late VillageWorld world;
  late TerrainSampler sampler;

  setUpAll(() {
    config = bare.withAtlas(AtlasBuilder.build(bare));
    sampler = TerrainSampler(config);
    final sw = Stopwatch()..start();
    world = VillagePlanner.build(config);
    // ignore: avoid_print
    print('aldeas: ${sw.elapsedMilliseconds} ms, '
        '${world.villages.where((v) => v.kind == VillageKind.village).length} '
        'aldeas, ${world.villages.where((v) => v.kind == VillageKind.camp).length} '
        'campamentos, '
        '${world.villages.fold(0, (n, v) => n + v.buildings.length)} edificios, '
        '${world.villages.fold(0, (n, v) => n + v.people.length)} aldeanos');
  });

  Iterable<Village> towns() =>
      world.villages.where((v) => v.kind != VillageKind.camp);

  test('determinista: misma semilla, mismas aldeas, gente y equipos', () {
    final again = VillagePlanner.build(config);
    expect(again.villages.length, world.villages.length);
    for (var i = 0; i < world.villages.length; i++) {
      final a = world.villages[i], b = again.villages[i];
      expect(b.name, a.name);
      expect(b.buildings.length, a.buildings.length);
      expect([for (final p in b.people) '${p.name}${p.team}'],
          [for (final p in a.people) '${p.name}${p.team}']);
    }
    expect([for (final m in again.league.masters) m.title],
        [for (final m in world.league.masters) m.title]);
  });

  test('una o dos aldeas por continente con tierra, una ciudad', () {
    final cities = world.villages.where((v) => v.kind == VillageKind.city);
    expect(cities.length, 1);
    final perContinent = <int, int>{};
    for (final v in world.villages.where((v) => v.kind == VillageKind.village)) {
      perContinent[v.continentId] = (perContinent[v.continentId] ?? 0) + 1;
    }
    for (final n in perContinent.values) {
      expect(n, inInclusiveRange(1, 2));
    }
    final plates = config.atlas!.continents.plates;
    final landWithVillage = perContinent.keys
        .where((c) => plates[c].character != ContinentCharacter.openSea);
    expect(landWithVillage.length, greaterThanOrEqualTo(6));
    // Separadas (las de la liga; las al azar, §14.2, tienen su prueba).
    final list = world.villages.where((v) => v.leagueSite).toList();
    for (var i = 0; i < list.length; i++) {
      for (var j = i + 1; j < list.length; j++) {
        expect(
          config.atlas!.distance(list[i].direction, list[j].direction),
          greaterThanOrEqualTo(VillagePlanner.spacing - 1),
        );
      }
    }
  });

  test('8 maestros en aldeas distintas, niveles de 8 a 40', () {
    final m = world.league.masters;
    expect(m.length, 8);
    expect({for (final x in m) x.villageId}.length, 8);
    expect({for (final x in m) x.element}.length, 8);
    expect(m.first.level, 8);
    expect(m.last.level, 40);
    final continents = {
      for (final x in m) world.village(x.villageId).continentId,
    };
    expect(continents.length, greaterThanOrEqualTo(math.min(8, 9)));
    for (final x in m) {
      expect(world.village(x.villageId).kind, VillageKind.village);
      expect(x.team.length, 3);
      final v = world.village(x.villageId);
      expect(v.people.any((p) => p.id == x.villagerId), isTrue);
    }
    expect(world.league.council.length, 4);
    expect(world.league.champion.level, greaterThan(50));
    // El consejo y el campeón esperan en el estadio de la ciudad.
    final city = world.village(world.league.cityId);
    for (final c in [...world.league.council, world.league.champion]) {
      expect(city.people.any((p) => p.id == c.villagerId), isTrue);
    }
  });

  test('casas en seco, sin pendiente y con zócalo hasta el suelo', () {
    final r = config.radius;
    double g(Vector3 d) =>
        sampler.elevation(d.x, d.y, d.z) * config.maxElevation;
    var count = 0;
    for (final v in towns()) {
      expect(
        v.buildings.length,
        switch (v.kind) {
          VillageKind.city => greaterThanOrEqualTo(20),
          VillageKind.village => greaterThanOrEqualTo(5),
          _ => greaterThanOrEqualTo(1),
        },
      );
      for (final b in v.buildings) {
        if (b.kind == BuildingKind.stadium) continue;
        final cy = math.cos(b.yaw), sy = math.sin(b.yaw);
        for (final (a, w) in const [(-1.0, -1.0), (1.0, -1.0), (1.0, 1.0), (-1.0, 1.0)]) {
          final lu = a * b.depth / 2, lv = w * b.width / 2;
          final d = v.at(b.u + lu * cy - lv * sy, b.v + lu * sy + lv * cy, r);
          final h = g(d);
          expect(h, greaterThan(0.5), reason: 'casa en el agua');
          expect(b.base, lessThanOrEqualTo(h), reason: 'el zócalo flota');
          expect(b.floor, greaterThanOrEqualTo(h - 1e-6));
        }
        // Zócalo 0,3 bajo el suelo y piso 0,05 sobre él, × la escala
        // (§14.10, §14.11). La
        // muralla y sus torres aceptan más pendiente (0,6).
        final steep = b.kind == BuildingKind.wall || b.kind == BuildingKind.tower;
        expect((b.floor - b.base - 0.35 * v.scale) / math.sqrt(b.width * b.width + b.depth * b.depth),
            lessThanOrEqualTo((steep ? 0.6 : VillagePlanner.maxSlope) + 1e-6));
        count++;
      }
    }
    expect(count, greaterThan(100));
  });

  test('mallas: ≤ 2 por aldea, caras hacia afuera', () {
    final builder = VillageMeshBuilder(config.radius);
    final city = world.village(world.league.cityId);
    final sample = [city, ...towns().take(4)];
    for (final v in sample) {
      final m = builder.build(v);
      expect(m.solid.triangleCount, greaterThan(100));
      expect(m.windows.triangleCount, greaterThan(0));
      for (final mesh in [m.solid, m.windows]) {
        final p = mesh.positions, n = mesh.normals, idx = mesh.indices;
        for (var t = 0; t < idx.length; t += 3) {
          Vector3 at(int i) => Vector3(p[i * 3], p[i * 3 + 1], p[i * 3 + 2]);
          final a = at(idx[t]), b = at(idx[t + 1]), c = at(idx[t + 2]);
          final face = (b - a).cross(c - a);
          final i0 = idx[t];
          final normal = Vector3(n[i0 * 3], n[i0 * 3 + 1], n[i0 * 3 + 2]);
          expect(face.dot(normal), greaterThan(0));
        }
      }
    }
    final (body, head) = PersonMesh.build();
    expect(body.triangleCount + head.triangleCount, lessThan(400));
  });

  test('rutina: de día en el trabajo, a la noche en su casa', () {
    final v = towns().firstWhere((v) => v.people.length > 4);
    final pose = VillagerPose();
    // El sereno vive de noche (§14.4): tiene su prueba.
    for (final p in v.people.where(
        (p) => p.role != VillagerRole.master && !p.night)) {
      Routine.pose(p, 12 + p.shift, 60, pose, pace: Routine.speed * v.scale);
      expect(pose.visible, isTrue);
      expect(pose.moving, isFalse);
      expect(pose.u, closeTo(p.work.x, 1e-4));
      expect(pose.v, closeTo(p.work.y, 1e-4));
      Routine.pose(p, 2 + p.shift, 60, pose, pace: Routine.speed * v.scale);
      // En una casa de piezas se lo sigue viendo, adentro (§16.6).
      expect(pose.visible, p.indoors);
      expect(pose.u, closeTo(p.home.x, 1e-4));
      Routine.pose(p, 20.5 + p.shift, 60, pose, pace: Routine.speed * v.scale);
      expect(pose.u, closeTo(p.plaza.x, 1e-4));
      // Recién empezado el día, caminando (si el camino es largo).
      final len = (p.work.xy - p.home.xy).length;
      if (len > 1) {
        Routine.pose(p, 6.001 + p.shift, 60, pose, pace: Routine.speed * v.scale);
        expect(pose.moving, isTrue);
        expect(pose.visible, isTrue);
      }
    }
  });

  test('rutina barata: 40 aldeanos por cuadro en < 0,05 ms', () {
    final people = [for (final v in towns()) ...v.people].take(40).toList();
    final pose = VillagerPose();
    var best = double.infinity;
    for (var run = 0; run < 5; run++) {
      final sw = Stopwatch()..start();
      for (var f = 0; f < 200; f++) {
        for (final p in people) {
          Routine.pose(p, 6 + f * 0.01, 60, pose);
        }
      }
      best = math.min(best, sw.elapsedMicroseconds / 200);
    }
    // ignore: avoid_print
    print('rutina: $best µs por cuadro con 40 aldeanos');
    expect(best, lessThan(50));
  });

  group('reglas', () {
    late Village v;
    late Villager trader;
    setUp(() {
      v = towns().first;
      trader = v.people.firstWhere((p) => p.role == VillagerRole.trader);
    });

    test('trueque: hace falta lo que das y hay tope por día', () {
      final p = VillageProgress();
      final inv = Inventory();
      final o = VillageRules.offers(trader, v).first;
      expect(VillageRules.tradeBlocked(o, p, inv, 1), isNotNull);
      inv.add(o.give, o.giveCount * 5);
      for (var i = 0; i < VillageRules.tradesPerDay; i++) {
        expect(VillageRules.trade(o, trader, p, inv, 1), isTrue);
      }
      expect(VillageRules.trade(o, trader, p, inv, 1), isFalse);
      expect(inv.count(o.get), o.getCount * VillageRules.tradesPerDay);
      // Otro día, de nuevo.
      expect(VillageRules.trade(o, trader, p, inv, 2), isTrue);
    });

    test('amistad: charla una vez por día; abre ofertas y enseñanzas', () {
      final p = VillageProgress();
      VillageRules.talk(trader, v, p, 1, 10);
      VillageRules.talk(trader, v, p, 1, 11);
      expect(p.friendOf(trader.id), VillageRules.talkGain);
      expect(VillageRules.visibleOffers(trader, p), 1);
      p.addFriend(trader.id, 30);
      expect(VillageRules.visibleOffers(trader, p), 3);
      final sage = v.people.firstWhere((x) => x.role == VillagerRole.sage);
      final what = VillageRules.teachings(v).first;
      expect(VillageRules.teach(sage, p, what), isFalse);
      p.addFriend(sage.id, VillageRules.teachAt);
      expect(VillageRules.teach(sage, p, what), isTrue);
      expect(p.learned, contains(what));
    });

    test('encargos: traer y mostrar', () {
      final p = VillageProgress();
      final inv = Inventory();
      final bring = towns()
          .expand((v) => v.people)
          .firstWhere((x) => x.quest != null && !x.quest!.isShow);
      final q = bring.quest!;
      expect(VillageRules.turnIn(bring, p, inv, null), isNull,
          reason: 'sin aceptar');
      VillageRules.accept(bring, p);
      expect(VillageRules.turnIn(bring, p, inv, null), isNull,
          reason: 'sin materiales');
      inv.add(q.item!, q.count);
      expect(VillageRules.turnIn(bring, p, inv, null), isNotNull);
      expect(inv.count(q.item!), 0);
      expect(inv.count(q.rewardItem), q.rewardCount);
      expect(p.quests[q.id], QuestStatus.done);
      expect(p.friendOf(bring.id), VillageRules.questGain);

      final show = towns()
          .expand((v) => v.people)
          .firstWhere((x) => x.quest != null && x.quest!.isShow);
      final sq = show.quest!;
      VillageRules.accept(show, p);
      expect(VillageRules.turnIn(show, p, inv, (9999, 'nada')), isNull);
      final ok = sq.species != null ? (sq.species!, 'x') : (0, sq.family!);
      expect(VillageRules.turnIn(show, p, inv, ok), isNotNull);
    });

    test('liga: insignias en cualquier orden; consejo y campeón en orden', () {
      final league = world.league;
      final p = VillageProgress();
      expect(league.blocked(league.council.first, p), isNotNull);
      expect(league.blocked(league.champion, p), isNotNull);
      for (final m in league.masters.reversed) {
        expect(league.blocked(m, p), isNull);
        league.win(m, p);
      }
      expect(p.badges.length, 8);
      expect(league.blocked(league.masters.first, p), isNotNull);
      expect(league.blocked(league.champion, p), isNotNull);
      for (final c in league.council) {
        expect(league.blocked(c, p), isNull);
        league.win(c, p);
      }
      expect(league.blocked(league.champion, p), isNull);
      league.win(league.champion, p);
      expect(p.leagueWon, isTrue);
    });
  });

  group('legendarios', () {
    test('8, del #144 al #151, con hogar', () {
      expect([for (final l in legends) l.number],
          [144, 145, 146, 147, 148, 149, 150, 151]);
      expect(world.legendHomes.length, 8);
      final teachers = [
        for (var i = 0; i < 8; i++)
          if (legends[i].condition == LegendCondition.melody)
            world.legendHomes[i].teacherVillage,
      ];
      expect(teachers.every((t) => t != null), isTrue);
      // El 149 está en la ciudad.
      final city = world.village(world.league.cityId);
      expect(
        config.atlas!.distance(world.legendHomes[5].direction, city.direction),
        lessThan(30),
      );
    });

    test('cada cuerpo procedural se arma (fase 5)', () {
      for (final l in legends) {
        final m = CreatureMesh(CreatureGenome(l.species, 7));
        expect(m.main.vertexCount, greaterThan(50), reason: l.species.name);
        expect(m.glow.vertexCount, greaterThan(0), reason: l.species.name);
        expect(m.genome.size, inInclusiveRange(2.5, 6.0));
      }
    });

    test('luna llena el día 4 del ciclo', () {
      expect([for (var d = 0; d < 16; d++) if (Moon.isFull(d)) d], [4, 12]);
      expect(Moon.daysToFull(0), 4);
      expect(Moon.daysToFull(4), 0);
    });

    test('cada condición, a favor y en contra', () {
      bool met(int n, LegendContext c) => legendByNumber(n)!.met(c);
      expect(met(144, const LegendContext(day: 4, hour: 23)), isTrue);
      expect(met(144, const LegendContext(day: 5, hour: 23)), isFalse);
      expect(met(144, const LegendContext(day: 4, hour: 12)), isFalse);
      expect(met(146, const LegendContext(day: 0, hour: 18, learned: {'melodia_146'})), isTrue);
      expect(met(146, const LegendContext(day: 0, hour: 18)), isFalse);
      expect(met(146, const LegendContext(day: 0, hour: 12, learned: {'melodia_146'})), isFalse);
      expect(met(148, const LegendContext(day: 0, hour: 2, cloudCover: 0.7)), isTrue);
      expect(met(148, const LegendContext(day: 0, hour: 2, cloudCover: 0.2)), isFalse);
      expect(met(149, const LegendContext(day: 0, hour: 12, leagueWon: true)), isTrue);
      expect(met(149, const LegendContext(day: 0, hour: 12)), isFalse);
      expect(met(150, const LegendContext(day: 0, hour: 10, companionFamily: 'foxSpirits')), isTrue);
      expect(met(150, const LegendContext(day: 0, hour: 10, companionFamily: 'reef')), isFalse);
      expect(met(151, const LegendContext(day: 0, hour: 10, bondedSpecies: 50)), isTrue);
      expect(met(151, const LegendContext(day: 0, hour: 10, bondedSpecies: 49)), isFalse);
    });
  });

  test('el progreso va y vuelve por JSON', () {
    final p = VillageProgress()
      ..badges.addAll([1, 5])
      ..council.add(2)
      ..leagueWon = true
      ..friendship['a'] = 40
      ..talkedDay['a'] = 3
      ..quests['q'] = QuestStatus.accepted
      ..trades['t'] = (3, 2)
      ..learned.add('melodia_146')
      ..trainersBeaten['e'] = 3
      ..legendSeen.add(144)
      ..legendDefeated.add(149);
    final back = VillageProgress.fromJson(
        (jsonDecode(jsonEncode(p.toJson())) as Map).cast<String, Object?>());
    expect(back.toJson(), p.toJson());
  });

  test('duelos: el anfitrión de prueba avisa y no da premios', () {
    final lines = <String>[];
    var ended = false;
    PendingDuelHost(lines.add).requestDuel(
      DuelRequest(
        id: 'x',
        kind: DuelKind.trainer,
        title: 'Entrenador X',
        center: Vector3.zero(),
        zoneRadius: 6,
        team: const [DuelCreature(13, 5, 1)],
      ),
      (_) => ended = true,
    );
    expect(lines.single, contains('combate'));
    expect(ended, isFalse);
  });
}
