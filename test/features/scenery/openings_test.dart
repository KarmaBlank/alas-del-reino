import 'dart:math' as math;
import 'dart:typed_data';

import 'package:alas_del_reino/features/digging/data/cave_surface_openings.dart';
import 'package:alas_del_reino/features/digging/data/dig_base.dart';
import 'package:alas_del_reino/features/digging/domain/cave_field.dart';
import 'package:alas_del_reino/features/digging/domain/cave_geology.dart';
import 'package:alas_del_reino/features/digging/domain/cave_surface.dart';
import 'package:alas_del_reino/features/digging/domain/cave_world_v3.dart';
import 'package:alas_del_reino/features/digging/domain/voxel_grid.dart';
import 'package:alas_del_reino/features/planet/domain/planet_config.dart';
import 'package:alas_del_reino/features/planet/domain/surface_openings.dart';
import 'package:alas_del_reino/features/planet/domain/terrain_lod.dart';
import 'package:alas_del_reino/features/planet/domain/terrain_sampler.dart';
import 'package:alas_del_reino/features/resources/data/small_node_field.dart';
import 'package:alas_del_reino/features/scenery/data/plant_generator.dart';
import 'package:alas_del_reino/features/scenery/data/scenery_objects.dart';
import 'package:alas_del_reino/features/scenery/data/scenery_placement.dart';
import 'package:alas_del_reino/features/scenery/data/scenery_records.dart';
import 'package:alas_del_reino/features/vegetation/data/grass_tile_data.dart';
import 'package:alas_del_reino/features/vegetation/data/grass_tile_mesh.dart';
import 'package:alas_del_reino/features/vegetation/domain/grass_tile_grid.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';


/// Nada flota sobre las bocas (el dueño, 2026-12-17: árboles, matas y un
/// piso de pasto colgado cruzando una grieta). `scenery_v2.md` §2,
/// `grass_v2.md`.
void main() {
  const config = PlanetConfig(seed: 42);
  final sea = config.radius;
  final sampler = TerrainSampler(config);
  final top = config.maxElevation;
  final base = DigBase.of(config);
  final world = CaveWorldV3(CaveGeology(42, sea), (x, y, z) {
    final uv = VoxelGrid.faceUv(Vector3(x, y, z).normalized());
    final g = base.at(uv.face, uv.u, uv.v);
    return g.wet ? sea : g.radius;
  });
  final field = CaveField(42, sea)..v3 = world;
  // Las bocas v3 y los barrancos (`cuevas_v3.md` §5.2), sin depender de
  // `ALAS_CUEVAS_V3`.
  final openings = CaveSurfaceOpenings(CaveSurface(42, field, (d) {
    final uv = VoxelGrid.faceUv(d);
    final g = base.at(uv.face, uv.u, uv.v);
    return g.wet ? sea : g.radius;
  }));
  double ground(Vector3 d) =>
      config.radius + sampler.sample(d.x, d.y, d.z).elevation * top;

  // Las bocas de las primeras regiones con boca (como cave_open_test).
  final mouths = <Vector3>[];
  for (var t = 0; mouths.length < 8 && t < 300; t++) {
    final r = (t % 6, 4 + (t * 7) % 40, 4 + (t * 13) % 40);
    for (final m in world.network(r.$1, r.$2, r.$3).mouths) {
      mouths.add(Vector3(m.$1, m.$2, m.$3).normalized());
    }
  }

  test('ni árbol, ni mata, ni roca con su huella sobre una boca', () {
    expect(mouths.length, greaterThanOrEqualTo(6));
    final level = sceneryPatchLevel(config);
    final measures = measureAllPlants(config.seed);
    final keys = <PatchKey>{};
    for (final m in mouths) {
      final uv = VoxelGrid.faceUv(m);
      final size = 2 / (1 << level);
      final x = ((uv.u + 1) / size).floor(), y = ((uv.v + 1) / size).floor();
      for (var dx = -1; dx <= 1; dx++) {
        for (var dy = -1; dy <= 1; dy++) {
          final n = 1 << level;
          if (x + dx < 0 || y + dy < 0 || x + dx >= n || y + dy >= n) continue;
          keys.add(PatchKey(uv.face, level, x + dx, y + dy));
        }
      }
    }
    var placed = 0, without = 0;
    for (final k in keys) {
      final p = placeScenery(sampler, k,
          near: true, measures: measures, openings: openings);
      final all = placeScenery(sampler, k,
          near: true, measures: measures, openings: _None());
      placed += p.plants.length + p.understory.length + p.rocks.length;
      without += all.plants.length + all.understory.length + all.rocks.length;
      for (final (r, rock) in [
        (p.plants, false),
        (p.understory, false),
        (p.rocks, true),
      ]) {
        for (var off = 0; off < r.length; off += recordStride) {
          final xa = Vector3(r[off], r[off + 1], r[off + 2]);
          final up = Vector3(r[off + 4], r[off + 5], r[off + 6]);
          final at = Vector3(r[off + 12], r[off + 13], r[off + 14]);
          final double radius;
          if (rock) {
            radius = 0.9 * up.length;
          } else {
            final proto = r[off + 28].round();
            final kind = plantKindOf(proto);
            final m = measurePlant(kind, config.seed, proto - plantPrototype(kind, 0));
            radius = plantFootprint(kind, m, xa.length);
          }
          final (e1, _, e2) = frameAround(up.normalized(), 0);
          for (var s = 0; s <= 12; s++) {
            final a = s * math.pi / 6;
            final q = s == 12 ? at : at + (e1 * math.cos(a) + e2 * math.sin(a)) * radius;
            final d = q.normalized();
            expect(openings.openAt(d.x, d.y, d.z, ground(d)), isFalse,
                reason: '${rock ? 'roca' : plantKindOf(r[off + 28].round()).name} '
                    'sobre una boca');
          }
        }
      }
    }
    // El filtro hizo algo (si no, el test no prueba nada).
    expect(placed, lessThan(without));
  });

  test('desde adentro de la grieta: ninguna brizna ni flor con aire debajo', () {
    final grid = GrassTileGrid(
      radius: config.radius,
      maxLevel: config.maxLevel,
      patchResolution: config.patchResolution,
    );
    final quadSize = config.radius * (math.pi / 2) / (1 << config.maxLevel) /
        config.patchResolution;
    final mesh = buildGrassTileMesh(quadSize: quadSize);
    // Las raíces de todas las briznas y flores de la tesela (a, b).
    final roots = <(double, double)>{
      for (var v = 0; v < mesh.vertexCount; v++)
        (mesh.positions[v * 3], mesh.positions[v * 3 + 2]),
    };
    var overAir = 0, tiles = 0, masked = 0;
    for (final m in mouths) {
      for (final t in grid.around(m * sea, CaveWorldV3.mouthRadius + 3)) {
        final d = buildGrassTile(sampler, grid, t.id, openings: openings);
        // Sin máscara, para tener el suelo de la tesela.
        final raw = buildGrassTile(sampler, grid, t.id);
        if (raw == null) continue;
        tiles++;
        final mask = d == null ? 0xFFFF : d[25].floor();
        if (mask != 0) masked++;
        final origin = Vector3(raw[12], raw[13], raw[14]);
        final along = Vector3(raw[0], raw[1], raw[2]);
        final up = Vector3(raw[4], raw[5], raw[6]);
        final across = Vector3(raw[8], raw[9], raw[10]);
        final h = [for (var k = 0; k < 9; k++) raw[16 + k]];
        for (final (a, b) in roots) {
          final p = grassGroundAt(origin, along, across, up, h, a, b);
          if (!openings.openAt(p.x, p.y, p.z, p.length)) continue;
          overAir++;
          final ci = math.min((a * 2).floor(), 3), cj = math.min((b * 2).floor(), 3);
          expect(mask & (1 << (cj * 4 + ci)), isNot(0),
              reason: 'brizna en ($a, $b) de la tesela ${t.id} sobre el aire');
        }
      }
    }
    // ignore: avoid_print
    print('$tiles teselas junto a ${mouths.length} bocas, $masked con '
        'máscara, $overAir raíces sobre el aire (todas apagadas)');
    expect(overAir, greaterThan(0));
  });

  test('ni mata, ni rama, ni guijarro que se recoge sobre una boca', () {
    final small = SmallNodeField(sampler);
    var kept = 0, all = 0, hanging = 0;
    final keys = <int>{
      for (final m in mouths)
        ...small.chunkKeysAround(m * sea, CaveWorldV3.mouthRadius + 3),
    };
    for (final k in keys) {
      kept += small.buildNow(k, openings: openings).length;
      final raw = small.buildNow(k, openings: _None());
      all += raw.length;
      for (final n in raw) {
        final d = n.base.normalized();
        if (openings.openAt(d.x, d.y, d.z, ground(d))) hanging++;
      }
      for (final n in small.buildNow(k, openings: openings)) {
        final d = n.base.normalized();
        expect(openings.openAt(d.x, d.y, d.z, ground(d)), isFalse,
            reason: '${n.kind.name} sobre una boca');
      }
    }
    // ignore: avoid_print
    print('$all cosas en ${keys.length} trozos: $hanging colgaban; quedan $kept');
    expect(hanging, greaterThan(0));
    expect(all - kept, greaterThanOrEqualTo(hanging));
  });

  test('un hueco que empieza en la tesela de al lado apaga el borde', () {
    // Llano: el hueco empieza 0,1 u más allá del borde a = 2.
    final origin = Vector3(0, sea, 0);
    final mask = grassOpenMask(_Beyond(2.1), origin, Vector3(1, 0, 0),
        Vector3(0, 0, 1), Vector3(0, 1, 0), List.filled(9, 0.0));
    for (var cj = 0; cj < 4; cj++) {
      expect(mask & (1 << (cj * 4 + 3)), isNot(0), reason: 'borde, fila $cj');
      expect(mask & (1 << (cj * 4)), 0, reason: 'lejos, fila $cj');
    }
  });

  test('la densidad y la máscara van juntas sin perderse', () {
    final v = Float32List(1)..[0] = packGrassDensity(0.73, 0xFFFE);
    expect(v[0].floor(), 0xFFFE);
    expect(v[0] - v[0].floor(), closeTo(0.73, 1 / 256));
  });
}

class _None implements SurfaceOpenings {
  @override
  bool anyNear(double x, double y, double z, double reach) => false;
  @override
  bool openAt(double x, double y, double z, double ground) => false;
}

/// Todo abierto desde x = [from] (u) en adelante.
class _Beyond implements SurfaceOpenings {
  _Beyond(this.from);
  final double from;
  @override
  bool anyNear(double x, double y, double z, double reach) => true;
  @override
  bool openAt(double x, double y, double z, double ground) => x >= from;
}
