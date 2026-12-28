import 'dart:math' as math;

import 'package:alas_del_reino/features/player/domain/traveler_body.dart';
import 'package:alas_del_reino/features/resources/domain/tool_sweep.dart';
import 'package:alas_del_reino/features/resources/domain/drop_fall.dart';
import 'package:alas_del_reino/features/resources/domain/chopping.dart';
import 'package:alas_del_reino/features/resources/domain/drop_magnet.dart';
import 'package:alas_del_reino/features/resources/domain/resource_nodes.dart';
import 'package:alas_del_reino/features/resources/domain/tree_chop.dart';
import 'package:alas_del_reino/features/resources/domain/world_authority.dart';
import 'package:alas_del_reino/features/resources/domain/world_changes.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// Golpe por física y recoger por imán (`recursos.md` §5.13 y §6.2).

const _r = 100.0;
final _up = Vector3(0, 1, 0);

/// El viajero de pie en el suelo (centro sobre los pies).
Vector3 _body([double x = 0, double z = 0]) =>
    Vector3(x, _r + TravelerBody.feetBelowCenter, z);

ToolSweep _sweep({Vector3? look, Vector3? fwd}) {
  final c = _body();
  final eye = c + _up * TravelerBody.eyeAboveCenter();
  return ToolSweep(
    center: c,
    up: _up,
    forward: fwd ?? Vector3(1, 0, 0),
    eye: look == null ? null : eye,
    look: look?.normalized(),
  );
}

void main() {
  group('Barrido de la hoja (§5.13)', () {
    test('pega al tronco que tiene delante, sin depender del aviso', () {
      final h = _sweep().trunk(Vector3(0.5, _r, 0), _up, 0.12, 3);
      expect(h, isNotNull);
      expect(h!.height, closeTo(TravelerBody.chopHeight, 1e-6));
    });

    test('no llega a un tronco lejos ni a uno detrás', () {
      expect(_sweep().trunk(Vector3(1.2, _r, 0), _up, 0.12, 3), isNull);
      expect(_sweep().trunk(Vector3(-0.5, _r, 0), _up, 0.12, 3), isNull);
    });

    test('alcanza de costado dentro del arco de 75°', () {
      final a60 = 60 * math.pi / 180, a95 = 95 * math.pi / 180;
      Vector3 at(double a) => Vector3(0.5 * math.cos(a), _r, 0.5 * math.sin(a));
      expect(_sweep().trunk(at(a60), _up, 0.1, 3), isNotNull);
      expect(_sweep().trunk(at(a95), _up, 0.1, 3), isNull);
    });

    test('la altura del corte sale de la mira, acotada', () {
      final base = Vector3(0.5, _r, 0);
      // Mirando abajo pega bajo; mirando arriba, alto; nunca fuera del rango.
      final low = _sweep(look: Vector3(1, -0.6, 0)).trunk(base, _up, 0.12, 3)!;
      final high = _sweep(look: Vector3(1, 0.1, 0)).trunk(base, _up, 0.12, 3)!;
      expect(low.height, lessThan(high.height));
      expect(low.height, greaterThanOrEqualTo(ToolSweep.minHeight - 1e-9));
      expect(high.height, lessThanOrEqualTo(ToolSweep.maxHeight + 1e-9));
      final sky = _sweep(look: Vector3(1, 3, 0)).trunk(base, _up, 0.12, 3)!;
      expect(sky.height, closeTo(ToolSweep.maxHeight, 1e-9));
    });

    test('en pendiente: el árbol más abajo se corta más arriba de su base', () {
      final lower = Vector3(0.5, _r - 0.1, 0);
      final h = _sweep().trunk(lower, _up, 0.12, 3)!;
      expect(h.height, closeTo(TravelerBody.chopHeight + 0.1, 1e-4));
    });

    test('arbusto delante y tronco caído a los pies', () {
      expect(_sweep().round(Vector3(0.6, _r, 0.1), 0.25, 0.4), isNotNull);
      expect(_sweep().round(Vector3(0, _r, 1.4), 0.25, 0.4), isNull);
      final log = _sweep().segment(
        Vector3(0.4, _r + 0.1, -1),
        Vector3(0.4, _r + 0.1, 1),
        0.1,
      );
      expect(log, isNotNull);
      expect(log!.off, 0);
    });

    test('gana lo más centrado del arco', () {
      final s = _sweep();
      final center = s.trunk(Vector3(0.6, _r, 0.05), _up, 0.1, 3)!;
      final side = s.trunk(Vector3(0.3, _r, 0.35), _up, 0.1, 3)!;
      expect(center.off, lessThan(side.off));
    });
  });

  group('Imán de los sueltos (§6.2)', () {
    test('pasar por encima lo recoge aunque esté a los pies', () {
      final c = _body();
      final onGround = Vector3(0.05, _r + DropFall.radius, 0);
      expect(DropMagnet.picks(DropMagnet.distance(onGround, c, _up)), isTrue);
    });

    test('medio enterrado o en pendiente bajo los pies también', () {
      final c = _body();
      final buried = Vector3(0.1, _r - 0.06, 0.1);
      expect(DropMagnet.picks(DropMagnet.distance(buried, c, _up)), isTrue);
    });

    test('desde donde cayó, no desde donde lo soltó el anfitrión', () {
      // El botín de la copa sale a 2 u de alto: esa cuenta nunca llega.
      final c = _body();
      final released = Vector3(0.1, _r + 2, 0);
      expect(DropMagnet.picks(DropMagnet.distance(released, c, _up)), isFalse);
      final f = DropFall.thrown(released, 7);
      for (var i = 0; i < 120 * 6 && !f.asleep; i++) {
        f.step(1 / 120, (_) => _r);
      }
      expect(f.asleep, isTrue);
      // Parado donde cayó, se recoge.
      final there = f.position + _up * TravelerBody.feetBelowCenter;
      expect(
        DropMagnet.picks(DropMagnet.distance(f.position, there, _up)),
        isTrue,
      );
    });

    test('lo lejano no se recoge pero lo cercano tira', () {
      final c = _body();
      final far = Vector3(0.9, _r, 0);
      final near = Vector3(0.45, _r, 0);
      expect(DropMagnet.pull(DropMagnet.distance(far, c, _up)), 0);
      final d = DropMagnet.distance(near, c, _up);
      expect(DropMagnet.picks(d), isFalse);
      expect(DropMagnet.pull(d), greaterThan(0));
    });
  });

  group('La muesca nace donde pegó el hacha (§5.13)', () {
    final tree = ResourceNode(
      id: 9,
      kind: NodeKind.tree,
      base: Vector3(0, _r, 0),
      up: _up,
      height: 3,
      trunkRadius: 0.1,
    );
    Map<String, Object?> hit(double y) => {
      'k': 'golpe',
      'n': tree.id,
      'a': 0.0,
      'd': 1.0,
      'y': y,
      'node': nodeJson(tree),
      'j': 'yo',
    };

    test('el primer golpe fija la altura; el tocón y el tronco la siguen', () {
      final w = WorldChanges();
      final guest = WorldChanges();
      final a = WorldAuthority(w);
      final need = ChopTuning.hitsToFell(0.1);
      for (var i = 0; i < need; i++) {
        // Los demás pegan cerca (a menos de newNotchGap): la ahondan, la
        // muesca no se mueve.
        for (final c in a.handle(hit(i == 0 ? 0.32 : 0.25), i.toDouble())) {
          w.apply(c, me: 'yo');
          guest.apply(c, me: 'ana');
        }
        if (i == 0) expect(w.hits[tree.id]!.height, closeTo(0.32, 1e-9));
      }
      final back = WorldChanges()..loadJson(w.toJson(need.toDouble()));
      for (final x in [w, guest, back]) {
        expect(x.felled[tree.id]!.cutHeight, closeTo(0.32, 1e-9));
      }
      final log = w.logs.values.single;
      expect(log.length, closeTo(3 - 0.32, 1e-9));
      // El centro del tronco está sobre el corte.
      expect(
        (log.center - tree.base).dot(_up),
        closeTo(0.32 + log.length / 2, 1e-4),
      );
    });

    test('acotada: ni en el suelo ni en la copa', () {
      expect(ChopTuning.cutAt(0, 3), 0.05);
      expect(ChopTuning.cutAt(2, 3), ChopTuning.cutMax);
      expect(ChopTuning.cutAt(2, 0.6), closeTo(0.24, 1e-9));
    });

    test('sin altura (pedido viejo) queda la de siempre', () {
      final w = WorldChanges();
      final a = WorldAuthority(w);
      final req = {...hit(0)}..remove('y');
      for (var i = 0; i < ChopTuning.hitsToFell(0.1); i++) {
        for (final c in a.handle(req, i.toDouble())) {
          w.apply(c, me: 'yo');
        }
      }
      expect(w.felled[tree.id]!.cutHeight, ResourceNode.cutHeight(3));
    });

    test('la muesca curada empieza otra vez donde pegue el nuevo golpe', () {
      final hs = TreeHits()..hit(0, 1, 0, height: 0.3);
      hs.hit(0, 1, 1, height: 0.22);
      expect(hs.height, 0.3);
      hs.hit(0, 1, 1 + ChopTuning.notchHeal + 1, height: 0.12);
      expect(hs.height, 0.12);
      expect(TreeHits.fromJson(hs.toJson()).height, 0.12);
    });

    /// Tala [tree] pegando siempre a [y]; devuelve el mundo.
    WorldChanges fellAt(double y) {
      final w = WorldChanges();
      final a = WorldAuthority(w);
      for (var i = 0; i < ChopTuning.hitsToFell(0.1); i++) {
        for (final c in a.handle(hit(y), i.toDouble())) {
          w.apply(c, me: 'yo');
        }
      }
      return w;
    }

    test('pegar alto deja un tocón alto; bajo, uno bajo', () {
      final high = fellAt(0.45), low = fellAt(0.08);
      expect(high.felled[tree.id]!.cutHeight, closeTo(0.45, 1e-9));
      expect(low.felled[tree.id]!.cutHeight, closeTo(0.08, 1e-9));
      // El tronco caído mide de la muesca hacia arriba.
      final lh = high.logs.values.single, ll = low.logs.values.single;
      expect(ll.length - lh.length, closeTo(0.45 - 0.08, 1e-9));
      expect((lh.center - tree.base).dot(_up) - lh.length / 2,
          closeTo(0.45, 1e-4));
      expect((ll.center - tree.base).dot(_up) - ll.length / 2,
          closeTo(0.08, 1e-4));
    });

    test('pegar claramente a otra altura abre otra grieta y la primera sigue', () {
      final w = WorldChanges();
      final a = WorldAuthority(w);
      final need = ChopTuning.hitsToFell(0.1);
      var t = 0.0;
      void play(double y) {
        for (final c in a.handle(hit(y), t)) {
          w.apply(c, me: 'yo');
        }
        t += 1;
      }

      // Casi talado abajo…
      for (var i = 0; i < need - 1; i++) {
        play(0.1);
      }
      expect(w.hits[tree.id]!.height, closeTo(0.1, 1e-9));
      // …un golpe arriba (lejos) abre otra ahí, no lo voltea.
      play(0.1 + ChopTuning.newNotchGap + 0.1);
      expect(w.felled, isEmpty);
      final h = w.hits[tree.id]!;
      expect(h.height, closeTo(0.32, 1e-9));
      expect(h.damage, 1);
      expect(h.cuts, hasLength(2));
      expect(h.cuts.first.damage, need - 1);
      // La de abajo no se borró: un golpe más ahí y cae.
      play(0.1);
      expect(w.felled[tree.id]!.cutHeight, closeTo(0.1, 1e-9));
    });

    test('mirando desde los ojos: arriba pega alto, abajo al pie', () {
      final base = Vector3(0.4, _r, 0);
      double at(double pitchDeg) {
        final p = pitchDeg * math.pi / 180;
        final s = _sweep(look: Vector3(math.cos(p), math.sin(p), 0));
        return s.trunk(base, _up, 0.1, 3)!.height;
      }

      final up = at(25), level = at(0), down = at(-40);
      expect(up, greaterThan(level));
      expect(level, greaterThan(down));
      // De frente, a la altura de los ojos (dentro del alcance).
      expect(level, closeTo(
          math.min(ToolSweep.maxHeight,
              TravelerBody.feetBelowCenter + TravelerBody.eyeAboveCenter()),
          1e-4));
      expect(down, lessThan(0.15));
      expect(up, ToolSweep.maxHeight);
    });
  });
}
