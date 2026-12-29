import 'dart:math' as math;

import 'package:alas_del_reino/features/planet/domain/view_cone.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

void main() {
  final eye = Vector3(0, 12500, 0);

  test('atrás no se ve; adelante, al borde y encima sí', () {
    final v = ViewCone(eye, Vector3(0, 0, -1), 0.9);
    expect(v.hides(eye + Vector3(0, 0, 10), 0.5), isTrue);
    expect(v.hides(eye + Vector3(0, 0, -10), 0.5), isFalse);
    expect(v.hides(eye + Vector3(0.2, 0, 0.3), 0.5), isFalse);
    // Una grande de costado asoma aunque su centro quede fuera.
    final side = eye + Vector3(10, 0, 0);
    expect(v.hides(side, 0.3), isTrue);
    expect(v.hides(side, 6), isFalse);
  });

  test('mirando al agua, lo que se refleja cuenta como visto', () {
    // Mira 60° hacia abajo: lo de arriba adelante sale en el reflejo.
    final f = Vector3(0, -math.sin(1.05), -math.cos(1.05));
    final v = ViewCone(eye, f, 0.5);
    expect(v.hides(eye + Vector3(0, 9, -5), 0.3), isFalse);
    expect(v.hides(eye + Vector3(0, 9, 5), 0.3), isTrue);
  });

  test('nada dentro de la pantalla se da por escondido', () {
    final rnd = math.Random(4);
    for (var i = 0; i < 4000; i++) {
      Vector3 dir() => Vector3(rnd.nextDouble() - 0.5, rnd.nextDouble() - 0.5,
          rnd.nextDouble() - 0.5)..normalize();
      final f = dir(), half = 0.3 + rnd.nextDouble() * 0.8;
      final v = ViewCone(eye, f, half);
      final c = eye + dir() * (rnd.nextDouble() * 40);
      final r = rnd.nextDouble() * 3;
      final p = c + dir() * (r * rnd.nextDouble());
      final to = p - eye;
      if (to.length < 1e-6) continue;
      if (to.normalized().dot(f) > math.cos(half)) {
        expect(v.hides(c, r), isFalse);
      }
    }
  });
}
