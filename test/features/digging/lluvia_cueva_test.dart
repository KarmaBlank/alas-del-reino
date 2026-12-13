import 'package:alas_del_reino/features/building/domain/base_grid.dart';
import 'package:alas_del_reino/features/digging/presentation/dig_controller.dart';
import 'package:alas_del_reino/features/weather/domain/rain_shelter.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// En una caverna de ruido (sin nada picado) no llueve adentro
/// (`cuevas_v2.md` §6, `clima.md` §10.11).
void main() {
  const radius = 12500.0;
  final frame = BaseFrame(Vector3(radius, 0, 0), Vector3(1, 0, 0));
  Vector3 at(double x, double z, double h) => frame.toWorld(x, z, h);
  // El suelo natural, parejo a 0 u; la caverna, a 40 u bajo él.
  final ground = at(0, 0, 0).length;

  RainShelter shelterFor(Vector3 camera) {
    double? roof(Vector3 d) => DigController.rainRoofFor(
          hasOps: false,
          ground: ground,
          camera: camera.length,
          surface: () => fail('sin picado no se busca la superficie'),
        );
    return RainShelter()..build(camera, roof);
  }

  test('dentro de una caverna sin picar, sin gotas', () {
    final cam = at(0, 0, -40);
    final s = shelterFor(cam);
    // En la caja de gotas (±3,5 u alrededor de la cámara).
    for (final p in [at(0, 0, -41), at(3, -2, -39), at(-2.5, 3, -40.5)]) {
      expect(s.openAt(p), lessThan(0.01));
    }
  });

  test('al aire libre, el suelo natural no tapa', () {
    final cam = at(0, 0, 1.6);
    final s = shelterFor(cam);
    expect(s.openAt(at(2, 1, 0.5)), greaterThan(0.99));
    expect(
        DigController.rainRoofFor(
            hasOps: false, ground: ground, camera: ground - 1, surface: () => 0),
        isNull);
  });

  test('con lo picado, manda la superficie de arriba', () {
    expect(
        DigController.rainRoofFor(
            hasOps: true,
            ground: ground,
            camera: ground + 5,
            surface: () => ground - 3),
        ground - 3);
  });
}
