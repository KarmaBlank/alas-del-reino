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
}
