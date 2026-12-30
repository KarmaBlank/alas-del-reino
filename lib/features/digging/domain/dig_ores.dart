import 'dart:math' as math;
import 'dart:typed_data';

import 'dig_materials.dart';

/// Las menas (`picar.md` §14): vetas de color en la capa de piedra, que se
/// ven en las paredes de los hoyos y de las cuevas y dan su material al
/// picarlas. Deterministas por semilla y por punto (cualquier máquina ve
/// la misma veta en el mismo lugar); más ricas a más hondura. Dart puro.
abstract final class DigOres {
  /// Por encima de esta hondura bajo el suelo natural (u) no hay menas:
  /// arriba es tierra o la piedra de la superficie.
  static const minDepth = 0.9;

  /// El hierro, solo desde aquí (u).
  static const ironDepth = 4.0;

  /// El cristal, solo desde aquí (u).
  static const crystalDepth = 2.0;

  /// La mena en (x, y, z) del mundo, a [depth] u bajo el suelo natural,
  /// donde la roca es piedra; null si es piedra lisa. [cave] (0..1) suma
  /// riqueza cerca de una cueva.
  static DigMaterial? at(
    int seed,
    double x,
    double y,
    double z,
    double depth, {
    double cave = 0,
  }) {
    if (depth < minDepth) return null;
    // Las bolsas (§15.2): las que garantizan menas en cada trozo.
    final pocket = pocketAt(seed, x, y, z, depth);
    if (pocket != null) return pocket;
    // 0 arriba, 1 en la roca dura (12 u).
    var t = (depth - minDepth) / 11.1;
    if (t <= 0) {
      t = 0;
    } else if (t > 1) {
      t = 1;
    }
    final rich = t + cave * 0.5;
    // Cristal: racimos (manchas del ruido alto), más arriba que el hierro.
    if (depth >= crystalDepth) {
      final c = _noise(seed + 31, x * 0.55, y * 0.55, z * 0.55);
      if (c > 0.87 - 0.07 * rich) return DigMaterial.crystal;
    }
    // Hierro: vetas finas (cerca del cero de un ruido), solo hondo.
    if (depth >= ironDepth) {
      final gate = _noise(seed + 41, x * 0.05, y * 0.05, z * 0.05);
      if (gate > 0.45) {
        final v = _noise(seed + 43, x * 0.30, y * 0.30, z * 0.30) - 0.5;
        if (v.abs() < 0.018 + 0.030 * rich) return DigMaterial.iron;
      }
    }
    // Cobre: vetas más anchas, en la mitad del mundo (por zonas).
    final gate = _noise(seed + 51, x * 0.04, y * 0.04, z * 0.04);
    if (gate > 0.5) {
      final v = _noise(seed + 53, x * 0.35, y * 0.35, z * 0.35) - 0.5;
      if (v.abs() < 0.022 + 0.035 * rich) return DigMaterial.copper;
    }
    // Carbón (`progresion_y_automatizacion.md` §2): vetas anchas en otras
    // zonas que el cobre; después del cobre para no mover las de antes.
    final coalGate = _noise(seed + 61, x * 0.045, y * 0.045, z * 0.045);
    if (coalGate > 0.55) {
      final v = _noise(seed + 63, x * 0.32, y * 0.32, z * 0.32) - 0.5;
      if (v.abs() < 0.026 + 0.030 * rich) return DigMaterial.coal;
    }
    return null;
  }

  // ── Bolsas de mena (§15.2) ────────────────────────────────────────

  /// Lado de la celda de las bolsas (u, en x, y, z del mundo).
  static const pocketCell = 6.0;

  /// Bolsas por celda.
  static const pocketsPerCell = 3;

  /// Radio de una bolsa (u).
  static const pocketMinRadius = 0.45, pocketMaxRadius = 0.9;

  /// Las bolsas de la celda (i, j, k): centro, radio y su mena según la
  /// hondura del centro, que da [depthOf] (u bajo el suelo natural). Sin
  /// mena (arriba o la tirada vacía) no se devuelve.
  static List<({double x, double y, double z, double r, DigMaterial ore})>
  pocketsOf(
    int seed,
    int i,
    int j,
    int k,
    double Function(double x, double y, double z) depthOf,
  ) {
    final out = <({double x, double y, double z, double r, DigMaterial ore})>[];
    for (var n = 0; n < pocketsPerCell; n++) {
      double h(int salt) => _hash(seed + 7001 + n * 13 + salt, i, j, k);
      final x = (i + h(0)) * pocketCell;
      final y = (j + h(1)) * pocketCell;
      final z = (k + h(2)) * pocketCell;
      final r = pocketMinRadius + (pocketMaxRadius - pocketMinRadius) * h(3);
      final ore = pocketOre(depthOf(x, y, z), h(4));
      if (ore != null) out.add((x: x, y: y, z: z, r: r, ore: ore));
    }
    return out;
  }

  /// La mena de una bolsa con el centro a [depth] u y la tirada [roll]
  /// (0..1), según la tabla de §15.2; null si no hay.
  static DigMaterial? pocketOre(double depth, double roll) {
    if (depth < minDepth) return null;
    if (depth < 2) return roll < 0.7 ? DigMaterial.copper : null;
    final (cu, fe, cr) = depth < 4 ? (0.45, 0.30, 0.15) : (0.35, 0.40, 0.20);
    if (roll < cu) return DigMaterial.copper;
    if (roll < cu + fe) return DigMaterial.iron;
    if (roll < cu + fe + cr) return DigMaterial.crystal;
    return null;
  }

  /// La mena de la bolsa que tiene al punto (x, y, z), a [depth] u bajo
  /// el suelo natural; null si ninguna. La hondura del centro de cada
  /// bolsa se toma de la del punto (la diferencia de radios).
  static DigMaterial? pocketAt(
    int seed,
    double x,
    double y,
    double z,
    double depth,
  ) {
    final len = math.sqrt(x * x + y * y + z * z);
    const reach = pocketMaxRadius;
    final i0 = ((x - reach) / pocketCell).floor(),
        i1 = ((x + reach) / pocketCell).floor();
    final j0 = ((y - reach) / pocketCell).floor(),
        j1 = ((y + reach) / pocketCell).floor();
    final k0 = ((z - reach) / pocketCell).floor(),
        k1 = ((z + reach) / pocketCell).floor();
    for (var i = i0; i <= i1; i++) {
      for (var j = j0; j <= j1; j++) {
        for (var k = k0; k <= k1; k++) {
          // Las de [pocketsOf], sin armar la lista: corre por vértice de
          // cueva (`rendimiento.md` §10.21).
          for (var n = 0; n < pocketsPerCell; n++) {
            final s = seed + 7001 + n * 13;
            final cx = (i + _hash(s, i, j, k)) * pocketCell;
            final cy = (j + _hash(s + 1, i, j, k)) * pocketCell;
            final cz = (k + _hash(s + 2, i, j, k)) * pocketCell;
            final r = pocketMinRadius +
                (pocketMaxRadius - pocketMinRadius) * _hash(s + 3, i, j, k);
            final dx = x - cx, dy = y - cy, dz = z - cz;
            if (dx * dx + dy * dy + dz * dz >= r * r) continue;
            final ore = pocketOre(
                depth + len - math.sqrt(cx * cx + cy * cy + cz * cz),
                _hash(s + 4, i, j, k));
            if (ore != null) return ore;
          }
        }
      }
    }
    return null;
  }

  // ── Ruido de valores 3D (0..1), suave y determinista ──────────────

  static double _noise(int seed, double x, double y, double z) {
    final xi = x.floor(), yi = y.floor(), zi = z.floor();
    final fx = _fade(x - xi), fy = _fade(y - yi), fz = _fade(z - zi);
    final x00 = _lerp(
        _hash(seed, xi, yi, zi), _hash(seed, xi + 1, yi, zi), fx);
    final x10 = _lerp(
        _hash(seed, xi, yi + 1, zi), _hash(seed, xi + 1, yi + 1, zi), fx);
    final x01 = _lerp(
        _hash(seed, xi, yi, zi + 1), _hash(seed, xi + 1, yi, zi + 1), fx);
    final x11 = _lerp(_hash(seed, xi, yi + 1, zi + 1),
        _hash(seed, xi + 1, yi + 1, zi + 1), fx);
    return _lerp(_lerp(x00, x10, fy), _lerp(x01, x11, fy), fz);
  }

  static double _lerp(double a, double b, double t) => a + (b - a) * t;

  static double _fade(double t) => t * t * (3 - 2 * t);

  /// En [0, 1), igual en todas las máquinas (enteros de 32 bits).
  static double _hash(int seed, int x, int y, int z) {
    var h =
        (seed * 374761393 + x * 668265263 + y * 2147483647 + z * 1274126177) &
        0xFFFFFFFF;
    h = ((h ^ (h >> 13)) * 1274126177) & 0xFFFFFFFF;
    h = (h ^ (h >> 16)) & 0xFFFFFFFF;
    return h / 4294967296.0;
  }

  /// Lo que hay de verdad en (x, y, z) a [depth] u bajo el suelo natural
  /// si el perfil dice [m]: la piedra natural (no la sumada, [added]) puede
  /// ser mena; lo demás queda igual.
  static DigMaterial refine(
    int seed,
    DigMaterial m,
    bool added,
    double x,
    double y,
    double z,
    double depth, {
    double cave = 0,
  }) {
    if (m != DigMaterial.stone || added) return m;
    return at(seed, x, y, z, depth, cave: cave) ?? m;
  }

  /// En la pared de una cueva (`picar.md` §15.3) la mena asoma en
  /// **puntos aislados y escasos**: uno posible por celda de
  /// [wallSpeckCell] u (en [wallSpeckOdds] de ellas), en un lugar al azar
  /// del medio de la celda; se pinta la mena a menos de [wallSpeckRadius]
  /// de ese lugar (3–9 vértices) y el resto es piedra lisa. Dos puntos
  /// quedan a 0,7 u o más (entre sus bordes, más de una diagonal de la
  /// malla: nunca se juntan). Antes una bolsa cortada por la pared era un
  /// parche de hasta 1,8 u, y después franjas de vértices sueltos a lo
  /// largo de la veta; con radio 0,14 se perdían de lejos (`cuevas_v2.md`
  /// §9). Lo que da al picarla no cambia.
  static const wallSpeckCell = 1.0, wallSpeckRadius = 0.24, wallSpeckOdds = 0.7;

  /// La piedra de la pared de una cueva varía de tono por celda de 0,3 u
  /// (× 0,75–1,25, un poco más tibia o más fría): se lee como roca
  /// tallada y no como un gris liso (`picar.md` §15.3).
  static (double, double, double) wallShade(double x, double y, double z) {
    wallShadeInto(x, y, z, _shade);
    return (_shade[0], _shade[1], _shade[2]);
  }

  static final Float64List _shade = Float64List(3);

  static int _mix(int h, int v, int shift) {
    h = (h ^ v) * 0x9E3779B1 & 0x3FFFFFFF;
    return h ^ (h >> shift);
  }

  /// [wallShade] en [out], sin crear nada.
  static void wallShadeInto(double x, double y, double z, Float64List out) {
    var h = _mix(0x1B873593, (x / 0.3).floor(), 15);
    h = _mix(h, (y / 0.3).floor(), 15);
    h = _mix(h, (z / 0.3).floor(), 15);
    final k = 0.75 + 0.5 * ((h & 0xFFFF) / 0x10000);
    final warm = ((h >> 16) & 0xFF) / 255 - 0.5;
    out[0] = k * (1 + 0.08 * warm);
    out[1] = k;
    out[2] = k * (1 - 0.08 * warm);
  }

  /// Si el punto (x, y, z) de la pared de una cueva muestra la mena
  /// (igual en todas las PCs).
  static bool wallSpeck(double x, double y, double z) {
    const cell = wallSpeckCell;
    final i = (x / cell).floor(),
        j = (y / cell).floor(),
        k = (z / cell).floor();
    var h = _mix(_mix(_mix(0x2545F491, i, 13), j, 13), k, 13);
    if ((h & 0xFF) / 256 >= wallSpeckOdds) return false;
    // El lugar del punto: en el medio de la celda (0,35–0,65 de cada
    // lado), así dos puntos nunca quedan a menos de 0,7 u.
    final dx = x - _speckAt(i, h >> 8), dy = y - _speckAt(j, h >> 18);
    h = h * 0x85EBCA6B & 0x3FFFFFFF;
    final dz = z - _speckAt(k, h >> 7);
    return dx * dx + dy * dy + dz * dz < wallSpeckRadius * wallSpeckRadius;
  }

  static double _speckAt(int c, int bits) =>
      (c + 0.35 + 0.3 * (bits & 0x3FF) / 1023) * wallSpeckCell;

  /// Cuánto de la piedra es mena en una muestra (para pruebas y ajustes).
  static double share(
    int seed,
    DigMaterial m,
    double depth, {
    int samples = 4000,
  }) {
    var n = 0;
    final r = math.Random(seed);
    for (var k = 0; k < samples; k++) {
      final x = r.nextDouble() * 400,
          y = 12500 + r.nextDouble() * 40,
          z = r.nextDouble() * 400;
      if (at(seed, x, y, z, depth) == m) n++;
    }
    return n / samples;
  }
}
