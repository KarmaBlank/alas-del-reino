import 'dart:math' as math;

import 'package:alas_del_reino/features/creatures/domain/body/creature_body.dart';
import 'package:alas_del_reino/features/creatures/domain/body/verlet_chain.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_family.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_genome.dart';
import 'package:alas_del_reino/features/creatures/domain/mount_tuning.dart';
import 'package:alas_del_reino/features/creatures/domain/planet_codex.dart';
import 'package:alas_del_reino/features/flight/domain/flight_input.dart';
import 'package:alas_del_reino/features/flight/domain/flight_physics.dart';
import 'package:alas_del_reino/features/flight/domain/flight_state.dart';
import 'package:alas_del_reino/features/flight/domain/flight_world.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

const _r = 400.0;
const _dt = 1 / 60;

/// Tierra en x ≥ 0 (0,3 u sobre el mar) y el mar en x < 0, con playa en
/// pendiente (½) hasta [deep] u de hondo. Con [cove], en vez de eso una
/// bahía redonda de ese radio con centro en (−[cove], 0): la orilla es
/// curva y la cabeza toca tierra hacia varios lados.
class _Shore implements FlightWorld {
  _Shore(this.deep, {this.cove = 0});
  final double deep, cove;

  double ground(Vector3 d) {
    final x = d.x * _r, z = d.z * _r;
    if (cove > 0) {
      final from = math.sqrt((x + cove) * (x + cove) + z * z);
      return math.min(0.3, math.max(-deep, (from - cove) * 0.5));
    }
    if (x >= 0) return 0.3;
    return math.max(-deep, x * 0.5);
  }

  @override
  double get seaRadius => _r;
  @override
  double surfaceRadius(Vector3 d) => _r + math.max(ground(d), 0);
  @override
  double floorRadius(Vector3 d) => _r + ground(d);
  @override
  bool isWater(Vector3 d) => ground(d) <= 0;
  @override
  double updraft(Vector3 p) => 0;
  @override
  Vector3? obstaclePush(Vector3 p, double r) => null;
}

/// Montada y sin tocar nada junto a la orilla, de frente a ella: la física
/// del jinete y el cuerpo llevado como en `CreatureController._carry`.
/// [waves]: la lluvia y el viento mueven el agua bajo el cuerpo (± u).
({
  double turn,
  double gap,
  double above,
  double bodyTurn,
  double curl,
  double speed,
  double tailJump,
})
_idle(
  SpeciesDef s, {
  required double x,
  required double deep,
  required double minutes,
  double waves = 0,
  double cove = 0,
  double facing = 1,
  double preTurn = 0,
  double preSwim = 0,
}) {
  final g = CreatureGenome(s, 1);
  final t = MountTuning.forGenome(g)!;
  final world = _Shore(deep, cove: cove);
  final p = FlightPhysics(world: world, tuning: t, canFly: false);
  final dir = Vector3(x / _r, 1, 0)..normalize();
  final water = world.isWater(dir);
  final rider = FlightState(
    position: dir * (_r + math.max(0.0, world.ground(dir)) + t.groundOffset),
    forward: Vector3(facing, 0, 0),
  )..inWater = water;
  final seat = MountTuning.saddleHeight(g);
  final aquatic = s.aquatic;
  LocalGround groundAt(Vector3 at, double time, [double reach = 0.6]) {
    final d = at.normalized();
    final floor = world.floorRadius(d);
    final wave = waves * math.sin(time * 1.7) * math.sin(time * 0.37 + 1);
    // Como el mundo (`CreatureWorldAdapter.localGround`): el parche se
    // ajusta al fondo (en la playa, inclinado) y la hondura se mide donde
    // se consulta.
    final depth = world.surfaceRadius(d) - floor;
    return LocalGround.fit(
      at,
      (q) {
        final e = q.normalized();
        return e * world.floorRadius(e);
      },
      up: d,
      reach: reach,
      waterHeight: depth > 0 ? depth + wave : 0,
    );
  }

  final b = CreatureBody(
    g,
    position: rider.position - dir * seat,
    heading: Vector3(facing, 0, 0),
    ground: groundAt(rider.position, 0),
  );
  Vector3 gapOf() {
    final up = rider.position.normalized();
    final e = (rider.position - up * seat) - b.saddleSpine;
    if (!(aquatic && b.rideInWater)) e.sub(up * e.dot(up));
    return e;
  }

  void carry() {
    final up = rider.position.normalized();
    // Como `_carry`: la de agua, por la cabeza solo nadando.
    final aquatic = s.aquatic && b.rideInWater;
    final gap = gapOf();
    if (gap.length > 3) {
      b.teleport(b.center + gap);
      return;
    }
    final fwd = rider.forward - up * rider.forward.dot(up);
    if (fwd.length2 > 1e-8) fwd.normalize();
    // Como `_carry`: las nadadoras, por la cabeza (`rideError`).
    final err = b.rideError(
      rider.position - up * seat,
      aquatic ? rider.forward.normalized() : fwd,
    );
    if (!aquatic) err.sub(up * err.dot(up));
    final v = rider.velocity.clone();
    if (!aquatic) v.sub(up * v.dot(up));
    b
      ..ridden = true
      ..accelScale =
          6 // como `CreatureController._mount`
      ..desiredVelocity.setFrom(v + err * 6)
      ..faceTarget = b.center + (aquatic ? rider.forward : fwd) * 10
      ..lookTarget = b.headPosition + fwd * 5;
  }

  // Que se acomode.
  for (var i = 0; i < 120; i++) {
    carry();
    b.step(_dt);
  }
  var time = 0.0;
  b
    ..groundSource = ((probe, reach) => groundAt(probe, time, reach))
    // Los eslabones lejos del parche miden el suelo real (como el juego).
    ..footQuery = ((p) {
      final d = p.normalized();
      return d * world.floorRadius(d);
    });
  // Como en el juego antes de quedarse quieta: gira [preTurn] rad en el
  // lugar (2 s) y nada [preSwim] s hacia donde quedó mirando.
  final up0 = rider.position.normalized();
  final turnSteps = (2 / _dt).round();
  for (var i = 0; i < turnSteps && preTurn != 0; i++) {
    time += _dt;
    rider.forward = Quaternion.axisAngle(
      up0,
      preTurn / turnSteps,
    ).rotated(rider.forward)..normalize();
    p.step(rider, const FlightInput(), _dt);
    carry();
    b.step(_dt);
  }
  for (var i = 0; i < (preSwim / _dt).round(); i++) {
    time += _dt;
    final f = rider.forward - up0 * rider.forward.dot(up0);
    p.step(rider, FlightInput(walk: f.normalized()), _dt);
    carry();
    b.step(_dt);
  }
  final f0 = rider.forward.clone();
  final b0 = b.forward.clone();
  var gap = 0.0, above = 0.0, bodyTurn = 0.0, speed = 0.0, tailJump = 0.0;
  // La punta de cada cola (o de la columna, sin cola) en el paso anterior.
  List<Vector3> tips() => [
    for (final t in b.tails) t.point(t.count - 1),
    b.spine.point(b.spine.count - 1),
  ];
  var last = tips();
  var lastCenter = b.center.clone();
  final n = (minutes * 60 / _dt).round();
  for (var i = 0; i < n; i++) {
    time = i * _dt;
    p.step(rider, const FlightInput(), _dt);
    carry();
    b.step(_dt);
    final now = tips();
    // Desde los 20 s: lo que tiembla sin parar, no lo que se acomoda.
    if (i > 1200) {
      // Lo más que salta una punta en un paso, sin lo que se movió el
      // cuerpo entero (la cola quieta con el cuerpo quieto).
      for (var k = 0; k < now.length; k++) {
        final d = (now[k] - last[k]) - (b.center - lastCenter);
        tailJump = math.max(tailJump, d.length / _dt);
      }
    }
    last = now;
    lastCenter = b.center.clone();
    if (i > 600) {
      gap = math.max(gap, gapOf().length);
      speed = math.max(speed, b.speed);
      bodyTurn = math.max(
        bodyTurn,
        math.acos(b.forward.dot(b0).clamp(-1.0, 1.0)),
      );
      if (aquatic) {
        // Lo más que asoma un eslabón sobre el agua (en radios).
        for (var k = 0; k < b.spine.count; k++) {
          final q = b.spine.point(k);
          // A menos de dos radios de lo seco o de agua más baja que eso no
          // cuenta: ahí se apoya en el fondo o en la playa.
          final rr = 2 * b.spine.radii[k];
          bool shallow(Vector3 o) {
            final d = (q + o).normalized();
            return world.surfaceRadius(d) - world.floorRadius(d) < rr;
          }

          if ([
            Vector3.zero(),
            Vector3(rr, 0, 0),
            Vector3(-rr, 0, 0),
            Vector3(0, 0, rr),
            Vector3(0, 0, -rr),
          ].any(shallow)) {
            continue;
          }
          // Sobre el nivel del agua (el mar, en vertical real).
          final h = q.length - _r;
          above = math.max(above, h / b.spine.radii[k]);
        }
      }
    }
  }
  for (final v in b.frames) {
    expect(v.isFinite, isTrue, reason: s.name);
  }
  return (
    turn: math.acos(rider.forward.dot(f0).clamp(-1.0, 1.0)),
    gap: gap,
    above: above,
    bodyTurn: bodyTurn,
    curl: _curl(b),
    speed: speed,
    tailJump: tailJump,
  );
}

/// Lo que dobla la columna, sumando cada articulación (rad).
double _curl(CreatureBody b) {
  var sum = 0.0;
  for (var k = 2; k < b.spine.count; k++) {
    final a = (b.spine.point(k - 1) - b.spine.point(k - 2))..normalize();
    final c = (b.spine.point(k) - b.spine.point(k - 1))..normalize();
    sum += math.acos(a.dot(c).clamp(-1.0, 1.0));
  }
  return sum;
}

/// `criaturas.md` §7.3.8: montada y quieta, nunca gira sola, ni junto a la
/// orilla ni con lluvia (el dueño: «le pasa a todas las criaturas cuando
/// estás montado y te quedas quieto»).
void main() {
  SpeciesDef byName(String n) => codexSpecies.firstWhere((s) => s.name == n);
  const five = 5 * math.pi / 180;

  test('terrestre en llano, de frente al agua honda: 5 min quieta', () {
    for (final name in ['Carnero de tormenta', 'Oso de escarcha']) {
      final s = byName(name);
      final t = MountTuning.forGenome(CreatureGenome(s, 1))!;
      // Al borde de lo vadeable: la cabeza ya sobre el agua honda.
      // En tierra, de frente al agua honda: la cabeza ya sobre ella.
      final r = _idle(
        s,
        x: 0.3 * t.shoreReach,
        deep: 3,
        minutes: 5,
        facing: -1,
      );
      expect(r.turn, lessThan(five), reason: '$name jinete');
      expect(r.bodyTurn, lessThan(five), reason: '$name cuerpo');
      expect(
        r.gap,
        lessThan(0.1 + 0.6 * CreatureGenome(s, 1).size),
        reason: '$name silla',
      );
    }
  });

  for (final waves in [0.0, 0.25]) {
    test('acuática en agua ${waves > 0 ? 'con lluvia y viento' : 'calma'}, '
        'de frente a la orilla: 5 min quieta', () {
      for (final name in ['Guardián de la bahía', 'Manta del velo']) {
        final s = byName(name);
        final t = MountTuning.forGenome(CreatureGenome(s, 1))!;
        // Al pie de la playa (la cola y la cabeza llegan a lo bajo), en la
        // pendiente, y junto a la orilla de una bahía redonda.
        for (final (x, cove) in [
          (-7.0, 0.0),
          (-4.5, 0.0),
          (-0.3 * t.shoreReach, 2 * t.shoreReach),
        ]) {
          final r = _idle(
            s,
            x: x,
            deep: 3,
            minutes: 5,
            waves: waves,
            cove: cove,
          );
          expect(r.turn, lessThan(five), reason: '$name jinete');
          expect(r.bodyTurn, lessThan(five), reason: '$name cuerpo');
          // No sale del plano del agua: ningún eslabón asoma más que un
          // radio (los cuerpos flotan a ras).
          expect(r.above, lessThan(1.0), reason: '$name asoma');
          expect(
            r.gap,
            lessThan(0.1 + 0.6 * CreatureGenome(s, 1).size),
            reason: '$name silla',
          );
        }
      }
    });
  }

  // El dueño: el Guardián quieto montado quedaba enroscado en anillo y
  // daba vueltas (la cabeza orbitaba al jinete a ~5 u/s). Pasaba tras girar
  // en el lugar y nadar (volver hacia la orilla).
  test('acuática que gira en el lugar y nada: quieta se estira y no '
      'orbita', () {
    for (final name in ['Guardián de la bahía', 'Manta del velo']) {
      final s = byName(name);
      for (final (turn, swim) in [
        (math.pi, 3.0),
        (2.5, 1.0),
        (-math.pi / 2, 2.0),
      ]) {
        final r = _idle(
          s,
          x: -10,
          deep: 3,
          minutes: 5,
          preTurn: turn,
          preSwim: swim,
        );
        final why = '$name giro $turn nado $swim';
        // Recta o en una curva suave, nunca en anillo.
        expect(r.curl, lessThan(30 * math.pi / 180), reason: '$why curva');
        // Quieta de verdad: la cabeza no da vueltas.
        expect(r.speed, lessThan(0.3), reason: '$why rapidez');
        expect(r.turn, lessThan(five), reason: '$why jinete');
        expect(r.above, lessThan(1.0), reason: '$why asoma');
        expect(
          r.gap,
          lessThan(0.1 + 0.6 * CreatureGenome(s, 1).size),
          reason: '$why silla',
        );
      }
    }
  });

  // El dueño (0.5.4): «montura serpiente: montada y quieta, la cola se
  // levanta de golpe y tiembla». Las serpientes de agua de los planetas
  // tienen cola de 4 eslabones (las clásicas, no). §7.3.8.
  test('serpiente de agua de un planeta, montada y quieta: la cola no '
      'tiembla', () {
    final serpents = <SpeciesDef>[];
    for (var seed = 1; serpents.length < 6 && seed < 600; seed++) {
      for (final s in PlanetCodex.generate(seed).species) {
        if (s.plan == BodyPlan.serpent &&
            s.mount != MountKind.none &&
            s.tailCount > 0) {
          serpents.add(s);
          break;
        }
      }
    }
    expect(serpents, isNotEmpty);
    for (final s in serpents) {
      for (final x in [-10.0, -4.5, -1.0, 2.0]) {
        final r = _idle(s, x: x, deep: 3, minutes: 1);
        // Quieta, la punta de la cola se mece despacio (< 0,6 u/s), sin
        // contar lo que se mueve el cuerpo entero.
        expect(r.tailJump, lessThan(0.6), reason: '${s.name} x=$x');
        // En tierra y en lo hondo, quieta del todo (en la orilla misma, con
        // medio cuerpo en lo bajo, se mece un poco).
        if (x != -1.0) {
          expect(r.speed, lessThan(0.3), reason: '${s.name} x=$x quieta');
        }
      }
    }
  });
}
