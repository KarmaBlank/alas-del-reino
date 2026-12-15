import 'package:alas_del_reino/features/building/domain/build_state.dart';
import 'package:alas_del_reino/features/creatures/domain/gear.dart';
import 'package:alas_del_reino/features/building/domain/plants.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_family.dart';
import 'package:alas_del_reino/features/farm/domain/farm_authority.dart';
import 'package:alas_del_reino/features/farm/domain/farm_hands.dart';
import 'package:alas_del_reino/features/farm/domain/farm_state.dart';
import 'package:alas_del_reino/features/farm/domain/helper_jobs.dart';
import 'package:alas_del_reino/features/farm/domain/plots.dart';
import 'package:alas_del_reino/features/fishing/domain/fish_catalog.dart';
import 'package:alas_del_reino/features/inventory/domain/item_catalog.dart';
import 'package:alas_del_reino/features/inventory/domain/recipes.dart';
import 'package:alas_del_reino/features/farm/domain/farm_items.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

void main() {
  group('oficios (§9.1)', () {
    test('salen del elemento y la forma; puede haber dos', () {
      expect(
          HelperJobs.of(
              elements: [CreatureElement.water],
              mount: MountKind.water,
              aquatic: true,
              size: 0.3),
          {FarmJob.water, FarmJob.fish});
      expect(
          HelperJobs.of(
              elements: [CreatureElement.plant, CreatureElement.stone],
              mount: MountKind.none,
              aquatic: false,
              size: 0.2),
          {
            FarmJob.sow,
            FarmJob.cultivate,
            FarmJob.bench,
            FarmJob.weave,
            FarmJob.till,
            FarmJob.mine,
            FarmJob.forge,
            // Piedra leña (`progresion_y_automatizacion.md` §4.5).
            FarmJob.chop,
          });
      // Las grandes cargan aunque no se monten; el ave no.
      expect(
          HelperJobs.of(
              elements: [CreatureElement.fire],
              mount: MountKind.none,
              aquatic: false,
              size: 0.8),
          {
            FarmJob.carry,
            FarmJob.smelt,
            FarmJob.forge,
            FarmJob.chop,
            // Acarrea (`progresion_y_automatizacion.md` §4.6).
            FarmJob.haul,
          });
      expect(
          HelperJobs.of(
              elements: [CreatureElement.wind],
              mount: MountKind.air,
              aquatic: false,
              size: 0.4),
          {FarmJob.weave, FarmJob.haul});
      expect(HelperJobs.describe({FarmJob.fish, FarmJob.water}).map((d) => d.job),
          ['Regar', 'Pescar']);
    });

    test('el nivel rinde más y el vínculo da tiradas extra', () {
      expect(HelperJobs.scale(1), 1);
      expect(HelperJobs.scale(50), closeTo(1.98, 1e-9));
      var low = 0, high = 0, glassLow = 0, glassHigh = 0;
      for (var r = 0; r < 600; r++) {
        final a = HelperJobs.mineTrip(1, 0, r * 7919);
        final b = HelperJobs.mineTrip(50, 5, r * 7919);
        low += a['piedra']!;
        high += b['piedra']!;
        expect(a['piedra'], inInclusiveRange(2, 4));
        glassLow += a['cristal'] ?? 0;
        glassHigh += b['cristal'] ?? 0;
        for (final k in b.keys) {
          expect(Items.isKnown(k), isTrue, reason: k);
        }
      }
      expect(high / low, closeTo(1.98, 0.05));
      expect(glassHigh, greaterThan(glassLow));
      // ~1 de cada 3 vueltas trae cristal.
      expect(glassLow / 600, closeTo(1 / 3, 0.08));
    });

    test('pescar: un pez del agua de la base, nada sin agua', () {
      expect(HelperJobs.fishTrip(null, 1, 5, night: false), isEmpty);
      final f = HelperJobs.fishTrip(FishWater.bay, 1, 12345, night: false);
      expect(f.values.single, 1);
      expect(FishCatalog.isFish(f.keys.single), isTrue);
      expect(Items.isKnown(f.keys.single), isTrue);
    });

    test('vínculo: +1 cada 10 vueltas', () {
      expect(HelperJobs.bondFrom(0, 9), 0);
      expect(HelperJobs.bondFrom(9, 10), 1);
      expect(HelperJobs.bondFrom(5, 31), 3);
    });
  });

  group('en la base', () {
    late BuildState build;
    late FarmState state;
    late FarmAuthority host;
    setUp(() {
      build = BuildState();
      build.bases[1] =
          BuildBase(1, Vector3(0, 100, 0), Vector3(0, 1, 0), 'Prueba');
      state = FarmState();
      host = FarmAuthority(state, () => build);
      final keys = [for (var i = 0; i < 3; i++) PlotRules.key(i, 0)];
      state.apply(host.decide({'k': 'arar', 'b': 1, 'c': keys},
          now: 0, who: 'yo')!);
      state.apply(host.decide(
          {'k': 'sembrar', 'b': 1, 'c': keys, 'p': 'nabo_claro', 'n': 3},
          now: 0, who: 'yo')!);
    });

    test('riega lo sembrado y no hace nada si no toca', () {
      expect(host.decide({'k': 'ayudar', 'b': 1}, now: 10, who: 'yo'), isNull);
      final c = host.decide({'k': 'ayudar', 'b': 1, 'regar': true},
          now: 10, who: 'yo')!;
      state.apply(c);
      for (final p in state.plotsOf(1).values) {
        expect(p.wetAt(20), isTrue);
      }
    });

    test('cultiva: cosecha, vuelve a sembrar y lo demás es de quien pide', () {
      final ripe = Plants.of('nabo_claro')!.growSec * 4;
      final c = host.decide({'k': 'ayudar', 'b': 1, 'cultivar': 1},
          now: ripe, who: 'yo')!;
      final fx = state.apply(c, me: 'yo');
      expect(fx.gained, isNotEmpty);
      for (final p in state.plotsOf(1).values) {
        expect(p.plant, 'nabo_claro');
        expect(p.ripe(ripe + 1), isFalse);
      }
      final copy = FarmState()..loadJson(state.toJson());
      expect(copy.toJson().toString(), state.toJson().toString());
    });
  });

  group('afuera contigo (§9.2)', () {
    test('la de carga abre 4 casillas en las alforjas', () {
      final g = Gear()..equip(GearItems.alforjas, GearBody.bird);
      expect(g.openSlots, Gear.bagSlots);
      // 10 casillas de 99 piedras como mucho; con carga, 14.
      final cap = Items.of('piedra').stack;
      expect(g.bagRoom('piedra'), Gear.bagSlots * cap);
      expect(g.putInBags('piedra', 99999), Gear.bagSlots * cap);
      expect(g.bagRoom('piedra'), 0);
      g.carrier = true;
      expect(g.effects.extraSlots, 14);
      expect(g.putInBags('palo', 3), 3);
      expect(g.shownSlots, 14);
      // Se va la compañera: lo que quedó se ve y se saca, no entra más.
      g.carrier = false;
      expect(g.shownSlots, 11);
      expect(g.bagRoom('hoja'), 0);
      expect(g.bagRoom('palo'), Items.of('palo').stack - 3);
      final copy = Gear()..loadJson(g.toJson());
      expect(copy.bags.count('palo'), 3);
    });

    test('la que mina: uno de cada 3 bloques da uno más', () {
      expect([for (var n = 1; n <= 6; n++) HelperJobs.mineBonus(n)],
          [false, false, true, false, false, true]);
      expect(HelperJobs.mineBonus(0), isFalse);
    });

    test('la lana: cuerda y alforjas, sin pisar otras recetas', () {
      final ids = [for (final r in Recipes.all) r.id];
      expect(ids.toSet().length, ids.length);
      final rope = Recipes.byId('cuerda_lana')!;
      expect(rope.result, 'cuerda');
      expect(rope.ingredients, {FarmItems.lana: 1});
      expect(Recipes.byId('cuerda')!.ingredients, isNot(contains(FarmItems.lana)));
      expect(Recipes.byId('alforjas_lana')!.result, GearItems.alforjas);
      final learned = Crafting().learnFrom(FarmItems.lana).map((r) => r.id);
      expect(learned, containsAll(['cuerda_lana', 'alforjas_lana']));
    });
  });

  group('tareas, estacas, saco y gente (§9.2–§9.4)', () {
    late BuildState build;
    late FarmState state;
    late FarmAuthority host;
    Map<String, Object?>? ask(Map<String, Object?> r, double now,
            [String who = 'yo']) =>
        host.decide(r, now: now, who: who);
    void run(Map<String, Object?> r, double now, [String who = 'yo']) =>
        state.apply(ask(r, now, who)!, me: who);
    setUp(() {
      build = BuildState();
      build.bases[1] =
          BuildBase(1, Vector3(0, 100, 0), Vector3(0, 1, 0), 'Prueba');
      state = FarmState();
      host = FarmAuthority(state, () => build);
    });

    test('la lista de tareas: todo, aptitudes, descansa y despedir', () {
      const skills = {FarmJob.water, FarmJob.fish};
      expect(HelperJobs.cycle(skills),
          ['todo', 'water', 'fish', 'descansa']);
      expect(HelperJobs.next(skills, 'descansa'), 'todo');
      expect(HelperJobs.next(HelperJobs.people, 'descansa', canFire: true),
          HelperJobs.fire);
      expect(HelperJobs.active(skills, 'todo'), skills);
      expect(HelperJobs.active(skills, 'fish'), {FarmJob.fish});
      expect(HelperJobs.active(skills, 'descansa'), isEmpty);
      // Una tarea que ya no sabe cuenta como todo.
      expect(HelperJobs.active(skills, 'till'), skills);
      expect(HelperJobs.label('water'), 'Regar');
    });

    test('las estacas se aran de a 4 por vuelta, en orden', () {
      final keys = [for (var i = 0; i < 6; i++) PlotRules.key(i, 0)];
      run({'k': 'estacar', 'b': 1, 'c': keys, 'on': true}, 0);
      expect(state.marksOf(1).length, 6);
      run({'k': 'ayudar', 'b': 1, 'arar': HelperJobs.tillPerTrip}, 1);
      expect(state.tilledIn(1), 4);
      expect(state.marksOf(1).length, 2);
      // Un viaje que se ve: solo esa celda.
      run({'k': 'ayudar', 'b': 1, 'arar': 1, 'solo': [keys[5]]}, 2);
      expect(state.plotsOf(1).containsKey(keys[5]), isTrue);
      expect(state.marksOf(1), {keys[4]});
      // Quitar la estaca; sobre lo arado no se pone.
      run({'k': 'estacar', 'b': 1, 'c': [keys[4]], 'on': false}, 3);
      expect(state.marksOf(1), isEmpty);
      expect(ask({'k': 'estacar', 'b': 1, 'c': [keys[0]], 'on': true}, 4),
          isNull);
    });

    test('sembrar del saco con el plan; lo que sobra de semilla al saco',
        () {
      final k = PlotRules.key(0, 0);
      run({'k': 'arar', 'b': 1, 'c': [k]}, 0);
      run({'k': 'sembrar', 'b': 1, 'c': [k], 'p': 'nabo_claro', 'n': 1}, 0);
      final def = Plants.of('nabo_claro')!;
      // Cosechada a mano: queda vacía con su plan.
      run({'k': 'cosechar', 'b': 1, 'c': [k]}, def.growSec * 4);
      expect(state.plotsOf(1)[k]!.plant, isNull);
      expect(state.plotsOf(1)[k]!.plan, 'nabo_claro');
      // Sin semillas en el saco no siembra.
      expect(ask({'k': 'ayudar', 'b': 1, 'sembrar': true}, def.growSec * 4),
          isNull);
      run({'k': 'saco', 'b': 1, 'p': def.seed, 'n': 5}, def.growSec * 4);
      expect(state.sackOf(1)[def.seed], 5);
      run({'k': 'ayudar', 'b': 1, 'sembrar': true}, def.growSec * 4 + 1);
      expect(state.plotsOf(1)[k]!.plant, 'nabo_claro');
      expect(state.sackOf(1)[def.seed], 4);
      // El saco tiene tope.
      run({'k': 'saco', 'b': 1, 'p': def.seed, 'n': 99}, 0);
      expect(state.sackOf(1)[def.seed], HelperJobs.sackMax);
      // Se guarda.
      final copy = FarmState()..loadJson(state.toJson());
      expect(copy.sackOf(1), state.sackOf(1));
      expect(copy.plotsOf(1)[k]!.plan, 'nabo_claro');
    });

    test('contratar: pago, un pariente por vecino, 3 por base', () {
      Map<String, Object?> hire(String from) => {
            'k': 'contratar',
            'b': 1,
            'n': 'Ilse $from',
            'co': 0x336699,
            'de': from,
            'o': {'azada': 1, 'regadera': 1},
          };
      final fx = state.apply(ask(hire('a'), 5)!, me: 'yo');
      expect(fx.spent, {'azada': 1, 'regadera': 1});
      expect(state.handsAt(1).single.name, 'Ilse a');
      expect(state.handsAt(1).single.who, 'yo');
      expect(ask(hire('a'), 6), isNull);
      run(hire('b'), 6);
      run(hire('c'), 6);
      expect(ask(hire('d'), 6), isNull);
      // Tarea y despedir.
      final h = state.handsAt(1).first;
      run({'k': 'tarea', 'h': h.id, 'ta': 'water'}, 7);
      expect(state.hands[h.id]!.jobs, {FarmJob.water});
      expect(ask({'k': 'tarea', 'h': h.id, 'ta': 'fish'}, 7), isNull);
      final copy = FarmState()..loadJson(state.toJson());
      expect(copy.hands[h.id]!.task, 'water');
      expect(FarmHand.fromJson(h.toJson())!.from, h.from);
      run({'k': 'despedir', 'h': h.id}, 8);
      expect(state.handsAt(1).length, 2);
      // Sin la base no hay contrato.
      expect(ask({...hire('z'), 'b': 9}, 9), isNull);
    });

    test('una aldeana reclutada se muda con su oficio y necesita lecho', () {
      Map<String, Object?> move(String id) => {
            'k': 'contratar',
            'b': 1,
            'n': 'Tova $id',
            'co': 0x884422,
            'de': id,
            'of': 'herreria',
            'pi': 0x8a5a3a,
            'al': 1.1,
            'an': 0.9,
            'ald': 'Tirvanel',
          };
      var beds = 0;
      host.beds = (b) => b == 1 ? beds : 0;
      expect(ask(move('v1'), 5), isNull);
      beds = 1;
      run(move('v1'), 5);
      final h = state.handsAt(1).single;
      expect(h.recruit, isTrue);
      expect(h.trade, HandTrade.herreria);
      expect(h.skills, {FarmJob.smelt, FarmJob.forge});
      expect(HelperJobs.stations(h.jobs),
          {CraftStation.kiln, CraftStation.anvil});
      expect((h.skin, h.tall, h.wide, h.village),
          (0x8a5a3a, 1.1, 0.9, 'Tirvanel'));
      // El lecho ya está ocupado; un pariente (§9.4) no necesita.
      expect(host.freeBeds(1), 0);
      expect(ask(move('v2'), 6), isNull);
      run({
        'k': 'contratar',
        'b': 1,
        'n': 'Ilse',
        'co': 1,
        'de': 'vecino',
        'o': {'azada': 1, 'regadera': 1},
      }, 6);
      expect(state.handsAt(1).length, 2);
      // El vecino que recomendó a un pariente sigue en su casa y se puede
      // mudar él mismo; la que ya se mudó, no otra vez.
      expect(state.moved('vecino'), isFalse);
      expect(state.recommended('vecino'), isTrue);
      expect(state.moved('v1'), isTrue);
      beds = 3;
      expect(ask(move('v1'), 7), isNull);
      expect(ask(move('vecino'), 7), isNotNull);
      // Ida y vuelta por JSON.
      final copy = FarmState()..loadJson(state.toJson());
      final back = copy.hands[h.id]!;
      expect((back.trade, back.skin, back.tall, back.wide, back.village),
          (h.trade, h.skin, h.tall, h.wide, h.village));
    });
  });
}
