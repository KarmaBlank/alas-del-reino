import 'package:alas_del_reino/features/building/data/piece_records.dart';
import 'package:alas_del_reino/features/building/domain/build_state.dart';
import 'package:alas_del_reino/features/building/domain/building_items.dart';
import 'package:alas_del_reino/features/creatures/domain/gear.dart';
import 'package:alas_del_reino/features/building/domain/pieces.dart';
import 'package:alas_del_reino/features/building/domain/plants.dart';
import 'package:alas_del_reino/features/building/domain/stable_help.dart';
import 'package:alas_del_reino/features/building/domain/travel.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_family.dart';
import 'package:alas_del_reino/features/inventory/domain/item_catalog.dart';
import 'package:alas_del_reino/features/inventory/domain/recipes.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

void main() {
  group('Macetas (§10)', () {
    final def = Plants.all.first;

    test('crece con el tiempo y regar la apura', () {
      final dry = PotState()..plantNow(def.id, 0);
      final wet = PotState()
        ..plantNow(def.id, 0)
        ..water(0);
      final t = def.growSec / 3;
      expect(dry.growth(t), closeTo(1 / 3, 1e-9));
      expect(wet.growth(t), greaterThan(dry.growth(t)));
      expect(dry.ripe(def.growSec), isTrue);
      expect(dry.stage(0), 0);
      expect(PotState().stage(0), -1);
    });

    test('cosecha: 2 frutos y semillas', () {
      final h = PotState.harvest(def, 5);
      expect(h[def.crop], 2);
      expect(h[def.seed], inInclusiveRange(1, 2));
    });

    test('las 12 plantas tienen semilla y fruto en el catálogo', () {
      expect(Plants.all, hasLength(12));
      for (final p in Plants.all) {
        expect(Items.of(p.seed).id, p.seed);
        expect(Items.of(p.crop).id, p.crop);
        expect(Plants.ofSeed(p.seed), same(p));
      }
    });

    test('la sala planta, riega y cosecha', () {
      final s = BuildState()
        ..apply({'k': 'fundada', 'b': 1, 'c': [0, 1, 0], 'u': [0, 1, 0]})
        ..apply({
          'k': 'construida', 'i': 2, 'b': 1, 'o': Pieces.maceta,
          'x': 0.0, 'z': 0.0, 'h': 0.0, 'g': 0.0, 'j': '1', 'inv': {},
        });
      s.apply({'k': 'plantada', 'm': 2, 'p': def.id, 'j': '1', 't': 10.0});
      expect(s.pots[2]!.plant, def.id);
      s.apply({'k': 'regada', 'm': [2], 't': 20.0});
      expect(s.pots[2]!.wateredAt(30), isTrue);
      final fx = s.apply({
        'k': 'cosechada', 'm': 2, 'j': '1', 'o': {def.crop: 2},
        't': 10 + def.growSec,
      }, me: '1');
      expect(fx.gained[def.crop], 2);
      expect(s.pots[2]!.plant, isNull);
    });
  });

  group('Establo (§9)', () {
    test('cada elemento ayuda en lo suyo', () {
      expect(StableHelp.jobsFor([CreatureElement.plant]), {HelpJob.berries});
      expect(StableHelp.jobsFor([CreatureElement.fire, CreatureElement.water]),
          {HelpJob.light, HelpJob.water});
      // Minar lo hace la granja (`granja.md` §9).
      expect(StableHelp.trip({HelpJob.stones}, 1)['piedra'], isNull);
      expect(StableHelp.trip({HelpJob.feathers}, 31)['pluma'], 1);
    });

    test('una vuelta cada 120 s', () {
      expect(StableHelp.tripsBetween(0, 119), 0);
      expect(StableHelp.tripsBetween(100, 250), 2);
      expect(StableHelp.tripsBetween(300, 200), 0);
    });
  });

  group('Viaje rápido (§7)', () {
    test('un cristal cada 10 000 u, mínimo uno', () {
      final a = Vector3(0, 12500, 0);
      expect(TravelRules.cost(a, Vector3(0, 12500, 5)), 1);
      final far = Vector3(0, 12500, 0)
        ..applyAxisAngle(Vector3(1, 0, 0), 25000 / 12500)
        ..normalize()
        ..scale(12500);
      expect(TravelRules.cost(a, far), 3);
      // A un santuario, gratis; a una fogata, no.
      expect(TravelRules.costTo(a, TravelSpot('s:1', 'S', far, shrine: true)),
          0);
      expect(TravelRules.costTo(a, TravelSpot('f:1', 'F', far)), 3);
    });

    test('destinos sin el lugar propio, del más cerca al más lejos', () {
      final from = Vector3(0, 12500, 0);
      Vector3 at(double z) => (Vector3(0, 12500, z)..normalize()) * 12500;
      final list = TravelRules.destinations(from, [
        TravelSpot('f:1', 'Aquí', at(1)),
        TravelSpot('f:2', 'Lejos', at(900)),
        TravelSpot('f:3', 'Cerca', at(40)),
      ]);
      expect(list.map((s) => s.name), ['Cerca', 'Lejos']);
    });
  });

  group('Equipo del ave (§8, `fauna_por_planeta.md` §5)', () {
    test('poner, cambiar y sacar; dos amuletos', () {
      final g = Gear();
      const b = GearBody.bird;
      expect(g.equip('madera', b).ok, isFalse);
      expect(g.equip(GearItems.amuletoAliento, b).previous, isNull);
      // El segundo va al otro hueco: los dos suman.
      expect(g.equip(GearItems.amuletoPlaneo, b).previous, isNull);
      expect(g.effects.glideSink, lessThan(1));
      expect(g.effects.maxStamina, closeTo(1.2, 1e-9));
      // Con los dos llenos, cambia el primero.
      expect(g.equip(GearItems.amuletoSaciedad, b).previous,
          GearItems.amuletoAliento);
      expect(g.unequip(GearSlot.amulet, 1), GearItems.amuletoPlaneo);
    });

    test('alforjas con cosas no se sacan; ida y vuelta por JSON', () {
      final g = Gear()..equip(GearItems.alforjas, GearBody.bird);
      expect(g.effects.extraSlots, Gear.bagSlots);
      g.bags.add('madera', 4);
      expect(g.unequip(GearSlot.bags), isNull);
      final copy = Gear()..loadJson(g.toJson());
      expect(copy.hasBags, isTrue);
      expect(copy.bags.count('madera'), 4);
    });

    test('las recetas de la mesa de trabajo piden la mesa', () {
      expect(BuildingItems.recipes, isNotEmpty);
      for (final r in BuildingItems.recipes) {
        // Lo de tela se teje en el telar (`estaciones.md` §2).
        const woven = {
          GearItems.alforjas,
          GearItems.sillaViaje,
          GearItems.sillaJuncos,
          GearItems.cintaRoja,
        };
        expect(r.station,
            woven.contains(r.result) ? Station.loom : Station.workbench);
        expect(Recipes.all, contains(r));
      }
    });
  });

  group('Presupuesto (v2 §13)', () {
    test('una InstancedMesh por tipo: el catálogo entero entra en 128', () {
      // Cada tipo de pieza y las dos de las plantas; solo se dibujan los
      // tipos en uso (una malla sin instancias sale de la escena). El
      // presupuesto es por tipo en uso (§13); este tope solo vigila que el
      // catálogo no crezca sin mirar (64 → 72 con la leñera, fase B de
      // `progresion_y_automatizacion.md`; 72 → 96 con el kit de v3,
      // `construccion_v3.md` §10: lo que cuenta es lo visible por obra;
      // 96 → 128 con la etapa 2b).
      expect(Pieces.all.length + 2, lessThanOrEqualTo(128));
      expect(PieceRecords.fruitPrototype, Pieces.all.length + 1);
    });

    test('lo que choca: paredes con tres cápsulas, el suelo nada', () {
      final b = BuildBase(1, Vector3(0, 12500, 0), Vector3(0, 1, 0), 'A');
      PieceRecord p(String type) => PieceRecord(
          id: 1, base: 1, type: type, x: 0.2, z: 0, h: 0, yaw: 0,
          author: '', born: 0);
      expect(PieceRecords.solids(b, [p(Pieces.suelo)]), isEmpty);
      expect(PieceRecords.solids(b, [p(Pieces.pared)]).length, 3 * 9);
    });

    test('la planta muestra fruto desde la mitad', () {
      final b = BuildBase(1, Vector3(0, 12500, 0), Vector3(0, 1, 0), 'A');
      final pot = PieceRecord(
          id: 1, base: 1, type: Pieces.maceta, x: 0, z: 0, h: 0, yaw: 0,
          author: '', born: 0);
      expect(PieceRecords.plantRecords(b, pot, Plants.all.first, 0.3),
          hasLength(1));
      expect(PieceRecords.plantRecords(b, pot, Plants.all.first, 0.8),
          hasLength(2));
    });
  });
}
