import 'dart:math' as math;

import 'package:alas_del_reino/features/flight/domain/camera_clearance.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

void main() {
  group('Cámara de 3.ª contra rocas (primera_persona.md §3.1)', () {
    final pivot = Vector3.zero(), eye = Vector3(0, 0, -4);

    test('nada tapa: el brazo entero', () {
      expect(CameraClearance.reach(pivot, eye, (_) => false), 1);
    });

    test('una roca a 2 u: la cámara queda antes de la roca', () {
      final k = CameraClearance.reach(pivot, eye, (p) => p.z < -2);
      expect(k * 4, lessThan(2));
      expect(k * 4, greaterThan(1));
    });

    test('tapado desde el principio: pegada al viajero', () {
      expect(CameraClearance.reach(pivot, eye, (_) => true), 0);
    });
  });

  group('Cámara en un hoyo: sin temblor (primera_persona.md §3.1)', () {
    // El viajero en el fondo de un hoyo: detrás, la pared (todo lo que
    // está a más de 0,9 u hacia atrás y bajo 0,8 u de alto está tapado).
    final pivot = Vector3(0, 0.3, 0), desired = Vector3(0, 1.4, -3.2);
    bool wall(Vector3 p) => p.z < -0.9 && p.y < 0.8 + (-p.z - 0.9) * 0.6;

    /// Sigue a la cámara [frames] cuadros a 60 Hz y devuelve las
    /// posiciones que se vieron.
    List<Vector3> run({required bool fixed, int frames = 240}) {
      Vector3? stored;
      var k = 1.0;
      final shown = <Vector3>[];
      const dt = 1 / 60;
      for (var f = 0; f < frames; f++) {
        final t = 1 - math.exp(-8 * dt);
        final eye =
            stored == null ? desired.clone() : stored + (desired - stored) * t;
        if (fixed) {
          stored = eye.clone();
          k = CameraClearance.follow(
              k, CameraClearance.reachFine(pivot, eye, wall), dt);
          shown.add(pivot + (eye - pivot) * k);
        } else {
          // Como era: el ojo recortado se guardaba.
          final kk = CameraClearance.reach(pivot, eye, wall);
          if (kk < 1) eye.setFrom(pivot + (eye - pivot) * kk);
          stored = eye;
          shown.add(eye.clone());
        }
      }
      return shown;
    }

    double wobble(List<Vector3> shown) {
      var most = 0.0;
      for (var i = shown.length - 60; i < shown.length; i++) {
        most = math.max(most, shown[i].distanceTo(shown[i - 1]));
      }
      return most;
    }

    test('antes temblaba: el ojo saltaba cuadro a cuadro', () {
      expect(wobble(run(fixed: false)), greaterThan(0.05));
    });

    test('ahora queda quieta y fuera de la pared', () {
      final shown = run(fixed: true);
      expect(wobble(shown), lessThan(1e-4));
      expect(wall(shown.last), isFalse);
    });
  });

  group('Bajo el suelo: se acerca antes de subir (pesca_y_cocina.md §4.2.12)',
      () {
    final pivot = Vector3(0, 1, 0), eye = Vector3(0, 0.5, -4);

    test('al pie de un barranco: queda en la línea de vista, cerca', () {
      // El barranco empieza a 2 u detrás y sube a 3 u de alto.
      bool above(Vector3 p) => p.y >= (p.z < -2 ? 3.0 : 0.0) + 0.25;
      final c = CameraClearance.pullIn(pivot, eye, above);
      expect(c, isNotNull);
      expect(c!.z, greaterThanOrEqualTo(-2));
      // Sigue en la línea de vista: no sube a la cima (3 u).
      expect(c.y, lessThan(1.1));
    });

    test('sin lugar en el brazo: null (se sube como antes)', () {
      expect(CameraClearance.pullIn(pivot, eye, (_) => false), isNull);
    });

    test('el primer punto libre desde lejos', () {
      final c = CameraClearance.pullIn(pivot, eye, (_) => true)!;
      expect((c - (pivot + (eye - pivot) * 0.85)).length, lessThan(1e-9));
    });
  });
}
