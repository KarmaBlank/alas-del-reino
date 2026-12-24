import 'package:alas_del_reino/features/creatures/domain/creature_family.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_flight.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_genome.dart';
import 'package:alas_del_reino/features/creatures/domain/mount_tuning.dart';
import 'package:alas_del_reino/features/flight/domain/flight_input.dart';
import 'package:alas_del_reino/features/flight/domain/flight_physics.dart';
import 'package:alas_del_reino/features/flight/domain/flight_state.dart';
import 'package:alas_del_reino/features/flight/domain/flight_world.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// Un llano seco.
class _Flat implements FlightWorld {
  static const r = 400.0;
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

/// Montada, cae desde [height] u corriendo hacia adelante: lo más rápido
/// que baja después de los primeros 2 s y lo que avanza hasta el suelo.
({double sink, double distance}) cliffJump(SpeciesDef s, double height) {
  final g = CreatureGenome(s, 1);
  final t = MountTuning.forGenome(g)!;
  final p = FlightPhysics(world: _Flat(), tuning: t, canFly: false);
  final start = Vector3(0, _Flat.r + t.groundOffset + height, 0);
  final st = FlightState(
    position: start.clone(),
    forward: Vector3(1, 0, 0),
    mode: MotionMode.falling,
    speed: t.runSpeed,
  )..hop = true;
  var sink = 0.0;
  for (var i = 0; i < 60 * 60 && st.isFalling; i++) {
    p.step(st, const FlightInput(), 1 / 60);
    // El planeo ya asentado (desde los 3 s): al abrir las alas frena
    // de una caída más rápida (`criaturas.md` §20.4).
    if (i > 180) sink = sink < -st.climb ? -st.climb : sink;
  }
  final a = start.normalized(), b = st.position.normalized();
  return (sink: sink, distance: a.angleTo(b) * _Flat.r);
}

void main() {
  // `criaturas.md` §17.13: toda parte del cuerpo tiene una función que se
  // ve. Las alas: vuela (en la pelea, `CreatureFlight`) o planea montada.
  test('toda criatura con alas vuela o planea', () {
    final useless = [
      for (final s in codexSpecies)
        if (s.wings &&
            s.plan != BodyPlan.manta &&
            !CreatureFlight.canFly(s) &&
            !MountTuning.glides(s))
          s.name,
    ];
    expect(useless, isEmpty);
  });

  final gliders = [
    for (final s in codexSpecies)
      if (s.implemented && MountTuning.glides(s)) s,
  ];
  final plain = codexSpecies.firstWhere(
    (s) => s.implemented && s.mount == MountKind.land && !s.wings,
  );

  // La lista clásica (`criaturas.md` §20.8): la Esfinge menor planea; el
  // Caballo alado, el Grifo, el León alado y el Toro alado vuelan.
  test('hay monturas que planean', () {
    expect(gliders.map((s) => s.number), containsAll([58]));
  });

  test('las clásicas aladas vuelan con jinete', () {
    final flyers = [
      for (final s in codexSpecies)
        if (MountTuning.flies(s)) s.number,
    ];
    expect(flyers, containsAll([68, 70, 134, 135]));
  });

  for (final s in gliders) {
    test('${s.name} montada salta de 30 u y baja planeando', () {
      final g = cliffJump(s, 30);
      final w = cliffJump(plain, 30);
      expect(g.sink, lessThan(MountTuning.glideSink + 0.1), reason: s.name);
      expect(w.sink, greaterThan(8), reason: plain.name);
      // Llega mucho más lejos que una sin alas.
      expect(g.distance, greaterThan(3 * w.distance), reason: s.name);
    });
  }

  test('un salto en el llano no planea (no se queda flotando)', () {
    final s = gliders.first;
    final t = MountTuning.forGenome(CreatureGenome(s, 1))!;
    final p = FlightPhysics(world: _Flat(), tuning: t, canFly: false);
    final st = FlightState(
      position: Vector3(0, _Flat.r + t.groundOffset, 0),
      forward: Vector3(1, 0, 0),
    );
    p.step(st, const FlightInput(action: true), 1 / 60);
    var frames = 0;
    while (!st.isGrounded && frames < 600) {
      p.step(st, const FlightInput(), 1 / 60);
      frames++;
    }
    // Lo mismo que sin alas: 2 × subida / gravedad ≈ 1,3 s.
    expect(frames / 60, lessThan(2 * t.jumpLift / t.gravity + 0.2));
  });
}
