import 'package:alas_del_reino/features/camp/domain/local_lights.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

LocalLightRequest at(double x, {double intensity = 1}) =>
    LocalLightRequest(Vector3(x, 0, 0), 6, Vector3(1, 0.6, 0.3), intensity);

void main() {
  final cam = Vector3.zero();

  test('entra con fundido de 0,5 s, no de golpe', () {
    final p = LocalLightPicker();
    p.submit('antorcha', at(1));
    p.step(0.1, cam);
    expect(p.slots.single.fade, 0);
    for (var i = 0; i < 3; i++) {
      p.submit('antorcha', at(1));
      p.step(0.1, cam);
    }
    expect(p.slots.single.fade, closeTo(0.6, 1e-9));
    for (var i = 0; i < 5; i++) {
      p.submit('antorcha', at(1));
      p.step(0.1, cam);
    }
    expect(p.slots.single.fade, 1);
  });

  test('al dejar de pedirse se apaga con fundido y libera el lugar', () {
    final p = LocalLightPicker();
    for (var i = 0; i < 10; i++) {
      p.submit('antorcha', at(1));
      p.step(0.1, cam);
    }
    p.step(0.25, cam);
    expect(p.slots.single.fade, closeTo(0.5, 1e-9));
    expect(p.slots.single.light.position.x, 1); // sigue en su lugar
    p.step(0.3, cam);
    expect(p.slots, isEmpty);
  });

  test('como máximo 4: las de mayor intensidad / distancia²', () {
    final p = LocalLightPicker();
    for (var k = 0; k < 3; k++) {
      for (var i = 0; i < 6; i++) {
        p.submit('lejos$i', at(10.0 + i));
      }
      p.submit('cerca', at(2));
      p.submit('fuerte', at(12, intensity: 50));
      p.step(0.1, cam);
    }
    final keys = p.slots.map((s) => s.key).toSet();
    expect(p.slots.length, lessThanOrEqualTo(LocalLightPicker.maxLights));
    expect(keys, containsAll(['cerca', 'fuerte']));
    expect(keys, isNot(contains('lejos5')));
  });
}
