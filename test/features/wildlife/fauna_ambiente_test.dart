import 'dart:math' as math;

import 'package:alas_del_reino/features/wildlife/domain/ambient_rig.dart';
import 'package:alas_del_reino/features/wildlife/domain/ambient_spawner.dart';
import 'package:alas_del_reino/features/wildlife/domain/animal_rig.dart';
import 'package:alas_del_reino/features/wildlife/domain/game_animals.dart';
import 'package:alas_del_reino/features/wildlife/domain/insects.dart';
import 'package:alas_del_reino/features/wildlife/domain/pond_life.dart';
import 'package:alas_del_reino/features/wildlife/domain/sparrow_flock.dart';
import 'package:alas_del_reino/features/wildlife/domain/surface_cells.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// Fauna de ambiente (`pesca_y_cocina.md` §13.2).
class _World implements WaterGround {
  _World(this.r, {this.water = false});
  final double r;
  final bool water;
  @override
  double floorRadius(Vector3 d) => water ? r - 2 : r;
  @override
  double surfaceRadius(Vector3 d) => r;
  @override
  bool isWater(Vector3 d) => water;
}

const _r = 200.0;
final _far = Vector3(80, _r, 0);

void _flock(SparrowFlock f, double secs, Vector3 player,
    {double speed = 0, double night = 0, _World? g}) {
  final w = g ?? _World(_r);
  for (var i = 0; i < (secs * 60).round(); i++) {
    f.step(1 / 60, player, speed, null, night, w);
  }
}

void main() {
  test('la misma celda da la misma bandada; solo en pradera y borde', () {
    final grid = SurfaceGrid(12500);
    final c = grid.cellOf(Vector3(0.2, 1, 0.1).normalized());
    var some = 0;
    for (var k = 0; k < 200; k++) {
      final cell = SurfaceCell(c.face, c.i + k, c.j);
      final a = AmbientSpawner.flockIn(5, cell, AnimalHabitat.meadow);
      final b = AmbientSpawner.flockIn(5, cell, AnimalHabitat.meadow);
      expect(a?.id, b?.id);
      expect(AmbientSpawner.flockIn(5, cell, AnimalHabitat.forest), isNull);
      if (a != null) {
        some++;
        expect(a.count, inInclusiveRange(6, 12));
      }
      expect(AmbientSpawner.ducksIn(5, cell, calm: false), isNull);
    }
    expect(some / 200, closeTo(AmbientSpawner.flockChance, 0.1));
  });

  test('los gorriones despegan en cadena, vuelan y se vuelven a posar', () {
    final home = Vector3(0, _r, 0);
    final f = SparrowFlock(id: 1, home: home, count: 8, seed: 3);
    _flock(f, 1, _far);
    expect(f.state, FlockState.feeding);
    expect(f.birds.every((b) => b.onGround), isTrue);
    // El jugador pasa corriendo a 2 u.
    _flock(f, 0.05, Vector3(2, _r, 0), speed: 5);
    expect(f.state, FlockState.flying);
    // En cadena: no todos despegan en el mismo cuadro.
    final up = f.birds.where((b) => !b.onGround).length;
    expect(up, lessThan(f.birds.length));
    _flock(f, 0.5, _far);
    expect(f.birds.every((b) => !b.onGround), isTrue);
    // Arriba de verdad.
    final high = f.birds.map((b) => b.position.length - _r).reduce(math.max);
    expect(high, greaterThan(0.3));
    _flock(f, 20, _far);
    expect(f.state, FlockState.feeding);
    for (final b in f.birds) {
      expect(b.onGround, isTrue);
      expect(b.position.distanceTo(home), lessThan(5));
      expect(b.position.length, closeTo(_r, 0.05));
    }
  });

  test('al anochecer la bandada se va y se desvanece; al amanecer vuelve', () {
    final f = SparrowFlock(id: 1, home: Vector3(0, _r, 0), count: 6, seed: 9);
    _flock(f, 2, _far);
    expect(f.fade, 1);
    _flock(f, 8, _far, night: 1);
    expect(f.state, FlockState.away);
    expect(f.fade, 0);
    _flock(f, 2, _far, night: 0);
    expect(f.state, FlockState.feeding);
    expect(f.fade, greaterThan(0.9));
  });

  test('el pato se aleja nadando, despega si el ave pasa cerca y de noche duerme',
      () {
    final g = _World(_r, water: true);
    final d = Duck(id: 1, home: Vector3(0, _r, 0), seed: 4);
    void run(double secs, Vector3 player,
        {double speed = 0, Vector3? bird, double night = 0}) {
      for (var i = 0; i < (secs * 60).round(); i++) {
        d.step(1 / 60, player, speed, bird, bird == null ? 0 : 8, night, g);
      }
    }

    run(1, _far);
    expect(d.state, isIn([DuckState.paddle, DuckState.dabble]));
    run(0.2, d.position + Vector3(2, 0, 0), speed: 0.5);
    expect(d.state, DuckState.swimAway);
    run(0.1, _far, bird: d.position + Vector3(0, 0, 1.5));
    expect(d.state, DuckState.fly);
    run(0.8, _far);
    expect(d.height, greaterThan(0.3));
    run(5, _far);
    expect(d.state, isNot(DuckState.fly));
    expect(d.position.length, closeTo(_r, 0.01));
    run(10, _far, night: 1);
    expect(d.state, DuckState.sleep);
    expect(d.sleepK, greaterThan(0.9));
  });

  test('los peces saltan en arco y salpican al salir y al caer', () {
    final j = FishJumps(1);
    final at = Vector3(0, _r, 0);
    var sawJump = false, maxSplash = 0;
    for (var i = 0; i < 60 * 20; i++) {
      j.step(1 / 60, (_) => at, 0);
      if (j.jumps.any((x) => x.active)) sawJump = true;
      maxSplash =
          math.max(maxSplash, j.splashes.where((s) => s.active).length);
      for (final x in j.jumps.where((x) => x.active)) {
        final p = Vector3.zero(), f = Vector3.zero();
        x.at(x.u, p, f);
        expect(p.length, greaterThanOrEqualTo(_r - 1e-3));
        expect(f.length, closeTo(1, 1e-6));
      }
    }
    expect(sawJump, isTrue);
    expect(maxSplash, greaterThanOrEqualTo(1));
    expect(j.jumps.where((x) => x.active).length, lessThanOrEqualTo(3));
  });

  test('de día mariposas, de noche luciérnagas, con fundido y solo cerca', () {
    final ins = Insects(2);
    final g = _World(_r);
    final player = Vector3(0, _r, 0);
    Vector3? spawn(Vector3 around, double dist, double a, bool b) =>
        (around.normalized() + Vector3(math.cos(a), 0, math.sin(a)) * (dist / _r))
          ..normalize()
          ..scale(_r);
    for (var i = 0; i < 60 * 10; i++) {
      ins.step(1 / 60, player, 0, g, spawn);
    }
    final bflies = ins.butterflies.where((b) => b.alive).toList();
    expect(bflies.length, Insects.maxButterflies);
    expect(ins.fireflies.where((f) => f.alive), isEmpty);
    for (final b in bflies) {
      expect(b.position.distanceTo(player), lessThan(Insects.butterflyRange + 3));
      expect(b.position.length, greaterThanOrEqualTo(_r));
    }
    for (var i = 0; i < 60 * 20; i++) {
      ins.step(1 / 60, player, 1, g, spawn);
    }
    expect(ins.butterflies.where((b) => b.alive), isEmpty);
    final flies = ins.fireflies.where((f) => f.alive).toList();
    expect(flies.length, Insects.maxFireflies);
    for (final f in flies) {
      expect(f.glow, inInclusiveRange(0, 1));
      expect(f.position.length - _r, lessThan(2));
    }
  });

  test('las poses de gorrión, pato y mariposa no dan números raros', () {
    final out = List.generate(9, (_) => PartPose());
    void check(int n) {
      for (final p in out.take(n)) {
        for (final v in [p.x, p.y, p.z, p.yaw, p.pitch, p.roll, p.sx, p.sy, p.sz]) {
          expect(v.isFinite, isTrue);
        }
      }
    }

    for (final (w, fly) in [(0.0, 0.0), (1.2, 1.0), (-0.2, 1.0)]) {
      AmbientRig.sparrowPose(0.04, w, fly, 0.5, 0.3, 2, out);
      check(AmbientRig.sparrowParts);
      AmbientRig.duckPose(0.09, w, fly, 1 - fly, 1.3, 2, out);
      check(AmbientRig.duckParts);
    }
    AmbientRig.butterflyPose(0.05, 0.3, false, out);
    check(AmbientRig.butterflyParts);
    // Alas simétricas: misma altura a los dos lados.
    AmbientRig.sparrowPose(0.04, 1, 1, 0, -1, 0, out);
    expect(out[4].y, closeTo(out[5].y, 1e-9));
    expect(out[4].x, closeTo(-out[5].x, 1e-9));
  });
}
