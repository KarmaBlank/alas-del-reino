import 'dart:math' as math;

import 'package:alas_del_reino/features/scenery/data/mesh_arrays.dart';
import 'package:vector_math/vector_math.dart';

/// Lo primero que toca un rayo en una malla: a qué distancia y si es por
/// el frente de la cara. Por atrás quiere decir que se coló por un hueco.
({double t, bool front})? firstHit(MeshArrays m, Vector3 o, Vector3 d,
    {bool Function(int triangle)? where}) {
  ({double t, bool front})? best;
  final ix = m.indices, p = m.positions;
  for (var t = 0; t < ix.length; t += 3) {
    if (where != null && !where(t ~/ 3)) continue;
    final a = ix[t] * 3, b = ix[t + 1] * 3, c = ix[t + 2] * 3;
    final e1x = p[b] - p[a], e1y = p[b + 1] - p[a + 1], e1z = p[b + 2] - p[a + 2];
    final e2x = p[c] - p[a], e2y = p[c + 1] - p[a + 1], e2z = p[c + 2] - p[a + 2];
    final hx = d.y * e2z - d.z * e2y,
        hy = d.z * e2x - d.x * e2z,
        hz = d.x * e2y - d.y * e2x;
    final det = e1x * hx + e1y * hy + e1z * hz;
    if (det.abs() < 1e-14) continue;
    final sx = o.x - p[a], sy = o.y - p[a + 1], sz = o.z - p[a + 2];
    final u = (sx * hx + sy * hy + sz * hz) / det;
    if (u < 0 || u > 1) continue;
    final qx = sy * e1z - sz * e1y,
        qy = sz * e1x - sx * e1z,
        qz = sx * e1y - sy * e1x;
    final v = (d.x * qx + d.y * qy + d.z * qz) / det;
    if (v < 0 || u + v > 1) continue;
    final k = (e2x * qx + e2y * qy + e2z * qz) / det;
    if (k <= 1e-6 || (best != null && k >= best.t)) continue;
    // det > 0: la normal (antihoraria) mira contra el rayo.
    best = (t: k, front: det > 0);
  }
  return best;
}

/// Rayos desde afuera hacia la grieta en [at] (radio [r]): cuántos entran
/// por un hueco de la malla cortada [cut] donde la entera [whole] no tenía.
({int rays, int leaks}) leaks(MeshArrays whole, MeshArrays cut, Vector3 at,
    Vector3 side, double r, {int count = 400, int seed = 1}) {
  final rng = math.Random(seed);
  bool bark(MeshArrays m, int t) {
    final a = m.colors[m.indices[t * 3] * 4 + 3];
    return a < 0.45 || a > 0.97;
  }

  var rays = 0, bad = 0;
  for (var i = 0; i < count; i++) {
    final turn = (rng.nextDouble() - 0.5) * math.pi * 0.9;
    final tilt = (rng.nextDouble() - 0.35) * 1.2;
    final dir = (Matrix3.rotationY(turn).transformed(side) +
        Vector3(0, tilt, 0))
      ..normalize();
    final to = at +
        Vector3(rng.nextDouble() - 0.5, rng.nextDouble() - 0.5,
                rng.nextDouble() - 0.5) *
            (2 * r);
    final o = to + dir * (r * 12);
    final before = firstHit(whole, o, -dir, where: (t) => bark(whole, t));
    if (before != null && !before.front) continue;
    final after = firstHit(cut, o, -dir, where: (t) => bark(cut, t));
    if (after == null) continue;
    rays++;
    if (!after.front) {
      bad++;
    }
  }
  return (rays: rays, leaks: bad);
}

/// Cuántos cubitos de madera de lado [step]·[r] quedan sueltos (sin tocar
/// nada que llegue al borde) alrededor del tronco, hasta 3,4 radios y entre
/// el suelo y 0,9 u. La malla debe ser cerrada.
int floating(MeshArrays m, double r, double step) {
  final s = r * step;
  final n = (3.4 / step).ceil() * 2 + 1, h = (0.9 / s).ceil() + 1;
  final half = n ~/ 2;
  final solid = List<bool>.filled(n * n * h, false);
  int at(int x, int y, int z) => (y * n + z) * n + x;
  // Por columnas: cada cara que cruza suma o resta una vuelta de ahí para
  // abajo.
  final turns = List<int>.filled(solid.length, 0);
  for (var t = 0; t < m.triangleCount; t++) {
    final a = m.colors[m.indices[t * 3] * 4 + 3];
    if (a > 0.45 && a < 0.97) continue;
    final p = [for (var k = 0; k < 3; k++) m.position(m.indices[t * 3 + k])];
    final area = (p[1].x - p[0].x) * (p[2].z - p[0].z) -
        (p[1].z - p[0].z) * (p[2].x - p[0].x);
    if (area == 0) continue;
    int cell(double v) => (v / s).floor() + half;
    final x0 = math.max(0, cell(p.map((q) => q.x).reduce(math.min)));
    final x1 = math.min(n - 1, cell(p.map((q) => q.x).reduce(math.max)) + 1);
    final z0 = math.max(0, cell(p.map((q) => q.z).reduce(math.min)));
    final z1 = math.min(n - 1, cell(p.map((q) => q.z).reduce(math.max)) + 1);
    for (var z = z0; z <= z1; z++) {
      for (var x = x0; x <= x1; x++) {
        // Corrido un pelo, para no caer justo en una arista.
        final px = (x - half) * s + s * 0.01371, pz = (z - half) * s + s * 0.02113;
        double e(Vector3 a, Vector3 b) =>
            ((b.x - a.x) * (pz - a.z) - (b.z - a.z) * (px - a.x)) / area;
        final w2 = e(p[0], p[1]), w0 = e(p[1], p[2]), w1 = e(p[2], p[0]);
        if (w0 < 0 || w1 < 0 || w2 < 0) continue;
        final y = p[0].y * w0 + p[1].y * w1 + p[2].y * w2;
        final top = math.min(h - 1, (y / s).floor());
        for (var k = 0; k <= top; k++) {
          turns[at(x, k, z)] += area < 0 ? 1 : -1;
        }
      }
    }
  }
  var total = 0;
  for (var i = 0; i < solid.length; i++) {
    solid[i] = turns[i] > 0;
    if (solid[i]) total++;
  }
  final queue = <int>[];
  for (var y = 0; y < h; y++) {
    for (var z = 0; z < n; z++) {
      for (var x = 0; x < n; x++) {
        final edge = y == 0 || y == h - 1 || x == 0 || z == 0 || x == n - 1 || z == n - 1;
        if (edge && solid[at(x, y, z)]) {
          solid[at(x, y, z)] = false;
          queue.add(at(x, y, z));
        }
      }
    }
  }
  var reached = 0;
  while (queue.isNotEmpty) {
    final i = queue.removeLast();
    reached++;
    final x = i % n, z = i ~/ n % n, y = i ~/ (n * n);
    for (var dy = -1; dy <= 1; dy++) {
      for (var dz = -1; dz <= 1; dz++) {
        for (var dx = -1; dx <= 1; dx++) {
          final a = x + dx, b = y + dy, c = z + dz;
          if (a < 0 || b < 0 || c < 0 || a >= n || b >= h || c >= n) continue;
          if (!solid[at(a, b, c)]) continue;
          solid[at(a, b, c)] = false;
          queue.add(at(a, b, c));
        }
      }
    }
  }
  return total - reached;
}

/// Las dos orillas de la grieta de [cut] a la altura de [entry], mirando el
/// tronco desde afuera contra [from] (horizontal): dónde empieza y dónde
/// termina la madera a la vista, sobre la corteza de la malla entera
/// [whole]. Null si no se ve.
({Vector3 a, Vector3 b})? mouthAt(
    MeshArrays whole, MeshArrays cut, Vector3 entry, Vector3 from, double r) {
  bool bark(MeshArrays m, int t) {
    final a = m.colors[m.indices[t * 3] * 4 + 3];
    return a < 0.45 || a > 0.97;
  }

  final across = Vector3(0, 1, 0).cross(from)..normalize();
  Vector3? edge(double way) {
    Vector3? last;
    for (var i = 0; i <= 150; i++) {
      final o = entry + across * (way * i * r * 0.01) + from * (r * 8);
      final a = firstHit(whole, o, -from, where: (t) => bark(whole, t));
      final b = firstHit(cut, o, -from, where: (t) => bark(cut, t));
      if (a == null || (b != null && b.t - a.t < r * 1e-3)) break;
      last = o - from * a.t;
    }
    return last;
  }

  final a = edge(-1), b = edge(1);
  return a == null || b == null ? null : (a: a, b: b);
}
