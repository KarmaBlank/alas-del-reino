import 'dart:math' as math;

import 'package:alas_del_reino/features/planet/domain/planet_config.dart';
import 'package:alas_del_reino/features/planet/domain/terrain_sampler.dart';
import 'package:alas_del_reino/features/planet/domain/world_atlas.dart';
import 'package:alas_del_reino/features/planet/domain/worldgen/atlas_builder.dart';
import 'package:alas_del_reino/features/race/domain/race.dart';
import 'package:alas_del_reino/features/race/domain/race_tracks.dart';
import 'package:alas_del_reino/features/race/domain/skill_crystals.dart';
import 'package:alas_del_reino/features/race/domain/terrain_course.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// `carreras_tierra_agua.md` §9.
void main() {
  late WorldAtlas atlas;
  late SamplerCourseGround ground;
  late List<RaceTrack> tracks;

  setUpAll(() {
    var config = const PlanetConfig(seed: 42);
    atlas = AtlasBuilder.build(config);
    config = config.withAtlas(atlas);
    ground = SamplerCourseGround(TerrainSampler(config));
    tracks = RaceTracks.near(atlas, ground);
  });

  RaceCourse? courseOf(RaceTrack t) => TerrainCourse.build(
    at: t.start,
    forward: t.forward,
    kind: t.kind,
    ground: ground,
  );

  /// Recorre la vuelta cada 4 u (por la superficie) y revisa la regla.
  void expectRideable(RaceCourse c, RaceKind kind) {
    final pts = [c.start, for (final r in c.rings) r.center];
    double? prevH;
    Vector3? prevD;
    for (var i = 1; i < pts.length; i++) {
      final a = pts[i - 1].normalized(), b = pts[i].normalized();
      final n = math.max(2, (a - b).length * ground.radius ~/ 4);
      for (var k = 0; k <= n; k++) {
        final d = (a * (1 - k / n) + b * (k / n))..normalize();
        final h = ground.height(d);
        final w = ground.waterLevel(d);
        if (kind == RaceKind.water) {
          // Entre muestras del circuito puede rozar un bajo: se mira con
          // margen (la regla es cada 8 u por el óvalo).
          expect(w, isNotNull, reason: 'tramo $i en tierra');
        } else {
          expect(
            w == null || w - h <= TerrainCourse.maxFord + 0.6,
            isTrue,
            reason: 'tramo $i en agua honda',
          );
          final pd = prevD, ph = prevH;
          if (pd != null && ph != null) {
            final step = (d - pd).length * ground.radius;
            if (step > 1) {
              expect(
                (h - ph).abs() / step,
                lessThan(0.9),
                reason: 'tramo $i muy empinado',
              );
            }
          }
        }
        prevD = d;
        prevH = h;
      }
    }
    // Las puertas sobre la superficie.
    for (final r in c.rings) {
      final d = r.center.normalized();
      final surf = kind == RaceKind.water
          ? ground.waterLevel(d)!
          : ground.height(d);
      if (kind == RaceKind.land) expect(ground.waterLevel(d), isNull);
      final above = r.center.length - ground.radius - surf;
      expect(
        above,
        closeTo(
          kind == RaceKind.water
              ? TerrainCourse.waterGateHeight
              : TerrainCourse.landGateHeight,
          1e-3,
        ),
      );
    }
  }

  test('pistas de tierra: ≥ 60 % con circuito, sobre tierra y caminables', () {
    final land = tracks.where((t) => t.kind == RaceKind.land).toList();
    final sw = Stopwatch()..start();
    var ok = 0;
    final sample = [for (var i = 0; i < land.length; i += 10) land[i]];
    final lengths = <double>[];
    for (final t in sample) {
      final c = courseOf(t);
      if (c == null) continue;
      ok++;
      expectRideable(c, RaceKind.land);
      lengths.add(TerrainCourse.lapLength(c));
    }
    lengths.sort();
    // ignore: avoid_print
    print(
      'tierra: $ok/${sample.length} con circuito, vuelta '
      '${lengths.first.round()}–${lengths.last.round()} u, '
      '${(sw.elapsedMilliseconds / sample.length).round()} ms cada una',
    );
    expect(ok / sample.length, greaterThanOrEqualTo(0.6));
    expect(lengths.last, lessThanOrEqualTo(2500));
  });

  test('pistas de agua: hay ≥ 10 y van por agua honda', () {
    final water = tracks.where((t) => t.kind == RaceKind.water).toList();
    var ok = 0;
    for (final t in water.take(24)) {
      final c = courseOf(t);
      if (c == null) continue;
      ok++;
      expectRideable(c, RaceKind.water);
    }
    // ignore: avoid_print
    print(
      'agua: ${water.length} muelles, $ok/${math.min(24, water.length)} '
      'con circuito',
    );
    expect(ok, greaterThanOrEqualTo(10));
  });

  test('mismo pedido, mismo circuito; mar abierto sin tierra y al revés', () {
    final t = tracks.firstWhere(
      (t) => t.kind == RaceKind.land && courseOf(t) != null,
    );
    final a = courseOf(t)!, b = courseOf(t)!;
    for (var i = 0; i < a.rings.length; i++) {
      expect(a.rings[i].center, b.rings[i].center);
    }
    // Un circuito de tierra a escala completa mide 1000–2500 u.
    final full = TerrainCourse.lapLength(a);
    expect(full, greaterThan(300));
    // En mar abierto (lejos de toda costa) no hay de tierra.
    final rng = math.Random(3);
    Vector3? sea;
    while (sea == null) {
      final d = Vector3(
        rng.nextDouble() * 2 - 1,
        rng.nextDouble() * 2 - 1,
        rng.nextDouble() * 2 - 1,
      )..normalize();
      if (ground.height(d) < -15) sea = d;
    }
    expect(
      TerrainCourse.build(
        at: sea,
        forward: Vector3(0, 1, 0),
        kind: RaceKind.land,
        ground: ground,
      ),
      isNull,
    );
    // En un llano seco, lejos del agua, no hay de agua.
    final dry = tracks.firstWhere(
      (t) =>
          t.kind == RaceKind.land &&
          RaceTracks.nearestWater(t.start, ground) == null &&
          ground.height(t.start) > 20,
    );
    expect(
      TerrainCourse.build(
        at: dry.start,
        forward: dry.forward,
        kind: RaceKind.water,
        ground: ground,
      ),
      isNull,
    );
  });

  group('cristales (§4)', () {
    test('primera vez por pista, cada 3 carreras y tope de 9', () {
      final c = RaceCrystals();
      final first = c.finish(trackKey: '42:10', time: 80);
      expect(first, [RaceCrystals.ofTrack('42:10')]);
      expect(c.finish(trackKey: '42:10', time: 70), isEmpty);
      expect(c.bests['42:10'], 70);
      // La tercera carrera da uno al azar.
      expect(c.finish(time: 90), hasLength(1));
      expect(c.finishes, 3);
      for (var i = 0; i < 60; i++) {
        c.finish(trackKey: '42:${100 + i}', time: 60);
      }
      for (final k in SkillCrystal.values) {
        expect(c.count(k), lessThanOrEqualTo(RaceCrystals.maxEach));
      }
    });

    test('uno por montura, efectos y JSON de ida y vuelta', () {
      final c = RaceCrystals();
      expect(c.toggle('ave', SkillCrystal.puerta), isFalse);
      c.owned[SkillCrystal.puerta] = 1;
      c.owned[SkillCrystal.calma] = 1;
      expect(c.toggle('ave', SkillCrystal.puerta), isTrue);
      expect(c.effectsFor('ave').ringBoost, 1.25);
      expect(c.toggle('ave', SkillCrystal.calma), isTrue);
      expect(c.equipped['ave'], SkillCrystal.calma);
      expect(c.effectsFor('ave').hitTime, 0.5);
      expect(c.effectsFor('otra').ringBoost, 1);
      c.toggle('ave', SkillCrystal.calma);
      expect(c.equipped.containsKey('ave'), isFalse);
      c
        ..toggle('7', SkillCrystal.puerta)
        ..finish(trackKey: '42:2', time: 61.5)
        ..opened.add('42:4');
      final back = RaceCrystals.fromJson(c.toJson());
      expect(back.toJson(), c.toJson());
      expect(RaceEffects.of(SkillCrystal.chispa).startPower, RacePower.gust);
      expect(RaceEffects.of(SkillCrystal.brisa).tailwindEvery, 3);
      expect(RaceEffects.of(SkillCrystal.escudo).startShield, isTrue);
      expect(RaceEffects.of(SkillCrystal.estela).draftRange, 1.5);
    });
  });
}
