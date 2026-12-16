import 'package:alas_del_reino/features/digging/data/dig_base.dart';
import 'package:alas_del_reino/features/digging/domain/cave_field.dart';
import 'package:alas_del_reino/features/digging/domain/dig_caves.dart';
import 'package:alas_del_reino/features/digging/domain/dig_ops.dart';
import 'package:alas_del_reino/features/digging/domain/voxel_grid.dart';
import 'package:alas_del_reino/features/flight/domain/flight_input.dart';
import 'package:alas_del_reino/features/flight/domain/flight_physics.dart';
import 'package:alas_del_reino/features/flight/domain/flight_state.dart';
import 'package:alas_del_reino/features/flight/domain/flight_world.dart';
import 'package:alas_del_reino/features/mount/domain/bird.dart';
import 'package:alas_del_reino/features/planet/domain/planet_config.dart';
import 'package:alas_del_reino/features/player/domain/traveler_body.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// `cuevas_v2.md` §4.1: toda cueva con salida caminable. Semilla 42.
const _config = PlanetConfig(seed: 42);
final _base = DigBase.of(_config);
final _sea = _config.radius;
final _field = CaveField(42, _sea);

double _ground(Vector3 d) {
  final f = VoxelGrid.faceUv(d);
  return _base.radiusAt(f.face, f.u, f.v);
}

double _wetGround(Vector3 d) {
  final f = VoxelGrid.faceUv(d);
  final g = _base.at(f.face, f.u, f.v);
  return g.wet ? _sea : g.radius;
}

/// El mundo de la física con la cueva [ops] (como el juego bajo tierra).
class _CaveWorld implements FlightWorld {
  _CaveWorld(this.ops);
  final List<DigOp> ops;
  Vector3 me = Vector3.zero();

  double dens(Vector3 p) => DigOps.densityWith(
      _ground(p.normalized()), p.x, p.y, p.z, ops,
      caves: _field);

  @override
  double get seaRadius => _sea;
  @override
  double surfaceRadius(Vector3 d) {
    final feet = me.length - TravelerBody.feetBelowCenter;
    final g = _ground(d);
    double dr(double r) =>
        DigOps.densityWith(g, d.x * r, d.y * r, d.z * r, ops, caves: _field);
    return DigOps.tunnelGround(dr, feet, g - 90, inRock: dens(me) > 0) ??
        feet;
  }

  @override
  double floorRadius(Vector3 d) => surfaceRadius(d);
  @override
  bool isWater(Vector3 d) => false;
  @override
  double updraft(Vector3 p) => 0;
  @override
  Vector3? obstaclePush(Vector3 p, double r) => DigOps.wallPush(dens, p, r);
}

/// Camina con la física por los centros de [path] (de abajo hacia
/// arriba). Devuelve si llegó y la caída más alta (u).
(bool, double) _climb(List<DigOp> ops, List<DigOp> path) {
  final world = _CaveWorld(ops);
  final phys = FlightPhysics(
      world: world,
      abilities: walkerAbilities,
      canFly: false,
      tuning: FlightTuning.traveler);
  final d0 = path.first.center.normalized();
  world.me = path.first.center;
  final s = FlightState(
      position: d0 * (world.surfaceRadius(d0) + 0.12),
      forward: Vector3(1, 0, 0));
  s.mode = MotionMode.grounded;
  var wp = 1, stuck = 0;
  var fell = 0.0, fallFrom = 0.0, wasFalling = false;
  var last = s.position.clone();
  for (var t = 0; t < 60 * 90; t++) {
    world.me = s.position.clone();
    final up = s.position.normalized();
    final to = path[wp].center - s.position;
    final w = to - up * to.dot(up);
    if (to.length < path[wp].radius * 1.1 || w.length < 0.25) {
      if (wp == path.length - 1) return (true, fell);
      wp++;
      continue;
    }
    phys.step(s, FlightInput(walk: w.normalized(), pitch: 1), 1 / 60);
    if (s.isFalling && !wasFalling) fallFrom = s.position.length;
    if (!s.isFalling && wasFalling && fallFrom - s.position.length > fell) {
      fell = fallFrom - s.position.length;
    }
    wasFalling = s.isFalling;
    stuck = s.position.distanceTo(last) < 0.003 ? stuck + 1 : 0;
    if (stuck > 240) break;
    last = s.position.clone();
  }
  return (false, fell);
}

/// Las esferas de la bajada de [c], de la meta a la sala del medio (la
/// bajada es lo último que se cava de la red).
List<DigOp>? _descentOf(DigCave c) {
  final carve = [
    for (final o in c.ops)
      if (o.kind == DigOpKind.carve) o
  ];
  final goal = c.descents.first;
  var gi = 0;
  for (var i = 0; i < carve.length; i++) {
    if (carve[i].center.distanceTo(goal) < carve[gi].center.distanceTo(goal)) {
      gi = i;
    }
  }
  final hub = c.halls.first;
  final chain = [carve[gi]];
  for (var i = gi - 1; i >= 0; i--) {
    final prev = chain.last;
    if (carve[i].center.distanceTo(prev.center) >
        (carve[i].radius + prev.radius) * 0.9) {
      return null;
    }
    chain.add(carve[i]);
    if (carve[i].center.distanceTo(hub.center) < hub.radius * 0.8) {
      return chain;
    }
  }
  return null;
}

void main() {
  test('sin boca caminable, el pozo lleva una rampa que sale al pasto', () {
    var nets = 0;
    for (final (a, b) in const [(22, 38), (24, 32), (28, 22)]) {
      final c = DigCaves.networkOf(42, (0, a, b), _wetGround, _sea,
          field: _field)!;
      expect(c.entrances, isEmpty, reason: 'red ($a,$b)');
      final ramp = [
        for (final o in c.ops)
          if (o.kind == DigOpKind.carve && o.radius == DigCaves.rampRadius) o
      ];
      expect(ramp.length, greaterThan(10), reason: 'red ($a,$b)');
      final top = ramp.last.center;
      expect(_ground(top.normalized()) - top.length, lessThan(2),
          reason: 'la rampa llega casi al pasto ($a,$b)');
      final (ok, fell) = _climb(c.ops, ramp);
      expect(ok, isTrue, reason: 'se sube caminando ($a,$b)');
      expect(fell, lessThan(1), reason: '($a,$b)');
      nets++;
    }
    expect(nets, 3);
  });

  test('el piso de las bajadas no se hunde en las cavernas de ruido', () {
    // Antes: en 15 de 27 bajadas una caverna se comía el piso y quien
    // subía caía 5–50 u. Con los puentes (§4.1), en ninguna.
    var descents = 0, holes = 0;
    for (var a = 8; a < 40; a += 4) {
      for (var b = 8; b < 40; b += 2) {
        final c = DigCaves.networkOf(42, (0, a, b), _wetGround, _sea,
            field: _field);
        if (c == null || c.descents.isEmpty) continue;
        final path = _descentOf(c);
        if (path == null) continue;
        descents++;
        final w = _CaveWorld(c.ops);
        final carves = [
          for (final o in c.ops)
            if (o.kind == DigOpKind.carve) o
        ];
        for (final o in path.skip(1)) {
          final up = o.center.normalized();
          final q = o.center - up * (o.rise + 0.3);
          // Bajo el piso: roca, o el mismo túnel que sigue (la esfera de
          // al lado, más grande) o el cruce con otro túnel de la red.
          if (w.dens(q) > 0) continue;
          if (carves.any((x) => x != o && x.center.distanceTo(q) < x.radius)) {
            continue;
          }
          holes++;
        }
      }
    }
    expect(descents, greaterThan(8));
    expect(holes, 0);
  });

  test('una bajada se sube caminando hasta la sala del medio', () {
    var tries = 0, ok = 0, worstFall = 0.0;
    for (var b = 8; b < 40; b += 2) {
      final c = DigCaves.networkOf(42, (0, 8, b), _wetGround, _sea,
          field: _field);
      if (c == null || c.descents.isEmpty) continue;
      final path = _descentOf(c);
      if (path == null) continue;
      tries++;
      final (good, fell) = _climb(c.ops, path);
      if (good) ok++;
      if (fell > worstFall) worstFall = fell;
    }
    expect(tries, greaterThan(2));
    expect(worstFall, lessThan(2), reason: 'nadie cae subiendo');
    expect(ok / tries, greaterThanOrEqualTo(0.6));
  });

  test('los puentes son roca bajo el piso, antes de lo cavado', () {
    final c = [
      for (var b = 8; b < 40; b += 2)
        DigCaves.networkOf(42, (0, 16, b), _wetGround, _sea, field: _field)
    ].whereType<DigCave>().firstWhere((c) => c.ops.any((o) =>
        o.kind == DigOpKind.add && o.amount == DigCaves.bridgeAmount));
    final firstCarve = c.ops.indexWhere((o) => o.kind == DigOpKind.carve);
    final bridges = [
      for (var i = 0; i < c.ops.length; i++)
        if (c.ops[i].kind == DigOpKind.add &&
            c.ops[i].amount == DigCaves.bridgeAmount)
          i
    ];
    expect(bridges.last, lessThan(firstCarve));
    // Se guardan y se mandan como cualquier operación.
    for (final i in bridges) {
      expect(DigOp.fromList(c.ops[i].toList()), c.ops[i]);
    }
  });

  test('las entradas de ruido llevan rampas que se suben caminando', () {
    // `cuevas_v2.md` §4.1: una rampa por piso del hoyo (hasta 3), desde
    // el más hondo, en hélice por fuera del disco de la entrada.
    var ramps = 0, ok = 0;
    for (var a = 8; a < 16; a += 2) {
      for (var b = 28; b < 40; b += 2) {
        final big = DigCaves.bigOf(42, (0, a, b), _wetGround, _sea,
            field: _field);
        if (big.rimFloors.isEmpty) continue;
        final cave = DigCaves.caveOf(42, (0, a, b), _wetGround, _sea,
            field: _field)!;
        for (final f in big.rimFloors) {
          final i0 = big.ops
              .indexWhere((o) => o.kind == DigOpKind.carve && o.center == f);
          final chain = <DigOp>[big.ops[i0]];
          for (var i = i0 + 1; i < big.ops.length; i++) {
            final o = big.ops[i];
            if (o.kind != DigOpKind.carve ||
                o.radius != DigCaves.rampRadius ||
                o.center.distanceTo(chain.last.center) > o.radius * 1.5) {
              break;
            }
            chain.add(o);
          }
          // Arriba, en el pasto.
          final top = chain.last.center;
          expect(_ground(top.normalized()) - top.length, lessThan(1.5));
          ramps++;
          final (good, _) = _climb(cave.ops, chain);
          if (good) ok++;
        }
      }
    }
    expect(ramps, greaterThan(10));
    expect(ok / ramps, greaterThanOrEqualTo(0.9));
  });
}
