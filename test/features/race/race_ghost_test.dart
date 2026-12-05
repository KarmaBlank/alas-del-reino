import 'package:alas_del_reino/features/race/domain/race.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

void main() {
  test('el fantasma graba cada 0,1 s e interpola', () {
    final g = RaceGhost();
    expect(g.sample(0), isNull);
    for (var t = 0.0; t <= 1.0001; t += 0.05) {
      g.record(t, Vector3(t * 10, 0, 0), Vector3(1, 0, 0));
    }
    expect(g.duration, closeTo(1.0, 0.11));
    final s = g.sample(0.45)!;
    expect(s.at.x, closeTo(4.5, 0.6));
    expect(s.forward.length, closeTo(1, 1e-6));
    // Fuera del rango se queda en los extremos.
    expect(g.sample(-1)!.at.x, closeTo(0, 1e-6));
    expect(g.sample(99)!.at.x, closeTo(g.sample(g.duration)!.at.x, 1e-6));
  });

  test('un cuadro largo no deja huecos', () {
    final g = RaceGhost()..record(0, Vector3.zero(), Vector3(0, 0, 1));
    g.record(0.55, Vector3(5, 0, 0), Vector3(0, 0, 1));
    expect(g.duration, closeTo(0.5, 1e-9));
  });
}
