import 'package:alas_del_reino/features/building/domain/build_state.dart';
import 'package:alas_del_reino/features/building/domain/mount_gear.dart';
import 'package:alas_del_reino/features/building/domain/travel.dart';
import 'package:alas_del_reino/features/combat/domain/combat_items.dart';
import 'package:alas_del_reino/features/inventory/domain/item_catalog.dart';
import 'package:alas_del_reino/features/inventory/domain/recipes.dart';
import 'package:alas_del_reino/features/resources/domain/chopping.dart';
import 'package:alas_del_reino/features/stations/domain/metal_items.dart';
import 'package:alas_del_reino/features/stations/domain/station_authority.dart';
import 'package:alas_del_reino/features/stations/domain/station_state.dart';
import 'package:flutter_test/flutter_test.dart';

/// Una base con un horno (pieza 10), un telar (11) y un cofre (12).
BuildState _base({bool chest = true}) {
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
  put(11, 'telar', -0.5);
  if (chest) put(12, 'cofre', 0.0);
  return b;
}

/// Anfitrión e invitado: aplican los mismos cambios.
class _Room {
  _Room({bool chest = true})
      : build = _base(chest: chest),
        guestBuild = _base(chest: chest) {
    host = StationAuthority(state, build, host: '0');
  }

  final BuildState build, guestBuild;
  final StationState state = StationState(), guest = StationState();
  late final StationAuthority host;
  final Map<String, int> hostGot = {}, hostSpent = {};
  final Map<String, int> guestGot = {}, guestSpent = {};

  void _run(List<Map<String, Object?>> changes) {
    for (final c in changes) {
      final a = state.apply(c, build, me: '0');
      final b = guest.apply(c, guestBuild, me: '1');
      a.gained.forEach((k, v) => hostGot[k] = (hostGot[k] ?? 0) + v);
      a.spent.forEach((k, v) => hostSpent[k] = (hostSpent[k] ?? 0) + v);
      b.gained.forEach((k, v) => guestGot[k] = (guestGot[k] ?? 0) + v);
      b.spent.forEach((k, v) => guestSpent[k] = (guestSpent[k] ?? 0) + v);
    }
  }

  List<Map<String, Object?>> ask(Map<String, Object?> r) {
    final c = host.handle(r);
    _run(c);
    return c;
  }

  /// Corre [seconds] en pasos de 0,1 s (el invitado imita el avance).
  void run(double seconds) {
    for (var t = 0.0; t < seconds - 1e-9; t += 0.1) {
      final c = host.tick(0.1);
      guest.advance(0.1);
      _run(c);
    }
  }
}

void main() {
  group('qué receta va dónde (estaciones.md §2)', () {
    test('lingotes en el horno, tela en el telar, hierro en el yunque', () {
      expect(Recipes.byId(MetalItems.lingoteCobre)!.station, Station.kiln);
      expect(Recipes.byId(MetalItems.lingoteCobre)!.ingredients,
          {MetalItems.menaCobre: 2});
      expect(Recipes.byId(MetalItems.lingoteHierro)!.ingredients,
          {MetalItems.menaHierro: 2});
      expect(Recipes.byId(MetalItems.tela)!.station, Station.loom);
      expect(Recipes.byId(MetalItems.hachaHierro)!.station, Station.anvil);
      expect(Recipes.byId(MetalItems.picoHierro)!.station, Station.anvil);
    });

    test('la lana y las alforjas pasan al telar', () {
      expect(Recipes.byId('cuerda_lana')!.station, Station.loom);
      expect(Recipes.byId('alforjas_lana')!.station, Station.loom);
      expect(Recipes.byId(GearItems.alforjas)!.station, Station.loom);
      expect(Recipes.byId(CombatItems.mantoPlumas)!.station, Station.loom);
    });

    test('el Tab hace lo de a mano y la fogata; lo demás se encarga', () {
      expect(Crafting.inTab(Recipes.byId(Items.hacha)!), isTrue);
      expect(Crafting.inTab(Recipes.byId(MetalItems.tela)!), isFalse);
      expect(Crafting.inTab(Recipes.byId(TravelRules.crystal)!), isFalse);
    });

    test('ids únicos y los objetos nuevos existen', () {
      final ids = [for (final r in Recipes.all) r.id];
      expect(ids.toSet().length, ids.length);
      final items = [for (final d in Items.all) d.id];
      expect(items.toSet().length, items.length);
      for (final id in [
        MetalItems.menaCobre,
        MetalItems.menaHierro,
        MetalItems.lingoteCobre,
        MetalItems.lingoteHierro,
        MetalItems.tela,
        MetalItems.hachaHierro,
        MetalItems.picoHierro,
      ]) {
        expect(Items.isKnown(id), isTrue, reason: id);
      }
      expect(Items.of(MetalItems.hachaHierro).isTool, isTrue);
    });

    test('se aprenden al recoger la mena y el lingote', () {
      final c = Crafting();
      expect(c.learnFrom(MetalItems.menaCobre).map((r) => r.id),
          contains(MetalItems.lingoteCobre));
      expect(c.learnFrom(MetalItems.lingoteHierro).map((r) => r.id),
          containsAll([MetalItems.hachaHierro, MetalItems.picoHierro]));
    });

    test('tiempo por unidad: el de la receta o el de su estación', () {
      expect(StationRules.secondsOf(Recipes.byId(MetalItems.lingoteHierro)!),
          12);
      expect(StationRules.secondsOf(Recipes.byId(MetalItems.tela)!), 6);
      expect(StationRules.secondsOf(Recipes.byId(TravelRules.crystal)!), 6);
    });
  });

  group('el hierro rinde más (§2.1)', () {
    // Desde la fase A el hacha de hierro vale ×2 (golpes 3 → 1,5,
    // `progresion_y_automatizacion.md` §2.1).
    test('el hacha de hierro tumba en 4 lo que la de pedernal en 8', () {
      expect(ChopTuning.hitsToFell(0.3), 8);
      expect(ToolPower.hitsWith(Items.hacha, 8), 8);
      expect(ToolPower.hitsWith(MetalItems.hachaHierro, 8), 4);
      expect(ToolPower.hitsWith(MetalItems.hachaHierro, 4), 2);
    });

    test('el pico de hierro parte en menos golpes', () {
      expect(ToolPower.hitsWith(MetalItems.picoHierro, 6), 4);
      expect(ToolPower.isPick(MetalItems.picoHierro), isTrue);
      expect(ToolPower.isAxe(MetalItems.hachaHierro), isTrue);
      expect(ToolPower.of('pico_piedra'), 1);
    });
  });

  group('la cola (§4)', () {
    test('encargar con adelanto: sale de mi mochila', () {
      final r = _Room();
      r.ask({
        'k': 'est_pedir',
        'i': 10,
        'r': MetalItems.lingoteCobre,
        'n': 2,
        'j': '1',
        'inv': {MetalItems.menaCobre: 9},
      });
      final q = r.state.queues[10]!;
      expect(q.orders.single.left, 2);
      // Nunca más de lo que pide el pedido entero.
      expect(q.orders.single.paid, {MetalItems.menaCobre: 4});
      expect(r.guestSpent, {MetalItems.menaCobre: 4});
      expect(r.hostSpent, isEmpty);
    });

    test('una receta de otra estación no se encarga', () {
      final r = _Room();
      expect(
          r.ask({
            'k': 'est_pedir',
            'i': 11,
            'r': MetalItems.lingoteCobre,
            'n': 1,
            'j': '1'
          }),
          isEmpty);
      expect(r.ask({'k': 'est_pedir', 'i': 99, 'r': 'tela', 'n': 1}), isEmpty);
    });

    test('sin nadie que atienda no avanza; atendiendo, termina y llega a '
        'quien la encargó', () {
      final r = _Room();
      r.ask({
        'k': 'est_pedir',
        'i': 10,
        'r': MetalItems.lingoteCobre,
        'n': 1,
        'j': '1',
        // Y la madera que quema (`progresion_y_automatizacion.md` §2).
        'inv': {MetalItems.menaCobre: 2, Items.madera: 1},
      });
      r.run(30);
      expect(r.state.queues[10]!.unit, isNull);
      r.ask({'k': 'est_atender', 'i': 10, 'j': '1', 'on': true});
      r.run(5);
      expect(r.state.queues[10]!.unit!.progress, closeTo(0.5, 0.02));
      expect(r.guest.queues[10]!.unit!.progress, closeTo(0.5, 0.02));
      r.run(5.2);
      expect(r.guestGot, {MetalItems.lingoteCobre: 1});
      expect(r.state.queues[10]!.idle, isTrue);
    });

    test('sin adelanto toma de los cofres; lo hecho va al cofre si quien '
        'encargó no atiende', () {
      final r = _Room();
      r.build.chests[12]!.add('lana', 4);
      r.guestBuild.chests[12]!.add('lana', 4);
      r.ask({'k': 'est_pedir', 'i': 11, 'r': 'tela', 'n': 2, 'j': '1'});
      r.ask({'k': 'est_atender', 'i': 11, 'w': 'c:7', 'on': true});
      r.run(0.1);
      expect(r.build.chests[12]!.count('lana'), 2);
      // Una ayudante vale ×0,75: 6 s / 0,75 = 8 s por tela.
      r.run(16.2);
      for (final b in [r.build, r.guestBuild]) {
        expect(b.chests[12]!.count('lana'), 0);
        expect(b.chests[12]!.count(MetalItems.tela), 2);
      }
      expect(r.guestGot, isEmpty);
    });

    test('faltan materiales: espera y la API lo dice', () {
      final r = _Room();
      r.ask({'k': 'est_pedir', 'i': 11, 'r': 'tela', 'n': 1, 'j': '1'});
      r.ask({'k': 'est_atender', 'i': 11, 'w': 'c:7', 'on': true});
      r.run(1);
      final q = r.state.queues[11]!;
      expect(q.unit, isNull);
      expect(r.state.canStart(r.build, q, q.orders.single), isFalse);
      expect(r.state.openJobs(r.build, 1).single.missing, isTrue);
      r.build.chests[12]!.add('lana', 2);
      final job = r.state.openJobs(r.build, 1).single;
      expect(job.recipe, 'tela');
      expect(job.missing, isFalse);
      expect(job.workers, {'c:7'});
      r.run(0.1);
      expect(q.unit, isNotNull);
    });

    test('sin cofres ni lugar, lo hecho queda en la bandeja y se recoge', () {
      final r = _Room(chest: false);
      r.ask({
        'k': 'est_pedir',
        'i': 11,
        'r': 'tela',
        'n': 1,
        'j': '1',
        'inv': {'lana': 2},
      });
      r.ask({'k': 'est_atender', 'i': 11, 'w': 'c:7', 'on': true});
      r.run(8.2);
      expect(r.state.queues[11]!.tray, {MetalItems.tela: 1});
      expect(r.guest.queues[11]!.tray, {MetalItems.tela: 1});
      r.ask({'k': 'est_recoger', 'i': 11, 'j': '0'});
      expect(r.hostGot, {MetalItems.tela: 1});
      expect(r.guest.queues[11]!.tray, isEmpty);
    });

    test('cancelar no pierde nada: adelanto y unidad a medias a la bandeja',
        () {
      final r = _Room();
      r.ask({
        'k': 'est_pedir',
        'i': 10,
        'r': MetalItems.lingoteHierro,
        'n': 3,
        'j': '1',
        'inv': {MetalItems.menaHierro: 6, Items.madera: 3},
      });
      r.ask({'k': 'est_atender', 'i': 10, 'j': '1', 'on': true});
      r.run(3);
      final o = r.state.queues[10]!.orders.single.id;
      r.ask({'k': 'est_cancelar', 'i': 10, 'o': o, 'j': '1'});
      expect(r.state.queues[10]!.tray,
          {MetalItems.menaHierro: 6, Items.madera: 3});
      expect(r.guest.queues[10]!.unit, isNull);
    });

    test('a lo sumo 8 pedidos y 20 por pedido', () {
      final r = _Room();
      for (var i = 0; i < 10; i++) {
        r.ask({'k': 'est_pedir', 'i': 11, 'r': 'tela', 'n': 99, 'j': '1'});
      }
      final q = r.state.queues[11]!;
      expect(q.orders.length, StationRules.maxOrders);
      expect(q.orders.first.left, StationRules.maxPerOrder);
    });

    test('dos que atienden suman, hasta ×2; la gente vale como ayudante',
        () {
      final q = StationQueue(1)
        ..workers.addAll(['1', '2', 'c:3']);
      expect(q.speed, StationRules.maxSpeed);
      q.workers.remove('2');
      expect(q.speed, 1.75);
      q.workers
        ..clear()
        ..add('h:4');
      expect(q.speed, StationRules.helperSpeed);
    });

    test('permanente: hace mientras en los cofres haya menos de lo pedido '
        '(granja.md §9.7)', () {
      final r = _Room();
      for (final b in [r.build, r.guestBuild]) {
        b.chests[12]!.add('lana', 10);
        b.chests[12]!.add(MetalItems.tela, 1);
      }
      r.ask({
        'k': 'est_pedir',
        'i': 11,
        'r': 'tela',
        'n': 1,
        'm': 3,
        'j': '1',
        'inv': {'lana': 4},
      });
      final o = r.state.queues[11]!.orders.single;
      expect(o.keep, 3);
      // Sin adelanto: todo de los cofres.
      expect(o.paid, isEmpty);
      expect(r.guestSpent, isEmpty);
      final job = r.state.openJobs(r.build, 1).single;
      expect((job.keep, job.have), (3, 1));
      r.ask({'k': 'est_atender', 'i': 11, 'w': 'h:5', 'on': true});
      r.run(30);
      // Hizo 2 y espera: el pedido sigue, sin faltar nada.
      expect(r.build.chests[12]!.count(MetalItems.tela), 3);
      expect(r.build.chests[12]!.count('lana'), 6);
      expect(r.state.queues[11]!.orders.single.keep, 3);
      expect(r.state.lacks(r.build, r.state.queues[11]!, o), isFalse);
      expect(r.state.openJobs(r.build, 1), isEmpty);
      // Al sacar una tela del cofre, vuelve a hacer.
      for (final b in [r.build, r.guestBuild]) {
        b.chests[12]!.remove(MetalItems.tela, 1);
      }
      r.run(8.2);
      expect(r.build.chests[12]!.count(MetalItems.tela), 3);
      expect(r.guest.toJson(), r.state.toJson());
      // Se guarda.
      final back = StationState()..loadJson(r.state.toJson());
      expect(back.queues[11]!.orders.single.keep, 3);
    });

    test('desarmar la estación devuelve todo a los cofres', () {
      final r = _Room();
      r.ask({
        'k': 'est_pedir',
        'i': 11,
        'r': 'tela',
        'n': 2,
        'j': '1',
        'inv': {'lana': 4},
      });
      r.ask({'k': 'est_atender', 'i': 11, 'j': '1', 'on': true});
      r.run(1);
      for (final b in [r.build, r.guestBuild]) {
        b.apply({'k': 'desarmada', 'i': 11, 's': b.seq + 100}, me: '9');
      }
      r.run(0.1);
      expect(r.state.queues.containsKey(11), isFalse);
      expect(r.guest.queues.containsKey(11), isFalse);
      expect(r.build.chests[12]!.count('lana'), 4);
      expect(r.guestBuild.chests[12]!.count('lana'), 4);
    });
  });

  group('guardado y coop (§5)', () {
    test('guardar y cargar deja la cola igual, sin quién atiende', () {
      final r = _Room();
      r.ask({
        'k': 'est_pedir',
        'i': 10,
        'r': MetalItems.lingoteCobre,
        'n': 3,
        'j': '1',
        'inv': {MetalItems.menaCobre: 6, Items.madera: 3},
      });
      r.ask({'k': 'est_atender', 'i': 10, 'j': '1', 'on': true});
      r.run(4);
      final saved = r.state.toJson();
      final back = StationState()..loadJson(saved);
      final q = back.queues[10]!;
      expect(q.orders.single.left, 3);
      expect(q.orders.single.paid,
          {MetalItems.menaCobre: 4, Items.madera: 2});
      expect(q.unit!.progress, closeTo(0.4, 0.02));
      expect(q.workers, isEmpty);
      expect(back.toJson(), saved);
      // Un invitado que llega recibe quién atiende.
      final live = StationState()..loadJson(r.state.toJson(live: true));
      expect(live.queues[10]!.workers, {'1'});
    });

    test('un invitado que aplica los mismos cambios queda igual', () {
      final r = _Room();
      r.build.chests[12]!.add('lana', 6);
      r.guestBuild.chests[12]!.add('lana', 6);
      r.ask({'k': 'est_pedir', 'i': 11, 'r': 'tela', 'n': 3, 'j': '0'});
      r.ask({'k': 'est_atender', 'i': 11, 'w': 'c:2', 'on': true});
      r.run(10);
      r.ask({'k': 'est_atender', 'i': 11, 'w': 'c:2', 'on': false});
      expect(r.guest.toJson(), r.state.toJson());
      expect(r.guestBuild.chests[12]!.toJson(), r.build.chests[12]!.toJson());
    });

    test('los cambios viejos (repetidos) no se aplican dos veces', () {
      final r = _Room();
      final c = r.ask({
        'k': 'est_pedir',
        'i': 11,
        'r': 'tela',
        'n': 1,
        'j': '1',
      });
      r.state.apply(c.single, r.build, me: '0');
      expect(r.state.queues[11]!.orders.length, 1);
    });
  });
}
