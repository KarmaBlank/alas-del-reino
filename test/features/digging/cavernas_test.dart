import 'dart:math' as math;

import 'package:alas_del_reino/features/digging/data/cavern_meshes.dart';
import 'package:alas_del_reino/features/digging/domain/cavern_decor.dart';
import 'package:alas_del_reino/features/digging/domain/dig_ops.dart';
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
