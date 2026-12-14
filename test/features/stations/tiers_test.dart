import 'package:alas_del_reino/features/building/domain/build_state.dart';
import 'package:alas_del_reino/features/digging/domain/dig_materials.dart';
import 'package:alas_del_reino/features/digging/domain/dig_ores.dart';
import 'package:alas_del_reino/features/inventory/domain/item_catalog.dart';
import 'package:alas_del_reino/features/inventory/domain/recipes.dart';
import 'package:alas_del_reino/features/stations/domain/fuel.dart';
import 'package:alas_del_reino/features/stations/domain/metal_items.dart';
import 'package:alas_del_reino/features/stations/domain/station_authority.dart';
import 'package:alas_del_reino/features/stations/domain/station_state.dart';
import 'package:alas_del_reino/features/stations/domain/tool_tiers.dart';
import 'package:flutter_test/flutter_test.dart';

/// Una base con un horno (pieza 10) y un cofre (12).
BuildState _base() {
  final b = BuildState();
  b.apply({
    'k': 'fundada',
    'b': 1,
    'c': [0.0, 100.0, 0.0],
    'u': [0.0, 1.0, 0.0],
    's': 1,
  }, me: '0');
  var s = 1;
  void put(int id, String type, double x) => b.apply({
    'k': 'construida',
    'i': id,
    'b': 1,
    'o': type,
    'x': x,
    'z': 0.0,
    'h': 0.0,
    'g': 0.0,
    'l': true,
    's': ++s,
  }, me: '0');
  put(10, 'horno', 0.5);
  put(12, 'cofre', 0.0);
  return b;
}

/// Solo el anfitrión (las pruebas de cola de `stations_test.dart` ya
/// miran que el invitado imite).
class _Kiln {
  final build = _base();
  final state = StationState();
  late final host = StationAuthority(state, build, host: '0');

  void ask(Map<String, Object?> r) {
    for (final c in host.handle(r)) {
      state.apply(c, build, me: '0');
    }
  }

  void run(double seconds) {
    for (var t = 0.0; t < seconds - 1e-9; t += 0.1) {
      for (final c in host.tick(0.1)) {
        state.apply(c, build, me: '0');
      }
    }
  }

  int chest(String id) => build.chests[12]!.count(id);
}

void main() {
  group('tiers (progresion_y_automatizacion.md §2.1)', () {
    test('cada pico rompe lo de su tier; con piedra no se pica hierro', () {
      expect(
        ToolTiers.canBreak(ToolTiers.picoPiedra, DigMaterial.copper),
        isTrue,
      );
      expect(
        ToolTiers.canBreak(ToolTiers.picoPiedra, DigMaterial.coal),
        isTrue,
      );
      expect(
        ToolTiers.canBreak(ToolTiers.picoPiedra, DigMaterial.iron),
        isFalse,
      );
      expect(
        ToolTiers.canBreak(MetalItems.picoCobre, DigMaterial.iron),
        isTrue,
      );
      expect(
        ToolTiers.canBreak(MetalItems.picoCobre, DigMaterial.crystal),
        isFalse,
      );
      expect(
        ToolTiers.canBreak(MetalItems.picoHierro, DigMaterial.crystal),
        isTrue,
      );
      // Tierra y arena, con cualquier cosa.
      expect(ToolTiers.canBreak(null, DigMaterial.soil), isTrue);
      expect(ToolTiers.tooHard(DigMaterial.iron), contains('cobre'));
    });

    test('golpes del hacha: 3 / 2,5 / 2 / 1,5 por árbol de 3', () {
      double hits(String id) => 3 / ToolTiers.power(id);
      expect(hits(ToolTiers.hachaPedernal), 3);
      expect(hits(ToolTiers.hachaRoca), 2.5);
      expect(hits(ToolTiers.hachaCobre), 2);
      expect(hits(ToolTiers.hachaHierro), 1.5);
      expect(ToolPower.isAxe(ToolTiers.hachaCobre), isTrue);
      expect(ToolPower.isPick(ToolTiers.picoCobre), isTrue);
      expect(ToolPower.isPick(ToolTiers.hachaCobre), isFalse);
    });

    test('el pico más alto parte más rápido', () {
      expect(ToolTiers.power(ToolTiers.picoPiedra), 1);
      expect(
        ToolTiers.power(ToolTiers.picoCobre),
        greaterThan(ToolTiers.power(ToolTiers.picoPiedra)),
      );
      expect(
        ToolTiers.power(ToolTiers.picoHierro),
        greaterThan(ToolTiers.power(ToolTiers.picoCobre)),
      );
    });

    test('área de la azada: 1, 1×3, 3×3', () {
      expect(ToolTiers.hoeStamp(ToolTiers.azada, (4, 4)), [(4, 4)]);
      expect(ToolTiers.hoeStamp(ToolTiers.azadaCobre, (4, 4)).length, 3);
      expect(ToolTiers.hoeStamp(ToolTiers.azadaHierro, (4, 4)).length, 9);
      expect(
        ToolTiers.hoeStamp(ToolTiers.azadaHierro, (4, 4)),
        contains((3, 5)),
      );
      expect(
        ToolTiers.hoeRectMax(ToolTiers.azada),
        lessThan(ToolTiers.hoeRectMax(ToolTiers.azadaHierro)),
      );
    });

    test('regadera: 3×3 hasta 5×5, más cargas desde el cobre', () {
      expect(
        ToolTiers.square((0, 0), ToolTiers.canSide(ToolTiers.regadera)).length,
        9,
      );
      expect(
        ToolTiers.square((
          0,
          0,
        ), ToolTiers.canSide(ToolTiers.regaderaHierro)).length,
        25,
      );
      expect(ToolTiers.canCharges(ToolTiers.regadera), 10);
      expect(ToolTiers.canCharges(ToolTiers.regaderaCobre), 20);
    });

    test('las herramientas de tier son objetos con receta', () {
      for (final t in ToolTiers.all) {
        expect(Items.isKnown(t.id), isTrue, reason: t.id);
        expect(Recipes.byId(t.id), isNotNull, reason: t.id);
      }
      expect(Recipes.byId(ToolTiers.picoCobre)!.station, Station.anvil);
      expect(Recipes.byId(ToolTiers.hachaRoca)!.station, Station.hand);
    });
  });

  group('carbón (§2)', () {
    test('hay vetas de carbón hondo, y nada arriba', () {
      expect(DigOres.share(7, DigMaterial.coal, 0.5), 0);
      expect(DigOres.share(7, DigMaterial.coal, 4), greaterThan(0.01));
      expect(DigRules.yieldOf(DigMaterial.coal), DigItems.carbonMineral);
      expect(Items.isKnown(DigItems.carbonMineral), isTrue);
    });

    test('el carbón vegetal: madera en el horno, sin combustible aparte', () {
      final r = Recipes.byId(Items.carbon)!;
      expect(r.station, Station.kiln);
      expect(Fuel.needOf(r), 0);
    });
  });

  group('combustible agnóstico (§2)', () {
    test('cualquier objeto con valor sirve; lo que sobra queda de calor', () {
      expect(Fuel.cover(1, {'carbon_mineral': 1})!.heat, 4);
      expect(Fuel.cover(1, {'palo': 4})!.take, {'palo': 4});
      expect(Fuel.cover(1, {'palo': 3}), isNull);
      expect(Fuel.cover(1, {'piedra': 9}), isNull);
    });

    test('el lingote pide combustible: de los cofres si no lo adelantas', () {
      final k = _Kiln();
      k.build.chests[12]!.add(MetalItems.menaHierro, 4);
      k.ask({
        'k': 'est_pedir',
        'i': 10,
        'r': MetalItems.lingoteHierro,
        'n': 2,
        'j': '0',
      });
      k.ask({'k': 'est_atender', 'i': 10, 'w': 'c:1', 'on': true});
      k.run(5);
      // Sin combustible no empieza.
      expect(k.state.queues[10]!.unit, isNull);
      k.build.chests[12]!.add('carbon', 1);
      k.run(40);
      // Un carbón (2 de calor) alcanza para dos lingotes.
      expect(k.chest('carbon'), 0);
      expect(k.chest(MetalItems.lingoteHierro), 2);
      expect(k.state.queues[10]!.heat, closeTo(0, 1e-9));
    });

    test('el adelanto lleva el combustible justo', () {
      final k = _Kiln();
      k.ask({
        'k': 'est_pedir',
        'i': 10,
        'r': MetalItems.lingoteCobre,
        'n': 2,
        'j': '0',
        'inv': {MetalItems.menaCobre: 4, 'madera': 9, 'carbon': 5},
      });
      expect(k.state.queues[10]!.orders.single.paid, {
        MetalItems.menaCobre: 4,
        'carbon': 1,
      });
    });

    test('el calor sobrante se guarda', () {
      final q = StationQueue(3)..heat = 1.5;
      final s = StationState()
        ..loadJson({
          'colas': [q.toJson()],
        });
      expect(s.queues[3]!.heat, 1.5);
    });
  });
}
