import 'dart:math' as math;

import 'package:alas_del_reino/features/colossi/domain/colossus_collider.dart';
import 'package:alas_del_reino/features/colossi/domain/colossus_kinds.dart';
import 'package:alas_del_reino/features/colossi/domain/colossus_plan.dart';
import 'package:alas_del_reino/features/colossi/domain/colossus_walker.dart';
import 'package:alas_del_reino/features/flight/domain/flight_input.dart';
import 'package:alas_del_reino/features/flight/domain/flight_physics.dart';
import 'package:alas_del_reino/features/flight/domain/flight_state.dart';
import 'package:alas_del_reino/features/flight/domain/flight_world.dart';
import 'package:alas_del_reino/features/mount/domain/bird.dart';
import 'package:alas_del_reino/features/scenery/domain/scenery_obstacles.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

const _r = 12500.0;

/// Suelo liso, el lomo del titán como suelo mientras se va encima y su
/// choque (como `PlanetFlightWorld`).
class _World implements FlightWorld {
  final obstacles = SceneryObstacles();
  double? Function(Vector3)? deck;

  @override
  double get seaRadius => _r - 10;
  @override
  double surfaceRadius(Vector3 d) => math.max(deck?.call(d) ?? 0, _r);
  @override
  double floorRadius(Vector3 d) => _r;
  @override
  bool isWater(Vector3 d) => false;
  @override
  double updraft(Vector3 p) => 0;
  @override
  Vector3? obstaclePush(Vector3 p, double r) => obstacles.push(p, r);
}

/// A pie por el caparazón (pedido 2026-12-08: «atravesé el caparazón»):
/// desde cerca del borde, cuesta arriba hasta la plaza y por todo el
/// lomo, con el titán caminando. Nunca queda bajo el lomo.
void main() {
  for (final kind in [ColossusKind.tortuga, ColossusKind.escarcha]) {
    for (final (name, ax, az, inside) in [
      ('de atrás', 0.0, -1.0, false),
      ('de un costado', 1.0, 0.0, false),
      ('en diagonal', 0.7, 0.7, false),
      // Quedó dentro del caparazón (sobre el borde): sube al lomo.
      ('desde adentro', 0.5, 0.3, true),
    ]) {
      test('${kind.label}: subir caminando $name hasta la plaza', () {
        final world = _World();
        final from = Vector3(0, 1, 0);
        final to = Vector3(math.sin(3000 / _r), math.cos(3000 / _r), 0);
        final w = ColossusWalker(
          ColossusPlan.skyLine(from, to, _r),
          (_) => _r,
          scale: kind.scale,
        );
        final col = ColossusCollider(kind);
        for (var t = 0; t < 30 * 30; t++) {
          w.update(1 / 30);
        }
        col.update(w);
        final s = kind.scale;
        // En el lomo, al 85 % del radio.
        final lx = ax * kind.shellW * 0.85 * s;
        final lz = az * kind.shellL * 0.85 * s;
        final pose = col.pose!;
        final h = col.deckHeight(lx, lz)!;
        final state = FlightState(
          position: pose.toWorld(
            Vector3(lx, inside ? kind.rimY * s + 5 : h + 0.12, lz),
          ),
          forward: pose.right,
        );
        final walker = FlightPhysics(
          world: world,
          abilities: walkerAbilities,
          canFly: false,
        );
        var worst = double.infinity;
        var first = true;
        ColossusPose? before;
        for (var t = 0; t < 40 * 60; t++) {
          // El colosal: a 30 Hz, como el juego.
          if (t.isEven) {
            before = col.pose;
            w.update(1 / 30);
            col.update(w);
            world.obstacles.put('c', col.obstacles(w));
            if (col.above(state.position)) {
              world.deck = col.deckRadius;
              final local = col.pose!.toLocal(state.position);
              final dh = col.deckHeight(local.x, local.z);
              if (dh != null && local.y - dh <= 3 && before != null) {
                state.position = col.carry(state.position, before);
              }
            } else {
              world.deck = null;
            }
          }
          // Hacia el centro del lomo (y al llegar, sigue de largo hacia el
          // otro lado: cruza todo el lomo).
          final p = col.pose!;
          final local = p.toLocal(state.position);
          final goal = t < 20 * 60 ? Vector3.zero() : Vector3(-lx, 0, -lz);
          final dir = p.right * (goal.x - local.x) + p.forward * (goal.z - local.z);
          final walk = dir.length < 1 ? null : dir.normalized();
          walker.step(state, FlightInput(walk: walk), 1 / 60);
          final l2 = p.toLocal(state.position);
          final dh = col.deckHeight(l2.x, l2.z);
          // Desde adentro: tras el primer paso ya está arriba.
          if (dh != null && !(inside && first)) {
            worst = math.min(worst, l2.y - dh);
          }
          first = false;
        }
        final end = col.pose!.toLocal(state.position);
        // ignore: avoid_print
        print('${kind.name} $name: lo más bajo ${worst.toStringAsFixed(2)} '
            'u respecto del lomo; termina a ${end.y.toStringAsFixed(1)} u');
        expect(worst, greaterThan(-0.5));
        expect(end.y, greaterThan(kind.rimY * s));
      });
    }
  }

  // Pedido 2026-12-08: «caminé de costado y terminé en la nieve, debajo
  // del borde». Caminando hacia afuera no se pasa del borde del lomo.
  for (final kind in [
    ColossusKind.tortuga,
    ColossusKind.escarcha,
    ColossusKind.manta,
  ]) {
    for (final (name, ax, az) in [
      ('de costado', 1.0, 0.0),
      ('hacia atrás', 0.0, -1.0),
      ('en diagonal', -0.7, 0.7),
    ]) {
      test('${kind.label}: caminando $name no se sale del lomo', () {
        final world = _World();
        final from = Vector3(0, 1, 0);
        final to = Vector3(math.sin(3000 / _r), math.cos(3000 / _r), 0);
        final w = kind.realm == TitanRealm.tierra
            ? ColossusWalker(
                ColossusPlan.skyLine(from, to, _r),
                (_) => _r,
                scale: kind.scale,
              )
            : ColossusFloater(
                ColossusPlan.skyLine(from, to, _r),
                (_) => _r - 300,
                flies: true,
                seaRadius: _r - 300,
                scale: kind.scale,
              );
        final col = ColossusCollider(kind);
        for (var t = 0; t < 30 * 30; t++) {
          w.update(1 / 30);
        }
        col.update(w);
        final pose = col.pose!;
        final h = col.deckHeight(0, 0)!;
        final state = FlightState(
          position: pose.toWorld(Vector3(0, h + 0.12, 0)),
          forward: pose.right,
        );
        final walker = FlightPhysics(
          world: world,
          abilities: walkerAbilities,
          canFly: false,
        );
        var most = 0.0;
        for (var t = 0; t < 90 * 60; t++) {
          if (t.isEven) {
            final before = col.pose!;
            w.update(1 / 30);
            col.update(w);
            world.obstacles.put('c', col.obstacles(w));
            if (col.above(state.position)) {
              world.deck = col.deckRadius;
              final local = col.pose!.toLocal(state.position);
              final dh = col.deckHeight(local.x, local.z);
              if (dh != null && local.y - dh <= 3) {
                state.position = col.carry(state.position, before);
              }
            } else {
              world.deck = null;
            }
            if (state.isGrounded) {
              final keep = col.keepIn(state.position);
              if (keep != null) state.position = keep;
            }
          }
          final p = col.pose!;
          final dir = p.right * ax + p.forward * az;
          walker.step(state, FlightInput(walk: dir.normalized()), 1 / 60);
          final l = p.toLocal(state.position);
          final s = kind.scale;
          most = math.max(most, kind.radial(l.x / s, l.z / s));
          expect(col.above(state.position), isTrue, reason: 't=$t');
        }
        // ignore: avoid_print
        print('${kind.name} $name: hasta ${most.toStringAsFixed(3)}');
        expect(most, lessThan(ColossusCollider.walkable));
      });
    }
  }
}
