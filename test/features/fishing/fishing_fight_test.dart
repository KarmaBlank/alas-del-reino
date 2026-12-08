import 'dart:math' as math;

import 'package:alas_del_reino/features/fishing/domain/fish_catalog.dart';
import 'package:alas_del_reino/features/fishing/domain/fishing_minigame.dart';
import 'package:flutter_test/flutter_test.dart';

/// Pelea por lados (`pesca_y_cocina.md` §4.2.2).
void main() {
  FishCatch catchOf(FishRarity r) =>
      FishCatch(FishDef('p', 'P', FishWater.sea, r, minCm: 1, maxCm: 2, color: 0), 1);

  /// Lanza con [power] de carga y clava un pez de rareza [r].
  FishingMinigame hooked(FishRarity r, {double power = 0.55, int seed = 1}) {
    final rnd = math.Random(seed);
    final g = FishingMinigame(rnd.nextDouble)..press();
    g.tick(power * FishingTuning.chargeSec);
    g.release();
    g.tick(FishingTuning.flySec + 0.02);
    expect(g.phase, FishPhase.waiting);
    g.tick(g.biteAt + 0.02);
    expect(g.phase, FishPhase.bite);
    g.hook(catchOf(r));
    expect(g.phase, FishPhase.fight);
    return g;
  }

  /// Juega un cuadro de [dt] como un jugador que contrarresta siempre y
  /// recoge solo con el pez cansado.
  void perfect(FishingMinigame g, double dt) {
    g.steerKeys(g.mood == FishMood.run ? g.pullHint.toDouble() : 0);
    if (g.mood == FishMood.tired && !g.reeling) g.press();
    if (g.mood == FishMood.run && g.reeling) g.release();
    g.tick(dt);
  }

  /// Corre hasta que la pelea termina; devuelve los segundos.
  double play(FishingMinigame g, void Function(FishingMinigame, double) bot,
      {double dt = 1 / 60, double limit = 120}) {
    var t = 0.0;
    while (g.phase == FishPhase.fight && t < limit) {
      bot(g, dt);
      t += dt;
    }
    return t;
  }

  test('contrarrestar cansa al pez; cansado, recoger lo acerca', () {
    final g = hooked(FishRarity.common);
    final d0 = g.distance;
    var t = 0.0;
    while (g.mood == FishMood.run && t < 10) {
      g.steerKeys(g.pullHint.toDouble());
      g.tick(1 / 60);
      t += 1 / 60;
    }
    expect(g.mood, FishMood.tired);
    // Un tirón perfecto dura ~runSec (más un poco por la gracia del
    // aviso, que no cansa tanto).
    expect(t, lessThan(FishingTuning.runSec(0.6) * 1.6));
    expect(g.distance, lessThan(d0 + 0.6));
    final before = g.distance;
    g.steerKeys(0);
    g.press();
    g.tick(1.0);
    expect(g.distance, closeTo(before - FishingTuning.reelSpeed, 0.05));
    expect(g.tension, lessThan(0.5));
  });

  test('seguirlo lo aleja hasta llevarse el sedal', () {
    final g = hooked(FishRarity.rare);
    play(g, (g, dt) {
      g.steerKeys(-g.pullHint.toDouble());
      g.tick(dt);
    });
    expect(g.phase, FishPhase.lost);
    expect(g.lostReason, contains('sedal'));
    expect(g.lostReason, contains('llevó'));
  });

  test('recoger mientras tira sin contrarrestar rompe el sedal', () {
    final g = hooked(FishRarity.common);
    g.press();
    final t = play(g, (g, dt) {
      g.steerKeys(0);
      g.tick(dt);
    });
    expect(g.phase, FishPhase.lost);
    expect(g.lostReason, contains('rompió'));
    expect(t, lessThan(3));
  });

  test('se recupera con menos fuerza y vuelve a tirar', () {
    final g = hooked(FishRarity.epic, power: 1);
    var sawRest = false;
    play(g, (g, dt) {
      perfect(g, dt);
      if (g.rests >= 1 && g.mood == FishMood.run && !sawRest) {
        sawRest = true;
        expect(g.staminaCap, closeTo(FishingTuning.recoverDecay, 1e-9));
      }
    });
    expect(sawRest, isTrue);
  });

  test('avisa antes de cambiar de lado y la guía ya apunta al nuevo', () {
    final g = hooked(FishRarity.common);
    final side = g.fishSide;
    var warned = false;
    for (var i = 0; i < 600 && g.fishSide == side; i++) {
      g.steerKeys(g.pullHint.toDouble());
      if (g.warning) {
        warned = true;
        expect(g.pullHint, side);
        // Jalar ya al lado nuevo no castiga durante el aviso.
        g.tick(1 / 60);
        expect(g.pullKind == PullKind.follow, isTrue);
        continue;
      }
      g.tick(1 / 60);
    }
    expect(warned, isTrue);
    expect(g.fishSide, -side);
  });

  test('un jugador perfecto saca un común en ~7 s y un legendario en ~30 s (§4.2.8)',
      () {
    final common = hooked(FishRarity.common, power: 0.55);
    expect(common.castDistance, closeTo(4, 0.1));
    final tc = play(common, perfect);
    expect(common.phase, FishPhase.won);
    printOnFailure("común: $tc s");
    expect(tc, inInclusiveRange(4, 12));

    final legend = hooked(FishRarity.legendary, power: 1);
    final tl = play(legend, perfect);
    expect(legend.phase, FishPhase.won);
    expect(tl, inInclusiveRange(20, 45));
    expect(legend.rests, greaterThanOrEqualTo(3));
  });

  test('sin contrarrestar no se cansa y se lleva el sedal pronto (§4.2.8)',
      () {
    final g = hooked(FishRarity.rare);
    final t = play(g, (g, dt) {
      g.steerKeys(0);
      g.tick(dt);
    });
    expect(g.mood, FishMood.run);
    expect(g.lostReason, 'Se llevó todo el sedal');
    expect(t, lessThan(40));
  });

  test('recoger contrarrestando acerca el pez sin romper el sedal (§4.2.8)',
      () {
    final g = hooked(FishRarity.common);
    final d0 = g.distance;
    g.press();
    for (var i = 0; i < 60; i++) {
      g.steerKeys(g.pullHint.toDouble());
      g.tick(1 / 60);
    }
    expect(g.phase, FishPhase.fight);
    expect(g.distance, lessThan(d0));
  });

  test('el paso fijo da lo mismo con cuadros de 1/30 y de 1/144', () {
    (FishPhase, double, int) run(double dt) {
      final g = hooked(FishRarity.rare, power: 0.8, seed: 7);
      final t = play(g, perfect, dt: dt);
      return (g.phase, t, g.rests);
    }

    final a = run(1 / 30), b = run(1 / 144);
    expect(a.$1, FishPhase.won);
    expect(b.$1, a.$1);
    expect(b.$3, a.$3);
    expect(b.$2, closeTo(a.$2, 0.1));
  });

  test('el ratón jala y vuelve solo a cero', () {
    final g = hooked(FishRarity.common);
    g.steerMouse(100);
    expect(g.pull, closeTo(1, 1e-9));
    g.tick(1);
    expect(g.pull.abs(), lessThan(0.1));
  });

  test('soltar la línea termina sin aviso', () {
    final g = hooked(FishRarity.common)..reelIn();
    expect(g.phase, FishPhase.idle);
    expect(g.active, isFalse);
  });
}
