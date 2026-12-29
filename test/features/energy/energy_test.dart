import 'dart:io';

import 'package:alas_del_reino/features/building/domain/build_state.dart';
import 'package:alas_del_reino/features/building/domain/pieces.dart';
import 'package:alas_del_reino/features/energy/data/energy_store.dart';
import 'package:alas_del_reino/features/energy/domain/energy_items.dart';
import 'package:alas_del_reino/features/energy/domain/energy_rules.dart';
import 'package:alas_del_reino/features/energy/domain/energy_state.dart';
import 'package:alas_del_reino/features/inventory/domain/inventory.dart';
import 'package:alas_del_reino/features/inventory/domain/item_catalog.dart';
import 'package:alas_del_reino/features/inventory/domain/recipes.dart';
import 'package:alas_del_reino/features/stations/domain/station_authority.dart';
import 'package:alas_del_reino/features/stations/domain/station_state.dart';
import 'package:alas_del_reino/features/works/domain/works_state.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

const _mill = 10, _post = 11, _drill = 12, _chest = 13, _kiln = 14;

BuildState _world() {
  final b = BuildState();
  b.bases[1] = BuildBase(1, Vector3(0, 12500, 0), Vector3(0, 1, 0), 'Taller');
  return b;
}

void _put(BuildState b, int id, String type, double x,
    {double z = 0, int base = 1}) {
  b.pieces[id] = PieceRecord(
      id: id, base: base, type: type, x: x, z: z, h: 0, yaw: 0,
      author: '0', born: 0);
  if (type == Pieces.cofre) b.chests[id] = Inventory(size: 8);
}

/// Un lado de la partida: su estado y quien decide.
class _Side {
  _Side(this.build) : state = EnergyState() {
    auth = EnergyAuthority(state, build);
  }

  final BuildState build;
  final EnergyState state;
  late final EnergyAuthority auth;
  int purse = 0, crystals = 0;

  void force(int id, {int have = 1}) =>
      run(auth.handle({'k': 'ene_forzar', 'i': id, 'j': '0', 'n': have}));

  void run(List<Map<String, Object?>> changes) {
    for (final c in changes) {
      final fx = state.apply(c, build, me: '0');
      purse += fx.gained - fx.spent;
      crystals += fx.crystals;
    }
  }

  void tie(int a, int b, {int have = 99}) => run(auth
      .handle({'k': 'ene_hilo', 'a': a, 'b': b, 'j': '0', 'n': have}));

  void measure({double mill = 6, bool working = true}) => state.measure(build,
      supplyOf: (_, _) => mill, working: (_, _) => working);
}

_Side _line() {
  final b = _world();
  _put(b, _mill, Pieces.molino, 0);
  _put(b, _post, Pieces.posteHilo, 12);
  _put(b, _drill, Pieces.taladro, 20);
  _put(b, _chest, Pieces.cofre, 22);
  _put(b, _kiln, Pieces.horno, 24);
  return _Side(b);
}

void main() {
  test('cada pieza sabe su papel; la leñera y el cofre no se conectan', () {
    expect(EnergyRules.roleOf(Pieces.molino), EnergyRole.mill);
    expect(EnergyRules.roleOf(Pieces.horno), EnergyRole.station);
    expect(EnergyRules.roleOf(Pieces.lenera), isNull);
    expect(EnergyRules.roleOf(Pieces.cofre), isNull);
  });

  test('el molino da según el sitio y los vecinos, nunca según el clima', () {
    expect(EnergyRules.millOutput(0), 3);
    expect(EnergyRules.millOutput(40), EnergyRules.millMax);
    expect(EnergyRules.millOutput(-40), 1);
    expect(EnergyRules.millOutput(0, coast: true), 4.5);
    expect(EnergyRules.millOutput(5), greaterThan(EnergyRules.millOutput(0)));
    expect(EnergyRules.millOutput(0, neighbours: 1), 2.5);
    expect(EnergyRules.millOutput(40, neighbours: 9), 2.5);
    expect(EnergyRules.movingMill(raft: false), 6);
    expect(EnergyRules.movingMill(raft: true), 4);
    expect(EnergyRules.wheelOutput(0), 0);
    expect(EnergyRules.wheelOutput(0.9), EnergyRules.wheelMax);
  });

  test('atar une en una red y cuesta hilo; atar otra vez lo devuelve', () {
    final s = _line()..tie(_mill, _post);
    expect(s.purse, -2); // 12 u, uno cada 6
    s.tie(_post, _drill);
    s.measure();
    expect(s.state.nets.length, 1);
    expect(s.state.netOf(_mill), same(s.state.netOf(_drill)));
    s.tie(_mill, _post);
    expect(s.purse, -2);
    s.measure();
    expect(s.state.forceOf(_drill), 0);
  });

  test('no se ata lejos, sin hilo, a un cofre ni de más', () {
    final s = _line();
    s.tie(_mill, _drill); // 20 u
    s.tie(_mill, _chest);
    s.tie(_mill, _post, have: 1);
    expect(s.state.links, isEmpty);
    expect(s.state.tieProblem(s.build, _mill, _drill), contains('poste'));
    for (var i = 0; i < 6; i++) {
      _put(s.build, 100 + i, Pieces.posteHilo, i * 1.0, z: 3);
      s.tie(_mill, 100 + i);
    }
    expect(s.state.tiesOf(_mill), 4);
  });

  test('lo que viaja no se ata a lo que está quieto', () {
    final s = _line();
    s.build.bases[2] = BuildBase(
        2, Vector3(0, 12500, 3), Vector3(0, 1, 0), 'Lomo', carrier: 'titan');
    _put(s.build, 50, Pieces.posteHilo, 0, base: 2);
    expect(s.state.tieProblem(s.build, _mill, 50), contains('se mueve'));
  });

  test('la torre pide 6 pulsos mientras sube y terminada da 12', () {
    final b = _world();
    _put(b, _mill, Pieces.molino, 0);
    _put(b, _drill, Pieces.corazonTorre, 6);
    final s = _Side(b)..tie(_mill, _drill);
    void measure(double tower, {bool rising = true}) => s.state.measure(b,
        supplyOf: (_, r) => r == EnergyRole.tower ? tower : 3,
        working: (_, _) => rising);
    measure(0);
    expect(s.state.netOf(_drill)!.demand, WorksRules.demand);
    expect(s.state.forceOf(_drill), 0.5);
    measure(0, rising: false);
    expect(s.state.netOf(_drill)!.demand, 0);
    measure(WorksRules.output);
    expect(s.state.netOf(_drill)!.supply, 15);
    expect(s.state.netOf(_drill)!.demand, 0);
  });

  test('poca energía frena en proporción y nunca corta', () {
    final s = _line()
      ..tie(_mill, _post)
      ..tie(_post, _drill)
      ..tie(_drill, _kiln);
    s.measure(mill: 1.5); // piden 2 + 1
    expect(s.state.forceOf(_drill), closeTo(0.5, 1e-9));
    s.measure(mill: 6);
    expect(s.state.forceOf(_drill), 1);
    s.measure(mill: 1.5, working: false);
    expect(s.state.forceOf(_drill), 1); // nadie pide: sobra
  });

  test('las redes se numeran solo al atar o desatar', () {
    final s = _line()..tie(_mill, _post);
    for (var i = 0; i < 50; i++) {
      s.measure();
    }
    final n = s.state.numberings;
    s.measure();
    expect(s.state.numberings, n);
    s.tie(_post, _drill);
    s.measure();
    expect(s.state.numberings, n + 1);
  });

  test('el taladro llena el cofre a su ritmo y espera si no hay lugar', () {
    for (final hz in const [30, 60, 144]) {
      final s = _line()
        ..tie(_mill, _post)
        ..tie(_post, _drill);
      s.measure();
      for (var i = 0; i < 61 * hz; i++) {
        s.run(s.auth.drill(1 / hz, (_) => 'mena_hierro'));
      }
      expect(s.build.chests[_chest]!.count('mena_hierro'), 5, reason: '$hz');
    }
    final s = _line()
      ..tie(_mill, _post)
      ..tie(_post, _drill)
      ..measure();
    s.build.chests.clear();
    for (var i = 0; i < 100; i++) {
      s.run(s.auth.drill(1, (_) => 'mena_hierro'));
    }
    expect(s.auth.progress[_drill], 1);
    expect(s.auth.chestFor(_drill, 'mena_hierro'), isNull);
  });

  test('un horno con hilo trabaja sin que nadie lo atienda', () {
    final s = _line();
    final st = StationState();
    final a = StationAuthority(st, s.build);
    void run(List<Map<String, Object?>> cs) {
      for (final c in cs) {
        st.apply(c, s.build, me: '0');
      }
    }

    s.build.chests[_chest]!
      ..add('mena_cobre', 4)
      ..add('carbon', 6);
    run(a.handle({'k': 'est_pedir', 'i': _kiln, 'r': 'lingote_cobre',
      'n': 1, 'm': 2, 'j': '0'}));
    for (var i = 0; i < 60; i++) {
      run(a.tick(1));
    }
    expect(s.build.chests[_chest]!.count('lingote_cobre'), 0);
    st.queues[_kiln]!.power = 1;
    for (var i = 0; i < 60; i++) {
      run(a.tick(1));
    }
    expect(s.build.chests[_chest]!.count('lingote_cobre'), 2);
  });

  group('forzar', () {
    _Side forced() {
      final s = _line()
        ..tie(_mill, _post)
        ..tie(_post, _drill)
        ..tie(_drill, _kiln);
      return s..force(_drill);
    }

    test('el doble de rápido por el triple de pulsos', () {
      final s = forced();
      expect(s.crystals, -1);
      s.measure(working: true);
      expect(s.state.netOf(_drill)!.demand, 6 + 1);
      // Sin que falte: 10 por minuto en vez de 5.
      s.state.links.remove(EnergyState.keyOf(_drill, _kiln));
      s.state.revision++;
      s.measure();
      expect(s.state.speedOf(_drill), 2);
      for (var i = 0; i < 60 * 60; i++) {
        s.run(s.auth.drill(1 / 60, (_) => 'mena_cobre'));
      }
      expect(s.build.chests[_chest]!.count('mena_cobre'), inInclusiveRange(9, 10));
    });

    test('si no alcanza, frena a todos por igual', () {
      final s = forced()..force(_kiln);
      s.measure(mill: 4.5);
      expect(s.state.netOf(_kiln)!.demand, 9);
      expect(s.state.forceOf(_kiln), 0.5);
      expect(s.state.speedOf(_drill), 1);
    });

    test('avisa cuánto le faltaría a la red', () {
      final s = _line()
        ..tie(_mill, _post)
        ..tie(_post, _drill)
        ..tie(_drill, _kiln)
        ..measure(mill: 4.5); // piden 3
      double gap(bool w) => s.state
          .missingIfForced(_drill, EnergyRole.drill, working: w);
      expect(gap(true), 2.5);
      s.measure(mill: 7);
      expect(gap(true), 0);
      s.measure(mill: 7, working: false);
      expect(gap(false), -1);
    });

    test('una estación forzada pasa del tope de siempre', () {
      final q = StationQueue(_kiln)..power = 2;
      expect(q.speed, 2);
      q.workers.addAll(['p0', 'p1', 'p2']);
      expect(q.speed, 3);
      q.power = 1;
      expect(q.speed, 2);
    });

    test('otra vez saca el cristal; sin hilo, sin cristal o en un poste no', () {
      final s = forced()..force(_drill);
      expect(s.crystals, 0);
      expect(s.state.forced, isEmpty);
      s
        ..force(_kiln, have: 0)
        ..force(_post)
        ..force(_mill);
      final alone = _line()..force(_drill);
      expect([...s.state.forced.keys, ...alone.state.forced.keys], isEmpty);
    });

    test('desarmar devuelve el cristal; se guarda y se carga', () {
      final s = forced();
      final back = EnergyState()..loadJson(s.state.toJson());
      expect(back.forced, {_drill: '0'});
      s.build.pieces.remove(_drill);
      s.run(s.auth.prune((_) => true));
      expect(s.crystals, 0);
      expect(s.state.forced, isEmpty);
    });
  });

  test('el poste de hierro aguanta 10 hilos y llega a 30 u', () {
    final s = _Side(_world());
    _put(s.build, 1, Pieces.posteHierro, 0);
    _put(s.build, 2, Pieces.posteHilo, 29);
    _put(s.build, 3, Pieces.posteHilo, -31);
    _put(s.build, 4, Pieces.posteHilo, 29, z: 19);
    s.tie(1, 2);
    expect(s.purse, -5);
    expect(s.state.tieProblem(s.build, 1, 3), contains('lejos'));
    expect(s.state.tieProblem(s.build, 2, 4), contains('lejos'));
    for (var i = 0; i < 12; i++) {
      _put(s.build, 100 + i, Pieces.posteHilo, i * 1.0, z: 3);
      s.tie(1, 100 + i);
    }
    expect(s.state.tiesOf(1), 10);
    // Tenso: a 30 u no toca el suelo.
    expect(EnergyRules.sagOf(30, tight: true), lessThan(1.6));
  });

  test('desarmar una pieza devuelve sus hilos', () {
    final s = _line()
      ..tie(_mill, _post)
      ..tie(_post, _drill);
    final spent = s.purse;
    s.build.pieces.remove(_post);
    s.run(s.auth.prune((_) => true));
    expect(spent, lessThan(0));
    expect(s.purse, 0);
    expect(s.state.links, isEmpty);
    expect(s.auth.prune((_) => true), isEmpty);
  });

  test('dos PCs con los mismos cambios quedan iguales; se guarda y carga', () {
    final host = _line(), guest = _line();
    for (final (a, b) in const [(_mill, _post), (_post, _drill)]) {
      final cs = host.auth
          .handle({'k': 'ene_hilo', 'a': a, 'b': b, 'j': '0', 'n': 9});
      host.run(cs);
      guest.run(cs);
      guest.run(cs); // repetido: no cuenta dos veces
    }
    expect(guest.state.toJson(), host.state.toJson());
    final dir = Directory.systemTemp.createTempSync('energia');
    addTearDown(() => dir.deleteSync(recursive: true));
    final store = EnergyStore(root: dir)..save(7, host.state.toJson());
    final again = EnergyState()..loadJson(store.load(7)!);
    expect(again.links.keys, host.state.links.keys);
    expect(store.load(8), isNull);
  });

  test('200 máquinas y 400 hilos: menos de 0,3 ms por revisión', () {
    final b = _world();
    final st = EnergyState();
    for (var i = 0; i < 200; i++) {
      _put(b, i, i % 5 == 0 ? Pieces.molino : Pieces.taladro, i * 1.0);
    }
    for (var i = 0; i < 400; i++) {
      final l = EnergyLink(i % 199, i % 199 + 1 + (i >= 199 ? 1 : 0), 1, '0');
      st.links[l.key] = l;
    }
    st.revision++;
    void once() =>
        st.measure(b, supplyOf: (_, _) => 3, working: (_, _) => true);
    for (var i = 0; i < 400; i++) {
      once();
    }
    final sw = Stopwatch()..start();
    for (var i = 0; i < 400; i++) {
      once();
    }
    expect(sw.elapsedMicroseconds / 400, lessThan(300));
  });

  test('lo que piden las piezas y el hilo existe en el juego', () {
    for (final id in const [
      Pieces.molino, Pieces.ruedaAgua, Pieces.posteHilo, Pieces.taladro, //
    ]) {
      for (final item in Pieces.of(id)!.cost.keys) {
        expect(Items.all.any((i) => i.id == item), isTrue, reason: item);
      }
    }
    final r = Recipes.byId(EnergyItems.hilo)!;
    expect(r.station, Station.loom);
    for (final item in r.ingredients.keys) {
      expect(Items.all.any((i) => i.id == item), isTrue, reason: item);
    }
  });

  test('guardar luego no pisa un guardado más nuevo', () async {
    final dir = Directory.systemTemp.createTempSync('energia');
    addTearDown(() => dir.deleteSync(recursive: true));
    final store = EnergyStore(root: dir);
    await store.saveLater(7, {'v': 1});
    expect(store.load(7), {'v': 1});
    final late = store.saveLater(7, {'v': 2});
    store.save(7, {'v': 3});
    await late;
    expect(store.load(7), {'v': 3});
    expect(dir.listSync(recursive: true).whereType<File>(), hasLength(1));
  });

  group('la caldera (§3)', () {
    const boiler = 20;
    _Side side() {
      final s = _line();
      _put(s.build, boiler, Pieces.caldera, 8);
      s
        ..tie(boiler, _post)
        ..tie(_post, _drill);
      return s;
    }

    // Como en el juego: cuatro revisiones por segundo.
    void run(_Side s, double seconds, {bool working = true, double mill = 0}) {
      for (var t = 0.0; t < seconds; t += 0.25) {
        s.measure(mill: mill, working: working);
        s.run(s.auth.stoke());
        s.state.burn(0.25);
      }
      s.measure(mill: mill, working: working);
    }

    test('sin fuego no da; con leña a mano da 4', () {
      final s = side()..measure();
      expect(s.state.forceOf(_drill), 0);
      s.run(s.auth.handle(
          {'k': 'ene_echa', 'i': boiler, 'o': 'madera', 'n': 3, 'j': '0'}));
      s.measure();
      expect(s.state.fires[boiler], 60);
      expect(s.state.netOf(_drill)!.supply, 4);
      expect(s.state.forceOf(_drill), 1);
    });

    test('quema solo lo que se usa, y nada si nadie pide', () {
      final s = side();
      s.state.fires[boiler] = 100;
      run(s, 40, working: false);
      expect(s.state.fires[boiler], 100);
      run(s, 40); // el taladro pide 2 de 4: a medio fuego
      expect(s.state.fires[boiler], closeTo(80, 0.5));
    });

    test('lo gratis va primero', () {
      final s = side()..tie(_mill, _post);
      s.state.fires[boiler] = 100;
      run(s, 40, mill: 6);
      expect(s.state.fires[boiler], 100);
    });

    test('sola toma carbón del cofre de al lado y no la madera', () {
      final s = side();
      _put(s.build, 21, Pieces.cofre, 9);
      s.build.chests[21]!
        ..add('madera', 9)
        ..add('carbon_mineral', 2);
      run(s, 50);
      expect(s.build.chests[21]!.count('madera'), 9);
      expect(s.build.chests[21]!.count('carbon_mineral'), 1);
      expect(s.state.forceOf(_drill), 1);
      run(s, 120);
      expect(s.build.chests[21]!.count('carbon_mineral'), 0);
      expect(s.state.forceOf(_drill), 0);
    });

    test('dos calderas no se llevan el mismo carbón', () {
      final s = side();
      _put(s.build, 22, Pieces.caldera, 10);
      _put(s.build, 21, Pieces.cofre, 9);
      s
        ..tie(22, _post)
        ..measure();
      s.build.chests[21]!.add('carbon_mineral', 1);
      s.run(s.auth.stoke());
      expect(s.state.fires.values.where((f) => f > 0), hasLength(1));
      expect(s.build.chests[21]!.count('carbon_mineral'), 0);
    });

    test('no se pasa de llena, se guarda y se olvida al desarmar', () {
      final s = side();
      for (var i = 0; i < 9; i++) {
        s.run(s.auth.handle(
            {'k': 'ene_echa', 'i': boiler, 'o': 'madera', 'n': 9, 'j': '0'}));
      }
      expect(s.state.fires[boiler], EnergyRules.fireMax);
      final again = EnergyState()..loadJson(s.state.toJson());
      expect(again.fires, s.state.fires);
      s.build.pieces.remove(boiler);
      s.run(s.auth.stoke());
      expect(s.state.fires, isEmpty);
    });
  });
}
