import 'dart:math' as math;
import 'dart:typed_data';

import 'package:vector_math/vector_math.dart' show Vector3;

import '../../digging/data/cave_v3_switch.dart';
import '../../digging/data/dig_base.dart';
import '../../digging/domain/cave_field.dart';
import '../../digging/domain/cave_geology.dart';
import '../../digging/domain/voxel_grid.dart';
import '../../weather/domain/puddles.dart';
import '../domain/terrain_lod.dart';
import '../domain/terrain_sampler.dart';

/// Una malla como arreglos planos, sin nada del motor gráfico.
/// Así se puede generar en un isolate y probar con tests normales.
class MeshArrays {
  const MeshArrays({
    required this.positions,
    required this.normals,
    required this.colors,
    required this.indices,
    this.uvs,
    this.sharedIndices = false,
  });

  /// 3 floats por vértice (x, y, z).
  final Float32List positions;

  /// 3 floats por vértice, unitarios.
  final Float32List normals;

  /// 4 floats por vértice (r, g, b, a), color lineal.
  final Float32List colors;

  /// 3 índices por triángulo, en sentido antihorario visto desde afuera.
  final Uint32List indices;

  /// 2 floats por vértice, solo con `canopy`: x cuánto tapan las copas el
  /// suelo, y 10 + qué parte son pinos (el 10 marca que es terreno: las
  /// piezas de los puntos de interés usan el mismo material con su uv).
  final Float32List? uvs;

  /// Si [indices] son los de [terrainPatchIndices] sin hundidos: iguales
  /// para todo parche de esa resolución (se comparten en la GPU).
  final bool sharedIndices;

  int get vertexCount => positions.length ~/ 3;
  int get triangleCount => indices.length ~/ 3;
}

/// Construye la malla de un parche: una rejilla de `res × res` celdas sobre
/// su trozo de cara, inflada a esfera y levantada con el relieve.
///
/// - Las normales salen de los vecinos, incluido un anillo extra de
///   muestras fuera del borde: así dos parches vecinos calculan la misma
///   normal en su borde y la luz no marca costuras.
/// - Alrededor del borde cuelga una "falda" (una pared corta hacia
///   adentro). Cuando un parche fino toca uno tosco, sus bordes no
///   coinciden exactamente y quedaría una rendija; la falda la tapa.
///
/// [sinkChunks]: trozos de voxels (`picar.md` §5): los vértices con todo
/// su alrededor dentro de esos trozos se hunden [VoxelGrid.sink] para que
/// el terreno de alturas quede bajo los cubitos (y no tape los hoyos).
///
/// [mouths]: pinta oscuras las bocas de las entradas de las cuevas de
/// ruido ([CaveField], `cuevas_v2.md` §13.7.1). Solo en los parches del
/// planeta: los trozos de picado traen la boca de verdad a menos de 90 u.
///
/// [geology]: para la foto de la etapa 1 de `cuevas_v3.md` (§8): pinta
/// los estratos y las fracturas de [CaveGeology] en el suelo, como cortes
/// de color en una ladera. Solo detrás de `ALAS_GEOLOGIA=1`.
///
/// [canopy]: la alfombra de copas (`scenery_v2.md` §19) en cada vértice,
/// de la escenografía (este feature no la conoce: se la pasan).
MeshArrays buildTerrainPatch(TerrainSampler sampler, PatchKey key, int res,
    {Set<int>? sinkChunks,
    bool mouths = false,
    bool geology = false,
    ({double cover, double pine}) Function(
            Vector3 p, TerrainSample s, double height)?
        canopy}) {
  final radius = sampler.config.radius;
  final maxElevation = sampler.config.maxElevation;
  final step = key.size / res;

  // Rejilla con borde: índices -1..res+1 → 0..res+2.
  final side = res + 3;
  final grid = Float64List(side * side * 3);
  // Vértices hundidos bajo los trozos re-mallados: [grid] guarda el suelo
  // natural (para normales y charcos: si no, los vecinos de lo hundido
  // salen con la normal torcida y se ven oscuros) y solo la posición baja.
  final sunk = Uint8List(side * side);
  final vertexCount = (res + 1) * (res + 1);
  final colors = Float32List((vertexCount + 4 * res) * 4);
  final uvs = canopy == null ? null : Float32List((vertexCount + 4 * res) * 2);

  final d = Vector3.zero(), at = Vector3.zero();
  for (var j = -1; j <= res + 1; j++) {
    for (var i = -1; i <= res + 1; i++) {
      key.directionInto(key.u0 + i * step, key.v0 + j * step, d);
      final inside = i >= 0 && j >= 0 && i <= res && j <= res;
      final double e;
      if (inside) {
        final s = sampler.sample(d.x, d.y, d.z);
        e = s.elevation;
        final c = (j * (res + 1) + i) * 4;
        // La boca de una entrada de ruido (`cuevas_v2.md` §13.7.1): oscura
        // desde lejos, antes de que lleguen los trozos de picado.
        final hole = mouths
            ? _mouthAt(sampler, radius, d.x, d.y, d.z,
                radius + s.elevation * maxElevation)
            : 0.0;
        var cr = s.color.r, cg = s.color.g, cb = s.color.b;
        if (geology) {
          final h = radius + s.elevation * maxElevation;
          (cr, cg, cb) = _geologyColor(
              sampler.config.seed, radius, d.x * h, d.y * h, d.z * h);
        }
        colors
          ..[c] = cr + (mouthColor.$1 - cr) * hole
          ..[c + 1] = cg + (mouthColor.$2 - cg) * hole
          ..[c + 2] = cb + (mouthColor.$3 - cb) * hole
          ..[c + 3] = 1;
        if (uvs != null) {
          final h = radius + e * maxElevation;
          final cv = canopy!(
              at..setValues(d.x * h, d.y * h, d.z * h), s, e * maxElevation);
          final t = (j * (res + 1) + i) * 2;
          uvs
            ..[t] = cv.cover
            ..[t + 1] = 10 + cv.pine;
        }
      } else {
        e = sampler.elevation(d.x, d.y, d.z);
      }
      final r = radius + e * maxElevation;
      if (sinkChunks != null &&
          sinkChunks.isNotEmpty &&
          _sunk(sinkChunks, key.face, key.u0 + i * step, key.v0 + j * step,
              step)) {
        sunk[(j + 1) * side + i + 1] = 1;
      }
      final g = ((j + 1) * side + i + 1) * 3;
      grid
        ..[g] = d.x * r
        ..[g + 1] = d.y * r
        ..[g + 2] = d.z * r;
    }
  }

  final skirtVertices = 4 * res;
  final positions = Float32List((vertexCount + skirtVertices) * 3);
  final normals = Float32List((vertexCount + skirtVertices) * 3);

  int g(int i, int j) => ((j + 1) * side + i + 1) * 3;

  for (var j = 0; j <= res; j++) {
    for (var i = 0; i <= res; i++) {
      final v = (j * (res + 1) + i) * 3;
      final p = g(i, j);
      final k = sunk[(j + 1) * side + i + 1] == 1
          ? 1 -
              VoxelGrid.sink /
                  math.sqrt(grid[p] * grid[p] +
                      grid[p + 1] * grid[p + 1] +
                      grid[p + 2] * grid[p + 2])
          : 1.0;
      positions
        ..[v] = grid[p] * k
        ..[v + 1] = grid[p + 1] * k
        ..[v + 2] = grid[p + 2] * k;
      // Diferencias centrales: (derecha − izquierda) × (arriba − abajo).
      final r = g(i + 1, j), l = g(i - 1, j);
      final u = g(i, j + 1), dn = g(i, j - 1);
      final ax = grid[r] - grid[l],
          ay = grid[r + 1] - grid[l + 1],
          az = grid[r + 2] - grid[l + 2];
      final bx = grid[u] - grid[dn],
          by = grid[u + 1] - grid[dn + 1],
          bz = grid[u + 2] - grid[dn + 2];
      var nx = ay * bz - az * by;
      var ny = az * bx - ax * bz;
      var nz = ax * by - ay * bx;
      final len = math.sqrt(nx * nx + ny * ny + nz * nz);
      if (len > 0) {
        nx /= len;
        ny /= len;
        nz /= len;
      }
      normals
        ..[v] = nx
        ..[v + 1] = ny
        ..[v + 2] = nz;
      // Charcos (`clima.md` §10.6): lo plano y hundido, en el alfa.
      double hAt(int q) =>
          math.sqrt(grid[q] * grid[q] +
              grid[q + 1] * grid[q + 1] +
              grid[q + 2] * grid[q + 2]) -
          radius;
      final h = hAt(p);
      final dip = (hAt(r) + hAt(l) + hAt(u) + hAt(dn)) * 0.25 - h;
      final px = grid[p], py = grid[p + 1], pz = grid[p + 2];
      final pl = h + radius;
      colors[(j * (res + 1) + i) * 4 + 3] = Puddles.encode(Puddles.mask(
        dip: dip,
        cell: step * radius,
        flatness: (nx * px + ny * py + nz * pz) / pl,
        height: h,
        x: px,
        y: py,
        z: pz,
        seed: sampler.config.seed,
      ));
      // Hundido bajo un trozo picado: alfa 0, el shader no lo dibuja
      // (`cuevas_v2.md` §5).
      if (sunk[(j + 1) * side + i + 1] == 1) {
        colors[(j * (res + 1) + i) * 4 + 3] = 0;
      }
    }
  }

  // Sin los triángulos que tocan un vértice hundido: caen dentro de los
  // trozos de voxels (todo el alrededor del hundido lo está), que dibujan
  // su suelo. Con el alfa a medias asomaban como láminas verdes dentro de
  // las bocas grandes de las laderas (el suelo de arriba, hundido 12 u,
  // quedaba en el aire del arco; `cuevas_v2.md` §4).
  var anySunk = false;
  for (var k = 0; k < sunk.length && !anySunk; k++) {
    anySunk = sunk[k] == 1;
  }
  final indices = terrainPatchIndices(res,
      sunk: anySunk ? (i, j) => sunk[(j + 1) * side + i + 1] == 1 : null);

  // Falda: el contorno del parche, recorrido en orden, con una copia de
  // cada vértice hundida hacia el centro del planeta.
  final ring = _ring(res);
  final depth = math.max(0.6, step * radius * 2.5);
  for (var k = 0; k < ring.length; k++) {
    final src = ring[k];
    final dst = vertexCount + k;
    final x = positions[src * 3],
        y = positions[src * 3 + 1],
        z = positions[src * 3 + 2];
    final scale = 1 - depth / math.sqrt(x * x + y * y + z * z);
    for (var c = 0; c < 3; c++) {
      positions[dst * 3 + c] = positions[src * 3 + c] * scale;
      normals[dst * 3 + c] = normals[src * 3 + c];
    }
    for (var c = 0; c < 4; c++) {
      colors[dst * 4 + c] = colors[src * 4 + c];
    }
    if (uvs != null) {
      uvs[dst * 2] = uvs[src * 2];
      uvs[dst * 2 + 1] = uvs[src * 2 + 1];
    }
  }

  if (anySunk) {
    final rim = sinkRim(res, (i, j) => sunk[(j + 1) * side + i + 1] == 1);
    if (rim.isNotEmpty) {
      return _withRim(positions, normals, colors, uvs, indices, rim,
          sinkRimDepth(step * radius));
    }
  }

  return MeshArrays(
    positions: positions,
    normals: normals,
    colors: colors,
    indices: indices,
    uvs: uvs,
    sharedIndices: !anySunk,
  );
}

/// Cuánto baja la falda del borde de lo hundido con celdas de [cell] u: lo
/// que puede separarse el suelo de esa resolución del de los trozos de
/// voxels (`cuevas_v2.md` §13.12).
double sinkRimDepth(double cell) => math.min(3.0, 0.1 + 0.25 * cell);

/// Las aristas (de a pares de vértices) donde termina lo dibujado junto a
/// los triángulos que se sacan por tocar un vértice hundido, en el orden
/// del triángulo que sí se dibuja.
List<int> sinkRim(int res, bool Function(int i, int j) sunk) {
  final out = <int>[];
  int v(int i, int j) => j * (res + 1) + i;
  bool low(int i, int j) =>
      i >= 0 && j >= 0 && i < res && j < res &&
      (sunk(i, j) || sunk(i + 1, j) || sunk(i, j + 1));
  bool high(int i, int j) =>
      i >= 0 && j >= 0 && i < res && j < res &&
      (sunk(i + 1, j) || sunk(i + 1, j + 1) || sunk(i, j + 1));
  for (var j = 0; j < res; j++) {
    for (var i = 0; i < res; i++) {
      final a = low(i, j), b = high(i, j);
      if (!a) {
        if (high(i, j - 1)) out.addAll([v(i, j), v(i + 1, j)]);
        if (b) out.addAll([v(i + 1, j), v(i, j + 1)]);
        if (high(i - 1, j)) out.addAll([v(i, j + 1), v(i, j)]);
      }
      if (!b) {
        if (low(i + 1, j)) out.addAll([v(i + 1, j), v(i + 1, j + 1)]);
        if (low(i, j + 1)) out.addAll([v(i + 1, j + 1), v(i, j + 1)]);
        if (a) out.addAll([v(i, j + 1), v(i + 1, j)]);
      }
    }
  }
  return out;
}

/// La malla con una falda de [depth] u colgando de las aristas [rim]: sin
/// ella, mirando de costado se veía por debajo del suelo.
MeshArrays _withRim(Float32List positions, Float32List normals,
    Float32List colors, Float32List? uvs, Uint32List indices, List<int> rim,
    double depth) {
  final first = positions.length ~/ 3;
  final low = <int, int>{};
  for (final v in rim) {
    low[v] ??= first + low.length;
  }
  Float32List grow(Float32List a, int n) {
    final b = Float32List(a.length + low.length * n)..setAll(0, a);
    for (final e in low.entries) {
      for (var c = 0; c < n; c++) {
        b[e.value * n + c] = a[e.key * n + c];
      }
    }
    return b;
  }

  final pos = grow(positions, 3);
  for (final e in low.values) {
    final x = pos[e * 3], y = pos[e * 3 + 1], z = pos[e * 3 + 2];
    final k = 1 - depth / math.sqrt(x * x + y * y + z * z);
    pos
      ..[e * 3] = x * k
      ..[e * 3 + 1] = y * k
      ..[e * 3 + 2] = z * k;
  }
  final idx = Uint32List(indices.length + rim.length * 3)..setAll(0, indices);
  var n = indices.length;
  for (var k = 0; k < rim.length; k += 2) {
    final a = rim[k], b = rim[k + 1], la = low[a]!, lb = low[b]!;
    // De cara a lo hundido.
    for (final v in [a, la, b, b, la, lb]) {
      idx[n++] = v;
    }
  }
  return MeshArrays(
    positions: pos,
    normals: grow(normals, 3),
    colors: grow(colors, 4),
    indices: idx,
    uvs: uvs == null ? null : grow(uvs, 2),
    sharedIndices: false,
  );
}

/// El contorno de un parche de [res] celdas por lado, en orden.
List<int> _ring(int res) => [
      for (var i = 0; i < res; i++) i, // abajo
      for (var j = 0; j < res; j++) j * (res + 1) + res, // derecha
      for (var i = res; i > 0; i--) res * (res + 1) + i, // arriba
      for (var j = res; j > 0; j--) j * (res + 1), // izquierda
    ];

/// Los índices de un parche de [res] celdas por lado: dos triángulos por
/// celda y la falda (sus vértices van después de los `(res + 1)²` de la
/// rejilla). Con [sunk], sin los triángulos que tocan un vértice hundido:
/// caen dentro de los trozos de voxels (todo el alrededor del hundido lo
/// está), que dibujan su suelo. Con el alfa a medias asomaban como
/// láminas verdes dentro de las bocas grandes de las laderas (el suelo de
/// arriba, hundido 12 u, quedaba en el aire del arco; `cuevas_v2.md` §4).
///
/// Sin [sunk] son iguales para todos los parches de esa resolución: el
/// terreno comparte un solo buffer (`rendimiento.md` §7.4).
Uint32List terrainPatchIndices(int res, {bool Function(int i, int j)? sunk}) {
  if (sunk == null) return _wholeIndices[res] ??= _patchIndices(res, null);
  return _patchIndices(res, sunk);
}

/// Los de los parches enteros, uno por resolución: se leen, no se tocan.
final Map<int, Uint32List> _wholeIndices = {};

Uint32List _patchIndices(int res, bool Function(int i, int j)? sunk) {
  bool s(int i, int j) => sunk != null && sunk(i, j);
  final indices = Uint32List(res * res * 6 + res * 4 * 12);
  var n = 0;
  void tri(int a, int b, int c) {
    indices[n++] = a;
    indices[n++] = b;
    indices[n++] = c;
  }

  for (var j = 0; j < res; j++) {
    for (var i = 0; i < res; i++) {
      final v00 = j * (res + 1) + i;
      final v10 = v00 + 1;
      final v01 = v00 + res + 1;
      final v11 = v01 + 1;
      if (!s(i, j) && !s(i + 1, j) && !s(i, j + 1)) tri(v00, v10, v01);
      if (!s(i + 1, j) && !s(i + 1, j + 1) && !s(i, j + 1)) {
        tri(v10, v11, v01);
      }
    }
  }
  final ring = _ring(res);
  final vertexCount = (res + 1) * (res + 1);
  for (var k = 0; k < ring.length; k++) {
    final a = ring[k], b = ring[(k + 1) % ring.length];
    final sa = vertexCount + k, sb = vertexCount + (k + 1) % ring.length;
    // Las dos caras de la pared, para que se vea desde cualquier lado.
    tri(a, b, sa);
    tri(b, sb, sa);
    tri(a, sa, b);
    tri(b, sa, sb);
  }
  return n == indices.length ? indices : indices.sublist(0, n);
}

/// Si el vértice (u, v) y sus 8 vecinos a [step] caen en [chunks]: así
/// ningún triángulo hundido asoma fuera de los trozos de voxels.
bool _sunk(Set<int> chunks, int face, double u, double v, double step) {
  for (var dj = -1; dj <= 1; dj++) {
    for (var di = -1; di <= 1; di++) {
      if (!chunks.contains(
          VoxelGrid.chunkAtUv(face, u + di * step, v + dj * step))) {
        return false;
      }
    }
  }
  return true;
}

/// Color (lineal) de una boca vista de lejos: la roca en sombra del pozo
/// (`cuevas_v2.md` §13.7.1).
const mouthColor = (0.045, 0.038, 0.032);

/// Un campo de cuevas por semilla (uno por isolate).
final Map<int, CaveField> _fields = {};

/// Cuánto de boca hay en el vértice de dirección (x, y, z) con el suelo
/// a [ground]: 1 donde el ruido abre el suelo, 0 lejos de toda entrada.
double _mouthAt(TerrainSampler sampler, double sea, double x, double y,
    double z, double ground) {
  // Con `ALAS_CUEVAS_V3=1`, las bocas de la red (`cuevas_v3.md` §5.2).
  final field = _fields[sampler.config.seed] ??=
      caveFieldOf(sampler.config, DigBase(sampler));
  if (ground < sea + CaveField.entranceGround) return 0;
  if (field
      .entrancesNear(x * ground, y * ground, z * ground)
      .isEmpty) {
    return 0;
  }
  // Un poco bajo el suelo (como el corte del pasto): aire es hueco.
  final r = ground - 0.6;
  final a = field.air(x * r, y * r, z * r, ground);
  final t = ((a + mouthSoft) / (2 * mouthSoft)).clamp(0.0, 1.0);
  return t * t * (3 - 2 * t);
}

/// Media franja (en unidades de aire de [CaveField.air]) del borde suave.
const mouthSoft = 0.3;

final Map<int, CaveGeology> _geologies = {};

/// El color de la foto de geología (`cuevas_v3.md` §8, etapa 1): estrato
/// duro claro (caliza), blando ocre, el borde entre estratos oscuro y las
/// fracturas casi negras. Lineal.
(double, double, double) _geologyColor(
    int seed, double sea, double x, double y, double z) {
  final g = _geologies[seed] ??= CaveGeology(seed, sea);
  final st = g.stratumAt(x, y, z);
  var (r, gr, b) = st.hard ? (0.62, 0.57, 0.47) : (0.33, 0.22, 0.12);
  // Un poco de variación por estrato para que se lean los vecinos iguales.
  final v = 0.9 + 0.2 * (((st.layer * 37) % 11) / 10);
  r *= v;
  gr *= v;
  b *= v;
  // El plano entre estratos.
  final edge = math.min(st.along, 1 - st.along) * st.thickness;
  final e = (1 - (edge / 0.35).clamp(0.0, 1.0)) * 0.6;
  // Las fracturas.
  final fd = g.fractureAt(x, y, z).distance;
  final f = 1 - ((fd - 0.3) / 0.6).clamp(0.0, 1.0);
  final k = math.max(e, f * 0.9);
  return (r * (1 - k) + 0.03 * k, gr * (1 - k) + 0.025 * k, b * (1 - k) + 0.02 * k);
}
