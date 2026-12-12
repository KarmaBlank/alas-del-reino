import 'dart:math' as math;

import 'package:alas_del_reino/features/digging/data/cavern_meshes.dart';
import 'package:alas_del_reino/features/digging/domain/cavern_decor.dart';
import 'package:alas_del_reino/features/digging/domain/dig_ops.dart';
import 'package:alas_del_reino/features/digging/domain/dig_ores.dart';
import 'package:alas_del_reino/features/resources/data/cave_glow.dart';
import 'package:alas_del_reino/features/resources/domain/night_glow.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// Cavernas con agua, cascada y flores (`picar.md` §15.3).
void main() {
  List<DigOp> halls(int n) {
    final r = math.Random(3);
    return [
      for (var k = 0; k < n; k++)
        DigOp.carve(
            Vector3(r.nextDouble() - 0.5, r.nextDouble() - 0.5,
                        r.nextDouble() - 0.5)
                    .normalized() *
                (12500 - 6),
            radius: 2.04 + r.nextDouble() * 2.46),
    ];
  }

  test('igual por semilla (el centro de la sala)', () {
    final h = halls(1).first;
    final a = CavernDecor.of(h), b = CavernDecor.of(h);
    expect(a.pool?.radius, b.pool?.radius);
    expect(a.flowers.map((f) => f.at.x), b.flowers.map((f) => f.at.x));
  });

  test('~70 % de las salas tiene poza; 6–10 flores; todo adentro', () {
    final hs = halls(200);
    var pools = 0;
    for (final h in hs) {
      expect(CavernDecor.isHall(h), isTrue);
      final d = CavernDecor.of(h);
      expect(d.flowers.length, inInclusiveRange(6, 10));
      for (final f in d.flowers) {
        // En el piso: adentro de la esfera, cerca del borde de abajo.
        final dist = f.at.distanceTo(h.center);
        expect(dist, lessThan(h.radius));
        expect(dist, greaterThan(h.radius * 0.9));
        expect(f.up.dot(h.center.normalized()), greaterThan(0.5));
      }
      final p = d.pool;
      if (p == null) {
        expect(d.fall, isEmpty);
        continue;
      }
      pools++;
      final bottom = h.center - h.center.normalized() * h.radius;
      expect(p.center.distanceTo(bottom),
          closeTo(CavernDecor.poolLevel * h.radius, 1e-3));
      // La cascada cae a plomo (cada punto más abajo que el anterior)
      // desde una grieta del techo (el primero, en la roca), por el aire
      // de la sala, y termina adentro de la poza.
      expect(d.fall.first.distanceTo(h.center), greaterThan(h.radius));
      var inRock = 0;
      for (var i = 1; i < d.fall.length; i++) {
        if (d.fall[i].distanceTo(h.center) >= h.radius) inRock++;
        expect(d.fall[i].length, lessThan(d.fall[i - 1].length));
      }
      expect(inRock, lessThanOrEqualTo(1));
      expect(d.fall.last.length, closeTo(p.center.length, 1e-3));
      expect(d.fall.last.distanceTo(p.center), lessThan(p.radius * 0.95));
      expect(d.fall.first.distanceTo(d.fall.last),
          greaterThan(math.max(2.0, 1.4 * h.radius)));
      expect(d.fallWidth, inInclusiveRange(0.9, 1.4));
      // Las mallas salen y no tienen índices fuera de rango.
      for (final m in [CavernMeshes.pool(d), CavernMeshes.fall(d)]) {
        final n = m.positions.length ~/ 3;
        expect(m.indices.every((i) => i < n), isTrue);
        expect(m.colors.length, n * 4);
      }
    }
    expect(pools / hs.length, inInclusiveRange(0.6, 0.8));
  });

  test('los túneles no son sala; ~1 de cada 5 esferas lleva flor', () {
    final r = math.Random(8);
    final tunnel = [
      for (var k = 0; k < 400; k++)
        DigOp.carve(
            Vector3(r.nextDouble() - 0.5, r.nextDouble() - 0.5,
                        r.nextDouble() - 0.5)
                    .normalized() *
                (12500 - 5),
            radius: 1.2 + r.nextDouble() * 0.6),
    ];
    expect(tunnel.any(CavernDecor.isHall), isFalse);
    final plants = CaveGlow.plants(tunnel, open: const {}, carved: const []);
    final flowers = plants
        .where((p) => p.species == GlowSpecies.caveFlower.index)
        .length;
    expect(flowers / tunnel.length, inInclusiveRange(0.13, 0.27));
    // Ids únicos (los hongos y las flores no chocan).
    expect(plants.map((p) => p.id).toSet().length, plants.length);
  });

  test('la cascada se abre al caer, con borde irregular y salpicaduras', () {
    var checked = 0;
    for (final h in halls(40)) {
      final d = CavernDecor.of(h);
      if (d.pool == null) continue;
      checked++;
      final m = CavernMeshes.fall(d);
      final cols = CavernMeshes.fallColumns, rows = d.fall.length;
      Vector3 at(int i) =>
          Vector3(m.positions[i * 3], m.positions[i * 3 + 1],
              m.positions[i * 3 + 2]);
      double width(int row) =>
          at(row * cols).distanceTo(at(row * cols + cols - 1));
      // Abajo más del doble de ancha que arriba.
      expect(width(rows - 1), greaterThan(width(0) * 2));
      // El borde no es una recta: el ancho no crece parejo fila a fila.
      final steps = <double>[];
      for (var i = 1; i < rows; i++) {
        steps.add(width(i) - width(i - 1));
      }
      final mean = steps.reduce((a, b) => a + b) / steps.length;
      final spread = steps.map((s) => (s - mean).abs()).reduce(math.max);
      expect(spread, greaterThan(0.02));
      // Niebla y salpicaduras (color.g = 1) al pie.
      var puffs = 0;
      for (var i = 0; i < m.colors.length ~/ 4; i++) {
        if (m.colors[i * 4 + 1] == 1) puffs++;
      }
      expect(puffs,
          (CavernMeshes.mistCards + CavernMeshes.splashes) * 4);
    }
    expect(checked, greaterThan(15));
  });

  test('en la pared de la cueva la mena asoma en puntos chicos', () {
    final r = math.Random(5);
    var shown = 0;
    const n = 20000;
    for (var k = 0; k < n; k++) {
      final x = r.nextDouble() * 50, y = 12500 + r.nextDouble() * 10,
          z = r.nextDouble() * 50;
      final a = DigOres.wallSpeck(x, y, z);
      expect(DigOres.wallSpeck(x, y, z), a);
      if (a) shown++;
    }
    expect(shown / n, closeTo(DigOres.wallSpeckShare, 0.03));
    // Puntos de una celda (0,15 u): los vecinos no van todos juntos.
    var pairs = 0, both = 0;
    for (var k = 0; k < 4000; k++) {
      final x = r.nextDouble() * 50, z = r.nextDouble() * 50;
      if (!DigOres.wallSpeck(x, 12505, z)) continue;
      pairs++;
      if (DigOres.wallSpeck(x + 0.15, 12505, z)) both++;
    }
    expect(both / pairs, lessThan(0.5));
  });

  test('la piedra de la pared varía de tono, igual en todas las PCs', () {
    final r = math.Random(9);
    var lo = 9.0, hi = 0.0;
    for (var k = 0; k < 2000; k++) {
      final x = r.nextDouble() * 30, z = r.nextDouble() * 30;
      final (a, b, c) = DigOres.wallShade(x, 12495, z);
      expect(DigOres.wallShade(x, 12495, z), (a, b, c));
      lo = math.min(lo, b);
      hi = math.max(hi, b);
      expect(a, closeTo(b, 0.11));
      expect(c, closeTo(b, 0.11));
    }
    expect(lo, lessThan(0.8));
    expect(hi, greaterThan(1.2));
  });

  test('la cascada cae enfrente de la entrada del túnel', () {
    for (final h in halls(60)) {
      final up = h.center.normalized();
      final (e1, e2) = CavernDecor.axes(up);
      final entrance = (e1 * 0.6 + e2 * 0.8)..normalize();
      // El túnel: una esfera fuera de la sala hacia la entrada, y otra
      // adentro (se salta).
      final natural = [
        DigOp.carve(h.center + entrance * (h.radius + 1.5), radius: 1.4),
        DigOp.carve(h.center + entrance * (h.radius * 0.5), radius: 1.4),
        h,
      ];
      final got = CavernDecor.entranceOf(natural, h)!;
      expect(got.dot(entrance), closeTo(1, 1e-3));
      final d = CavernDecor.of(h, entrance: got);
      final plain = CavernDecor.of(h);
      // Las flores no cambian.
      expect(d.flowers.map((f) => f.at.x), plain.flowers.map((f) => f.at.x));
      if (d.pool == null) continue;
      final f = d.fall.last - h.center;
      f.sub(up * f.dot(up));
      f.normalize();
      expect(f.dot(-entrance),
          greaterThan(math.cos(CavernDecor.fallSpread) - 1e-3));
    }
  });

  test('picar la sala seca su agua', () {
    final h = halls(1).first;
    final d = CavernDecor.of(h);
    expect(d.touchedBy([DigOp.carve(h.center * 1.0 + Vector3(0, 0, 0))]),
        isTrue);
    expect(d.touchedBy([DigOp.carve(h.center + Vector3(0, 0, 20))]), isFalse);
  });

  test('la flor de cueva brilla siempre, violeta, con halo chico', () {
    expect(GlowSpecies.caveFlower.alwaysOn, isTrue);
    expect(GlowSpecies.caveFlower.halo, lessThan(0.5));
    expect(GlowSpecies.caveFlower.bright, greaterThan(1));
    expect(GlowSpecies.caveMushroom.halo, 1);
    expect(GlowSpecies.caveFlower.label, 'Flor de cueva');
    final g = GlowSpecies.caveFlower.glow;
    expect(g.z, greaterThan(g.y));
  });
}
