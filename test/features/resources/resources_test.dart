import 'dart:math' as math;

import 'package:alas_del_reino/features/inventory/domain/item_catalog.dart';
import 'package:alas_del_reino/features/resources/domain/chopping.dart';
import 'package:alas_del_reino/features/resources/domain/falling_log.dart';
import 'package:alas_del_reino/features/resources/domain/resource_nodes.dart';
import 'package:alas_del_reino/features/resources/domain/world_authority.dart';
import 'package:alas_del_reino/features/resources/domain/world_changes.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

const _r = 100.0;

ResourceNode _tree({double radius = 0.1, int id = 77}) => ResourceNode(
      id: id,
      kind: NodeKind.tree,
      base: Vector3(0, _r, 0),
      up: Vector3(0, 1, 0),
      height: 3,
      trunkRadius: radius,
    );

/// Juega un pedido como lo haría el anfitrión: decide y aplica.
Map<String, int> _play(WorldAuthority a, Map<String, Object?> req, double t,
    {String me = 'yo'}) {
  final gained = <String, int>{};
  for (final c in a.handle({...req, 'j': me}, t)) {
    a.world.apply(c, me: me).forEach((k, v) => gained[k] = (gained[k] ?? 0) + v);
  }
  return gained;
}

Map<String, Object?> _hit(ResourceNode n, double angle) =>
    {'k': 'golpe', 'n': n.id, 'a': angle, 'd': 1.0, 'node': nodeJson(n)};

class _Sphere implements LogGround {
  @override
  double surfaceRadius(Vector3 unitDirection) => _r;
  @override
  Vector3? obstaclePush(Vector3 position, double radius) => null;
}

void main() {
  group('Tala (recursos.md §5)', () {
    test('golpes por grosor: 4 a 8 (§5.10)', () {
      expect(ChopTuning.hitsToFell(0.05), 4);
      expect(ChopTuning.hitsToFell(0.1), 5);
      expect(ChopTuning.hitsToFell(0.15), 6);
      expect(ChopTuning.hitsToFell(0.22), 8);
      expect(ChopTuning.hitsToFell(0.3), 8);
    });

    test('cae al lado opuesto de la muesca y deja tocón y sueltos', () {
      final w = WorldChanges();
      final a = WorldAuthority(w);
      final tree = _tree();
      final need = ChopTuning.hitsToFell(0.1);
      for (var i = 0; i < need - 1; i++) {
        _play(a, _hit(tree, 0), i.toDouble());
      }
      expect(w.felled, isEmpty);
      _play(a, _hit(tree, 0), 10);
      expect(w.felled.containsKey(tree.id), isTrue);
      expect(w.presenceOf(tree.id, 11).show, NodeShow.stump);
      final log = w.logs.values.single;
      final notch = dirAt(tree.up, 0);
      expect(log.fall!.dot(notch), lessThan(-0.9));
      expect(w.drops.values.map((d) => d.item),
          containsAll([Items.hoja, Items.palo]));
    });

    // §5.11.4: picado bajo el pie, el árbol cae como talado (tronco y
    // sueltos de la copa) y su tocón, que colgaría sobre el hoyo, se rompe
    // con lo suyo.
    test('socavado: cae hacia donde se pide, suelta todo y no deja tocón', () {
      final w = WorldChanges();
      final a = WorldAuthority(w);
      final tree = _tree();
      final away = Vector3(0, 0, 1);
      _play(a, {'k': 'socavado', 'n': tree.id, 'node': nodeJson(tree),
          'fd': vecJson(away)}, 5);
      expect(w.felled[tree.id]!.stumpBroken, isTrue);
      expect(w.logs.values.single.fall!.dot(away), greaterThan(0.99));
      expect(w.drops.values.map((d) => d.item),
          containsAll([Items.hoja, Items.palo, Items.madera]));
      // Otra vez (el invitado y el anfitrión lo piden a la vez): nada.
      final before = w.drops.length;
      _play(a, {'k': 'socavado', 'n': tree.id, 'node': nodeJson(tree)}, 6);
      expect(w.drops.length, before);
      expect(w.logs.length, 1);
    });

    test('la muesca se cierra si nadie golpea en 60 s', () {
      final w = WorldChanges();
      final a = WorldAuthority(w);
      final tree = _tree();
      for (var i = 0; i < 4; i++) {
        _play(a, _hit(tree, 0), i.toDouble());
      }
      expect(w.hits[tree.id]!.damage, 4);
      _play(a, _hit(tree, 0), 100);
      expect(w.hits[tree.id]!.damage, 1);
    });

    test('rebrota a los 2 días y crece al 3.º; el tocón roto no vuelve', () {
      final w = WorldChanges();
      final a = WorldAuthority(w);
      final tree = _tree(radius: 0.05);
      for (var i = 0; i < 5; i++) {
        _play(a, _hit(tree, 1), 0);
      }
      const day = ChopTuning.day;
      expect(w.presenceOf(tree.id, day).show, NodeShow.stump);
      final g = w.presenceOf(tree.id, 2.5 * day);
      expect(g.show, NodeShow.growing);
      expect(g.growth, closeTo(0.525, 0.01));
      expect(w.presenceOf(tree.id, 3 * day + 1).show, NodeShow.present);

      final w2 = WorldChanges();
      final a2 = WorldAuthority(w2);
      for (var i = 0; i < 5; i++) {
        _play(a2, _hit(tree, 1), 0);
      }
      final drops = w2.drops.length;
      for (var i = 0; i < ChopTuning.stumpHits; i++) {
        _play(a2, _hit(tree, 1), 1);
      }
      expect(w2.felled[tree.id]!.stumpBroken, isTrue);
      expect(w2.drops.length, greaterThan(drops));
      expect(w2.presenceOf(tree.id, 10 * day).show, NodeShow.gone);
    });

    test('los cortos salen donde está el tronco caído, no en el tocón', () {
      final w = WorldChanges();
      final a = WorldAuthority(w);
      final tree = _tree(radius: 0.05);
      for (var i = 0; i < 5; i++) {
        _play(a, _hit(tree, 0), 0);
      }
      final log = w.logs.values.single;
      // El registro sigue con la pose de pie (no llegó «tronco»); quien
      // lo parte lo ve acostado en otro lado.
      final lying = log.center + Vector3(3, 0, 1);
      final side = log.axis.cross(Vector3(1, 0, 0)).length2 > 0.01
          ? log.axis.cross(Vector3(1, 0, 0)).normalized()
          : Vector3(0, 0, 1);
      for (var i = 0; i < ChopTuning.splitHits; i++) {
        _play(a, {
          'k': 'golpeTronco', 'l': log.id, 'a': 0, 'd': 1.0,
          'c': vecJson(lying), 'x': vecJson(side),
        }, 1);
      }
      final shorts = w.logs.values.toList();
      expect(shorts.length, greaterThanOrEqualTo(2));
      for (final s in shorts) {
        // Acostados como el tronco caído y repartidos a lo largo de él.
        expect(s.axis.normalized().dot(side).abs(), closeTo(1, 1e-6));
        expect((s.center - lying).cross(side).length, lessThan(1e-6));
        expect(s.center.distanceTo(lying), lessThanOrEqualTo(log.length / 2));
      }
      expect(shorts.first.center.distanceTo(shorts.last.center), greaterThan(0.1));
    });

    test('el tronco se parte en cortos y los cortos en madera', () {
      final w = WorldChanges();
      final a = WorldAuthority(w);
      final tree = _tree(radius: 0.05);
      for (var i = 0; i < 5; i++) {
        _play(a, _hit(tree, 0), 0);
      }
      final log = w.logs.values.single;
      for (var i = 0; i < ChopTuning.splitHits; i++) {
        _play(a, {'k': 'golpeTronco', 'l': log.id, 'a': 0, 'd': 1.0}, 1);
      }
      final shorts = w.logs.values.toList();
      expect(shorts.length, greaterThanOrEqualTo(2));
      expect(shorts.every((l) => l.short), isTrue);
      final woodBefore = w.drops.values
          .where((d) => d.item == Items.madera)
          .fold(0, (s, d) => s + d.count);
      for (var i = 0; i < ChopTuning.logHits; i++) {
        _play(a, {'k': 'golpeTronco', 'l': shorts.first.id, 'a': 0, 'd': 1.0},
            2);
      }
      final wood = w.drops.values
          .where((d) => d.item == Items.madera)
          .fold(0, (s, d) => s + d.count);
      expect(wood - woodBefore, inInclusiveRange(4, 6));
    });

    test('el primero que toma gana; vuelve al día', () {
      final w = WorldChanges();
      final a = WorldAuthority(w);
      final pebble = ResourceNode(
        id: 5,
        kind: NodeKind.branch,
        base: Vector3.zero(),
        up: Vector3(0, 1, 0),
      );
      final req = {'k': 'tomar', 'n': 5, 'node': nodeJson(pebble)};
      expect(_play(a, req, 0, me: 'ana'), {Items.palo: 1});
      expect(_play(a, req, 0, me: 'yo'), isEmpty);
      expect(w.presenceOf(5, 10).show, NodeShow.gone);
      expect(w.presenceOf(5, ChopTuning.day + 1).show, NodeShow.present);
    });

    test('recoger un suelto: solo uno lo recibe', () {
      final w = WorldChanges();
      final a = WorldAuthority(w);
      _play(a, {'k': 'soltar', 'o': Items.piedra, 'c': 3, 'p': [0, 0, 0]}, 0);
      final id = w.drops.keys.single;
      expect(_play(a, {'k': 'recoger', 'i': id}, 0, me: 'yo'),
          {Items.piedra: 3});
      expect(_play(a, {'k': 'recoger', 'i': id}, 0, me: 'ana'), isEmpty);
    });

    test('colocar respeta la distancia y desarmar devuelve la pieza', () {
      final w = WorldChanges();
      final a = WorldAuthority(w);
      Map<String, Object?> place(double x) => {
            'k': 'colocar',
            'o': Items.fogata,
            'p': [x, _r, 0],
            'u': [0, 1, 0],
            'g': 0.0,
          };
      _play(a, place(0), 0);
      _play(a, place(0.3), 0);
      expect(w.placed.length, 1);
      _play(a, place(3), 0);
      expect(w.placed.length, 2);
      final id = w.placed.keys.first;
      expect(_play(a, {'k': 'desarmar', 'i': id}, 0), {Items.fogata: 1});
    });

    test('guardar y cargar da el mismo estado; un invitado llega igual', () {
      final w = WorldChanges();
      final a = WorldAuthority(w);
      final guest = WorldChanges();
      final tree = _tree(radius: 0.05);
      for (var i = 0; i < 5; i++) {
        for (final c in a.handle({..._hit(tree, 0), 'j': 'yo'}, 3)) {
          w.apply(c, me: 'yo');
          guest.apply(c, me: 'ana');
        }
      }
      final back = WorldChanges()..loadJson(w.toJson(4));
      for (final x in [w, guest, back]) {
        expect(x.presenceOf(tree.id, 5).show, NodeShow.stump);
        expect(x.logs.length, 1);
        expect(x.drops.length, w.drops.length);
      }
      expect(back.nextId, w.nextId);
    });

    test('tope de 200 sueltos: los viejos se juntan, no se pierden', () {
      final w = WorldChanges();
      for (var i = 1; i <= 205; i++) {
        w.apply({
          'k': 'suelto',
          'i': i,
          'o': Items.piedra,
          'c': 1,
          'p': [i * 0.1, 0, 0],
        });
      }
      expect(w.drops.length, 200);
      expect(w.drops.values.fold(0, (s, d) => s + d.count), 205);
    });
  });

  group('Física del tronco (§5.4)', () {
    FallingLog fresh() => FallingLog.standing(
          pivot: Vector3(0, _r + 0.12, 0),
          up: Vector3(0, 1, 0),
          fall: Vector3(1, 0, 0),
          length: 2.8,
          radius: 0.1,
        );

    test('cae hacia el lado pedido, toca el suelo y se duerme', () {
      final log = fresh();
      final g = _Sphere();
      var t = 0.0;
      while (!log.asleep && t < 30) {
        log.step(1 / 120, g);
        t += 1 / 120;
      }
      expect(log.asleep, isTrue);
      expect(log.center.x, greaterThan(0.8));
      expect(log.axis.y.abs(), lessThan(0.3));
      expect(log.center.length - _r, closeTo(0.1, 0.1));
    });

    test('a paso fijo da lo mismo sin importar los FPS', () {
      // Lo que cambia con los FPS es cuántos pasos se dan por cuadro, no
      // el tamaño del paso: el resultado es idéntico.
      FallingLog run(int perFrame) {
        final log = fresh();
        final g = _Sphere();
        for (var frame = 0; frame < 3600 ~/ perFrame; frame++) {
          for (var i = 0; i < perFrame; i++) {
            log.step(1 / 120, g);
          }
        }
        return log;
      }

      final a = run(1), b = run(4);
      expect(a.center.distanceTo(b.center), lessThan(1e-9));
      expect(math.max(a.center.x, b.center.x), greaterThan(0.5));
    });

    test('no se duerme de punta: termina de caer (§5.10)', () {
      // Apoyado sobre una punta, casi de pie y quieto.
      final axis = Vector3(0.05, 1, 0)..normalize();
      final log = FallingLog.lying(
        center: Vector3(0, _r + 0.1, 0) + axis * 1.0,
        axis: axis,
        length: 2.0,
        radius: 0.1,
      );
      expect(FallingLog.tooSteep(log.center, log.axis), isTrue);
      final g = _Sphere();
      var t = 0.0;
      while (!log.asleep && t < 40) {
        log.step(1 / 120, g);
        t += 1 / 120;
      }
      expect(log.asleep, isTrue);
      expect(FallingLog.tooSteep(log.center, log.axis), isFalse);
    });

    test('un tronco guardado empinado se carga despierto (§5.10)', () {
      Map<String, Object?> saved(Vector3 axis) => {
            'troncos': [
              {
                'l': 7,
                'n': 1,
                'c': [0.0, _r + 1, 0.0],
                'x': [axis.x, axis.y, axis.z],
                'll': 2.0,
                'r': 0.1,
              },
            ],
          };
      final steep = WorldChanges()..loadJson(saved(Vector3(0, 1, 0)));
      expect(steep.logs[7]!.settled, isFalse);
      final flat = WorldChanges()..loadJson(saved(Vector3(1, 0, 0)));
      expect(flat.logs[7]!.settled, isTrue);
    });
  });
}

