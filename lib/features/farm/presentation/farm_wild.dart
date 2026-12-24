import 'dart:math' as math;

import 'package:vector_math/vector_math.dart' as vm;

import '../../flight/domain/flight_world.dart';
import '../../wildlife/domain/animal_agent.dart';
import '../../wildlife/domain/animal_rig.dart';
import '../../wildlife/domain/fauna_bridge.dart';
import '../../wildlife/domain/game_animals.dart';
import '../../wildlife/domain/surface_cells.dart';
import '../../wildlife/domain/wild_spawner.dart';
import '../../world/data/planet_flight_world.dart';
import '../domain/farm_animals.dart';
import 'farm_bodies.dart';

class _Ground implements AnimalGround, AnimalGroundAt {
  _Ground(this.world);
  final FlightWorld world;
  @override
  double floorRadius(vm.Vector3 d) => world.floorRadius(d);
  @override
  double floorRadiusAt(vm.Vector3 d, double feet) {
    final w = world;
    return w is PlanetFlightWorld
        ? w.floorRadiusFor(d, feet)
        : w.floorRadius(d);
  }
  @override
  bool isWater(vm.Vector3 d) => world.isWater(d);
}

/// Un animal de granja salvaje vivo (`granja.md` §5.2).
class FarmWildLive {
  FarmWildLive(this.agent, this.spawn, int parts)
      : poses = [for (var i = 0; i < parts; i++) PartPose()],
        prev = agent.position.clone();

  final AnimalAgent agent;
  final FarmSpawn spawn;
  final List<PartPose> poses;
  final Lure lure = Lure();

  /// Atado con el lazo (`fauna_por_planeta.md` §3): te sigue sin comida,
  /// también montado, hasta que lo sueltas o se aleja de más.
  bool tied = false;

  /// Posición del paso fijo anterior (para dibujar entre pasos).
  final vm.Vector3 prev;

  /// Lo que lee su cuerpo de esqueleto (`fauna_por_planeta.md` §6).
  late final FaunaInput input = FaunaInput(agent.id, agent.def.kind);

  /// Se va (lejos, cazado o cargado): se encoge y se quita.
  bool leaving = false;

  FarmSpecies get species => spawn.species;
}

/// Los animales de granja salvajes: nacen por celda, pastan, huyen poco,
/// siguen a quien les muestra su comida y se duermen con el dardo. Paso
/// fijo de 30 Hz; el dibujo interpola (`granja.md` §11).
class FarmWild {
  FarmWild(this.seed, this.world, {required this.alive, required this.nearBase})
      : grid = SurfaceGrid(world.seaRadius),
        _ground = _Ground(world);

  final int seed;
  final FlightWorld world;
  final SurfaceGrid grid;
  final _Ground _ground;

  /// Si el salvaje [id] anda por ahí (no lo cazaron ni lo capturaron).
  final bool Function(int id) alive;

  /// Hay una base cerca de [at] (salen a la mitad).
  final bool Function(vm.Vector3 at) nearBase;

  static const step = 1 / 30, halfRateRange = 18.0;

  final Map<int, FarmWildLive> live = {};
  final Map<SurfaceCell, List<FarmSpawn>> _cells = {};
  vm.Vector3? _cellsAt;
  double _cellsT = 0, _acc = 0, _clock = 0;
  int _tick = 0;

  /// Hábitat del suelo en [at] (para la jaula).
  AnimalHabitat? habitatAt(vm.Vector3 at) {
    final d = at.normalized();
    return Animals.habitatAt(world.floorRadius(d) - world.seaRadius,
        WildSpawner.cellRoll(seed, grid.cellOf(d)));
  }

  void _refresh(vm.Vector3 player) {
    final want = grid.cellsNear(player, FarmSpawner.range).toSet();
    _cells.removeWhere((c, _) => !want.contains(c));
    for (final c in want) {
      if (_cells.containsKey(c)) continue;
      final d = grid.direction(c, 0.5, 0.5);
      _cells[c] = world.isWater(d)
          ? const []
          : FarmSpawner.spawnsIn(seed, c,
              heightAboveSea: world.floorRadius(d) - world.seaRadius,
              nearBase: nearBase(d * world.seaRadius));
    }
    for (final l in live.values) {
      // Dónde está, no dónde nació (`fauna_por_planeta.md` §8.3).
      if (WildSpawner.leaves(
          l.agent.position.distanceTo(player), FarmSpawner.range,
          homeNear: _cells.containsKey(l.spawn.cell))) {
        l.leaving = true;
      }
    }
    final cands = <(double, FarmSpawn, vm.Vector3)>[];
    for (final list in _cells.values) {
      for (final s in list) {
        if (live.containsKey(s.id) || !alive(s.id)) continue;
        final d = grid.direction(s.cell, s.fu, s.fv);
        if (world.isWater(d)) continue;
        final home = d * world.floorRadius(d);
        cands.add((home.distanceTo(player), s, home));
      }
    }
    cands.sort((a, b) => a.$1.compareTo(b.$1));
    var active = live.values.where((l) => !l.leaving).length;
    for (final (dist, s, home) in cands) {
      if (active >= FarmSpawner.maxActive || dist > FarmSpawner.range) break;
      final a = AnimalAgent(
        id: s.id,
        def: s.species.def,
        home: home,
        size: s.size,
        seed: s.seed,
        group: s.group,
      );
      live[s.id] = FarmWildLive(a, s, AnimalRig.count(s.species.def.kind));
      active++;
    }
  }

  /// Un cuadro: [player] y su rapidez; [food] es lo de la mano (para
  /// atraer); [night] 0 día … 1 noche.
  void update(double dt, vm.Vector3 player, double speed, String? food,
      double night) {
    _clock += dt;
    snapped = null;
    _cellsT -= dt;
    if (_cellsAt == null || _cellsAt!.distanceTo(player) > 4 || _cellsT <= 0) {
      _cellsAt = player.clone();
      _cellsT = 2;
      _refresh(player);
    }
    _acc = math.min(_acc + dt, 0.25);
    List<int>? gone;
    while (_acc >= step) {
      _acc -= step;
      _tick++;
      for (final l in live.values) {
        final a = l.agent;
        if (l.leaving) {
          l.prev.setFrom(a.position);
          a.fade -= step / 0.6;
          if (a.fade <= 0) (gone ??= []).add(a.id);
          continue;
        }
        final dist = a.position.distanceTo(player);
        // Lejos (> 18 u), a medio ritmo como la fauna (§11): un paso
        // doble cada dos.
        final far = dist > halfRateRange && !a.dead && a.lead == null;
        if (far && (_tick + a.id).isOdd) continue;
        final h = far ? step * 2 : step;
        l.prev.setFrom(a.position);
        if (l.tied && (a.dead || dist > Lasso.snapReach)) {
          l.tied = false;
          (snapped ??= []).add(a.id);
        }
        final follows = !a.dead &&
            (l.tied || l.lure.step(h, dist, speed, l.species.eats(food)));
        a.lead = follows ? player : null;
        a.leadPace = l.tied ? 1.0 : 0.7;
        a.step(h, player, speed, _ground, night: night);
        if (!a.dead) _collide(a);
        if (a.dead && a.dyingT > 1.0) (gone ??= []).add(a.id);
      }
    }
    for (final id in gone ?? const <int>[]) {
      live.remove(id);
    }
  }

  /// No atraviesa cercas, piezas, rocas ni árboles (§6.1): se resbala por
  /// el costado, como el viajero.
  void _collide(AnimalAgent a) {
    final up = a.position.normalized();
    final r = a.def.length * a.size * 0.3;
    final push = world.obstaclePush(a.position + up * r, r);
    if (push == null) return;
    final len = a.position.length;
    a.position
      ..add(push - up * push.dot(up))
      ..normalize()
      ..scale(len);
  }

  /// Los que se soltaron del lazo este cuadro (para avisar).
  List<int>? snapped;

  /// Los atados con el lazo.
  Iterable<FarmWildLive> get tied =>
      live.values.where((l) => l.tied && !l.leaving);

  /// Los que te siguen ahora.
  Iterable<FarmWildLive> get followers =>
      live.values.where((l) => !l.leaving && l.agent.lead != null);

  /// El más cercano a [at] a ≤ [radius] u (más su tamaño), o null.
  FarmWildLive? nearest(vm.Vector3 at, double radius) {
    FarmWildLive? best;
    var bd = double.infinity;
    for (final l in live.values) {
      final a = l.agent;
      if (a.dead || l.leaving) continue;
      final len = a.def.length * a.size;
      final c = a.position + a.position.normalized() * (len * 0.3);
      final d = c.distanceTo(at);
      if (d <= radius + len * 0.6 && d < bd) {
        bd = d;
        best = l;
      }
    }
    return best;
  }

  /// Se fue (cazado: [dies] se tumba; cargado o al corral: se desvanece).
  void remove(int id, {bool dies = false}) {
    final l = live[id];
    if (l == null) return;
    if (dies) {
      l.agent.hit(99);
    } else {
      l.leaving = true;
    }
  }

  /// Dibuja a los que están a la vista. Los que tienen cuerpo de
  /// esqueleto ([shownOf] > 0) se funden hacia afuera; [inputs] recibe lo
  /// que lee ese cuerpo (F3a).
  void draw(
    FarmBodies b,
    vm.Vector3 camera, {
    double Function(int id)? shownOf,
    List<FaunaInput>? inputs,
  }) {
    final alpha = _acc / step;
    for (final l in live.values) {
      final a = l.agent;
      if (inputs != null && !l.leaving) {
        inputs.add(FaunaBridge.fromAgent(a, l.input));
      }
      var k = a.fade.clamp(0.0, 1.0) * (1 - (shownOf?.call(a.id) ?? 0));
      if (a.dead) k *= (1 - (a.dyingT - 0.4) / 0.6).clamp(0.0, 1.0);
      k = k * k * (3 - 2 * k);
      if (k <= 0.001) continue;
      final at = l.prev + (a.position - l.prev) * alpha;
      if (at.distanceTo(camera) > 60) continue;
      AnimalRig.pose(a.def,
          len: a.def.length * a.size,
          speed: a.speed,
          gait: a.gait,
          headDown: a.headDown,
          alertness: a.alertness,
          t: _clock + a.id % 97,
          out: l.poses,
          lookYaw: a.lookYaw,
          sleep: a.sleepK,
          crouch: a.crouch);
      b.frame(at, a.heading);
      final tilt = AnimalRig.bodyTilt(a.def,
          speed: a.speed, gait: a.gait, turnRate: a.turnRate);
      b.tilt(tilt.roll, tilt.pitch);
      if (a.dead) b.lieDown(a.dyingT / 0.5);
      b.body(l.poses, at, a.def, k, l.spawn.shade);
      // Dormido: tres «z» que suben (bolitas claras).
      if (a.drowsy > 0) {
        final up = at.normalized();
        for (var i = 0; i < 3; i++) {
          final ph = (_clock * 0.6 + i / 3) % 1;
          b.ball(
              at + up * (a.def.length * (0.7 + ph * 0.8)) +
                  a.heading * (a.def.length * 0.2 * ph),
              0.008 + 0.006 * ph,
              0xe8f0ff);
        }
      }
    }
  }
}
