import 'dart:convert';

import 'package:alas_del_reino/features/building/domain/build_authority.dart';
import 'package:alas_del_reino/features/building/domain/build_state.dart';
import 'package:alas_del_reino/features/building/domain/pieces.dart';
import 'package:alas_del_reino/features/inventory/domain/item_catalog.dart';
import 'package:alas_del_reino/features/storage/domain/chest_rules.dart';
import 'package:alas_del_reino/features/storage/domain/storage_category.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// Cofres en coop (`inventario.md` §8): el anfitrión valida y todos
/// aplican lo mismo.

BuildState _world() {
  final s = BuildState();
  s.bases[1] = BuildBase(1, Vector3(0, 100, 0), Vector3(0, 1, 0), 'Prueba');
  return s;
}

/// Coloca [type] en (x, z) a través del anfitrión.
int? _place(
  BuildState host,
  List<BuildState> all,
  String type,
  double x,
  double z,
) {
  final a = BuildAuthority(host, campfireAt: (_) => null);
  final out = a.handle({
    'k': 'construir',
    'b': 1,
    'o': type,
    'x': x,
    'z': z,
    'h': 0.0,
    'g': 0.0,
    'j': 'ana',
    'inv': Pieces.of(type)!.cost,
  }, 0);
  for (final c in out) {
    for (final s in all) {
      s.apply(c, me: 'ana');
    }
  }
  return out.isEmpty ? null : (out.first['i'] as num).toInt();
}

List<Map<String, Object?>> _send(
  BuildState host,
  List<BuildState> all,
  Map<String, Object?> req,
) {
  final out = BuildAuthority(
    host,
    campfireAt: (_) => null,
  ).handle({...req, 'j': 'ana'}, 1);
  for (final c in out) {
    for (final s in all) {
      s.apply(c, me: 'ana');
    }
  }
  return out;
}

void main() {
  test('depósito, tipo, orden y nivel dan lo mismo en dos PCs', () {
    final host = _world(), guest = _world();
    final all = [host, guest];
    final c1 = _place(host, all, Pieces.cofre, 0, 0)!;
    final c2 = _place(host, all, Pieces.cofre, 1, 0)!;

    _send(host, all, {'k': 'cofre_tipo', 'c': c2, 'tipo': 'food'});
    expect(guest.metaOf(c2).tag, StorageCategory.food);

    BuildState copy() => BuildState()
      ..loadJson(
        jsonDecode(jsonEncode(guest.toJson())) as Map<String, Object?>,
      );
    final third = copy(), fourth = copy();
    final dep = _send(host, all, {
      'k': 'deposito',
      'd': {
        '$c1': {Items.madera: 30, Items.piedra: 5},
        '$c2': {Items.baya: 12},
      },
    });
    expect(dep, hasLength(1));
    // Quien deposita gasta lo suyo; los demás, nada.
    expect(third.apply(dep.first, me: 'ana').spent, {
      Items.madera: 30,
      Items.piedra: 5,
      Items.baya: 12,
    });
    expect(fourth.apply(dep.first, me: 'otro').spent, isEmpty);
    expect(host.chests[c1]!.count(Items.madera), 30);
    expect(guest.chests[c1]!.count(Items.madera), 30);
    expect(guest.chests[c2]!.count(Items.baya), 12);

    _send(host, [guest], {'k': 'cofre_orden', 'c': c1, 'o': 'count'});
    expect(guest.chests[c1]!.slots.first!.id, Items.madera);

    final up = _send(
      host,
      [guest],
      {'k': 'cofre_nivel', 'c': c1, 'n': 2, 'inv': ChestRules.costTo(2)},
    );
    expect(up, hasLength(1));
    expect(guest.metaOf(c1).level, 2);
    expect(guest.chests[c1]!.size, 36);
    expect(guest.chests[c1]!.count(Items.madera), 30);

    // Guardar y volver a cargar conserva nivel, tipo y lo de adentro.
    final back = BuildState()
      ..loadJson(
        jsonDecode(jsonEncode(guest.toJson())) as Map<String, Object?>,
      );
    expect(back.metaOf(c1).level, 2);
    expect(back.chests[c1]!.size, 36);
    expect(back.chests[c1]!.count(Items.madera), 30);
    expect(back.metaOf(c2).tag, StorageCategory.food);
  });

  test('el anfitrión rechaza lo que no vale', () {
    final host = _world();
    final c = _place(host, [host], Pieces.cofre, 0, 0)!;
    // Saltar del 1 al 3, o pagar de menos.
    expect(
      _send(
        host,
        [host],
        {'k': 'cofre_nivel', 'c': c, 'n': 3, 'inv': ChestRules.costTo(3)},
      ),
      isEmpty,
    );
    expect(
      _send(
        host,
        [host],
        {
          'k': 'cofre_nivel',
          'c': c,
          'n': 2,
          'inv': {Items.madera: 1},
        },
      ),
      isEmpty,
    );
    // El nivel 3 pide mesa de trabajo.
    _send(
      host,
      [host],
      {'k': 'cofre_nivel', 'c': c, 'n': 2, 'inv': ChestRules.costTo(2)},
    );
    expect(
      _send(
        host,
        [host],
        {'k': 'cofre_nivel', 'c': c, 'n': 3, 'inv': ChestRules.costTo(3)},
      ),
      isEmpty,
    );
    // Depositar más de lo que cabe: nada.
    expect(
      _send(
        host,
        [host],
        {
          'k': 'deposito',
          'd': {
            '$c': {Items.madera: 50 * 40},
          },
        },
      ),
      isEmpty,
    );
    expect(host.chests[c]!.isEmpty, isTrue);
  });

  test('apilar: encima de otro cofre va sobre su tapa', () {
    final host = _world();
    final def = Pieces.of(Pieces.cofre)!;
    final a = _place(host, [host], Pieces.cofre, 0.5, 0.5)!;
    final b = _place(host, [host], Pieces.cofre, 0.52, 0.49);
    expect(b, isNotNull, reason: 'no choca con el de abajo');
    final pb = host.pieces[b]!, pa = host.pieces[a]!;
    expect(pb.x, pa.x);
    expect(pb.z, pa.z);
    expect(pb.h, closeTo(pa.h + def.height, 1e-9));
    expect(host.chestHasAbove(a), isTrue);
    // No se desarma el de abajo.
    expect(_send(host, [host], {'k': 'desarmar', 'i': a}), isEmpty);
    expect(_send(host, [host], {'k': 'desarmar', 'i': b}), hasLength(1));
  });
}
