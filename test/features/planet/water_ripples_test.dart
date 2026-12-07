import 'package:alas_del_reino/features/planet/domain/water_ripples.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

void main() {
  final sea = Vector3(0, 12500, 0);
  Vector3 surface(Vector3 p) => p.normalized() * 12500;

  test('un toque hace un anillo que se abre y se apaga', () {
    final r = WaterRipples()..advance(10);
    r.touch(sea, 1);
    expect(r.active, hasLength(1));
    // Al segundo, la onda está a ~1,1 u del centro, no en el centro.
    double peak(double t) {
      var best = 0.0;
      for (var x = 0.0; x < 3; x += 0.02) {
        best = best > r.height(sea + Vector3(x, 0, 0), t).abs()
            ? best
            : r.height(sea + Vector3(x, 0, 0), t).abs();
      }
      return best;
    }

    expect(r.height(sea + Vector3(WaterRipples.speed, 0, 0), 11).abs(),
        greaterThan(r.height(sea + Vector3(0.1, 0, 0), 11).abs()));
    expect(peak(10.5), greaterThan(peak(12)));
    r.advance(10 + WaterRipples.life + 0.1);
    expect(r.active, isEmpty);
  });

  test('tocar en cada cuadro el mismo punto no llena la lista', () {
    final r = WaterRipples();
    for (var k = 0; k < 4; k++) {
      r.advance(k / 60);
      r.touch(sea, 0.5);
    }
    expect(r.active, hasLength(1));
  });

  test('llena, reemplaza al más apagado y no pasa del tope', () {
    final r = WaterRipples();
    for (var k = 0; k < 60; k++) {
      r.advance(k * 0.05);
      r.touch(sea + Vector3(k.toDouble(), 0, 0), 0.5);
    }
    expect(r.active.length, WaterRipples.capacity);
    // El más nuevo está.
    expect(r.active.any((x) => x.center.x == 59), isTrue);
  });

  test('para el shader: vacíos con edad −1 y gotas con +2', () {
    final r = WaterRipples()..advance(1);
    r.touch(sea, 0.4, splash: true);
    final rings = List.generate(WaterRipples.capacity, (_) => Vector4.zero());
    final str = List<double>.filled(WaterRipples.capacity, 0);
    r.pack(1.5, rings, str);
    expect(rings[0].w, closeTo(0.5, 1e-9));
    expect(str[0], closeTo(2.4, 1e-9));
    expect(rings[1].w, -1);
  });

  group('estela', () {
    test('nadar deja una fila de toques (la V)', () {
      final r = WaterRipples();
      final e = WakeEmitter();
      var p = sea.clone();
      for (var k = 0; k < 120; k++) {
        r.advance(k / 60);
        p = p + Vector3(0.05, 0, 0); // 3 u/s
        e.step(1 / 60, p, -0.1, true, r, surface: surface);
      }
      expect(r.active.length, greaterThan(5));
      expect(r.active.every((x) => !x.splash), isTrue);
    });

    test('caer al agua salpica con gotas', () {
      final r = WaterRipples();
      final e = WakeEmitter();
      e.step(1 / 60, sea + Vector3(0, 1, 0), 1, false, r, surface: surface);
      r.advance(1 / 60);
      e.step(1 / 60, sea + Vector3(0, 0.9, 0), -0.1, true, r,
          surface: surface);
      expect(r.active.single.splash, isTrue);
    });

    test('volando bajo y rápido, rocío; alto, nada', () {
      for (final (h, expectSome) in [(0.6, true), (8.0, false)]) {
        final r = WaterRipples();
        final e = WakeEmitter();
        var p = sea + Vector3(0, h, 0);
        for (var k = 0; k < 60; k++) {
          r.advance(k / 60);
          p = p + Vector3(0.3, 0, 0); // 18 u/s
          e.step(1 / 60, p, h, false, r, surface: surface, size: 2);
        }
        expect(r.active.isNotEmpty, expectSome, reason: 'alto $h');
        if (expectSome) expect(r.active.any((x) => x.splash), isTrue);
      }
    });
  });
}
