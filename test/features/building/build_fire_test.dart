import 'package:alas_del_reino/features/building/domain/build_fire.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// El modo obra completo solo cerca de una fogata (`construccion_v3.md`
/// §7.1).
void main() {
  // Un lugar sobre el planeta (radio 12 500) y fogatas alrededor.
  final here = Vector3(0, 12500, 0);

  test('sin fogatas no hay modo obra', () {
    expect(BuildFire.nearest(const [], here), isNull);
  });

  test('el radio es una esfera de 40 u al centro de la fogata', () {
    expect(BuildFire.reach, 40);
    expect(BuildFire.nearest([here + Vector3(39.9, 0, 0)], here), isNotNull);
    expect(BuildFire.nearest([here + Vector3(40, 0, 0)], here), isNotNull);
    expect(BuildFire.nearest([here + Vector3(40.1, 0, 0)], here), isNull);
    // También para arriba y abajo (una fogata en un acantilado).
    expect(BuildFire.nearest([here + Vector3(0, 41, 0)], here), isNull);
    expect(BuildFire.nearest([here + Vector3(20, -20, 20)], here), isNotNull);
  });

  test('elige la fogata más cercana; prender otra habilita ahí', () {
    final far = here + Vector3(100, 0, 0);
    final near = here + Vector3(0, 0, 30);
    final closer = here + Vector3(10, 0, 0);
    expect(BuildFire.nearest([far], here), isNull);
    expect(BuildFire.nearest([far, near], here), near);
    expect(BuildFire.nearest([far, near, closer], here), closer);
    // Lejos de todo, una fogata nueva junto al viajero.
    final elsewhere = here + Vector3(500, 0, 0);
    expect(BuildFire.nearest([far, near], elsewhere), isNull);
    expect(BuildFire.nearest([far, near, elsewhere + Vector3(2, 0, 0)],
        elsewhere), isNotNull);
  });

  test('la cámara libre no sale de la esfera', () {
    final fire = here + Vector3(5, 0, 0);
    final inside = here + Vector3(10, 10, 0);
    expect(BuildFire.clampToSphere(fire, inside), inside);
    final out = fire + Vector3(0, 60, 80); // a 100 u
    final c = BuildFire.clampToSphere(fire, out);
    expect(c.distanceTo(fire), closeTo(40, 1e-2)); // float32 a 12 500 u
    // Sigue en la misma dirección desde la fogata.
    final dir = (c - fire)..normalize();
    expect(dir.dot((out - fire)..normalize()), closeTo(1, 1e-6));
  });
}
