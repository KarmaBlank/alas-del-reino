import 'package:alas_del_reino/features/building/domain/base_grid.dart';
import 'package:alas_del_reino/features/building/domain/build_authority.dart';
import 'package:alas_del_reino/features/building/domain/build_state.dart';
import 'package:alas_del_reino/features/building/domain/pieces.dart';
import 'package:alas_del_reino/features/inventory/domain/inventory.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// Una sala de prueba: el anfitrión decide y todos aplican (`construccion.md`
/// §12, §14).
class _Room {
  _Room() {
    authority = BuildAuthority(host);
  }

  final BuildState host = BuildState();
  final BuildState guest = BuildState();
  late final BuildAuthority authority;
  double now = 100;

  List<Map<String, Object?>> ask(Map<String, Object?> req,
      {String who = '1'}) {
    final out = authority.handle({...req, 'j': who}, now);
    for (final c in out) {
      host.apply(c, me: '1');
      guest.apply(c, me: '2');
    }
    return out;
  }

  /// Una obra vacía en el polo (como la deja `fundada`): las pruebas de
  /// abajo construyen en ella.
  int found() {
    final c = {
      'k': 'fundada',
      'b': 500,
      'c': buildVecJson(Vector3(0, 12500, 0)),
      'u': buildVecJson(Vector3(0, 1, 0)),
      'nombre': BuildState.names.first,
      'j': '1',
      's': host.seq + 1,
      't': now,
    };
    host.apply(c, me: '1');
    guest.apply(c, me: '2');
    return 500;
  }

  Map<String, Object?>? build(int base, String type, double x, double z,
      {double yaw = 0, Map<String, int>? inv, String who = '1'}) {
    final def = Pieces.of(type)!;
    final out = ask({
      'k': 'construir',
      'b': base,
      'o': type,
      'x': x,
      'z': z,
      'h': 0.0,
      'g': yaw,
      'inv': inv ?? def.cost,
      'cofres': const <String, Object>{},
    }, who: who);
    return out.isEmpty ? null : out.single;
  }
}

void main() {
  group('Sin zonas (construccion_v3.md §6)', () {
    test('la fogata ya no funda obras', () {
      final r = _Room();
      expect(r.ask({'k': 'fundar', 'f': 7}), isEmpty);
      expect(r.host.bases, isEmpty);
    });

    test('la primera pieza funda, con nombre y 3 semillas', () {
      final r = _Room();
      final out = r.ask({
        'k': 'construir',
        'fb': {
          'c': buildVecJson(Vector3(0, 12500, 0)),
          'u': buildVecJson(Vector3(0, 1, 0)),
        },
        'o': Pieces.suelo,
        'x': 0.35,
        'z': 0.35,
        'h': 0.0,
        'g': 0.0,
        'inv': Pieces.of(Pieces.suelo)!.cost,
        'cofres': const <String, Object>{},
      });
      final fx = BuildState().apply(out.first, me: '1');
      expect(fx.gained.values.fold<int>(0, (a, b) => a + b), 3);
      expect(r.host.bases.values.single.name, BuildState.names.first);
      expect(r.guest.bases.length, 1);
    });

    test('dentro de una obra = a menos de 8 u de una de sus piezas', () {
      final r = _Room();
      final b = r.found();
      final f = r.host.bases[b]!.frame;
      // Vacía: cuenta su centro.
      expect(r.host.baseAt(f.toWorld(7, 0, 0))?.id, b);
      expect(r.host.baseAt(f.toWorld(9, 0, 0)), isNull);
      expect(r.build(b, Pieces.suelo, 0.35, 0.35), isNotNull);
      expect(r.build(b, Pieces.suelo, 20.65, 0.35), isNotNull);
      // A 7 u de la pieza lejana sí; a 12 de las dos, no.
      expect(r.host.baseAt(f.toWorld(27, 0.35, 0))?.id, b);
      expect(r.host.baseAt(f.toWorld(33, 0.35, 0)), isNull);
      expect(r.host.baseAt(f.toWorld(10, 0.35, 0)), isNull);
      expect(r.host.baseAt(f.toWorld(7, 0.35, 0))?.id, b);
      expect(r.host.radiusOf(b), closeTo(20.65 + BaseRules.reach, 0.1));
    });
  });

  group('Grilla y lugares (§4)', () {
    test('suelo a la celda, pared al lado, libres de a 0,1', () {
      // En celdas de 0,7 (`construccion.md` §3.1): k pasa de las de 0,4.
      const k = BaseRules.scale;
      final suelo =
          GridSnap.snap(Pieces.of(Pieces.suelo)!, 0.13 * k, 0.31 * k, 1);
      expect(suelo.x, closeTo(0.2 * k, 1e-9));
      expect(suelo.z, closeTo(0.2 * k, 1e-9));
      expect(suelo.yaw, 0);
      final pared =
          GridSnap.snap(Pieces.of(Pieces.pared)!, 0.2 * k, 0.37 * k, 0);
      expect(pared.z, closeTo(0.4 * k, 1e-9));
      expect(pared.slot, 'e:0:1:0');
      final cofre = GridSnap.snap(Pieces.of(Pieces.cofre)!, 0.234, -0.51, 0.3);
      expect(cofre.x, closeTo(0.2, 1e-9));
      expect(cofre.z, closeTo(-0.5, 1e-9));
      expect(cofre.slot, isNull);
    });

    test('suelo y techo comparten celda; dos suelos no', () {
      final r = _Room();
      final b = r.found();
      expect(r.build(b, Pieces.suelo, 0.1, 0.1), isNotNull);
      expect(r.build(b, Pieces.techo, 0.1, 0.1), isNotNull);
      expect(r.build(b, Pieces.suelo, 0.15, 0.05), isNull);
      expect(r.host.placementProblem(b, Pieces.suelo, 0.1, 0.1, 0),
          'Ya hay algo aquí');
    });

    test('libres no se encimen; piedra sin mesa; fuera del radio no', () {
      final r = _Room();
      final b = r.found();
      expect(r.build(b, Pieces.cofre, 1, 1), isNotNull);
      // Un cofre sobre otro se apila (`inventario.md` §7); otra pieza no.
      expect(r.build(b, Pieces.cofre, 1.1, 1), isNotNull);
      expect(r.build(b, Pieces.mesa, 1.1, 1), isNull);
      // v2 (`construccion.md` §5): la piedra ya no pide mesa de trabajo.
      expect(r.build(b, Pieces.paredPiedra, 0.2, 0), isNotNull);
      expect(r.build(b, Pieces.mesa, 3, 3), isNotNull);
      expect(r.build(b, Pieces.suelo, BaseRules.maxSpan + 3, 0), isNull);
    });

  });

  group('Pagar y devolver (§6)', () {
    test('sin pagar el costo no se construye', () {
      final r = _Room();
      final b = r.found();
      expect(r.build(b, Pieces.pared, 0.2, 0, inv: {'madera': 1}), isNull);
    });

    test('primero la mochila, lo que falta de los cofres', () {
      final inv = Inventory(size: 8)..add('madera', 1);
      final c1 = Inventory(size: 4)..add('madera', 5)..add('palo', 1);
      final plan = BuildState.planPayment(
          Pieces.of(Pieces.pared)!.cost, inv, [(3, c1)]);
      expect(plan, isNotNull);
      expect(plan!.inv, {'madera': 1});
      expect(plan.chests[3], {'madera': 1, 'palo': 1});
      expect(
          BuildState.planPayment({'cuerda': 1}, inv, [(3, c1)]), isNull);
    });

    test('quien construye gasta; al desarmar se le devuelve todo', () {
      final r = _Room();
      final b = r.found();
      final c = r.build(b, Pieces.pared, 0.2, 0)!;
      final fx = BuildState()
        ..apply({'k': 'fundada', 'b': b, 'c': [0, 12500, 0], 'u': [0, 1, 0]});
      expect(fx.apply(c, me: '1').spent, Pieces.of(Pieces.pared)!.cost);
      final id = (c['i'] as num).toInt();
      final out = r.ask({'k': 'desarmar', 'i': id}, who: '2');
      final back = BuildState()
        ..apply({'k': 'fundada', 'b': b, 'c': [0, 12500, 0], 'u': [0, 1, 0]})
        ..apply(c);
      expect(back.apply(out.first, me: '2').gained,
          Pieces.of(Pieces.pared)!.cost);
    });

    test('un cofre con cosas no se desarma', () {
      final r = _Room();
      final b = r.found();
      final c = r.build(b, Pieces.cofre, 1, 1)!;
      final id = (c['i'] as num).toInt();
      expect(r.ask({'k': 'cofre', 'c': id, 'o': 'madera', 'n': 3}), hasLength(1));
      expect(r.host.chests[id]!.count('madera'), 3);
      expect(r.ask({'k': 'desarmar', 'i': id}), isEmpty);
      expect(r.ask({'k': 'cofre', 'c': id, 'o': 'madera', 'n': -3}), hasLength(1));
      expect(r.ask({'k': 'desarmar', 'i': id}), isNotEmpty);
    });
  });

  group('Deshacer de la sala (§6)', () {
    test('cualquiera deshace lo último, también lo de otro', () {
      final r = _Room();
      final b = r.found();
      r.build(b, Pieces.suelo, 0.1, 0.1, who: '1');
      r.build(b, Pieces.suelo, 0.1 + BaseRules.cell, 0.1, who: '2');
      expect(r.host.countOf(b), 2);
      final t = r.host.undoTarget()!;
      expect(t.entry.piece.author, '2');
      r.ask({'k': 'deshacer', 'e': t.entry.id}, who: '1');
      expect(r.host.countOf(b), 1);
      expect(r.guest.countOf(b), 1);
    });

    test('deshacer un desarmado lo vuelve a poner (pagando)', () {
      final r = _Room();
      final b = r.found();
      // Otra pieza que la sostiene: sin piezas la obra se iría (§6 de v3,
      // ya no queda una fogata que la tenga).
      r.build(b, Pieces.mesa, 3, 3);
      final c = r.build(b, Pieces.pared, 0.2, 0)!;
      r.ask({'k': 'desarmar', 'i': (c['i'] as num).toInt()});
      expect(r.host.countOf(b), 1);
      final t = r.host.undoTarget()!;
      expect(t.entry.placed, isFalse);
      r.ask({
        'k': 'deshacer',
        'e': t.entry.id,
        'inv': Pieces.of(Pieces.pared)!.cost,
      });
      expect(r.host.countOf(b), 2);
    });

    test('una entrada vieja no se deshace; la lista guarda 20', () {
      final r = _Room();
      final b = r.found();
      for (var k = 0; k < 25; k++) {
        r.build(b, Pieces.suelo, 0.1 + (k % 5) * BaseRules.cell,
            0.1 + (k ~/ 5) * BaseRules.cell);
      }
      expect(r.host.undo.length, BuildState.undoKeep);
      expect(r.ask({'k': 'deshacer', 'e': -5}), isEmpty);
    });
  });

  group('Guardado (§12)', () {
    test('ida y vuelta por JSON', () {
      final r = _Room();
      final b = r.found();
      r.build(b, Pieces.suelo, 0.1, 0.1);
      final c = r.build(b, Pieces.cofre, 1, 1)!;
      r.ask({'k': 'cofre', 'c': c['i'], 'o': 'madera', 'n': 2});
      r.build(b, Pieces.maceta, -1, 1);
      final copy = BuildState()..loadJson(r.host.toJson());
      expect(copy.bases.keys, r.host.bases.keys);
      expect(copy.countOf(b), 3);
      expect(copy.chests[(c['i'] as num).toInt()]!.count('madera'), 2);
      expect(copy.pots.length, 1);
      expect(copy.undo.length, r.host.undo.length);
      expect(copy.seq, r.host.seq);
    });

    test('el invitado que aplica todo queda igual que el anfitrión', () {
      final r = _Room();
      final b = r.found();
      r.build(b, Pieces.pared, 0.2, 0);
      r.build(b, Pieces.farol, 2, 2, who: '2');
      expect(r.guest.toJson(), r.host.toJson());
    });
  });
}
