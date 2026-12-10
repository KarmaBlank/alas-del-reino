import 'package:alas_del_reino/features/liquid/domain/float_sim.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// Agua de juguete: superficie a radio 101 y fondo a 100 mientras x <
/// [shore]; corriente [flow] (u/s) hacia +x.
class _Water implements FloatWater {
  _Water({this.shore = 1e9, this.flow = 0});
  double shore, flow;
  bool dry = false;

  @override
  double? surface(Vector3 d) => dry || d.x * 101 >= shore ? null : 101;

  @override
  double floor(Vector3 d) => 100;

  @override
  Vector3 current(Vector3 p) {
    if (flow == 0) return Vector3.zero();
    final up = p.normalized();
    final x = Vector3(1, 0, 0)..addScaled(up, -up.x);
    return x.normalized() * flow;
  }
}

Vector3 _at(double x) => Vector3(x, 0, 101).normalized() * 101;

void main() {
  test('la madera flota y la corriente la lleva', () {
    final w = _Water(flow: 1);
    final b = FloatBody(1, _at(0), floats: true);
    for (var k = 0; k < 30; k++) {
      expect(FloatRules.step(b, w), isTrue);
    }
    // 3 s a ~1 u/s (arranca despacio).
    expect(b.position.x, inInclusiveRange(1.8, 3.0));
    expect(b.position.length, closeTo(101 - FloatRules.draft, 1e-4));
  });

  test('en agua quieta no se va: solo se mece', () {
    final b = FloatBody(2, _at(0), floats: true)
      ..velocity = Vector3(0.5, 0, 0);
    final w = _Water();
    for (var k = 0; k < 40; k++) {
      FloatRules.step(b, w);
    }
    expect(b.velocity.length, lessThan(0.01));
    expect(b.position.x, lessThan(0.3));
    expect(FloatRules.bob(2, 0.3).abs(), lessThanOrEqualTo(FloatRules.bobHeight));
    expect(FloatRules.bob(2, 0.3), isNot(FloatRules.bob(3, 0.3)));
  });

  test('la piedra se hunde hasta el fondo y la corriente no la mueve', () {
    final w = _Water(flow: 1);
    final b = FloatBody(3, _at(0), floats: false);
    for (var k = 0; k < 60; k++) {
      FloatRules.step(b, w);
    }
    expect(b.resting, isTrue);
    expect(b.position.length, closeTo(100, 1e-6));
    expect(b.position.x, closeTo(0, 1e-9));
  });

  test('la orilla lo frena y sin agua vuelve a caer como suelto', () {
    final w = _Water(flow: 1.5, shore: 1);
    final b = FloatBody(4, _at(0), floats: true);
    for (var k = 0; k < 40; k++) {
      expect(FloatRules.step(b, w), isTrue);
    }
    expect(b.position.x, lessThan(1));
    w.dry = true;
    expect(FloatRules.step(b, w), isFalse);
  });

  test('qué flota y qué se hunde', () {
    for (final i in ['madera', 'palo', 'hoja', 'baya', 'pluma', 'flecha']) {
      expect(FloatRules.floats(i), isTrue, reason: i);
    }
    for (final i in ['piedra', 'pedernal', 'espada', 'hacha_piedra']) {
      expect(FloatRules.floats(i), isFalse, reason: i);
    }
  });

  test('determinista y se guarda', () {
    FloatBody run() {
      final b = FloatBody(5, _at(0), floats: true);
      final w = _Water(flow: 0.8);
      for (var k = 0; k < 25; k++) {
        FloatRules.step(b, w);
      }
      return b;
    }

    final a = run(), c = run();
    expect(a.position, c.position);
    final back = FloatBody.fromJson(a.toJson())!;
    expect(back.position, a.position);
    expect(back.velocity, a.velocity);
    expect(back.floats, isTrue);
  });
}
