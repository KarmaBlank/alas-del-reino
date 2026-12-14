import 'dart:math' as math;
import 'dart:typed_data';

import 'package:alas_del_reino/features/scenery/data/rock_break.dart';
import 'package:alas_del_reino/features/scenery/data/rock_variants.dart';
import 'package:alas_del_reino/features/scenery/domain/rock_hull.dart';
import 'package:alas_del_reino/features/scenery/domain/scenery_obstacles.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// El choque de la piedra picada sigue a lo que queda (`recursos.md`
/// §5.12; bug del dueño: «al picar una piedra se va achicando, pero el
/// choque no: no deja acercarse para seguir picando»).
void main() {
  const seed = 42, id = 77, r = 0.2;
  final hulls = buildRockHulls(seed);

  for (var variant = 0; variant < rockVariantCount; variant++) {
    test('variante $variant: 6 golpes del mismo lado', () {
      final up = Vector3(0.1, 1, 0.05)..normalize();
      final ground = up * 1000;
      const width = 1.6, yaw = 0.7;
      final x = RockHull.sideAxis(up, yaw);
      final z = x.cross(up);
      Vector3 world(Vector3 l) =>
          ground + (x * l.x + up * l.y + z * l.z) * width;
      Vector3 dirWorld(Vector3 l) => (x * l.x + up * l.y + z * l.z)
        ..normalize();

      final data = <double>[];
      Obstacle.rock(ground, up, width, variant, yaw).writeTo(data);
      final obstacles = SceneryObstacles()..rockHulls = hulls;
      obstacles.put('parche', Float32List.fromList(data),
          Int64List.fromList([id]));

      final full = RockSolid.variant(seed, variant);
      final side = Vector3(1, 0, 0.3)..normalize();
      final sides = <Vector3>[];
      final rnd = math.Random(variant);
      for (var blow = 1; blow <= 6; blow++) {
        sides.add(side);
        final cut = RockBreaker.chip(full, sides);
        obstacles.rockCuts[id] = cut.planes;
        final planes = cut.planes;
        if (planes.length < 4) continue;
        // La cara nueva: la del último corte.
        final k = planes.length - 4;
        final n = Vector3(planes[k], planes[k + 1], planes[k + 2]);
        final fresh = [
          for (var f = 0; f < cut.solid.faces.length; f++)
            if (cut.solid.isFresh(f)) f
        ];
        expect(fresh, isNotEmpty);
        final face = cut.solid.faces[fresh.reduce(
            (a, b) => cut.solid.ids[a] > cut.solid.ids[b] ? a : b)];
        final c = face.fold(Vector3.zero(), (s, p) => s + p) /
            face.length.toDouble();
        final cw = world(c), nw = dirWorld(n);

        // Llega a 0,04 u de la cara nueva sin que lo empuje nada…
        expect(obstacles.push(cw + nw * (r + 0.04), r), isNull,
            reason: 'golpe $blow: lo frena roca que ya no está');
        // …y la cara nueva sigue chocando.
        expect(obstacles.push(cw + nw * (r - 0.04), r), isNotNull,
            reason: 'golpe $blow: la cara nueva no choca');

        // Nada empuja desde lo que se llevó el pico: puntos de la piedra
        // entera que quedan a más de r + 0,01 fuera de algún corte.
        for (var t = 0; t < 300; t++) {
          final l = Vector3(rnd.nextDouble() * 2 - 1, rnd.nextDouble() * 1.2,
              rnd.nextDouble() * 2 - 1);
          if (!_inside(hulls[variant], l)) continue;
          var out = false;
          for (var i = 0; i + 3 < planes.length; i += 4) {
            final s = planes[i] * l.x + planes[i + 1] * l.y +
                planes[i + 2] * l.z - planes[i + 3];
            if (s * width > r + 0.01) out = true;
          }
          if (!out) continue;
          expect(obstacles.push(world(l), r), isNull,
              reason: 'golpe $blow: empuja roca que ya no está');
        }
      }

      // Partida: no queda choque fantasma.
      obstacles.rockCuts[id] = Float32List(0);
      expect(obstacles.push(world(full.center), r), isNull);
      expect(obstacles.touching(world(full.center), r), isNull);
      // Sin cortes (nunca picada) choca entera.
      obstacles.rockCuts.remove(id);
      expect(obstacles.push(world(full.center), r), isNotNull);
    });
  }

  test('la forma picada y su choque son la misma: los vértices de la '
      'piedra picada quedan sobre el choque', () {
    const variant = 2;
    final full = RockSolid.variant(seed, variant);
    final cut = RockBreaker.chip(
        full, [Vector3(1, 0, 0), Vector3(0, 0, 1), Vector3(-1, 0, 0.2)]);
    final all = Float32List.fromList([...hulls[variant], ...cut.planes]);
    for (final v in cut.solid.vertices) {
      var worst = double.negativeInfinity;
      for (var i = 0; i + 3 < all.length; i += 4) {
        worst = math.max(worst,
            all[i] * v.x + all[i + 1] * v.y + all[i + 2] * v.z - all[i + 3]);
      }
      // Sobre la superficie (ningún plano lo deja afuera ni muy adentro).
      expect(worst, closeTo(0, 1e-3));
    }
  });
}

bool _inside(Float32List planes, Vector3 l) {
  for (var i = 0; i + 3 < planes.length; i += 4) {
    if (planes[i] * l.x + planes[i + 1] * l.y + planes[i + 2] * l.z >
        planes[i + 3]) {
      return false;
    }
  }
  return true;
}
