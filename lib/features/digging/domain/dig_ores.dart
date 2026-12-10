import 'dart:math' as math;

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
  static DigMaterial? at(int seed, double x, double y, double z,
      double depth, {double cave = 0}) {
    if (depth < minDepth) return null;
    // 0 arriba, 1 en la roca dura (12 u).
    final t = ((depth - minDepth) / 11.1).clamp(0.0, 1.0);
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
    return null;
  }

  // ── Ruido de valores 3D (0..1), suave y determinista ──────────────

  static double _noise(int seed, double x, double y, double z) {
    final xi = x.floor(), yi = y.floor(), zi = z.floor();
    final fx = _fade(x - xi), fy = _fade(y - yi), fz = _fade(z - zi);
    double c(int a, int b, int d) => _hash(seed, xi + a, yi + b, zi + d);
    double lerp(double a, double b, double t) => a + (b - a) * t;
    final x00 = lerp(c(0, 0, 0), c(1, 0, 0), fx);
    final x10 = lerp(c(0, 1, 0), c(1, 1, 0), fx);
    final x01 = lerp(c(0, 0, 1), c(1, 0, 1), fx);
    final x11 = lerp(c(0, 1, 1), c(1, 1, 1), fx);
    return lerp(lerp(x00, x10, fy), lerp(x01, x11, fy), fz);
  }

  static double _fade(double t) => t * t * (3 - 2 * t);

  /// En [0, 1), igual en todas las máquinas (enteros de 32 bits).
  static double _hash(int seed, int x, int y, int z) {
    var h = (seed * 374761393 + x * 668265263 + y * 2147483647 + z * 1274126177) &
        0xFFFFFFFF;
    h = ((h ^ (h >> 13)) * 1274126177) & 0xFFFFFFFF;
    h = (h ^ (h >> 16)) & 0xFFFFFFFF;
    return h / 4294967296.0;
  }

  /// Lo que hay de verdad en (x, y, z) a [depth] u bajo el suelo natural
  /// si el perfil dice [m]: la piedra natural (no la sumada, [added]) puede
  /// ser mena; lo demás queda igual.
  static DigMaterial refine(int seed, DigMaterial m, bool added, double x,
      double y, double z, double depth,
      {double cave = 0}) {
    if (m != DigMaterial.stone || added) return m;
    return at(seed, x, y, z, depth, cave: cave) ?? m;
  }

  /// Cuánto de la piedra es mena en una muestra (para pruebas y ajustes).
  static double share(int seed, DigMaterial m, double depth,
      {int samples = 4000}) {
    var n = 0;
    final r = math.Random(seed);
    for (var k = 0; k < samples; k++) {
      final x = r.nextDouble() * 400, y = 12500 + r.nextDouble() * 40,
          z = r.nextDouble() * 400;
      if (at(seed, x, y, z, depth) == m) n++;
    }
    return n / samples;
  }
}
