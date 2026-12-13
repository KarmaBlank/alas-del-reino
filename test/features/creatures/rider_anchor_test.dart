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

/// Un llano con agua de [depth] u sobre el fondo (0: seco).
class _Pond implements FlightWorld {
  _Pond(this.depth);
  static const r = 400.0;
  final double depth;
  @override
  double get seaRadius => depth > 0 ? r + depth : r - 5;
  @override
  double surfaceRadius(Vector3 d) => r + depth;
  @override
  double floorRadius(Vector3 d) => r;
  @override
  bool isWater(Vector3 d) => depth > 0;
  @override
  double updraft(Vector3 p) => 0;
  @override
  Vector3? obstaclePush(Vector3 p, double r) => null;
}

/// Lo alto del jinete sobre el fondo según la física montada.
double riderHeight(CreatureGenome g, double depth) {
  final t = MountTuning.forGenome(g)!;
  final p = FlightPhysics(world: _Pond(depth), tuning: t, canFly: false);
  final s = FlightState(
    position: Vector3(0, _Pond.r + depth + t.groundOffset, 0),
    forward: Vector3(1, 0, 0),
  );
  for (var i = 0; i < 180; i++) {
    p.step(s, const FlightInput(), 1 / 60);
  }
  return s.position.length - _Pond.r;
}

/// Lo alto de la silla (donde va la cadera del jinete) sobre el fondo,
/// con el cuerpo de verdad quieto y montado.
({double height, bool swimming}) saddleHeight(CreatureGenome g, double depth) {
  final b = CreatureBody(
    g,
    position: Vector3.zero(),
    ground: LocalGround(waterHeight: depth),
  )..ridden = true;
  for (var i = 0; i < 60 * 8; i++) {
    b.step(1 / 60);
  }
  final pos = Vector3.zero(), up = Vector3.zero(), fwd = Vector3.zero();
  b.saddleFrom(b.frames, pos, up, fwd, gap: TravelerBody.saddleGap);
  return (height: pos.y, swimming: b.swimming);
}

void main() {
  // `criaturas.md` §7.3.10: el jinete va siempre pegado al lomo, con el
  // mismo anclaje en tierra, vadeando y nadando. Lo que el juego corre
  // al jinete para sentarlo (`_seatRider`) tiene un tope de 0,6 × el
  // tamaño: si la física lo deja más lejos, se ve flotando.
  final mounts = [
    for (final s in codexSpecies)
      if (s.implemented &&
          s.legCount >= 2 &&
          s.plan != BodyPlan.bird &&
          (s.mount == MountKind.land || s.mount == MountKind.amphibious))
        s,
  ];
  test('hay terrestres y anfibias para probar', () {
    expect(mounts.where((s) => s.mount == MountKind.land), isNotEmpty);
    expect(mounts.where((s) => s.mount == MountKind.amphibious), isNotEmpty);
  });

  for (final s in mounts) {
    test(
      '${s.name}: el jinete pegado al lomo en tierra, vadeando y nadando',
      () {
        final g = CreatureGenome(s, 1);
        final dry = saddleHeight(g, 0).height - riderHeight(g, 0);
        final cases = <(String, double)>[
          ('tierra', 0),
          ('vadeando', 0.5 * g.legLength * 0.85),
          // Lo hondo que nada (las terrestres solo si caen: el agua honda es
          // un muro para ellas).
          ('nadando', 3 * g.legLength + 2 * g.size + 1),
        ];
        for (final (name, depth) in cases) {
          final body = saddleHeight(g, depth);
          if (name == 'nadando') expect(body.swimming, isTrue, reason: name);
          final gap = body.height - riderHeight(g, depth);
          // Nunca más lejos del lomo que en tierra (lo de tierra lo corrige
          // el asiento): antes, nadando, quedaba la silla de pie entera
          // arriba (~0,85 × las patas) y se veía flotando.
          expect(
            gap.abs(),
            lessThan(dry.abs() + 0.04 * g.size + 0.01),
            reason:
                '${s.name} $name: silla − jinete ${gap.toStringAsFixed(3)}'
                ' (en tierra ${dry.toStringAsFixed(3)})',
          );
          // Y siempre dentro de lo que el asiento corrige.
          expect(gap.abs(), lessThan(0.6 * g.size), reason: '${s.name} $name');
        }
      },
    );
  }
}
