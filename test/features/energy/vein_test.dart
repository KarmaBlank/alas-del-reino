import 'dart:math' as math;

import 'package:alas_del_reino/features/dungeons/data/temple_site.dart';
import 'package:alas_del_reino/features/energy/data/vein_mesh.dart';
import 'package:alas_del_reino/features/energy/domain/vein_field.dart';
import 'package:alas_del_reino/features/guide/data/practice_site.dart';
import 'package:alas_del_reino/features/planet/domain/planet_config.dart';
import 'package:alas_del_reino/features/planet/domain/terrain_sampler.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

VeinField _field(TerrainSampler s) => VeinField(
      seed: s.config.seed,
      seaRadius: s.config.radius,
      ground: dungeonGround(s),
      start: PracticeSite.startOf(s),
    );

void main() {
  for (final seed in const [42, 7]) {
    test('semilla $seed: hay vetas cerca del inicio y las mismas siempre', () {
      final s = TerrainSampler(PlanetConfig(seed: seed));
      final f = _field(s), start = PracticeSite.startOf(s);
      final all = <LivingVein>[];
      for (final (x, y, z) in f.cellsNear(start, 2400)) {
        final v = f.at(x, y, z);
        if (v != null) all.add(v);
      }
      final d = [for (final v in all) v.position.distanceTo(start)]..sort();
      final kinds = <VeinKind, int>{};
      for (final v in all) {
        kinds[v.kind] = (kinds[v.kind] ?? 0) + 1;
        if (v.position.distanceTo(start) < VeinField.nearStart) {
          expect(v.kind, anyOf(VeinKind.cobre, VeinKind.piedra));
        }
        expect(v.position.length, greaterThan(s.config.radius));
      }
      // ignore: avoid_print
      print('semilla $seed: ${all.length} vetas, la más cercana a '
          '${d.first.round()} u, $kinds');
      expect(d.first, lessThan(1200));
      expect(all.length, greaterThan(6));
      final g = _field(s);
      for (final v in all.take(5)) {
        final p = v.position / VeinField.cell;
        final u = v.position.normalized() * s.config.radius / VeinField.cell;
        expect(p.length, greaterThan(0));
        final w = g.at(u.x.floor(), u.y.floor(), u.z.floor())!;
        expect(w.id, v.id);
        expect(w.kind, v.kind);
        expect(w.position.distanceTo(v.position), 0);
        expect(g.touching(v.position + Vector3(v.radius + 1, 0, 0), 1.6)?.id,
            v.id);
      }
    });
  }

  test('las proporciones de mena son las del spec', () {
    final r = math.Random(3);
    final n = <VeinKind, int>{};
    for (var i = 0; i < 20000; i++) {
      final k = VeinKind.of(r.nextDouble());
      n[k] = (n[k] ?? 0) + 1;
    }
    for (final k in VeinKind.values) {
      expect(n[k]! / 20000, closeTo(k.share, 0.02));
    }
  });

  test('la malla del peñasco es chica, sin huecos raros y con mena', () {
    for (var s = 0; s < VeinMesh.shapes; s++) {
      final rock = VeinMesh.rock(s);
      expect(rock.triangleCount, inInclusiveRange(200, 700));
      expect(rock.maxY, inInclusiveRange(0.7, 1.15));
      for (final k in VeinKind.values) {
        expect(VeinMesh.ore(s, k).triangleCount, inInclusiveRange(200, 1000));
      }
    }
  });
}
