import 'dart:convert';

import 'package:alas_del_reino/features/creatures/domain/creature_family.dart';
import 'package:alas_del_reino/features/planet/domain/planet_config.dart';
import 'package:alas_del_reino/features/planet/domain/terrain_sampler.dart';
import 'package:alas_del_reino/features/planet/domain/worldgen/atlas_builder.dart';
import 'package:alas_del_reino/features/villages/domain/arenas.dart';
import 'package:alas_del_reino/features/villages/domain/duel.dart';
import 'package:alas_del_reino/features/villages/domain/village.dart';
import 'package:alas_del_reino/features/villages/domain/village_planner.dart';
import 'package:alas_del_reino/features/villages/domain/village_progress.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// `carreras_tierra_agua.md` §6 y §9.
void main() {
  const bare = PlanetConfig(seed: 42);
  late PlanetConfig config;
  late VillageWorld world;
  late TerrainSampler sampler;
  late List<Arena> arenas;

  setUpAll(() {
    config = bare.withAtlas(AtlasBuilder.build(bare));
    sampler = TerrainSampler(config);
    world = VillagePlanner.build(config);
    arenas = Arenas.plan(world, sampler);
  });

  test('una por aldea, fuera de su radio y en llano', () {
    // Solo las de la liga tienen arena (§14.2).
    final towns = world.villages.where((v) => v.leagueSite).toList();
    // ignore: avoid_print
    print('arenas: ${arenas.length} de ${towns.length} aldeas');
    expect(arenas.length, greaterThanOrEqualTo(towns.length * 0.6));
    final ids = <int>{};
    for (final a in arenas) {
      expect(ids.add(a.villageId), isTrue, reason: 'una por aldea');
      final v = world.villages.firstWhere((v) => v.id == a.villageId);
      expect(v.kind, isNot(VillageKind.camp));
      final dist =
          Vector3(v.x, v.y, v.z).normalized().angleTo(a.direction) *
          config.radius;
      expect(dist, greaterThanOrEqualTo(v.radius + Arena.radius));
      expect(dist, lessThanOrEqualTo(Arenas.maxDistance + 1));
      final hc = sampler.elevation(a.x, a.y, a.z) * config.maxElevation;
      expect(hc, closeTo(a.ground, 1e-6));
      expect(sampler.lakeLevel(a.x, a.y, a.z), isNull);
    }
    // Determinista.
    final again = Arenas.plan(world, sampler);
    expect(again.map((a) => a.direction.x), arenas.map((a) => a.direction.x));
  });

  test('el guardián es de tierra, con el nivel de la región + 5', () {
    for (final a in arenas) {
      final s = speciesByNumber(a.guardian.species)!;
      expect(s.aquatic, isFalse);
      expect(s.plan == BodyPlan.quadruped || s.plan == BodyPlan.biped, isTrue);
      expect(a.guardian.level, inInclusiveRange(10, 45));
      final v = world.villages.firstWhere((v) => v.id == a.villageId);
      expect(a.guardian.level, Arenas.levelAt(v, sampler));
    }
    final r = Arenas.request(arenas.first, config.radius);
    expect(r.kind, DuelKind.arena);
    expect(r.zoneRadius, Arena.radius);
    expect(r.center.length, closeTo(config.radius + arenas.first.ground, 0.01));
  });

  test('una vez por día y el progreso de ida y vuelta', () {
    final a = arenas.first;
    final p = VillageProgress();
    expect(Arenas.blocked(a, p, 3), isNull);
    final prize = Arenas.win(a, p, 3, 0.9);
    expect(prize, {'escama': 2, 'cristal': 1});
    expect(Arenas.win(a, VillageProgress(), 3, 0.1)['cristal'], 2);
    expect(Arenas.blocked(a, p, 3), isNotNull);
    expect(Arenas.blocked(a, p, 4), isNull);
    final back = VillageProgress.fromJson(
      jsonDecode(jsonEncode(p.toJson())) as Map<String, Object?>,
    );
    expect(back.arenaDay, {a.key: 3});
  });
}
