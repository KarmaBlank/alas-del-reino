import 'dart:math' as math;

import 'package:alas_del_reino/features/building/domain/base_grid.dart';
import 'package:alas_del_reino/features/building/domain/build_authority.dart';
import 'package:alas_del_reino/features/building/domain/build_grid.dart';
import 'package:alas_del_reino/features/building/domain/build_state.dart';
import 'package:alas_del_reino/features/building/domain/pieces.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// Sala de prueba de la colocación v2 (`construccion.md` §3, §4, §6, §10):
/// el anfitrión decide y dos jugadores aplican lo mismo.
class _Room {
  _Room() {
    authority = BuildAuthority(host);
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

  /// Construye [type]; sin [base], funda en [at] con la primera pieza.
  List<Map<String, Object?>> build(String type, double x, double z,
      {int? base,
      Vector3? at,
      double h = 0,
      double yaw = 0,
      bool free = false,
      int? replace,
      List<double>? tilt}) {
    final def = Pieces.of(type)!;
    return ask({
      'k': 'construir',
      'b': ?base,
      if (base == null)
        'fb': {
          'c': buildVecJson(at!),
          'u': buildVecJson(at.normalized()),
        },
      'o': type,
      'x': x,
      'z': z,
      'h': h,
      'g': yaw,
      if (free) 'l': true,
      'n': ?tilt,
      'reemplaza': ?replace,
      'inv': def.cost,
      'cofres': const <String, Object>{},
    });
  }
}

final _here = Vector3(0, 12500, 0);

void main() {
  const c = BuildGrid.cell, l = BuildGrid.level;

  group('Fundar con la primera pieza (§4)', () {
    test('la primera pieza funda la obra y queda en ella', () {
      final r = _Room();
      final out = r.build(Pieces.suelo, c / 2, c / 2, at: _here);
      expect(out.map((e) => e['k']), ['fundada', 'construida']);
      final base = r.host.bases.values.single;
      expect(base.campfire, isNull);
      final p = r.host.pieces.values.single;
      expect(p.base, base.id);
      expect(r.guest.pieces.length, 1);
      expect(r.guest.bases.values.single.name, base.name);
    });

    test('sin zonas (v3 §6): funda pegada a otra obra, hasta 256', () {
      final r = _Room();
      r.build(Pieces.suelo, c / 2, c / 2, at: _here);
      final near = _here + Vector3(9, 0, 0);
      expect(r.host.foundProblem(near), isNull);
      expect(r.build(Pieces.suelo, c / 2, c / 2, at: near), hasLength(2));
      expect(r.host.bases, hasLength(2));
      expect(BaseRules.maxBases, 256);
    });
  });

  group('Colocar (§3)', () {
    test('con grilla: dos piezas no comparten lugar; arriba sí', () {
      final r = _Room();
      r.build(Pieces.pared, c / 2, 0, at: _here);
      final b = r.host.bases.values.single.id;
      expect(r.build(Pieces.pared, c / 2, 0, base: b), isEmpty);
      expect(r.build(Pieces.pared, c / 2, 0, base: b, h: l), hasLength(1));
      final top = r.host.pieces.values.firstWhere((p) => p.h > 0.1);
      expect(top.level, 1);
      expect(top.slot, isNot(r.host.pieces.values.first.slot));
    });

    test('libre: se enciman, pero no dos iguales en el mismo punto', () {
      final r = _Room();
      r.build(Pieces.pared, c / 2, 0, at: _here);
      final b = r.host.bases.values.single.id;
      // Encimada a la de la grilla (a 0,1 u), vale.
      expect(r.build(Pieces.pared, 0.3, 0.1, base: b, free: true),
          hasLength(1));
      expect(r.build(Pieces.pared, 0.31, 0.1, base: b, free: true), isEmpty);
      final free = r.host.pieces.values.where((p) => p.free).single;
      expect(free.slot, isNull);
      expect(free.x, closeTo(0.3, 1e-9), reason: 'no se vuelve a encajar');
    });

    test('sin reglas de soporte: una pared flotando vale', () {
      final r = _Room();
      r.build(Pieces.suelo, c / 2, c / 2, at: _here);
      final b = r.host.bases.values.single.id;
      expect(r.build(Pieces.pared, 1.0, 0, base: b, h: 3 * l), hasLength(1));
    });
  });

  group('Escaleras se colocan (§7.1)', () {
    BuildAim aim(double x, double h, double z, double nx, double ny,
            double nz, {bool ground = false}) =>
        (x: x, h: h, z: z, nx: nx, ny: ny, nz: nz, ground: ground);
    final stair = Pieces.of(Pieces.escalera)!;
    double flat(double x, double z) => 0;

    test('en el suelo, sobre un suelo y en el piso de arriba', () {
      final r = _Room();
      r.build(Pieces.suelo, c / 2, c / 2, at: _here);
      final b = r.host.bases.values.single.id;
      // Sobre un suelo del nivel 0 (antes: «Ya hay algo aquí»).
      expect(r.build(Pieces.escalera, c / 2, c / 2, base: b), hasLength(1));
      // En el terreno, al lado.
      expect(r.build(Pieces.escalera, 1.5 * c, c / 2, base: b), hasLength(1));
      // Arriba: sobre un piso del nivel 1.
      r.build(Pieces.suelo, 2.5 * c, c / 2, base: b, h: l);
      expect(r.build(Pieces.escalera, 2.5 * c, c / 2, base: b, h: l),
          hasLength(1));
      // Un suelo debajo de una escalera ya puesta también entra.
      expect(r.build(Pieces.suelo, 1.5 * c, c / 2, base: b), hasLength(1));
    });

    test('no con un bloque, ni dos escaleras en la misma celda', () {
      final r = _Room();
      r.build(Pieces.bloquePiedra, c / 2, c / 2, at: _here);
      final b = r.host.bases.values.single.id;
      expect(r.build(Pieces.escalera, c / 2, c / 2, base: b), isEmpty);
      expect(r.build(Pieces.escalera, 1.5 * c, c / 2, base: b), hasLength(1));
      expect(r.build(Pieces.escaleraSillar, 1.5 * c, c / 2, base: b),
          isEmpty);
      expect(r.build(Pieces.medioMadera, 1.5 * c, c / 2, base: b), isEmpty);
      // Encima del bloque, en el nivel 1, sí.
      expect(r.build(Pieces.escalera, c / 2, c / 2, base: b, h: l),
          hasLength(1));
    });

    test('el martillo: mirando un suelo, una pared o el piso de arriba', () {
      // La tapa de un suelo del nivel 0: la escalera va en su celda.
      var p = BuildGrid.place(stair, aim(0.3, 0.05, 0.3, 0, 1, 0), 0,
          grid: true, groundAt: flat);
      expect((p.x, p.z, p.level), (c / 2, c / 2, 0));
      // La cara de una pared (borde z = 0, mirando a −z): la celda de
      // este lado, contra la pared.
      p = BuildGrid.place(stair, aim(0.3, 0.4, -0.03, 0, 0, -1), math.pi,
          grid: true, groundAt: flat);
      expect((p.x, p.z, p.level), (c / 2, -c / 2, 0));
      // La tapa de un piso alto: nivel 1.
      p = BuildGrid.place(stair, aim(0.3, l + 0.05, 0.3, 0, 1, 0), 0,
          grid: true, groundAt: flat);
      expect(p.level, 1);
      expect(p.h, closeTo(l, 1e-9));
    });
  });

  group('Caminos (§6)', () {
    test('otro material en el mismo lugar lo reemplaza y devuelve', () {
      final r = _Room();
      r.build(Pieces.caminoTierra, c / 2, c / 2, at: _here, tilt: [0.1, 0]);
      final b = r.host.bases.values.single.id;
      final old = r.host.pieces.values.single;
      expect(old.tilt!.$1, closeTo(0.1, 1e-9));
      // El mismo material no se repite.
      expect(r.build(Pieces.caminoTierra, c / 2, c / 2, base: b), isEmpty);
      final out = r.build(Pieces.caminoGrava, c / 2, c / 2,
          base: b, replace: old.id);
      expect(out.map((e) => e['k']), ['desarmada', 'construida']);
      expect(r.host.pieces.values.single.type, Pieces.caminoGrava);
      expect(r.guest.pieces.values.single.type, Pieces.caminoGrava);
    });
  });

  group('Guardado y coop (§10)', () {
    test('nivel, modo libre e inclinación sobreviven al JSON', () {
      final r = _Room();
      r.build(Pieces.caminoTierra, c / 2, c / 2, at: _here, tilt: [0.05, -0.1]);
      final b = r.host.bases.values.single.id;
      r.build(Pieces.pared, 0.33, 0.07, base: b, h: 0.5, free: true);
      r.build(Pieces.pared, c / 2, 0, base: b, h: l);
      final copy = BuildState()..loadJson(r.host.toJson());
      for (final p in r.host.pieces.values) {
        final q = copy.pieces[p.id]!;
        expect(q.free, p.free);
        expect(q.h, p.h);
        expect(q.slot, p.slot);
        expect(q.tilt, p.tilt);
      }
    });

    test('las piezas de v1 (sin l ni n) quedan con grilla en el nivel 0', () {
      final p = PieceRecord.fromJson({
        'i': 1,
        'b': 1,
        'o': Pieces.pared,
        'x': 0.2,
        'z': 0.0,
        'h': 0.13,
        'g': 0.0,
        'j': '1',
        't': 0.0,
      })!;
      expect(p.free, isFalse);
      expect(p.tilt, isNull);
      expect(p.level, 0);
      expect(p.slot, 'e:0:0:0:0');
    });

    test('deshacer un desarmar devuelve la pieza con su nivel y modo', () {
      final r = _Room();
      r.build(Pieces.suelo, c / 2, c / 2, at: _here);
      final b = r.host.bases.values.single.id;
      r.build(Pieces.pared, 0.3, 0.1, base: b, h: 0.6, free: true);
      final p = r.host.pieces.values.firstWhere((p) => p.free);
      r.ask({'k': 'desarmar', 'i': p.id});
      expect(r.host.pieces.containsKey(p.id), isFalse);
      final e = r.host.undoTarget()!.entry;
      r.ask({
        'k': 'deshacer',
        'e': e.id,
        'inv': p.def.cost,
        'cofres': const <String, Object>{},
      });
      final back = r.host.pieces.values.firstWhere((q) => q.type == p.type);
      expect(back.free, isTrue);
      expect(back.h, closeTo(0.6, 1e-9));
    });
  });
}
