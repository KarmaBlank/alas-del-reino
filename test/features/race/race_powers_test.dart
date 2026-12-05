import 'package:alas_del_reino/features/race/domain/race.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

void main() {
  test('una fila de tres plumas entre cada par de aros', () {
    final c = RaceCourse.around(
      position: Vector3(0, 2500, 0),
      forward: Vector3(0, 0, 1),
      groundRadius: (_) => 2500,
    );
    final f = RacePowers.feathersOf(c);
    expect(f.length, (c.rings.length - 1) * 3);
    for (var i = 0; i < c.rings.length - 1; i++) {
      final mid = (c.rings[i].center + c.rings[i + 1].center) * 0.5;
      expect(f[i * 3 + 1].distanceTo(mid), closeTo(0, 0.01));
      expect(f[i * 3].distanceTo(mid), closeTo(RacePowers.featherGap, 0.01));
      expect(f[i * 3 + 2].distanceTo(mid), closeTo(RacePowers.featherGap, 0.01));
    }
  });

  test('el primero saca más escudos y el último más impulsos', () {
    int count(int place, RacePower p) {
      var n = 0;
      for (var k = 0; k < 1000; k++) {
        if (RacePowers.draw(place: place, racers: 4, roll: k / 1000) == p) {
          n++;
        }
      }
      return n;
    }

    expect(count(1, RacePower.shield), greaterThan(count(4, RacePower.shield)));
    expect(count(4, RacePower.tailwind),
        greaterThan(count(1, RacePower.tailwind)));
    // Todos los poderes pueden salir.
    final seen = {
      for (var k = 0; k < 1000; k++)
        RacePowers.draw(place: 2, racers: 3, roll: k / 1000),
    };
    expect(seen, RacePower.values.toSet());
  });

  test('ráfaga solo adelante; aletazo solo pegado; empujón de lado', () {
    final me = Vector3(0, 2500, 0), f = Vector3(0, 0, 1);
    final others = [
      (1, Vector3(0, 2500, 20)),
      (2, Vector3(0, 2500, -10)),
      (3, Vector3(3, 2500, 0)),
    ];
    expect(RacePowers.gustTarget(me, f, others), 1);
    expect(RacePowers.gustTarget(me, f, [(2, Vector3(0, 2500, -10))]), isNull);
    expect(RacePowers.slapTarget(me, others), 3);
    final push = RacePowers.pushDirection(me, Vector3(3, 2500, 0));
    expect(push.x, closeTo(1, 1e-6));
    expect(push.y.abs(), lessThan(0.01));
  });

  test('a toda velocidad igual tomas la pluma que cruzaste', () {
    final at = Vector3(0, 0, 10);
    // Un cuadro que salta de antes a después de la pluma.
    expect(RacePowers.passes(at, Vector3(0, 0, 0), Vector3(0, 0, 20)), isTrue);
    expect(RacePowers.passes(at, Vector3(10, 0, 0), Vector3(10, 0, 20)),
        isFalse);
  });
}
