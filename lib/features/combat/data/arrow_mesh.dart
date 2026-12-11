import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import '../../mount/data/mesh_arrays.dart';

/// La flecha que vuela y se clava (`combate.md` §18.17): astil, punta de
/// pedernal y dos plumas cruzadas, facetada. La punta en el origen y el
/// astil hacia −Z ([length] u del mundo); un solo dibujo instanciado.
/// [scale] la achica para la mano del cuerpo (unidades del modelo).
abstract final class ArrowMesh {
  /// Largo (u del mundo): ~55 % del alto del viajero, un poco más que una
  /// de verdad para que se lea lejos (antes era un óvalo de 0,7 u).
  static const length = 0.2;
  static const shaftRadius = 0.0035;
  static const headLength = 0.026, headRadius = 0.0075;
  static const featherLength = 0.05, featherHeight = 0.015;

  static final Vector3 shaft = Vector3(0.8, 0.64, 0.4),
      shaftDark = Vector3(0.62, 0.47, 0.28),
      head = Vector3(0.46, 0.48, 0.53),
      headDark = Vector3(0.3, 0.31, 0.35),
      // Clara y saturada: se lee clavada entre el pasto (§18.32).
      feather = Vector3(1.0, 0.4, 0.28);

  static MeshArrays build({double scale = 1}) {
    final m = MeshArrays();
    const sides = 5;
    final l = length * scale, r = shaftRadius * scale;
    final hl = headLength * scale, hr = headRadius * scale;
    Vector3 ring(double z, double rad, int k) {
      final a = k * 2 * math.pi / sides;
      return Vector3(math.cos(a) * rad, math.sin(a) * rad, z);
    }

    // El astil: un prisma de la punta hacia atrás, con tapa atrás.
    for (var k = 0; k < sides; k++) {
      final a0 = ring(-hl * 0.6, r, k), a1 = ring(-hl * 0.6, r, k + 1);
      final b0 = ring(-l, r, k), b1 = ring(-l, r, k + 1);
      final c = k.isEven ? shaft : shaftDark;
      m.tri(a0, b0, b1, c, c, c);
      m.tri(a0, b1, a1, c, c, c);
      m.tri(Vector3(0, 0, -l), b1, b0, shaftDark, shaftDark, shaftDark);
    }
    // La punta: una pirámide de 4 caras (rombo) hacia +Z.
    final tip = Vector3.zero();
    for (var k = 0; k < 4; k++) {
      final a = k * math.pi / 2, b = (k + 1) * math.pi / 2;
      final p = Vector3(math.cos(a) * hr, math.sin(a) * hr, -hl);
      final q = Vector3(math.cos(b) * hr, math.sin(b) * hr, -hl);
      final c = k.isEven ? head : headDark;
      m.tri(p, q, tip, c, c, c);
      m.tri(q, p, Vector3(0, 0, -hl * 1.15), headDark, headDark, headDark);
    }
    // Las plumas: dos aletas cruzadas cerca de la cola, más altas atrás.
    final f0 = -l + 0.008 * scale, f1 = f0 + featherLength * scale;
    final fh = featherHeight * scale;
    for (final (x, y) in [(1.0, 0.0), (0.0, 1.0)]) {
      for (final s in [1.0, -1.0]) {
        final out = Vector3(x * s, y * s, 0);
        m.tri2(
          Vector3(0, 0, f1),
          out * r + Vector3(0, 0, f0),
          out * (r + fh) + Vector3(0, 0, f0 - 0.004 * scale),
          feather,
          feather,
          feather * 0.85,
        );
        m.tri2(
          Vector3(0, 0, f1),
          out * (r + fh) + Vector3(0, 0, f0 - 0.004 * scale),
          out * (r + fh * 0.35) + Vector3(0, 0, f1 - 0.012 * scale),
          feather,
          feather * 0.85,
          feather,
        );
      }
    }
    return m;
  }
}
