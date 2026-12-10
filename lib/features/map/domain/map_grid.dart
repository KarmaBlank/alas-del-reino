import 'dart:convert';
import 'dart:math' as math;
import 'dart:typed_data';

import 'package:vector_math/vector_math.dart';

/// Una celda del mapa: cara del cubo (0–5) y columna/fila (0–511).
typedef MapCell = ({int face, int i, int j});

/// La grilla de la cartografía (`mapa_y_marcas.md` §3.1): el planeta como
/// un cubo inflado de 6 caras × [n]² celdas, en trozos de [chunk]² que se
/// crean al tocarlos. Cada trozo guarda un bit por celda (cartografiada)
/// y, en memoria, su color (0 = sin calcular aún).
class MapGrid {
  MapGrid();

  /// Celdas por lado de cada cara.
  static const n = 512;

  /// Celdas por lado de cada trozo.
  static const chunk = 32;

  /// Trozos por lado de cada cara.
  static const chunksPerSide = n ~/ chunk;

  final Map<int, MapChunk> _chunks = {};

  /// Los trozos tocados (clave: [chunkKey]).
  Map<int, MapChunk> get chunks => _chunks;

  static int chunkKey(int face, int tx, int ty) =>
      (face * chunksPerSide + ty) * chunksPerSide + tx;

  /// La celda de la dirección [d] (no hace falta que sea unitaria).
  static MapCell cellOf(Vector3 d) => cellOfXyz(d.x, d.y, d.z);

  static MapCell cellOfXyz(double x, double y, double z) {
    final f = coordsOfXyz(x, y, z);
    return (
      face: f.face,
      i: f.fi.floor().clamp(0, n - 1),
      j: f.fj.floor().clamp(0, n - 1),
    );
  }

  /// La cara y la posición continua (en celdas, 0–[n]) de una dirección.
  static ({int face, double fi, double fj}) coordsOfXyz(
    double x,
    double y,
    double z,
  ) {
    final ax = x.abs(), ay = y.abs(), az = z.abs();
    int face;
    double u, v;
    if (ax >= ay && ax >= az) {
      face = x > 0 ? 0 : 1;
      u = (x > 0 ? -z : z) / ax;
      v = y / ax;
    } else if (ay >= az) {
      face = y > 0 ? 2 : 3;
      u = x / ay;
      v = (y > 0 ? -z : z) / ay;
    } else {
      face = z > 0 ? 4 : 5;
      u = (z > 0 ? x : -x) / az;
      v = y / az;
    }
    // Inflado: el ángulo, no la tangente, reparte las celdas más parejas.
    final a = math.atan(u) * 4 / math.pi, b = math.atan(v) * 4 / math.pi;
    return (face: face, fi: (a + 1) * 0.5 * n, fj: (b + 1) * 0.5 * n);
  }

  /// La dirección unitaria del punto (fi, fj) de la cara (en celdas; el
  /// centro de la celda (i, j) es (i + 0,5, j + 0,5)).
  static Vector3 directionAt(int face, double fi, double fj) {
    final u = math.tan((fi / n * 2 - 1) * math.pi / 4);
    final v = math.tan((fj / n * 2 - 1) * math.pi / 4);
    final Vector3 d;
    switch (face) {
      case 0:
        d = Vector3(1, v, -u);
      case 1:
        d = Vector3(-1, v, u);
      case 2:
        d = Vector3(u, 1, -v);
      case 3:
        d = Vector3(u, -1, v);
      case 4:
        d = Vector3(u, v, 1);
      default:
        d = Vector3(-u, v, -1);
    }
    return d..normalize();
  }

  static Vector3 centerOf(MapCell c) =>
      directionAt(c.face, c.i + 0.5, c.j + 0.5);

  MapChunk? chunkOf(MapCell c) =>
      _chunks[chunkKey(c.face, c.i ~/ chunk, c.j ~/ chunk)];

  bool explored(MapCell c) =>
      chunkOf(c)?.isSet(c.i % chunk, c.j % chunk) ?? false;

  /// 0xAARRGGBB, o 0 si no hay color aún (o no está cartografiada).
  int colorOf(MapCell c) {
    final k = chunkOf(c);
    if (k == null) return 0;
    final x = c.i % chunk, y = c.j % chunk;
    return k.isSet(x, y) ? k.colors[y * chunk + x] : 0;
  }

  MapChunk _touch(int face, int i, int j) =>
      _chunks.putIfAbsent(chunkKey(face, i ~/ chunk, j ~/ chunk), MapChunk.new);

  /// Marca la celda; true si era nueva.
  bool reveal(MapCell c) {
    final k = _touch(c.face, c.i, c.j);
    return k.set(c.i % chunk, c.j % chunk);
  }

  void setColor(MapCell c, int argb) {
    final k = chunkOf(c);
    if (k == null) return;
    k.colors[(c.j % chunk) * chunk + c.i % chunk] = argb;
  }

  /// Revela el disco de [radius] u alrededor de [center] (dirección) en un
  /// planeta de radio [planetRadius]. Devuelve las celdas nuevas.
  List<MapCell> revealDisc(Vector3 center, double radius, double planetRadius) {
    final out = <MapCell>[];
    final up = center.normalized();
    // Un paso de ~½ celda en la cara (≥ 11 u en las esquinas).
    const cellU = 2 * math.pi / 4 / n; // ángulo por celda, en radianes
    final step = cellU * planetRadius * 0.5;
    final t1 = _tangent(up);
    final t2 = up.cross(t1);
    final steps = (radius / step).ceil();
    final r2 = radius * radius;
    for (var a = -steps; a <= steps; a++) {
      for (var b = -steps; b <= steps; b++) {
        final x = a * step, y = b * step;
        if (x * x + y * y > r2) continue;
        // Del plano tangente a la esfera: el arco es la distancia real.
        final dist = math.sqrt(x * x + y * y);
        final Vector3 p;
        if (dist < 1e-9) {
          p = up;
        } else {
          final ang = dist / planetRadius;
          final dir = (t1 * (x / dist)) + (t2 * (y / dist));
          p = up * math.cos(ang) + dir * math.sin(ang);
        }
        final c = cellOfXyz(p.x, p.y, p.z);
        if (reveal(c)) out.add(c);
      }
    }
    return out;
  }

  /// Una tangente cualquiera de [up] (unitaria).
  static Vector3 _tangent(Vector3 up) {
    final a = up.x.abs() < 0.9 ? Vector3(1, 0, 0) : Vector3(0, 1, 0);
    return (a - up * a.dot(up))..normalize();
  }

  /// Cuántas celdas hay cartografiadas.
  int get exploredCount {
    var s = 0;
    for (final k in _chunks.values) {
      s += k.count;
    }
    return s;
  }

  // ── Guardado (§7) ───────────────────────────────────────────────────

  Map<String, String> toJson() {
    final out = <String, String>{};
    for (final e in _chunks.entries) {
      if (e.value.count == 0) continue;
      final k = e.key;
      final face = k ~/ (chunksPerSide * chunksPerSide);
      final rest = k % (chunksPerSide * chunksPerSide);
      out['$face:${rest % chunksPerSide}:${rest ~/ chunksPerSide}'] =
          base64Encode(e.value.bits);
    }
    return out;
  }

  /// Carga [json] (los trozos del guardado). Devuelve las celdas
  /// cartografiadas, para calcular su color.
  List<MapCell> load(Map<String, Object?>? json) {
    _chunks.clear();
    final cells = <MapCell>[];
    if (json == null) return cells;
    for (final e in json.entries) {
      final parts = e.key.split(':');
      final v = e.value;
      if (parts.length != 3 || v is! String) continue;
      final face = int.tryParse(parts[0]);
      final tx = int.tryParse(parts[1]);
      final ty = int.tryParse(parts[2]);
      if (face == null || tx == null || ty == null) continue;
      if (face < 0 || face > 5) continue;
      if (tx < 0 || ty < 0 || tx >= chunksPerSide || ty >= chunksPerSide) {
        continue;
      }
      Uint8List bytes;
      try {
        bytes = base64Decode(v);
      } catch (_) {
        continue;
      }
      if (bytes.length != MapChunk.bytes) continue;
      final k = MapChunk()..bits.setAll(0, bytes);
      k.recount();
      _chunks[chunkKey(face, tx, ty)] = k;
      for (var y = 0; y < chunk; y++) {
        for (var x = 0; x < chunk; x++) {
          if (k.isSet(x, y)) {
            cells.add((face: face, i: tx * chunk + x, j: ty * chunk + y));
          }
        }
      }
    }
    return cells;
  }
}

/// Un trozo de [MapGrid.chunk]² celdas.
class MapChunk {
  static const bytes = MapGrid.chunk * MapGrid.chunk ~/ 8;

  final Uint8List bits = Uint8List(bytes);
  final Uint32List colors = Uint32List(MapGrid.chunk * MapGrid.chunk);
  int count = 0;

  bool isSet(int x, int y) {
    final b = y * MapGrid.chunk + x;
    return bits[b >> 3] & (1 << (b & 7)) != 0;
  }

  bool set(int x, int y) {
    final b = y * MapGrid.chunk + x;
    final m = 1 << (b & 7);
    if (bits[b >> 3] & m != 0) return false;
    bits[b >> 3] |= m;
    count++;
    return true;
  }

  void recount() {
    var s = 0;
    for (final v in bits) {
      var x = v;
      while (x != 0) {
        s += x & 1;
        x >>= 1;
      }
    }
    count = s;
  }
}

/// Cuánto se revela (`mapa_y_marcas.md` §3.2).
abstract final class Reveal {
  /// A pie, sobre el suelo.
  static const ground = 180.0;

  /// Por cada u de altura sobre el suelo.
  static const perHeight = 1.2;

  /// Tope.
  static const max = 1200.0;

  /// Alrededor del punto del catalejo.
  static const spyglass = 150.0;

  static double radius(double heightAboveGround) =>
      math.min(ground + perHeight * math.max(heightAboveGround, 0), max);
}
