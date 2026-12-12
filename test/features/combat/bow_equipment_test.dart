import 'package:alas_del_reino/features/combat/domain/bow.dart';
import 'package:alas_del_reino/features/combat/domain/combat_items.dart';
import 'package:alas_del_reino/features/combat/domain/equipment.dart';
import 'package:alas_del_reino/features/combat/domain/fixed_step.dart';
import 'package:alas_del_reino/features/inventory/domain/item_catalog.dart';
import 'package:alas_del_reino/features/inventory/domain/recipes.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

const dt = CombatStep.dt;
const r = 12500.0;

double? hold(BowDraw b, double seconds, {bool arrows = true, bool quick = false}) {
  double? shot;
  final n = (seconds / dt).round();
  for (var i = 0; i < n; i++) {
    shot ??= b.step(dt, attack: true, hasArrows: arrows, quick: quick);
  }
  return shot ?? b.step(dt, attack: false, hasArrows: arrows);
}

void main() {
  group('arco (§5)', () {
    test('tensar y soltar dispara con la tensión', () {
      final b = BowDraw();
      final shot = hold(b, 0.4);
      expect(shot, closeTo(0.5, 0.03));
    });

    test('menos de 0,2 no dispara', () {
      expect(hold(BowDraw(), 0.1), isNull);
    });

    test('a tope en 0,8 s; el Ojo de halcón tensa antes', () {
      expect(hold(BowDraw(), 1.0), 1);
      expect(hold(BowDraw(), 0.6, quick: true), 1);
    });

    test('sin flechas no tensa', () {
      final b = BowDraw();
      expect(hold(b, 0.5, arrows: false), isNull);
      expect(b.drawing, isFalse);
    });

    test('cancelar no gasta flecha', () {
      final b = BowDraw();
      for (var i = 0; i < 30; i++) {
        b.step(dt, attack: true);
      }
      expect(b.step(dt, attack: true, cancel: true), isNull);
      expect(b.step(dt, attack: false), isNull);
    });

    test('la flecha vuela, cae y se clava en el suelo', () {
      final f = ArrowFlight();
      final from = Vector3(0, r + 1.5, 0);
      f.shoot(from, Vector3(0, 0, 1), 1);
      expect(ArrowFlight.speedFor(1), 50);
      ArrowHit? ground;
      for (var i = 0; i < 300 && ground == null; i++) {
        final hits = f.step(dt, ground: (_) => r);
        if (hits.isNotEmpty) ground = hits.first;
      }
      expect(ground, isNotNull);
      expect(ground!.key, isNull);
      // Con 1,5 u de alto, gravedad 7 y 50 u/s cae a unos 33 u.
      expect(ground.at.z, inInclusiveRange(25, 40));
    });

    test('toca a una criatura en su camino (sin atravesarla)', () {
      final f = ArrowFlight();
      f.shoot(Vector3(0, r + 1, 0), Vector3(0, 0, 1), 1);
      final targets = [
        (key: 'w1', center: Vector3(0, r + 1, 10), radius: 0.6),
      ];
      String? hit;
      for (var i = 0; i < 60 && hit == null; i++) {
        final hits = f.step(dt, ground: (_) => r, targets: targets);
        for (final h in hits) {
          hit = h.key;
        }
      }
      expect(hit, 'w1');
      // Queda clavada en ella y la sigue (§17.3); a los 3 s se va.
      final a = f.arrows.single;
      expect(a.stuckTo, 'w1');
      f.follow((_) => Vector3(0, r + 1, 12));
      expect(a.position.z, closeTo(12 + a.stuckOffset.z, 1e-9));
      for (var i = 0; i < 200; i++) {
        f.step(dt, ground: (_) => r, targets: targets);
      }
      expect(f.arrows, isEmpty);
    });

    test('daño: 3 + 11 × tensión', () {
      expect(ArrowFlight.damageFor(0.2), closeTo(5.2, 1e-9));
      expect(ArrowFlight.damageFor(1), 14);
    });

    test('como mucho 48 en vuelo o clavadas (§18.30)', () {
      final f = ArrowFlight();
      for (var i = 0; i < ArrowFlight.maxArrows + 6; i++) {
        f.shoot(Vector3(0, r + 1, 0), Vector3(0, 0, 1), 0.5);
      }
      expect(f.arrows.length, ArrowFlight.maxArrows);
    });
  });

  group('equipo (§6)', () {
    test('poner, cambiar y quitar', () {
      final e = Equipment();
      expect(e.wear(CombatItems.petoCorteza), isNull);
      expect(e.wear(CombatItems.cotaCuero), CombatItems.petoCorteza);
      expect(e.wear(CombatItems.colmillo), isNull);
      expect(e.wear('baya'), isNull);
      expect(e.armor, CombatItems.cotaCuero);
      expect(e.takeOff(), CombatItems.cotaCuero);
      expect(e.takeOff(), CombatItems.colmillo);
      expect(e.takeOff(), isNull);
    });

    test('lo que hace cada cosa', () {
      final e = Equipment(armor: CombatItems.cotaEscamas, trinket: CombatItems.lazo);
      expect(e.damageReduction, 0.35);
      expect(e.walkFactor, lessThan(1));
      expect(e.abilityFactor, 1.3);
      expect(Equipment(trinket: CombatItems.colmillo).meleeFactor, 1.15);
      expect(Equipment(trinket: CombatItems.plumaLigera).postureRelief, 0.3);
      expect(Equipment(trinket: CombatItems.brote).regenDelay, 2);
      expect(Equipment(armor: CombatItems.mantoPlumas).fallFactor, 0.5);
      expect(Equipment().damageReduction, 0);
    });

    test('ida y vuelta JSON (lo desconocido no entra)', () {
      final e = Equipment(armor: CombatItems.cotaCuero, trinket: CombatItems.brote);
      final back = Equipment.fromJson(e.toJson());
      expect(back.armor, e.armor);
      expect(back.trinket, e.trinket);
      final bad = Equipment.fromJson({'armadura': 'baya'});
      expect(bad.armor, isNull);
    });

    test('recetas: flechas ×8 a mano y todo el equipo existe', () {
      final arrows = Recipes.all.firstWhere((x) => x.result == CombatItems.flecha);
      expect(arrows.count, 8);
      expect(arrows.station, Station.hand);
      expect(arrows.ingredients, {Items.palo: 1, Items.pedernal: 1});
      for (final id in [...CombatItems.armors, ...CombatItems.trinkets,
          CombatItems.lanza, CombatItems.maza]) {
        expect(Items.isKnown(id), isTrue, reason: id);
        expect(Items.of(id).stack, 1, reason: id);
        expect(Recipes.all.any((x) => x.result == id), isTrue, reason: id);
      }
    });
  });
}
