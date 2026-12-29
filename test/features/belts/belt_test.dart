import 'package:alas_del_reino/features/belts/domain/belt_rules.dart';
import 'package:alas_del_reino/features/belts/domain/belt_state.dart';
import 'package:alas_del_reino/features/building/domain/build_state.dart';
import 'package:alas_del_reino/features/building/domain/pieces.dart';
import 'package:alas_del_reino/features/energy/domain/energy_state.dart';
import 'package:alas_del_reino/features/inventory/domain/inventory.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

class _Line {
  _Line() {
    build.bases[1] =
        BuildBase(1, Vector3(0, 12500, 0), Vector3(0, 1, 0), 'Fábrica');
  }

  final BuildState build = BuildState();
  final BeltState state = BeltState();
  late final BeltAuthority auth = BeltAuthority(state, build);
  final List<Map<String, Object?>> log = [];
  final Map<String, int> bag = {};

  void put(int id, String type, double x, [double z = 0]) {
    build.pieces[id] = PieceRecord(
        id: id, base: 1, type: type, x: x, z: z, h: 0, yaw: 0,
        author: '0', born: 0);
    if (type == Pieces.cofre) build.chests[id] = Inventory(size: 8);
  }

  void emit(Map<String, Object?> c) {
    log.add(c);
    final fx = state.apply(c, build, me: '0');
    fx.gained.forEach((k, n) => bag[k] = (bag[k] ?? 0) + n);
  }

  void ask(Map<String, Object?> r) => auth.handle({...r, 'j': '0'}).forEach(emit);
  void tie(int a, int b, {int have = 99}) =>
      ask({'k': 'cin_tender', 'a': a, 'b': b, 'n': have});

  void run(double secs, [int hz = 60]) {
    for (var i = 0; i < (secs * hz).round(); i++) {
      state.advance(1 / hz, () => auth.step(emit));
    }
  }

  int inChest(int id, String item) => build.chests[id]!.count(item);
  int get riding =>
      state.belts.values.fold(0, (n, b) => n + b.items.length);
}

/// Cofre 1 → cofre 2, a 8 u.
_Line _simple([int n = 200]) => _Line()
  ..put(1, Pieces.cofre, 0)
  ..put(2, Pieces.cofre, 8)
  ..build.chests[1]!.add('piedra', n)
  ..tie(1, 2);

void main() {
  test('60 por minuto, igual a 30, 60 y 144 cuadros', () {
    final got = <int>{};
    for (final hz in const [30, 60, 144]) {
      final s = _simple();
      final len = s.state.belts.values.single.length;
      s.run(len + 0.5, hz);
      final first = s.inChest(2, 'piedra');
      expect(first, 1);
      s.run(60, hz);
      got.add(s.inChest(2, 'piedra') - first);
      expect(s.inChest(1, 'piedra') + s.riding + s.inChest(2, 'piedra'), 200);
    }
    expect(got, {60});
  });

  test('llena, espera encima; al hacer lugar sigue y nada se pierde', () {
    final s = _simple(50);
    for (var i = 0; i < 8; i++) {
      s.build.chests[2]!.add('madera', 50);
    }
    s.run(20);
    expect(s.riding, 0, reason: 'no sube lo que no cabe');
    s.build.chests[2]!.remove('madera', 50);
    s.run(5);
    s.build.chests[2]!.add('madera', 50);
    s.run(30);
    final b = s.state.belts.values.single;
    expect(b.ready, isTrue);
    expect(b.moving, isFalse);
    expect(s.riding, greaterThan(3));
    s.build.chests[2]!.remove('madera', 50);
    s.run(80);
    expect(s.inChest(2, 'piedra'), 50);
  });

  test('el rodillo reparte por turnos y se salta la llena', () {
    final s = _Line()
      ..put(1, Pieces.cofre, 0)
      ..put(5, Pieces.rodillo, 5)
      ..put(2, Pieces.cofre, 10, 4)
      ..put(3, Pieces.cofre, 10, -4)
      ..build.chests[1]!.add('piedra', 100)
      ..tie(1, 5)
      ..tie(5, 2)
      ..tie(5, 3);
    s.run(50);
    expect((s.inChest(2, 'piedra') - s.inChest(3, 'piedra')).abs(),
        lessThanOrEqualTo(1));
    for (var i = 0; i < 9; i++) {
      s.build.chests[2]!.add('madera', 50);
    }
    s.build.chests[2]!.add('piedra', 50);
    s.run(150);
    expect(s.inChest(1, 'piedra'), 0);
    expect(s.inChest(3, 'piedra'), greaterThan(50));
  });

  test('el rodillo junta por turnos', () {
    final s = _Line()
      ..put(1, Pieces.cofre, 0, 3)
      ..put(2, Pieces.cofre, 0, -3)
      ..put(5, Pieces.rodillo, 5)
      ..put(3, Pieces.cofre, 10)
      ..build.chests[1]!.add('piedra', 100)
      ..build.chests[2]!.add('madera', 100)
      ..tie(1, 5)
      ..tie(2, 5)
      ..tie(5, 3);
    s.run(70);
    final a = s.inChest(3, 'piedra'), b = s.inChest(3, 'madera');
    expect(a + b, inInclusiveRange(56, 62));
    expect((a - b).abs(), lessThanOrEqualTo(1));
  });

  test('solo sube lo que alguien quiere, y se alterna', () {
    final s = _simple(20);
    s.build.chests[1]!.add('madera', 20);
    s.run(6);
    final items = s.state.belts.values.single.items;
    for (var i = 1; i < items.length; i++) {
      expect(items[i], isNot(items[i - 1]));
    }
    s.ask({'k': 'cin_elegir', 'a': 1, 'b': 2, 'o': 'madera'});
    s.run(100);
    expect(s.inChest(2, 'madera'), 20);
    expect(s.inChest(1, 'piedra'), greaterThan(10));
    s.ask({'k': 'cin_elegir', 'a': 1, 'b': 2, 'o': 'madera'});
    s.run(100);
    expect(s.inChest(2, 'piedra'), 20);
  });

  test('una vuelta sin salida no sube nada ni se cuelga', () {
    final s = _Line()
      ..put(1, Pieces.cofre, 0)
      ..put(5, Pieces.rodillo, 4)
      ..put(6, Pieces.rodillo, 8, 3)
      ..put(7, Pieces.rodillo, 8, -3)
      ..build.chests[1]!.add('piedra', 5)
      ..tie(1, 5)
      ..tie(5, 6)
      ..tie(6, 7)
      ..tie(7, 5);
    s.run(10);
    expect(s.riding, 0);
    expect(s.inChest(1, 'piedra'), 5);
  });

  test('recoger y desarmar devuelven la cinta y su carga', () {
    final s = _simple()..run(5);
    final n = s.riding, cost = s.state.belts.values.single.cost;
    expect(n, greaterThan(2));
    s.ask({'k': 'cin_recoger', 'a': 1, 'b': 2});
    expect(s.bag, {'piedra': n, BeltItems.cinta: cost});
    s.tie(1, 2);
    s.run(5);
    s.build.pieces.remove(2);
    s.auth.prune((_) => true).forEach(s.emit);
    expect(s.state.belts, isEmpty);
  });

  test('lo que no se puede tender dice por qué', () {
    final s = _Line()
      ..put(1, Pieces.cofre, 0)
      ..put(2, Pieces.cofre, 30)
      ..put(3, Pieces.horno, 4)
      ..put(4, Pieces.taladro, 6)
      ..put(5, Pieces.cofre, 5, 5);
    expect(s.state.tieProblem(s.build, 1, 2), contains('rodillo'));
    expect(s.state.tieProblem(s.build, 1, 3), contains('cofres de al lado'));
    expect(s.state.tieProblem(s.build, 1, 4), contains('solo saca'));
    s.tie(1, 5, have: 0);
    expect(s.state.belts, isEmpty);
    s
      ..tie(1, 5)
      ..tie(5, 1);
    expect(s.state.belts, hasLength(1));
    s
      ..tie(4, 1)
      ..tie(4, 5);
    expect(s.state.outOf(4), hasLength(1));
  });

  test('el taladro deja todo en su cinta', () {
    final s = _Line()
      ..put(4, Pieces.taladro, 0)
      ..put(9, Pieces.molino, 0, 5)
      ..put(2, Pieces.cofre, 8)
      ..put(3, Pieces.cofre, 0, 2)
      ..tie(4, 2);
    final en = EnergyState();
    final ea = EnergyAuthority(en, s.build)
      ..belts = (
        has: s.auth.hasOutlet,
        free: (id, i) => s.auth.outlet(id, i) != null,
        put: (id, i) => s.emit(s.auth.loadFrom(s.auth.outlet(id, i)!, i)),
      );
    for (final c in ea.handle({'k': 'ene_hilo', 'a': 4, 'b': 9, 'j': '0', 'n': 9})) {
      en.apply(c, s.build, me: '0');
    }
    en.measure(s.build, supplyOf: (_, _) => 6, working: (_, _) => true);
    for (var i = 0; i < 60 * 60; i++) {
      for (final c in ea.drill(1 / 60, (_) => 'mena_cobre')) {
        en.apply(c, s.build, me: '0');
      }
      s.state.advance(1 / 60, () => s.auth.step(s.emit));
    }
    expect(s.inChest(3, 'mena_cobre'), 0);
    expect(s.inChest(2, 'mena_cobre') + s.riding, inInclusiveRange(4, 5));
  });

  test('guardar, cargar y otra PC con los mismos cambios quedan igual', () {
    final s = _simple()..run(7);
    final back = BeltState()..loadJson(s.state.toJson());
    expect(back.toJson(), s.state.toJson());
    // La otra PC: mismos cofres, solo los cambios.
    final o = _Line()
      ..put(1, Pieces.cofre, 0)
      ..put(2, Pieces.cofre, 8)
      ..build.chests[1]!.add('piedra', 200);
    for (final c in s.log) {
      o.state.apply(c, o.build, me: '1');
      o.state.advance(0.02); // atrasada
    }
    expect(o.inChest(2, 'piedra'), s.inChest(2, 'piedra'));
    expect(o.inChest(1, 'piedra'), s.inChest(1, 'piedra'));
    expect(o.riding, s.riding);
    expect(o.bag, isEmpty);
  });

  test('dibujar entre pasos no salta ni se pasa', () {
    final b = Belt(1, 2, 1, '0', 5)..push('piedra');
    for (var i = 0; i < 20; i++) {
      b.advance(0.05);
    }
    b.push('madera');
    final now = b.places(0), next = b.places(0.05);
    b.advance(0.05);
    final after = b.places(0);
    for (var i = 0; i < 2; i++) {
      expect(next[i], closeTo(after[i], 1e-9));
      expect(next[i], greaterThan(now[i]));
    }
    for (var i = 0; i < 300; i++) {
      b.advance(0.05);
    }
    expect(b.places(1), [closeTo(5, 1e-9), closeTo(4, 1e-9)]);
  });

  test('120 cintas llenas cuestan poco', () {
    final s = _Line();
    for (var i = 0; i < 120; i++) {
      s
        ..put(1000 + i * 2, Pieces.cofre, 0, i * 3.0)
        ..put(1001 + i * 2, Pieces.cofre, 10, i * 3.0)
        ..build.chests[1000 + i * 2]!.add('piedra', 400)
        ..tie(1000 + i * 2, 1001 + i * 2);
    }
    s.run(15);
    final sw = Stopwatch()..start();
    s.run(10);
    final ms = sw.elapsedMicroseconds / 1000 / 600;
    // ignore: avoid_print
    print('120 cintas: ${ms.toStringAsFixed(3)} ms por cuadro');
    expect(ms, lessThan(0.6));
  });
}
