import 'dart:math' as math;
import 'dart:typed_data';

import 'package:alas_del_reino/features/planet/domain/biome.dart';
import 'package:alas_del_reino/features/planet/domain/planet_config.dart';
import 'package:alas_del_reino/features/planet/domain/terrain_lod.dart';
import 'package:alas_del_reino/features/planet/domain/terrain_sampler.dart';
import 'package:alas_del_reino/features/scenery/data/plant_generator.dart';
import 'package:alas_del_reino/features/scenery/data/rock_variants.dart';
import 'package:alas_del_reino/features/scenery/data/scenery_placement.dart';
import 'package:alas_del_reino/features/scenery/data/scenery_records.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// Nada flota (`scenery_v2.md` §2, §3.15 de vegetacion_matematica.md):
/// sobre terreno real, el punto más bajo de la base de cada objeto queda
/// bajo el suelo más bajo de su huella (12 muestras en el borde; el
/// reparto usa 6). La cúpula, además, 0,15 de su alto (el dueño la vio
/// flotar el 2026-12-17, con el hueco oscuro debajo).
void main() {
  const config = PlanetConfig(seed: 42);
  final sampler = TerrainSampler(config);
  final level = config.maxLevel - 2;
  final measures = measureAllPlants(config.seed);
  final top = config.maxElevation;
  double ground(Vector3 dir) =>
      config.radius + sampler.sample(dir.x, dir.y, dir.z).elevation * top;

  List<PatchKey> find(bool Function(Biome) wanted, int count) {
    final rng = math.Random(7);
    final n = 1 << level;
    final out = <PatchKey>[];
    while (out.length < count) {
      final k = PatchKey(rng.nextInt(6), level, rng.nextInt(n), rng.nextInt(n));
      final d = k.centerDirection;
      if (wanted(sampler.sample(d.x, d.y, d.z).biome)) out.add(k);
    }
    return out;
  }

  // Lo más bajo de la malla de cada prototipo (en su modelo): solo la
  // geometría que está donde está (núcleo, corteza, hojas de malla). Las
  // tarjetas que miran a la cámara guardan su centro, no su borde.
  final bottoms = <int, double>{};
  double meshBottom(int proto) => bottoms.putIfAbsent(proto, () {
        final kind = plantKindOf(proto);
        final variant = proto - plantPrototype(kind, 0);
        final p = buildPlant(kind, config.seed, variant).lod0;
        var low = double.infinity;
        for (var i = 0; i < p.positions.length ~/ 3; i++) {
          final a = p.colors[i * 4 + 3];
          if (a > 0.8 && a < 0.875) continue;
          low = math.min(low, p.positions[i * 3 + 1]);
        }
        return low;
      });

  /// Cuánto queda enterrado el punto más bajo de cada registro bajo el
  /// suelo más bajo de su huella (u; negativo: flota), con su alto.
  Iterable<({PlantKind kind, double buried, double height})> footing(
      Float32List r) sync* {
    for (var off = 0; off < r.length; off += recordStride) {
      final proto = r[off + 28].round();
      final kind = plantKindOf(proto);
      final up = Vector3(r[off + 4], r[off + 5], r[off + 6]);
      final sy = up.length;
      final x = Vector3(r[off], r[off + 1], r[off + 2]);
      final scale = x.length;
      final base = Vector3(r[off + 12], r[off + 13], r[off + 14]);
      final variant = proto - plantPrototype(kind, 0);
      final m = measurePlant(kind, config.seed, variant);
      final radius = plantFootprint(kind, m, scale);
      final low = base.length + meshBottom(proto) * sy;
      final u = up.normalized();
      final (a, _, b) = frameAround(u, 0);
      var floor = double.infinity;
      for (var k = 0; k < 12; k++) {
        final t = k * math.pi / 6;
        final q = base + (a * math.cos(t) + b * math.sin(t)) * radius;
        floor = math.min(floor, ground(q.normalized()));
      }
      final dome = isDomeBush(kind);
      yield (
        kind: kind,
        buried: floor - low,
        height: dome ? m.height * wwBushScale * sy : m.height * sy,
      );
    }
  }

  test('las cúpulas (mata redonda y de bayas) quedan 0,15·H bajo su huella', () {
    var seen = 0;
    for (final k in find((b) => b == Biome.meadow || b == Biome.hills ||
        b == Biome.forest, 40)) {
      final patch = placeScenery(sampler, k, near: true, measures: measures);
      for (final f in footing(patch.understory)) {
        if (!isDomeBush(f.kind)) continue;
        seen++;
        expect(f.buried, greaterThanOrEqualTo(0.15 * f.height - 0.02),
            reason: '${f.kind.name}: ${f.buried.toStringAsFixed(3)} u '
                '(alto ${f.height.toStringAsFixed(2)})');
      }
    }
    expect(seen, greaterThan(20));
  }, skip: !wwDomeBush);

  test('el resto del sotobosque y los árboles (pino incluido) no flotan', () {
    final kinds = <PlantKind>{};
    for (final k in find((b) => b == Biome.forest || b == Biome.coldForest ||
        b == Biome.hills || b == Biome.meadow, 12)) {
      final patch = placeScenery(sampler, k, near: true, measures: measures);
      for (final f in [...footing(patch.plants), ...footing(patch.understory)]) {
        kinds.add(f.kind);
        expect(f.buried, greaterThanOrEqualTo(0),
            reason: '${f.kind.name}: ${f.buried.toStringAsFixed(3)} u');
      }
    }
    expect(kinds, contains(PlantKind.pine));
  });

  test('las rocas (con musgo o no) no flotan en su huella', () {
    final rockBottoms = [
      for (final v in buildRockVariants(config.seed))
        [
          for (var i = 1; i < v.lod0.positions.length; i += 3)
            v.lod0.positions[i],
        ].reduce(math.min),
    ];
    var seen = 0;
    for (final k in find((b) => b == Biome.hills || b == Biome.forest, 10)) {
      final r = placeScenery(sampler, k, near: false, measures: measures).rocks;
      for (var off = 0; off < r.length; off += recordStride) {
        final up = Vector3(r[off + 4], r[off + 5], r[off + 6]);
        final width = up.length;
        final base = Vector3(r[off + 12], r[off + 13], r[off + 14]);
        final low = base.length + rockBottoms[r[off + 28].round()] * width;
        final (a, _, b) = frameAround(up.normalized(), 0);
        var floor = double.infinity;
        for (var k2 = 0; k2 < 12; k2++) {
          final t = k2 * math.pi / 6;
          final q = base + (a * math.cos(t) + b * math.sin(t)) * (0.9 * width);
          floor = math.min(floor, ground(q.normalized()));
        }
        seen++;
        expect(floor - low, greaterThanOrEqualTo(0),
            reason: 'roca de ancho ${width.toStringAsFixed(2)}');
      }
    }
    expect(seen, greaterThan(20));
  });

  test('el helecho se hunde lo que flotan sus frondas', () {
    for (var v = 0; v < plantVariantsOf(PlantKind.fern); v++) {
      final p = buildPlant(PlantKind.fern, config.seed, v);
      var lo = double.infinity;
      for (var i = 1; i < p.lod0.positions.length; i += 3) {
        lo = math.min(lo, p.lod0.positions[i]);
      }
      expect(lo / p.height, lessThanOrEqualTo(fernFloat));
      expect(lo / p.height, greaterThan(fernFloat - 0.05),
          reason: 'que no quede enterrado de más');
    }
  });
}
