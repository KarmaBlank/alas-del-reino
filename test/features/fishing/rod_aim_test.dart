import 'dart:math' as math;

import 'package:alas_del_reino/features/fishing/domain/fish_catalog.dart';
import 'package:alas_del_reino/features/fishing/domain/fish_landing.dart';
import 'package:alas_del_reino/features/fishing/domain/fishing_minigame.dart';
import 'package:alas_del_reino/features/fishing/domain/rod_aim.dart';
import 'package:alas_del_reino/features/wildlife/domain/animal_rig.dart';
import 'package:flutter_test/flutter_test.dart';

/// La caña en la mano de la vista y el pez sacado (`pesca_y_cocina.md`
/// §4.2.3 y §4.2.5).
void main() {
  FishingMinigame fighting() {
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
    return g;
  }

  test('al cargar el lance la caña sube con la fuerza', () {
    final g = FishingMinigame(math.Random(1).nextDouble)..press();
    final (e0, _) = RodAim.target(g, 0);
    g.tick(FishingTuning.chargeSec);
    final (e1, s1) = RodAim.target(g, 0);
    expect(e1, closeTo(e0 + RodAim.chargeLift, 1e-9));
    expect(s1, RodAim.centerBias);
  });

  test('al soltar da el latigazo hacia abajo y vuelve', () {
    final g = FishingMinigame(math.Random(1).nextDouble)..press();
    g.tick(FishingTuning.chargeSec);
    g.release();
    expect(g.phase, FishPhase.flying);
    g.tick(RodAim.whipSec / 2);
    expect(RodAim.target(g, 0).$1,
        closeTo(RodAim.restElevation - RodAim.whipDip, 0.02));
    g.tick(RodAim.whipSec / 2 + 0.02);
    if (g.phase == FishPhase.flying) {
      expect(RodAim.target(g, 0).$1, closeTo(RodAim.restElevation, 1e-9));
    }
  });

  test('jalar a la derecha dobla la caña a la derecha, y al revés', () {
    final g = fighting();
    g.steerKeys(1);
    expect(RodAim.target(g, 0).$2,
        closeTo(RodAim.centerBias + RodAim.sideBend, 1e-9));
    g.steerKeys(-1);
    expect(RodAim.target(g, 0).$2,
        closeTo(RodAim.centerBias - RodAim.sideBend, 1e-9));
  });

  test('la tensión baja la punta y recoger la sube', () {
    final g = fighting();
    g.tension = 0;
    final (free, _) = RodAim.target(g, 0);
    g.tension = 1;
    final (taut, _) = RodAim.target(g, 0);
    expect(taut, lessThan(free));
    g.press();
    final (reeling, _) = RodAim.target(g, 0);
    expect(reeling, greaterThan(taut));
  });

  test('el resorte llega al objetivo sin saltar', () {
    final g = fighting()..steerKeys(1);
    final aim = RodAim();
    aim.step(g, 1 / 60, 0);
    expect(aim.side - RodAim.centerBias, lessThan(RodAim.sideBend * 0.3));
    for (var i = 0; i < 60; i++) {
      g.steerKeys(1);
      aim.step(g, 1 / 60, 0);
    }
    expect(aim.side, closeTo(RodAim.centerBias + RodAim.sideBend, 0.01));
  });

  test('la punta de la caña de la mano queda dentro de la vista', () {
    // Mano y largo de la caña de la vista (`HandView`, §4.2.5), campo
    // vertical de 50° y pantalla 16:9.
    const hx = 0.115, hy = -0.124, hz = 0.2, len = 0.28;
    final tanV = math.tan(25 * math.pi / 180), tanH = tanV * 16 / 9;
    for (final e in [
      RodAim.restElevation,
      RodAim.restElevation + RodAim.chargeLift,
      RodAim.restElevation - RodAim.whipDip,
      RodAim.restElevation + RodAim.reelLift - RodAim.tensionDrop,
    ]) {
      for (final s in [
        RodAim.centerBias - RodAim.sideBend,
        RodAim.centerBias + RodAim.sideBend,
      ]) {
        final x = hx + len * math.cos(e) * math.sin(s);
        final y = hy + len * math.sin(e);
        final z = hz + len * math.cos(e) * math.cos(s);
        expect((x / z).abs(), lessThan(tanH * 0.9), reason: 'e=$e s=$s');
        expect((y / z).abs(), lessThan(tanV * 0.9), reason: 'e=$e s=$s');
      }
    }
  });

  test('el pez sacado vuela a la cámara, se queda y se desvanece', () {
    expect(FishLanding.travel(0), 0);
    expect(FishLanding.lift(0), 0);
    expect(FishLanding.travel(FishLanding.flySec), closeTo(1, 1e-9));
    expect(FishLanding.lift(FishLanding.flySec), closeTo(0, 1e-9));
    expect(FishLanding.lift(FishLanding.flySec / 2),
        closeTo(FishLanding.arcHeight, 1e-9));
    expect(FishLanding.alpha(FishLanding.flySec + FishLanding.holdSec), 1);
    expect(FishLanding.alpha(FishLanding.totalSec), closeTo(0, 1e-9));
    expect(FishLanding.done(FishLanding.totalSec), isTrue);
    expect(FishLanding.done(FishLanding.flySec), isFalse);
  });

  test('el pez sacado es largo, alto y delgado, con ojos y aletas (§4.2.8)',
      () {
    final out = [
      for (var i = 0; i < AnimalRig.trophyParts; i++) PartPose(),
    ];
    AnimalRig.trophyFishPose(1, 0.3, out);
    final body = out.first;
    expect(body.sx, lessThan(body.sy * 0.6)); // delgado de perfil
    expect(body.sz, greaterThan(body.sy * 2)); // alargado
    var zMin = 0.0, zMax = 0.0;
    for (final p in out) {
      expect([p.x, p.y, p.z, p.sx, p.sy, p.sz].every((v) => v.isFinite),
          isTrue);
      zMin = math.min(zMin, p.z - p.sz);
      zMax = math.max(zMax, p.z + p.sz);
    }
    expect(zMax - zMin, greaterThan(0.9));
    expect({for (final p in out) p.slot}, {0, 1, 2, 3, 4});
  });
}
