import 'package:alas_del_reino/features/resources/domain/falling_log.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// `recursos.md` §5.15: los troncos caídos y la leña atajan el cuerpo del
/// viajero y se dejan empujar un poco al caminar contra ellos.
void main() {
  const r = 1000.0, body = 0.15, dt = 1 / 120;

  /// Suelo liso del planeta de prueba, sin obstáculos.
  final ground = _Flat(r);

  // Un trozo de leña (0,9 × 0,3, como el del juego) acostado a lo largo
  // de x, apoyado en el suelo.
  FallingLog firewood() => FallingLog.lying(
    center: Vector3(0, r + 0.3, 0),
    axis: Vector3(1, 0, 0),
    length: 0.9,
    radius: 0.3,
    asleep: true,
  );

  // Un tronco entero (2,9 × 0,36, medido en el juego).
  FallingLog trunk() => FallingLog.lying(
    center: Vector3(0, r + 0.36, 0),
    axis: Vector3(1, 0, 0),
    length: 3,
    radius: 0.36,
    asleep: true,
  );

  test('el cuerpo no lo atraviesa: lo saca por el costado', () {
    final w = firewood();
    // El cuerpo metido 0,1 u en el tronco, de costado (z).
    final p = Vector3(0.1, r + 0.12, 0.14);
    final push = FallingLog.capsulePush(
      p,
      body,
      w.center,
      w.axis,
      w.length,
      w.radius,
    )!;
    final out = p + push;
    final again = FallingLog.capsulePush(
      out,
      body,
      w.center,
      w.axis,
      w.length,
      w.radius,
    );
    expect(
      again == null || again.length < 1e-6,
      isTrue,
      reason: 'después del empuje ya no lo toca',
    );
    expect(push.z, greaterThan(0), reason: 'hacia el lado del cuerpo');
    // Lejos o más allá de la punta, nada.
    expect(
      FallingLog.capsulePush(
        Vector3(0, r + 0.12, 0.5),
        body,
        w.center,
        w.axis,
        w.length,
        w.radius,
      ),
      isNull,
    );
    expect(
      FallingLog.capsulePush(
        Vector3(1.0, r + 0.12, 0),
        body,
        w.center,
        w.axis,
        w.length,
        w.radius,
      ),
      isNull,
    );
  });

  /// El cuerpo camina a 1,8 u/s hacia −z contra el tronco durante [secs]:
  /// cuánto se mueve el tronco.
  double walkInto(FallingLog log, double secs) {
    final start = log.center.clone();
    final body0 = Vector3(0, r + 0.12, log.radius + body);
    final vel = Vector3(0, 0, -1.8);
    for (var i = 0; i < secs / dt; i++) {
      // El cuerpo se queda pegado al tronco (lo ataja) y sigue empujando.
      final c = log.center;
      final at = Vector3(c.x, c.y, c.z);
      final n = (body0 - at)..y = 0;
      if (n.length2 > 1e-10) {
        n.normalize();
        body0.setFrom(
          at + n * (log.radius + body)
            ..y = r + 0.12,
        );
        log.shove(at, n, vel);
      }
      log.step(dt, ground);
    }
    return (log.center - start).length;
  }

  test('la leña se empuja caminando contra ella', () {
    final moved = walkInto(firewood(), 1);
    expect(moved, greaterThan(0.3));
    expect(moved, lessThan(1.8), reason: 'un poco: más lento que el paso');
  });

  test('un tronco entero se mueve poco, mucho menos que la leña', () {
    final moved = walkInto(trunk(), 1);
    expect(moved, lessThan(0.3));
    expect(moved, lessThan(walkInto(firewood(), 1) / 2));
  });

  test('si el cuerpo va para otro lado no lo empuja ni lo despierta', () {
    final w = firewood();
    w.shove(w.center.clone(), Vector3(0, 0, 1), Vector3(0, 0, 1.8));
    expect(w.asleep, isTrue);
    expect(w.velocity.length, 0);
  });

  test('empujado, se vuelve a dormir quieto en el suelo', () {
    final w = firewood();
    walkInto(w, 0.5);
    // De costado rueda: el giro se apaga en unos segundos.
    for (var i = 0; i < 10 * 120 && !w.asleep; i++) {
      w.step(dt, ground);
    }
    expect(w.asleep, isTrue);
    expect(w.center.length - r, closeTo(0.3, 0.03));
  });
}

class _Flat implements LogGround {
  _Flat(this.r);
  final double r;
  @override
  double surfaceRadius(Vector3 d) => r;
  @override
  Vector3? obstaclePush(Vector3 p, double radius) => null;
}
