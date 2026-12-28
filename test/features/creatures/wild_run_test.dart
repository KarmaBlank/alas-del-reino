import 'package:alas_del_reino/features/creatures/domain/hold_on.dart';
import 'package:alas_del_reino/features/creatures/domain/wild_run.dart';
import 'package:alas_del_reino/features/flight/domain/flight_input.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

const _r = 12500.0, _dt = 1 / 60;

/// Corre [run] a 6 u/s hacia donde diga; [each] mira cada cuadro.
Vector3 _go(
  WildRun run,
  double seconds, {
  bool Function(Vector3 pos, Vector3 h)? free,
  void Function(FlightInput out, Vector3 pos)? each,
}) {
  final pos = Vector3(0, _r, 0);
  for (var t = 0.0; t < seconds && !run.thrown; t += _dt) {
    final b = run.hold.buck;
    final out = run.step(
      _dt,
      FlightInput(turn: b?.x ?? 0, pitch: b?.y ?? 0),
      position: pos,
      forward: run.heading,
      free: (h) => free?.call(pos, h) ?? true,
    );
    pos.add(out.walk! * (6 * _dt));
    pos.scale(_r / pos.length);
    each?.call(out, pos);
  }
  return pos;
}

WildRun _run({int seed = 4, bool swims = false, double? takeOffAt}) => WildRun(
  hold: HoldOn(seed: seed, difficulty: 1),
  position: Vector3(0, _r, 0),
  forward: Vector3(1, 0, 0),
  swims: swims,
  takeOffAt: takeOffAt,
  seed: seed,
);

void main() {
  test('corre sola y no se aleja mucho de donde empezó', () {
    for (var s = 0; s < 20; s++) {
      final run = _run(seed: s);
      final home = run.home.clone();
      var most = 0.0, moved = 0.0;
      var last = home.clone();
      _go(run, 40, each: (_, p) {
        final d = p.distanceTo(home);
        if (d > most) most = d;
        moved += p.distanceTo(last);
        last = p.clone();
      });
      expect(most, lessThan(WildRun.range + 20), reason: '$s');
      expect(moved, greaterThan(30));
    }
  });

  test('no se mete al agua: dobla hacia el lado libre', () {
    for (var s = 0; s < 20; s++) {
      final run = _run(seed: s);
      var most = 0.0;
      // Agua desde x = 12: mira 5 u adelante.
      _go(run, 15, free: (p, h) => p.x + h.x * WildRun.ahead < 12,
          each: (_, p) {
        if (p.x > most) most = p.x;
      });
      expect(most, lessThan(13), reason: '$s');
    }
  });

  test('gira hacia el lado del tirón', () {
    final run = _run();
    Vector3? before;
    var seen = 0;
    _go(run, 20, each: (out, pos) {
      final b = run.hold.phase == BuckPhase.pull ? run.hold.buck : null;
      final from = before;
      before = run.heading.clone();
      if (b == null || b == Buck.stop || from == null) return;
      if (pos.distanceTo(run.home) > WildRun.range) return;
      final right = pos.normalized().cross(from).dot(run.heading);
      expect(right * b.x, greaterThan(0));
      seen++;
    });
    expect(seen, greaterThan(20));
  });

  test('la de agua se hunde; la de tierra corcovea', () {
    for (final swims in [true, false]) {
      final run = _run(swims: swims);
      var down = 0, hop = 0;
      _go(run, 15, each: (out, _) {
        if (out.descend) down++;
        if (out.action) hop++;
      });
      expect(down > 0, swims);
      expect(hop > 0, !swims);
    }
  });

  test('sin agarre en el aire, baja antes de tirarte', () {
    final run = _run(takeOffAt: 0)..hold.grip = 0;
    FlightInput go(bool airborne) => run.step(
      _dt,
      const FlightInput(),
      position: Vector3(0, _r + 20, 0),
      forward: Vector3(1, 0, 0),
      free: (_) => true,
      altitude: 20,
      airborne: airborne,
    );
    expect(go(true).pitch, lessThan(0));
    expect(run.thrown, isFalse);
    go(false);
    expect(run.thrown, isTrue);
  });
}
