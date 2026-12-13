import 'dart:math' as math;

import 'package:alas_del_reino/features/creatures/domain/body/creature_body.dart';
import 'package:alas_del_reino/features/creatures/domain/body/verlet_chain.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_brain.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_family.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_genome.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// Lomas: altura del suelo en (x, z). Pendientes de hasta ~35°.
double hills(double x, double z) =>
    2.6 * math.sin(x / 7.5) * math.cos(z / 9.0) +
    1.1 * math.sin((x + z) / 5.0) +
    0.5 * math.cos((x - 2 * z) / 3.7);

Vector3 groundAt(Vector3 p) => Vector3(p.x, hills(p.x, p.z), p.z);

final _up = Vector3(0, 1, 0);

/// Lo que más se mete un punto del cuerpo en el suelo (u, + = adentro).
/// Eslabones con su radio; pies, en su punto.
double sink(CreatureBody b) {
  var worst = -double.infinity;
  void at(double x, double y, double z, double r, String what) {
    final d = hills(x, z) - (y - r);
    if (d > worst) {
      worst = d;
      lastPart = what;
    }
  }

  var ci = 0;
  for (final c in [b.spine, ...b.tails]) {
    for (var i = 0; i < c.count; i++) {
      // El vientre que se ve: la malla achata el anillo del lomo a
      // r × 0,9 × 0,9 hacia abajo (`creature_mesh.dart`); la cola, no.
      final r = c.radii[i] * (ci == 0 ? bellyFlat : 1);
      at(
        c.pos[i * 3],
        c.pos[i * 3 + 1],
        c.pos[i * 3 + 2],
        r,
        '${ci == 0 ? 'columna' : 'cola'} $i/${c.count}',
      );
    }
    ci++;
  }
  for (var i = 0; i < b.feet.length; i++) {
    final p = b.feet[i].position;
    at(p.x, p.y, p.z, 0, 'pie $i${b.feet[i].swinging ? ' en el aire' : ''}');
  }
  return worst;
}

/// Cuánto del radio del lomo baja el vientre dibujado.
const bellyFlat = 0.81;

/// Qué parte se hundió más en la última medida.
String lastPart = '';

String worstPart = '';
double worstT = 0;

/// Una huida: arranca quieta y corre [seconds] s con giros al azar, a
/// [hz] (la banda de LOD). Devuelve lo que más se hundió.
double flee(
  SpeciesDef s,
  int seed, {
  required double hz,
  double seconds = 3,
  bool oldPlane = false,
}) {
  final rnd = math.Random(seed);
  final g = CreatureGenome(s, seed);
  final start = Vector3(
    rnd.nextDouble() * 200 - 100,
    0,
    rnd.nextDouble() * 200 - 100,
  );
  start.y = hills(start.x, start.z);
  final body = CreatureBody(
    g,
    position: start,
    ground: LocalGround.fit(start, groundAt, up: _up),
  )..footQuery = groundAt;
  if (!oldPlane) {
    body.groundSource = (p, reach) =>
        LocalGround.fit(p, groundAt, up: _up, reach: reach);
  }
  final brain = CreatureBrain(
    temperament: g.temperament,
    active: s.active,
    home: start,
    size: g.size,
    seed: seed,
  );
  final speed = brain.runSpeed * (0.8 + rnd.nextDouble() * 0.7);
  var heading = rnd.nextDouble() * 2 * math.pi;
  final dt = 1 / hz;
  var acc = 0.0;
  var worst = -double.infinity;
  // Quieta un momento (se asienta) y sale corriendo.
  for (var i = 0; i < (seconds * hz).round(); i++) {
    final t = i * dt;
    if (t > 0.3) {
      heading += (rnd.nextDouble() - 0.5) * 2.5 * dt;
      body.desiredVelocity.setValues(
        math.sin(heading) * speed,
        0,
        math.cos(heading) * speed,
      );
    }
    if (oldPlane) {
      // Como antes: un plano sin curvatura, a 10 Hz, donde estaba.
      acc += dt;
      if (acc >= 0.1) {
        acc = 0;
        final c = body.center;
        final f = LocalGround.fit(c, groundAt, up: _up);
        body.ground
          ..point.setFrom(f.point)
          ..normal.setFrom(f.normal);
      }
    }
    body.step(dt);
    // Como el controlador (§4.7): quieta, los pies buscan el suelo real.
    if (body.speed < 0.2) body.settleFeet();
    // Desde 0,5 s: a 15 Hz la cola todavía cae de la pose inicial al
    // arrancar (con las patas de §19.2 el cuerpo queda más alto).
    if (t > 0.5) {
      final d = sink(body);
      if (d > worst) {
        worst = d;
        worstPart = lastPart;
        worstT = t;
      }
    }
  }
  return worst;
}

/// `criaturas.md` §4.7.1: corriendo en lomas, nada atraviesa el suelo.
void main() {
  final runners = codexSpecies
      .where(
        (s) =>
            s.implemented &&
            s.plan != BodyPlan.bird &&
            !s.aquatic &&
            s.plan != BodyPlan.fish &&
            s.plan != BodyPlan.manta,
      )
      .toList();

  test('1000 huidas en lomas: ningún punto baja del suelo más de 0,02 u', () {
    expect(runners, isNotEmpty);
    var worst = -double.infinity;
    String? who;
    for (var i = 0; i < 1000; i++) {
      final s = runners[i % runners.length];
      final hz = const [60.0, 30.0, 15.0][i % 3];
      final d = flee(s, 1000 + i, hz: hz);
      if (d > worst) {
        worst = d;
        who = '${s.name} #$i a $hz Hz ($worstPart)';
      }
    }
    expect(worst, lessThanOrEqualTo(0.02), reason: 'peor: $who');
  });

  test('con el plano viejo a 10 Hz sí se hundían (la causa)', () {
    var worst = -double.infinity;
    for (var i = 0; i < 30; i++) {
      final s = runners[i % runners.length];
      worst = math.max(worst, flee(s, 1000 + i, hz: 60, oldPlane: true));
    }
    expect(worst, greaterThan(0.1));
  });

  test('el parche curvo sigue al terreno donde manda', () {
    final rnd = math.Random(7);
    const reach = 1.5, near = reach * CreatureBody.farShare;
    var curved = 0.0, flat = 0.0;
    for (var i = 0; i < 200; i++) {
      final c = Vector3(rnd.nextDouble() * 100, 0, rnd.nextDouble() * 100);
      final g = LocalGround.fit(c, groundAt, up: _up, reach: reach);
      final plane = LocalGround(point: g.point, normal: g.normal);
      for (var k = 0; k < 20; k++) {
        final a = rnd.nextDouble() * 2 * math.pi, d = rnd.nextDouble() * near;
        final p = c + Vector3(math.cos(a) * d, 0, math.sin(a) * d);
        p.y = hills(p.x, p.z);
        curved = math.max(curved, g.heightOf(p.x, p.y, p.z).abs());
        flat = math.max(flat, plane.heightOf(p.x, p.y, p.z).abs());
      }
    }
    expect(curved, lessThan(0.03));
    expect(flat, greaterThan(curved * 2)); // la curvatura sí ayuda
  });

  test('sin curvatura, heightOf es el plano de siempre', () {
    final g = LocalGround(point: Vector3(0, 1, 0), normal: Vector3(0, 1, 0));
    expect(g.heightOf(3, 2.5, -4), closeTo(1.5, 1e-12));
    final f = LocalGround(point: Vector3.zero())..setFrom(g);
    expect(f.heightOf(3, 2.5, -4), closeTo(1.5, 1e-12));
  });
}
