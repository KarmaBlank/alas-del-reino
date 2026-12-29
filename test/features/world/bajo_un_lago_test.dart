import 'dart:math' as math;

import 'package:alas_del_reino/features/digging/data/cave_v3_switch.dart';
import 'package:alas_del_reino/features/digging/data/dig_base.dart';
import 'package:alas_del_reino/features/digging/domain/dig_materials.dart';
import 'package:alas_del_reino/features/digging/domain/voxel_grid.dart';
import 'package:alas_del_reino/features/flight/domain/flight_input.dart';
import 'package:alas_del_reino/features/flight/domain/flight_physics.dart';
import 'package:alas_del_reino/features/flight/domain/flight_state.dart';
import 'package:alas_del_reino/features/liquid/data/planet_liquid_terrain.dart';
import 'package:alas_del_reino/features/liquid/domain/liquid_sim.dart';
import 'package:alas_del_reino/features/planet/domain/planet_config.dart';
import 'package:alas_del_reino/features/planet/domain/terrain_sampler.dart';
import 'package:alas_del_reino/features/planet/domain/world_atlas.dart';
import 'package:alas_del_reino/features/planet/domain/worldgen/atlas_builder.dart';
import 'package:alas_del_reino/features/world/data/planet_flight_world.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// Las cuevas debajo de los lagos (`water.md` §22): el agua del lago
/// termina en su lecho.
void main() {
  const bare = PlanetConfig(seed: 42);
  final config = bare.withAtlas(AtlasBuilder.build(bare));
  final s = TerrainSampler(config);
  final base = DigBase(s);
  final caves = caveFieldOf(config, base);
  final lakes = s.atlas!.landmarksNear(Vector3(0, 1, 0), 60000,
      kinds: {LandmarkKind.mountainLake});

  /// Una cueva bajo un lago: la dirección, el radio de su piso y el del
  /// lecho.
  (Vector3, double, double) find() {
    final rnd = math.Random(3);
    for (final l in lakes) {
      final c = Vector3(l.x, l.y, l.z);
      final a = c.cross(Vector3(0.3, 0.2, 0.9)).normalized(), b = c.cross(a);
      for (var k = 0; k < 40; k++) {
        final an = rnd.nextDouble() * 2 * math.pi;
        final r = l.radius * math.sqrt(rnd.nextDouble()) / config.radius;
        final d = (c + a * (math.cos(an) * r) + b * (math.sin(an) * r))
            .normalized();
        final uv = VoxelGrid.faceUv(d);
        final g = base.at(uv.face, uv.u, uv.v);
        if (!g.wet) continue;
        double at(double h) {
          final p = d * (g.radius - h);
          return caves.density(p.x, p.y, p.z, g.radius);
        }

        for (var h = 15.0; h < 70; h += 0.5) {
          if (at(h) >= -0.5) continue;
          while (at(h) < 0) {
            h += 0.1;
          }
          return (d, g.radius - h, g.radius);
        }
      }
    }
    throw StateError('sin cueva bajo un lago');
  }

  test('en una cueva bajo un lago se camina: ni nada ni sube al lago', () {
    final (d, feet, bed) = find();
    final w = PlanetFlightWorld(s)..voxelGround = (_) => feet;
    expect(w.isWater(d), isTrue, reason: 'arriba hay un lago');
    w.underBed = (x) => feet < bed - 1;
    final p = FlightPhysics(world: w, canFly: false);
    final st = FlightState(
      position: d * (feet + p.tuning.groundOffset),
      forward: d.cross(Vector3(0.1, 0.9, 0.3)).normalized(),
    )..mode = MotionMode.grounded;
    for (var k = 0; k < 240; k++) {
      p.step(st, const FlightInput(), 1 / 120);
    }
    expect(st.position.length - feet, closeTo(p.tuning.groundOffset, 0.05));
    expect(st.inWater, isFalse);
    // Desde el lago, sigue siendo agua.
    w.underBed = (_) => false;
    expect(w.surfaceRadius(d), greaterThan(bed));
  });

  test('un hueco hondo junto al lago queda seco; el de la orilla se llena',
      () {
    final terrain = PlanetLiquidTerrain(s, (_) => null);
    final l = lakes.first, c = Vector3(l.x, l.y, l.z);
    final a = c.cross(Vector3(0.3, 0.2, 0.9)).normalized();
    int? dry, wet;
    for (var r = 0.0; r < l.radius * 1.3; r += 0.07) {
      final col =
          VoxelGrid.columnAt((c + a * (r / config.radius)).normalized());
      if (terrain.sourceTop(col) != null) {
        wet = col;
      } else if (wet != null) {
        dry = col;
        break;
      }
    }
    int fill(int layer) {
      final cell = VoxelGrid.cellKey(dry!, layer);
      final t = PlanetLiquidTerrain(
          s, (x) => x == cell ? DigMaterial.air : null);
      final sim = LiquidSim(t)..wake(cell);
      for (var k = 0; k < 20; k++) {
        t.beginFrame();
        sim.runTicks(1);
      }
      return sim.storedAt(cell);
    }

    expect(fill(terrain.naturalTop(dry!) - 200), 0);
    expect(fill(terrain.sourceTop(wet!)!), LiquidSim.full);
  });
}
