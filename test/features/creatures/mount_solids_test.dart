import 'dart:math' as math;
import 'dart:typed_data';

import 'package:alas_del_reino/features/creatures/domain/creature_family.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_genome.dart';
import 'package:alas_del_reino/features/creatures/domain/mount_tuning.dart';
import 'package:alas_del_reino/features/flight/domain/flight_input.dart';
import 'package:alas_del_reino/features/flight/domain/flight_physics.dart';
import 'package:alas_del_reino/features/flight/domain/flight_state.dart';
import 'package:alas_del_reino/features/flight/domain/flight_world.dart';
import 'package:alas_del_reino/features/mount/domain/bird.dart';
import 'package:alas_del_reino/features/scenery/domain/scenery_obstacles.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// `criaturas.md` §7.3.5: montado en una de tierra no se atraviesan
/// rocas, troncos ni cercas: ni con la silla, ni con las patas, ni con
/// el pecho o la grupa (la cabeza va lejos de la silla).

const _r = 12500.0;

/// Suelo liso (radio [_r]) con formas sólidas.
class Yard implements FlightWorld {
  Yard(List<Obstacle> shapes) {
    final out = <double>[];
    for (final o in shapes) {
      o.writeTo(out);
    }
    obstacles.put('x', Float32List.fromList(out));
  }

  final obstacles = SceneryObstacles();

  @override
  double get seaRadius => _r - 10;
  @override
  double surfaceRadius(Vector3 d) => _r;
  @override
  double floorRadius(Vector3 d) => _r;
  @override
  bool isWater(Vector3 d) => false;
  @override
  double updraft(Vector3 p) => 0;
  @override
  Vector3? obstaclePush(Vector3 p, double r) => obstacles.push(p, r);
}

final _up = Vector3(0, 1, 0);

/// Un punto a (x, alto, z) sobre el suelo.
Vector3 at(double x, double h, double z) => Vector3(x, _r + h, z);

Obstacle trunk(double x, double z) =>
    Obstacle(at(x, 1.5, z), _up, 0.3, halfLength: 1.5);
Obstacle rock(double x, double z) =>
    Obstacle(at(x, 0.4, z), _up, 1.0, squash: 0.7);

/// Como la del corral: ~0,34 u de alto, larga.
Obstacle fence(double x) =>
    Obstacle(at(x, 0.25, 0), Vector3(0, 0, 1), 0.09, halfLength: 30);

/// Lo que más quedó adentro (de lado) alguna esfera del cuerpo montado,
/// corriendo 6 s hacia +x; y dónde quedó.
({double inside, double x}) gallop(FlightTuning t, Yard w) {
  final p = FlightPhysics(
    world: w,
    abilities: walkerAbilities,
    tuning: t,
    canFly: false,
  );
  final s = FlightState(
    position: at(0, t.groundOffset, 0),
    forward: Vector3(1, 0, 0),
  );
  double side(Vector3 q, double r) {
    final push = w.obstaclePush(q, r);
    if (push == null) return 0;
    final up = q.normalized();
    return (push - up * push.dot(up)).length;
  }

  var inside = 0.0;
  for (var i = 0; i < 6 * 120; i++) {
    p.step(s, FlightInput(walk: Vector3(1, 0, 0), boost: true), 1 / 120);
    final up = s.position.normalized();
    final f = s.forward - up * s.forward.dot(up);
    if (f.length2 > 1e-9) f.normalize();
    // Silla, y pecho y grupa a media altura y abajo. (La esfera de patas
    // bajo la silla la prueba `farm_collision_test`.)
    final each = [side(s.position, t.bodyRadius)];
    for (final h in [
      math.max(0.0, t.groundOffset - t.bodyRadius) * 0.5,
      t.groundOffset - math.min(t.bodyRadius, FlightPhysics.chestKnee),
    ]) {
      final c = s.position - up * h;
      each
        ..add(side(c + f * t.chestReach, t.bodyRadius))
        ..add(side(c - f * (t.chestReach * 0.8), t.bodyRadius));
    }
    inside = math.max(inside, each.reduce(math.max));
  }
  return (inside: inside, x: s.position.x);
}

void main() {
  final land = codexSpecies.where((s) => s.mount == MountKind.land).toList()
    ..sort((a, b) => a.maxSize.compareTo(b.maxSize));
  final mounts = [
    CreatureGenome(land.first, 1),
    CreatureGenome(land.last, 1),
  ];

  test('las de tierra y anfibias prueban el pecho', () {
    for (final s in codexSpecies) {
      if (s.mount != MountKind.land && s.mount != MountKind.amphibious) {
        continue;
      }
      final g = CreatureGenome(s, 1);
      expect(MountTuning.forGenome(g)!.chestReach,
          closeTo(0.4 * g.spineLength, 1e-9));
    }
  });

  for (final g in mounts) {
    final t = MountTuning.forGenome(g)!;
    final name = g.species.name;

    test('$name: un tronco de frente, no lo atraviesa', () {
      final r = gallop(t, Yard([trunk(6, 0.1)]));
      expect(r.inside, lessThan(0.03));
    });

    test('$name: una roca, no la atraviesa', () {
      final r = gallop(t, Yard([rock(6, 0.2)]));
      expect(r.inside, lessThan(0.03));
    });

    test('$name: una cerca, no pasa', () {
      final r = gallop(t, Yard([fence(6)]));
      expect(r.inside, lessThan(0.03));
      // Ni la cabeza: el pecho va chestReach por delante.
      expect(r.x + t.chestReach, lessThan(6));
    });
  }

  test('sin pecho (como antes), la cabeza entraba en la cerca', () {
    final g = mounts.last;
    final t = MountTuning.forGenome(g)!;
    final old = FlightTuning(
      walkSpeed: t.walkSpeed,
      runSpeed: t.runSpeed,
      groundOffset: t.groundOffset,
      bodyRadius: t.bodyRadius,
      stepDownToFall: t.stepDownToFall,
      faceTurnRate: t.faceTurnRate,
    );
    final r = gallop(old, Yard([fence(6)]));
    expect(r.x + t.chestReach, greaterThan(6));
  });
}
