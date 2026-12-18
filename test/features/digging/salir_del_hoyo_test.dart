import 'dart:math' as math;

import 'package:alas_del_reino/features/digging/domain/dig_ops.dart';
import 'package:alas_del_reino/features/flight/domain/flight_input.dart';
import 'package:alas_del_reino/features/flight/domain/flight_physics.dart';
import 'package:alas_del_reino/features/flight/domain/flight_state.dart';
import 'package:alas_del_reino/features/mount/domain/bird.dart';
import 'package:alas_del_reino/features/player/domain/traveler_body.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

import 'hoyo_quieto_test.dart' show DigWorld, at, radius;

/// Como el juego: además del suelo de la densidad, las paredes de lo
/// picado empujan ([DigOps.wallPush]) con los pies a más de 0,3 u bajo el
/// suelo natural (`DigController._push`).
class WallWorld extends DigWorld {
  WallWorld(super.ops, {super.slope});

  @override
  Vector3? obstaclePush(Vector3 p, double r) {
    final d = p.normalized();
    if (p.length - TravelerBody.feetBelowCenter > base(d) - 0.3) return null;
    return DigOps.wallPush(
        (q) => DigOps.densityWith(base(q.normalized()), q.x, q.y, q.z, ops),
        p,
        r);
  }
}

/// Salir de lo picado sin trabarse (`picar.md` §6): el viajero a pie
/// (sus números de verdad) cruza 20 hoyos al azar con W apretada y, como
/// un jugador, salta si 0,2 s no avanza. Ninguno lo deja más de 0,3 s
/// sin avanzar ni lo hace temblar.
void main() {
  /// Cruza con W desde [startX] hasta x = 3 (12 s como mucho).
  ({bool out, double time, double stuck, double deepest}) cross(
      List<DigOp> ops,
      {required double slope,
      double startX = -3,
      double startZ = 0,
      bool boost = false}) {
    final w = WallWorld(ops, slope: slope);
    final start = Vector3(startX, radius, startZ).normalized();
    final s = FlightState(
      position: start * (w.ground(start) + 0.12),
      forward: Vector3(1, 0, 0),
    );
    w.me = s;
    final p = FlightPhysics(
        world: w,
        abilities: walkerAbilities,
        canFly: false,
        tuning: FlightTuning.traveler);
    const dt = 1 / 120;
    var t = 0.0, mark = s.position.x, markT = 0.0, stuck = 0.0, jump = 0.0;
    var deepest = 0.0;
    while (s.position.x < 3 && t < 12) {
      p.step(s, FlightInput(pitch: 1, boost: boost, action: jump > 0), dt);
      if (jump > 0) jump -= dt;
      t += dt;
      if (s.position.x > mark + 0.05) {
        mark = s.position.x;
        markT = t;
      }
      final still = t - markT;
      stuck = math.max(stuck, still);
      // Como un jugador: sin avanzar 0,2 s, salta.
      if (still > 0.2 && s.isGrounded && jump <= 0) jump = 0.1;
      final d = s.position.normalized();
      deepest = math.max(deepest, w.base(d) - w.ground(d));
    }
    return (out: s.position.x >= 3, time: t, stuck: stuck, deepest: deepest);
  }

  test('la zanja con tapas al costado: el salto sale (antes, nunca)', () {
    // Golpes de 0,08 a 0,35 u bajo el suelo: los más hondos dejan una
    // tapa de roca al costado del camino, que empujaba hacia abajo.
    const depths = [0.355, 0.261, 0.34, 0.292, 0.311, 0.117, 0.097, 0.094, 0.276];
    final ops = [
      for (var k = 0; k < depths.length; k++)
        DigOp.dig(at(-0.3, -0.9 + k * 0.25, radius - depths[k])),
    ];
    final r = cross(ops, slope: 0.035, startZ: -0.0765);
    expect(r.deepest, greaterThan(0.35));
    expect(r.out, isTrue);
    expect(r.stuck, lessThanOrEqualTo(0.3));
  });

  test('20 hoyos al azar: siempre sale, nunca trabado más de 0,3 s', () {
    final rng = math.Random(7);
    const kinds = ['pozo', 'zanja', 'racimo', 'propio'];
    var worst = 0.0;
    for (var h = 0; h < 20; h++) {
      final kind = kinds[h % 4];
      final ops = <DigOp>[];
      var startX = -3.0;
      switch (kind) {
        case 'pozo': // golpes hacia abajo en el camino, hasta 0,5 u
          for (var k = 0; k < 1 + rng.nextInt(2); k++) {
            ops.add(DigOp.dig(at(rng.nextDouble() * 0.2 - 0.1,
                rng.nextDouble() * 0.2 - 0.1, radius - 0.08 - k * 0.25)));
          }
        case 'zanja': // de lado a lado del camino, con tapas al costado
          for (var k = 0; k < 6 + rng.nextInt(5); k++) {
            ops.add(DigOp.dig(at(-0.3, -0.9 + k * 0.25,
                radius - 0.08 - rng.nextDouble() * 0.3)));
          }
        case 'racimo': // golpes sueltos sobre el camino
          for (var k = 0; k < 3 + rng.nextInt(6); k++) {
            ops.add(DigOp.dig(at(rng.nextDouble() * 1.2 - 0.6,
                rng.nextDouble() * 0.3 - 0.15,
                radius - 0.08 - rng.nextDouble() * 0.4)));
          }
        default: // el hoyo propio: picó hacia abajo bajo sus pies
          for (var k = 0; k < 1 + rng.nextInt(3); k++) {
            ops.add(DigOp.dig(at(0, 0, radius - k * 0.3)));
          }
          startX = 0;
      }
      final r = cross(ops, slope: rng.nextDouble() * 0.15, startX: startX,
          boost: rng.nextBool());
      // ignore: avoid_print
      print('hoyo $h ($kind, ${ops.length} golpes, '
          'hondo ${r.deepest.toStringAsFixed(2)} u): '
          '${r.out ? 'salió' : 'NO SALIÓ'} en '
          '${r.time.toStringAsFixed(1)} s, sin avanzar '
          '${r.stuck.toStringAsFixed(2)} s');
      expect(r.out, isTrue, reason: 'hoyo $h');
      worst = math.max(worst, r.stuck);
    }
    expect(worst, lessThanOrEqualTo(0.3));
  });
}
