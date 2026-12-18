import 'package:alas_del_reino/features/building/data/piece_meshes.dart';
import 'package:alas_del_reino/features/building/data/piece_records.dart';
import 'package:alas_del_reino/features/building/data/plan_meshes.dart';
import 'package:alas_del_reino/features/building/domain/base_grid.dart';
import 'package:alas_del_reino/features/building/domain/blueprints.dart';
import 'package:alas_del_reino/features/building/domain/build_authority.dart';
import 'package:alas_del_reino/features/building/domain/build_grid.dart';
import 'package:alas_del_reino/features/building/domain/build_state.dart';
import 'package:alas_del_reino/features/building/domain/pieces.dart';
import 'package:alas_del_reino/features/inventory/domain/inventory.dart';
import 'package:alas_del_reino/features/scenery/data/mesh_arrays.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// Sala de prueba (`construccion.md` §9): el anfitrión decide, dos
/// jugadores aplican.
class _Room {
  _Room() {
    authority = BuildAuthority(host, campfireAt: (_) => null);
  }

  final BuildState host = BuildState();
  final BuildState guest = BuildState();
  late final BuildAuthority authority;

  List<Map<String, Object?>> ask(Map<String, Object?> req) {
    final out = authority.handle({...req, 'j': '1'}, 100);
    for (final c in out) {
      host.apply(c, me: '1');
      guest.apply(c, me: '2');
    }
    return out;
  }

  /// Proyecta [b] girado [q] con la esquina en (ox, oz); funda si hace
  /// falta.
  List<Map<String, Object?>> project(Blueprint b,
      {int q = 0, double ox = 0, double oz = 0, int? base}) {
    final at = Vector3(0, 12500, 0);
    return ask({
      'k': 'proyectar',
      'b': ?base,
      if (base == null)
        'fb': {'c': buildVecJson(at), 'u': buildVecJson(at.normalized())},
      'nombre': b.name,
      'p': [for (final p in b.placed(ox, oz, 0, q)) Scaffold.row(p)],
    });
  }
}

/// Todo el costo de una lista de piezas.
Map<String, int> _cost(Iterable<PlanPiece> ps) {
  final out = <String, int>{};
  for (final p in ps) {
    for (final e in Pieces.of(p.type)!.cost.entries) {
      out[e.key] = (out[e.key] ?? 0) + e.value;
    }
  }
  return out;
}

String? _slot(PlanPiece p) {
  final def = Pieces.of(p.type)!;
  return BuildGrid.slotOfPlaced(def, p.x, p.z, p.yaw, p.h);
}

void main() {
  const c = BaseRules.cell;

  group('Planos del juego (§9.1)', () {
    test('seis planos, cada uno en su caja y sin dos piezas en un lugar', () {
      expect(Blueprints.all, hasLength(6));
      for (final b in Blueprints.all) {
        expect(b.pieces, isNotEmpty, reason: b.id);
        final slots = <String>{};
        for (final p in b.pieces) {
          expect(Pieces.of(p.type), isNotNull, reason: '${b.id} ${p.type}');
          expect(p.x, inInclusiveRange(-1e-9, b.width * c + 1e-9),
              reason: '${b.id} ${p.type} x');
          expect(p.z, inInclusiveRange(-1e-9, b.depth * c + 1e-9),
              reason: '${b.id} ${p.type} z');
          final s = _slot(p);
          if (s != null) {
            expect(slots.add(s), isTrue, reason: '${b.id}: $s repetido');
          }
        }
      }
    });

    test('girado sigue en la grilla, en su caja y sin repetir', () {
      for (final b in Blueprints.all) {
        for (var q = 0; q < 4; q++) {
          final (w, d) = b.sizeTurned(q);
          final ps = b.placed(0, 0, 0, q);
          final slots = <String>{};
          for (final p in ps) {
            expect(p.x, inInclusiveRange(-1e-6, w * c + 1e-6),
                reason: '${b.id} q$q');
            expect(p.z, inInclusiveRange(-1e-6, d * c + 1e-6),
                reason: '${b.id} q$q');
            final s = _slot(p);
            if (s != null) expect(slots.add(s), isTrue, reason: '${b.id} q$q');
          }
          expect(slots.length,
              b.pieces.where((p) => _slot(p) != null).length);
        }
      }
    });
  });

  group('Andamios (§9.2)', () {
    test('proyectar funda la obra y no cobra; el otro jugador lo ve', () {
      final r = _Room();
      final b = Blueprints.of('cabana')!;
      final out = r.project(b, ox: -0.4, oz: -0.4);
      expect(out.map((e) => e['k']), ['fundada', 'proyectado']);
      final sc = r.host.scaffolds.values.single;
      expect(sc.pending.length, b.pieces.length);
      expect(r.guest.scaffolds.values.single.pending.length, b.pieces.length);
      expect(r.host.pieces, isEmpty);
    });

    test('construir una pendiente la saca; otra igual ya no vale', () {
      final r = _Room();
      r.project(Blueprints.of('cabana')!, ox: -0.4, oz: -0.4);
      final sc = r.host.scaffolds.values.single;
      final (i, p) = sc.pending.entries.map((e) => (e.key, e.value)).first;
      Map<String, Object?> req() => {
            'k': 'construir',
            'b': sc.base,
            'a': [sc.id, i],
            'o': p.type,
            'x': p.x,
            'z': p.z,
            'h': p.h,
            'g': p.yaw,
            'inv': Pieces.of(p.type)!.cost,
            'cofres': const <String, Object>{},
          };
      expect(r.ask(req()), hasLength(1));
      expect(sc.pending.containsKey(i), isFalse);
      expect(r.host.pieces.values.single.type, p.type);
      expect(r.ask(req()), isEmpty);
    });

    test('Enter construye todas de una, con un solo pago, y el andamio se va',
        () {
      final r = _Room();
      final b = Blueprints.of('torre')!;
      r.project(b, ox: -0.4, oz: -0.4);
      final sc = r.host.scaffolds.values.single;
      final all = sc.pending.keys.toList();
      final cost = _cost(sc.pending.values);
      // Pagando de menos, nada.
      final short = {...cost, 'sillar': (cost['sillar'] ?? 1) - 1};
      expect(
          r.ask({'k': 'construir_todo', 'i': sc.id, 'x': all, 'inv': short}),
          isEmpty);
      final out = r.ask({
        'k': 'construir_todo',
        'i': sc.id,
        'x': all,
        'inv': cost,
        'cofres': const <String, Object>{},
      });
      expect(out, hasLength(b.pieces.length));
      expect(r.host.scaffolds, isEmpty);
      expect(r.guest.pieces.length, b.pieces.length);
    });

    test('cada plano del juego se construye entero en una obra vacía', () {
      for (final b in Blueprints.all) {
        final r = _Room();
        r.project(b, q: 1, ox: -0.8, oz: -0.8);
        final sc = r.host.scaffolds.values.single;
        final out = r.ask({
          'k': 'construir_todo',
          'i': sc.id,
          'x': sc.pending.keys.toList(),
          'inv': _cost(sc.pending.values),
        });
        expect(out, hasLength(b.pieces.length), reason: b.id);
      }
    });

    test('quitar el andamio; el guardado lo conserva', () {
      final r = _Room();
      r.project(Blueprints.of('hobbit')!, ox: -0.8, oz: -0.8);
      final copy = BuildState()..loadJson(r.host.toJson());
      final sc = copy.scaffolds.values.single;
      expect(sc.pending.length, r.host.scaffolds.values.single.pending.length);
      expect(sc.name, 'Casa del Hobbit');
      r.ask({'k': 'quitar_andamio', 'i': sc.id});
      expect(r.host.scaffolds, isEmpty);
      expect(r.guest.scaffolds, isEmpty);
    });
  });

  group('Planos propios (§9.3)', () {
    test('capturar una caja y colocarla girada da las mismas piezas', () {
      final r = _Room();
      r.project(Blueprints.of('cabana')!, ox: 0, oz: 0);
      final sc = r.host.scaffolds.values.single;
      r.ask({
        'k': 'construir_todo',
        'i': sc.id,
        'x': sc.pending.keys.toList(),
        'inv': _cost(sc.pending.values),
      });
      final built = [
        for (final p in r.host.pieces.values)
          (type: p.type, x: p.x, z: p.z, h: p.h, yaw: p.yaw),
      ];
      final mine = Blueprint.capture('p1', 'Plano 1', built,
          i0: 0, j0: 0, i1: 3, j1: 1, lo: 0, hi: 1)!;
      expect(mine.pieces.length, built.length);
      expect(mine.width, 4);
      expect(mine.depth, 2);
      final back = Blueprint.fromJson(mine.toJson())!;
      expect(back.pieces.length, mine.pieces.length);
      final turned = back.placed(0, 0, 0, 1);
      final slots = {for (final p in turned) _slot(p)}..remove(null);
      expect(slots.length,
          mine.pieces.where((p) => _slot(p) != null).length);
    });
  });

  group('Malla unida (§13)', () {
    test('suma los triángulos y lleva cada pieza a su lugar', () {
      final a = PieceMeshes.build(Pieces.pared);
      final m = PlanMeshes.merge([
        (Pieces.pared, Matrix4.identity()),
        (Pieces.pared, Matrix4.translationValues(10, 0, 0)),
      ]);
      expect(m.triangleCount, 2 * a.triangleCount);
      expect(m.position(a.vertexCount).x, closeTo(a.position(0).x + 10, 1e-4));
      for (var i = 0; i < m.vertexCount; i++) {
        expect(m.normal(i).length, closeTo(1, 1e-3));
      }
    });
  });

  group('Fantasma visible (§2)', () {
    // Signo de (b − a) × (c − a) contra la normal del vértice: el mismo
    // giro en todas las mallas del juego (si no, el motor las descarta).
    double winding(MeshArrays m, int t) {
      final a = m.position(m.indices[t * 3]);
      final b = m.position(m.indices[t * 3 + 1]);
      final cc = m.position(m.indices[t * 3 + 2]);
      return (b - a).cross(cc - a).dot(m.normal(m.indices[t * 3]));
    }

    test('el fantasma no hereda el alfa de la marca de superficie', () {
      final m = PlanMeshes.opaque(PieceMeshes.build(Pieces.suelo));
      for (var i = 3; i < m.colors.length; i += 4) {
        expect(m.colors[i], 1);
      }
    });

    test('la caja de selección asoma sobre el pasto con el giro del juego',
        () {
      final box = PlanMeshes.selectionBox(
          Vector3(-0.2, 0, -0.2), Vector3(0.2, 0.04, 0.2));
      expect(box.triangleCount, 12 * 12);
      var top = -1.0;
      for (var i = 0; i < box.vertexCount; i++) {
        if (box.position(i).y > top) top = box.position(i).y;
      }
      expect(top, greaterThanOrEqualTo(0.3));
      final ref = PieceMeshes.build(Pieces.pared);
      final sign = winding(ref, 0).sign;
      for (var t = 0; t < box.triangleCount; t++) {
        expect(winding(box, t).sign, sign, reason: 'triángulo $t');
      }
    });
  });

  group('Planos prácticos (§9.2, §9.3)', () {
    const l = BuildGrid.level;

    test('en llano no lleva cimiento y el piso no queda enterrado', () {
      final b = Blueprints.of('cabana')!;
      final s = PlanSeat.seat(b, 0, 0, 0, (x, z) => 0.05);
      expect(s.why, isNull);
      expect(s.foundations, 0);
      expect(s.pieces.length, b.pieces.length);
      expect(s.level * l, greaterThanOrEqualTo(0.05 - PlanSeat.sink));
      // Más alto que un nivel justo: zócalo de cimiento y escalón.
      final up = PlanSeat.seat(b, 0, 0, 0, (x, z) => 0.3);
      expect(up.level * l, greaterThanOrEqualTo(0.3 - PlanSeat.sink));
      expect(up.foundations, greaterThan(0));
    });

    test('en una loma suave pone cimiento bajo las celdas bajas', () {
      final b = Blueprints.of('cabana')!;
      // Baja 0,15 u por celda hacia +x (lo que asoma no pasa de
      // [PlanSeat.tallFooting]: más, van pilares).
      final s = PlanSeat.seat(b, 0, 0, 0, (x, z) => -x / c * 0.15);
      expect(s.why, isNull);
      expect(s.foundations, greaterThan(0));
      final found = s.pieces.sublist(s.pieces.length - s.foundations);
      expect(found.where((f) => f.type == PlanSeat.stoneFooting), isNotEmpty);
      // Una pieza de cimiento por celda (v3: no una pila de bloques).
      final cols = {
        for (final f in found)
          if (f.type == PlanSeat.stoneFooting) '${f.x}:${f.z}',
      };
      expect(cols.length,
          found.where((f) => f.type == PlanSeat.stoneFooting).length);
      for (final f in found) {
        // Cimiento o escalón de entrada, siempre bajo el piso.
        expect(f.type, isIn([PlanSeat.stoneFooting, PlanSeat.stoneStep]));
        expect(f.h, lessThan(s.level * l));
      }
      // Cada cimiento se puede construir: el plano entero no choca.
      final r = _Room();
      r.project(Blueprints.of('torre')!, ox: 3, oz: 3);
      final base = r.host.bases.keys.single;
      expect(r.host.planClashes(base, s.pieces), isEmpty);
    });

    test('muy desnivelado: no va', () {
      final b = Blueprints.of('cabana')!;
      final s = PlanSeat.seat(b, 0, 0, 0, (x, z) => -x * 3);
      expect(s.why, isNotNull);
    });

    test('los caminos van pegados al suelo', () {
      final b = Blueprints.of('plaza_pozo')!;
      double g(double x, double z) => 0.05 * x;
      final s = PlanSeat.seat(b, 0, 0, 0, g);
      final paths =
          s.pieces.where((p) => Pieces.of(p.type)!.isPath).toList();
      expect(paths, isNotEmpty);
      for (final p in paths) {
        expect(p.h, closeTo(g(p.x, p.z), 1e-9));
      }
    });

    test('choca con otro andamio y con lo construido; no se proyecta', () {
      final r = _Room();
      final b = Blueprints.of('cabana')!;
      r.project(b, ox: -0.4, oz: -0.4);
      final sc = r.host.scaffolds.values.single;
      final again = b.placed(-0.4, -0.4, 0, 0);
      final clash = r.host.planClashes(sc.base, again);
      expect(clash, isNotEmpty);
      expect(clash.first.why, 'Choca con otro andamio');
      // El anfitrión tampoco lo deja.
      expect(r.project(b, ox: -0.4, oz: -0.4, base: sc.base), isEmpty);
      // Construido, choca con la pieza.
      r.ask({
        'k': 'construir_todo',
        'i': sc.id,
        'x': sc.pending.keys.toList(),
        'inv': _cost(sc.pending.values),
      });
      final c2 = r.host.planClashes(sc.base, again);
      expect(c2.first.why, startsWith('Choca con '));
      expect(c2.first.why, isNot('Choca con otro andamio'));
      // Al lado sí.
      expect(r.host.planClashes(sc.base, b.placed(-0.4 + 5 * c, -0.4, 0, 0)),
          isEmpty);
    });

    test('clic derecho quita una pendiente; la última se lleva el andamio',
        () {
      final r = _Room();
      r.project(Blueprints.of('torre')!, ox: -0.4, oz: -0.4);
      final sc = r.host.scaffolds.values.single;
      final n = sc.pending.length;
      final first = sc.pending.keys.first;
      expect(r.ask({'k': 'quitar_pendiente', 'i': sc.id, 'x': first}),
          hasLength(1));
      expect(sc.pending.length, n - 1);
      expect(r.guest.scaffolds.values.single.pending.length, n - 1);
      expect(r.ask({'k': 'quitar_pendiente', 'i': sc.id, 'x': first}),
          isEmpty);
      for (final k in sc.pending.keys.toList()) {
        r.ask({'k': 'quitar_pendiente', 'i': sc.id, 'x': k});
      }
      expect(r.host.scaffolds, isEmpty);
      expect(r.guest.scaffolds, isEmpty);
    });

    test('Ctrl+C toma todos los niveles de la huella (techo incluido)', () {
      final b = Blueprints.of('casa_ladrillo')!;
      final hs = Blueprint.heightsIn(b.pieces, 0, 0, b.width - 1, b.depth - 1)!;
      expect(hs.lo, 0);
      expect(hs.top, greaterThan(2 * l));
      final mine = Blueprint.capture('p', 'P', b.pieces,
          i0: 0, j0: 0, i1: b.width - 1, j1: b.depth - 1,
          lo: hs.lo, hi: hs.hi)!;
      expect(mine.pieces.length, b.pieces.length);
      expect(Blueprint.heightsIn(b.pieces, 20, 20, 21, 21), isNull);
    });

    test('costo del plano y lo que falta', () {
      final b = Blueprints.of('cabana')!;
      final cost = b.cost;
      expect(cost, _cost(b.pieces));
      final st = BuildState();
      final inv = Inventory();
      final (item, n) = (cost.keys.first, cost.values.first);
      inv.add(item, n - 1);
      final m = st.missing(cost, inv, null);
      expect(m[item], 1);
      expect(m.length, cost.length);
    });

    test('el cuerpo del fantasma, movido por el marco, cae donde las piezas',
        () {
      final b = Blueprints.of('torre')!;
      final base = BuildBase(1, Vector3(3, 12500, -2), Vector3(0.1, 1, 0.2), '');
      const ox = 0.8, oz = -1.2, oh = 0.84;
      final body = PlanMeshes.planBody(b, 1);
      final m = PlanMeshes.frameMatrix(base.frame)
        ..multiply(Matrix4.translationValues(ox, oh, oz));
      final moved = PlanMeshes.moved(body, m);
      final ref = PlanMeshes.merge([
        for (final p in b.placed(ox, oz, oh, 1))
          (
            p.type,
            PieceRecords.matrix(
                base,
                PieceRecord(
                    id: 0,
                    base: 1,
                    type: p.type,
                    x: p.x,
                    z: p.z,
                    h: p.h,
                    yaw: p.yaw,
                    author: '',
                    born: 0)),
          ),
      ]);
      expect(moved.vertexCount, ref.vertexCount);
      for (var i = 0; i < ref.vertexCount; i += 37) {
        expect(moved.position(i).distanceTo(ref.position(i)), lessThan(2e-2));
      }
    });

    test('el corral: asentar y probar choques cabe en el cuadro', () {
      final b = Blueprints.of('corral_establo')!;
      final r = _Room();
      r.project(Blueprints.of('cabana')!, ox: -2, oz: -2);
      final base = r.host.scaffolds.values.single.base;
      final sw = Stopwatch()..start();
      for (var k = 0; k < 20; k++) {
        final s = PlanSeat.seat(b, k % 4, k * 0.4, 0, (x, z) => 0.02 * x);
        r.host.planClashes(base, s.pieces);
      }
      final perCell = sw.elapsedMicroseconds / 20 / 1000;
      sw.reset();
      final body = PlanMeshes.planBody(b, 0);
      final bodyMs = sw.elapsedMicroseconds / 1000;
      // ignore: avoid_print
      print('corral: asentar + choques ${perCell.toStringAsFixed(2)} ms por '
          'celda; cuerpo ${body.triangleCount} triángulos en '
          '${bodyMs.toStringAsFixed(1)} ms (una vez por plano y giro)');
      expect(perCell, lessThan(8));
    });
  });
}
