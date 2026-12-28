import 'package:alas_del_reino/features/dungeons/data/temple_site.dart';
import 'package:alas_del_reino/features/dungeons/domain/dungeon_field.dart';
import 'package:alas_del_reino/features/dungeons/domain/temple_plan.dart';
import 'package:alas_del_reino/features/flight/domain/flight_input.dart';
import 'package:alas_del_reino/features/flight/domain/flight_physics.dart';
import 'package:alas_del_reino/features/flight/domain/flight_state.dart';
import 'package:alas_del_reino/features/flight/domain/flight_world.dart';
import 'package:alas_del_reino/features/scenery/domain/scenery_obstacles.dart';
import 'package:alas_del_reino/features/villages/data/folk_records.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// El foso con sus choques de verdad y el fondo a [bottom].
class _Pit implements FlightWorld {
  _Pit(this.obstacles, this.bottom);
  final SceneryObstacles obstacles;
  final double bottom;

  @override
  double get seaRadius => bottom - 100;
  @override
  double surfaceRadius(Vector3 d) => bottom;
  @override
  double floorRadius(Vector3 d) => bottom;
  @override
  bool isWater(Vector3 d) => false;
  @override
  double updraft(Vector3 p) => 0;
  @override
  Vector3? obstaclePush(Vector3 p, double r) => obstacles.push(p, r);
}

/// Los bordes no dejan a nadie colgado (`mazmorras.md` §2.3).
void main() {
  test('quien salta corto cae al fondo del foso', () {
    final site = TempleSite(
      DungeonSite(
        id: 77,
        center: Vector3(0, 1, 0),
        yaw: 0.3,
        floor: 12560,
        steps: 5,
        skirt: 5,
      ),
      12500,
    );
    const room = TempleRoom.foso;
    final built = FolkBuilt(
      site.village,
      room.index,
      site.village.plans[room.index],
      12500,
    );
    final world = _Pit(
      SceneryObstacles()..put('foso', built.solids((x, z) => -1e3)),
      12560 - TemplePlan.podium * TemplePlan.l,
    );
    const t = FlightTuning.traveler;
    final hung = <String>[];
    for (final x in [0.6, 2.0, 4.55, 5.25]) {
      for (var k = 0; k < 40; k++) {
        final z = room.start + 1.1 + k * 0.3;
        for (final speed in [0.0, 2.2]) {
          final s = FlightState(
            position: site.world((x: x, z: z * TemplePlan.c, h: 0.1)),
            forward: site.frame.north.clone(),
            speed: speed,
            mode: MotionMode.falling,
          )..hop = true;
          final p = FlightPhysics(world: world, tuning: t, canFly: false);
          for (var i = 0; i < 360 && !s.isGrounded; i++) {
            p.step(s, FlightInput.none, 1 / 120);
          }
          final h = site.local(s.position).h;
          // Encima de un pilar o del piso lo sostiene su piso, no el choque.
          if (!s.isGrounded && h < -0.05) hung.add('$x/$z a $speed: $h');
        }
      }
    }
    expect(hung, isEmpty);
  });
}
