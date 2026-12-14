import 'package:alas_del_reino/features/building/domain/build_state.dart';
import 'package:alas_del_reino/features/farm/domain/farm_animals.dart';
import 'package:alas_del_reino/features/farm/domain/farm_authority.dart';
import 'package:alas_del_reino/features/farm/domain/farm_state.dart';
import 'package:alas_del_reino/features/inventory/domain/item_catalog.dart';
import 'package:alas_del_reino/features/wildlife/domain/animal_agent.dart';
import 'package:alas_del_reino/features/wildlife/domain/animal_rig.dart';
import 'package:alas_del_reino/features/wildlife/domain/game_animals.dart';
import 'package:alas_del_reino/features/wildlife/domain/surface_cells.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

class _Flat implements AnimalGround {
  @override
  double floorRadius(Vector3 d) => 100;
  @override
  bool isWater(Vector3 d) => false;
}

void main() {
  group('especies', () {
    test('seis, con producto, comida y cuerpo', () {
      expect(FarmAnimals.all.map((s) => s.id),
          ['gallina', 'oveja', 'cabra', 'cerdo', 'uro', 'ciervo']);
      for (final s in FarmAnimals.all) {
        // El ciervo no da nada vivo (`fauna_por_planeta.md` §3).
        if (s.product.isNotEmpty) {
          expect(Items.isKnown(s.product), isTrue, reason: s.product);
        }
        expect(Items.isKnown(s.item), isTrue, reason: s.item);
        expect(Items.of(s.item).stack, 1);
        final wild = s == FarmAnimals.aurochs || s == FarmAnimals.deer;
        if (!wild) expect(s.def.hits, 1);
        expect(AnimalRig.count(s.def.kind), greaterThan(6));
        expect(Animals.of(s.def.kind), same(s.def));
        // Los de corral no salen como caza; el uro y el ciervo sí (§3:
        // los salvajes se capturan).
        if (s != FarmAnimals.aurochs && s != FarmAnimals.deer) {
          expect(Animals.all.contains(s.def), isFalse);
        }
      }
      expect(FarmAnimals.hen.eats('semilla_nabo_claro'), isTrue);
      expect(FarmAnimals.hen.eats('trigo_dorado'), isTrue);
      expect(FarmAnimals.sheep.eats('baya'), isFalse);
      expect(FarmAnimals.pig.eats('baya'), isTrue);
      expect(FarmAnimals.ofItem('animal_cabra'), FarmAnimals.goat);
    });

    test('las poses de granja no dan números raros', () {
      for (final s in FarmAnimals.all) {
        final out = [for (var i = 0; i < AnimalRig.count(s.def.kind); i++) PartPose()];
        AnimalRig.pose(s.def, len: s.def.length, speed: 1, gait: 0.3,
            headDown: 0.5, alertness: 0.2, t: 3, out: out, sleep: 0.4);
        for (final p in out) {
          for (final v in [p.x, p.y, p.z, p.sx, p.sy, p.sz]) {
            expect(v.isFinite, isTrue);
          }
        }
      }
    });
  });

  group('aparición', () {
    test('determinista por celda, de su hábitat y con ids propios', () {
      var groups = 0;
      for (var i = 0; i < 200; i++) {
        final c = SurfaceCell(1, i, 7);
        final a = FarmSpawner.spawnsIn(42, c, heightAboveSea: 20);
        final b = FarmSpawner.spawnsIn(42, c, heightAboveSea: 20);
        expect(a.map((s) => s.id), b.map((s) => s.id));
        if (a.isNotEmpty) groups++;
        for (final s in a) {
          expect(s.species.def.groupMin <= a.length &&
              a.length <= s.species.def.groupMax, isTrue);
        }
      }
      // ~1 de cada 4 celdas.
      expect(groups, inInclusiveRange(25, 80));
      // En el agua o la playa no hay.
      expect(FarmSpawner.spawnsIn(42, const SurfaceCell(1, 3, 3),
          heightAboveSea: -1), isEmpty);
      expect(FarmSpawner.spawnsIn(42, const SurfaceCell(1, 3, 3),
          heightAboveSea: 1), isEmpty);
    });
  });

  group('atraer con comida', () {
    test('empieza cerca y despacio, se renueva y se pierde', () {
      final l = Lure();
      expect(l.step(0.1, 5, 0, true), isFalse); // lejos
      expect(l.step(0.1, 3, 3, true), isFalse); // corriendo
      expect(l.step(0.1, 3, 0.5, true), isTrue);
      // A 8 u (más que keepReach) no se renueva: se acaba a los 30 s.
      for (var t = 0.0; t < 29; t += 1) {
        l.step(1, 8, 2, true);
      }
      expect(l.following, isTrue);
      l.step(2, 8, 2, true);
      expect(l.following, isFalse);
      // Sin la comida en la mano, deja de seguir.
      l.step(0.1, 2, 0, true);
      expect(l.step(0.1, 2, 0, false), isFalse);
      // Muy lejos, también.
      l.step(0.1, 2, 0, true);
      expect(l.step(0.1, 11, 0, true), isFalse);
    });

    test('el animal sigue al que lo atrae y no huye', () {
      final a = AnimalAgent(id: 1, def: Animals.sheep, home: Vector3(0, 100, 0),
          size: 1, seed: 3);
      a.lead = Vector3(2, 100, 0);
      for (var i = 0; i < 300; i++) {
        a.step(1 / 30, Vector3(2, 100, 0.2), 4, _Flat());
      }
      expect(a.state, isNot(AnimalState.flee));
      expect(a.position.distanceTo(Vector3(2, 100, 0)), lessThan(1.2));
    });
  });

  group('dardo de sueño', () {
    test('vuela recto, toca y duerme 45 s', () {
      final d = SleepDart(Vector3.zero(), Vector3(1, 0, 0));
      int? hit;
      for (var i = 0; i < 60 && hit == null; i++) {
        hit = d.advance(1 / 60, (p) => p.x > 3 ? 7 : null);
      }
      expect(hit, 7);
      expect(d.done, isTrue);
      final miss = SleepDart(Vector3.zero(), Vector3(0, 0, 1));
      for (var i = 0; i < 120; i++) {
        expect(miss.advance(1 / 60, (_) => null), isNull);
      }
      expect(miss.done, isTrue);
      expect(miss.position.z, closeTo(SleepDart.range, 0.31));
    });

    test('dormido no huye y despierta pasado el tiempo', () {
      final a = AnimalAgent(id: 1, def: Animals.hen, home: Vector3(0, 100, 0),
          size: 1, seed: 3);
      a.drowsy = SleepDart.sleepSec;
      for (var i = 0; i < 30 * 40; i++) {
        a.step(1 / 30, Vector3(0.3, 100, 0), 3, _Flat());
      }
      expect(a.state, AnimalState.sleep);
      for (var i = 0; i < 30 * 8; i++) {
        a.step(1 / 30, Vector3(30, 100, 0), 0, _Flat());
      }
      expect(a.drowsy, 0);
      expect(a.state, isNot(AnimalState.sleep));
    });
  });

  group('jaula', () {
    test('tiempos y lo que atrapa según el hábitat', () {
      expect(CageRules.ready(0, 359), isFalse);
      expect(CageRules.ready(0, 360), isTrue);
      expect(CageRules.ready(0, 700, nearBase: true), isFalse);
      expect(CageRules.catchOf(1, 0, AnimalHabitat.beach), isNull);
      expect(CageRules.catchOf(1, 0, null), isNull);
      expect(FarmAnimals.sheep.def.habitats, contains(AnimalHabitat.meadow));
      final m = CageRules.catchOf(5, 10, AnimalHabitat.meadow)!;
      expect(m.def.habitats, contains(AnimalHabitat.meadow));
      expect(CageRules.catchOf(5, 10, AnimalHabitat.meadow), m);
    });
  });

  group('autoridad', () {
    late FarmState state;
    late FarmAuthority host;
    setUp(() {
      state = FarmState();
      host = FarmAuthority(state, BuildState.new);
    });

    test('cazar da el botín una vez y vuelve a nacer a los 900 s', () {
      final c = host.decide({'k': 'cazar', 'i': 99, 'sp': 'oveja'},
          now: 10, who: 'yo')!;
      final fx = state.apply(c, me: 'yo');
      expect(fx.gained, {'carne': 2, 'lana': 2});
      expect(state.alive(99, 500), isFalse);
      expect(host.decide({'k': 'cazar', 'i': 99, 'sp': 'oveja'},
          now: 20, who: 'otro'), isNull);
      expect(state.alive(99, 910), isTrue);
    });

    test('cargar uno dormido lo pone en la mano', () {
      final fx = state.apply(
          host.decide({'k': 'cargar', 'i': 5, 'sp': 'gallina'},
              now: 1, who: 'yo')!,
          me: 'yo');
      expect(fx.gained, {'animal_gallina': 1});
    });

    test('jaula: armar, esperar, vaciar y levantar', () {
      final a = host.decide({'k': 'armar', 'p': [0, 100, 0]},
          now: 0, who: 'yo')!;
      expect(state.apply(a, me: 'yo').spent, {'jaula': 1});
      final id = state.cages.keys.single;
      final req = {'k': 'vaciar', 'i': id, 'hab': AnimalHabitat.meadow.index};
      expect(host.decide(req, now: 100, who: 'yo'), isNull);
      final v = host.decide(req, now: 400, who: 'yo')!;
      final fx = state.apply(v, me: 'yo');
      expect(fx.gained.keys.single, startsWith('animal_'));
      // Se rearma: hasta otros 360 s.
      expect(host.decide(req, now: 500, who: 'yo'), isNull);
      // En la playa no atrapa nada.
      expect(host.decide({...req, 'hab': AnimalHabitat.beach.index},
          now: 2000, who: 'yo'), isNull);
      final l = host.decide({'k': 'levantar', 'i': id}, now: 600, who: 'yo')!;
      expect(state.apply(l, me: 'yo').gained, {'jaula': 1});
      expect(state.cages, isEmpty);
    });

    test('tope de 12 jaulas y JSON de ida y vuelta', () {
      for (var i = 0; i < 14; i++) {
        final c = host.decide({'k': 'armar', 'p': [i, 100, 0]},
            now: i.toDouble(), who: 'yo');
        if (c != null) state.apply(c);
      }
      expect(state.cages.length, CageRules.maxPerWorld);
      state.apply(host.decide({'k': 'cazar', 'i': 3, 'sp': 'cerdo'},
          now: 0, who: 'yo')!);
      final copy = FarmState()..loadJson(state.toJson());
      expect(copy.toJson().toString(), state.toJson().toString());
      expect(copy.nextId, state.nextId);
    });
  });
}
