import 'dart:math' as math;
import 'dart:typed_data';

import 'package:alas_del_reino/features/planet/data/ocean_builder.dart';
import 'package:alas_del_reino/features/planet/domain/water_sight.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// `rendimiento.md` §10.13: el reflejo solo se dibuja si puede verse agua,
/// y nunca se apaga con agua a la vista.
void main() {
  const radius = 12500.0, segments = 128;
  final cap = buildOceanCap(radius: radius, rings: 220).positions;
  final n = cap.length ~/ 3;
  // El casquete en su lugar: el polo en (0, radio, 0).
  final frame = (Matrix4.identity()..setTranslationRaw(0, radius, 0)).storage;

  WaterSight sight(bool Function(double x, double z) wet, {double swell = 0}) =>
      WaterSight.of(
        positions: cap,
        seabed: Float32List.fromList([
          for (var i = 0; i < n; i++)
            wet(cap[i * 3], cap[i * 3 + 2]) ? 5 : -5,
        ]),
        swell: Float32List(n)..fillRange(0, n, swell),
        frame: frame,
        radius: radius,
        segments: segments,
      );

  final eye = Vector3(0, radius + 3, 0);
  const half = 0.9;

  test('sin agua, o con el agua a la espalda, no se ve', () {
    expect(sight((_, _) => false).sees(eye, Vector3(1, 0, 0), half, 600),
        isFalse);
    final lake = sight((x, z) => x > 80 && x < 200 && z.abs() < 60);
    expect(lake.sees(eye, Vector3(1, 0, 0), half, 600), isTrue);
    expect(lake.sees(eye, Vector3(-1, 0, 0), half, 600), isFalse);
  });

  test('tapada no se ve; más allá del horizonte tampoco', () {
    final lake = sight((x, z) => x > 80 && x < 200 && z.abs() < 60);
    expect(
        lake.sees(eye, Vector3(1, 0, 0), half, 600,
            hides: (_, _, _, _, _, _) => true),
        isFalse);
    expect(lake.sees(eye, Vector3(1, 0, 0), half, 60), isFalse);
  });

  test('ningún punto de agua en la vista queda sin contar', () {
    final r = math.Random(9);
    for (var t = 0; t < 40; t++) {
      final cx = (r.nextDouble() - .5) * 500, cz = (r.nextDouble() - .5) * 500;
      final size = 2 + r.nextDouble() * 60;
      bool wet(double x, double z) =>
          (x - cx) * (x - cx) + (z - cz) * (z - cz) < size * size;
      final s = sight(wet);
      final a = r.nextDouble() * 2 * math.pi;
      final forward = Vector3(math.cos(a), -0.1, math.sin(a))..normalize();
      var seen = false;
      for (var i = 0; i < n && !seen; i++) {
        final x = cap[i * 3], z = cap[i * 3 + 2];
        if (!wet(x, z) || x * x + z * z > 590 * 590) continue;
        final p = Vector3(x, cap[i * 3 + 1] + radius, z) - eye;
        if (math.acos((p.normalized().dot(forward)).clamp(-1.0, 1.0)) <
            half) {
          seen = true;
        }
      }
      if (seen) expect(s.sees(eye, forward, half, 600), isTrue);
    }
  });

  test('cuesta poco', () {
    final s = sight((_, _) => true);
    final sw = Stopwatch()..start();
    for (var i = 0; i < 2000; i++) {
      s.sees(eye, Vector3(1, 0, 0), half, 900,
          hides: (_, _, _, _, _, _) => true);
    }
    // ignore: avoid_print
    print('${s.count} bloques, ${(sw.elapsedMicroseconds / 2000).toStringAsFixed(1)} µs');
    expect(sw.elapsedMicroseconds / 2000, lessThan(300));
  });
}
