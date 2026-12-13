import 'package:alas_del_reino/features/flight/domain/flight_input.dart';
import 'package:alas_del_reino/features/flight/domain/flight_physics.dart';
import 'package:alas_del_reino/features/flight/domain/flight_state.dart';
import 'package:alas_del_reino/features/flight/domain/flight_world.dart';
import 'package:alas_del_reino/features/player/domain/health.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

const _r = 500.0;

/// Llano en todo el planeta; con [water], todo es agua honda.
class _Plain implements FlightWorld {
  _Plain({this.water = false});
  final bool water;

  @override
  double get seaRadius => _r;
  @override
  double surfaceRadius(Vector3 d) => _r;
  @override
  double floorRadius(Vector3 d) => water ? _r - 5 : _r;
  @override
  bool isWater(Vector3 d) => water;
  @override
  double updraft(Vector3 p) => 0;
  @override
  Vector3? obstaclePush(Vector3 p, double r) => null;
}

/// Suelta al viajero a [meters] m del suelo y lo deja caer con la física
/// de verdad a [hz]; devuelve lo que contó [FallMeter] al aterrizar (u).
double _drop(double meters, {double hz = 60, bool water = false}) {
  final world = _Plain(water: water);
  final physics = FlightPhysics(
    world: world,
    tuning: FlightTuning.traveler,
    canFly: false,
  );
  final up = Vector3(0, 1, 0);
  final s = FlightState(
    position:
        up *
        (_r +
            FlightTuning.traveler.groundOffset +
            meters / HealthTuning.metersPerUnit),
    forward: Vector3(1, 0, 0),
    mode: MotionMode.falling,
  );
  final meter = FallMeter();
  var got = 0.0;
  for (var t = 0.0; t < 10; t += 1 / hz) {
    physics.step(s, FlightInput.none, 1 / hz);
    final d = meter.step(
      radius: s.position.length,
      falling: s.isFalling,
      landed: s.impact > 0,
      safe: s.mode == MotionMode.diving || s.inWater,
    );
    s.impact = 0;
    if (d > 0) got = d;
    if (s.isGrounded || s.mode == MotionMode.diving) break;
  }
  return got;
}

/// `loop_criaturas.md` §14.1: el daño sale de la altura caída a pie.
void main() {
  group('Daño por altura', () {
    double at(double m) => Health.fallDamage(m / HealthTuning.metersPerUnit);

    test('hasta 20 m no duele', () {
      expect(at(2), 0); // un salto
      expect(at(10), 0);
      expect(at(19.9), 0);
      expect(at(20), 0);
    });

    test('de 20 a 30 m crece en línea recta; más de 30 m mata', () {
      expect(at(22.5), closeTo(25, 1e-6));
      expect(at(25), closeTo(50, 1e-6));
      expect(at(29), closeTo(90, 1e-6));
      expect(at(30), closeTo(100, 1e-6));
      expect(at(60), 100);
      final h = Health();
      expect(h.hurt(at(31)), isTrue, reason: 'más de 30 m mata');
    });
  });

  group('FallMeter con la física (paso fijo)', () {
    test('mide la altura caída, igual a 60 y a 15 Hz', () {
      for (final m in [10.0, 20.0, 25.0, 35.0]) {
        for (final hz in [60.0, 15.0]) {
          final d = _drop(m, hz: hz) * HealthTuning.metersPerUnit;
          expect(d, closeTo(m, 0.6), reason: '$m m a $hz Hz');
        }
      }
    });

    test('25 m quita ~la mitad; 35 m mata', () {
      expect(Health.fallDamage(_drop(25)), closeTo(50, 6));
      expect(Health.fallDamage(_drop(35)), 100);
    });

    test('al agua no cuenta', () {
      expect(_drop(60, water: true), 0);
    });

    test('planear o montar a medio caer vuelve a empezar la cuenta', () {
      final m = FallMeter();
      var r = 100.0;
      for (var i = 0; i < 30; i++) {
        m.step(radius: r, falling: true, landed: false);
        r -= 0.2;
      }
      // Abre las alas a 94 u: planea un rato.
      m.step(radius: r, falling: false, landed: false, safe: true);
      expect(m.top, isNull);
      // Las cierra a 2 u del suelo y cae.
      r = 92;
      for (var i = 0; i < 10; i++) {
        m.step(radius: r, falling: true, landed: false);
        r -= 0.2;
      }
      expect(
        m.step(radius: 90, falling: false, landed: true),
        closeTo(2, 1e-9),
      );
    });

    test('un salto en el llano no duele', () {
      final m = FallMeter();
      final heights = [0.0, 0.1, 0.18, 0.22, 0.2, 0.12, 0.02];
      for (final h in heights) {
        m.step(radius: 100 + h, falling: true, landed: false);
      }
      final d = m.step(radius: 100, falling: false, landed: true);
      expect(Health.fallDamage(d), 0);
    });
  });
}
