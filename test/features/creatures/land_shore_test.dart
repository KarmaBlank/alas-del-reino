import 'dart:math' as math;

import 'package:alas_del_reino/features/creatures/domain/creature_family.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_genome.dart';
import 'package:alas_del_reino/features/creatures/domain/mount_tuning.dart';
import 'package:alas_del_reino/features/flight/domain/flight_input.dart';
import 'package:alas_del_reino/features/flight/domain/flight_physics.dart';
import 'package:alas_del_reino/features/flight/domain/flight_state.dart';
import 'package:alas_del_reino/features/flight/domain/flight_world.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

const _r = 200.0;

/// Playa (x ≥ 0, 0,3 u sobre el mar), una franja de agua baja de 0,1 u
/// (−6 < x < 0) y después lago hondo (3 u).
class _Lake implements FlightWorld {
  double _ground(Vector3 d) {
    final x = d.x * _r;
    if (x >= 0) return 0.3;
    return x > -6 ? -0.1 : -3;
  }

  bool deep(Vector3 d) => _ground(d) < -1;

  @override
  double get seaRadius => _r;

  @override
  double surfaceRadius(Vector3 d) => _r + math.max(_ground(d), 0);

  @override
  double floorRadius(Vector3 d) => _r + _ground(d);

  @override
  bool isWater(Vector3 d) => _ground(d) <= 0;

  @override
  double updraft(Vector3 p) => 0;

  @override
  Vector3? obstaclePush(Vector3 p, double r) => null;
}

void _run(
  FlightPhysics p,
  FlightState s,
  FlightInput i,
  double seconds, [
  void Function(FlightState)? each,
]) {
  for (var t = 0.0; t < seconds; t += 1 / 60) {
    p.step(s, i, 1 / 60);
    each?.call(s);
  }
}

/// `criaturas.md` §7.3.8: una terrestre no entra a nadar. Vadea lo bajo y
/// el agua más honda que sus patas es un muro, aunque mantengas adelante.
void main() {
  final lake = _Lake();
  final land = [
    for (final s in codexSpecies)
      if (s.implemented && s.rideable && s.mount == MountKind.land) s,
  ];

  FlightState onBeach(FlightTuning t) {
    final dir = Vector3(4 / _r, 1, 0)..normalize();
    return FlightState(
      position: dir * (_r + 0.3 + t.groundOffset),
      forward: Vector3(-1, 0, 0),
    );
  }

  test('todas las terrestres tienen muro; las anfibias no', () {
    expect(land, isNotEmpty);
    for (final s in land) {
      final t = MountTuning.forGenome(CreatureGenome(s, 1))!;
      expect(t.wadeDepth, greaterThan(0.1), reason: s.name);
      expect(t.wadeDepth, lessThan(3), reason: s.name);
    }
    for (final s in codexSpecies.where(
      (s) => s.mount == MountKind.amphibious,
    )) {
      expect(
        MountTuning.forGenome(CreatureGenome(s, 1))!.wadeDepth,
        0,
        reason: s.name,
      );
    }
  });

  for (final s in land) {
    test('${s.name}: a toda carrera hacia el lago se frena en la orilla', () {
      final t = MountTuning.forGenome(CreatureGenome(s, 1))!;
      final p = FlightPhysics(world: lake, tuning: t, canFly: false);
      final st = onBeach(t);
      var minX = double.infinity;
      _run(p, st, FlightInput(walk: Vector3(-1, 0, 0), boost: true), 10, (st) {
        expect(lake.deep(st.position.normalized()), isFalse, reason: s.name);
        minX = math.min(minX, st.position.x);
      });
      // Vadeó lo bajo (pasó la playa) y quedó quieta frente al muro.
      expect(minX, lessThan(-1), reason: s.name);
      expect(st.speed.abs(), lessThan(1), reason: s.name);
    });

    test('${s.name}: en diagonal se desliza a lo largo', () {
      final t = MountTuning.forGenome(CreatureGenome(s, 1))!;
      final p = FlightPhysics(world: lake, tuning: t, canFly: false);
      final st = onBeach(t);
      final z0 = st.position.z;
      _run(
        p,
        st,
        FlightInput(walk: Vector3(-1, 0, 1)..normalize(), boost: true),
        8,
        (st) {
          expect(lake.deep(st.position.normalized()), isFalse, reason: s.name);
        },
      );
      expect((st.position.z - z0).abs(), greaterThan(4), reason: s.name);
    });
  }
}
