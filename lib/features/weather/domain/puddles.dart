import 'dart:math' as math;

/// Dónde se junta el agua al llover (`clima.md` §5, §10.6), como en
/// *Breath of the Wild*: los puntos **planos** y **hundidos** del terreno,
/// más un ruido de la semilla para que no todos los hoyos tengan charco.
/// Se calcula una vez por vértice, en el isolate que ya arma el parche, y
/// viaja en el alfa del color de vértice ([encode]); el shader del terreno
/// dibuja el charco donde esta máscara supera el mojado del clima.
abstract final class Puddles {
  /// El alfa del color de vértice del terreno es 1 (piedra 0,6, corteza
  /// 0,3). Los charcos usan de 1 a 1 − [alphaRange]: sigue siendo
  /// «terreno» para el shader (> 0,8).
  static const alphaRange = 0.15;

  /// Tamaño de las manchas del ruido (u): charcos de 1–3 u.
  static const noiseScale = 3.5;

  /// Máscara 0..1 de un vértice.
  /// - [dip]: cuánto más bajo está que el promedio de sus 4 vecinos (u;
  ///   positivo = hoyo).
  /// - [cell]: distancia a los vecinos (u).
  /// - [flatness]: coseno entre la normal y el arriba (1 = plano).
  /// - [height]: altura sobre el mar (u); bajo el agua no hay charcos.
  /// - (x, y, z): posición en el mundo; [seed]: la semilla del planeta.
  static double mask({
    required double dip,
    required double cell,
    required double flatness,
    required double height,
    required double x,
    required double y,
    required double z,
    required int seed,
  }) {
    if (height < 0.4) return 0;
    // Pendiente de menos de ~8°.
    final flat = _smooth(0.975, 0.995, flatness);
    if (flat <= 0) return 0;
    // Hoyo: cuánto se hunde respecto del largo de la celda.
    final concave = _smooth(-0.004, 0.03, dip / math.max(cell, 0.6));
    final n = noise(x / noiseScale, y / noiseScale, z / noiseScale, seed);
    return (flat * (0.75 * n + 0.6 * concave - 0.35)).clamp(0.0, 1.0);
  }

  /// La máscara en el alfa del color de vértice.
  static double encode(double mask) => 1 - alphaRange * mask.clamp(0.0, 1.0);

  /// La máscara desde el alfa (lo que hace el shader).
  static double decode(double alpha) =>
      ((1 - alpha) / alphaRange).clamp(0.0, 1.0);

  /// Si hay charco con este [wetness] del clima (0..1): la máscara supera
  /// lo que falta de mojado. Seco nunca; empapado, casi todos los hoyos.
  static bool wetAt(double mask, double wetness) =>
      mask > 1.02 - 0.95 * wetness;

  /// Ruido de valor 3D suave en [0, 1], con semilla (Dart puro).
  static double noise(double x, double y, double z, int seed) {
    final ix = x.floorToDouble(), iy = y.floorToDouble();
    final iz = z.floorToDouble();
    var fx = x - ix, fy = y - iy, fz = z - iz;
    fx = fx * fx * (3 - 2 * fx);
    fy = fy * fy * (3 - 2 * fy);
    fz = fz * fz * (3 - 2 * fz);
    final a = ix.toInt(), b = iy.toInt(), c = iz.toInt();
    final x00 = _edge(a, b, c, seed, fx);
    final x10 = _edge(a, b + 1, c, seed, fx);
    final x01 = _edge(a, b, c + 1, seed, fx);
    final x11 = _edge(a, b + 1, c + 1, seed, fx);
    return _mix(_mix(x00, x10, fy), _mix(x01, x11, fy), fz);
  }

  @pragma('vm:prefer-inline')
  static double _mix(double p, double q, double t) => p + (q - p) * t;

  /// Entre los dos números de la arista en x.
  @pragma('vm:prefer-inline')
  static double _edge(int a, int b, int c, int seed, double t) =>
      _mix(_hash(a, b, c, seed), _hash(a + 1, b, c, seed), t);

  static double _hash(int x, int y, int z, int s) {
    var h = (x * 374761393 + y * 668265263 + z * 2147483647 + s * 1274126177) &
        0xffffffff;
    h = ((h ^ (h >> 13)) * 1274126177) & 0xffffffff;
    h = (h ^ (h >> 16)) & 0xffffffff;
    return h / 4294967296.0;
  }

  static double _smooth(double e0, double e1, double x) {
    var t = (x - e0) / (e1 - e0);
    if (t < 0) t = 0;
    if (t > 1) t = 1;
    return t * t * (3 - 2 * t);
  }
}
