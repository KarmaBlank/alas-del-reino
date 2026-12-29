import 'package:alas_del_reino/features/building/domain/base_grid.dart';
import 'package:alas_del_reino/features/building/domain/blueprints.dart';
import 'package:alas_del_reino/features/building/domain/build_authority.dart';
import 'package:alas_del_reino/features/building/domain/build_grid.dart';
import 'package:alas_del_reino/features/building/domain/build_state.dart';
import 'package:alas_del_reino/features/building/domain/build_support.dart';
import 'package:alas_del_reino/features/building/domain/pieces.dart';
import 'package:alas_del_reino/features/inventory/domain/item_catalog.dart';
import 'package:alas_del_reino/features/works/domain/tower_plan.dart';
import 'package:alas_del_reino/features/works/domain/works_state.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// Una partida mínima: la obra, la torre y las autoridades, como el
/// controlador pero sin motor.
class _Site {
  _Site() {
    build.bases[1] =
        BuildBase(1, Vector3(0, 12500, 0), Vector3(0, 1, 0), 'Torre');
    build.nextId = 100;
    put(2, Pieces.corazonTorre, 0, 0);
    put(3, Pieces.cofre, 4, 0);
    works.towers[7] = Tower(7, 1, 2, 0);
  }

  final BuildState build = BuildState();
  final WorksState works = WorksState();
  late final BuildAuthority hands = BuildAuthority(build);
  late final WorksAuthority auth = WorksAuthority(works, build);
  Tower get tower => works.towers[7]!;
  double lift = 0;

  void put(int id, String type, double x, double z) => build.apply({
        'k': 'construida', 'i': id, 'b': 1, 'o': type, 'x': x, 'z': z,
        'h': 0.0, 'g': 0.0, 'l': true, 'j': BuildState.worksAuthor,
      });

  void run(List<Map<String, Object?>> cs) {
    for (final c in cs) {
      works.apply(c, build, me: '0');
    }
  }

  bool work(Map<String, Object?> req) {
    final cs = hands.handle({...req, 'j': BuildState.worksAuthor}, 0);
    cs.forEach(build.apply);
    return cs.isNotEmpty;
  }

  void wake() => run(auth.handle(
      {'k': 'ob_despertar', 'v': 7, 'pie': const [], 'nombre': 'Ana'}));

  /// Lo de `WorksController._check`.
  void check() {
    final t = tower;
    if (!t.rising) return;
    if (auth.scaffoldOf(t) == null) {
      final rows = auth.missing(t);
      if (rows.isNotEmpty) {
        expect(
            work({
              'k': 'proyectar',
              'b': 1,
              'nombre': WorksAuthority.nameOf(t.stage),
              'p': rows,
            }),
            isTrue,
            reason: 'tramo ${t.stage}');
      }
    }
    run(auth.pull(t, const [3]));
    final on = auth.advance(t);
    if (on != null) run([on]);
  }

  /// Lo de `WorksController._raise`: cuántas piezas subieron.
  int raise(double dt, double force) {
    lift += dt * WorksRules.speed(force);
    var n = 0;
    while (lift >= 1) {
      final next = auth.next(tower);
      if (next == null) {
        lift = 0;
        break;
      }
      lift -= 1;
      final (i, cost) = next;
      final sc = auth.scaffoldOf(tower)!;
      final p = sc.pending[i]!;
      expect(
          work({
            'k': 'construir', 'b': 1, 'o': p.type, 'x': p.x, 'z': p.z,
            'h': p.h, 'g': p.yaw, 'a': [sc.id, i],
            'inv': Pieces.of(p.type)!.cost,
            'cofres': const <String, Object>{},
          }),
          isTrue,
          reason: '${p.type} en ${p.x}, ${p.z}, ${p.h}');
      run([auth.spend(tower, cost)]);
      n++;
    }
    return n;
  }

  /// Llena el cofre con lo que falta.
  void feed() {
    final n = auth.needsOf(tower), chest = build.chests[3]!;
    for (final e in n.items.entries) {
      if (chest.count(e.key) < 40) chest.add(e.key, 40);
    }
    for (final (g, left) in n.gifts) {
      final item = Items.all.firstWhere((d) => g.accepts(d.id)).id;
      if (chest.count(item) == 0) chest.add(item, left);
    }
  }
}

void main() {
  group('el plano (§4)', () {
    test('piezas del catálogo, en la huella y de a menos de 500', () {
      for (final b in TowerPlan.all) {
        expect(b.pieces.length, lessThanOrEqualTo(Blueprint.maxPieces));
        for (final p in b.pieces) {
          expect(Pieces.of(p.type), isNotNull, reason: p.type);
          const e = 1e-6, w = TowerPlan.size * BaseRules.cell;
          expect(p.x, inInclusiveRange(-e, w + e));
          expect(p.z, inInclusiveRange(-e, w + e));
        }
        // ignore: avoid_print
        final cost = <String, int>{};
        for (final p in b.pieces) {
          for (final e in WorksRules.costOf(p.type).entries) {
            cost[e.key] = (cost[e.key] ?? 0) + e.value;
          }
        }
        // ignore: avoid_print
        print('${b.id}: ${b.pieces.length} piezas, $cost');
      }
    });

    test('ninguna pieza donde ya hay otra', () {
      final seen = <String, String>{};
      for (final p in [for (final b in TowerPlan.all) ...b.pieces]) {
        final d = Pieces.of(p.type)!;
        if (d.snap == Snap.free) continue;
        final beam = BuildSupport.beam(p.type) || p.type == Pieces.vigaDiagonal45;
        final key = '${d.snap} ${d.snap == Snap.cell ? d.layer : beam} '
            '${p.x.toStringAsFixed(2)} ${p.z.toStringAsFixed(2)} '
            '${p.h.toStringAsFixed(2)}';
        expect(seen[key], isNull, reason: '${p.type} en $key');
        seen[key] = p.type;
      }
    });

    test('cada tramo se sostiene sobre los de abajo', () {
      final up = <PlanPiece>[];
      for (final b in TowerPlan.all) {
        up.addAll(b.pieces);
        final bp = Blueprint('t', 't', 8, 8, List.of(up));
        for (final s in [0.0, 0.15]) {
          double g(double x, double z) => (x + z) * s * 0.7;
          final seat = PlanSeat.seat(bp, 0, 0, 0, g);
          final loose = PlanSeat.looseOf(seat, g);
          expect([for (final p in loose) '${p.type} ${p.x} ${p.z} ${p.h / BuildGrid.level}'], isEmpty,
              reason: '${b.id}, pendiente $s');
        }
      }
    });
  });

  group('la obra (§3)', () {
    test('se termina sola desde un cofre, con lo justo', () {
      final s = _Site()..wake();
      var raised = 0, turns = 0;
      while (!s.tower.done && turns++ < 20000) {
        s
          ..feed()
          ..check();
        raised += s.raise(0.5, 1);
      }
      expect(s.tower.done, isTrue);
      expect(raised,
          TowerPlan.all.fold<int>(0, (n, b) => n + b.pieces.length));
      expect(s.tower.store, isEmpty);
      expect(s.works.allDone, isTrue);
      expect(s.build.undoTarget(), isNull);
      // ignore: avoid_print
      print('torre entera con 6 pulsos: ${turns * 0.5 / 60} min');
    });

    test('la misma velocidad a 30, 60 y 144 cuadros', () {
      final got = <int>{};
      for (final hz in const [30, 60, 144]) {
        final s = _Site()..wake();
        s.check();
        s.tower.store['piedra'] = 9999;
        var n = 0;
        for (var i = 0; i < 30 * hz + 1; i++) {
          n += s.raise(1 / hz, 0);
        }
        got.add(n);
      }
      expect(got, {10});
    });

    test('la mochila da lo que sirve y nada más', () {
      final s = _Site()..wake();
      s.check();
      final need = s.auth.needsOf(s.tower);
      final give = WorksAuthority.offerOf(
          need, {'madera': 50, 'piedra': 7, 'pluma': 3});
      expect(give, {'madera': 20, 'piedra': 7});
      s.run(s.auth.handle({
        'k': 'ob_dar', 'v': 7, 'j': '0', 'nombre': 'Beto',
        'o': {'madera': 50, 'piedra': 7, 'pluma': 3},
      }));
      expect(s.tower.given['lena'], 20);
      expect(s.tower.store['piedra'], 7);
      expect(s.tower.helpers, {'Ana', 'Beto'});
    });

    test('guardar y cargar a medio tramo no pierde nada', () {
      final s = _Site()..wake();
      s.check();
      s.tower.store['piedra'] = 60;
      s.raise(9, 1);
      final back = WorksState()..loadJson(s.works.toJson());
      expect(back.toJson(), s.works.toJson());
      final again = WorksAuthority(back, s.build);
      expect(again.needsOf(back.towers[7]!).items,
          s.auth.needsOf(s.tower).items);
    });

    test('lo que alguien desarma vuelve a faltar', () {
      final s = _Site()..wake();
      s.check();
      s.tower.store['piedra'] = 20;
      s.raise(3, 0);
      final all = s.auth.missing(s.tower).length;
      final p = s.build.pieces.values
          .firstWhere((p) => p.type == Pieces.sueloPiedra);
      s.build.apply({'k': 'desarmada', 'i': p.id, 'j': '0', 'o': const {}});
      expect(s.auth.missing(s.tower), hasLength(all + 1));
    });

    test('un guardado a medias se arregla', () {
      final s = _Site();
      final at = Vector3(0, 12500, 0);
      expect(WorksRepair.lost(s.works, s.build), isEmpty);
      expect(WorksRepair.orphan(s.works, s.build, at), isNull);
      s.works.towers.clear();
      expect(WorksRepair.orphan(s.works, s.build, at)?.id, 2);
      s.works.towers[7] = Tower(7, 1, 3, 0); // el id es de otra pieza
      expect(WorksRepair.lost(s.works, s.build), [7]);
    });

    test('el corazón no se desarma', () {
      final s = _Site();
      expect(s.build.dismantleGuard!(s.build.pieces[2]!), isNotNull);
      expect(s.build.isWork(1), isTrue);
      expect(Pieces.inCategory(PieceCategory.energy).map((p) => p.id),
          isNot(contains(Pieces.corazonTorre)));
    });
  });

  test('las ofrendas existen en el catálogo', () {
    for (final g in WorksRules.gifts.expand((x) => x)) {
      expect(Items.all.any((d) => g.accepts(d.id)), isTrue, reason: g.id);
      for (final i in g.items ?? const <String>{}) {
        expect(Items.all.any((d) => d.id == i), isTrue, reason: i);
      }
    }
  });

  test('los arcos unen todas las torres con lo más corto', () {
    const x = <double>[0, 10, 1, 11, 5];
    final pairs = WorksWeave.pairs(5, (a, b) => (x[a] - x[b]).abs());
    expect(pairs, hasLength(4));
    expect({for (final (a, b) in pairs) ...[a, b]}, hasLength(5));
    expect(pairs.fold<double>(0, (s, p) => s + (x[p.$1] - x[p.$2]).abs()), 11);
    expect(WorksWeave.pairs(1, (_, _) => 0), isEmpty);
  });
}
