import 'package:alas_del_reino/features/race/domain/race.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

void main() {
  // Planeta liso de radio 2500.
  double ground(Vector3 dir) => 2500;
  final start = Vector3(0, 2500, 0);
  final forward = Vector3(0, 0, 1);

  RaceCourse course() => RaceCourse.around(
      position: start, forward: forward, groundRadius: ground);

  test('el circuito es el mismo con los mismos datos y queda en el aire',
      () {
    final a = course(), b = course();
    expect(a.rings.length, RaceCourse.ringCount);
    for (var i = 0; i < a.rings.length; i++) {
      expect(a.rings[i].center, b.rings[i].center);
      final h = a.rings[i].center.length - 2500;
      expect(h, inInclusiveRange(11.9, 24.1));
    }
    // Aros bien separados (~150 u, pedido del dueño).
    for (var i = 1; i < a.rings.length; i++) {
      expect(a.rings[i].center.distanceTo(a.rings[i - 1].center),
          greaterThan(100));
    }
    // El primer aro queda adelante de la salida (no de costado).
    final toFirst = (a.rings[0].center - a.start)..normalize();
    expect(toFirst.dot(forward), greaterThan(0.5));
    // La meta vuelve a la salida.
    expect(a.rings.last.center.distanceTo(a.start), lessThan(15));
  });

  test('pasar por dentro cuenta (en cualquier sentido); por fuera no', () {
    final c = course();
    final ring = c.rings[0];
    final p = RaceProgress(c);
    final before = ring.center - ring.normal * 2;
    final after = ring.center + ring.normal * 2;
    final side = ring.center.normalized() * 10;
    expect(p.advance(before + side, after + side, 1), isNull); // por fuera
    expect(p.advance(before, after, 3.5), 0);
    expect(p.next, 1);
    expect(p.splits, [3.5]);
  });

  test('saltarse un aro no cuenta el siguiente', () {
    final c = course();
    final p = RaceProgress(c);
    final r1 = c.rings[1];
    expect(p.advance(r1.center - r1.normal, r1.center + r1.normal, 2), isNull);
    expect(p.next, 0);
  });

  test('rebufo solo detrás y cerca; el último recibe más impulso', () {
    final me = Vector3.zero(), f = Vector3(0, 0, 1);
    expect(RaceRules.draft(me, f, [Vector3(0, 0, 5)]), greaterThan(1));
    expect(RaceRules.draft(me, f, [Vector3(0, 0, -5)]), 0);
    expect(RaceRules.draft(me, f, [Vector3(0, 0, 30)]), 0);
    expect(RaceRules.draft(me, f, [Vector3(5, 0, 1)]), 0);
    expect(RaceRules.boostFor(place: 3, racers: 3),
        greaterThan(RaceRules.boostFor(place: 1, racers: 3)));
    expect(RaceRules.boostFor(place: 1, racers: 1), RaceRules.ringBoost);
  });

  test('lugar, cuenta regresiva y formato del tiempo', () {
    expect(
        RaceRules.placeOf((next: 3, dist: 10),
            [(next: 3, dist: 5), (next: 2, dist: 1)]),
        2);
    expect(countdownLabel(4), isNull);
    expect(countdownLabel(2.5), '3');
    expect(countdownLabel(0.2), '1');
    expect(countdownLabel(-0.5), '¡Ya!');
    expect(countdownLabel(-2), isNull);
    expect(formatRaceTime(65.37), '1:05,3');
  });

  test('con nubes el circuito sube a la capa, la cruza y baja en picada', () {
    final c = RaceCourse.around(
      position: Vector3(0, 2500, 0),
      forward: Vector3(0, 0, 1),
      groundRadius: (_) => 2500,
      cloudRadius: 2585,
    );
    final h = [for (final r in c.rings) r.center.length - 2500];
    // Aros 3-4 y 7-8 en las nubes; 5-6 y la meta abajo.
    for (final i in [2, 3, 6, 7]) {
      expect(h[i], closeTo(85, 0.5));
    }
    for (final i in [4, 5, 9]) {
      expect(h[i], lessThan(25));
    }
    // De las nubes al aro 5 se bajan más de 60 u: la picada.
    expect(h[3] - h[4], greaterThan(60));
    expect(c.rings.last.center.distanceTo(c.start), lessThan(15));
  });

  test('al cortar, los que no llegaron quedan en el lugar que iban', () {
    final order = RaceRules.standings([
      (time: null, next: 6, dist: 40), // 0: iba en el aro 7, lejos
      (time: 92.5, next: 10, dist: 0), // 1: llegó segundo
      (time: null, next: 8, dist: 90), // 2: iba en el aro 9
      (time: 80.0, next: 10, dist: 0), // 3: llegó primero
      (time: null, next: 6, dist: 10), // 4: aro 7, más cerca que 0
    ]);
    expect(order, [3, 1, 2, 4, 0]);
    expect(RaceRules.cutoff, 20);
  });
}
