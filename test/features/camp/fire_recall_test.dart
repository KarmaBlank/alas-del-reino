import 'package:alas_del_reino/features/camp/domain/fire_recall.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// Volver a la fogata (`volver_a_la_fogata.md`).
void main() {
  final here = Vector3(0, 12500, 0);
  const dt = 1 / 60;

  RecallEvent run(FireRecall r, double seconds,
      {Vector3? at, double health = 100}) {
    var last = RecallEvent.none;
    for (var t = 0.0; t < seconds; t += dt) {
      last = r.step(dt, at: at ?? here, health: health);
      if (last != RecallEvent.none) return last;
    }
    return last;
  }

  RecallStart begin(FireRecall r,
          {bool grounded = true, bool mounted = false}) =>
      r.start(at: here, health: 100, grounded: grounded, mounted: mounted);

  test('quieto 3 s, llega; después espera 4 min', () {
    final r = FireRecall();
    expect(r.ready, isTrue);
    expect(begin(r), RecallStart.ok);
    expect(run(r, 2.9), RecallEvent.none);
    expect(run(r, 0.2), RecallEvent.arrive);
    expect(r.cooldownLeft, FireRecall.cooldownSeconds);
    expect(begin(r), RecallStart.cooling);
    run(r, FireRecall.cooldownSeconds + 0.1);
    expect(r.ready, isTrue);
  });

  test('moverse la corta y no gasta la espera', () {
    final r = FireRecall()..start(at: here, health: 100, grounded: true, mounted: false);
    run(r, 1);
    final away = here + Vector3(0.5, 0, 0);
    expect(run(r, 0.1, at: away), RecallEvent.movedAway);
    expect(r.channeling, isFalse);
    expect(r.ready, isTrue);
  });

  test('un pequeño temblor (< 0,3 u) no la corta', () {
    final r = FireRecall()..start(at: here, health: 100, grounded: true, mounted: false);
    expect(run(r, 3.1, at: here + Vector3(0.1, 0, 0.1)), RecallEvent.arrive);
  });

  test('un golpe la corta; la vida que sube sola, no', () {
    final r = FireRecall()..start(at: here, health: 60, grounded: true, mounted: false);
    expect(run(r, 1, health: 70), RecallEvent.none);
    expect(run(r, 0.1, health: 55), RecallEvent.hurt);
    expect(r.ready, isTrue);
  });

  test('montado o en el aire no empieza', () {
    final r = FireRecall();
    expect(begin(r, mounted: true), RecallStart.mounted);
    expect(begin(r, grounded: false), RecallStart.notGrounded);
    expect(r.channeling, isFalse);
  });

  test('el velo de luz sube suave hasta el pico', () {
    final r = FireRecall()..start(at: here, health: 100, grounded: true, mounted: false);
    var last = 0.0;
    for (var i = 0; i < 170; i++) {
      r.step(dt, at: here, health: 100);
      expect(r.glow, greaterThanOrEqualTo(last));
      expect(r.glow - last, lessThan(0.02));
      last = r.glow;
    }
    expect(last, closeTo(FireRecall.glowPeak, 0.02));
  });

  test('textos en español e inglés', () {
    const es = FireRecallText('es'), en = FireRecallText('en');
    expect(es.prompt, 'P  Volver a la fogata');
    expect(en.prompt, 'P  Return to the campfire');
    expect(es.channeling(2.14), 'Volviendo a la fogata… 2,1 s');
    expect(es.cooling(200), 'Volver a la fogata: lista en 3:20');
    expect(en.cooling(65), 'Return to the campfire: ready in 1:05');
  });
}
