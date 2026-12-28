import 'package:alas_del_reino/features/creatures/domain/hold_on.dart';
import 'package:flutter_test/flutter_test.dart';

/// Juega la prueba a [fps]: [lean] recibe el estado y dice cómo te
/// inclinas. Devuelve cómo terminó y en cuántos segundos.
(HoldOn, double) _play(
  int seed,
  (double, double) Function(HoldOn h, double t) lean, {
  double difficulty = 0,
  double fps = 60,
}) {
  final h = HoldOn(seed: seed, difficulty: difficulty);
  var t = 0.0;
  while (h.result == HoldResult.going && t < 90) {
    final (x, y) = lean(h, t);
    h.step(1 / fps, x, y);
    t += 1 / fps;
  }
  return (h, t);
}

(double, double) _good(HoldOn h, double t) =>
    h.buck == null ? (0, 0) : (h.buck!.x, h.buck!.y);

/// Ve el aviso [delay] s tarde.
(double, double) Function(HoldOn, double) _late(double delay) {
  Buck? seen;
  var since = 0.0;
  return (h, t) {
    if (h.buck != seen) {
      seen = h.buck;
      since = t;
    }
    if (seen == null || t - since < delay) return (0, 0);
    return (seen!.x, seen!.y);
  };
}

void main() {
  const seeds = [1, 2, 3, 7, 42, 99, 1234, 6868];

  test('sin tocar nada, te tira', () {
    for (final d in [0.0, 0.5, 1.0]) {
      for (final s in seeds) {
        final (h, t) = _play(s, (_, _) => (0, 0), difficulty: d);
        expect(h.result, HoldResult.thrown, reason: '$s $d');
        expect(t, greaterThan(4));
      }
    }
  });

  test('aguantando bien llegas en el tiempo de la tabla', () {
    for (final d in [0.0, 0.5, 1.0]) {
      for (final s in seeds) {
        final (h, t) = _play(s, _good, difficulty: d);
        expect(h.result, HoldResult.tamed);
        expect(t, closeTo(9 + 6 * d, 0.1));
      }
    }
  });

  test('una sola tecla siempre, o todas a la vez, no alcanza', () {
    for (final s in seeds) {
      for (final lean in [(1.0, 0.0), (-1.0, 0.0), (0.0, -1.0), (1.0, -1.0)]) {
        final (h, _) = _play(s, (_, _) => lean);
        expect(h.result, HoldResult.thrown, reason: '$s $lean');
      }
    }
  });

  test('reaccionar tarde, pero dentro del aviso, alcanza', () {
    for (final s in seeds) {
      expect(_play(s, _late(0.35)).$1.result, HoldResult.tamed);
      expect(
        _play(s, _late(0.7), difficulty: 1).$1.result,
        HoldResult.tamed,
      );
    }
  });

  test('igual a 30 y a 144 FPS', () {
    for (final s in seeds) {
      final a = _play(s, _good, fps: 30), b = _play(s, _good, fps: 144);
      expect(a.$1.bucks, b.$1.bucks);
      expect(a.$2, closeTo(b.$2, 0.08));
    }
  });

  test('todo tirón avisa antes y nunca se repite seguido', () {
    final h = HoldOn(seed: 5);
    var phase = h.phase;
    Buck? last;
    for (var i = 0; i < 1200 && h.result == HoldResult.going; i++) {
      final (x, y) = _good(h, 0);
      h.step(1 / 60, x, y);
      if (h.phase == phase) continue;
      if (h.phase == BuckPhase.pull) expect(phase, BuckPhase.tell);
      if (h.phase == BuckPhase.tell) {
        expect(h.buck, isNot(last));
        last = h.buck;
      }
      phase = h.phase;
    }
  });

  test('la dificultad crece con el tamaño, lo rara y el vuelo', () {
    final small = HoldOn.difficultyOf(size: 0.8);
    expect(small, 0);
    expect(HoldOn.difficultyOf(size: 2), greaterThan(small));
    expect(HoldOn.difficultyOf(size: 2.5, picky: true, flies: true), 1);
  });
}
