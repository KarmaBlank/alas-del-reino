import 'dart:math' as math;
import 'dart:typed_data';

import 'package:alas_del_reino/features/planet/data/terrain_patch_builder.dart';
import 'package:alas_del_reino/features/planet/domain/planet_config.dart';
import 'package:alas_del_reino/features/planet/domain/terrain_lod.dart';
import 'package:alas_del_reino/features/planet/domain/terrain_sampler.dart';
import 'package:alas_del_reino/features/vegetation/data/grass_tile_data.dart';
import 'package:alas_del_reino/features/vegetation/data/grass_tile_mesh.dart';
import 'package:alas_del_reino/features/vegetation/domain/grass_tile_grid.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

void main() {
  const config = PlanetConfig(seed: 42);
  final sampler = TerrainSampler(config);
  final grid = GrassTileGrid(
    radius: config.radius,
    maxLevel: config.maxLevel,
    patchResolution: config.patchResolution,
  );

  test('faceCoords invierte la proyección del cubo a la esfera', () {
    for (final (u, v) in [(0.3, -0.7), (-0.95, 0.9), (0.0, 0.0)]) {
      for (var face = 0; face < 6; face++) {
        final d = PatchKey(face, 0, 0, 0).direction(u, v);
        final (ru, rv) = grid.faceCoords(face, d);
        expect(ru, closeTo(u, 1e-6));
        expect(rv, closeTo(v, 1e-6));
      }
    }
  });

  test('around da las teselas dentro del alcance, sin repetir', () {
    final player = PatchKey(2, 0, 0, 0).direction(0.2, 0.1) * config.radius;
    final tiles = grid.around(player, 20);
    final ids = tiles.map((t) => t.id).toSet();
    expect(ids.length, tiles.length);
    // Área del círculo / área de una tesela (~1,2 × 1,2 u).
    expect(tiles.length, inInclusiveRange(700, 1300));
    for (final t in tiles) {
      final c = grid.decode(t.id);
      final center = grid.vertexDirection(
        c.face,
        c.ti * 2 + 1,
        c.tj * 2 + 1,
      ) * config.radius;
      expect(center.distanceTo(player), closeTo(t.distance, 0.05));
    }
  });

  test('around cruza el borde entre caras del cubo', () {
    // Justo en la arista entre dos caras.
    final edge = PatchKey(0, 0, 0, 0).direction(1, 0) * config.radius;
    final faces = grid.around(edge, 10).map((t) => grid.decode(t.id).face);
    expect(faces.toSet().length, 2);
  });

  test('around no rompe en ningún lugar del planeta (NaN de faceCoords, 2026-12-17)', () {
    // Un punto de la cara vecina que pasa el filtro de 60° arrancaba
    // Newton fuera de donde la proyección existe: NaN → toInt rompía la
    // revisión y el pasto quedaba quieto. Era ~10 % del planeta.
    final rng = math.Random(1);
    for (var i = 0; i < 20000; i++) {
      final d = Vector3(rng.nextDouble() * 2 - 1, rng.nextDouble() * 2 - 1,
          rng.nextDouble() * 2 - 1)
        ..normalize();
      expect(() => grid.around(d * (config.radius + 5), 60), returnsNormally,
          reason: '$d');
    }
    // El caso que salía en el juego: cara 0 con u, v = NaN.
    final d = Vector3(0.5513927936553955, 0.19567182660102844, 0.8109738230705261)
      ..normalize();
    final (u, v) = grid.faceCoords(0, d);
    expect(u.isFinite && v.isFinite, isTrue);
  });

  test('las alturas de la tesela son los vértices del terreno', () {
    // Una tesela con hierba: se busca alrededor de un punto de tierra.
    Float32List? data;
    late int id;
    for (final t in grid.around(
      PatchKey(4, 0, 0, 0).direction(0.31, 0.27) * config.radius,
      200,
    )) {
      data = buildGrassTile(sampler, grid, t.id);
      if (data != null) {
        id = t.id;
        break;
      }
    }
    expect(data, isNotNull, reason: 'no se encontró pasto cerca');
    final m = Matrix4.fromFloat32List(Float32List.sublistView(data!, 0, 16));
    final up = Vector3(m[4], m[5], m[6]);
    final heights = [for (var k = 0; k < 9; k++) data[16 + k]];
    final c = grid.decode(id);
    // El parche fino del terreno que contiene la tesela.
    final res = config.patchResolution;
    final key = PatchKey(
      c.face,
      config.maxLevel,
      c.ti * 2 ~/ res,
      c.tj * 2 ~/ res,
    );
    final patch = buildTerrainPatch(sampler, key, res);
    for (var j = 0; j <= 2; j++) {
      for (var i = 0; i <= 2; i++) {
        final gi = c.ti * 2 + i - key.x * res;
        final gj = c.tj * 2 + j - key.y * res;
        if (gi > res || gj > res) continue;
        final v = (gj * (res + 1) + gi) * 3;
        final terrain = Vector3(
          patch.positions[v],
          patch.positions[v + 1],
          patch.positions[v + 2],
        );
        final p = m.transform3(Vector3(i.toDouble(), 0, j.toDouble())) +
            up * heights[j * 3 + i];
        // Lo mismo que dibuja el terreno, a menos de 1 cm.
        expect(p.distanceTo(terrain), lessThan(0.01));
      }
    }
  });

  test('las tres versiones de la tesela comparten las matas de rango bajo', () {
    final full = buildGrassTileMesh(quadSize: 0.6);
    final sparse = buildGrassTileMesh(quadSize: 0.6, maxRank: 0.2);
    expect(sparse.vertexCount, lessThan(full.vertexCount * 0.3));
    // Cada raíz de la rala está en la completa.
    final roots = <String>{
      for (var k = 0; k < full.vertexCount; k++)
        '${full.positions[k * 3]},${full.positions[k * 3 + 2]}',
    };
    for (var k = 0; k < sparse.vertexCount; k++) {
      expect(
        roots,
        contains('${sparse.positions[k * 3]},${sparse.positions[k * 3 + 2]}'),
      );
    }
  });

  test('la hoja con tramos es la misma, partida en tres', () {
    final straight = buildGrassTileMesh(quadSize: 0.6);
    final curved = buildGrassTileMesh(quadSize: 0.6, rows: 3);
    // Los extremos de cada hoja (raíz, ángulo, lado y tirada) no cambian.
    Set<String> ends(GrassTileMesh m) => {
          for (var k = 0; k < m.vertexCount; k++)
            if (m.uvs[k * 2] == 0 || m.uvs[k * 2] == 1)
              [
                m.positions[k * 3], m.positions[k * 3 + 2], //
                m.normals[k * 3], m.normals[k * 3 + 1], m.uvs[k * 2],
              ].join(','),
        };
    expect(ends(curved), ends(straight));
    // Por cada hoja: cuatro vértices y cuatro triángulos más por lado.
    final blades = [
      for (var k = 0; k < straight.vertexCount; k++)
        if (straight.positions[k * 3 + 1] == 0) k,
    ].length ~/ 4;
    expect(curved.vertexCount - straight.vertexCount, blades * 4);
    expect(curved.indices.length - straight.indices.length, blades * 24);
    expect(curved.indices.reduce((a, b) => a > b ? a : b),
        curved.vertexCount - 1);
  });

  test('los anillos cambian con margen (sin ir y venir en el borde)', () {
    const rings = GrassRings();
    expect(rings.ringFor(5, -1), 0);
    expect(rings.ringFor(8.1, 0), 0);
    expect(rings.ringFor(8.1, 1), 1);
    expect(rings.ringFor(10, -1), 1);
    expect(rings.ringFor(16.1, 1), 1); // se queda (margen)
    expect(rings.ringFor(16.1, 2), 2); // no vuelve hasta bajar más
    expect(rings.ringFor(15.6, 2), 1);
    expect(rings.ringFor(40, 2), 3);
    expect(rings.ringFor(52.2, 3), 3);
    expect(rings.ringFor(52.2, -1), -1);
    expect(rings.ringFor(60, 3), -1);
  });
}
