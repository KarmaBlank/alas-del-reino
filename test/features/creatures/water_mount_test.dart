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

/// Mar hondo (3 u) donde x < 0 y una playa que sube 0,3 u donde x ≥ 0: la
/// orilla es el plano x = 0.
class _Shore implements FlightWorld {
  double _ground(Vector3 d) => d.x < 0 ? -3 : 0.3;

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

/// Flotando en el mar a [x] u de la orilla, mirando hacia ella.
FlightState _afloat(FlightTuning t, {double x = -6}) {
  final dir = Vector3(x / _r, 1, 0)..normalize();
  return FlightState(
    position: dir * (_r + t.groundOffset),
    forward: Vector3(1, 0, 0),
  )..inWater = true;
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

/// `criaturas.md` §7.3.6: medio por especie y nado montado.
void main() {
  final shore = _Shore();
  final waterMounts = [
    for (final s in codexSpecies)
      if (s.mount == MountKind.water) s,
  ];

  test('las monturas de agua no tienen patas y las anfibias sí', () {
    expect(waterMounts, isNotEmpty);
    for (final s in waterMounts) {
      expect(s.legCount, 0, reason: s.name);
      expect(MountTuning.forGenome(CreatureGenome(s, 1))!.waterOnly, isTrue);
    }
    for (final s in codexSpecies.where(
      (s) => s.mount == MountKind.amphibious,
    )) {
      expect(s.legCount, greaterThan(0), reason: s.name);
      expect(MountTuning.forGenome(CreatureGenome(s, 1))!.waterOnly, isFalse);
    }
  });

  for (final s in waterMounts) {
    group(s.name, () {
      final t = MountTuning.forGenome(CreatureGenome(s, 1))!;
      FlightPhysics physics() =>
          FlightPhysics(world: shore, tuning: t, canFly: false);

      test('a toda rapidez contra la orilla no sale: se frena', () {
        final p = physics();
        final st = _afloat(t);
        _run(p, st, FlightInput(walk: Vector3(1, 0, 0), boost: true), 10, (st) {
          expect(shore.isWater(st.position.normalized()), isTrue);
          expect(st.mode, isNot(MotionMode.falling));
        });
        // La cabeza tampoco: la silla queda a la distancia de la cabeza.
        expect(st.position.x, lessThan(-t.shoreReach * 0.5));
        expect(st.speed.abs(), lessThan(1));
      });

      test('en diagonal se desliza a lo largo de la orilla', () {
        final p = physics();
        final st = _afloat(t);
        final z0 = st.position.z;
        final dir = Vector3(1, 0, 1)..normalize();
        _run(p, st, FlightInput(walk: dir, boost: true), 8);
        expect(shore.isWater(st.position.normalized()), isTrue);
        expect((st.position.z - z0).abs(), greaterThan(6));
      });

      test('al subir de un buceo queda flotando, no salta afuera', () {
        final p = physics();
        final st = _afloat(t, x: -40);
        _run(p, st, const FlightInput(descend: true), 3);
        expect(st.mode, MotionMode.diving);
        // Sube a toda brazada.
        for (var i = 0; i < 240; i++) {
          p.step(
            st,
            FlightInput(pitch: 1, action: i.isEven, boost: true),
            1 / 60,
          );
          expect(st.mode, isNot(MotionMode.falling));
        }
        expect(st.mode, MotionMode.grounded);
        expect(st.inWater, isTrue);
      });

      test('arranca con peso y su tope es manejable', () {
        final p = physics();
        final st = _afloat(t, x: -40);
        st.forward = Vector3(0, 0, 1);
        var t90 = -1.0;
        var clock = 0.0;
        final top = MountTuning.waterTop(CreatureGenome(s, 1));
        // Siempre hacia adelante (tangente), lejos de la orilla.
        for (var i = 0; i < 6 * 60; i++) {
          p.step(
            st,
            FlightInput(walk: st.forward.clone(), boost: true),
            1 / 60,
          );
          clock += 1 / 60;
          if (t90 < 0 && st.speed >= top * 0.9) t90 = clock;
        }
        expect(top, lessThanOrEqualTo(8));
        expect(t90, greaterThan(1.0));
      });
    });
  }

  test('una anfibia (con patas) sí sale a la playa', () {
    final s = codexSpecies.firstWhere((s) => s.mount == MountKind.amphibious);
    final t = MountTuning.forGenome(CreatureGenome(s, 1))!;
    final p = FlightPhysics(world: shore, tuning: t, canFly: false);
    final st = _afloat(t, x: -3);
    _run(p, st, FlightInput(walk: Vector3(1, 0, 0), boost: true), 8);
    expect(shore.isWater(st.position.normalized()), isFalse);
  });
}
