import 'dart:math' as math;

import 'package:alas_del_reino/features/creatures/domain/creature_family.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_genome.dart';
import 'package:alas_del_reino/features/creatures/domain/mount_tuning.dart';
import 'package:alas_del_reino/features/flight/domain/flight_input.dart';
import 'package:alas_del_reino/features/flight/domain/flight_physics.dart';
import 'package:alas_del_reino/features/flight/domain/flight_state.dart';
import 'package:alas_del_reino/features/flight/domain/flight_world.dart';
import 'package:alas_del_reino/features/planet/domain/sea_waves.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// Mar abierto, 25 u de hondo, con las olas del juego.
class _OpenSea implements FlightWorld {
  _OpenSea(double storm) {
    waves.storm = storm;
  }

  static const r = 12500.0;
  final SeaWaves waves = SeaWaves.calm();
  double time = 0;

  @override
  double get seaRadius => r;
  @override
  double surfaceRadius(Vector3 d) => r + waves.surface(d * r, time, open: 1);
  @override
  double floorRadius(Vector3 d) => r - 25;
  @override
  bool isWater(Vector3 d) => true;
  @override
  double updraft(Vector3 p) => 0;
  @override
  Vector3? obstaclePush(Vector3 p, double radius) => null;
}

/// `water.md` §19.3, etapa 4: a pie y en montura de agua se sube y se baja
/// con la ola, sin atrasarse, hundirse ni salir volando.
void main() {
  final mount = codexSpecies.firstWhere(
      (s) => s.implemented && s.rideable && s.mount == MountKind.water);
  final cases = <(String, FlightTuning, FlightInput)>[
    ('nadar quieto', FlightTuning.traveler, const FlightInput()),
    ('nadar rápido', FlightTuning.traveler,
        const FlightInput(pitch: 1, boost: true)),
    (
      'montura de agua',
      MountTuning.forGenome(CreatureGenome(mount, 1))!,
      const FlightInput(pitch: 1, boost: true)
    ),
  ];
  for (final (name, tuning, input) in cases) {
    for (final fps in [60, 30]) {
      test('$name a $fps FPS, en calma y con tormenta', () {
        for (final storm in [0.0, 1.0]) {
          final sea = _OpenSea(storm);
          final p =
              FlightPhysics(world: sea, tuning: tuning, canFly: false);
          final up = Vector3(0.3, 0.8, -0.4)..normalize();
          final s = FlightState(
            position: up * (sea.surfaceRadius(up) + tuning.groundOffset),
            forward: up.cross(Vector3(1, 0, 0))..normalize(),
          )..inWater = true;
          double off() =>
              s.position.length - sea.surfaceRadius(s.position.normalized());
          var low = double.infinity, high = -double.infinity;
          for (var i = 0; i < 60 * fps; i++) {
            sea.time += 1 / fps;
            p.step(s, input, 1 / fps);
            expect(s.mode, MotionMode.grounded, reason: '$name $storm');
            if (i < 4 * fps) continue; // Que se acomode.
            low = math.min(low, off());
            high = math.max(high, off());
          }
          // ignore: avoid_print
          print('$name $fps tormenta $storm: ${low.toStringAsFixed(3)} '
              'a ${high.toStringAsFixed(3)} u del agua');
          expect(high - low, lessThan(0.06), reason: '$name, $storm');
        }
      });
    }
  }
}
