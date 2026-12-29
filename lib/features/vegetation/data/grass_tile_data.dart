import 'dart:typed_data';

import 'package:vector_math/vector_math.dart' show Matrix4, Vector3;

import '../../planet/domain/surface_openings.dart';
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
///   h00 h10 h20 h01 | h11 h21 h02 h12 | h22), densidad y máscara, alto
///   relativo y, al final, el momento en que apareció (lo pone el dibujo).
///   Densidad y máscara van juntas ([packGrassDensity]): la parte entera
///   es la máscara de [grassOpenMask], la fraccionaria la densidad.
/// - 28..31: color del prado (rgb) y 1.
///
/// Devuelve null si ahí no crece hierba (agua, playa, roca, nieve…).
///
/// [openings]: sin briznas ni flores donde una cueva abrió el suelo
/// ([grassOpenMask]).
Float32List? buildGrassTile(
  TerrainSampler sampler,
  GrassTileGrid grid,
  int tileId, {
  SurfaceOpenings? openings,
}) {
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
  final mask = openings == null
      ? 0
      : grassOpenMask(openings, origin, along, across, up,
          [for (final h in heights) h - base]);
  // Toda abierta: no hay pasto.
  if (mask == 0xFFFF) return null;
  out[25] = packGrassDensity(grassy.density * (0.7 + 0.3 * s.moisture), mask);
  out[26] = grassy.height;
  out[27] = 0;
  out[28] = s.color.r;
  out[29] = s.color.g;
  out[30] = s.color.b;
  out[31] = 1;
  return out;
}

/// Densidad (0..1) y máscara de [grassOpenMask] en un número: la máscara
/// entera y la densidad en la fracción (con 16 bits de máscara quedan 8
/// de fracción en un float32: pasos de 1/256).
double packGrassDensity(double density, int mask) =>
    mask + density.clamp(0.0, 0.996);

/// Las celdas de la tesela sin pasto porque una cueva abrió el suelo
/// (el dueño vio un piso de pasto colgado sobre una grieta, 2026-12-17):
/// 4 × 4 celdas de medio cuadro, bit `cj * 4 + ci`.
///
/// Mira 13 × 13 puntos (cada cuarto de cuadro, ~0,3 u; una celda más
/// allá de cada borde: el hueco puede empezar en la tesela de al lado y
/// quedaba una franja de pasto colgada, 2026-12-28) sobre el mismo
/// suelo de facetas que dibuja el shader; una celda se apaga si alguno de
/// sus puntos (bordes incluidos) está abierto, y también sus vecinas
/// (una brizna junto al borde de la celda puede caer en la grieta entre
/// dos puntos). Lejos de toda boca, una sola pregunta.
int grassOpenMask(SurfaceOpenings openings, Vector3 origin, Vector3 along,
    Vector3 across, Vector3 up, List<double> h) {
  final center = origin + along + across + up * h[4];
  final reach = (along + across).length * 1.8;
  if (!openings.anyNear(center.x, center.y, center.z, reach)) return 0;
  // Los puntos −2..10 (0..8 son los de la tesela) y las celdas −1..4.
  const side = 13;
  final open = List<bool>.filled(side * side, false);
  var any = false;
  for (var sj = 0; sj < side; sj++) {
    for (var si = 0; si < side; si++) {
      final a = (si - 2) / 4, b = (sj - 2) / 4;
      final p = grassGroundAt(origin, along, across, up, h, a, b);
      final o = openings.openAt(p.x, p.y, p.z, p.length);
      open[sj * side + si] = o;
      any |= o;
    }
  }
  if (!any) return 0;
  final cells = List<bool>.filled(36, false);
  for (var cj = 0; cj < 6; cj++) {
    for (var ci = 0; ci < 6; ci++) {
      var hit = false;
      for (var dj = 0; dj <= 2 && !hit; dj++) {
        for (var di = 0; di <= 2 && !hit; di++) {
          hit = open[(cj * 2 + dj) * side + ci * 2 + di];
        }
      }
      cells[cj * 6 + ci] = hit;
    }
  }
  var mask = 0;
  for (var cj = 0; cj < 4; cj++) {
    for (var ci = 0; ci < 4; ci++) {
      var hit = false;
      for (var dj = 0; dj <= 2 && !hit; dj++) {
        for (var di = 0; di <= 2 && !hit; di++) {
          hit = cells[(cj + dj) * 6 + ci + di];
        }
      }
      if (hit) mask |= 1 << (cj * 4 + ci);
    }
  }
  return mask;
}

/// La raíz de una brizna en (a, b) cuadros de la tesela: el mismo
/// triángulo del terreno que `grass_tiles.fmat` (diagonal de (i+1, j) a
/// (i, j+1)), con [h] las 9 alturas respecto del origen.
Vector3 grassGroundAt(Vector3 origin, Vector3 along, Vector3 across,
    Vector3 up, List<double> h, double a, double b) {
  final i = a.floor().clamp(0, 1), j = b.floor().clamp(0, 1);
  final fa = a - i, fb = b - j;
  final h00 = h[j * 3 + i], h10 = h[j * 3 + i + 1];
  final h01 = h[(j + 1) * 3 + i], h11 = h[(j + 1) * 3 + i + 1];
  final hgt = fa + fb <= 1
      ? h00 + (h10 - h00) * fa + (h01 - h00) * fb
      : h11 + (h01 - h11) * (1 - fa) + (h10 - h11) * (1 - fb);
  return origin + along * a + across * b + up * hgt;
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
