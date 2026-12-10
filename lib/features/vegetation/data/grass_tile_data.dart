import 'dart:typed_data';

import 'package:vector_math/vector_math.dart' show Matrix4, Vector3;

import '../../planet/domain/terrain_sampler.dart';
import '../domain/grass_tile_grid.dart';
import 'grass_patch_builder.dart' show grassiness;

/// Floats por tesela en [buildGrassTile].
const grassTileFloats = 32;

/// Lo que necesita la GPU para dibujar una tesela de hierba v2
/// (`grass_v2.md`), en [grassTileFloats] floats:
///
/// - 0..15: la matriz de la instancia (columnas): x = un cuadro de la
///   rejilla en la dirección i, y = "arriba" unitario, z = un cuadro en la
///   dirección j, origen = el vértice (0, 0) sobre el suelo.
/// - 16..27: las 9 alturas de la rejilla 3×3 respecto del origen (orden
///   h00 h10 h20 h01 | h11 h21 h02 h12 | h22), densidad (0..1), alto
///   relativo y, al final, el momento en que apareció (lo pone el dibujo).
/// - 28..31: color del prado (rgb) y 1.
///
/// Devuelve null si ahí no crece hierba (agua, playa, roca, nieve…).
Float32List? buildGrassTile(
  TerrainSampler sampler,
  GrassTileGrid grid,
  int tileId,
) {
  final t = grid.decode(tileId);
  final i0 = t.ti * GrassTileGrid.tileQuads;
  final j0 = t.tj * GrassTileGrid.tileQuads;
  final radius = sampler.config.radius;
  final maxElevation = sampler.config.maxElevation;

  // Bioma y color del centro.
  final center = grid.vertexDirection(t.face, i0 + 1, j0 + 1);
  final s = sampler.sample(center.x, center.y, center.z);
  final grassy = grassiness[s.biome];
  if (grassy == null) return null;

  final out = Float32List(grassTileFloats);
  final heights = List<double>.filled(9, 0);
  for (var j = 0; j <= 2; j++) {
    for (var i = 0; i <= 2; i++) {
      final d = grid.vertexDirection(t.face, i0 + i, j0 + j);
      heights[j * 3 + i] =
          radius + sampler.elevation(d.x, d.y, d.z) * maxElevation;
    }
  }
  final base = heights[0];
  final d00 = grid.vertexDirection(t.face, i0, j0);
  final d20 = grid.vertexDirection(t.face, i0 + 2, j0);
  final d02 = grid.vertexDirection(t.face, i0, j0 + 2);
  final origin = d00 * base;
  final along = (d20 * base - origin) / 2.0;
  final across = (d02 * base - origin) / 2.0;
  final up = along.cross(across)..normalize();
  // Hacia afuera del planeta (x × z puede salir al revés según la cara).
  if (up.dot(d00) < 0) up.negate();

  void column(int c, double x, double y, double z) {
    out[c * 4] = x;
    out[c * 4 + 1] = y;
    out[c * 4 + 2] = z;
    out[c * 4 + 3] = c == 3 ? 1 : 0;
  }

  column(0, along.x, along.y, along.z);
  column(1, up.x, up.y, up.z);
  column(2, across.x, across.y, across.z);
  column(3, origin.x, origin.y, origin.z);

  for (var k = 0; k < 9; k++) {
    out[16 + k] = heights[k] - base;
  }
  out[25] = grassy.density * (0.7 + 0.3 * s.moisture);
  out[26] = grassy.height;
  out[27] = 0;
  out[28] = s.color.r;
  out[29] = s.color.g;
  out[30] = s.color.b;
  out[31] = 1;
  return out;
}

/// Cuánto se entierra una tesela de hierba escondida: más que el hoyo
/// más hondo (12 u) y que el parche hundido (12,3 u), `picar.md` §1.
const grassBuryDepth = 16.0;

/// La matriz de una tesela escondida ([d] de [buildGrassTile]): la misma,
/// enterrada [grassBuryDepth] u bajo su suelo. No se aplasta en cero: el
/// shader saca «arriba» y la pendiente de las columnas de la matriz, y con
/// ejes nulos (normalize de cero) dibujaba pedazos de briznas sueltos
/// flotando junto al hoyo.
Matrix4 buriedGrassTransform(Float32List d) {
  // Copia: fromFloat32List envuelve el arreglo y tocaría los datos.
  final m = Matrix4.fromFloat32List(Float32List.fromList(d.sublist(0, 16)));
  final up = Vector3(d[4], d[5], d[6]);
  final len = up.length;
  if (len > 0) up.scale(grassBuryDepth / len);
  m
    ..[12] = d[12] - up.x
    ..[13] = d[13] - up.y
    ..[14] = d[14] - up.z;
  return m;
}
