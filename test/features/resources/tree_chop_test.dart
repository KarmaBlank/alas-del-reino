import 'dart:convert';
import 'dart:math' as math;

import 'package:alas_del_reino/features/resources/domain/chopping.dart';
import 'package:alas_del_reino/features/resources/domain/resource_nodes.dart';
import 'package:alas_del_reino/features/resources/domain/tree_chop.dart';
import 'package:alas_del_reino/features/resources/domain/world_authority.dart';
import 'package:alas_del_reino/features/resources/domain/world_changes.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// Cortar alrededor (`golpes_reales.md` §2).
void main() {
  ResourceNode tree(double radius, [int id = 9]) => ResourceNode(
        id: id,
        kind: NodeKind.tree,
        base: Vector3(0, 100, 0),
        up: Vector3(0, 1, 0),
        height: 3,
        trunkRadius: radius,
      );

  /// Pega a un árbol de [radius] por los lados que da [angle] hasta que
  /// cae; devuelve los golpes, el mundo del anfitrión y el del invitado.
  ({int hits, WorldChanges host, WorldChanges guest}) fell(
      double radius, double Function(int i) angle,
      {double damage = 1, int id = 9}) {
    final host = WorldChanges(), guest = WorldChanges();
    final a = WorldAuthority(host);
    final n = tree(radius, id);
    var i = 0;
    while (host.felled.isEmpty && i < 30) {
      final req = {
        'k': 'golpe',
        'n': id,
        'a': angle(i),
        'd': damage,
        'y': 0.2,
        'node': nodeJson(n),
        'j': 'yo',
      };
      for (final c in a.handle(req, i.toDouble())) {
        // Lo que viaja: ida y vuelta por el mensaje.
        final sent = (jsonDecode(jsonEncode(c)) as Map).cast<String, Object?>();
        host.apply(c, me: 'yo');
        guest.apply(sent, me: 'ana');
      }
      i++;
    }
    return (hits: i, host: host, guest: guest);
  }

  test('de un lado o dando la vuelta cuesta lo de siempre: 4 a 8 golpes', () {
    for (final r in [0.05, 0.1, 0.15, 0.22, 0.3]) {
      final need = ChopTuning.hitsToFell(r);
      expect(need, inInclusiveRange(4, 8));
      expect(fell(r, (_) => 1.0).hits, need);
      expect(fell(r, (i) => i * 2 * math.pi / need).hits, need);
      expect(fell(r, (i) => i * 2.4).hits, need);
      // Un hacha mejor, los que daba el daño: ⌈need / 1,6⌉.
      expect(fell(r, (i) => i * 2.4, damage: 1.6).hits, (need / 1.6).ceil());
    }
  });

  test('cae hacia el lado más cortado, igual en todas las PCs', () {
    for (var id = 1; id < 30; id++) {
      final cut = id * 0.7;
      final w = fell(0.15, (i) => cut + (i.isEven ? 0.2 : -0.2), id: id);
      final up = Vector3(0, 1, 0);
      final f = w.host.logs.values.single.fall!;
      expect(f.dot(dirAt(up, cut)), greaterThan(math.cos(13 * math.pi / 180)));
      expect(w.guest.logs.values.single.fall!.distanceTo(f), lessThan(1e-6));
    }
    // Cuatro golpes al este y dos al oeste: al este.
    final w = fell(0.15, (i) => i < 4 ? 0 : math.pi);
    expect(w.hits, 6);
    expect(w.host.logs.values.single.fall!.dot(dirAt(Vector3(0, 1, 0), 0)),
        greaterThan(0.95));
  });

  test('un golpe ahonda su sector y algo los vecinos, no el otro lado', () {
    final h = TreeHits()..hit(0, 1, 0, height: 0.2);
    final c = h.active!;
    expect(c.load[0], 1);
    expect(c.load[1], inExclusiveRange(0.3, 1));
    expect(c.load[15], closeTo(c.load[1], 1e-9));
    expect(c.load[2], inExclusiveRange(0, c.load[1]));
    expect(c.load[8], 0);
    final before = c.depthAt(0, 6);
    h.hit(math.pi, 1, 1, height: 0.2);
    expect(c.depthAt(0, 6), before);
    expect(c.depthAt(math.pi, 6), closeTo(before, 1e-9));
    h.hit(0, 1, 2, height: 0.2);
    expect(c.depthAt(0, 6), greaterThan(before));
    // Lleno: hondura entera, y nunca más.
    for (var i = 0; i < 9; i++) {
      h.hit(0, 1, 3, height: 0.2);
    }
    expect(c.depthAt(0, 6), 1);
  });

  test('a otra altura no borra nada; cerca ensancha; tope de 4 grietas', () {
    final h = TreeHits()
      ..hit(0, 1, 0, height: 0.1)
      ..hit(0, 1, 1, height: 0.2);
    expect(h.cuts, hasLength(1));
    expect(h.bites(6, 0.2).map((b) => b.height), [0.1, 0.2]);
    h.hit(2, 1, 2, height: 0.35);
    expect(h.cuts, hasLength(2));
    expect(h.cuts.first.damage, 2);
    expect(h.bites(6, 0.2), hasLength(3));
    expect(h.bites(6, 0.2).last.angle, 2);
    // Con las cuatro abiertas, otra altura va a la más cercana.
    final full = TreeHits();
    for (final y in [0.05, 0.19, 0.33, 0.47]) {
      full.hit(0, 1, 0, height: y);
    }
    expect(full.cuts, hasLength(ChopAround.maxCuts));
    full.hit(0, 1, 1, height: 0.9);
    expect(full.cuts, hasLength(ChopAround.maxCuts));
    expect(full.active!.height, 0.47);
  });

  test('sin golpes 60 s se cierran todas las grietas', () {
    final h = TreeHits()
      ..hit(0, 1, 0, height: 0.1)
      ..hit(0, 1, 1, height: 0.4)
      ..hit(1, 1, 2 + ChopTuning.notchHeal, height: 0.3);
    expect(h.cuts, hasLength(1));
    expect(h.damage, 1);
    expect(h.height, 0.3);
  });

  test('se guarda y vuelve igual', () {
    final h = TreeHits();
    for (var i = 0; i < 7; i++) {
      h.hit(i * 1.3, 1 + i * 0.1, i.toDouble(), height: 0.05 + 0.07 * i);
    }
    h.hit(1, 1, 8);
    final b = TreeHits.fromJson(
        (jsonDecode(jsonEncode(h.toJson())) as Map).cast<String, Object?>());
    expect(b.bites(8, 0.2), h.bites(8, 0.2));
    expect(b.damage, closeTo(h.damage, 1e-9));
    expect(b.side, closeTo(h.side, 1e-9));
    expect(b.lastHit, h.lastHit);
  });

  test('un guardado viejo se lee: su muesca, con su daño y sus lados', () {
    final h = TreeHits.fromJson(
        {'d': 3.0, 'l': [0.1, 0.2, 0.3], 't': 50.0, 'y': 0.25});
    expect(h.damage, 3);
    expect(h.cuts.single.height, 0.25);
    expect(h.side, closeTo(0.2, 1e-9));
    expect(h.bites(6, 0.2), isNotEmpty);
    expect(h.active!.left(6), closeTo(0.5, 1e-9));
    // Sin altura (más viejo todavía), a la de siempre.
    final older = TreeHits.fromJson({'d': 2.0, 'l': [1.0, 1.0], 't': 0});
    expect(older.bites(6, 0.2).single.height, 0.2);
    // Y la versión vieja lee lo nuevo.
    final back = HitState.fromJson(h.toJson());
    expect(back.damage, 3);
    expect(back.height, 0.25);
    // Vacío o roto: sin golpes.
    expect(TreeHits.fromJson({}).cuts, isEmpty);
    expect(TreeHits.fromJson({'g': [[], 'x', [1]]}).cuts, isEmpty);
  });
}
