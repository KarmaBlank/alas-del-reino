import 'dart:math' as math;
import 'dart:typed_data';

import 'package:vector_math/vector_math.dart';

import '../../planet/domain/biome.dart';
import '../../planet/domain/planet_config.dart';
import '../domain/dig_materials.dart';
import '../domain/dig_ops.dart';
import '../domain/dig_ores.dart';
import '../domain/voxel_grid.dart';
import 'dig_base.dart';

/// Vecinos re-mallados de un trozo (bits): −i, +i, −j, +j. Del lado sin
/// vecino, la malla se lleva al borde y a la altura del suelo natural
/// para tocar el parche en la misma arista (`picar.md` §5).
abstract final class DigSides {
  static const lowI = 1, highI = 2, lowJ = 4, highJ = 8;
}

/// Lo que sube la malla re-mallada sobre el parche para no pelear en
/// profundidad (`picar.md` §5). Los vértices del borde del conjunto (los
/// que se llevan a la línea del borde) no suben: así tocan el parche en
/// la misma arista, sin una rendija por donde se viera lo hundido (una
/// línea negra en el pasto).
const digLift = 0.008;

/// La malla de un trozo re-mallado, relativa a [origin] (para no perder
/// precisión a radio 12 500). Con uv para `terrain.fmat` (sin copas).
class DigChunkMesh {
  DigChunkMesh(this.chunk, this.origin, this.positions, this.normals,
      this.colors, this.uvs, this.indices);
  final int chunk;
  final Vector3 origin;
  final Float32List positions, normals, colors, uvs;
  final Uint32List indices;
  int get triangleCount => indices.length ~/ 3;
}

/// Lo que se manda al isolate: el planeta, el trozo, sus vecinos y las
/// operaciones que lo tocan (en orden).
typedef DigChunkJob = ({
  PlanetConfig config,
  List<({int chunk, int sides, List<List<num>> ops, bool cave})> chunks,
});

/// Corre en un isolate: re-malla los trozos del trabajo.
List<DigChunkMesh> buildDigChunks(DigChunkJob job) {
  final base = DigBase.of(job.config);
  return [
    for (final c in job.chunks)
      buildDigChunk(base, c.chunk, [
        for (final o in c.ops) ?DigOp.fromList(o),
      ], c.sides, cave: c.cave),
  ];
}

/// Re-malla el trozo [chunk] desde la densidad (`picar.md` §2, §5):
/// surface nets sobre puntos en los centros de las columnas (el trozo más
/// una columna de cada lado) y capas de 0,15 u. Cada trozo emite solo las
/// aristas de sus columnas, así dos vecinos no se pisan ni dejan rendija.
///
/// [cave]: el trozo tiene una cueva (las menas son más ricas, §14).
DigChunkMesh buildDigChunk(
    DigBase base, int chunk, List<DigOp> ops, int sides, {bool cave = false}) {
  final seed = base.sampler.config.seed;
  const n = VoxelGrid.chunk, np = n + 2; // puntos: −1..16
  final face = VoxelGrid.faceOfChunk(chunk);
  final i0 = VoxelGrid.ciOf(chunk) * n, j0 = VoxelGrid.cjOf(chunk) * n;
  const cs = VoxelGrid.cellSize;
  double uP(int p) => VoxelGrid.edge(i0 + p - 1) + cs / 2;
  double vP(int q) => VoxelGrid.edge(j0 + q - 1) + cs / 2;

  // Suelo natural en cada punto de costado.
  final b = Float64List(np * np);
  var lo = double.infinity, hi = -double.infinity;
  for (var q = 0; q < np; q++) {
    for (var p = 0; p < np; p++) {
      final r = base.radiusAt(face, uP(p), vP(q));
      b[q * np + p] = r;
      lo = math.min(lo, r);
      hi = math.max(hi, r);
    }
  }
  final minB = lo, maxB = hi;
  lo -= 0.45;
  hi += 0.45;
  for (final o in ops) {
    final len = o.center.length;
    switch (o.kind) {
      case DigOpKind.dig:
      case DigOpKind.carve:
        lo = math.min(lo, len - o.radius - 0.3);
      case DigOpKind.add:
        hi = math.max(hi, len + o.radius + 0.3);
      case DigOpKind.flat:
      case DigOpKind.flatCut:
        lo = math.min(lo, o.plane - 0.3);
        hi = math.max(hi, o.plane + 0.3);
    }
  }
  // Hasta la roca dura (`picar.md` §3.1), con un pelín de aire debajo.
  lo = math.max(lo, minB - DigOps.maxDepth - 0.6);
  hi = math.min(hi, maxB + 3.6);
  const layer = VoxelGrid.layer;
  final nl = ((hi - lo) / layer).ceil() + 1;

  // Direcciones y densidad en cada punto.
  final dirs = List<Vector3>.generate(np * np, (k) {
    final p = k % np, q = k ~/ np;
    return VoxelGrid.direction(face, uP(p), vP(q));
  });
  final f = Float64List(np * np * nl);
  int fi(int p, int q, int l) => (l * np + q) * np + p;
  for (var q = 0; q < np; q++) {
    for (var p = 0; p < np; p++) {
      final d = dirs[q * np + p], br = b[q * np + p];
      for (var l = 0; l < nl; l++) {
        final r = lo + l * layer;
        f[fi(p, q, l)] = ops.isEmpty
            ? br - r
            : DigOps.densityWith(br, d.x * r, d.y * r, d.z * r, ops);
      }
    }
  }

  // Un vértice por celda que cruza la superficie, en (p, q, l) fraccional.
  const nc = np - 1; // celdas: 0..16 (la k va del punto k al k+1)
  final ncl = nl - 1;
  final vIndex = Int32List(nc * nc * math.max(ncl, 1))..fillRange(0, nc * nc * math.max(ncl, 1), -1);
  int ci(int p, int q, int l) => (l * nc + q) * nc + p;
  final vp = <double>[]; // p, q, l fraccionales
  final vcell = <int>[]; // la celda (p, q) de cada vértice
  const corners = [
    [0, 0, 0], [1, 0, 0], [0, 1, 0], [1, 1, 0],
    [0, 0, 1], [1, 0, 1], [0, 1, 1], [1, 1, 1],
  ];
  const edges = [
    [0, 1], [2, 3], [4, 5], [6, 7], // a lo largo de p
    [0, 2], [1, 3], [4, 6], [5, 7], // de q
    [0, 4], [1, 5], [2, 6], [3, 7], // de l
  ];
  final cv = Float64List(8);
  for (var l = 0; l < ncl; l++) {
    for (var q = 0; q < nc; q++) {
      for (var p = 0; p < nc; p++) {
        var inside = 0;
        for (var k = 0; k < 8; k++) {
          final c = corners[k];
          cv[k] = f[fi(p + c[0], q + c[1], l + c[2])];
          if (cv[k] > 0) inside++;
        }
        if (inside == 0 || inside == 8) continue;
        var sp = 0.0, sq = 0.0, sl = 0.0;
        var count = 0;
        for (final e in edges) {
          final a = cv[e[0]], bb = cv[e[1]];
          if ((a > 0) == (bb > 0)) continue;
          final t = a / (a - bb);
          final ca = corners[e[0]], cb = corners[e[1]];
          sp += ca[0] + (cb[0] - ca[0]) * t;
          sq += ca[1] + (cb[1] - ca[1]) * t;
          sl += ca[2] + (cb[2] - ca[2]) * t;
          count++;
        }
        vIndex[ci(p, q, l)] = vp.length ~/ 3;
        vp.addAll([p + sp / count, q + sq / count, l + sl / count]);
        vcell.addAll([p, q]);
      }
    }
  }

  // Posiciones: (u, v, r). Del lado sin vecino, la primera y la última
  // celda se llevan a la línea del borde y al suelo natural.
  final vc = vp.length ~/ 3;
  final center = VoxelGrid.direction(face, VoxelGrid.edge(i0 + n ~/ 2),
      VoxelGrid.edge(j0 + n ~/ 2));
  // El origen, en una rejilla de [originGrid] u: los trozos vecinos
  // comparten el mismo (casi siempre) y cada uno es exacto en float32, así
  // la costura entre trozos no abre rendijas de redondeo (líneas negras).
  final c0 = center *
      base.radiusAt(face, VoxelGrid.edge(i0 + n ~/ 2), VoxelGrid.edge(j0 + n ~/ 2));
  double snap(double x) => (x / originGrid).roundToDouble() * originGrid;
  final origin = Vector3(snap(c0.x), snap(c0.y), snap(c0.z));
  final snappedV = Uint8List(vc);
  final pos = Float32List(vc * 3), nor = Float32List(vc * 3);
  final col = Float32List(vc * 4), uv = Float32List(vc * 2);
  final world = List<Vector3>.filled(vc, Vector3.zero());
  final uEdge0 = VoxelGrid.edge(i0), uEdge1 = VoxelGrid.edge(i0 + n);
  final vEdge0 = VoxelGrid.edge(j0), vEdge1 = VoxelGrid.edge(j0 + n);
  for (var k = 0; k < vc; k++) {
    final fp = vp[k * 3], fq = vp[k * 3 + 1], fl = vp[k * 3 + 2];
    var u = uP(0) + fp * cs, v = vP(0) + fq * cs;
    var r = lo + fl * layer;
    var snapped = false;
    final cellP = vcell[k * 2], cellQ = vcell[k * 2 + 1];
    if (cellP <= 0 && sides & DigSides.lowI == 0) {
      u = uEdge0;
      snapped = true;
    } else if (cellP >= nc - 1 && sides & DigSides.highI == 0) {
      u = uEdge1;
      snapped = true;
    }
    if (cellQ <= 0 && sides & DigSides.lowJ == 0) {
      v = vEdge0;
      snapped = true;
    } else if (cellQ >= nc - 1 && sides & DigSides.highJ == 0) {
      v = vEdge1;
      snapped = true;
    }
    final g = base.at(face, u, v);
    if (snapped) {
      r = g.radius;
      snappedV[k] = 1;
    }
    final d = VoxelGrid.direction(face, u, v);
    final w = d * (snapped ? r : r + digLift);
    world[k] = w;
    pos
      ..[k * 3] = w.x - origin.x
      ..[k * 3 + 1] = w.y - origin.y
      ..[k * 3 + 2] = w.z - origin.z;
    // Color: el del terreno cerca de la superficie natural; más hondo (o
    // sumado), el del material (§3).
    final above = r - g.radius;
    // Las paredes y el techo de un hoyo son del material de adentro
    // aunque estén cerca de la superficie (si no, quedaban verdes y a la
    // sombra casi negras); lo aplanado, de la capa de arriba sin pasto.
    final (m: m0, :added, :dug) = DigOps.materialWith(
        w.x,
        w.y,
        w.z,
        g.radius,
        ops,
        (depth) => DigRules.layer(g.biome, g.color, depth),
        DigRules.flatTop(g.biome, g.color));
    // Las vetas de la piedra (§14), en el punto de la superficie.
    final m = DigOres.refine(seed, m0, added, w.x, w.y, w.z, -above,
        cave: cave ? 1 : 0);
    var (cr, cg, cb) = _color(m, g.color, above, added, dug);
    // En la pared de una cueva la mena asoma en puntos aislados (§15.3):
    // fuera de ellos, piedra.
    if (cave && dug > 0 && m != m0 && !DigOres.wallSpeck(w.x, w.y, w.z)) {
      (cr, cg, cb) = _color(m0, g.color, above, added, dug);
    }
    // Y la piedra de la pared varía de tono: se lee como roca (§15.3).
    if (cave && dug > 0 && m0 == DigMaterial.stone) {
      final (kr, kg, kb) = DigOres.wallShade(w.x, w.y, w.z);
      cr *= kr;
      cg *= kg;
      cb *= kb;
    }
    col
      ..[k * 4] = cr
      ..[k * 4 + 1] = cg
      ..[k * 4 + 2] = cb
      // La pared de una cueva va por la piedra tallada de `terrain.fmat`
      // (alfa 0,55; las rocas de la escenografía van con 0,6): caras
      // planas que se marcan aun sin sol, vetas y grietas; con el alfa 1
      // del suelo se veía lisa (§15.3).
      ..[k * 4 + 3] = cave && (dug >= 0.25 || added) ? 0.55 : 1;
    uv
      ..[k * 2] = 0
      ..[k * 2 + 1] = 10; // terreno sin copas (`scenery_v2.md` §19)
  }

  // Caras: por cada arista propia que cruza la superficie, un cuadro con
  // los vértices de las 4 celdas de alrededor, de frente al aire.
  final idx = <int>[];
  final nacc = List<Vector3>.generate(vc, (_) => Vector3.zero());
  void quad(int a, int b2, int c, int d, Vector3 out) {
    if (a < 0 || b2 < 0 || c < 0 || d < 0) return;
    // Todo sobre la línea del borde: un cuadro sin área (volteado al azar).
    if (snappedV[a] + snappedV[b2] + snappedV[c] + snappedV[d] == 4) return;
    final n1 = (world[b2] - world[a]).cross(world[c] - world[a]);
    final flip = n1.dot(out) < 0;
    final tris = flip ? [a, c, b2, a, d, c] : [a, b2, c, a, c, d];
    for (var t = 0; t < 6; t += 3) {
      final x = world[tris[t]], y = world[tris[t + 1]], z = world[tris[t + 2]];
      final fn = (y - x).cross(z - x);
      // En una pendiente la superficie cruza varias capas en la misma
      // columna del borde: al llevarlas todas a la línea del borde y al
      // suelo, sus triángulos se doblan y miran hacia abajo (negros, y
      // oscurecían las normales de alrededor). Esos no se emiten: debajo
      // está el parche, a la misma altura. El borde queda lejos de lo
      // picado (§5), así que ahí todo mira hacia arriba.
      if (snappedV[tris[t]] + snappedV[tris[t + 1]] + snappedV[tris[t + 2]] >
              0 &&
          (fn.dot(out) <= 0 || fn.dot(x) <= 0)) {
        continue;
      }
      idx.addAll([tris[t], tris[t + 1], tris[t + 2]]);
      for (var s = 0; s < 3; s++) {
        nacc[tris[t + s]].add(fn);
      }
    }
  }

  Vector3 pointAt(int p, int q, int l) => dirs[q * np + p] * (lo + l * layer);

  for (var l = 0; l < nl; l++) {
    for (var q = 1; q <= n; q++) {
      for (var p = 1; p <= n; p++) {
        final f0 = f[fi(p, q, l)];
        // Radial: (p, q, l)–(p, q, l+1).
        if (l + 1 < nl) {
          final f1 = f[fi(p, q, l + 1)];
          if ((f0 > 0) != (f1 > 0)) {
            final out = f0 > 0
                ? pointAt(p, q, l + 1) - pointAt(p, q, l)
                : pointAt(p, q, l) - pointAt(p, q, l + 1);
            quad(vIndex[ci(p - 1, q - 1, l)], vIndex[ci(p, q - 1, l)],
                vIndex[ci(p, q, l)], vIndex[ci(p - 1, q, l)], out);
          }
        }
        if (l < 1 || l >= ncl) continue;
        // A lo largo de p: (p, q, l)–(p+1, q, l).
        if (p + 1 < np) {
          final f1 = f[fi(p + 1, q, l)];
          if ((f0 > 0) != (f1 > 0)) {
            final out = f0 > 0
                ? pointAt(p + 1, q, l) - pointAt(p, q, l)
                : pointAt(p, q, l) - pointAt(p + 1, q, l);
            quad(vIndex[ci(p, q - 1, l - 1)], vIndex[ci(p, q, l - 1)],
                vIndex[ci(p, q, l)], vIndex[ci(p, q - 1, l)], out);
          }
        }
        // A lo largo de q: (p, q, l)–(p, q+1, l).
        if (q + 1 < np) {
          final f1 = f[fi(p, q + 1, l)];
          if ((f0 > 0) != (f1 > 0)) {
            final out = f0 > 0
                ? pointAt(p, q + 1, l) - pointAt(p, q, l)
                : pointAt(p, q, l) - pointAt(p, q + 1, l);
            quad(vIndex[ci(p - 1, q, l - 1)], vIndex[ci(p, q, l - 1)],
                vIndex[ci(p, q, l)], vIndex[ci(p - 1, q, l)], out);
          }
        }
      }
    }
  }
  dropLooseTriangles(idx, vc, vcell, nc);
  for (var k = 0; k < vc; k++) {
    final v = nacc[k];
    if (snappedV[k] == 1) {
      // En el borde, la normal del suelo natural: la misma que el parche
      // vecino (sin costura de luz) y sin los dobleces de la pendiente.
      v.setFrom(_baseNormal(base, face, world[k]));
    } else if (v.length2 > 1e-30) {
      v.normalize();
    } else {
      v.setFrom(world[k].normalized());
    }
    nor
      ..[k * 3] = v.x
      ..[k * 3 + 1] = v.y
      ..[k * 3 + 2] = v.z;
  }
  return DigChunkMesh(
      chunk, origin, pos, nor, col, uv, Uint32List.fromList(idx));
}

/// Pedazos de malla sueltos de menos de este número de triángulos que
/// no tocan el borde del trozo no se emiten (`picar.md` §3): láminas de
/// suelo colgando del borde de un cráter en una loma.
const looseMaxTriangles = 24;

/// Quita de [idx] los pedazos sueltos (unidos por vértices compartidos)
/// chicos y lejos del borde del trozo ([vcell]: la celda (p, q) de cada
/// vértice; las celdas 0 y [nc] − 1 son el borde).
void dropLooseTriangles(List<int> idx, int vc, List<int> vcell, int nc) {
  final parent = List<int>.generate(vc, (k) => k);
  int find(int a) {
    while (parent[a] != a) {
      parent[a] = parent[parent[a]];
      a = parent[a];
    }
    return a;
  }

  for (var t = 0; t < idx.length; t += 3) {
    final a = find(idx[t]);
    for (var s = 1; s < 3; s++) {
      final b = find(idx[t + s]);
      if (a != b) parent[b] = a;
    }
  }
  final count = <int, int>{};
  final edge = <int>{};
  for (var t = 0; t < idx.length; t += 3) {
    final r = find(idx[t]);
    count[r] = (count[r] ?? 0) + 1;
  }
  for (var k = 0; k < vc; k++) {
    final p = vcell[k * 2], q = vcell[k * 2 + 1];
    if (p <= 1 || q <= 1 || p >= nc - 2 || q >= nc - 2) edge.add(find(k));
  }
  if (count.length < 2) return;
  final out = <int>[];
  for (var t = 0; t < idx.length; t += 3) {
    final r = find(idx[t]);
    if (count[r]! < looseMaxTriangles && !edge.contains(r)) continue;
    out.addAll([idx[t], idx[t + 1], idx[t + 2]]);
  }
  idx
    ..clear()
    ..addAll(out);
}

/// La normal del suelo natural en [p] (diferencias de 0,15 u en la base).
Vector3 _baseNormal(DigBase base, int face, Vector3 p) {
  final up = p.normalized();
  final f = VoxelGrid.faceUv(up);
  const e = VoxelGrid.cellSize / 2;
  Vector3 at(double u, double v) =>
      VoxelGrid.direction(face, u, v) * base.radiusAt(face, u, v);
  final du = at(f.u + e, f.v) - at(f.u - e, f.v);
  final dv = at(f.u, f.v + e) - at(f.u, f.v - e);
  final n = du.cross(dv);
  if (n.length2 < 1e-30) return up;
  n.normalize();
  return n.dot(up) < 0 ? -n : n;
}

/// Rejilla del origen de los trozos (u): múltiplos exactos en float32.
const originGrid = 64.0;

/// Color lineal de un vértice: el del terreno [top] en la superficie
/// natural, que pasa al del material entre 0,05 y 0,15 u de hondura, o en
/// cuanto lo cava una operación ([dug], su peso: el borde del hoyo se
/// funde); o el del material sumado.
(double, double, double) _color(
    DigMaterial m, LinearColor top, double above, bool added, double dug) {
  final (mr, mg, mb) = DigRules.color(m, top);
  if (added && above > 0.03) return (mr, mg, mb);
  final t = math.max(((-above - 0.05) / 0.1).clamp(0.0, 1.0),
      (dug / 0.25).clamp(0.0, 1.0));
  return (
    top.r + (mr - top.r) * t,
    top.g + (mg - top.g) * t,
    top.b + (mb - top.b) * t,
  );
}
