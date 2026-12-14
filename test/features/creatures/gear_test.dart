import 'dart:convert';

import 'package:alas_del_reino/features/building/domain/building_items.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_family.dart';
import 'package:alas_del_reino/features/creatures/domain/gear.dart';
import 'package:alas_del_reino/features/inventory/domain/item_catalog.dart';
import 'package:alas_del_reino/features/inventory/domain/recipes.dart';
import 'package:flutter_test/flutter_test.dart';

SpeciesDef sp(int n) => codexSpecies.firstWhere((s) => s.number == n);

Object? roundTrip(Object? j) => jsonDecode(jsonEncode(j));

void main() {
  // Toro de bronce (tierra), Caballo alado (planea), Manta del velo (agua),
  // y una que no se monta.
  final toro = GearBody.of(sp(72));
  final caballo = GearBody.of(sp(68));
  final manta = GearBody.of(sp(25));
  final pequena = GearBody.of(codexSpecies.firstWhere((s) => !s.rideable));

  group('A quién le va (§5)', () {
    test('genéricas a cualquiera; la silla solo a las que se montan', () {
      for (final b in [GearBody.bird, toro, caballo, manta]) {
        expect(GearItems.byId(GearItems.silla)!.fits(b), isTrue);
        expect(GearItems.byId(GearItems.alforjas)!.fits(b), isTrue);
      }
      expect(GearItems.byId(GearItems.silla)!.fits(pequena), isFalse);
      expect(GearItems.byId(GearItems.cascabel)!.fits(pequena), isTrue);
    });

    test('el arnés de vuelo, a cualquier voladora; las aletas, al agua', () {
      final arnes = GearItems.byId(GearItems.arnesVuelo)!;
      expect(arnes.fits(GearBody.bird), isTrue);
      expect(arnes.fits(caballo), isTrue, reason: 'planea con alas');
      expect(arnes.fits(toro), isFalse);
      final aletas = GearItems.byId(GearItems.aletas)!;
      expect(aletas.fits(manta), isTrue);
      expect(aletas.fits(toro), isFalse);
      expect(aletas.fits(GearBody.bird), isFalse);
    });

    test('las raras, solo su especie; salen al estudiarla', () {
      final yugo = GearItems.forSpecies(72)!;
      expect(yugo.id, GearItems.yugoBronce);
      expect(yugo.fits(toro), isTrue);
      expect(yugo.fits(caballo), isFalse);
      expect(GearItems.forSpecies(68)!.fits(caballo), isTrue);
      expect(GearItems.forSpecies(25)!.fits(manta), isTrue);
      expect(GearItems.forSpecies(21), isNull);
    });
  });

  group('Gear', () {
    test('no se pone lo que no le va ni dos amuletos iguales', () {
      final g = Gear();
      expect(g.equip(GearItems.aletas, toro).why, GearRefusal.doesNotFit);
      expect(g.equip(GearItems.cintaRoja, toro).ok, isTrue);
      expect(g.equip(GearItems.cintaRoja, toro).why, GearRefusal.duplicate);
      expect(g.equip(GearItems.cascabel, toro).ok, isTrue);
      expect(g.amulets, [GearItems.cintaRoja, GearItems.cascabel]);
    });

    test('el efecto es el producto de todo lo puesto', () {
      final g = Gear()
        ..equip(GearItems.arnesVuelo, caballo)
        ..equip(GearItems.amuletoPlaneo, caballo);
      expect(g.effects.glideSink, closeTo(0.85 * 0.8, 1e-9));
      expect(g.effects.sprintCost, closeTo(0.9, 1e-9));
      expect(Gear().effects.glideSink, 1);
    });

    test('ida y vuelta por JSON, con alforjas y dos amuletos', () {
      final g = Gear()
        ..equip(GearItems.silla, toro)
        ..equip(GearItems.alforjas, toro)
        ..equip(GearItems.petoEscamas, toro)
        ..equip(GearItems.semillaViva, toro);
      g.bags.add('piedra', 5);
      final back = Gear.fromJson(roundTrip(g.toJson()));
      expect(back.saddle, GearItems.silla);
      expect(back.hasBags, isTrue);
      expect(back.amulets, [GearItems.petoEscamas, GearItems.semillaViva]);
      expect(back.bags.count('piedra'), 5);
    });
  });

  group('Partidas viejas', () {
    test('el equipo del ave (MountGear): un amuleto y alforjas', () {
      final old = {
        'puesto': {
          'saddle': GearItems.silla,
          'bags': GearItems.alforjas,
          'amulet': GearItems.amuletoAliento,
        },
        'alforjas': (Gear()..bags.add('madera', 3)).bags.toJson(),
      };
      final g = Gear.fromJson(roundTrip(old));
      expect(g.saddle, GearItems.silla);
      expect(g.hasBags, isTrue);
      expect(g.amulets, [GearItems.amuletoAliento, null]);
      expect(g.bags.count('madera'), 3);
    });

    test('el de compañera (CreatureLoadout): protección y amuleto', () {
      final g = Gear.fromJson({
        'saddle': GearItems.sillaJuncos,
        'armor': GearItems.testeraCorteza,
        'charm': GearItems.cascabel,
      });
      expect(g.saddle, GearItems.sillaJuncos);
      expect(g.amulets, [GearItems.testeraCorteza, GearItems.cascabel]);
      expect(g.hasBags, isFalse);
    });

    test('ids desconocidos se ignoran', () {
      final g = Gear.fromJson({
        'puesto': {
          'saddle': 'nada',
          'amuletos': ['x', GearItems.cascabel],
        },
      });
      expect(g.saddle, isNull);
      expect(g.amulets, [null, GearItems.cascabel]);
    });
  });

  test('cada pieza es un objeto; las no raras tienen receta', () {
    for (final p in GearItems.all) {
      expect(Items.of(p.id).name, p.name);
      final recipe = BuildingItems.recipes.where((r) => r.result == p.id);
      if (p.fit == GearFit.species) {
        expect(recipe, isEmpty, reason: '${p.id}: premio del Códice');
      } else {
        expect(recipe, hasLength(1), reason: p.id);
        expect(recipe.first.station, isNot(Station.hand));
      }
    }
  });
}
