import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import '../../mount/data/mesh_arrays.dart';
import '../domain/night_glow.dart';

/// Las mallas de las plantas que brillan (`scenery_v2.md` §21.1), en dos
/// partes: el [body] (tallo, hojas: material de siempre) y lo que
/// [glow] (sombrero, corola, puntas: material con emisivo que sube de
/// noche). Facetadas, unidades del mundo, pie en el origen y +Y arriba.
abstract final class GlowMeshes {
  static ({MeshArrays body, MeshArrays glow}) of(GlowSpecies s) =>
      switch (s) {
        GlowSpecies.mushroom => _mushrooms(),
        GlowSpecies.caveMushroom => _mushrooms(cave: true),
        GlowSpecies.flower => _flower(),
        GlowSpecies.caveFlower => _flower(cave: true),
        GlowSpecies.fern => _fern(),
      };

  static final _stem = Vector3(0.86, 0.84, 0.76);
  static final _leaf = Vector3(0.22, 0.42, 0.2);
  static final _leafDark = Vector3(0.15, 0.3, 0.15);

  /// Racimo de 3 hongos: pie pálido, sombrero cian pálido.
  static ({MeshArrays body, MeshArrays glow}) _mushrooms({bool cave = false}) {
    final body = MeshArrays(), glow = MeshArrays();
    // El de cueva: 5 sombreritos, más azules.
    const spots = [(0.0, 0.0, 1.0), (0.07, 0.03, 0.7), (-0.04, 0.07, 0.55)];
    const caveSpots = [
      (0.0, 0.0, 1.1), (0.08, 0.02, 0.75), (-0.05, 0.08, 0.6),
      (0.03, -0.09, 0.5), (-0.09, -0.03, 0.65),
    ];
    final cap = cave ? Vector3(0.5, 0.65, 0.92) : Vector3(0.62, 0.8, 0.86);
    final under = cave ? Vector3(0.38, 0.5, 0.78) : Vector3(0.5, 0.66, 0.72);
    for (final (x, z, k) in cave ? caveSpots : spots) {
      final h = 0.1 * k, r = 0.055 * k;
      final a = Vector3(x, 0, z), b = Vector3(x, h, z);
      _prism(body, a, b, 0.012 * k + 0.004, 5, _stem);
      // Sombrero: cono bajo de 7 caras.
      final top = b + Vector3(0, r * 0.7, 0);
      for (var i = 0; i < 7; i++) {
        final t0 = i * 2 * math.pi / 7, t1 = (i + 1) * 2 * math.pi / 7;
        final p0 = b + Vector3(math.cos(t0) * r, -r * 0.1, math.sin(t0) * r);
        final p1 = b + Vector3(math.cos(t1) * r, -r * 0.1, math.sin(t1) * r);
        glow.tri(top, p1, p0, cap, cap, cap);
        glow.tri(b, p0, p1, under, under, under);
      }
    }
    return (body: body, glow: glow);
  }

  /// Flor de luna: tallo con dos hojas y una corola de 5 pétalos.
  /// [cave]: la flor de cueva (`picar.md` §15.3), más alta, de 6
  /// pétalos violetas anchos (la flor misma es la que brilla).
  static ({MeshArrays body, MeshArrays glow}) _flower({bool cave = false}) {
    final body = MeshArrays(), glow = MeshArrays();
    final h = cave ? 0.32 : 0.2;
    _prism(body, Vector3.zero(), Vector3(0.01, h, 0), 0.008, 4, _leaf);
    for (final s in [-1.0, 1.0]) {
      final root = Vector3(0, 0.05, 0);
      body.tri2(root, Vector3(0.1 * s, 0.09, 0.02), Vector3(0.05 * s, 0.12, -0.02),
          _leaf, _leafDark, _leaf);
    }
    final c = Vector3(0.01, h, 0);
    final petal = cave ? Vector3(0.86, 0.66, 0.98) : Vector3(0.82, 0.95, 0.88);
    final heart = cave ? Vector3(0.98, 0.9, 1.0) : Vector3(0.95, 0.95, 0.7);
    final petals = cave ? 6 : 5;
    final reach = cave ? 0.12 : 0.07;
    for (var i = 0; i < petals; i++) {
      final t = i * 2 * math.pi / petals;
      final d = Vector3(math.cos(t), 0, math.sin(t));
      final side = Vector3(-d.z, 0, d.x);
      final tip = c + d * reach + Vector3(0, 0.035, 0);
      final wide = cave ? 0.04 : 0.025;
      glow.tri2(c, tip + side * wide, tip - side * wide, heart, petal, petal);
    }
    return (body: body, glow: glow);
  }

  /// Helecho de luz: 5 frondas arqueadas; el último tercio brilla.
  static ({MeshArrays body, MeshArrays glow}) _fern() {
    final body = MeshArrays(), glow = MeshArrays();
    final tipCol = Vector3(0.6, 0.9, 0.55);
    for (var i = 0; i < 5; i++) {
      final t = i * 2 * math.pi / 5 + 0.3;
      final d = Vector3(math.cos(t), 0, math.sin(t));
      final side = Vector3(-d.z, 0, d.x);
      Vector3 at(double u) =>
          d * (0.24 * u) + Vector3(0, 0.22 * math.sin(u * 2.2) * (1 - u * 0.35), 0);
      for (var k = 0; k < 4; k++) {
        final u0 = k / 4, u1 = (k + 1) / 4;
        final w0 = 0.035 * (1 - u0 * 0.7), w1 = 0.035 * (1 - u1 * 0.7);
        final a = at(u0), b = at(u1);
        final out = k == 3 ? glow : body;
        final col = k == 3 ? tipCol : (k.isEven ? _leaf : _leafDark);
        out.tri2(a - side * w0, b - side * w1, b + side * w1, col, col, col);
        out.tri2(a - side * w0, b + side * w1, a + side * w0, col, col, col);
      }
    }
    return (body: body, glow: glow);
  }

  static void _prism(MeshArrays m, Vector3 a, Vector3 b, double r, int sides,
      Vector3 c) {
    final dark = c * 0.8;
    for (var k = 0; k < sides; k++) {
      final t0 = k * 2 * math.pi / sides, t1 = (k + 1) * 2 * math.pi / sides;
      final p = Vector3(math.cos(t0) * r, 0, math.sin(t0) * r);
      final q = Vector3(math.cos(t1) * r, 0, math.sin(t1) * r);
      final s = k.isEven ? c : dark;
      m.tri(a + p, b + q, b + p, s, s, s);
      m.tri(a + p, a + q, b + q, s, s, s);
    }
  }
}
