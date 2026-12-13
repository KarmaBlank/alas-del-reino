import 'dart:math' as math;

import 'package:alas_del_reino/features/digging/data/cavern_meshes.dart';
import 'package:alas_del_reino/features/digging/domain/cavern_decor.dart';
import 'package:alas_del_reino/features/digging/domain/dig_caves.dart';
import 'package:alas_del_reino/features/digging/domain/dig_ops.dart';
import 'package:alas_del_reino/features/digging/domain/dig_ores.dart';
import 'package:alas_del_reino/features/resources/data/cave_glow.dart';
import 'package:alas_del_reino/features/resources/domain/glow_lights.dart';
import 'package:alas_del_reino/features/resources/domain/night_glow.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// Cavernas con agua, cascada y flores (`picar.md` §15.3).
void main() {
  /// Salas como las del juego: elipsoides aplanados de 2–6 u de ancho.
  List<DigOp> halls(int n) {
    final r = math.Random(3);
    final wide = [for (var k = 0; k < n; k++) 2.04 + r.nextDouble() * 3.96];
    return [
      for (var k = 0; k < n; k++)
        DigOp.carve(
          Vector3(
                r.nextDouble() - 0.5,
                r.nextDouble() - 0.5,
                r.nextDouble() - 0.5,
              ).normalized() *
              (12500 - 6),
          radius: wide[k],
          rise: DigCaves.riseFor(wide[k]),
        ),
    ];
  }

  test('la caverna no es una esfera: lóbulos, techo desigual y columnas '
      'que no tapan la cascada ni pisan flores', () {
    var columns = 0;
    for (final h in halls(120)) {
      final up = h.center.normalized();
      final (e1, _) = CavernDecor.axes(up);
      final entrance = e1;
      final shape = DigCaves.hallShape(h, entrance);
      expect(DigCaves.hallShape(h, entrance).length, shape.length);
      final carves = shape.where((o) => o.kind == DigOpKind.carve).toList();
      final adds = shape.where((o) => o.kind == DigOpKind.add).toList();
      // Al menos 3 lóbulos o cúpulas, ninguno confundible con una sala.
      expect(carves.length, greaterThanOrEqualTo(3));
      for (final o in carves) {
        expect(CavernDecor.isHall(o), isFalse);
        expect(o.center.distanceTo(h.center), lessThan(h.radius * 1.4));
      }
      // Alguna cúpula sube el techo (desigual).
      expect(
          carves.any((o) =>
              (o.center - h.center).dot(up) + o.radius > h.rise * 1.02),
          isTrue);
      if (adds.isNotEmpty) columns++;
      final d = CavernDecor.of(h, entrance: entrance, shape: shape);
      // La cascada cae por aire de la sala: ni en un lóbulo que la corte
      // (salvo arriba, en la grieta) ni en una columna.
      for (final p in d.fall.skip(2)) {
        for (final o in adds) {
          expect(p.distanceTo(o.center), greaterThan(o.radius * 0.8));
        }
      }
      if (d.fall.isNotEmpty) {
        // La grieta de arriba, en la roca: fuera de la sala y de su forma.
        expect(h.carveDistance(d.fall.first.x, d.fall.first.y,
            d.fall.first.z), greaterThan(0));
        for (final o in carves) {
          expect(d.fall.first.distanceTo(o.center), greaterThan(o.radius));
        }
      }
      for (final f in d.flowers) {
        for (final o in adds) {
          expect(f.at.distanceTo(o.center), greaterThan(o.radius));
        }
      }
    }
    expect(columns, greaterThan(100));
  });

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
        // En el piso: adentro de la sala, pegada a su pared de abajo.
        final dist = h.carveDistance(f.at.x, f.at.y, f.at.z);
        expect(dist, lessThan(0));
        expect(dist, greaterThan(-0.1 * h.rise));
        expect((f.at - h.center).dot(h.center.normalized()), lessThan(0));
        expect(f.up.dot(h.center.normalized()), greaterThan(0.5));
      }
      final p = d.pool;
      if (p == null) {
        expect(d.fall, isEmpty);
        continue;
      }
      pools++;
      final bottom = h.center - h.center.normalized() * h.rise;
      expect(
        p.center.distanceTo(bottom),
        closeTo(CavernDecor.poolLevel * h.rise, 1e-3),
      );
      // La cascada cae a plomo (cada punto más abajo que el anterior)
      // desde una grieta del techo (el primero, en la roca), por el aire
      // de la sala, y termina adentro de la poza.
      final f0 = d.fall.first;
      expect(h.carveDistance(f0.x, f0.y, f0.z), greaterThan(0));
      var inRock = 0;
      for (var i = 1; i < d.fall.length; i++) {
        final q = d.fall[i];
        if (h.carveDistance(q.x, q.y, q.z) >= 0) inRock++;
        expect(d.fall[i].length, lessThan(d.fall[i - 1].length));
      }
      expect(inRock, lessThanOrEqualTo(1));
      expect(d.fall.last.length, closeTo(p.center.length, 1e-3));
      expect(d.fall.last.distanceTo(p.center), lessThan(p.radius * 0.95));
      expect(
        d.fall.first.distanceTo(d.fall.last),
        greaterThan(math.max(2.0, 1.4 * h.rise)),
      );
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
          Vector3(
                r.nextDouble() - 0.5,
                r.nextDouble() - 0.5,
                r.nextDouble() - 0.5,
              ).normalized() *
              (12500 - 5),
          radius: 1.2 + r.nextDouble() * 0.6,
        ),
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
      Vector3 at(int i) => Vector3(
        m.positions[i * 3],
        m.positions[i * 3 + 1],
        m.positions[i * 3 + 2],
      );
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
      expect(puffs, (CavernMeshes.mistCards + CavernMeshes.splashes) * 4);
    }
    expect(checked, greaterThan(15));
  });

  test('en la pared de la cueva la mena asoma en puntos aislados', () {
    final r = math.Random(5);
    var shown = 0;
    const n = 40000;
    for (var k = 0; k < n; k++) {
      final x = r.nextDouble() * 50,
          y = 12500 + r.nextDouble() * 10,
          z = r.nextDouble() * 50;
      final a = DigOres.wallSpeck(x, y, z);
      expect(DigOres.wallSpeck(x, y, z), a);
      if (a) shown++;
    }
    // Escasos: ~4 % del volumen (una esfera de 0,24 u en 7 de cada 10
    // celdas de 1 u, `cuevas_v2.md` §9).
    expect(shown / n, inInclusiveRange(0.025, 0.06));
    // En una pared plana con vértices cada 0,15 u: manchas de 1–12
    // vértices, nunca franjas, y separadas.
    const step = 0.15, side = 200;
    final on = List.generate(
      side,
      (i) => List.generate(
        side,
        (j) => DigOres.wallSpeck(i * step, 12503.3, j * step),
      ),
    );
    final seen = List.generate(side, (_) => List.filled(side, false));
    var spots = 0, biggest = 0;
    for (var i = 0; i < side; i++) {
      for (var j = 0; j < side; j++) {
        if (!on[i][j] || seen[i][j]) continue;
        spots++;
        var size = 0;
        final stack = [(i, j)];
        seen[i][j] = true;
        while (stack.isNotEmpty) {
          final (a, b) = stack.removeLast();
          size++;
          for (final (da, db) in [
            (1, 0),
            (-1, 0),
            (0, 1),
            (0, -1),
            (1, 1),
            (1, -1),
            (-1, 1),
            (-1, -1),
          ]) {
            final p = a + da, q = b + db;
            if (p < 0 || q < 0 || p >= side || q >= side) continue;
            if (!on[p][q] || seen[p][q]) continue;
            seen[p][q] = true;
            stack.add((p, q));
          }
        }
        biggest = math.max(biggest, size);
      }
    }
    final area = (side * step) * (side * step);
    expect(biggest, lessThanOrEqualTo(12));
    expect(spots / area, inInclusiveRange(0.08, 0.5));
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
      expect(
        f.dot(-entrance),
        greaterThan(math.cos(CavernDecor.fallSpread) - 1e-3),
      );
    }
  });

  test('picar la sala seca su agua', () {
    final h = halls(1).first;
    final d = CavernDecor.of(h);
    expect(
      d.touchedBy([DigOp.carve(h.center * 1.0 + Vector3(0, 0, 0))]),
      isTrue,
    );
    expect(d.touchedBy([DigOp.carve(h.center + Vector3(0, 0, 20))]), isFalse);
  });

  test('la flor de cueva brilla siempre, violeta, con halo chico', () {
    expect(GlowSpecies.caveFlower.alwaysOn, isTrue);
    expect(GlowSpecies.caveFlower.halo, lessThan(0.5));
    expect(GlowSpecies.caveFlower.bright, greaterThan(1));
    // El hongo de cueva, halo a la mitad (`cuevas_v2.md` §7); la flor, menos.
    expect(GlowSpecies.caveMushroom.halo, 0.5);
    expect(
        GlowSpecies.caveFlower.halo, lessThan(GlowSpecies.caveMushroom.halo));
    expect(GlowSpecies.caveFlower.label, 'Flor de cueva');
    final g = GlowSpecies.caveFlower.glow;
    expect(g.z, greaterThan(g.y));
  });

  test('cada caverna tiene racimos de hongos que alumbran (picar.md §16)',
      () {
    final hs = halls(30);
    final plants = CaveGlow.plants(hs);
    var lit = 0;
    for (final h in hs) {
      final mine = [
        for (final p in plants)
          if (p.species == GlowSpecies.caveMushroom.index &&
              p.base.distanceTo(h.center) < h.radius + 0.5)
            p,
      ];
      // Sobre el piso de la sala.
      for (final p in mine) {
        expect(h.carveDistance(p.base.x, p.base.y, p.base.z).abs(),
            lessThan(0.15));
      }
      final clusters = GlowLights.cluster([
        for (final p in mine)
          (
            id: p.id,
            base: p.base,
            up: p.up,
            species: GlowSpecies.of(p.species),
            scale: p.scale,
          ),
      ]);
      // Cada racimo, una luz de cueva (siempre encendida).
      expect(clusters.every((c) => c.alwaysOn), isTrue);
      if (clusters.length >= 2) lit++;
    }
    expect(lit, greaterThanOrEqualTo(hs.length * 0.8));
  });
}
