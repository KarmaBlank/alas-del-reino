import 'dart:math' as math;
import 'dart:typed_data';

import 'package:vector_math/vector_math.dart';

import '../../scenery/data/mesh_arrays.dart';
import '../domain/base_grid.dart';
import '../domain/pieces.dart';
import '../domain/pillar_depth.dart';
import '../domain/wall_holes.dart';
import 'piece_meshes.dart';

/// La malla de una pared con huecos (`construccion_v3.md` §5): la de la
/// pieza con los cuadros abiertos recortados, un marco del material en
/// los bordes de cada hueco y, donde lo hay, el panel de vidrio. Una
/// malla por (tipo, máscara); la vista las guarda en caché.
abstract final class WallHoleMeshes {
  /// La pared [type] con la máscara [mask], en el mundo (escala de la
  /// pieza, como `PieceMeshes.build`).
  static MeshArrays build(String type, int mask, {int joints = 0}) {
    final s = Pieces.of(type)?.scale ?? 1;
    final m = model(type, mask, joints: joints);
    if (s == 1) return m;
    final pos = Float32List.fromList(m.positions);
    for (var i = 0; i < pos.length; i++) {
      pos[i] *= s;
    }
    return MeshArrays(pos, m.normals, m.colors, m.uvs, m.indices);
  }

  /// El hueco de un marco de puerta (columnas 1–2, filas 0–2): justo la
  /// hoja de la puerta de madera (`PieceMeshes.doorOpen`).
  static final int doorMask = WallHoles.bit(0, 1) |
      WallHoles.bit(0, 2) |
      WallHoles.bit(1, 1) |
      WallHoles.bit(1, 2) |
      WallHoles.bit(2, 1) |
      WallHoles.bit(2, 2);

  /// El de un marco de ventana (½ × ½, columnas 1–2, filas 1–2), con
  /// vidrio.
  static final int windowMask = (WallHoles.bit(1, 1) |
          WallHoles.bit(1, 2) |
          WallHoles.bit(2, 1) |
          WallHoles.bit(2, 2)) *
      0x10001;

  /// Un marco de puerta o de ventana (2b, `Pieces.frames`): la pared de
  /// su material con el hueco y un marco más grueso que el automático
  /// (jambas, dintel y, en la ventana, alféizar), que asoma de la pared.
  static MeshArrays frameModel(String id) {
    final f = Pieces.frames[id]!;
    final b = MeshBuilder();
    final wall = model(f.wall, f.door ? doorMask : windowMask);
    PieceMeshes.appendMesh(b, wall);
    final wood = f.wall == Pieces.paredTroncos || f.wall == Pieces.paredAdobe;
    final col = wood ? Vector3(0.42, 0.28, 0.17) : Vector3(0.7, 0.68, 0.62);
    final mark = wood ? SurfaceMark.bark : SurfaceMark.stone;
    const x = WallHoles.cellW, top = 3 * WallHoles.cellH;
    const j = 0.024, z = 0.05;
    final bottom = f.door ? 0.0 : WallHoles.cellH;
    for (final s in [-1.0, 1.0]) {
      final a = s * x, c = s * (x + j);
      PieceMeshes.box(b, Vector3(math.min(a, c), bottom, -z),
          Vector3(math.max(a, c), top, z), col, mark);
    }
    PieceMeshes.box(b, Vector3(-x - j - 0.01, top, -z - 0.004),
        Vector3(x + j + 0.01, top + 0.03, z + 0.004), col * 0.92, mark);
    if (!f.door) {
      PieceMeshes.box(b, Vector3(-x - j - 0.006, bottom - 0.018, -z - 0.01),
          Vector3(x + j + 0.006, bottom, z + 0.01), col * 0.95, mark);
    }
    return b.build();
  }

  static final _bases = <(String, int), MeshArrays>{};

  /// En unidades de modelo. [joints]: las uniones con paredes apiladas
  /// (`WallJoints`, §2.4 de v3).
  static MeshArrays model(String type, int mask, {int joints = 0}) {
    // El pilar a la medida del terreno (§2.1 v3).
    if (PillarDepth.applies(type)) {
      final s = Pieces.of(type)?.scale ?? 1;
      final down = PillarDepth.depthOf(mask) / s;
      return switch (type) {
        Pieces.cimientoPiedra => v3FootingModel(down),
        Pieces.piloteTronco => v3LogPileModel(down),
        _ => v3PillarModel(down),
      };
    }
    // La malla entera de la pared, una vez por tipo (son pocos tipos que
    // se abren; armarla era la mitad del tiempo de cada variante).
    final base = _bases[(type, joints)] ??=
        PieceMeshes.model(type, joints: joints);
    final holes = WallHoles.holes(mask);
    if (holes == 0) return base;
    final rows = WallHoles.rowsOf(type);
    const half = BaseRules.modelCell / 2;
    const cw = WallHoles.cellW, ch = WallHoles.cellH;
    bool open(int r, int c) =>
        r >= 0 && r < rows && c >= 0 && c < WallHoles.cols &&
        holes & WallHoles.bit(r, c) != 0;
    // Los rectángulos abiertos, por fila juntando columnas seguidas.
    final rects = <(double, double, double, double)>[];
    for (var r = 0; r < rows; r++) {
      var c = 0;
      while (c < WallHoles.cols) {
        if (!open(r, c)) {
          c++;
          continue;
        }
        final c0 = c;
        while (c < WallHoles.cols && open(r, c)) {
          c++;
        }
        // Un hueco en el borde de la pared se lleva también lo que sale
        // de ella (el canto, la moldura); uno abajo, el zócalo no.
        final x0 = c0 == 0 ? -half - 0.05 : -half + c0 * cw;
        final x1 = c == WallHoles.cols ? half + 0.05 : -half + c * cw;
        final y0 = r * ch;
        final y1 = r == rows - 1 ? r * ch + ch + 0.05 : (r + 1) * ch;
        rects.add((x0, x1, y0, y1));
      }
    }
    final b = MeshBuilder();
    _carve(base, rects, b);

    // El grueso de la pared: lo que ocupa en z dentro de su cuerpo.
    var z0 = 0.0, z1 = 0.0;
    for (var i = 0; i < base.vertexCount; i++) {
      final y = base.positions[i * 3 + 1];
      if (y < 0.03 || y > rows * ch - 0.03) continue;
      final z = base.positions[i * 3 + 2];
      z0 = math.min(z0, z);
      z1 = math.max(z1, z);
    }
    z0 = math.max(z0, -0.06) - 0.004;
    z1 = math.min(z1, 0.06) + 0.004;

    // El marco: en cada borde entre un hueco y un cuadro con material.
    final wood = type == Pieces.pared ||
        type == Pieces.mediaPared ||
        type == Pieces.paredAdobe ||
        type == Pieces.mediaParedAdobe ||
        type == Pieces.paredTroncos ||
        type == Pieces.mediaParedTroncos;
    final side = wood ? Vector3(0.45, 0.3, 0.18) : Vector3(0.6, 0.58, 0.54);
    final lintel = wood ? Vector3(0.4, 0.27, 0.16) : Vector3(0.68, 0.66, 0.6);
    final mark = wood ? SurfaceMark.bark : SurfaceMark.stone;
    const t = 0.016;
    for (var r = 0; r < rows; r++) {
      for (var c = 0; c < WallHoles.cols; c++) {
        if (!open(r, c)) continue;
        final x0 = -half + c * cw, x1 = x0 + cw;
        final y0 = r * ch, y1 = y0 + ch;
        // Izquierda y derecha (con material al lado).
        if (c > 0 && !open(r, c - 1)) {
          PieceMeshes.box(b, Vector3(x0, y0, z0), Vector3(x0 + t, y1, z1),
              side, mark);
        }
        if (c < WallHoles.cols - 1 && !open(r, c + 1)) {
          PieceMeshes.box(b, Vector3(x1 - t, y0, z0), Vector3(x1, y1, z1),
              side, mark);
        }
        // Arriba: el dintel, un poco más ancho que el hueco.
        if (r < rows - 1 && !open(r + 1, c)) {
          PieceMeshes.box(
              b,
              Vector3(x0 - (c > 0 && !open(r, c - 1) ? 0 : 0.004),
                  y1 - t * 1.4, z0 - 0.004),
              Vector3(x1 + (c < WallHoles.cols - 1 && !open(r, c + 1)
                      ? 0
                      : 0.004),
                  y1, z1 + 0.004),
              lintel,
              mark);
        }
        // Abajo: el alféizar (no en la fila del suelo: ahí es puerta).
        if (r > 0 && !open(r - 1, c)) {
          PieceMeshes.box(b, Vector3(x0, y0, z0 - 0.006),
              Vector3(x1, y0 + t, z1 + 0.006), lintel, mark);
        }
        // El vidrio: un panel fino al medio del grueso.
        if (WallHoles.glass(mask) & WallHoles.bit(r, c) != 0) {
          PieceMeshes.box(
              b,
              Vector3(x0, y0, -0.003),
              Vector3(x1, y1, 0.003),
              Vector3(0.72, 0.84, 0.9),
              SurfaceMark.plain);
        }
      }
    }
    return b.build();
  }

  /// Copia [m] en [b] sin lo que cae dentro de los rectángulos [rects]
  /// (x0, x1, y0, y1; todo el grueso en z). Cada triángulo se parte en
  /// polígonos convexos fuera de cada rectángulo.
  static void _carve(MeshArrays m, List<(double, double, double, double)> rects,
      MeshBuilder b) {
    for (var t = 0; t < m.indices.length; t += 3) {
      var polys = <List<_V>>[
        [for (var k = 0; k < 3; k++) _V.of(m, m.indices[t + k])],
      ];
      // Si ningún rectángulo lo toca, el triángulo pasa entero (sin
      // medir su área: es de la malla original).
      var cut = false;
      for (final (x0, x1, y0, y1) in rects) {
        final next = <List<_V>>[];
        for (final p in polys) {
          var minX = double.infinity, maxX = -double.infinity;
          var minY = double.infinity, maxY = -double.infinity;
          for (final v in p) {
            minX = math.min(minX, v.p[0]);
            maxX = math.max(maxX, v.p[0]);
            minY = math.min(minY, v.p[1]);
            maxY = math.max(maxY, v.p[1]);
          }
          if (maxX <= x0 || minX >= x1 || maxY <= y0 || minY >= y1) {
            next.add(p);
            continue;
          }
          // Las 4 partes de afuera: x < x0; x > x1; y < y0 y y > y1 (con
          // x entre x0 y x1).
          void keep(List<_V> q) {
            if (q.length >= 3) next.add(q);
          }

          cut = true;
          keep(_clip(p, 0, x0, below: true));
          keep(_clip(p, 0, x1, below: false));
          final mid = _clip(_clip(p, 0, x0, below: false), 0, x1, below: true);
          keep(_clip(mid, 1, y0, below: true));
          keep(_clip(mid, 1, y1, below: false));
        }
        polys = next;
        if (polys.isEmpty) break;
      }
      for (final p in polys) {
        if (cut && _area(p) < 1e-9) continue;
        final ids = [for (final v in p) v.add(b)];
        for (var k = 1; k + 1 < ids.length; k++) {
          b.triangle(ids[0], ids[k], ids[k + 1]);
        }
      }
    }
  }

  /// Sutherland–Hodgman contra el plano eje [axis] = [at]: se queda con
  /// lo de abajo ([below]) o lo de arriba.
  static List<_V> _clip(List<_V> p, int axis, double at,
      {required bool below}) {
    if (p.isEmpty) return p;
    bool inside(_V v) => below ? v.p[axis] <= at : v.p[axis] >= at;
    final out = <_V>[];
    for (var i = 0; i < p.length; i++) {
      final a = p[i], c = p[(i + 1) % p.length];
      final ia = inside(a), ic = inside(c);
      if (ia) out.add(a);
      if (ia != ic) {
        final t = (at - a.p[axis]) / (c.p[axis] - a.p[axis]);
        out.add(_V.lerp(a, c, t));
      }
    }
    return out;
  }

  static double _area(List<_V> p) {
    var sum = Vector3.zero();
    final o = Vector3(p[0].p[0], p[0].p[1], p[0].p[2]);
    for (var k = 1; k + 1 < p.length; k++) {
      final a = Vector3(p[k].p[0], p[k].p[1], p[k].p[2]) - o;
      final c = Vector3(p[k + 1].p[0], p[k + 1].p[1], p[k + 1].p[2]) - o;
      sum += a.cross(c);
    }
    return sum.length * 0.5;
  }
}

/// Un vértice con todo lo que lleva (posición, normal, color, uv).
class _V {
  _V(this.p, this.n, this.c, this.uv);

  factory _V.of(MeshArrays m, int i) => _V(
        [for (var k = 0; k < 3; k++) m.positions[i * 3 + k]],
        [for (var k = 0; k < 3; k++) m.normals[i * 3 + k]],
        [for (var k = 0; k < 4; k++) m.colors[i * 4 + k]],
        [m.uvs[i * 2], m.uvs[i * 2 + 1]],
      );

  factory _V.lerp(_V a, _V b, double t) {
    List<double> mix(List<double> x, List<double> y) =>
        [for (var k = 0; k < x.length; k++) x[k] + (y[k] - x[k]) * t];
    return _V(mix(a.p, b.p), mix(a.n, b.n), mix(a.c, b.c), mix(a.uv, b.uv));
  }

  final List<double> p, n, c, uv;

  int add(MeshBuilder b) {
    final nn = Vector3(n[0], n[1], n[2]);
    if (nn.length2 > 1e-12) nn.normalize();
    return b.vertex(Vector3(p[0], p[1], p[2]), nn, Vector3(c[0], c[1], c[2]),
        c[3],
        u: uv[0], v: uv[1]);
  }
}
