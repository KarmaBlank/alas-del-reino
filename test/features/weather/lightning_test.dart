import 'package:alas_del_reino/features/weather/domain/lightning.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

void main() {
  const sea = 12500.0;
  final viewer = Vector3(0, sea + 10, 0);

  List<LightningStrike> collect(LightningField f, double seconds) {
    final out = <LightningStrike>[];
    for (var n = 0; n < seconds / f.slot; n++) {
      out.addAll(f.strikesInSlot(n, viewer, sea));
    }
    return out;
  }

  test('sin tormenta no hay rayos', () {
    final f = LightningField((p, t) => 0.5);
    expect(collect(f, 600), isEmpty);
  });

  test('en plena tormenta, un rayo cada pocos segundos', () {
    final f = LightningField((p, t) => 1);
    final s = collect(f, 600);
    // Entre uno cada 3 s y uno cada 20 s.
    expect(s.length, inInclusiveRange(30, 200));
    for (final x in s) {
      expect(x.ground.length, closeTo(sea, 0.01));
      expect((x.ground - viewer).length, lessThanOrEqualTo(LightningField.reach + 20));
    }
  });

  test('deterministas: dos jugadores ven el mismo rayo', () {
    final a = LightningField((p, t) => 1), b = LightningField((p, t) => 1);
    expect(a.strikesInSlot(17, viewer, sea), b.strikesInSlot(17, viewer, sea));
  });

  test('el trueno llega después, más tarde cuanto más lejos', () {
    expect(LightningField.thunderDelay(1500), closeTo(10, 1e-9));
    expect(LightningField.thunderLoudness(100),
        greaterThan(LightningField.thunderLoudness(2000)));
  });

  test('la agenda destella al caer y entrega el trueno con retraso', () {
    final sched = LightningSchedule(LightningField((p, t) => 1), sea);
    var flashes = 0, thunders = 0;
    var t = 0.0;
    const dt = 1 / 30;
    for (var k = 0; k < 30 * 120; k++) {
      final started = sched.update(viewer, t, t + dt);
      t += dt;
      if (started.isNotEmpty) flashes += started.length;
      thunders += sched.takeThunder().length;
    }
    expect(flashes, greaterThan(3));
    // Los que cayeron en los últimos ~19 s aún no se oyen.
    expect(thunders, inInclusiveRange(1, flashes));
  });

  test('un aviso cercano alumbra fuerte', () {
    final sched = LightningSchedule(LightningField((p, t) => 0), sea);
    sched.addLocal(LightningStrike(
        ground: viewer.normalized() * sea, time: 5, seed: 1, warning: true));
    expect(sched.flash(viewer, 5.02), greaterThan(0.6));
    expect(sched.flash(viewer, 5 + LightningField.flashTime + 0.1), 0);
  });

  group('peligro en la tormenta', () {
    test('en el suelo nunca pasa nada', () {
      final h = StormHazard();
      for (var k = 0; k < 6000; k++) {
        expect(
            h.step(0.05, altitude: 5, cloudBase: 32, storm: 1), StormEvent.none);
      }
    });

    test('sobre las nubes: dos avisos y después el golpe', () {
      final h = StormHazard();
      final events = <(double, StormEvent)>[];
      for (var k = 0; k < 400; k++) {
        final e = h.step(0.05, altitude: 60, cloudBase: 32, storm: 1);
        if (e != StormEvent.none) events.add((k * 0.05, e));
      }
      expect(events.map((e) => e.$2).take(3).toList(),
          [StormEvent.warning, StormEvent.warning, StormEvent.hit]);
      expect(events[2].$1, closeTo(StormHazard.hitAt, 0.1));
    });

    test('bajar tras el aviso evita el golpe', () {
      final h = StormHazard();
      for (var k = 0; k < 140; k++) {
        h.step(0.05, altitude: 60, cloudBase: 32, storm: 1); // 7 s
      }
      for (var k = 0; k < 200; k++) {
        expect(h.step(0.05, altitude: 10, cloudBase: 32, storm: 1),
            StormEvent.none);
      }
      expect(h.exposed, 0);
    });
  });
}
