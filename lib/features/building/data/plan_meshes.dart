import 'dart:math' as math;
import 'dart:typed_data';

import 'package:vector_math/vector_math.dart';

import '../../scenery/data/mesh_arrays.dart';
import '../domain/base_grid.dart';
import '../domain/blueprints.dart';
import '../domain/pieces.dart';
import 'piece_meshes.dart';

/// Una malla unida para un plano entero o un andamio (`construccion.md`
/// §9.2, §13): las mallas de sus piezas, cada una con su matriz, en una
/// sola (un nodo, un dibujo). Sin motor gráfico.
abstract final class PlanMeshes {
  static final Map<String, MeshArrays> _pieces = {};

  /// Une las piezas (tipo, matriz al mundo).
  static MeshArrays merge(Iterable<(String, Matrix4)> parts) {
    final list = [
      for (final (type, m) in parts)
        (_pieces.putIfAbsent(type, () => PieceMeshes.build(type)), m),
    ];
    var verts = 0, idx = 0;
    for (final (a, _) in list) {
      verts += a.vertexCount;
      idx += a.indices.length;
    }
    final pos = Float32List(verts * 3), nor = Float32List(verts * 3);
    final col = Float32List(verts * 4), uv = Float32List(verts * 2);
    final ind = Uint32List(idx);
    var v0 = 0, i0 = 0;
    final p = Vector3.zero(), n = Vector3.zero();
    for (final (a, m) in list) {
      for (var k = 0; k < a.vertexCount; k++) {
        p.setValues(
            a.positions[k * 3], a.positions[k * 3 + 1], a.positions[k * 3 + 2]);
        m.transform3(p);
        n.setValues(a.normals[k * 3], a.normals[k * 3 + 1], a.normals[k * 3 + 2]);
        m.rotate3(n);
        n.normalize();
        final o = (v0 + k) * 3;
        pos[o] = p.x;
        pos[o + 1] = p.y;
        pos[o + 2] = p.z;
        nor[o] = n.x;
        nor[o + 1] = n.y;
        nor[o + 2] = n.z;
      }
      col.setRange(v0 * 4, (v0 + a.vertexCount) * 4, a.colors);
      if (a.uvs.length == a.vertexCount * 2) {
        uv.setRange(v0 * 2, (v0 + a.vertexCount) * 2, a.uvs);
      }
      for (var k = 0; k < a.indices.length; k++) {
        ind[i0 + k] = a.indices[k] + v0;
      }
      v0 += a.vertexCount;
      i0 += a.indices.length;
    }
    return MeshArrays(pos, nor, col, uv, ind);
  }

  /// La matriz del marco de una base: del marco (x, h, z) al mundo.
  static Matrix4 frameMatrix(BaseFrame f) => Matrix4.columns(
        Vector4(f.east.x, f.east.y, f.east.z, 0),
        Vector4(f.up.x, f.up.y, f.up.z, 0),
        Vector4(f.north.x, f.north.y, f.north.z, 0),
        Vector4(f.center.x, f.center.y, f.center.z, 1),
      );

  /// La matriz de [p] dentro del marco (sin inclinación): la misma que
  /// `PieceRecords.matrix` sin el marco.
  static Matrix4 localMatrix(PlanPiece p) {
    final cs = math.cos(p.yaw), sn = math.sin(p.yaw);
    return Matrix4.columns(
      Vector4(cs, 0, sn, 0),
      Vector4(0, 1, 0, 0),
      Vector4(-sn, 0, cs, 0),
      Vector4(p.x, p.h, p.z, 1),
    );
  }

  /// El cuerpo del fantasma de un plano (§13): sus piezas sin caminos, en
  /// el marco del plano (esquina en 0, piso en 0), opaco. Se une una vez
  /// por plano y giro y se mueve con la matriz del nodo.
  static MeshArrays planBody(Blueprint bp, int quarter) => opaque(merge([
        for (final p in bp.placed(0, 0, 0, quarter))
          if (!Pieces.of(p.type)!.isPath) (p.type, localMatrix(p)),
      ]));

  /// [m] llevada por [t] (posiciones y normales).
  static MeshArrays moved(MeshArrays m, Matrix4 t) {
    final pos = Float32List.fromList(m.positions);
    final nor = Float32List.fromList(m.normals);
    final v = Vector3.zero();
    for (var k = 0; k < m.vertexCount; k++) {
      v.setValues(pos[k * 3], pos[k * 3 + 1], pos[k * 3 + 2]);
      t.transform3(v);
      pos.setAll(k * 3, [v.x, v.y, v.z]);
      v.setValues(nor[k * 3], nor[k * 3 + 1], nor[k * 3 + 2]);
      t.rotate3(v);
      v.normalize();
      nor.setAll(k * 3, [v.x, v.y, v.z]);
    }
    return MeshArrays(pos, nor, m.colors, m.uvs, m.indices);
  }

  /// Varias mallas en una (ya en su lugar).
  static MeshArrays join(List<MeshArrays> ms) {
    var verts = 0, idx = 0;
    for (final a in ms) {
      verts += a.vertexCount;
      idx += a.indices.length;
    }
    final pos = Float32List(verts * 3), nor = Float32List(verts * 3);
    final col = Float32List(verts * 4), uv = Float32List(verts * 2);
    final ind = Uint32List(idx);
    var v0 = 0, i0 = 0;
    for (final a in ms) {
      pos.setAll(v0 * 3, a.positions);
      nor.setAll(v0 * 3, a.normals);
      col.setAll(v0 * 4, a.colors);
      if (a.uvs.length == a.vertexCount * 2) uv.setAll(v0 * 2, a.uvs);
      for (var k = 0; k < a.indices.length; k++) {
        ind[i0 + k] = a.indices[k] + v0;
      }
      v0 += a.vertexCount;
      i0 += a.indices.length;
    }
    return MeshArrays(pos, nor, col, uv, ind);
  }

  /// El contorno del piso de un plano de [w] × [d] celdas con esquina en
  /// (ox, oz) y una flecha afuera de cada puerta que apunta hacia ella
  /// (§9.2), pegados al suelo ([groundAt]) en el marco de la base. Cinta
  /// plana con una aleta parada, por las dos caras.
  static MeshArrays outline(int w, int d, double ox, double oz,
      List<PlanDoor> doors, double Function(double x, double z) groundAt,
      {double width = 0.08, double fin = 0.06, double lift = 0.03}) {
    const c = BaseRules.cell;
    final pos = <double>[], ind = <int>[];
    void quad(Vector3 a, Vector3 b, Vector3 cc, Vector3 dd) {
      final v = pos.length ~/ 3;
      for (final p in [a, b, cc, dd]) {
        pos.addAll([p.x, p.y, p.z]);
      }
      ind.addAll([v, v + 1, v + 2, v, v + 2, v + 3]);
      ind.addAll([v, v + 2, v + 1, v, v + 3, v + 2]);
    }

    void tri(Vector3 a, Vector3 b, Vector3 cc) {
      final v = pos.length ~/ 3;
      for (final p in [a, b, cc]) {
        pos.addAll([p.x, p.y, p.z]);
      }
      ind.addAll([v, v + 1, v + 2, v, v + 2, v + 1]);
    }

    double y(double x, double z) => groundAt(x, z) + lift;
    // El borde, de a media celda: cinta plana y aleta.
    final corners = [
      (ox, oz),
      (ox + w * c, oz),
      (ox + w * c, oz + d * c),
      (ox, oz + d * c),
    ];
    for (var k = 0; k < 4; k++) {
      final (x0, z0) = corners[k];
      final (x1, z1) = corners[(k + 1) % 4];
      final len = math.sqrt((x1 - x0) * (x1 - x0) + (z1 - z0) * (z1 - z0));
      final n = math.max(1, (len / (c / 2)).round());
      final px = -(z1 - z0) / len * width / 2, pz = (x1 - x0) / len * width / 2;
      for (var s = 0; s < n; s++) {
        final ax = x0 + (x1 - x0) * s / n, az = z0 + (z1 - z0) * s / n;
        final bx = x0 + (x1 - x0) * (s + 1) / n;
        final bz = z0 + (z1 - z0) * (s + 1) / n;
        final ya = y(ax, az), yb = y(bx, bz);
        quad(Vector3(ax - px, ya, az - pz), Vector3(bx - px, yb, bz - pz),
            Vector3(bx + px, yb, bz + pz), Vector3(ax + px, ya, az + pz));
        quad(Vector3(ax, ya, az), Vector3(bx, yb, bz),
            Vector3(bx, yb + fin, bz), Vector3(ax, ya + fin, az));
      }
    }
    // La flecha: de 1,6 u afuera hasta 0,8 u de la puerta.
    for (final e in doors) {
      final ux = -e.nx, uz = -e.nz; // hacia la puerta
      final sx = -uz, sz = ux; // a un lado
      final tail = (e.x + e.nx * 1.6, e.z + e.nz * 1.6);
      final neck = (e.x + e.nx * 1.1, e.z + e.nz * 1.1);
      final tip = (e.x + e.nx * 0.8, e.z + e.nz * 0.8);
      final h = [tail, neck, tip].map((p) => y(p.$1, p.$2)).reduce(math.max);
      Vector3 at((double, double) p, double side) =>
          Vector3(p.$1 + sx * side, h, p.$2 + sz * side);
      quad(at(tail, -0.06), at(neck, -0.06), at(neck, 0.06), at(tail, 0.06));
      tri(at(neck, -0.18), at(tip, 0), at(neck, 0.18));
    }
    final vc = pos.length ~/ 3;
    final nor = Float32List(vc * 3);
    for (var k = 0; k < vc; k++) {
      nor[k * 3 + 1] = 1;
    }
    return MeshArrays(
      Float32List.fromList(pos),
      nor,
      Float32List(vc * 4)..fillRange(0, vc * 4, 1),
      Float32List(vc * 2),
      Uint32List.fromList(ind),
    );
  }

  /// La misma malla con el alfa de cada vértice en 1: el alfa del color
  /// marca la superficie (0,3 corteza, 0,6 piedra) y el material sin luz
  /// lo multiplica, así un fantasma de madera casi no se veía.
  static MeshArrays opaque(MeshArrays m) {
    final col = Float32List.fromList(m.colors);
    for (var i = 3; i < col.length; i += 4) {
      col[i] = 1;
    }
    return MeshArrays(m.positions, m.normals, col, m.uvs, m.indices);
  }

  /// Caja de selección en alambre (12 barras de grosor [bar]) entre [lo] y
  /// [hi], con un alto mínimo [minHeight]: asoma sobre el pasto aunque la
  /// pieza sea un suelo de 4 cm (`construccion.md` §2).
  static MeshArrays selectionBox(Vector3 lo, Vector3 hi,
      {double bar = 0.012, double minHeight = 0.3, double pad = 0.01}) {
    final a = lo - Vector3.all(pad);
    final b = hi + Vector3.all(pad);
    if (b.y - lo.y < minHeight) b.y = lo.y + minHeight;
    final xs = [a.x, b.x], ys = [a.y, b.y], zs = [a.z, b.z];
    final boxes = <(Vector3, Vector3)>[];
    final h = bar / 2;
    for (final y in ys) {
      for (final z in zs) {
        boxes.add((Vector3(a.x - h, y - h, z - h), Vector3(b.x + h, y + h, z + h)));
      }
    }
    for (final x in xs) {
      for (final z in zs) {
        boxes.add((Vector3(x - h, a.y - h, z - h), Vector3(x + h, b.y + h, z + h)));
      }
    }
    for (final x in xs) {
      for (final y in ys) {
        boxes.add((Vector3(x - h, y - h, a.z - h), Vector3(x + h, y + h, b.z + h)));
      }
    }
    final n = boxes.length;
    final pos = Float32List(n * 24 * 3), nor = Float32List(n * 24 * 3);
    final col = Float32List(n * 24 * 4)..fillRange(0, n * 24 * 4, 1);
    final uv = Float32List(n * 24 * 2);
    final ind = Uint32List(n * 36);
    // Cara: normal y sus 4 esquinas (bits x, y, z de la caja).
    const faces = [
      ([1.0, 0.0, 0.0], [1, 3, 7, 5]),
      ([-1.0, 0.0, 0.0], [0, 4, 6, 2]),
      ([0.0, 1.0, 0.0], [2, 6, 7, 3]),
      ([0.0, -1.0, 0.0], [0, 1, 5, 4]),
      ([0.0, 0.0, 1.0], [4, 5, 7, 6]),
      ([0.0, 0.0, -1.0], [0, 2, 3, 1]),
    ];
    var v = 0, k = 0;
    for (final (l, u) in boxes) {
      for (final (nn, q) in faces) {
        final base = v;
        for (final c in q) {
          pos[v * 3] = c & 1 == 0 ? l.x : u.x;
          pos[v * 3 + 1] = c & 2 == 0 ? l.y : u.y;
          pos[v * 3 + 2] = c & 4 == 0 ? l.z : u.z;
          nor.setAll(v * 3, nn);
          v++;
        }
        ind.setAll(k, [base, base + 1, base + 2, base, base + 2, base + 3]);
        k += 6;
      }
    }
    return MeshArrays(pos, nor, col, uv, ind);
  }
}
