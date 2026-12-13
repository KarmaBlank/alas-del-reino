import 'dart:math' as math;

import 'package:alas_del_reino/features/creatures/domain/body/creature_body.dart';
import 'package:alas_del_reino/features/creatures/domain/body/verlet_chain.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_family.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_genome.dart';
import 'package:alas_del_reino/features/creatures/domain/mount_tuning.dart';
import 'package:alas_del_reino/features/flight/domain/flight_input.dart';
import 'package:alas_del_reino/features/flight/domain/flight_physics.dart';
import 'package:alas_del_reino/features/flight/domain/flight_state.dart';
import 'package:alas_del_reino/features/flight/domain/flight_world.dart';
import 'package:alas_del_reino/features/mount/domain/bird.dart';
import 'package:alas_del_reino/features/mount/domain/bird_genome.dart';
import 'package:alas_del_reino/features/player/domain/traveler_body.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// Un llano seco y enorme (casi plano a la escala de un giro).
class _Flat implements FlightWorld {
  static const r = 20000.0;
  @override
  double get seaRadius => r - 5;
  @override
  double surfaceRadius(Vector3 d) => r;
  @override
  double floorRadius(Vector3 d) => r;
  @override
  bool isWater(Vector3 d) => false;
  @override
  double updraft(Vector3 p) => 0;
  @override
  Vector3? obstaclePush(Vector3 p, double r) => null;
}

const _dt = 1 / 60;

/// La física del jinete montado en [g] (como en el juego).
FlightPhysics mounted(CreatureGenome g) => FlightPhysics(
  world: _Flat(),
  tuning: MountTuning.forGenome(g)!,
  abilities: MountTuning.abilities(g)!,
);

/// La del ave montada.
FlightPhysics bird(BirdGenome g) =>
    FlightPhysics(world: _Flat(), tuning: g.tuning, abilities: birdAbilities);

double altitude(FlightState s) => s.position.length - _Flat.r;

/// El radio de giro más cerrado (u): A apretada a la rapidez a la que se
/// asienta, con la nariz derecha, a medias arriba o del todo arriba.
double minTurnRadius(FlightPhysics p) {
  var best = double.infinity;
  for (final pitch in const [0.0, 0.5, 1.0]) {
    final s = FlightState(
      position: Vector3(0, _Flat.r + 150, 0),
      forward: Vector3(1, 0, 0),
      mode: MotionMode.airborne,
      speed: p.tuning.cruiseSpeed,
    );
    final input = FlightInput(turn: 1, pitch: pitch);
    for (var i = 0; i < 60 * 8; i++) {
      p.step(s, input, _dt);
    }
    // Una vuelta entera (o más) en planta: el radio es la mitad del
    // ancho de la huella.
    final up = s.position.normalized();
    final e1 = up.cross(Vector3(0, 0, 1))..normalize();
    final e2 = up.cross(e1)..normalize();
    var lo1 = double.infinity, hi1 = -double.infinity;
    var lo2 = double.infinity, hi2 = -double.infinity;
    for (var i = 0; i < 60 * 30; i++) {
      p.step(s, input, _dt);
      final a = s.position.dot(e1), b = s.position.dot(e2);
      lo1 = math.min(lo1, a);
      hi1 = math.max(hi1, a);
      lo2 = math.min(lo2, b);
      hi2 = math.max(hi2, b);
    }
    best = math.min(best, (hi1 - lo1 + hi2 - lo2) / 4);
  }
  return best;
}

/// Despega desde el suelo con [flaps] aletazos (Espacio cada vez que
/// rinde) yendo a [speed] u/s; después, nariz derecha y sin teclas. Si
/// a los 6 s sigue en el aire y pasó de 4 u de alto.
bool takesOff(CreatureGenome g, {required int flaps, required double speed}) {
  final p = mounted(g);
  final s = FlightState(
    position: Vector3(0, _Flat.r + p.tuning.groundOffset, 0),
    forward: Vector3(1, 0, 0),
    speed: speed,
  );
  var done = 0, top = 0.0;
  var last = 0.0;
  for (var i = 0; i < 60 * 6; i++) {
    final press = done < flaps && i.isEven;
    p.step(s, FlightInput(action: press, pitch: 0), _dt);
    if (s.flapPower > last + 1) done++;
    last = s.flapPower;
    top = math.max(top, altitude(s));
  }
  return !s.isGrounded && top > 4;
}

void main() {
  // `criaturas.md` §17.13.1: las 5 monturas aladas vuelan alto como las
  // aves; lo que cambia es la agilidad.
  final heavy = [
    for (final s in codexSpecies)
      if (s.implemented && MountTuning.flies(s)) s,
  ];

  test('son las 5 monturas de tierra con alas', () {
    expect(heavy.map((s) => s.number), unorderedEquals([58, 68, 70, 134, 135]));
  });

  // El ave más grande: la de tamaño más parecido.
  var bigBird = BirdGenome.fromSeed(1);
  for (var seed = 2; seed < 400; seed++) {
    final b = BirdGenome.fromSeed(seed);
    if (b.size > bigBird.size) bigBird = b;
  }
  final birdRadius = minTurnRadius(bird(bigBird));

  for (final sp in heavy) {
    final g = CreatureGenome(sp, 1);

    test('${sp.name}: gira más abierto que un ave (> 1,8 ×)', () {
      final r = minTurnRadius(mounted(g));
      expect(r, greaterThan(1.8 * birdRadius),
          reason: '${sp.name} ${r.toStringAsFixed(1)} u, ave '
              '${birdRadius.toStringAsFixed(1)} u');
    });

    test('${sp.name}: sube a más de 220 u (el techo de las aves)', () {
      final p = mounted(g);
      expect(p.abilities.ceiling, birdAbilities.ceiling);
      final s = FlightState(
        position: Vector3(0, _Flat.r + p.tuning.groundOffset, 0),
        forward: Vector3(1, 0, 0),
        speed: p.tuning.runSpeed,
      );
      var top = 0.0;
      for (var i = 0; i < 60 * 240 && top < 220; i++) {
        p.step(s, FlightInput(action: i.isEven, pitch: 0.6, boost: true), _dt);
        top = math.max(top, altitude(s));
      }
      expect(top, greaterThan(220), reason: sp.name);
    });

    test('${sp.name}: despega con 2–3 aletazos', () {
      // Parada: uno no basta; tres sí. Al galope, dos.
      expect(takesOff(g, flaps: 1, speed: 0), isFalse, reason: sp.name);
      expect(takesOff(g, flaps: 3, speed: 0), isTrue, reason: sp.name);
      final run = MountTuning.forGenome(g)!.runSpeed;
      expect(takesOff(g, flaps: 2, speed: run), isTrue, reason: sp.name);
    });

    test('${sp.name}: envergadura ≥ 2,5 × el largo del cuerpo', () {
      final b = CreatureBody(
        g,
        position: Vector3.zero(),
        ground: LocalGround(),
      )..airborne = true;
      var span = 0.0;
      for (var i = 0; i < 60 * 4; i++) {
        b.step(_dt);
        if (i < 60 * 2) continue;
        final l = b.wingTriangles(-1, b.frames).expand((t) => [t.$1, t.$2, t.$3]);
        final r = b.wingTriangles(1, b.frames).expand((t) => [t.$1, t.$2, t.$3]);
        for (final a in l) {
          for (final c in r) {
            final d = a - c;
            span = math.max(span, math.sqrt(d.x * d.x + d.z * d.z));
          }
        }
      }
      expect(span, greaterThanOrEqualTo(2.5 * g.spineLength),
          reason: '${sp.name}: ${span.toStringAsFixed(2)} u de punta a '
              'punta, cuerpo ${g.spineLength.toStringAsFixed(2)} u');
    });

    test('${sp.name}: las alas plegadas no atraviesan al jinete', () {
      final b = CreatureBody(
        g,
        position: Vector3.zero(),
        ground: LocalGround(),
      )..ridden = true;
      for (var i = 0; i < 60 * 4; i++) {
        b.step(_dt);
      }
      final top = Vector3.zero(), up = Vector3.zero(), fwd = Vector3.zero();
      b.saddleFrom(b.frames, top, up, fwd);
      final right = up.cross(fwd)..normalize();
      final leg = TravelerBody.rideLeg(b.rideSection);
      var worst = double.infinity;
      for (final side in const [-1.0, 1.0]) {
        Vector3 model(Vector3 v) =>
            right * (v.x * side) + up * v.y + fwd * v.z;
        final hip = top +
            right * (TravelerBody.hipHalf * side) +
            up * TravelerBody.hipAboveBack;
        final knee = hip + model(leg.thigh) * TravelerBody.thigh;
        final foot = knee + model(leg.shin) * TravelerBody.shin;
        for (final w in [-1, 1]) {
          for (final t in b.wingTriangles(w, b.frames)) {
            for (final p in _samples(t)) {
              worst = math.min(worst, _toSegment(p, hip, knee));
              worst = math.min(worst, _toSegment(p, knee, foot));
            }
          }
        }
      }
      expect(worst, greaterThan(TravelerBody.thighRadius),
          reason: '${sp.name}: el ala queda a ${worst.toStringAsFixed(3)} u '
              'de una pierna');
    });
  }
}

/// Puntos de un triángulo: vértices, lados y adentro.
Iterable<Vector3> _samples((Vector3, Vector3, Vector3) t) sync* {
  const n = 6;
  for (var i = 0; i <= n; i++) {
    for (var j = 0; j <= n - i; j++) {
      final a = i / n, b = j / n;
      yield t.$1 * (1 - a - b) + t.$2 * a + t.$3 * b;
    }
  }
}

double _toSegment(Vector3 p, Vector3 a, Vector3 b) {
  final ab = b - a;
  final k = ((p - a).dot(ab) / ab.length2).clamp(0.0, 1.0);
  return (a + ab * k - p).length;
}
