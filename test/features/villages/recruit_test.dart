import 'dart:convert';

import 'package:alas_del_reino/features/inventory/domain/item_catalog.dart';
import 'package:alas_del_reino/features/planet/domain/planet_config.dart';
import 'package:alas_del_reino/features/planet/domain/worldgen/atlas_builder.dart';
import 'package:alas_del_reino/features/villages/domain/recruit.dart';
import 'package:alas_del_reino/features/villages/domain/village.dart';
import 'package:alas_del_reino/features/villages/domain/village_planner.dart';
import 'package:alas_del_reino/features/villages/domain/village_progress.dart';
import 'package:flutter_test/flutter_test.dart';

/// `aldeas_y_liga.md` §15: reclutar aldeanos para tu base.
void main() {
  late VillageWorld world;

  setUpAll(() {
    final bare = PlanetConfig(seed: 42);
    world = VillagePlanner.build(bare.withAtlas(AtlasBuilder.build(bare)));
  });

  Iterable<(Village, Villager)> recruitable() sync* {
    for (final v in world.villages) {
      for (final p in v.people) {
        if (RecruitRules.canRecruit(v, p)) yield (v, p);
      }
    }
  }

  bool none(String _, int _) => false;
  bool all(String _, int _) => true;

  test('quién se puede mudar', () {
    expect(recruitable().length, greaterThan(50));
    for (final v in world.villages) {
      for (final p in v.people) {
        final ok = RecruitRules.canRecruit(v, p);
        if (p.role == VillagerRole.master || p.role == VillagerRole.sage) {
          expect(ok, isFalse);
        }
        if (!v.inhabited) expect(ok, isFalse);
      }
    }
  });

  test('lo que pide es fijo por semilla y tiene sentido', () {
    final kinds = <RecruitMissionKind>{};
    for (final (v, p) in recruitable()) {
      final a = RecruitRules.terms(world, v, p);
      final b = RecruitRules.terms(world, v, p);
      expect(a.pay, b.pay);
      expect(a.mission.text, b.mission.text);
      expect(a.pay[Items.madera], inInclusiveRange(8, 12));
      expect(a.pay[Items.cuerda], inInclusiveRange(2, 4));
      for (final id in a.pay.keys) {
        expect(Items.of(id).name, isNotEmpty);
      }
      final m = a.mission;
      kinds.add(m.kind);
      switch (m.kind) {
        case RecruitMissionKind.fetch:
          expect(m.count, greaterThan(0));
          expect(Items.of(m.item!).name, isNotEmpty);
        case RecruitMissionKind.visit:
          final o = world.village(m.village);
          expect(o.inhabited, isTrue);
          expect(o.id, isNot(v.id));
          expect(m.text, contains(o.name));
        case RecruitMissionKind.read:
          final o = world.village(m.village);
          expect(o.kind, VillageKind.ruin);
          expect(m.text, contains(o.name));
      }
    }
    expect(kinds, hasLength(3));
  });

  test('amistad, pago y misión', () {
    final (v, p) = recruitable().first;
    final t = RecruitRules.terms(world, v, p);
    final pr = VillageProgress();
    for (final way in RecruitWay.values) {
      expect(RecruitRules.blocked(way, t, p, pr, has: all), isNotNull);
    }
    pr.addFriend(p.id, RecruitRules.listenFrom);
    expect(RecruitRules.blocked(RecruitWay.payment, t, p, pr, has: none),
        contains('Te falta'));
    expect(RecruitRules.blocked(RecruitWay.payment, t, p, pr, has: all), isNull);
    expect(RecruitRules.blocked(RecruitWay.mission, t, p, pr, has: all),
        'Primero acepta la misión');
    pr.recruitMissions.add(p.id);
    final m = t.mission;
    switch (m.kind) {
      case RecruitMissionKind.fetch:
        expect(RecruitRules.blocked(RecruitWay.mission, t, p, pr, has: none),
            isNotNull);
        expect(RecruitRules.blocked(RecruitWay.mission, t, p, pr, has: all),
            isNull);
        expect(RecruitRules.cost(RecruitWay.mission, t), {m.item: m.count});
      case RecruitMissionKind.visit:
        expect(RecruitRules.blocked(RecruitWay.mission, t, p, pr, has: all),
            isNotNull);
        pr.visited.add(m.village);
        expect(RecruitRules.blocked(RecruitWay.mission, t, p, pr, has: none),
            isNull);
      case RecruitMissionKind.read:
        pr.lore.add('estela:${m.village}:1');
        expect(RecruitRules.blocked(RecruitWay.mission, t, p, pr, has: none),
            isNull);
    }
    expect(RecruitRules.blocked(RecruitWay.friendship, t, p, pr, has: all),
        isNotNull);
    pr.addFriend(p.id, 100);
    expect(RecruitRules.blocked(RecruitWay.friendship, t, p, pr, has: none),
        isNull);
    expect(RecruitRules.cost(RecruitWay.friendship, t), isEmpty);
    expect(RecruitRules.cost(RecruitWay.payment, t), t.pay);
  });

  test('se muda con su raza y su aspecto', () {
    for (final (v, p) in recruitable().take(40)) {
      final r = RecruitRules.recruitOf(world, v, p, RecruitWay.payment);
      final folk = world.roster[p.folk >= 0 ? p.folk : v.folk];
      expect(folk.alive, isTrue);
      expect(r.villagerId, p.id);
      expect(r.villageId, v.id);
      expect(r.folk, folk.id);
      expect(r.folkName, folk.name);
      expect(r.skin, folk.skin);
      expect(r.tall, folk.height);
      expect(r.wide, folk.girth);
      expect(r.tint, p.tint);
      expect(r.trade, isNotEmpty);
      expect(r.craft, RecruitRules.craft(world, v, p));
      if (p.role == VillagerRole.trader) expect(r.craft, RecruitCraft.weaver);
    }
    final crafts = {
      for (final (v, p) in recruitable()) RecruitRules.craft(world, v, p),
    };
    expect(crafts, hasLength(RecruitCraft.values.length));
    final (r, g, b) = RecruitLook.headTint(RecruitLook.meshSkin);
    expect(r, closeTo(1, 1e-9));
    expect(g, closeTo(1, 1e-9));
    expect(b, closeTo(1, 1e-9));
  });

  test('la misión aceptada se guarda', () {
    final pr = VillageProgress()..recruitMissions.addAll(['a:1:2', 'b:3:4']);
    final back = VillageProgress.fromJson(
      jsonDecode(jsonEncode(pr.toJson())) as Map<String, Object?>,
    );
    expect(back.recruitMissions, {'a:1:2', 'b:3:4'});
    expect(VillageProgress.fromJson(const {}).recruitMissions, isEmpty);
  });
}
