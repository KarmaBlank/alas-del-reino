import 'package:alas_del_reino/features/weather/domain/rain_box.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

void main() {
  test('la gota queda quieta en el mundo aunque la cámara se mueva', () {
    final box = RainBox(size: 7);
    final base = Vector3(2, 3, 0.5); // lejos del borde de la caja
    final cam = Vector3(12500, 10, -3);
    final a = box.dropAt(base, cam);
    // Un poco de cámara (sin salir de la caja): la gota no se mueve.
    final b = box.dropAt(base, cam + Vector3(0.6, -0.4, 0.3));
    expect((a - b).length, lessThan(1e-3));
  });

  test('la gota siempre se dibuja dentro de la caja alrededor de la cámara',
      () {
    final box = RainBox(size: 7);
    final up = Vector3(0, 1, 0);
    for (var k = 0; k < 500; k++) {
      box.update(1 / 60, up, Vector3(0.8, 0, 0.2), RainBox.rainFall);
      final cam = Vector3(12500 + k * 0.7, 3.0 * k, -k * 0.2);
      final p = box.dropAt(Vector3(1, 6, 3), cam);
      expect((p.x - cam.x).abs(), lessThanOrEqualTo(3.5 + 1e-6));
      expect((p.y - cam.y).abs(), lessThanOrEqualTo(3.5 + 1e-6));
      expect((p.z - cam.z).abs(), lessThanOrEqualTo(3.5 + 1e-6));
    }
  });

  test('las gotas caen hacia el centro del planeta', () {
    final box = RainBox(size: 7);
    final up = Vector3(1, 0, 0);
    final cam = Vector3(12500, 0, 0);
    final before = box.dropAt(Vector3(3, 3, 3), cam);
    box.update(0.1, up, Vector3.zero(), RainBox.rainFall);
    final after = box.dropAt(Vector3(3, 3, 3), cam);
    expect(after.x - before.x, closeTo(-0.32, 1e-3));
  });

  test('tras horas de juego no pierde precisión', () {
    final box = RainBox(size: 7);
    final up = Vector3(0, 1, 0);
    for (var k = 0; k < 100000; k++) {
      box.update(1 / 60, up, Vector3(1.3, 0, 0.4), RainBox.rainFall);
    }
    final s = box.shift(Vector3(12500, 0, 0));
    expect(s.x, inInclusiveRange(0, 7));
    expect(s.y, inInclusiveRange(0, 7));
  });
}
