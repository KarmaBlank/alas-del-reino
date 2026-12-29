import 'dart:math' as math;
import 'dart:typed_data';

import 'package:vector_math/vector_math.dart';

/// Dónde hay agua en el casquete del mar, en bloques, para saber si alguno
/// se ve (`rendimiento.md` §10.13). El reflejo dibuja la escena otra vez:
/// sin agua a la vista es trabajo tirado, y tierra adentro casi siempre hay
/// agua cerca pero detrás de una loma o de la espalda.
///
/// En duda, se ve: cada bloque cubre los bordes con sus vecinos y lo que
/// suben las olas.
class WaterSight {
  WaterSight._(this._blocks);

  /// Anillos y gajos de la malla por bloque.
  static const ringStep = 8, segmentStep = 4;

  /// Lo que puede subir una ola en mar abierto (u).
  static const waveTop = 8.0;

  /// Lo que puede girar la cámara entre la cuenta y el dibujo (rad).
  static const turnMargin = 0.26;

  /// Por bloque: caja (x0, y0, z0, x1, y1, z1) y el arco del punto más
  /// cercano al centro del casquete. Del más cercano al más lejano.
  final Float64List _blocks;
  int get count => _blocks.length ~/ 7;

  /// [positions]: la malla (`buildOceanCap`, [segments] por anillo);
  /// [seabed] > 0 donde hay agua; [swell], cuánto oleaje lleva; [frame], el
  /// casquete en el mundo (columnas de una Matrix4).
  static WaterSight of({
    required Float32List positions,
    required Float32List seabed,
    required Float32List swell,
    required List<double> frame,
    required double radius,
    int segments = 128,
  }) {
    final rings = seabed.length ~/ segments - 1;
    final found = <Float64List>[];
    for (var i0 = 0; i0 < rings; i0 += ringStep) {
      final i1 = math.min(i0 + ringStep, rings);
      for (var j0 = 0; j0 < segments; j0 += segmentStep) {
        var wet = false;
        var rise = 0.0, arc = double.infinity;
        final b = Float64List(7)
          ..fillRange(0, 3, double.infinity)
          ..fillRange(3, 6, double.negativeInfinity);
        for (var i = i0; i <= i1; i++) {
          for (var j = j0; j <= j0 + segmentStep; j++) {
            final v = i * segments + j % segments;
            if (seabed[v] > 0) wet = true;
            rise = math.max(rise, swell[v]);
            final x = positions[v * 3], y = positions[v * 3 + 1];
            final z = positions[v * 3 + 2];
            arc = math.min(arc,
                math.acos(((y + radius) / radius).clamp(-1.0, 1.0)) * radius);
            for (var a = 0; a < 3; a++) {
              final w =
                  frame[a] * x + frame[4 + a] * y + frame[8 + a] * z +
                      frame[12 + a];
              b[a] = math.min(b[a], w);
              b[3 + a] = math.max(b[3 + a], w);
            }
          }
        }
        if (!wet) continue;
        final up = 0.5 + waveTop * rise;
        for (var a = 0; a < 3; a++) {
          b[a] -= up;
          b[3 + a] += up;
        }
        b[6] = arc;
        found.add(b);
      }
    }
    found.sort((a, b) => a[6].compareTo(b[6]));
    final out = Float64List(found.length * 7);
    for (var i = 0; i < found.length; i++) {
      out.setAll(i * 7, found[i]);
    }
    return WaterSight._(out);
  }

  /// Si desde [eye], mirando a [forward] con media diagonal [half] (rad),
  /// puede verse agua a menos de [reach] u del centro del casquete.
  /// [hides]: si una caja está tapada entera por el terreno.
  bool sees(
    Vector3 eye,
    Vector3 forward,
    double half,
    double reach, {
    bool Function(double x0, double y0, double z0, double x1, double y1,
            double z1)?
        hides,
  }) {
    final b = _blocks;
    for (var i = 0; i < b.length; i += 7) {
      if (b[i + 6] > reach) return false;
      final hx = (b[i + 3] - b[i]) / 2, hy = (b[i + 4] - b[i + 1]) / 2;
      final hz = (b[i + 5] - b[i + 2]) / 2;
      final x = b[i] + hx - eye.x, y = b[i + 1] + hy - eye.y;
      final z = b[i + 2] + hz - eye.z;
      final d = math.sqrt(x * x + y * y + z * z);
      final r = math.sqrt(hx * hx + hy * hy + hz * hz);
      if (d > r) {
        final off = math.acos(
            ((x * forward.x + y * forward.y + z * forward.z) / d)
                .clamp(-1.0, 1.0));
        if (off > half + math.asin(r / d) + turnMargin) continue;
        if (hides != null &&
            hides(b[i], b[i + 1], b[i + 2], b[i + 3], b[i + 4], b[i + 5])) {
          continue;
        }
      }
      return true;
    }
    return false;
  }
}
