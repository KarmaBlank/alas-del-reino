import 'dart:math' as math;
import 'dart:typed_data';

import 'package:vector_math/vector_math.dart';

/// Formas sólidas de rocas y árboles (`scenery.md` §6), para que el viajero
/// choque con ellas. Cada una es una **cápsula** a lo largo de su "arriba"
/// (segmento de media longitud [halfLength] y radio [radius]) achatada en
/// ese eje por [squash] (< 1: elipsoide, como las rocas).
///
/// Se guardan empaquetadas en un `Float32List` de [stride] números por
/// forma, para cruzar del isolate que arma la escenografía sin copias.
class Obstacle {
  const Obstacle(this.center, this.up, this.radius,
      {this.halfLength = 0, this.squash = 1});

  final Vector3 center, up;
  final double radius, halfLength, squash;

  static const stride = 9;

  void writeTo(List<double> out) => out.addAll([
    center.x, center.y, center.z, up.x, up.y, up.z, radius, halfLength,
    squash,
  ]);

  /// Cuánto hay que mover una esfera de radio [r] en [p] para que quede
  /// fuera de la forma, o null si no la toca.
  Vector3? push(Vector3 p, double r) => _push(
    p, r, center.x, center.y, center.z, up.x, up.y, up.z, radius,
    halfLength, squash);
}

Vector3? _push(Vector3 p, double r, double cx, double cy, double cz,
    double ux, double uy, double uz, double radius, double half,
    double squash) {
  final dx = p.x - cx, dy = p.y - cy, dz = p.z - cz;
  final along = dx * ux + dy * uy + dz * uz;
  // Rápido: fuera de la esfera que envuelve la forma.
  final reach = radius + half + r;
  if (dx * dx + dy * dy + dz * dz > reach * reach) return null;
  final lx = dx - ux * along, ly = dy - uy * along, lz = dz - uz * along;
  // En el espacio "des-achatado" la forma es una cápsula normal.
  final a = along / squash;
  final t = a.clamp(-half, half);
  final qa = a - t;
  final len2 = lx * lx + ly * ly + lz * lz + qa * qa;
  final need = radius + r;
  if (len2 >= need * need) return null;
  final len = math.sqrt(len2);
  if (len < 1e-6) return Vector3(ux, uy, uz) * need;
  final k = (need - len) / len;
  // Lo lateral sale tal cual; lo que va por el eje vuelve a achatarse.
  final pa = qa * k * squash;
  return Vector3(lx * k + ux * pa, ly * k + uy * pa, lz * k + uz * pa);
}

/// Todas las formas sólidas cargadas, por parche. La escenografía agrega
/// las de los parches cercanos y las quita cuando los olvida.
class SceneryObstacles {
  final Map<Object, ({Vector3 center, double reach, Float32List data})>
  _patches = {};

  int get patchCount => _patches.length;

  /// Guarda las formas de un parche (una esfera que las envuelve a todas
  /// se calcula aquí, para descartar parches lejanos rápido).
  void put(Object key, Float32List data) {
    if (data.length < Obstacle.stride) {
      _patches.remove(key);
      return;
    }
    final center = Vector3.zero();
    final n = data.length ~/ Obstacle.stride;
    for (var i = 0; i < data.length; i += Obstacle.stride) {
      center.add(Vector3(data[i], data[i + 1], data[i + 2]));
    }
    center.scale(1 / n);
    var reach = 0.0;
    for (var i = 0; i < data.length; i += Obstacle.stride) {
      final d = center.distanceTo(Vector3(data[i], data[i + 1], data[i + 2])) +
          data[i + 6] + data[i + 7];
      reach = math.max(reach, d);
    }
    _patches[key] = (center: center, reach: reach, data: data);
  }

  void remove(Object key) => _patches.remove(key);
  void clear() => _patches.clear();

  /// Cada forma a ≤ [r] u de [p] (para dibujarlas con `--choques`).
  void forEachNear(Vector3 p, double r, void Function(Obstacle o) f) {
    for (final patch in _patches.values) {
      final d = patch.reach + r;
      if (patch.center.distanceToSquared(p) > d * d) continue;
      final a = patch.data;
      for (var i = 0; i + Obstacle.stride <= a.length; i += Obstacle.stride) {
        final c = Vector3(a[i], a[i + 1], a[i + 2]);
        if (c.distanceTo(p) > r + a[i + 6] + a[i + 7]) continue;
        f(Obstacle(c, Vector3(a[i + 3], a[i + 4], a[i + 5]), a[i + 6],
            halfLength: a[i + 7], squash: a[i + 8]));
      }
    }
  }

  /// Empuje total para sacar una esfera de radio [r] en [p] de todo lo que
  /// toca (null si no toca nada). Se aplica dos veces por si al salir de
  /// una forma entra en otra (dos troncos juntos).
  Vector3? push(Vector3 p, double r) {
    Vector3? total;
    var at = p;
    for (var pass = 0; pass < 2; pass++) {
      Vector3? step;
      for (final patch in _patches.values) {
        final d = patch.reach + r;
        if (patch.center.distanceToSquared(at) > d * d) continue;
        final f = patch.data;
        for (var i = 0; i + Obstacle.stride <= f.length; i += Obstacle.stride) {
          final s = _push(at, r, f[i], f[i + 1], f[i + 2], f[i + 3], f[i + 4],
              f[i + 5], f[i + 6], f[i + 7], f[i + 8]);
          if (s == null) continue;
          at = at + s;
          step = (step ?? Vector3.zero())..add(s);
        }
      }
      if (step == null) break;
      total = (total ?? Vector3.zero())..add(step);
    }
    return total;
  }
}
