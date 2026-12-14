import 'dart:math' as math;
import 'dart:typed_data';

import 'package:vector_math/vector_math.dart';

/// Forma de choque **exacta** de las piedras (`scenery_v2.md` §20.6): cada
/// variante es un poliedro convexo (un bloque cortado con planos), así que
/// su sólido son esos mismos planos. Antes era un elipsoide que en la base
/// quedaba más chico que la malla: en una losa grande sobraban ~0,6 u de
/// piedra por fuera y el viajero (0,2 u) y la cámara se metían adentro.
///
/// Una piedra va en el mismo registro de `Obstacle` (9 números) que las
/// cápsulas: centro = el suelo bajo la piedra, arriba = su "arriba"
/// (inclinado), radio = su ancho, media longitud = cuánto se aleja como
/// mucho del suelo (para descartar rápido) y el achatado **negativo**
/// guarda la variante y el giro: `-(1 + variante + giro/2π)`.
abstract final class RockHull {
  /// Cuánto se aleja (en anchos) cualquier punto de la piedra de su suelo,
  /// sin contar el radio: con el radio (1 ancho) suma 1,6, más que el
  /// 1,55 de la peor esquina posible de un bloque de 2 × 0,7 × 1,9.
  static const reachBeyondWidth = 0.6;

  /// El achatado que marca una piedra de la [variant] girada [yaw].
  static double tag(int variant, double yaw) {
    final turn = (yaw / (2 * math.pi)) % 1.0;
    return -(1 + variant + turn * 0.999);
  }

  static bool isRock(double squash) => squash < 0;

  static int variantOf(double squash) => (-squash).floor() - 1;

  static double yawOf(double squash) =>
      ((-squash) - (-squash).floor()) / 0.999 * 2 * math.pi;

  /// Un eje de lado para [up] (el mismo que usa la piedra al armarse).
  static Vector3 tangent(Vector3 up) {
    final t = up.cross(up.y.abs() < 0.9 ? Vector3(0, 1, 0) : Vector3(1, 0, 0));
    return t..normalize();
  }

  /// El eje x de la piedra (el z es `x × up`).
  static Vector3 sideAxis(Vector3 up, double yaw) {
    final r1 = tangent(up);
    final r2 = up.cross(r1);
    return r1 * math.cos(yaw) + r2 * math.sin(yaw);
  }

  /// Cuánto mover una esfera de radio [r] en [p] para sacarla de la piedra
  /// de planos [planes] (nx, ny, nz, d por plano, en el marco de la
  /// variante, ancho 1), o null si no la toca.
  ///
  /// [extra]: más planos (los cortes del pico, `recursos.md` §5.12), en el
  /// mismo marco: la piedra picada es la variante ∩ esos medios espacios.
  ///
  /// Toca si está a menos de [r] por dentro de **todos** los planos (en
  /// las aristas eso es un poco más que la distancia real: la piedra se
  /// ve igual y el choque queda del lado seguro). Sale por la cara más
  /// cercana, nunca por la de abajo (bajo tierra).
  static Vector3? push(
    Vector3 p,
    double r,
    double gx,
    double gy,
    double gz,
    double ux,
    double uy,
    double uz,
    double width,
    double squash,
    List<Float32List> hulls, [
    Float32List? extra,
  ]) {
    final dx = p.x - gx, dy = p.y - gy, dz = p.z - gz;
    final reach = width * (1 + reachBeyondWidth) + r;
    if (dx * dx + dy * dy + dz * dz > reach * reach) return null;
    final v = variantOf(squash);
    if (v < 0 || v >= hulls.length) return null;
    final planes = hulls[v];
    final up = Vector3(ux, uy, uz);
    final x = sideAxis(up, yawOf(squash));
    final z = x.cross(up);
    final inv = 1 / width;
    final lx = (dx * x.x + dy * x.y + dz * x.z) * inv;
    final ly = (dx * ux + dy * uy + dz * uz) * inv;
    final lz = (dx * z.x + dy * z.y + dz * z.z) * inv;
    final rl = r * inv;
    var best = double.negativeInfinity;
    var bi = -1;
    Float32List? bp;
    for (final list in [planes, ?extra]) {
      for (var i = 0; i + 3 < list.length; i += 4) {
        final s =
            list[i] * lx + list[i + 1] * ly + list[i + 2] * lz - list[i + 3];
        if (s >= rl) return null;
        // La base no empuja (sacaría hacia abajo, bajo tierra).
        if (list[i + 1] < -0.5) continue;
        if (s > best) {
          best = s;
          bi = i;
          bp = list;
        }
      }
    }
    if (bi < 0 || bp == null) return null;
    final k = (rl - best) * width;
    final nx = bp[bi], ny = bp[bi + 1], nz = bp[bi + 2];
    return Vector3(
      (x.x * nx + ux * ny + z.x * nz) * k,
      (x.y * nx + uy * ny + z.y * nz) * k,
      (x.z * nx + uz * ny + z.z * nz) * k,
    );
  }
}
