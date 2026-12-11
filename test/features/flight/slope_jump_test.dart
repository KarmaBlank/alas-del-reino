import 'package:alas_del_reino/features/creatures/domain/creature_family.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_genome.dart';
import 'package:alas_del_reino/features/creatures/domain/mount_tuning.dart';
import 'package:alas_del_reino/features/flight/domain/flight_input.dart';
import 'package:alas_del_reino/features/flight/domain/flight_physics.dart';
import 'package:alas_del_reino/features/flight/domain/flight_state.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

import 'flight_physics_test.dart' show FakeWorld, radius;

/// Una ladera recta que sube [k] u por cada u hacia +z.
class _Slope extends FakeWorld {
  _Slope(this.k);
  final double k;

  @override
  double surfaceRadius(Vector3 d) => radius + 1 + k * d.z * radius;

  @override
  double floorRadius(Vector3 d) => surfaceRadius(d);
}

/// Lo más que se aleja del suelo de debajo al saltar (u), quieta o
/// corriendo hacia +z.
double _jump(FlightTuning t, double k, {required bool run}) {
  final p = FlightPhysics(world: _Slope(k), canFly: false, tuning: t);
  final s = FlightState(
    position: Vector3(0, radius + 1 + t.groundOffset, 0),
    forward: Vector3(0, 0, 1),
  );
  const dt = 1 / 120;
  FlightInput input({bool jump = false}) =>
      FlightInput(walk: run ? s.forward.clone() : null, action: jump);
  for (var i = 0; i < 360; i++) {
    p.step(s, input(), dt);
  }
  var peak = 0.0;
  for (var i = 0; i < 240; i++) {
    p.step(s, input(jump: i < 20), dt);
    final d = s.position.normalized();
    final air = s.position.length - p.world.surfaceRadius(d) - t.groundOffset;
    if (air > peak) peak = air;
  }
  return peak;
}

/// Saltar corriendo cuesta arriba (`criaturas.md` §4.3.2): lo que subía
/// por la cuesta se conserva al despegar.
void main() {
  test('montada: corriendo, en el llano y cuesta arriba, salta como '
      'quieta', () {
    for (final n in [40, 46, 21]) {
      final t = MountTuning.forGenome(CreatureGenome(speciesByNumber(n)!, 1))!;
      final still = _jump(t, 0, run: false);
      expect(still, greaterThan(1), reason: '#$n');
      for (final k in [0.0, 0.4, 0.7]) {
        final run = _jump(t, k, run: true);
        expect(run, greaterThan(0.95 * still), reason: '#$n cuesta $k');
        // Sin salir disparada: como mucho un 35 % más.
        expect(run, lessThan(1.35 * still), reason: '#$n cuesta $k');
      }
    }
  });

  test('a pie, cuesta abajo el salto no se acorta por la cuesta', () {
    final t = FlightTuning.traveler;
    final flat = _jump(t, 0, run: true);
    expect(_jump(t, -0.4, run: true), greaterThan(0.9 * flat));
  });
}
