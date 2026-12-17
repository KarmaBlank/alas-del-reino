import 'dart:math' as math;

import 'package:alas_del_reino/features/flight/domain/flight_input.dart';
import 'package:alas_del_reino/features/flight/domain/flight_physics.dart';
import 'package:alas_del_reino/features/flight/domain/flight_state.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

import 'flight_physics_test.dart' show FakeWorld, radius;

/// Un fondo que depende de dónde estás: [floorAt] da la altura del fondo
/// (negativa: bajo el agua) según la distancia recorrida en x.
class _Shore extends FakeWorld {
  _Shore(this.floorAt);
  final double Function(double x) floorAt;
  double _g(Vector3 d) => floorAt(d.x * radius);
  @override
  double surfaceRadius(Vector3 d) => radius + math.max(_g(d), 0);
  @override
  double floorRadius(Vector3 d) => radius + _g(d);
  @override
  bool isWater(Vector3 d) => _g(d) <= 0;
}

/// Vadear (`pesca_y_cocina.md` §5.4.2).
void main() {
  const dt = 1 / 60;
  const t = FlightTuning.traveler;

  FlightPhysics physics(double Function(double x) floor) => FlightPhysics(
        world: _Shore(floor),
        tuning: t,
        canFly: false,
      );

  FlightState at(double x, double floor) {
    final p = Vector3(x, radius, 0)
      ..normalize()
      ..scale(radius + math.max(floor, 0) + t.groundOffset);
    return FlightState(position: p, forward: Vector3(1, 0, 0));
  }

  void run(FlightPhysics p, FlightState s, FlightInput input, double sec,
      [void Function()? each]) {
    for (var i = 0; i < (sec / dt).round(); i++) {
      p.step(s, input, dt);
      each?.call();
    }
  }

  group('la regla', () {
    test('tres estados por hondura, con histéresis', () {
      expect(WadeRule.next(WaterStance.walk, 0.05, 1), WaterStance.walk);
      expect(WadeRule.next(WaterStance.walk, 0.15, 1), WaterStance.wade);
      expect(WadeRule.next(WaterStance.wade, 0.30, 1), WaterStance.wade);
      expect(WadeRule.next(WaterStance.wade, 0.35, 1), WaterStance.swim);
      // Bajando, sale más abajo de lo que entró.
      expect(WadeRule.next(WaterStance.swim, 0.29, 1), WaterStance.swim);
      expect(WadeRule.next(WaterStance.swim, 0.24, 1), WaterStance.wade);
      expect(WadeRule.next(WaterStance.wade, 0.095, 1), WaterStance.wade);
      expect(WadeRule.next(WaterStance.wade, 0.07, 1), WaterStance.walk);
    });

    test('se queda un tiempo mínimo en cada estado', () {
      expect(WadeRule.next(WaterStance.walk, 0.5, 0.1), WaterStance.walk);
      expect(WadeRule.next(WaterStance.walk, 0.5, WadeRule.minHold),
          WaterStance.swim);
    });
  });

  group('en el agua', () {
    test('bajo la rodilla camina casi igual, en seco para el arma', () {
      final p = physics((x) => -0.05);
      final s = at(0, -0.05);
      run(p, s, const FlightInput(pitch: 1), 2);
      expect(s.inWater, isTrue);
      expect(s.stance, WaterStance.walk);
      expect(s.afloat, isFalse);
    });

    test('de la rodilla al pecho vadea: por el fondo, más lento, sin flotar',
        () {
      final p = physics((x) => -0.2);
      final s = at(0, -0.2);
      run(p, s, FlightInput.none, 1.5);
      expect(s.stance, WaterStance.wade);
      expect(s.wading, isTrue);
      expect(s.afloat, isFalse);
      expect(s.position.length, closeTo(radius - 0.2 + t.groundOffset, 1e-3));
      run(p, s, const FlightInput(pitch: 1), 2);
      final wade = s.speed;
      final dry = physics((x) => 1);
      final d = at(0, 1);
      run(dry, d, const FlightInput(pitch: 1), 2);
      expect(wade, closeTo(d.speed * WadeRule.wadeSpeed, 0.05));
    });

    test('sobre el pecho nada (y recién ahí guarda el arma)', () {
      final p = physics((x) => -0.5);
      final s = at(0, -0.5);
      run(p, s, FlightInput.none, 1.5);
      expect(s.stance, WaterStance.swim);
      expect(s.afloat, isTrue);
    });

    test('al caer en agua honda nada en el acto, sin tocar el fondo', () {
      final p = physics((x) => -2);
      final s = at(0, -2)..position.scale((radius + 0.12) / (radius + 0.12));
      var lowest = 1e9;
      run(p, s, FlightInput.none, 1, () {
        lowest = math.min(lowest, s.position.length);
      });
      expect(s.afloat, isTrue);
      expect(lowest, greaterThan(radius - 1));
    });
  });

  group('orilla despareja', () {
    /// Serrucho: el fondo sube y baja [amp] alrededor de [mid] cada
    /// [period] u.
    double Function(double) saw(double mid, double amp, double period) =>
        (x) {
          final f = (x / period) % 1;
          return mid + amp * (f < 0.5 ? 4 * f - 1 : 3 - 4 * f);
        };

    int changes(double mid, double amp) {
      final p = physics(saw(mid, amp, 0.4));
      final s = at(0, mid);
      run(p, s, FlightInput.none, 1.5);
      var n = 0;
      var last = s.stance;
      var lastAfloat = s.afloat;
      run(p, s, const FlightInput(pitch: 1), 8, () {
        if (s.stance != last) n++;
        if (s.afloat != lastAfloat) n++;
        last = s.stance;
        lastAfloat = s.afloat;
      });
      return n;
    }

    test('en el borde rodilla/vadeo no cambia de estado', () {
      expect(changes(-WadeRule.knee, 0.06), 0);
    });

    test('en el borde vadeo/nado no cambia de estado (ni salta)', () {
      expect(changes(-WadeRule.chest, 0.08), 0);
    });

    test('al entrar despacio al agua cambia una vez por borde', () {
      // Rampa de seco a 1 u de hondo en 10 u, con un serrucho encima.
      final ramp = saw(0, 0.05, 0.3);
      final p = physics((x) => 0.1 - x * 0.1 + ramp(x));
      final s = at(0, 0.1);
      final seen = <WaterStance>[s.stance];
      run(p, s, const FlightInput(pitch: 1), 20, () {
        if (s.stance != seen.last) seen.add(s.stance);
      });
      expect(seen,
          [WaterStance.walk, WaterStance.wade, WaterStance.swim]);
    });
  });
}
