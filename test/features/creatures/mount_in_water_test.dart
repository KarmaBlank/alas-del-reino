import 'dart:math' as math;

import 'package:alas_del_reino/features/creatures/domain/body/creature_body.dart';
import 'package:alas_del_reino/features/creatures/domain/body/verlet_chain.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_family.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_genome.dart';
import 'package:alas_del_reino/features/creatures/domain/mount_tuning.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

const _dt = 1 / 60;

/// `criaturas.md` §7.3.8: una montura con patas que entra al agua honda
/// (anfibia, o terrestre que cayó) nada estable: el cuello no se para, la
/// columna no se estira y el cuerpo sigue al jinete. Se la lleva como
/// montada (la velocidad del jinete más un resorte a la silla, como
/// `CreatureController._carry`, que la salta bajo el jinete si queda a
/// más de 3 u): 1 s en seco, el agua sube en 2 s y luego 17 s nadando,
/// girando a un lado y al otro a su giro de a pie, con paradas.
void main() {
  final mounts = [
    for (final s in codexSpecies)
      if (s.implemented &&
          s.rideable &&
          s.legCount >= 2 &&
          s.plan != BodyPlan.bird &&
          (s.mount == MountKind.land || s.mount == MountKind.amphibious))
        s,
  ];
  for (final s in mounts) {
    test('${s.name} montada en agua honda: estable', () {
      final r = _ride(s);
      expect(r.finite, isTrue, reason: s.name);
      // ignore: avoid_print
      print(
        '${s.name}: estira ${r.stretch.toStringAsFixed(2)} · rumbo '
        '${_deg(r.heading)}° · cuello ${_deg(r.neck)}°',
      );
      expect(r.stretch, lessThan(1.35), reason: s.name);
      expect(r.heading, lessThan(100 * math.pi / 180), reason: s.name);
      // Antes 67–73°: el cuerpo colgaba bajo la cabeza.
      expect(r.neck, lessThan(40 * math.pi / 180), reason: s.name);
    });
  }
}

String _deg(double a) => (a * 180 / math.pi).toStringAsFixed(0);

({bool finite, double stretch, double heading, double neck}) _ride(
  SpeciesDef s,
) {
  final g = CreatureGenome(s, 1);
  final ground = LocalGround();
  final deep = 4 * g.legLength + 1;
  final b = CreatureBody(g, position: Vector3.zero(), ground: ground);
  final seat = MountTuning.saddleHeight(g);
  final up = Vector3(0, 1, 0);
  final rider = b.saddleSpine + up * seat;
  var fwd = Vector3(0, 0, 1);
  final segLen = g.spineLength / math.max(1, b.spine.count - 1);
  final tuning = MountTuning.forGenome(g)!;
  final top = tuning.runSpeed * 0.35;
  // Gira como la montura (su giro a pie), a un lado y al otro.
  final rate = tuning.groundTurnRate;
  var stretch = 0.0, heading = 0.0, neck = 0.0, speed = 0.0;
  for (var i = 0; i < 20 * 60; i++) {
    final t = i / 60;
    ground.waterHeight = deep * ((t - 1) / 2).clamp(0.0, 1.0);
    // Anda 5 s de cada 7; andando, giros bruscos a un lado y al otro.
    final moving = t % 7 < 5;
    final turn = t < 4 || !moving ? 0.0 : (t % 3 < 1.5 ? rate : -rate);
    final a = turn * _dt;
    fwd = Vector3(
      fwd.x * math.cos(a) + fwd.z * math.sin(a),
      0,
      -fwd.x * math.sin(a) + fwd.z * math.cos(a),
    )..normalize();
    // Arranca y frena con su peso, como la física (`groundResponse`).
    speed +=
        ((moving ? top : 0.0) - speed) *
        math.min(1.0, tuning.groundResponse * _dt);
    final v = fwd * speed;
    rider
      ..addScaled(v, _dt)
      ..y = math.max(ground.waterHeight, b.saddleSpine.y) + seat;
    final err = (rider - up * seat) - b.saddleSpine;
    err.y = 0;
    // Como `_carry`: muy lejos, el cuerpo salta bajo el jinete.
    if (err.length > 3) b.teleport(b.center + err);
    b.desiredVelocity.setFrom(v + err * 6);
    b.faceTarget = b.center + fwd * 10;
    b.lookTarget = b.headPosition + fwd * 5;
    b.step(_dt);
    for (final x in b.frames) {
      if (!x.isFinite) {
        return (finite: false, stretch: 0, heading: 0, neck: 0);
      }
    }
    if (t < 3.5) continue; // mientras el agua sube
    final p = b.spine.pos;
    for (var k = 0; k + 1 < b.spine.count; k++) {
      final d = math.sqrt(
        math.pow(p[k * 3] - p[k * 3 + 3], 2) +
            math.pow(p[k * 3 + 1] - p[k * 3 + 4], 2) +
            math.pow(p[k * 3 + 2] - p[k * 3 + 5], 2),
      );
      stretch = math.max(stretch, d / segLen);
    }
    // El rumbo, andando y pasado el primer segundo tras una parada.
    if (moving && t % 7 > 1) {
      final bf = b.forward.clone()..y = 0;
      if (bf.length2 > 1e-6) {
        heading = math.max(
          heading,
          math.acos(bf.normalized().dot(fwd).clamp(-1.0, 1.0)),
        );
      }
    }
    // El cuello: cuánto sube el primer tramo sobre la horizontal.
    final dh = math.sqrt(math.pow(p[0] - p[3], 2) + math.pow(p[2] - p[5], 2));
    neck = math.max(neck, math.atan2(p[1] - p[4], dh));
  }
  return (finite: true, stretch: stretch, heading: heading, neck: neck);
}
