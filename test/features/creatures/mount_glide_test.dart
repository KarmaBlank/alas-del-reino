import 'dart:math' as math;

import 'package:alas_del_reino/features/creatures/domain/creature_family.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_genome.dart';
import 'package:alas_del_reino/features/creatures/domain/mount_tuning.dart';
import 'package:alas_del_reino/features/creatures/domain/planet_codex.dart';
import 'package:alas_del_reino/features/flight/domain/flight_input.dart';
import 'package:alas_del_reino/features/flight/domain/flight_physics.dart';
import 'package:alas_del_reino/features/flight/domain/flight_state.dart';
import 'package:alas_del_reino/features/flight/domain/flight_world.dart';
import 'package:alas_del_reino/features/mount/domain/bird.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// Un llano seco y enorme, con una corriente térmica opcional en
/// x = [thermalAt] con la forma de `ThermalField.lift`: radio 5, empuje
/// 3,5 en el eje, 50 u de alto y se apaga arriba.
class _Flat implements FlightWorld {
  _Flat({this.thermalAt, this.thermalZ = 0});
  static const r = 20000.0;
  final double? thermalAt;
  final double thermalZ;
  static const radius = 5.0, strength = 3.5, thermalTop = 50.0;
  @override
  double get seaRadius => r - 5;
  @override
  double surfaceRadius(Vector3 d) => r;
  @override
  double floorRadius(Vector3 d) => r;
  @override
  bool isWater(Vector3 d) => false;
  @override
  double updraft(Vector3 p) {
    final x = thermalAt;
    if (x == null) return 0;
    final h = Vector3(p.x - x, 0, p.z - thermalZ).length;
    if (h >= radius) return 0;
    final alt = p.length - r;
    if (alt < -1 || alt > thermalTop) return 0;
    final across = 1 - h / radius;
    double smooth(double e0, double e1, double v) {
      final t = ((v - e0) / (e1 - e0)).clamp(0.0, 1.0);
      return t * t * (3 - 2 * t);
    }

    final top = 1 - smooth(thermalTop * 0.7, thermalTop, alt);
    return strength * across * across * (3 - 2 * across) * top;
  }

  @override
  Vector3? obstaclePush(Vector3 p, double r) => null;
}

const _dt = 1 / 120;

FlightPhysics mounted(CreatureGenome g, FlightWorld w) => FlightPhysics(
  world: w,
  tuning: MountTuning.forGenome(g)!,
  abilities: walkerAbilities,
  canFly: false,
);

double altitude(FlightPhysics p, FlightState s) =>
    s.position.length - _Flat.r - p.tuning.groundOffset;

/// Cayendo desde [height] u sobre el llano, corriendo a 8 u/s.
FlightState dropped(FlightPhysics p, double height) => FlightState(
  position: Vector3(0, _Flat.r + p.tuning.groundOffset + height, 0),
  forward: Vector3(1, 0, 0),
  mode: MotionMode.falling,
  speed: 8,
);

void main() {
  // `criaturas.md` §20.4: las que planean, de varios planetas.
  final gliders = <SpeciesDef>[];
  for (final seed in const [1000, 8919]) {
    final c = PlanetCodex.generate(seed);
    gliders.addAll(
      [
        ...c.species,
        ...c.legends.map((l) => l.species),
      ].where((s) => s.airStyle == AirStyle.glide),
    );
  }

  test('hay planeadoras', () => expect(gliders.length, greaterThan(10)));

  for (final sp in gliders) {
    final g = CreatureGenome(sp, 5);

    test('${sp.name} (${sp.glidePart.name}): no despega del llano', () {
      final p = mounted(g, _Flat());
      final s = FlightState(
        position: Vector3(0, _Flat.r + p.tuning.groundOffset, 0),
        forward: Vector3(1, 0, 0),
        speed: p.tuning.runSpeed,
      );
      var top = 0.0;
      for (var i = 0; i < 120 * 10; i++) {
        p.step(s, FlightInput(action: i % 30 < 3, boost: true), _dt);
        top = math.max(top, altitude(p, s));
      }
      for (var i = 0; i < 120 * 3; i++) {
        p.step(s, const FlightInput(), _dt);
      }
      expect(top, lessThan(3), reason: 'saltó ${top.toStringAsFixed(2)} u');
      expect(s.isGrounded, isTrue);
    });

    test('${sp.name}: desde 30 u baja ≤ 1,2 u/s y avanza ≥ 7 u por u', () {
      final p = mounted(g, _Flat());
      final s = dropped(p, 30);
      var worst = 0.0, t = 0.0;
      final from = s.position.clone();
      while (!s.isGrounded && t < 120) {
        p.step(s, const FlightInput(), _dt);
        t += _dt;
        if (t > 3) worst = math.max(worst, -s.climb);
      }
      final ahead = (s.position - from)
        ..sub(s.up * (s.position - from).dot(s.up));
      expect(worst, lessThanOrEqualTo(1.2 + 1e-6));
      expect(ahead.length / 30, greaterThanOrEqualTo(7));
    });

    test('${sp.name}: S pica (baja y gana rapidez), W frena', () {
      final p = mounted(g, _Flat());
      final dive = dropped(p, 40), flare = dropped(p, 40);
      for (var i = 0; i < 120 * 6; i++) {
        p.step(dive, const FlightInput(pitch: -1), _dt);
        p.step(flare, const FlightInput(pitch: 1), _dt);
      }
      final glideSpeed = MountTuning.glideSpeed(g);
      expect(dive.speed, greaterThan(glideSpeed * 1.2));
      expect(-dive.climb, greaterThan(1.2 * 2));
      expect(flare.speed, lessThan(glideSpeed * 0.7));
    });

    test(
      '${sp.name}: girando en una corriente sube hasta cerca de su cima',
      () {
        // Primero, dónde queda el centro de su vuelta con A apretada.
        final probe = mounted(g, _Flat());
        final c = dropped(probe, 200);
        var sx = 0.0, sz = 0.0, n = 0;
        for (var i = 0; i < 120 * 30; i++) {
          probe.step(c, const FlightInput(turn: 1), _dt);
          if (i > 120 * 10) {
            sx += c.position.x;
            sz += c.position.z;
            n++;
          }
        }
        // La térmica ahí (como quien centra su vuelta en la columna).
        final w = _Flat(thermalAt: sx / n, thermalZ: sz / n);
        final p = mounted(g, w);
        final s = dropped(p, 200);
        for (var i = 0; i < 120 * 10; i++) {
          p.step(s, const FlightInput(turn: 1), _dt);
        }
        // Ya en su vuelta: bajada a 12 u sobre el suelo.
        s.position =
            s.position.normalized() * (_Flat.r + p.tuning.groundOffset + 12);
        var top = 0.0;
        for (var i = 0; i < 120 * 90 && !s.isGrounded; i++) {
          p.step(s, const FlightInput(turn: 1), _dt);
          top = math.max(top, altitude(p, s));
        }
        expect(
          top,
          greaterThan(_Flat.thermalTop * 0.6),
          reason: 'llegó a ${top.toStringAsFixed(1)} u',
        );
        expect(top, lessThan(_Flat.thermalTop + 2));
      },
    );

    test('${sp.name}: remontar con Shift sube ~7 u con la barra llena', () {
      final p = mounted(g, _Flat());
      final s = dropped(p, 20);
      for (var i = 0; i < 120 * 3; i++) {
        p.step(s, const FlightInput(), _dt);
      }
      final a0 = altitude(p, s);
      // 4 s de Shift (100 de estamina a 25/s).
      for (var i = 0; i < 120 * 4; i++) {
        p.step(s, const FlightInput(boost: true), _dt);
      }
      final gained = altitude(p, s) - a0;
      expect(
        gained,
        inInclusiveRange(4.5, 8.5),
        reason: 'subió ${gained.toStringAsFixed(2)} u',
      );
    });

    test('${sp.name}: remontar no sube más de 40 u sobre el suelo', () {
      final p = mounted(g, _Flat());
      final s = dropped(p, 39);
      var top = 0.0;
      for (var i = 0; i < 120 * 20; i++) {
        p.step(s, const FlightInput(boost: true), _dt);
        top = math.max(top, altitude(p, s));
      }
      expect(top, lessThan(41));
    });

    test('${sp.name}: Espacio cierra el planeo y lo vuelve a abrir', () {
      final p = mounted(g, _Flat());
      final s = dropped(p, 40);
      for (var i = 0; i < 120 * 3; i++) {
        p.step(s, const FlightInput(), _dt);
      }
      p.step(s, const FlightInput(action: true), _dt);
      for (var i = 0; i < 120 * 2; i++) {
        p.step(s, const FlightInput(), _dt);
      }
      expect(s.wingsShut, isTrue);
      expect(-s.climb, greaterThan(3), reason: 'cae sin alas');
      p.step(s, const FlightInput(action: true), _dt);
      for (var i = 0; i < 120 * 4; i++) {
        p.step(s, const FlightInput(), _dt);
      }
      expect(s.wingsShut, isFalse);
      expect(-s.climb, lessThan(1.3), reason: 'vuelve a planear');
    });
  }

  test('saltar de 3 u o más con Espacio abre el planeo', () {
    final sp = gliders.first;
    final p = mounted(CreatureGenome(sp, 5), _Flat());
    final s = dropped(p, 4)
      ..hop = true
      ..climb = 0;
    // Recién saltada (hop): no planea sola hasta pasar la bajada de un
    // salto; con Espacio y ≥ 3 u debajo, sí.
    p.step(s, const FlightInput(action: true), _dt);
    for (var i = 0; i < 120; i++) {
      p.step(s, const FlightInput(), _dt);
    }
    expect(s.hop, isFalse);
    expect(-s.climb, lessThan(1.3));
  });
}
