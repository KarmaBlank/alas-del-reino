import 'package:vector_math/vector_math.dart';

import 'terrain_sampler.dart';

/// La corriente de los ríos de la semilla (`water.md` §12.13,
/// `worldgen.md` §14): los cauces van por el cero de la rareza
/// (`TerrainSampler._height`), así que el río corre a lo largo de esa
/// línea (perpendicular a la pendiente de la rareza) y hacia donde baja la
/// continentalidad (al mar). Rápido al centro del cauce, quieto en la
/// orilla; cero fuera de los ríos (mar, lagos). Solo lee
/// [TerrainSampler.climate]: no cambia el terreno. Dart puro.
class RiverCurrent {
  RiverCurrent(this.sampler);

  final TerrainSampler sampler;

  /// Rapidez al centro del cauce (u/s).
  static const speed = 0.9;

  /// Paso para medir las pendientes (u del mundo).
  static const step = 6.0;

  /// Más allá de esto, la orilla del cauce (`_height`: el fondo queda
  /// bajo el nivel del mar mientras |rareza| − ancho < 2 / 22).
  static const bankMargin = 2.0 / 22;

  /// Tierra adentro (el mar y su plataforma no tienen corriente).
  static const inland = 0.02;

  /// El ancho del cauce en la rareza con la continentalidad [c] (igual que
  /// `_height`).
  static double width(double c) =>
      0.024 + 0.024 * (1 - _smoothstep(0.0, 0.5, c));

  /// Lo ya medido, por cuadrito de [cell] u (cada medida nueva cuesta
  /// cinco `climate`: ~0,1 ms). Se vacía al llegar a [cacheMax].
  final Map<(int, int, int), Vector3> _cache = {};
  static const cell = 1.5, cacheMax = 8192;

  /// La velocidad del agua del río en [p] (u/s, en el mundo y tangente a
  /// la esfera), o cero si ahí no hay río.
  Vector3 at(Vector3 p) {
    final key = ((p.x / cell).round(), (p.y / cell).round(),
        (p.z / cell).round());
    final hit = _cache[key];
    if (hit != null) return hit.clone();
    if (_cache.length >= cacheMax) _cache.clear();
    final v = _measure(p);
    _cache[key] = v;
    return v.clone();
  }

  Vector3 _measure(Vector3 p) {
    final len = p.length;
    if (len < 1e-9) return Vector3.zero();
    final d = p / len;
    final c0 = sampler.climate(d.x, d.y, d.z, shapeOnly: true);
    if (c0.continentalness < inland) return Vector3.zero();
    final reach = width(c0.continentalness) + bankMargin;
    final w = c0.weirdness.abs() / reach;
    if (w >= 1) return Vector3.zero();
    // Ejes tangentes y pendientes por diferencias centradas.
    final helper = d.y.abs() < 0.9 ? Vector3(0, 1, 0) : Vector3(1, 0, 0);
    final e1 = d.cross(helper)..normalize();
    final e2 = d.cross(e1)..normalize();
    final h = step / sampler.config.radius;
    (double, double) sample(Vector3 dir) {
      final q = dir.normalized();
      final c = sampler.climate(q.x, q.y, q.z, shapeOnly: true);
      return (c.weirdness, c.continentalness);
    }

    final (w1p, c1p) = sample(d + e1 * h);
    final (w1m, c1m) = sample(d - e1 * h);
    final (w2p, c2p) = sample(d + e2 * h);
    final (w2m, c2m) = sample(d - e2 * h);
    final gw = e1 * (w1p - w1m) + e2 * (w2p - w2m);
    final gc = e1 * (c1p - c1m) + e2 * (c2p - c2m);
    return flow(d, gw, gc, w);
  }

  /// La velocidad con el arriba [up], las pendientes de la rareza [gw] y
  /// de la continentalidad [gc] (tangentes) y lo lejos del centro del
  /// cauce [bank] (0 centro, 1 orilla).
  static Vector3 flow(Vector3 up, Vector3 gw, Vector3 gc, double bank) {
    if (gw.length2 < 1e-24) return Vector3.zero();
    final along = up.cross(gw)..normalize();
    // Hacia el mar: donde baja la continentalidad.
    if (along.dot(gc) > 0) along.negate();
    final k = 1 - _smoothstep(0.35, 1.0, bank);
    return along * (speed * k);
  }

  static double _smoothstep(double a, double b, double x) {
    final t = ((x - a) / (b - a)).clamp(0.0, 1.0);
    return t * t * (3 - 2 * t);
  }
}
