import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import 'cave_bricks.dart';
import 'cave_geology.dart';
import 'cave_network.dart';
import 'voxel_grid.dart';

/// Las cuevas v3 de un planeta (`cuevas_v3.md` §6.1, paso 3): la red de
/// cada región y el campo muestreado por trozos de 32 u, armados a pedido
/// y guardados mientras se usan. Lo leen el mallador (en su isolate) y la
/// física (en el del juego): cada uno arma lo suyo, igual en los dos
/// porque todo sale de la semilla.
///
/// Las piezas de una red no salen de su región (medido en 30 regiones), así
/// que un trozo pide solo las redes de las regiones que pisa.
class CaveWorldV3 {
  CaveWorldV3(this.geology, this.ground);

  final CaveGeology geology;

  /// El radio del suelo natural en una dirección unitaria (el agua cuenta
  /// como el mar: ninguna galería pasa bajo un lago).
  final double Function(double x, double y, double z) ground;

  /// Lo más cerca del suelo que llega una cueva v3 (u): el techo queda a
  /// ≥ [CaveNetwork.minCover] y un hueco de faceta sube hasta
  /// [FacetRock.maxRecessDrop] más. Sobre esto no se pregunta.
  static const top = 9.0;

  /// Lo más hondo (u bajo el suelo): [CaveNetwork.maxDepth] más la altura
  /// de una sala.
  static const bottom = 100.0;

  /// Hasta dónde abre el suelo una boca (u, en la esfera del mar): el
  /// tramo de la bajada que pasa [top] mide hasta
  /// 2 × [CaveNetwork.mouthSpan] y el pasillo se aparta
  /// [CaveRamp.radius] de su eje.
  static const mouthRadius = 18.0;

  /// Trozos guardados a la vez (~120 KB el peor): al pasarse se sueltan
  /// todos (el mallado y la física piden siempre los de alrededor).
  static const maxChunks = 96;

  final _networks = <int, CaveNetwork>{};
  final _chunks = <int, CaveChunkField>{};
  CaveChunkField? _last;
  int _lastKey = -1;

  /// Cuántos trozos y redes hay armados (para medir).
  int get chunkCount => _chunks.length;
  int get networkCount => _networks.length;

  /// En el hilo del juego: nunca arma una red (20–60 ms, rompe los 60
  /// FPS). Las redes llegan armadas de un isolate ([adopt]); hasta
  /// entonces el campo de esa región es «roca lejos» (siempre con dato) y
  /// no tiene bocas.
  bool waitForNetworks = false;

  static int _netKey(int face, int ra, int rb) =>
      (face * CaveNetwork.regions + ra) * CaveNetwork.regions + rb;

  /// La red de la región (face, ra, rb); la arma si falta.
  CaveNetwork network(int face, int ra, int rb) => _networks.putIfAbsent(
      _netKey(face, ra, rb),
      () => CaveNetwork(geology, (face, ra, rb), ground));

  /// La red de la región si se puede tener sin esperar: ya armada, o
  /// armada aquí si no hay que esperar.
  CaveNetwork? _netOrNull(int face, int ra, int rb) =>
      waitForNetworks ? _networks[_netKey(face, ra, rb)] : network(face, ra, rb);

  /// Si la red de la región ya está.
  bool hasNetwork((int, int, int) r) =>
      _networks.containsKey(_netKey(r.$1, r.$2, r.$3));

  /// Una red armada en otro isolate. Los trozos ya guardados no la
  /// miraban: se sueltan.
  void adopt((int, int, int) r, CaveNetwork net) {
    _networks[_netKey(r.$1, r.$2, r.$3)] = net;
    _chunks.clear();
    _last = null;
    _lastKey = -1;
  }

  /// La región (cara y celda de [CaveNetwork.regions] por lado) del punto.
  static (int, int, int) regionOf(double x, double y, double z) {
    final f = VoxelGrid.faceUv(Vector3(x, y, z).normalized());
    int cell(double u) => ((u + 1) / 2 * CaveNetwork.regions)
        .floor()
        .clamp(0, CaveNetwork.regions - 1);
    return (f.face, cell(f.u), cell(f.v));
  }

  /// El trozo (cx, cy, cz), sin armar sus ladrillos hasta que se pidan;
  /// null si falta la red de alguna región que pisa ([waitForNetworks]).
  CaveChunkField? chunk(int cx, int cy, int cz) {
    final key = _key(cx, cy, cz);
    if (key == _lastKey) return _last!;
    var c = _chunks[key];
    if (c == null) {
      // Las regiones que pisa el trozo (sus 8 esquinas).
      const s = CaveChunkField.chunkSize;
      final regions = <(int, int, int)>{};
      for (var k = 0; k < 8; k++) {
        regions.add(regionOf((cx + (k & 1)) * s, (cy + ((k >> 1) & 1)) * s,
            (cz + (k >> 2)) * s));
      }
      final nets = <CaveNetwork>[];
      for (final r in regions) {
        final n = _netOrNull(r.$1, r.$2, r.$3);
        if (n == null) return null;
        nets.add(n);
      }
      if (_chunks.length >= maxChunks) _chunks.clear();
      c = _chunks[key] = CaveChunkField.lazy(cx, cy, cz, nets);
    }
    _last = c;
    _lastKey = key;
    return c;
  }

  /// Si puede haber cueva a menos de [radius] de (x, y, z), por las cotas
  /// de las piezas (sin armar ladrillos): la ocupación de las secciones.
  /// [radius] debe quedar dentro del trozo del punto más un trozo.
  bool reaches(double x, double y, double z, double radius) {
    const s = CaveChunkField.chunkSize;
    final cx = (x / s).floor(), cy = (y / s).floor(), cz = (z / s).floor();
    // El trozo del punto y, si la esfera se sale, los vecinos que toca.
    final fx = x / s - cx, fy = y / s - cy, fz = z / s - cz;
    final m = radius / s;
    for (var a = fx < m ? -1 : 0; a <= (fx > 1 - m ? 1 : 0); a++) {
      for (var b = fy < m ? -1 : 0; b <= (fy > 1 - m ? 1 : 0); b++) {
        for (var c = fz < m ? -1 : 0; c <= (fz > 1 - m ? 1 : 0); c++) {
          if (chunk(cx + a, cy + b, cz + c)?.reaches(x, y, z, radius) ?? true) {
            return true;
          }
        }
      }
    }
    return false;
  }

  /// Las bocas (en la esfera del mar) a menos de [range] u de la
  /// dirección de (x, y, z). Cada boca queda a ≥ [CaveNetwork.mouthInset]
  /// u del borde de su región: con [range] hasta eso basta mirar la región
  /// del punto.
  List<Vector3> mouthsNear(double x, double y, double z, double range) {
    final r = regionOf(x, y, z);
    final net = _netOrNull(r.$1, r.$2, r.$3);
    if (net == null || net.mouths.isEmpty) return const [];
    final len = math.sqrt(x * x + y * y + z * z);
    final k = geology.sea / len;
    final px = x * k, py = y * k, pz = z * k;
    final out = <Vector3>[];
    for (final m in net.mouths) {
      final dx = m.$1 - px, dy = m.$2 - py, dz = m.$3 - pz;
      if (dx * dx + dy * dy + dz * dz < range * range) {
        out.add(Vector3(m.$1, m.$2, m.$3));
      }
    }
    return out;
  }

  /// La boca más cercana a (x, y, z) en su región y las 8 de alrededor
  /// (para las herramientas y la foto), o null.
  Vector3? nearestMouth(double x, double y, double z) {
    final r = regionOf(x, y, z);
    final len = math.sqrt(x * x + y * y + z * z);
    final k = geology.sea / len;
    final p = Vector3(x * k, y * k, z * k);
    Vector3? best;
    var bd = double.infinity;
    for (var i = -1; i <= 1; i++) {
      for (var j = -1; j <= 1; j++) {
        final a = r.$2 + i, b = r.$3 + j;
        if (a < 0 || b < 0 || a >= CaveNetwork.regions || b >= CaveNetwork.regions) {
          continue;
        }
        for (final m in _netOrNull(r.$1, a, b)?.mouths ??
            const <(double, double, double)>[]) {
          final v = Vector3(m.$1, m.$2, m.$3);
          final d = v.distanceToSquared(p);
          if (d < bd) {
            bd = d;
            best = v;
          }
        }
      }
    }
    return best;
  }

  static int _key(int cx, int cy, int cz) =>
      ((cx + 1024) << 22) | ((cy + 1024) << 11) | (cz + 1024);

  /// La distancia con signo a la pared en (x, y, z) (negativa en el aire),
  /// interpolada de la rejilla de 0,5 u (lo mismo que ven la malla y la
  /// física, §7). Siempre con dato: arma lo que falte. Lejos de toda
  /// pared da ±[CaveChunkField.clampDistance].
  double distance(double x, double y, double z) {
    const cell = CaveChunkField.cell, per = 64; // nodos por trozo y lado
    final fx = x / cell, fy = y / cell, fz = z / cell;
    final i = fx.floor(), j = fy.floor(), l = fz.floor();
    // Lo común: los 8 nodos en el mismo trozo.
    // Sin la red todavía (en el hilo del juego): «roca lejos».
    if ((i & 63) != 63 && (j & 63) != 63 && (l & 63) != 63) {
      return chunk(i >> 6, j >> 6, l >> 6)?.sample(x, y, z) ??
          CaveChunkField.clampDistance;
    }
    final tx = fx - i, ty = fy - j, tz = fz - l;
    double at(int a, int b, int c) {
      final gi = i + a, gj = j + b, gl = l + c;
      return chunk(gi >> 6, gj >> 6, gl >> 6)
              ?.node(gi & (per - 1), gj & (per - 1), gl & (per - 1)) ??
          CaveChunkField.clampDistance;
    }

    final c00 = at(0, 0, 0) * (1 - tx) + at(1, 0, 0) * tx;
    final c10 = at(0, 1, 0) * (1 - tx) + at(1, 1, 0) * tx;
    final c01 = at(0, 0, 1) * (1 - tx) + at(1, 0, 1) * tx;
    final c11 = at(0, 1, 1) * (1 - tx) + at(1, 1, 1) * tx;
    return (c00 * (1 - ty) + c10 * ty) * (1 - tz) +
        (c01 * (1 - ty) + c11 * ty) * tz;
  }
}
