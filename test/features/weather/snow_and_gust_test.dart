import 'package:alas_del_reino/features/flight/domain/flight_input.dart';
import 'package:alas_del_reino/features/flight/domain/flight_physics.dart';
import 'package:alas_del_reino/features/weather/domain/snow_ground.dart';
import 'package:alas_del_reino/features/weather/domain/snow_trails.dart';
import 'package:alas_del_reino/features/weather/domain/storm_gust.dart';
import 'package:alas_del_reino/features/weather/domain/weather_field.dart';
import 'package:alas_del_reino/features/weather/domain/weather_state.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

import '../flight/flight_physics_test.dart'
    show FakeWorld, airborne, standing, run;

void main() {
  group('nieve acumulada (clima.md §10.8)', () {
    test('sin nada que caiga no hay nieve', () {
      expect(WeatherField.snowFrom((_) => 0), 0);
    });

    test('nevada plena: cubre en pocos minutos y se derrite despacio', () {
      // Cayó todo el rato.
      expect(WeatherField.snowFrom((_) => 1), 1);
      // Solo los últimos 3 min: ya cubre bastante.
      final fresh = WeatherField.snowFrom((age) => age < 180 ? 1 : 0);
      expect(fresh, greaterThan(0.7));
      // Paró hace 15 min (lo que cayó fue 4 min antes): queda menos.
      final old = WeatherField.snowFrom(
        (age) => age >= 900 && age < 1140 ? 1 : 0,
      );
      expect(old, lessThan(fresh));
      expect(old, greaterThan(0.1));
      // Paró hace más de 45 min: nada.
      expect(WeatherField.snowFrom((age) => age > 2800 ? 1 : 0), 0);
    });

    test('la cota de nieve baja con el frío', () {
      expect(WeatherField.snowLineFor(-0.3), 0);
      expect(
        WeatherField.snowLineFor(0.2),
        closeTo(0.25 / WeatherField.lapse, 1e-6),
      );
      expect(
        WeatherField.snowLineFor(0.4),
        greaterThan(WeatherField.snowLineFor(0.2)),
      );
    });

    test('en una región helada, después de una tormenta hay nieve', () {
      final f = WeatherField(
        seed: 3,
        region: const UniformWeatherRegion(humidity: 1, temperature: -0.4),
      );
      final p = Vector3(12500, 0, 0);
      var seen = 0.0;
      for (var t = 0.0; t < 6 * 3600; t += 120) {
        final w = f.sample(p, t);
        seen = seen > w.snowCover ? seen : w.snowCover;
        expect(w.snowLine, 0);
      }
      expect(seen, greaterThan(0.5));
    });

    test('la misma semilla da la misma nieve (coop)', () {
      final a = WeatherField(seed: 9), b = WeatherField(seed: 9);
      final p = Vector3(12500, 40, 7);
      for (final t in [100.0, 5000.0, 33333.0]) {
        expect(a.sample(p, t).snowCover, b.sample(p, t).snowCover);
      }
    });

    test('nevada forzada: se junta con el tiempo y trae su frío', () {
      final f = WeatherField(seed: 1);
      final s = WeatherState(seed: 1)
        ..force(0.62, 0, temperature: WeatherState.coldTemperature);
      final p = Vector3(12500, 0, 0);
      final early = s.sample(f, p, 30).snowCover;
      final later = s.sample(f, p, 600).snowCover;
      expect(later, greaterThan(early));
      expect(later, greaterThan(0.6));
      expect(s.sample(f, p, 600).snow, greaterThan(0.3));
      expect(s.sample(f, p, 600).snowLine, 0);
    });

    test('la temperatura forzada viaja en el JSON', () {
      const o = WeatherOverride(
        intensity: 0.6,
        from: 1,
        until: 2,
        temperature: -0.5,
      );
      final back = WeatherOverride.fromJson(o.toJson())!;
      expect(back.temperature, -0.5);
      const plain = WeatherOverride(intensity: 0.6, from: 1, until: 2);
      expect(WeatherOverride.fromJson(plain.toJson())!.temperature, isNull);
    });
  });

  group('nieve en el suelo', () {
    const snowing = WeatherSample(
      intensity: 0.6,
      cloudCover: 0.7,
      cloudLower: 0.5,
      rain: 0,
      snow: 0.6,
      storm: 0,
      wind: 0.3,
      waves: 0.3,
      gloom: 0.4,
      wetness: 0,
      snowCover: 1,
      snowLine: 60,
    );

    test('solo sobre la cota', () {
      expect(SnowGround.fresh(snowing, 20), 0);
      expect(SnowGround.fresh(snowing, 60), closeTo(0.5, 1e-9));
      expect(SnowGround.fresh(snowing, 100), 1);
    });

    test('la nieve honda frena al caminar', () {
      expect(SnowGround.walkScale(0), 1);
      expect(SnowGround.walkScale(1), closeTo(0.7, 1e-9));
      // La nieve de siempre frena menos.
      expect(SnowGround.depth(snowing, 0, old: 1), SnowGround.oldDepth);
    });

    test('el blanco de las cimas cuenta como nieve de siempre', () {
      expect(SnowGround.oldFromColor(0.87, 0.91, 0.95), 1);
      expect(SnowGround.oldFromColor(0.3, 0.5, 0.2), 0);
    });
  });

  group('huellas', () {
    Vector3 at(double x, [double z = 0]) => Vector3(x, 100, z);

    test('caminar en línea recta deja tramos de hasta 1,2 u', () {
      final t = SnowTrails();
      for (var k = 0; k <= 50; k++) {
        t.step('a', at(k * 0.1), width: 0.06, touching: true, time: k * 0.1);
      }
      expect(t.trails.length, greaterThanOrEqualTo(4));
      for (final s in t.trails) {
        expect(s.length, lessThanOrEqualTo(SnowTrails.maxLength + 1e-9));
      }
      // Se pisó donde se caminó, no al costado.
      expect(t.pressedAt(at(2.5), 5), greaterThan(0.9));
      expect(t.pressedAt(at(2.5, 0.5), 5), 0);
    });

    test('al doblar empieza otro tramo', () {
      final t = SnowTrails();
      for (var k = 0; k <= 5; k++) {
        t.step('a', at(k * 0.1), width: 0.06, touching: true, time: 0);
      }
      final before = t.trails.length;
      for (var k = 1; k <= 5; k++) {
        t.step('a', at(0.5, k * 0.1), width: 0.06, touching: true, time: 0);
      }
      expect(t.trails.length, before + 1);
    });

    test('volar o un salto largo no deja huella', () {
      final t = SnowTrails();
      t.step('a', at(0), width: 0.06, touching: true, time: 0);
      t.step('a', at(0.3), width: 0.06, touching: false, time: 0);
      t.step('a', at(5), width: 0.06, touching: true, time: 0);
      expect(t.pressedAt(at(2.5), 0), 0);
    });

    test('hay tope y se rellenan con el tiempo (más rápido si nieva)', () {
      final t = SnowTrails();
      for (var k = 0; k < 200; k++) {
        // Zigzag: cada paso dobla.
        t.step(
          'a',
          at(k * 0.1, k.isEven ? 0 : 0.1),
          width: 0.06,
          touching: true,
          time: 0,
        );
      }
      expect(t.trails.length, SnowTrails.capacity);
      final s = t.trails.last;
      expect(SnowTrails.freshness(s, 60), greaterThan(0));
      expect(SnowTrails.freshness(s, 60, snowing: 1), 0);
      t.prune(SnowTrails.refill + 1, at(0));
      expect(t.trails, isEmpty);
    });

    test('se olvidan las que quedan lejos de la cámara', () {
      final t = SnowTrails();
      t.step('a', at(0), width: 0.15, touching: true, time: 0);
      t.step('a', at(0.5), width: 0.15, touching: true, time: 0);
      t.prune(1, at(100));
      expect(t.trails, isEmpty);
    });
  });

  group('ráfagas de tormenta (clima.md §10.9)', () {
    final up = Vector3(0, 1, 0);
    final wind = Vector3(3.2, 0, 1.1);

    test('sin tormenta no sopla', () {
      expect(StormGust.at(10, up, wind, 0).length, 0);
      expect(StormGust.at(10, up, wind, StormGust.from).length, 0);
    });

    test('con tope y, en promedio, a favor del viento', () {
      final dir = (wind - up * wind.dot(up)).normalized();
      var along = 0.0;
      for (var t = 0.0; t < 600; t += 0.37) {
        final g = StormGust.at(t, up, wind, 1);
        final flat = g - up * g.dot(up);
        expect(flat.length, lessThanOrEqualTo(StormGust.maxSpeed + 1e-6));
        expect(g.dot(up).abs(), lessThanOrEqualTo(StormGust.maxLift + 1e-6));
        along += g.dot(dir);
      }
      expect(along, greaterThan(0));
    });

    test('es la misma en cada PC (función del reloj)', () {
      expect(
        StormGust.at(123.4, up, wind, 0.9),
        StormGust.at(123.4, up, wind, 0.9),
      );
    });

    test('empuja al que vuela y no al que camina', () {
      final calm = FlightPhysics(world: FakeWorld());
      final windy = FlightPhysics(world: FakeWorld())..gust = Vector3(1, 0, 0);
      final a = airborne(), b = airborne();
      run(calm, a, FlightInput.none, 2);
      run(windy, b, FlightInput.none, 2);
      expect(b.position.x - a.position.x, closeTo(2, 0.05));

      final c = standing(), d = standing();
      run(calm, c, FlightInput.none, 1);
      run(windy, d, FlightInput.none, 1);
      expect(d.position.x, closeTo(c.position.x, 1e-9));
    });

    test('volar en tormenta cansa: se van los aleteos', () {
      final tired = FlightPhysics(world: FakeWorld())..airDrain = 0.5;
      final s = airborne(altitude: 30, charges: 2);
      run(tired, s, FlightInput.none, 2);
      expect(s.charges, closeTo(1, 0.05));
    });

    test('la nieve honda frena al caminar', () {
      final normal = FlightPhysics(world: FakeWorld());
      final snowy = FlightPhysics(world: FakeWorld())
        ..groundSpeedScale = SnowGround.walkScale(1);
      final a = standing(), b = standing();
      const walk = FlightInput(pitch: 1);
      run(normal, a, walk, 3);
      run(snowy, b, walk, 3);
      expect(b.speed, closeTo(a.speed * 0.7, 0.05));
    });
  });
}
