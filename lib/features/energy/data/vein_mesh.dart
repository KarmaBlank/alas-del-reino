import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import '../../mount/data/mesh_arrays.dart';
import '../domain/vein_field.dart';

/// El peñasco de una veta viva (`energia_y_maquinas.md` §6), de alto 1 y
/// con el pie en el origen: una esfera cortada por planos (así salen las
/// caras de una roca partida) y cristales de mena que asoman por dos
/// franjas. [rock] y [ore] van aparte porque la mena brilla de noche.
abstract final class VeinMesh {
  static const shapes = 3;

  /// El gris de las piedras del mundo (`rock_instances.dart`).
  static final _rock = Vector3(0.44, 0.41, 0.36);

  /// El color lineal de la mena.
  static Vector3 colorOf(VeinKind k) => switch (k) {
        VeinKind.cobre => Vector3(0.80, 0.30, 0.10),
        VeinKind.hierro => Vector3(0.52, 0.36, 0.34),
        VeinKind.carbon => Vector3(0.035, 0.035, 0.05),
        VeinKind.piedra => Vector3(0.62, 0.60, 0.52),
      };

  static double _h(int a, int b) {
    var x = (a * 0x9E3779B1 + b * 0x85EBCA77 + 0x5bd1e995) & 0xffffffff;
    x ^= x >> 15;
    x = (x * 0x2C1B3C6D) & 0xffffffff;
    x ^= x >> 13;
    return x / 0x100000000;
  }

  /// Los planos que tallan la forma [shape]: normal y distancia.
  static List<(Vector3, double)> planes(int shape) => [
        for (var k = 0; k < 22; k++)
          () {
            final y = 1 - 2 * (k + 0.5) / 22;
            final a = k * 2.399963 + shape * 1.7 + 0.5 * _h(k, shape);
            final r = math.sqrt(1 - y * y);
            return (
              Vector3(r * math.cos(a), y, r * math.sin(a)),
              0.66 + 0.26 * _h(k * 7 + 3, shape + 11),
            );
          }(),
      ];

  /// El punto de la roca en la dirección [d] (alto 1, pie en 0).
  static Vector3 surface(Vector3 d, List<(Vector3, double)> cuts) {
    if (d.y < 0) {
      // De la cintura para abajo cae casi a plomo hasta enterrarse: sin
      // esto la roca parecía una bola apoyada, con la panza negra.
      final flat = math.sqrt(d.x * d.x + d.z * d.z);
      final side = surface(
          flat < 1e-6
              ? Vector3(1, 0, 0)
              : Vector3(d.x / flat, 0, d.z / flat),
          cuts);
      final k = math.min(1.0, flat / 0.5) * (1 - 0.08 * d.y);
      return Vector3(side.x * k, side.y + d.y * 0.68, side.z * k);
    }
    var r = 1.0;
    for (final (n, h) in cuts) {
      final c = d.dot(n);
      if (c > 1e-6) r = math.min(r, h / c);
    }
    final p = d * r;
    // Más alta que ancha y angosta arriba; un tercio queda enterrado.
    final t = ((p.y + 1) / 2).clamp(0.0, 1.0);
    final w = 0.74 - 0.26 * t;
    return Vector3(p.x * w, 0.38 + p.y * 0.68, p.z * w);
  }

  static MeshArrays rock(int shape) {
    final m = MeshArrays();
    final cuts = planes(shape);
    const rings = 14, sides = 22;
    Vector3 at(int i, int j) {
      final phi = math.pi * i / rings, th = 2 * math.pi * (j % sides) / sides;
      return surface(
          Vector3(math.sin(phi) * math.cos(th), math.cos(phi),
              math.sin(phi) * math.sin(th)),
          cuts);
    }

    void tri(Vector3 a, Vector3 b, Vector3 c) {
      final n = (b - a).cross(c - a);
      if (n.length2 < 1e-12) return;
      n.normalize();
      // Una cara, un tono: arriba más clara, abajo con tierra.
      final key = (n.x * 9).round() * 73 + (n.y * 9).round() * 19 +
          (n.z * 9).round();
      final mid = (a.y + b.y + c.y) / 3;
      final k = (0.8 + 0.32 * _h(key, shape)) *
          (0.8 + 0.25 * (mid / 0.8).clamp(0.0, 1.0));
      final col = _rock * k;
      m.tri(a, b, c, col, col, col);
    }

    for (var i = 0; i < rings; i++) {
      for (var j = 0; j < sides; j++) {
        final a = at(i, j), b = at(i, j + 1);
        final c = at(i + 1, j), d = at(i + 1, j + 1);
        if (i != 0) tri(a, b, c);
        if (i != rings - 1) tri(b, d, c);
      }
    }
    return m;
  }

  /// Los cristales de mena: dos franjas que suben en diagonal.
  static MeshArrays ore(int shape, VeinKind kind) {
    final m = MeshArrays();
    final cuts = planes(shape);
    final col = colorOf(kind);
    for (var band = 0; band < 2; band++) {
      final start = shape * 2.1 + band * 2.7;
      for (var k = 0; k < 26; k++) {
        final t = k / 26;
        final th = start + t * 3.6 + 0.12 * (_h(k, band + 31) - 0.5);
        final y = -0.42 + 1.18 * t + 0.16 * (_h(k, band + 47) - 0.5);
        final r = math.sqrt(math.max(0, 1 - y * y));
        final d = Vector3(r * math.cos(th), y, r * math.sin(th));
        final p = surface(d, cuts);
        if (p.y < 0.03) continue;
        final e = 0.01;
        final s1 = surface(
            (d + Vector3(-math.sin(th), 0, math.cos(th)) * e).normalized(),
            cuts);
        final s2 = surface((d + Vector3(0, e, 0)).normalized(), cuts);
        var n = (s2 - p).cross(s1 - p);
        if (n.length2 < 1e-14) n = d.clone();
        n.normalize();
        if (n.dot(d) < 0) n.negate();
        _crystal(m, p, n, 0.034 + 0.034 * _h(k, band + 5),
            col * (0.8 + 0.45 * _h(k, band + 71)), k + band * 40);
      }
    }
    return m;
  }

  /// Un trozo de seis caras que asoma de la roca hacia [n].
  static void _crystal(
      MeshArrays m, Vector3 at, Vector3 n, double r, Vector3 col, int seed) {
    final ref = n.y.abs() < 0.9 ? Vector3(0, 1, 0) : Vector3(1, 0, 0);
    final u = ref.cross(n)..normalize();
    final v = n.cross(u);
    final lean = u * (0.5 * (_h(seed, 3) - 0.5)) + v * (0.5 * (_h(seed, 4) - 0.5));
    final axis = (n + lean)..normalize();
    final long = r * (0.9 + 0.7 * _h(seed, 9));
    Vector3 ring(int i, double k, double h) {
      final a = i * math.pi / 3 + seed;
      return at + (u * math.cos(a) + v * math.sin(a)) * (r * k) + axis * h;
    }

    final tip = at + axis * (long * 1.35);
    for (var i = 0; i < 6; i++) {
      final a = ring(i, 1, -r * 0.6), b = ring(i + 1, 1, -r * 0.6);
      final c = ring(i, 0.86, long * 0.7), d = ring(i + 1, 0.86, long * 0.7);
      final k = i.isEven ? 1.0 : 0.82;
      m
        ..tri(a, b, d, col * k, col * k, col * k)
        ..tri(a, d, c, col * k, col * k, col * k)
        ..tri(c, d, tip, col * (k * 1.25), col * (k * 1.25), col * (k * 1.25));
    }
  }
}
