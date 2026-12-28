import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import '../../planet/domain/terrain_lod.dart';

/// La rejilla de teselas de la hierba v2 (`grass_v2.md`): cada tesela son
/// 2×2 cuadros de la rejilla del terreno más fino, así cada brizna se apoya
/// en el mismo triángulo que dibuja el terreno.
///
/// Dart puro: decide qué teselas van alrededor del viajero y en qué anillo
/// (completa, media o rala).
/// Hasta dónde se busca (u, v) fuera de la cara: ahí la proyección del
/// cubo a la esfera sigue definida.
const _uvLimit = 1.2;

class GrassTileGrid {
  GrassTileGrid({
    required this.radius,
    required int maxLevel,
    required int patchResolution,
  }) : quadsPerSide = (1 << maxLevel) * patchResolution,
       tilesPerSide = (1 << maxLevel) * patchResolution ~/ tileQuads;

  /// Cuadros del terreno por lado de una tesela.
  static const tileQuads = 2;

  final double radius;
  final int quadsPerSide;
  final int tilesPerSide;

  /// Lado de un cuadro en coordenadas de la cara (de -1 a 1).
  double get quadStep => 2 / quadsPerSide;

  /// Identificador único de una tesela.
  int id(int face, int ti, int tj) =>
      (face * tilesPerSide + ti) * tilesPerSide + tj;

  ({int face, int ti, int tj}) decode(int id) {
    final tj = id % tilesPerSide;
    final rest = id ~/ tilesPerSide;
    return (face: rest ~/ tilesPerSide, ti: rest % tilesPerSide, tj: tj);
  }

  /// Dirección unitaria del vértice (i, j) de la rejilla de la cara (en
  /// cuadros, de 0 a [quadsPerSide]).
  Vector3 vertexDirection(int face, int i, int j) =>
      PatchKey(face, 0, 0, 0).direction(-1 + i * quadStep, -1 + j * quadStep);

  /// Coordenadas (u, v) de [dir] en la cara [face] (pueden salir de -1..1
  /// si el punto está en otra cara; la proyección sigue siendo continua).
  /// Inversa de [cubeToSphere] por Newton.
  ///
  /// Fuera de |u|, |v| ≤ 1,2 la raíz de [cubeToSphere] se vuelve negativa
  /// y Newton daba NaN: un punto de la cara vecina con el arranque
  /// gnomónico más allá de eso (~10 % del planeta pasa el filtro de
  /// [around]) mataba la revisión del pasto y lo dejaba quieto
  /// (2026-12-17). Arranque y pasos quedan dentro de ±[_uvLimit].
  (double, double) faceCoords(int face, Vector3 dir) {
    final f = cubeFaces[face];
    final dn = dir.dot(f.n);
    var u = (dir.dot(f.a) / dn).clamp(-_uvLimit, _uvLimit),
        v = (dir.dot(f.b) / dn).clamp(-_uvLimit, _uvLimit);
    final key = PatchKey(face, 0, 0, 0);
    for (var it = 0; it < 5; it++) {
      final p = key.direction(u, v);
      const h = 1e-5;
      final du = (key.direction(u + h, v) - p) / h;
      final dv = (key.direction(u, v + h) - p) / h;
      final r = dir - p;
      // Mínimos cuadrados 2×2: (Jᵀ J) δ = Jᵀ r.
      final a11 = du.dot(du), a12 = du.dot(dv), a22 = dv.dot(dv);
      final b1 = du.dot(r), b2 = dv.dot(r);
      final det = a11 * a22 - a12 * a12;
      if (det.abs() < 1e-20) break;
      u = (u + (a22 * b1 - a12 * b2) / det).clamp(-_uvLimit, _uvLimit);
      v = (v + (a11 * b2 - a12 * b1) / det).clamp(-_uvLimit, _uvLimit);
    }
    return (u, v);
  }

  /// Las teselas cuyo centro queda a menos de [reach] (medido sobre el
  /// suelo) de [player], con su distancia.
  ///
  /// Recorre solo las caras que pueden tocar el círculo; dentro de cada
  /// una mide con la métrica local (precisa de sobra a esta escala).
  List<({int id, double distance})> around(Vector3 player, double reach) {
    final dir = player.normalized();
    final out = <({int id, double distance})>[];
    for (var face = 0; face < 6; face++) {
      // Más de ~60° de la cara: el círculo (de decenas de u en un planeta
      // de 12 500) no la toca.
      if (dir.dot(cubeFaces[face].n) < 0.5) continue;
      final (u, v) = faceCoords(face, dir);
      // Muy afuera de la cara (miles de u del borde, el alcance es de
      // decenas): no tiene teselas cerca.
      if (u.abs() > 1.1 || v.abs() > 1.1) continue;
      final tileStep = quadStep * tileQuads;
      // Posición del viajero en teselas.
      final tu = (u + 1) / tileStep, tv = (v + 1) / tileStep;
      final key = PatchKey(face, 0, 0, 0);
      final here = key.direction(u, v);
      final along = (key.direction(u + tileStep, v) - here) * radius;
      final across = (key.direction(u, v + tileStep) - here) * radius;
      final span = (reach / math.min(along.length, across.length)).ceil() + 1;
      final i0 = math.max(0, tu.floor() - span);
      final i1 = math.min(tilesPerSide - 1, tu.floor() + span);
      final j0 = math.max(0, tv.floor() - span);
      final j1 = math.min(tilesPerSide - 1, tv.floor() + span);
      if (i0 > i1 || j0 > j1) continue;
      final aa = along.dot(along), ab = along.dot(across);
      final bb = across.dot(across);
      final reach2 = reach * reach;
      for (var i = i0; i <= i1; i++) {
        final di = i + 0.5 - tu;
        for (var j = j0; j <= j1; j++) {
          final dj = j + 0.5 - tv;
          final d2 = di * di * aa + 2 * di * dj * ab + dj * dj * bb;
          if (d2 < reach2) {
            out.add((id: id(face, i, j), distance: math.sqrt(d2)));
          }
        }
      }
    }
    return out;
  }
}

/// Los tres anillos de la hierba v2 y su histéresis (`grass_v2.md`).
///
/// Una tesela solo cambia de anillo donde las briznas que la versión más
/// rala no tiene ya se desvanecieron en el shader: el cambio no se ve.
class GrassRings {
  const GrassRings({
    this.near = 8,
    this.full = 16,
    this.mid = 36,
    this.far = 52,
    this.margin = 0.6,
  });

  /// Hasta dónde va cada versión (centro de la tesela al viajero, u).
  final double near, full, mid, far;

  /// Histéresis: se pasa a la más densa al bajar de `límite - margen/2` y a
  /// la más rala al pasar `límite + margen/2`.
  final double margin;

  /// 0 completa de cerca (hojas en más tramos), 1 completa, 2 media,
  /// 3 rala, -1 fuera. [current]: el anillo que tiene
  /// ahora (para la histéresis).
  int ringFor(double distance, int current) {
    double edge(double limit, int ring) =>
        current >= 0 && current <= ring
            ? limit + margin / 2
            : limit - margin / 2;
    if (distance < edge(near, 0)) return 0;
    if (distance < edge(full, 1)) return 1;
    if (distance < edge(mid, 2)) return 2;
    if (distance < edge(far, 3)) return 3;
    return -1;
  }
}
