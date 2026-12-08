import 'package:alas_del_reino/features/planet/domain/planet_config.dart';
import 'package:alas_del_reino/features/planet/domain/terrain_sampler.dart';
import 'package:alas_del_reino/features/planet/domain/worldgen/atlas_builder.dart';
import 'package:alas_del_reino/features/race/domain/altar_races.dart';
import 'package:alas_del_reino/features/race/domain/race_tracks.dart';
import 'package:alas_del_reino/features/race/domain/terrain_course.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// El panel del altar (`carreras_tierra_agua.md` §5.1).
void main() {
  late SamplerCourseGround ground;
  late List<RaceTrack> tracks;

  setUpAll(() {
    var config = const PlanetConfig(seed: 42);
    final atlas = AtlasBuilder.build(config);
    config = config.withAtlas(atlas);
    ground = SamplerCourseGround(TerrainSampler(config));
    tracks = RaceTracks.near(atlas, ground);
  });

  Vector3 onGround(Vector3 dir) =>
      dir.normalized() * (ground.radius + ground.height(dir));

  test('el rumbo sale del lugar: tangente, el mismo cada vez', () {
    final at = onGround(tracks.first.start);
    final f = AltarRaces.forwardAt(at);
    expect(f.length, closeTo(1, 1e-6));
    expect(f.dot(at.normalized()).abs(), lessThan(1e-6));
    expect(AltarRaces.forwardAt(at.clone()), f);
    // Moverlo menos de media unidad no lo cambia; otro lugar, otro rumbo.
    final moved = at + Vector3(0.2, -0.1, 0.1);
    expect(AltarRaces.forwardAt(moved).distanceTo(f), lessThan(0.02));
    final other = AltarRaces.forwardAt(onGround(tracks[7].start));
    expect(other.distanceTo(f), greaterThan(1e-3));
  });

  test('desde una base junto al agua: tierra desde el altar y agua cerca', () {
    // Bases junto a las pistas que tienen muelle (tierra y agua cerca).
    final both = <int>{
      for (final t in tracks.where((t) => t.kind == RaceKind.water)) t.siteId,
    };
    final homes = [
      for (final t in tracks)
        if (t.kind == RaceKind.land && both.contains(t.siteId)) t,
    ].take(8).toList();
    expect(homes, isNotEmpty);
    var land = 0, water = 0;
    for (final t in homes) {
      final at = onGround(t.start);
      final p = AltarRaces.plan(at, ground);
      expect(p.air.at, at);
      final l = p.land;
      if (l != null) {
        land++;
        expect(l.at, at);
        expect(l.forward.dot(at.normalized()).abs(), lessThan(1e-6));
      }
      final w = p.water;
      if (w != null) {
        water++;
        final d = w.at.normalized();
        final probe = ground.probe(d);
        expect(probe.water, isNotNull);
        expect(
          probe.water! - probe.height,
          greaterThanOrEqualTo(TerrainCourse.minDepth),
        );
        // Sale en la superficie del agua, a ≤ 400 u del altar.
        expect(w.at.length, closeTo(ground.radius + probe.water!, 1e-2));
        expect(w.at.distanceTo(at), lessThan(RaceTracks.waterReach + 40));
      }
      // Lo mismo dos veces.
      final again = AltarRaces.plan(at, ground);
      expect(again.land?.forward, p.land?.forward);
      expect(again.water?.at, p.water?.at);
    }
    // ignore: avoid_print
    print('altar: ${homes.length} bases, tierra $land, agua $water');
    expect(land, greaterThan(0));
    expect(water, greaterThan(0));
  });

  test('en tierra seca lejos del agua no hay carrera de agua', () {
    final dry = tracks
        .where((t) => t.kind == RaceKind.land)
        .firstWhere((t) => RaceTracks.nearestWater(t.start, ground) == null);
    expect(AltarRaces.plan(onGround(dry.start), ground).water, isNull);
  });

  test('el rumbo en palabras, respecto de la cámara', () {
    final me = Vector3(0, 100, 0);
    final ahead = Vector3(0, 0, -1);
    // Como la cámara: derecha = arriba × adelante.
    final right = Vector3(0, 1, 0).cross(ahead);
    Vector3 at(Vector3 d) => me + d * 5;
    expect(AltarRaces.bearing(me, at(ahead), ahead), 'adelante');
    expect(AltarRaces.bearing(me, at(right), ahead), 'a la derecha');
    expect(AltarRaces.bearing(me, at(-right), ahead), 'a la izquierda');
    expect(AltarRaces.bearing(me, at(-ahead), ahead), 'atrás');
    expect(
      AltarRaces.bearing(me, at(ahead + right), ahead),
      'adelante a la derecha',
    );
  });
}
