import 'dart:math' as math;

import 'package:alas_del_reino/features/wildlife/domain/pond_life.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// Peces a la vista antes de lanzar (`pesca_y_cocina.md` §13.2.1).
class _Lake implements WaterGround {
  @override
  double floorRadius(Vector3 d) => 195;
  @override
  double surfaceRadius(Vector3 d) => 200;
  @override
  bool isWater(Vector3 d) => true;
}

void main() {
  final g = _Lake();
  final player = Vector3(0, 200, 0);
  // Un punto de la superficie a ~8 u del jugador.
  Vector3? pick(math.Random r) => (Vector3(8, 200, 0)..normalize()) * 200;

  test('aparecen sombras bajo el agua, cerca del jugador, con fundido', () {
    final s = FishShadows(3);
    for (var i = 0; i < 600; i++) {
      s.step(1 / 60, player, pick, g, null);
    }
    final live = s.fish.where((f) => f.active).toList();
    expect(live, isNotEmpty);
    for (final f in live) {
      final under = 200 - f.position.length;
      expect(under, inInclusiveRange(0.2, 0.5));
      expect(f.position.distanceTo(player), lessThan(FishShadows.leave));
    }
    expect(live.any((f) => f.fade >= 1), isTrue);
  });

  test('cada tanto uno sube a picar y deja un anillo en la superficie', () {
    final s = FishShadows(5);
    final rises = <Vector3>[];
    for (var i = 0; i < 60 * 30; i++) {
      s.step(1 / 60, player, pick, g, (at) => rises.add(at.clone()));
    }
    expect(rises, isNotEmpty);
    for (final r in rises) {
      expect(r.length, closeTo(200, 1e-3));
    }
  });

  test('nadan cerca de su casa', () {
    final s = FishShadows(7);
    for (var i = 0; i < 60 * 60; i++) {
      s.step(1 / 60, player, pick, g, null);
    }
    for (final f in s.fish.where((f) => f.active)) {
      expect(f.position.distanceTo(f.home), lessThan(FishShadows.roam + 1.5));
    }
  });

  test('un pato caza una sombra: nada hacia ella y se zambulle encima', () {
    final home = (Vector3(30, 200, 0)..normalize()) * 200;
    final duck = Duck(id: 1, home: home, seed: 9);
    final prey = (Vector3(31.5, 200, 0)..normalize()) * 199.7;
    duck.prey = prey;
    final far = Vector3(-60, 200, 0);
    var caught = false;
    for (var i = 0; i < 60 * 20 && !caught; i++) {
      duck.step(1 / 60, far, 0, null, 0, 0, g);
      caught = duck.caught;
    }
    expect(caught, isTrue);
    expect(duck.state, DuckState.dabble);
    expect(duck.prey, isNull);
  });

  test('una sombra comida se va con fundido y deja de contar', () {
    final s = FishShadows(11);
    for (var i = 0; i < 600; i++) {
      s.step(1 / 60, player, pick, g, null);
    }
    final f = s.fish.firstWhere((f) => f.active && f.fade >= 1);
    f.eaten = true;
    expect(s.nearest(f.position, 0.1), isNot(same(f)));
    for (var i = 0; i < 60; i++) {
      s.step(1 / 60, player, (_) => null, g, null);
    }
    expect(f.active, isFalse);
  });
}
