import 'dart:math' as math;

import 'package:alas_del_reino/features/building/data/piece_records.dart';
import 'package:alas_del_reino/features/building/domain/build_authority.dart';
import 'package:alas_del_reino/features/building/domain/build_grid.dart';
import 'package:alas_del_reino/features/building/domain/build_state.dart';
import 'package:alas_del_reino/features/building/domain/pieces.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// Apilar sobre lo construido (`construccion.md` §7.4): el rayo del
/// martillo toca las piezas y el bloque cae del lado de la cara que mira.
class _Room {
  _Room() {
    authority = BuildAuthority(host, campfireAt: (_) => null);
  }

  final BuildState host = BuildState();
  late final BuildAuthority authority;

  List<Map<String, Object?>> build(String type, double x, double z,
      {int? base, Vector3? at, double h = 0, double yaw = 0}) {
    final out = authority.handle({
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
      'inv': Pieces.of(type)!.cost,
      'cofres': const <String, Object>{},
      'j': '1',
    }, 100);
    for (final c in out) {
      host.apply(c, me: '1');
    }
    return out;
  }
}

// Lejos de los ejes, a radio 12 500: donde la cuenta en 32 bits duele.
final _here = Vector3(4000, 11000, 5000).normalized() * 12500.0;

void main() {
  const c = BuildGrid.cell, l = BuildGrid.level;
  final block = Pieces.of(Pieces.bloquePiedra)!;

  /// Lo que hace el martillo (`build_hammer.dart`): el rayo de [eye] a
  /// [target] (locales de la base) contra las piezas y dónde cae el bloque.
  ({PieceRecord piece, Vector3 normal, Placement place}) aim(
      _Room r, int base, (double, double, double) eye,
      (double, double, double) target) {
    final b = r.host.bases[base]!;
    final f = b.frame;
    final e = f.toWorld(eye.$1, eye.$3, eye.$2);
    final dir = (f.toWorld(target.$1, target.$3, target.$2) - e)..normalize();
    PieceRecord? hit;
    Vector3? n;
    var best = 4.0;
    for (final p in r.host.piecesOf(base)) {
      final h = PieceRecords.rayHit(b, p, e, dir, best);
      if (h != null) (best, n, hit) = (h.$1, h.$2, p);
    }
    expect(hit, isNotNull, reason: 'el rayo no tocó ninguna pieza');
    final at = f.toLocal(e + dir * best);
    final aimed = (
      x: at.x,
      h: at.h,
      z: at.z,
      nx: n!.dot(f.east),
      ny: n.dot(f.up),
      nz: n.dot(f.north),
      ground: false,
    );
    var place = BuildGrid.place(block, aimed, 0,
        grid: true, groundAt: (_, _) => 0);
    place = r.host.freeAbove(base, block, place);
    return (piece: hit!, normal: n, place: place);
  }

  test('mirando la cara de arriba de un suelo, el bloque va apoyado en él',
      () {
    final r = _Room();
    r.build(Pieces.suelo, c / 2, c / 2, at: _here);
    final b = r.host.bases.values.single;
    final floor = r.host.pieces.values.single;
    // De pie al lado, los ojos a 1,6 u, mirando el centro del piso.
    final a = aim(r, b.id, (c / 2 - 1.3, 1.6, c / 2 - 0.4), (c / 2, 0, c / 2));
    expect(a.piece.id, floor.id);
    expect(a.normal.dot(b.frame.up), greaterThan(0.99),
        reason: 'toca la cara de arriba');
    // En la celda del piso y su nivel: apoyado, no un nivel más arriba.
    expect(a.place.x, closeTo(c / 2, 1e-9));
    expect(a.place.z, closeTo(c / 2, 1e-9));
    expect(a.place.level, 0);
    expect(a.place.h, closeTo(floor.h, 1e-9));
    expect(
        r.host.placementProblem(
            b.id, block.id, a.place.x, a.place.z, a.place.yaw,
            h: a.place.h),
        isNull);
    expect(r.build(block.id, a.place.x, a.place.z, base: b.id, h: a.place.h),
        hasLength(1));
    // Un segundo bloque en esa celda y nivel, no.
    expect(r.build(block.id, c / 2, c / 2, base: b.id), isEmpty);
    // Un suelo donde ya hay un bloque, sí (queda debajo).
    expect(r.build(Pieces.suelo, 1.5 * c, c / 2, base: b.id), hasLength(1));
    expect(r.build(block.id, 1.5 * c, c / 2, base: b.id), hasLength(1));
  });

  test('sobre un bloque, el de encima; contra una pared, la celda de acá',
      () {
    final r = _Room();
    r.build(Pieces.bloquePiedra, c / 2, c / 2, at: _here);
    final b = r.host.bases.values.single;
    final top =
        aim(r, b.id, (c / 2 - 1.3, 1.9, c / 2 - 0.4), (c / 2, l, c / 2));
    expect(top.normal.dot(b.frame.up), greaterThan(0.99));
    expect(top.place.level, 1);
    expect(top.place.h, closeTo(l, 1e-9));
    expect(top.place.x, closeTo(c / 2, 1e-9));

    // Una pared en el borde x = c de la fila j = 1, mirada desde x < c.
    expect(r.build(Pieces.pared, c, 1.5 * c, base: b.id, yaw: math.pi / 2),
        hasLength(1));
    final wall = aim(r, b.id, (c / 2 - 1.2, 0.5, 1.5 * c), (c, 0.4, 1.5 * c));
    expect(wall.piece.type, Pieces.pared);
    expect(wall.normal.dot(b.frame.east), lessThan(-0.99));
    expect(wall.place.x, closeTo(c / 2, 1e-9));
    expect(wall.place.z, closeTo(1.5 * c, 1e-9));
    expect(wall.place.level, 0);
  });

  test('el rayo al cielo no toca nada', () {
    final r = _Room();
    r.build(Pieces.suelo, c / 2, c / 2, at: _here);
    final b = r.host.bases.values.single;
    final f = b.frame;
    final e = f.toWorld(c / 2 - 1.3, c / 2 - 0.4, 1.6);
    final up = (f.up + f.east * 0.3)..normalize();
    for (final p in r.host.piecesOf(b.id)) {
      expect(PieceRecords.rayHit(b, p, e, up, 4), isNull);
    }
  });
}
