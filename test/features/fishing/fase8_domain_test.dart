import 'dart:math' as math;

import 'package:alas_del_reino/features/cooking/domain/cooking.dart';
import 'package:alas_del_reino/features/fishing/domain/breath.dart';
import 'package:alas_del_reino/features/fishing/domain/fish_catalog.dart';
import 'package:alas_del_reino/features/fishing/domain/fish_school.dart';
import 'package:alas_del_reino/features/fishing/domain/fishing_minigame.dart';
import 'package:alas_del_reino/features/inventory/domain/inventory.dart';
import 'package:alas_del_reino/features/inventory/domain/item_catalog.dart';
import 'package:alas_del_reino/features/inventory/domain/recipes.dart';
import 'package:alas_del_reino/features/wildlife/domain/animal_agent.dart';
import 'package:alas_del_reino/features/wildlife/domain/animal_rig.dart';
import 'package:alas_del_reino/features/wildlife/domain/game_animals.dart';
import 'package:alas_del_reino/features/wildlife/domain/surface_cells.dart';
import 'package:alas_del_reino/features/wildlife/domain/wild_spawner.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// Suelo plano a radio fijo y sin agua.
class _Flat implements AnimalGround {
  _Flat(this.r);
  final double r;
  @override
  double floorRadius(Vector3 d) => r;
  @override
  bool isWater(Vector3 d) => false;
}

void main() {
  group('minijuego de pesca: lance y picada (pesca_y_cocina.md §4.2.1)', () {
    const trucha = FishCatch(
        FishDef('t', 'T', FishWater.fresh, FishRarity.common,
            minCm: 1, maxCm: 2, color: 0),
        1);

    FishingMinigame cast(double Function() r) {
      final g = FishingMinigame(r)..press();
      for (var i = 0; i < 30; i++) {
        g.tick(1 / 30);
      }
      expect(g.power, closeTo(30 / 30 / FishingTuning.chargeSec, 0.05));
      g.release();
      expect(g.phase, FishPhase.flying);
      g.tick(FishingTuning.flySec + 0.01);
      expect(g.phase, FishPhase.waiting);
      return g;
    }

    test('tirar durante la espera pierde el pez', () {
      final g = cast(() => 0.5);
      g.press();
      expect(g.phase, FishPhase.lost);
      expect(g.lostReason, contains('antes'));
    });

    test('picada a tiempo clava y empieza la pelea', () {
      final g = cast(() => 0.0);
      g.tick(g.biteAt + 0.01);
      expect(g.phase, FishPhase.bite);
      g.hook(trucha);
      expect(g.phase, FishPhase.fight);
      expect(g.distance, closeTo(g.castDistance, 1e-9));
    });

    test('sin reaccionar en la ventana se va', () {
      final g = cast(() => 0.0);
      g.tick(g.biteAt + 0.01);
      g.tick(FishingTuning.biteWindowSec + 0.01);
      expect(g.phase, FishPhase.lost);
    });
  });

  group('peces (§4.3)', () {
    test('agua según altura y hondura', () {
      expect(FishCatalog.waterOf(surfaceAboveSea: 5, depth: 1), FishWater.fresh);
      expect(FishCatalog.waterOf(surfaceAboveSea: 0, depth: 3), FishWater.bay);
      expect(FishCatalog.waterOf(surfaceAboveSea: 0, depth: 20), FishWater.sea);
      expect(FishCatalog.waterOf(surfaceAboveSea: 0, depth: 60), FishWater.deep);
    });

    test('los de noche no pican de día; la rareza sigue los pesos', () {
      expect(FishCatalog.biting(FishWater.fresh, night: false).map((f) => f.id),
          isNot(contains('pez_luna')));
      expect(FishCatalog.biting(FishWater.fresh, night: true).map((f) => f.id),
          contains('pez_luna'));
      final r = math.Random(1);
      var common = 0;
      for (var i = 0; i < 2000; i++) {
        final c = FishCatalog.roll(FishWater.sea,
            night: false, power: 0, r1: r.nextDouble(), r2: r.nextDouble());
        expect(c.def.water, FishWater.sea);
        expect(c.sizeCm, inInclusiveRange(c.def.minCm, c.def.maxCm));
        if (c.def.rarity == FishRarity.common) common++;
      }
      // Mar de día: común 70 contra raro 22.
      expect(common / 2000, closeTo(70 / 92, 0.04));
    });

    test('mar hondo de día solo da el legendario', () {
      final c = FishCatalog.roll(FishWater.deep,
          night: false, power: 1, r1: 0.1, r2: 0.5);
      expect(c.def.id, 'dragon');
    });
  });

  group('fauna (§3)', () {
    final grid = SurfaceGrid(12500);

    test('la misma celda da los mismos animales', () {
      final c = grid.cellOf(Vector3(0.3, 1, 0.2));
      for (var k = 0; k < 30; k++) {
        final cell = SurfaceCell(c.face, c.i + k, c.j);
        final a = WildSpawner.spawnsIn(7, cell, heightAboveSea: 20);
        final b = WildSpawner.spawnsIn(7, cell, heightAboveSea: 20);
        expect(a.map((s) => s.id), b.map((s) => s.id));
        expect(a.map((s) => s.def.kind), b.map((s) => s.def.kind));
      }
    });

    test('cerca de una base hay menos; en la playa, cangrejos; en el agua, nada', () {
      final c = grid.cellOf(Vector3(1, 0.2, 0.1));
      var far = 0, near = 0;
      for (var k = 0; k < 300; k++) {
        final cell = SurfaceCell(c.face, c.i, c.j + k);
        far += WildSpawner.spawnsIn(3, cell, heightAboveSea: 20).length;
        near += WildSpawner.spawnsIn(3, cell, heightAboveSea: 20, nearBase: true)
            .length;
        for (final s in WildSpawner.spawnsIn(3, cell, heightAboveSea: 1)) {
          expect(s.def.kind, AnimalKind.crab);
        }
        expect(WildSpawner.spawnsIn(3, cell, heightAboveSea: -2), isEmpty);
      }
      expect(far, greaterThan(100));
      expect(near / far, closeTo(WildSpawner.nearBaseChance, 0.15));
    });

    test('las celdas cercanas rodean al jugador y la dirección vuelve a su celda', () {
      final p = Vector3(0.2, 0.9, -0.3)..normalize();
      final cells = grid.cellsNear(p * 12500, 36);
      expect(cells, contains(grid.cellOf(p)));
      expect(cells.length, inInclusiveRange(9, 60));
      for (final c in cells) {
        expect(grid.cellOf(grid.direction(c, 0.5, 0.5)), c);
      }
    });

    test('cazado reaparece a los 600 s; el botín es el de la especie', () {
      final s = WildState()..kill(42, 100 + WildSpawner.respawnSec);
      expect(s.alive(42, 300), isFalse);
      expect(s.alive(42, 700), isTrue);
      final back = WildState()..loadJson(s.toJson());
      expect(back.deadUntil[42], 700);
      expect(Animals.lootOf(Animals.deer, 0.9), {'carne': 3, 'cuero': 2, 'hueso': 2});
      expect(Animals.lootOf(Animals.pheasant, 0.1)['huevo'], 1);
      expect(Animals.lootOf(Animals.pheasant, 0.9).containsKey('huevo'), isFalse);
    });

    test('trampa: 240 s (480 cerca de base) y solo animales chicos', () {
      expect(TrapRule.ready(0, 239), isFalse);
      expect(TrapRule.ready(0, 241), isTrue);
      expect(TrapRule.ready(0, 300, nearBase: true), isFalse);
      for (var id = 0; id < 50; id++) {
        expect(TrapRule.catchOf(id, 10, AnimalHabitat.forest).small, isTrue);
        expect(TrapRule.catchOf(id, 10, AnimalHabitat.beach).kind,
            AnimalKind.crab);
      }
    });

    test('el conejo huye del jugador que corre cerca y se aleja', () {
      const r = 100.0;
      final home = Vector3(0, r, 0);
      final a = AnimalAgent(
          id: 1, def: Animals.rabbit, home: home, size: 1, seed: 3);
      final player = Vector3(1.5, r, 0);
      final g = _Flat(r);
      // Alerta 0,6 s y luego huye.
      for (var i = 0; i < 60; i++) {
        a.step(1 / 60, player, 4, g);
      }
      expect(a.state, AnimalState.flee);
      for (var i = 0; i < 180; i++) {
        a.step(1 / 60, player, 4, g);
      }
      expect(a.position.distanceTo(player), greaterThan(3));
      expect(a.position.length, closeTo(r, 0.01));
    });

    test('con el suelo desfasado no termina en NaN (congelaba el juego)',
        () {
      const r = 50.0;
      final a = AnimalAgent(
          id: 2,
          def: Animals.rabbit,
          home: Vector3(0, r, 0),
          size: 1,
          seed: 7,
          groundPhase: 0.15);
      final g = _Flat(r);
      for (var i = 0; i < 300; i++) {
        a.step(1 / 60, Vector3(30, r, 0), 0, g);
        expect(a.position.x.isNaN || a.position.y.isNaN, isFalse);
      }
      expect(a.position.length, closeTo(r, 0.01));
    });

    test('golpes: el ciervo cae al segundo', () {
      final a = AnimalAgent(
          id: 1, def: Animals.deer, home: Vector3(0, 50, 0), size: 1, seed: 1);
      expect(a.hit(1), isFalse);
      expect(a.state, AnimalState.flee);
      expect(a.hit(1), isTrue);
      expect(a.dead, isTrue);
    });

    test('cada especie arma sus piezas sin números raros', () {
      for (final d in Animals.all) {
        final out = [
          for (var i = 0; i < AnimalRig.count(d.kind); i++) PartPose(),
        ];
        AnimalRig.pose(d,
            len: d.length,
            speed: d.fleeSpeed,
            gait: 0.3,
            headDown: 0.5,
            alertness: 0.5,
            t: 1,
            out: out);
        for (final p in out) {
          for (final v in [p.x, p.y, p.z, p.pitch, p.roll, p.sx, p.sy, p.sz]) {
            expect(v.isFinite, isTrue, reason: d.name);
          }
          expect(p.y, greaterThan(-d.length), reason: d.name);
        }
      }
    });
  });

  group('sin NaN (red de seguridad)', () {
    test('un animal sin número vuelve a su casa', () {
      final home = Vector3(0, 100, 0);
      final a = AnimalAgent(
          id: 1, def: Animals.rabbit, home: home, size: 1, seed: 1);
      a.position.setValues(double.nan, 0, 0);
      a.step(1 / 60, Vector3(50, 100, 0), 0, _Flat(100));
      expect(a.position.x.isFinite, isTrue);
      expect(a.position.distanceTo(home), lessThan(0.5));
    });

    test('un pez sin número vuelve a la casa del cardumen', () {
      final home = Vector3(0, 95, 0);
      final s = FishSchool(
        def: FishCatalog.all.first,
        home: home,
        length: 0.05,
        fish: [SchoolFish(0, Vector3(double.nan, 95, 0), Vector3(0.3, 0, 0))],
      )
        ..floor = 90
        ..surface = 100;
      s.step(1 / 60, Vector3(50, 95, 0), 0);
      expect(s.fish.first.position.x.isFinite, isTrue);
    });
  });

  group('cardumen y aliento (§5)', () {
    FishSchool school() {
      final home = Vector3(0, 95, 0);
      final r = math.Random(2);
      return FishSchool(
        def: FishCatalog.all.first,
        home: home,
        length: 0.05,
        fish: [
          for (var i = 0; i < 8; i++)
            SchoolFish(
                i,
                home + Vector3(r.nextDouble(), r.nextDouble(), r.nextDouble()),
                Vector3(0.3, 0, 0)),
        ],
      )
        ..floor = 90
        ..surface = 100;
    }

    test('no se aleja de su casa y se agarra yendo despacio', () {
      final s = school();
      final far = Vector3(50, 95, 0);
      for (var i = 0; i < 600; i++) {
        s.step(1 / 60, far, 0);
      }
      for (final f in s.fish) {
        expect(f.position.distanceTo(s.home), lessThan(FishSchool.homeRadius + 1));
      }
      final f = s.fish.first;
      expect(s.grabbable(f.position, 1), isNotNull);
      expect(s.grabbable(f.position, 4), isNull);
    });

    test('el nadador rápido los dispersa', () {
      final s = school();
      final f = s.fish.first;
      s.step(1 / 60, f.position + Vector3(0.2, 0, 0), 5);
      expect(s.scared, greaterThan(0));
      expect(s.grabbable(f.position, 1), isNull);
    });

    test('aliento: baja abajo, se llena arriba, doble con la sopa', () {
      final b = Breath();
      b.step(10, underwater: true);
      expect(b.left, closeTo(20, 1e-9));
      b.step(25, underwater: true);
      expect(b.empty, isTrue);
      b.step(Breath.refillSec, underwater: false);
      expect(b.full, isTrue);
      b.step(0.01, underwater: false, multiplier: 2);
      expect(b.max, 60);
      b.step(1, underwater: true, free: true, multiplier: 2);
      expect(b.left, 60);
    });

    test('oxígeno vacío duele 4/s, no antes ni montado', () {
      expect(Breath.drownDamage(1, underwater: true, empty: false), 0);
      expect(Breath.drownDamage(1, underwater: false, empty: true), 0);
      expect(
          Breath.drownDamage(1, underwater: true, empty: true, free: true), 0);
      expect(Breath.drownDamage(0.5, underwater: true, empty: true),
          closeTo(2, 1e-9));
    });

    test('la barra se ve al bajar y se va 1 s después de llenarse', () {
      final b = Breath();
      b.step(0.5, underwater: false);
      expect(b.shown, lessThan(0.01));
      for (var i = 0; i < 60; i++) {
        b.step(1 / 60, underwater: true);
      }
      expect(b.shown, greaterThan(0.9));
      for (var i = 0; i < 60 * 5; i++) {
        b.step(1 / 60, underwater: false);
      }
      expect(b.shown, lessThan(0.05));
    });

    test('pez a mano: delante y cerca; no atrás, lejos ni disperso', () {
      final s = school();
      for (final f in s.fish) {
        f.fade = 1;
      }
      final f = s.fish.first;
      final look = Vector3(1, 0, 0);
      // Ojos 0,4 u detrás del pez, mirándolo.
      expect(s.inReach(f.position - look * 0.4, look), isNotNull);
      // De espaldas: no.
      expect(s.inReach(f.position + look * 0.4, look), isNull);
      // Lejos: no.
      final far = f.position - look * 3;
      final got = s.inReach(far, look);
      expect(got == null || got.position.distanceTo(far) < 1, isTrue);
      // Aún sin aparecer: no.
      for (final g in s.fish) {
        g.fade = 0.2;
      }
      expect(s.inReach(f.position - look * 0.4, look), isNull);
      for (final g in s.fish) {
        g.fade = 1;
      }
      s.scared = 1;
      expect(s.inReach(f.position - look * 0.4, look), isNull);
    });
  });

  group('cocina (§6)', () {
    test('los platos no se fabrican en el panel: solo la olla', () {
      for (final d in Dishes.all) {
        expect(Recipes.byId(d.id), isNull, reason: d.id);
      }
      final olla = Recipes.byId(Items.olla)!;
      expect(olla.ingredients, {Items.piedra: 5});
      final inv = Inventory()..add(Items.piedra, 5);
      Crafting.craft(olla, inv, nearCampfire: false);
      expect(inv.count(Items.olla), 1);
    });

    test('se aprende la olla al recoger un pez cualquiera', () {
      final c = Crafting();
      final fresh = c.learnFrom('pez_sardina').map((r) => r.id);
      expect(fresh, contains(Items.olla));
      expect(c.learnFrom(Items.cuerda).map((r) => r.id),
          containsAll([Items.cana, Items.trampa]));
    });

    test('efectos: no se suman, se renuevan; tope; guardado', () {
      final b = MealBuffs();
      final (asado, _) = Dishes.ofItem('pescado_asado')!;
      final (sopa, _) = Dishes.ofItem('sopa_pescador')!;
      final (tortilla, _) = Dishes.ofItem('tortilla')!;
      final (guiso, _) = Dishes.ofItem('guiso_cazador')!;
      b.eat(asado);
      b.step(100);
      b.eat(asado, grade: DishGrade.fine);
      expect(b.active.length, 1);
      expect(b.active.first.left, 270);
      expect(b.regenMultiplier, 2);
      b
        ..eat(sopa)
        ..eat(tortilla)
        ..eat(guiso);
      expect(b.active.length, 3);
      final back = MealBuffs()..loadJson(b.toJson());
      expect(back.active.map((a) => a.kind), b.active.map((a) => a.kind));
      b.step(1000);
      expect(b.active, isEmpty);
    });

    test('a una criatura le da lo de criatura; quemado rinde la mitad', () {
      final b = MealBuffs();
      final (guiso, _) = Dishes.ofItem('guiso_cazador')!;
      b.eat(guiso, creature: true);
      expect(b.has(MealEffectKind.regen), isFalse);
      expect(b.stamina, closeTo(0.25, 1e-9));
      expect(b.endurance, closeTo(0.15, 1e-9));
      final q = MealBuffs()..eat(guiso, grade: DishGrade.burnt, creature: true);
      expect(q.stamina, closeTo(0.125, 1e-9));
      expect(q.active.first.left, 150);
      expect(Dishes.ofItem('guiso_cazador_quemado')!.$2, DishGrade.burnt);
    });

    test('todos los objetos nuevos existen en el catálogo', () {
      for (final id in [
        Items.cana, Items.trampa, Items.carne, Items.cuero, Items.hueso,
        Items.pluma, Items.concha, Items.huevo,
        for (final f in FishCatalog.all) f.itemId,
        for (final d in Dishes.all) ...[d.id, d.fineId, d.burntId],
        Items.olla,
      ]) {
        expect(Items.isKnown(id), isTrue, reason: id);
      }
    });
  });
}
