import 'package:alas_del_reino/features/flight/domain/flight_input.dart';
import 'package:alas_del_reino/features/flight/domain/flight_state.dart';
import 'package:alas_del_reino/features/mount/domain/bird.dart';
import 'package:alas_del_reino/features/mount/domain/bird_genome.dart';
import 'package:alas_del_reino/features/mount/domain/ride.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

import '../flight/flight_physics_test.dart' show FakeWorld, radius;

/// `mount.md` §19: a pie, retroceder contra el ave no mete al viajero (ni
/// su cámara de 1.ª persona) en las plumas.
void main() {
  /// Distancia en planta del viajero al eje cola–pecho del ave.
  double gap(RideState r) {
    final b = r.bird.body;
    final up = r.rider.up;
    final flat = b.position - r.rider.position;
    flat.sub(up * flat.dot(up));
    final fwd = (b.forward - up * b.forward.dot(up))..normalize();
    final s = r.bird.genome.size;
    final along = (-flat.dot(fwd)).clamp(-0.6 * s, 0.3 * s);
    return (flat + fwd * along).length;
  }

  for (final seed in [1, 3, 5, 8]) {
    test('semilla $seed: de espaldas contra el costado y la cola', () {
      final g = BirdGenome.fromSeed(seed);
      final ride = Ride(world: FakeWorld(), genome: g);
      final need =
          0.8 * g.bodyRadius +
          ride.walker.tuning.bodyRadius +
          Ride.birdCameraMargin;
      // Desde el costado (z) y desde atrás de la cola (−x).
      for (final from in [Vector3(0, 0, 1.5), Vector3(-1.8, 0, 0.1)]) {
        final dir = Vector3(0, radius, 0).normalized();
        final r = RideState(
          rider: FlightState(
            position:
                (Vector3(0, radius, 0) + from).normalized() *
                (radius + 1 + 0.12),
            forward: from.normalized(), // mira lejos del ave
          ),
          bird: BirdState(
            genome: g,
            body: FlightState(
              position: dir * (radius + 1 + g.groundOffset),
              forward: Vector3(1, 0, 0),
            ),
          ),
        );
        // S: camina hacia atrás (hacia el ave) 3 s.
        var minGap = double.infinity;
        for (var i = 0; i < 360; i++) {
          ride.step(r, FlightInput(walk: -from.normalized()), 1 / 120);
          minGap = minGap < gap(r) ? minGap : gap(r);
        }
        expect(minGap, greaterThan(need - 0.02), reason: 'desde $from');
      }
    });
  }
}
