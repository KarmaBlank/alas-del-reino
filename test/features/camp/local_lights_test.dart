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

  test('el límite sube con la calidad y al bajarlo sobran con fundido', () {
    final p = LocalLightPicker()..limit = LocalLightPicker.maxLights;
    void frame() {
      for (var i = 0; i < 20; i++) {
        p.submit('luz$i', at(2.0 + i));
      }
      p.step(0.1, cam);
    }

    for (var k = 0; k < 8; k++) {
      frame();
    }
    expect(p.slots.length, LocalLightPicker.maxLights);
    p.limit = 4;
    frame();
    // Las que sobran no se cortan: bajan.
    expect(p.slots.length, LocalLightPicker.maxLights);
    expect(p.slots.where((s) => s.fade < 1).length,
        LocalLightPicker.maxLights - 4);
    for (var k = 0; k < 8; k++) {
      frame();
    }
    expect(p.slots.length, 4);
    expect(p.slots.map((s) => s.key).toSet(),
        {'luz0', 'luz1', 'luz2', 'luz3'});
  });

  test('lo que parpadea elige por su peso parejo, no por el destello', () {
    final p = LocalLightPicker()..limit = 1;
    for (var k = 0; k < 10; k++) {
      // La luciérnaga, cerca pero apagada este cuadro; la fogata, lejos.
      p.ask('luciérnaga')
        ..position.setValues(1, 0, 0)
        ..range = 3
        ..intensity = k.isEven ? 0.05 : 2
        ..weight = 1;
      p.ask('fogata')
        ..position.setValues(5, 0, 0)
        ..range = 8
        ..intensity = 7;
      p.step(0.1, cam);
    }
    expect(p.slots.single.key, 'luciérnaga');
  });

  test('la luz pedida con peso 0 no ocupa lugar', () {
    final p = LocalLightPicker();
    p.submit('apagada', at(1, intensity: 0));
    p.step(0.1, cam);
    expect(p.slots, isEmpty);
  });
}
