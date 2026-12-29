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

    test('hasta 3,5 m no duele (saltos)', () {
      expect(at(2), 0); // un salto
      expect(at(3.5), 0);
    });

    test('1 % por metro; 100 m matan aun sano', () {
      expect(at(10), closeTo(10, 1e-6));
      expect(at(50), closeTo(50, 1e-6));
      expect(at(100), closeTo(100, 1e-6));
      expect(at(300), 100);
      expect(Health().hurt(at(99)), isFalse);
      expect(Health().hurt(at(100)), isTrue);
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

    test('25 m quitan ~25; 100 m, todo', () {
      expect(Health.fallDamage(_drop(25)), closeTo(25, 1));
      expect(Health.fallDamage(_drop(100)), closeTo(100, 1));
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

    // Con el salto de verdad: antes la prueba usaba uno inventado de 2 m
    // y no vio que el del juego sube 6 (2026-12-28).
    test('un salto de verdad no duele, a cualquier rapidez de cuadro', () {
      for (final hz in [30.0, 60.0, 120.0]) {
        final j = _jump(hz: hz);
        expect(j.rise * HealthTuning.metersPerUnit, greaterThan(3.5),
            reason: 'si el salto fuera chico, esto no prueba nada');
        expect(Health.fallDamage(j.drop), 0);
      }
    });

    test('saltar desde un acantilado duele lo que mide, no el salto', () {
      final j = _jump(cliff: 30 / HealthTuning.metersPerUnit);
      expect(Health.fallDamage(j.drop), closeTo(30, 1.5));
    });

    test('una subida ajena al salto sí cuenta desde lo más alto', () {
      final m = FallMeter();
      for (final h in [0.0, 3.0, 6.0]) {
        m.step(radius: 100 + h, falling: true, landed: false, jumped: true);
      }
      expect(m.step(radius: 100, falling: false, landed: true),
          closeTo(6 - FallMeter.jumpMost, 1e-9));
    });
  });
}

/// Salta con la física del juego en el llano; [cliff]: el suelo se va
/// esas u hacia abajo al despegar. Lo que contó y lo que subió (u).
({double drop, double rise}) _jump({double hz = 120, double cliff = 0}) {
  final world = _Ledge();
  final physics = FlightPhysics(
      world: world, tuning: FlightTuning.traveler, canFly: false);
  final s = FlightState(
    position: Vector3(0, _r + FlightTuning.traveler.groundOffset, 0),
    forward: Vector3(1, 0, 0),
    mode: MotionMode.grounded,
  );
  final meter = FallMeter();
  final from = s.position.length;
  var drop = 0.0, high = from;
  for (var i = 0; i < 10 * hz; i++) {
    physics.step(s, FlightInput(action: i > 2 && i < 6), 1 / hz);
    if (s.isFalling) world.down = cliff;
    high = high > s.position.length ? high : s.position.length;
    final d = meter.step(
      radius: s.position.length,
      falling: s.isFalling,
      landed: s.impact > 0,
      jumped: s.hop,
    );
    if (d > 0) drop = d;
    if (s.impact > 0) break;
    s.impact = 0;
  }
  return (drop: drop, rise: high - from);
}

class _Ledge extends _Plain {
  double down = 0;
  @override
  double surfaceRadius(Vector3 d) => _r - down;
  @override
  double floorRadius(Vector3 d) => _r - down;
}
