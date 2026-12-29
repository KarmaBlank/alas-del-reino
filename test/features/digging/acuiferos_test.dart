import 'dart:math' as math;

import 'package:alas_del_reino/features/digging/data/dig_base.dart';
import 'package:alas_del_reino/features/digging/data/dig_chunk_mesher.dart';
import 'package:alas_del_reino/features/digging/domain/cave_field.dart';
import 'package:alas_del_reino/features/digging/domain/voxel_grid.dart';
import 'package:alas_del_reino/features/planet/domain/planet_config.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// Los acuíferos (`cuevas_v2.md` §8): un nivel por celda de 64 u, diques
/// entre celdas de nivel distinto y la superficie de los lagos.
void main() {
  const config = PlanetConfig(seed: 42);
  final sea = config.radius;
  final field = CaveField(42, sea);

  test('los niveles: deterministas, ~55 % con agua, entre −40 y +25 u '
      'del mar', () {
    final other = CaveField(42, sea);
    var wet = 0, n = 0;
    final r = math.Random(1);
    for (var k = 0; k < 2000; k++) {
      final d = Vector3(r.nextDouble() - 0.5, r.nextDouble() - 0.5,
              r.nextDouble() - 0.5)
          .normalized();
      final l = field.waterLevel(d.x * sea, d.y * sea, d.z * sea);
      expect(other.waterLevel(d.x * sea, d.y * sea, d.z * sea), l);
      n++;
      if (l.isFinite) {
        wet++;
        expect(l - sea, inInclusiveRange(-40, 25));
      }
    }
    expect(wet / n, inInclusiveRange(0.45, 0.65));
  });

  test('el dique: junto al borde entre dos niveles, roca hasta el más '
      'alto', () {
    // Recorre una línea de la cara 0 y busca bordes de celda con niveles
    // distintos; a 0,5 u del borde, bajo el nivel más alto, no hay hueco.
    var borders = 0;
    final cells = (math.pi / 2 * sea / CaveField.aquiferCell).round();
    for (var i = cells ~/ 2 - 20; i < cells ~/ 2 + 20; i++) {
      final v = 0.1;
      final uB = -1 + 2 * i / cells; // borde entre la celda i−1 y la i
      final du = 0.5 / (math.pi / 4 * sea); // 0,5 u en coordenadas de cara
      final dA = VoxelGrid.direction(0, uB - du, v);
      final dB = VoxelGrid.direction(0, uB + du, v);
      final lA = field.waterLevel(dA.x * sea, dA.y * sea, dA.z * sea);
      final lB = field.waterLevel(dB.x * sea, dB.y * sea, dB.z * sea);
      if (lA == lB) continue;
      borders++;
      final top = math.max(lA, lB);
      for (final d in [dA, dB]) {
        for (var r = top - 30; r < top; r += 1.0) {
          // Suelo alto: la máscara deja cuevas en toda esa hondura.
          final ground = top + 40;
          expect(field.air(d.x * r, d.y * r, d.z * r, ground),
              lessThanOrEqualTo(0),
              reason: 'borde $i a ${(r - sea).toStringAsFixed(1)} u');
        }
      }
    }
    expect(borders, greaterThan(5));
  });

  test('el lecho: bajo el nivel hay roca, nunca un hueco con agua en el '
      'techo', () {
    final r = math.Random(7);
    var lakes = 0, open = 0;
    for (var k = 0; k < 4000; k++) {
      final d = Vector3(r.nextDouble() - 0.5, r.nextDouble() - 0.5,
              r.nextDouble() - 0.5)
          .normalized();
      final l = field.waterLevel(d.x * sea, d.y * sea, d.z * sea);
      if (!l.isFinite) continue;
      lakes++;
      double air(double q) => field.air(d.x * q, d.y * q, d.z * q, l + 40);
      const top = CaveField.lakeDepth, end = top + CaveField.lakeBed;
      for (var h = top + 0.05; h < end; h += 0.1) {
        expect(air(l - h), lessThan(0), reason: 'a ${h.toStringAsFixed(2)} u');
      }
      // Más abajo la cueva sigue.
      if (air(l - end - 3) > 0) open++;
    }
    expect(lakes, greaterThan(1000));
    expect(open, greaterThan(20));
  });

  test('la superficie de un lago: horizontal al nivel, sobre hueco, y '
      'cada sección pone la suya', () {
    final base = DigBase.of(config);
    var found = 0;
    // Secciones de tierra alta de la cara 0 hasta encontrar varias con
    // lago.
    for (var a = 0; a < 400 && found < 4; a++) {
      final u = -0.6 + (a % 20) * 0.06, v = -0.6 + (a ~/ 20) * 0.06;
      final d = VoxelGrid.direction(0, u, v);
      final g = base.radiusAt(0, u, v);
      if (g < sea + 30) continue;
      final l = field.waterLevel(d.x * sea, d.y * sea, d.z * sea);
      if (!l.isFinite || l > g - CaveField.aquiferDry) continue;
      final k = VoxelGrid.chunkAtUv(0, u, v);
      final s = VoxelGrid.sectionOfLayer(VoxelGrid.layerAt(sea, l));
      final m = buildDigSection(base, field, VoxelGrid.sectionKey(k, s),
          const [], 15);
      final w = m.water;
      if (w == null) continue;
      found++;
      expect(w.indices.length % 6, 0);
      var onAir = 0;
      for (var i = 0; i < w.positions.length; i += 3) {
        final p = Vector3(w.positions[i], w.positions[i + 1],
                w.positions[i + 2]) +
            w.origin;
        // A la altura del nivel de su celda.
        final lv = field.waterLevel(p.x, p.y, p.z);
        expect((p.length - lv).abs(), lessThan(1e-3));
        final pu = p.normalized();
        final f = VoxelGrid.faceUv(pu);
        final gg = base.radiusAt(f.face, f.u, f.v);
        if (field.air(p.x, p.y, p.z, gg) > 0) onAir++;
      }
      expect(onAir, greaterThan(0));
      // Determinista.
      final again = buildDigSection(base, field, VoxelGrid.sectionKey(k, s),
          const [], 15);
      expect(again.water!.positions, w.positions);
    }
    expect(found, greaterThan(0));
  });
}
