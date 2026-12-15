import 'dart:math' as math;

import 'package:alas_del_reino/features/fishing/domain/bait_watch.dart';
import 'package:alas_del_reino/features/fishing/domain/fish_catalog.dart';
import 'package:alas_del_reino/features/fishing/domain/fish_stock.dart';
import 'package:alas_del_reino/features/fishing/domain/fishing_line.dart';
import 'package:alas_del_reino/features/fishing/domain/fishing_minigame.dart';
import 'package:alas_del_reino/features/fishing/domain/rod_aim.dart';
import 'package:alas_del_reino/features/wildlife/domain/pond_life.dart';
import 'package:alas_del_reino/features/wildlife/domain/surface_cells.dart';
import 'package:alas_del_reino/features/wildlife/domain/wild_spawner.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// Pesca v3 (`pesca_y_cocina.md` §4.2.15): hilo tenso, pican los peces que
/// se ven y población por lugar.

/// Un planeta de radio 200 con un lago de montaña (agua dulce) en un
/// círculo de [lakeR] u alrededor de +Y, y tierra en el resto.
class _World implements WaterGround {
  _World({this.lakeR = 6});
  final double lakeR;
  static const surface = 210.0, floor = 207.0;
  static final top = Vector3(0, 1, 0);
  bool _inLake(Vector3 d) =>
      math.acos(d.normalized().dot(top).clamp(-1.0, 1.0)) * 200 < lakeR;
  @override
  bool isWater(Vector3 d) => _inLake(d);
  @override
  double surfaceRadius(Vector3 d) => _inLake(d) ? surface : floor + 0.5;
  @override
  double floorRadius(Vector3 d) => _inLake(d) ? floor : floor + 0.5;
}

FishingMinigame _fighting({double tension = 0.1}) {
  final rnd = math.Random(3);
  final g = FishingMinigame(rnd.nextDouble)..press();
  g.tick(0.5 * FishingTuning.chargeSec);
  g.release();
  g.tick(FishingTuning.flySec + 0.02);
  g.tick(g.biteAt + 0.02);
  g.hook(FishCatch(
      FishDef('p', 'P', FishWater.sea, FishRarity.common,
          minCm: 1, maxCm: 2, color: 0),
      1));
  return g
    ..tension = tension
    ..mood = FishMood.run;
}

void main() {
  group('hilo', () {
    test('con el pez tirando va recto aunque haya poca tensión', () {
      for (final t in [0.05, 0.25, 0.4, 0.9]) {
        final g = _fighting(tension: t);
        expect(RodAim.tautTarget(g), greaterThan(0.9), reason: 'tensión $t');
      }
      // Cansado y sin recoger, sigue flojo.
      final g = _fighting(tension: 0.3)..mood = FishMood.tired;
      expect(RodAim.tautTarget(g), lessThan(0.3));
    });

    final up = Vector3(0, 1, 0);
    final tip = Vector3(0, 101.2, 0);
    final bobber = Vector3(5, 100, 0)
      ..normalize()
      ..scale(100);
    final side = Vector3(0, 0, 1);

    FishingLine settle(double taut, {Vector3? wind, double secs = 4}) {
      final l = FishingLine()..reset(tip, bobber);
      for (var t = 0.0; t < secs; t += 1 / 60) {
        l.update(1 / 60, tip, bobber, up, (d) => 100, taut, t, wind: wind);
      }
      return l;
    }

    /// Lo más que se corre de lado el sedal.
    double drift(FishingLine l) =>
        l.points.map((p) => p.dot(side).abs()).fold(0.0, math.max);

    test('flojo: una curva suave con tope, corta o larga', () {
      final far = Vector3(20, 100, 0)
        ..normalize()
        ..scale(100);
      for (final to in [bobber, far]) {
        final l = FishingLine()..reset(tip, to);
        for (var t = 0.0; t < 4; t += 1 / 60) {
          l.update(1 / 60, tip, to, up, (d) => 99, 0, t);
        }
        final d = tip.distanceTo(to);
        final sag = l.sagBelow(up);
        expect(sag, greaterThan(0.1), reason: 'se ve la curva a $d u');
        expect(sag, lessThanOrEqualTo(math.min(0.08 * d, 0.6) + 1e-6));
        expect(l.slack, lessThanOrEqualTo(0.1 * d));
      }
    });

    test('lo que sobra lo recoge el carrete, con freno', () {
      final l = FishingLine()..reset(tip, bobber);
      for (var t = 0.0; t < 4; t += 1 / 60) {
        l.update(1 / 60, tip, bobber, up, (d) => 99, 0, t);
      }
      final rest = l.slack;
      // El corcho se viene 2 u: sobra hilo de golpe…
      final near = Vector3(3, 100, 0)
        ..normalize()
        ..scale(100);
      l.update(1 / 60, tip, near, up, (d) => 99, 0, 4);
      final loose = l.slack;
      expect(loose, greaterThan(rest * 2));
      // …pero la flecha no pasa del tope…
      expect(l.sagBelow(up),
          lessThanOrEqualTo(0.08 * tip.distanceTo(near) + 1e-6));
      // …y en unos segundos vuelve a la de reposo.
      for (var t = 4.0; t < 8; t += 1 / 60) {
        l.update(1 / 60, tip, near, up, (d) => 99, 0, t);
      }
      expect(l.slack, lessThan(loose * 0.3));
    });

    test('tenso va recto aunque el pez se acerque y sobre hilo', () {
      final l = FishingLine()..reset(tip, bobber);
      for (var t = 0.0; t < 3; t += 1 / 60) {
        // El pez viene de 5 a 3 u tirando: sobra hilo, pero va tenso.
        final to = Vector3(5 - 2 * t / 3, 100, 0)
          ..normalize()
          ..scale(100);
        l.update(1 / 60, tip, to, up, (d) => 99, 0.95, t);
      }
      expect(l.slack, greaterThan(0.1));
      expect(l.sagBelow(up), lessThan(0.01));
    });

    test('el viento apenas lo mece: poco, lento y una sola curva', () {
      final l = FishingLine()..reset(tip, bobber);
      var most = 0.0, fastest = 0.0, last = 0.0;
      for (var t = 0.0; t < 12; t += 1 / 60) {
        l.update(1 / 60, tip, bobber, up, (d) => 99, 0, t, wind: side);
        final m = l.points[12].dot(side);
        if (t > 4) {
          most = math.max(most, m.abs());
          fastest = math.max(fastest, (m - last).abs() * 60);
        }
        last = m;
      }
      // Viento fuerte: a lo sumo 0,1 u de lado, despacio (< 0,1 u/s).
      expect(most, greaterThan(0.02));
      expect(most, lessThanOrEqualTo(0.1));
      expect(fastest, lessThan(0.1));
      // Una sola curva: todo hacia el mismo lado, lo más en el medio.
      final offs = [for (final p in l.points) p.dot(side)];
      for (var i = 1; i < offs.length - 1; i++) {
        expect(offs[i].sign, offs[12].sign, reason: 'punto $i');
        expect(offs[i].abs(), lessThanOrEqualTo(offs[12].abs() + 1e-9));
      }
      // Sin viento, nada; tenso, nada.
      expect(drift(settle(0)), lessThan(1e-6));
      expect(drift(settle(0.95, wind: side)), lessThan(0.001));
    });

    test('con viento fuerte o en calma se ve casi igual', () {
      final calm = settle(0, secs: 8);
      final windy = settle(0, wind: side, secs: 8);
      var most = 0.0;
      for (var i = 0; i < calm.points.length; i++) {
        most = math.max(most, calm.points[i].distanceTo(windy.points[i]));
      }
      expect(most, lessThanOrEqualTo(0.1));
    });

    test('con olas, lo que flota se mece menos que el agua', () {
      // Olas de ±8 cm cada 2 s; el corcho, quieto.
      double surf(Vector3 d, double t) =>
          100 + 0.08 * math.sin(t * math.pi + d.x * 40);
      final low = Vector3(0, 100.3, 0);
      final l = FishingLine()..reset(low, bobber);
      var lo = 1e9, hi = -1e9;
      for (var t = 0.0; t < 10; t += 1 / 60) {
        l.update(1 / 60, low, bobber, up, (d) => surf(d, t), 0, t);
        if (t > 6) {
          final r = l.points[16].length;
          lo = math.min(lo, r);
          hi = math.max(hi, r);
        }
      }
      // El agua sube y baja 16 cm; el sedal, mucho menos, pero se mece.
      expect(hi - lo, lessThan(0.16 * 0.7));
      expect(hi - lo, greaterThan(0.02));
    });

    test('la vibración sigue a la tensión, no a lo tenso', () {
      final l = settle(0.95);
      l.update(1 / 60, tip, bobber, up, (d) => 100, 0.95, 1.0, strain: 0.3);
      expect(l.humAt(12), 0);
      l.update(1 / 60, tip, bobber, up, (d) => 100, 0.95, 1.013, strain: 1);
      expect(
          [for (var t = 0.0; t < 0.2; t += 0.01) t]
              .map((t) {
                l.update(0, tip, bobber, up, (d) => 100, 0.95, t, strain: 1);
                return l.humAt(12).abs();
              })
              .reduce(math.max),
          greaterThan(0.001));
    });
  });

  group('población', () {
    final grid = SurfaceGrid(200);
    final cell = grid.cellOf(Vector3(0, 1, 0));

    test('el mismo lugar da los mismos peces en cualquier máquina', () {
      final a = FishStock.cellFish(42, grid, cell, _World(), 200);
      final b = FishStock.cellFish(42, grid, cell, _World(), 200);
      expect(a, isNotEmpty);
      expect([for (final f in a) (f.id, f.fish.def.id, f.fish.sizeCm)],
          [for (final f in b) (f.id, f.fish.def.id, f.fish.sizeCm)]);
      for (final f in a) {
        expect(f.water, FishWater.fresh);
        expect(f.fish.def.water, FishWater.fresh);
        expect(f.id, greaterThanOrEqualTo(FishStockRule.idBase));
      }
    });

    test('un laguito tiene pocos; una celda toda de agua llega al tope', () {
      final small = FishStock.cellFish(7, grid, cell, _World(lakeR: 4), 200);
      final big = FishStock.cellFish(7, grid, cell, _World(lakeR: 40), 200);
      expect(small.length, inInclusiveRange(1, 2));
      expect(big.length, FishStockRule.capOf(FishWater.fresh));
      expect(FishStock.cellFish(7, grid, cell, _World(lakeR: 0), 200), isEmpty);
    });

    test('los topes por agua', () {
      expect(FishStockRule.capFor(FishWater.fresh, 16, 16), 4);
      expect(FishStockRule.capFor(FishWater.bay, 16, 16), 5);
      expect(FishStockRule.capFor(FishWater.sea, 16, 16), 6);
      expect(FishStockRule.capFor(FishWater.deep, 16, 16), 3);
      expect(FishStockRule.capFor(FishWater.sea, 1, 16), 1);
      expect(FishStockRule.capFor(FishWater.sea, 0, 16), 0);
    });

    test('las casas están en el agua', () {
      final w = _World(lakeR: 10);
      for (final f in FishStock.cellFish(3, grid, cell, w, 200)) {
        expect(w.isWater(f.home.normalized()), isTrue);
        expect(f.home.length, closeTo(210, 1e-3));
      }
    });

    test('pescar los de un laguito los acaba; vuelven de a uno a su tiempo',
        () {
      final fish = FishStock.cellFish(9, grid, cell, _World(lakeR: 40), 200);
      final state = WildState();
      const age = 1000.0;
      for (final f in fish) {
        state.kill(f.id, age + FishStockRule.respawnFor(f.id));
      }
      expect(fish.where((f) => state.alive(f.id, age + 1)), isEmpty);
      final back = [
        for (final f in fish) FishStockRule.respawnFor(f.id),
      ]..sort();
      expect(back.first, greaterThanOrEqualTo(FishStockRule.respawnSec * 0.75));
      expect(back.last, lessThanOrEqualTo(FishStockRule.respawnSec * 1.25));
      // No todos a la vez.
      expect(back.last - back.first, greaterThan(5));
      expect(fish.every((f) => state.alive(f.id, age + 600 + 1)), isTrue);
      // Lo sacado se guarda y viaja como la caza (fauna.json, f8mundo).
      final copy = WildState()..loadJson(state.toJson());
      expect(fish.where((f) => copy.alive(f.id, age + 1)), isEmpty);
    });

    test('los ids no chocan con los de los animales', () {
      final c = SurfaceCell(2, 10, 11);
      final id = FishStockRule.idOf(1, c, 3);
      expect(id, greaterThan(1 << 32));
      final animals = WildSpawner.spawnsIn(1, c, heightAboveSea: 5);
      for (final a in animals) {
        expect(a.id, lessThan(FishStockRule.idBase));
      }
    });
  });

  group('orilla', () {
    /// Pelea [pulls] tirones (cambios de lado) con [water] como agua y
    /// devuelve dónde estuvo el pez fuera del agua (vacío: nunca).
    List<String> fight(bool Function(double d, double l) water,
        {int pulls = 200, int seed = 7}) {
      final rnd = math.Random(seed);
      final bad = <String>[];
      var switches = 0, fights = 0;
      while (switches < pulls && fights < 400) {
        fights++;
        final g = _fighting(tension: 0.3)..canSwim = water;
        g.distance = 4;
        expect(water(g.distance, g.lateral), isTrue);
        var side = g.fishSide;
        for (var i = 0; i < 60 * 120 && g.fighting; i++) {
          if (i % 30 == 0) g.steerKeys(rnd.nextDouble() * 2 - 1);
          g.tick(1 / 60);
          if (g.fishSide != side) {
            side = g.fishSide;
            switches++;
          }
          if (!water(g.distance, g.lateral)) {
            bad.add('d ${g.distance.toStringAsFixed(2)} '
                'l ${g.lateral.toStringAsFixed(2)}');
          }
        }
      }
      expect(switches, greaterThanOrEqualTo(pulls));
      return bad;
    }

    test('pegado a una orilla, 200 tirones y nunca pisa tierra', () {
      // La orilla a 0,8 u a su derecha (y el agua sigue hasta 20 u).
      expect(fight((d, l) => l < 0.8 && d < 20), isEmpty);
      // Y a la izquierda, de otra forma.
      expect(fight((d, l) => l > -0.5 && l < 6 && d < 20, seed: 9), isEmpty);
    });

    test('si un lado está bloqueado tira largo al otro', () {
      final g = _fighting(tension: 0.3)
        ..canSwim = ((d, l) => l < 0.3)
        ..distance = 4
        ..fishSide = 1;
      g.tick(1 / 60);
      expect(g.fishSide, -1);
      // Va hacia el agua abierta un buen rato.
      for (var i = 0; i < 60 * 2; i++) {
        g.tick(1 / 60);
      }
      expect(g.fishSide, -1);
      expect(g.lateral, lessThan(-0.5));
    });

    test('en una poza sin salida tira hacia el fondo o hacia ti', () {
      final g = _fighting(tension: 0.3)
        ..canSwim = ((d, l) => l.abs() < 0.3 && d < 4.2)
        ..distance = 4;
      final d0 = g.distance;
      for (var i = 0; i < 60 * 3 && g.fighting; i++) {
        g.tick(1 / 60);
        expect(g.lateral.abs(), lessThan(0.3));
        expect(g.distance, lessThan(4.2));
      }
      expect(g.cornered, isTrue);
      expect(g.distance, lessThanOrEqualTo(d0));
    });
  });

  group('picada', () {
    final up = Vector3(0, 1, 0);
    final bait = Vector3(0, 210, 0);

    Vector3 at(double x, double z) => Vector3(x, 209.7, z);

    /// Corre [secs] s moviendo a cada pez hacia su meta a su velocidad.
    (int nibbles, int? bite, double at) run(BaitWatch w, List<Vector3> fish,
        {double secs = 30}) {
      var n = 0;
      for (var t = 0.0; t < secs; t += 1 / 60) {
        final ev = w.step(1 / 60, [
          for (var i = 0; i < fish.length; i++) (id: i, position: fish[i]),
        ]);
        for (var i = 0; i < fish.length; i++) {
          final g = w.goalOf(i);
          if (g == null) continue;
          final d = g.at - fish[i];
          d.addScaled(up, -d.dot(up));
          final step = math.min(d.length, g.speed / 60);
          if (d.length > 1e-6) fish[i].addScaled(d.normalized(), step);
        }
        if (ev == BaitEvent.nibble) n++;
        if (ev == BaitEvent.bite) return (n, w.biter, t);
      }
      return (n, null, secs);
    }

    test('sin peces cerca no pica nada, y avisa', () {
      final w = BaitWatch(math.Random(1).nextDouble)..start(bait);
      final r = run(w, [at(9, 0), at(0, -12)], secs: 20);
      expect(r.$2, isNull);
      expect(w.quiet, isTrue);
    });

    test('un pez que se ve cerca se acerca y pica él', () {
      final w = BaitWatch(math.Random(2).nextDouble)..start(bait);
      final fish = [at(2.5, 0), at(15, 0)];
      final r = run(w, fish);
      expect(r.$2, 0);
      // Llegó al corcho.
      final d = fish[0] - bait;
      d.addScaled(up, -d.dot(up));
      expect(d.length, lessThanOrEqualTo(BaitWatch.arrive + 0.01));
      expect(r.$1, inInclusiveRange(0, BaitWatch.nibblesMax));
      expect(w.quiet, isFalse);
    });

    test('el ritmo cambia: nunca pica siempre igual', () {
      final times = <double>{};
      final nibbles = <int>{};
      for (var s = 0; s < 12; s++) {
        final w = BaitWatch(math.Random(100 + s).nextDouble)..start(bait);
        final r = run(w, [at(1.5, 1), at(-2, 2), at(3, -1)]);
        if (r.$2 != null) {
          times.add((r.$3 * 10).round() / 10);
          nibbles.add(r.$1);
        }
      }
      expect(times.length, greaterThan(6));
      expect(nibbles.length, greaterThan(1));
      final sorted = times.toList()..sort();
      expect(sorted.last - sorted.first, greaterThan(2));
    });

    test('uno a la vez: los demás rondan, no pican juntos', () {
      final w = BaitWatch(math.Random(5).nextDouble)..start(bait);
      final fish = [at(1, 0), at(-1.2, 0.5), at(0.5, -1.4)];
      final r = run(w, fish);
      expect(r.$2, isNotNull);
      var close = 0;
      for (final f in fish) {
        final d = f - bait;
        d.addScaled(up, -d.dot(up));
        if (d.length <= BaitWatch.arrive + 0.01) close++;
      }
      expect(close, 1);
    });

    test('el pez perdido huye y no vuelve a picar en 30 s', () {
      final w = BaitWatch(math.Random(8).nextDouble)..start(bait);
      final fish = [at(1.5, 0)];
      final r = run(w, fish);
      expect(r.$2, 0);
      w.spook(0, fish[0]);
      w.stop();
      w.start(bait);
      final again = run(w, fish, secs: 25);
      expect(again.$2, isNull);
      // Huyó lejos del corcho.
      final d = fish[0] - bait;
      d.addScaled(up, -d.dot(up));
      expect(d.length, greaterThan(1.5));
      expect(w.calm(0), isFalse);
    });

    test('el minijuego espera a los peces: sin ellos no pica', () {
      final g = FishingMinigame(math.Random(4).nextDouble)
        ..driven = true
        ..press();
      g.tick(FishingTuning.chargeSec);
      g.release();
      g.tick(FishingTuning.flySec + 0.02);
      expect(g.phase, FishPhase.waiting);
      g.tick(60);
      expect(g.phase, FishPhase.waiting);
      g.nibbleNow();
      expect(g.nibbling, isTrue);
      g.tick(0.5);
      expect(g.nibbling, isFalse);
      g.biteNow();
      expect(g.phase, FishPhase.bite);
      g.tick(FishingTuning.biteWindowSec + 0.05);
      expect(g.phase, FishPhase.lost);
    });
  });

  group('sombras', () {
    final g = _World(lakeR: 40);
    final player = Vector3(0, 210, 0);
    List<ShadowSpec> specs(int n) => [
          for (var i = 0; i < n; i++)
            ShadowSpec(
                100 + i,
                (Vector3(2.0 * i - 6, 210, 3)..normalize()) * 210,
                0.2,
                FishShadows.tint(0xc04020)),
        ];

    test('se ven los de la población, con su color, y nada más', () {
      final s = FishShadows(3);
      final list = specs(5);
      for (var i = 0; i < 120; i++) {
        s.step(1 / 60, player, null, list, g, null);
      }
      expect(s.fish.map((f) => f.id).toSet(), {100, 101, 102, 103, 104});
      for (final f in s.fish) {
        expect(f.color, isNot(FishShadows.shade));
        expect(210 - f.position.length, inInclusiveRange(0.1, 0.5));
      }
    });

    test('a lo sumo 10 a la vez, los más cerca', () {
      final s = FishShadows(3);
      final list = [
        for (var i = 0; i < 16; i++)
          ShadowSpec(i, (Vector3(i * 1.0, 210, 0)..normalize()) * 210, 0.2,
              FishShadows.shade),
      ];
      s.step(1 / 60, player, null, list, g, null);
      expect(s.fish.length, FishShadows.count);
      expect(s.fish.map((f) => f.id).every((id) => id < 10), isTrue);
    });

    test('sacado (sale de la lista) se va; comido por un pato vuelve', () {
      final s = FishShadows(4);
      var list = specs(3);
      for (var i = 0; i < 120; i++) {
        s.step(1 / 60, player, null, list, g, null);
      }
      final eaten = s.byId(101)!..eaten = true;
      list = [list[0], list[1]];
      for (var i = 0; i < 120; i++) {
        s.step(1 / 60, player, null, list, g, null);
      }
      expect(s.byId(102), isNull);
      expect(eaten.active, isFalse);
      for (var i = 0; i < 60 * 61; i += 6) {
        s.step(6 / 60, player, null, list, g, null);
      }
      expect(s.byId(101)!.active, isTrue);
    });

    test('con meta van hacia ella y suben', () {
      final s = FishShadows(6);
      final list = specs(1);
      for (var i = 0; i < 120; i++) {
        s.step(1 / 60, player, null, list, g, null);
      }
      final f = s.fish.single;
      final goal = (Vector3(1, 210, -1)..normalize()) * 210;
      f
        ..goal = goal
        ..goalSpeed = BaitWatch.swimSpeed
        ..goalRise = true;
      for (var i = 0; i < 60 * 30; i++) {
        s.step(1 / 60, player, goal, list, g, null);
      }
      final d = f.position.normalized() * 210 - goal;
      expect(d.length, lessThan(0.1));
      expect(210 - f.position.length, lessThan(0.15));
    });

    test('cada tanto uno sube y deja un anillo en la superficie', () {
      final s = FishShadows(5);
      final rises = <Vector3>[];
      for (var i = 0; i < 60 * 30; i++) {
        s.step(1 / 60, player, null, specs(4), g, (at) => rises.add(at.clone()));
      }
      expect(rises, isNotEmpty);
      for (final r in rises) {
        expect(r.length, closeTo(210, 1e-3));
      }
    });

    test('un pato caza una sombra: nada hacia ella y se zambulle encima', () {
      final home = (Vector3(30, 200, 0)..normalize()) * 210;
      final duck = Duck(id: 1, home: home, seed: 9);
      final prey = (Vector3(31.5, 200, 0)..normalize()) * 209.7;
      duck.prey = prey;
      final far = Vector3(-60, 210, 0);
      var caught = false;
      for (var i = 0; i < 60 * 20 && !caught; i++) {
        duck.step(1 / 60, far, 0, null, 0, 0, _World(lakeR: 400));
        caught = duck.caught;
      }
      expect(caught, isTrue);
    });
  });
}
