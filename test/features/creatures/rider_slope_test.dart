import 'dart:math' as math;
import 'dart:typed_data';

import 'package:alas_del_reino/features/creatures/domain/body/creature_body.dart';
import 'package:alas_del_reino/features/creatures/domain/body/verlet_chain.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_family.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_genome.dart';
import 'package:alas_del_reino/features/creatures/domain/mount_tuning.dart';
import 'package:alas_del_reino/features/flight/domain/flight_input.dart';
import 'package:alas_del_reino/features/flight/domain/flight_physics.dart';
import 'package:alas_del_reino/features/flight/domain/flight_state.dart';
import 'package:alas_del_reino/features/flight/domain/flight_world.dart';
import 'package:alas_del_reino/features/player/domain/traveler_body.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

const _r = 400.0;
const _dt = 1 / 60;

/// Terreno de prueba a lo largo de x: llano, una loma en pendiente,
/// escalones y bultos.
class _Rough implements FlightWorld {
  _Rough(this.kind);
  final String kind;

  double ground(Vector3 d) {
    final x = d.x * _r, z = d.z * _r;
    return switch (kind) {
      // Sube con pendiente 0,6 (31°) entre x = 2 y x = 12, y baja igual.
      'loma' =>
        (x < 2
            ? 0.0
            : x < 12
            ? (x - 2) * 0.6
            : x < 22
            ? 6 - (x - 12) * 0.6
            : 0.0),
      // De costado: la pendiente cruza el camino (sube en z).
      'ladera' => z * 0.6,
      // Escalones de 0,35 u cada 2 u.
      'escalones' => (x / 2).floor().clamp(0, 8) * 0.35,
      'llano' => 0.0,
      // Bultos irregulares.
      _ => 0.4 * math.sin(x * 1.3) * math.cos(z * 0.9 + x * 0.4),
    };
  }

  @override
  double get seaRadius => _r - 50;
  @override
  double surfaceRadius(Vector3 d) => _r + ground(d);
  @override
  double floorRadius(Vector3 d) => _r + ground(d);
  @override
  bool isWater(Vector3 d) => false;
  @override
  double updraft(Vector3 p) => 0;
  @override
  Vector3? obstaclePush(Vector3 p, double r) => null;
}

/// Montado y corriendo por [kind] como en el juego (física del jinete,
/// el cuerpo llevado como en `CreatureController._carry` y el asiento
/// como en `_seatRider`). Devuelve el mayor corrimiento que necesita el
/// jinete para quedar en la silla (u, sin tope) y cuánto tiempo pasa más
/// lejos que el tope que el juego corrige.
({double worst, double overFor, double vert, double horiz}) ride(
  SpeciesDef s,
  String kind, {
  double seconds = 6,
  bool jump = false,
}) {
  final g = CreatureGenome(s, 1);
  final t = MountTuning.forGenome(g)!;
  final world = _Rough(kind);
  final p = FlightPhysics(world: world, tuning: t, canFly: false);
  final dir = Vector3(0, 1, 0);
  final rider = FlightState(
    position: dir * (world.surfaceRadius(dir) + t.groundOffset),
    forward: Vector3(1, 0, 0),
  );
  final seat = MountTuning.saddleHeight(g);
  LocalGround groundAt(Vector3 at, [double reach = 0.6]) => LocalGround.fit(
    at,
    (q) {
      final e = q.normalized();
      return e * world.floorRadius(e);
    },
    up: at.normalized(),
    reach: reach,
  );
  final b =
      CreatureBody(
          g,
          position: rider.position - dir * seat,
          heading: Vector3(1, 0, 0),
          ground: groundAt(rider.position),
        )
        ..groundSource = ((probe, reach) => groundAt(probe, reach))
        ..footQuery = ((q) {
          final d = q.normalized();
          return d * world.floorRadius(d);
        });

  void carry() {
    final up = rider.position.normalized();
    final target = rider.position - up * seat;
    final fwd = rider.forward - up * rider.forward.dot(up);
    if (fwd.length2 > 1e-8) fwd.normalize();
    final gap = target - b.saddleSpine;
    gap.sub(up * gap.dot(up));
    if (gap.length > 3) {
      b.teleport(b.center + gap);
      return;
    }
    final err = b.rideError(target, fwd)..sub(up * 0);
    err.sub(up * err.dot(up));
    final v = rider.velocity.clone();
    v.sub(up * v.dot(up));
    b
      ..ridden = true
      ..accelScale = 6
      ..desiredVelocity.setFrom(v + err * 6)
      ..faceTarget = b.center + fwd * 10
      ..lookTarget = b.headPosition + fwd * 5;
  }

  for (var i = 0; i < 120; i++) {
    p.step(rider, const FlightInput(), _dt);
    carry();
    b.step(_dt);
  }
  final frames = Float64List(b.frames.length);
  final seatP = Vector3.zero(), seatUp = Vector3.zero(), seatF = Vector3.zero();
  var worst = 0.0, over = 0.0, vert = 0.0, horiz = 0.0;
  final steps = (seconds / _dt).round();
  for (var i = 0; i < steps; i++) {
    final hop = jump && i % 90 == 10;
    p.step(
      rider,
      FlightInput(walk: Vector3(1, 0, 0), boost: true, action: hop),
      _dt,
    );
    carry();
    b.step(_dt);
    // Como `_seatRider`.
    final up = rider.position.normalized();
    final air = rider.position.length - (world.surfaceRadius(up) + seat);
    b.lift = math.max(0.0, air);
    frames.setAll(0, b.frames);
    if (air > 0.005) {
      for (var o = 0; o + 2 < frames.length; o += 12) {
        frames[o] += up.x * air;
        frames[o + 1] += up.y * air;
        frames[o + 2] += up.z * air;
      }
    }
    b.saddleFrom(frames, seatP, seatUp, seatF, gap: TravelerBody.saddleGap);
    final d = seatP - rider.position;
    final shift = d.length;
    if (i > 30) {
      if (shift > worst) {
        vert = d.dot(up);
        horiz = (d - up * d.dot(up)).dot(rider.forward.normalized());
      }
      worst = math.max(worst, shift);
      if (shift > 0.6 * g.size) over += _dt;
    }
  }
  return (worst: worst, overFor: over, vert: vert, horiz: horiz);
}

void main() {
  // `criaturas.md` §7.3.11: montado, el jinete va siempre en la silla
  // (dueño, obra-v3): en lomas, escalones, bultos y saltos, corriendo a
  // todo galope. Lo que el juego corre al jinete para sentarlo tiene un
  // tope de 0,6 × el tamaño (`_seatRider`): más lejos se veía despegado.
  final mounts = [
    for (final s in codexSpecies)
      if (s.implemented &&
          s.legCount >= 2 &&
          s.plan != BodyPlan.bird &&
          (s.mount == MountKind.land || s.mount == MountKind.amphibious))
        s,
  ];
  for (final s in mounts) {
    test('${s.name}: el jinete no se despega en lomas, escalones y saltos', () {
      final g = CreatureGenome(s, 1);
      for (final (k, jump) in const [
        ('llano', false),
        ('loma', false),
        ('escalones', false),
        ('bultos', false),
        ('loma', true),
      ]) {
        final r = ride(s, k, jump: jump);
        expect(
          r.worst,
          lessThan(0.6 * g.size),
          reason:
              '${s.name} $k${jump ? ' saltando' : ''}: silla a '
              '${r.worst.toStringAsFixed(2)} u del jinete '
              '(v ${r.vert.toStringAsFixed(2)}, h ${r.horiz.toStringAsFixed(2)})',
        );
      }
    });
  }
}
