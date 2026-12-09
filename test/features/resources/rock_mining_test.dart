import 'dart:math' as math;

import 'package:alas_del_reino/features/inventory/domain/item_catalog.dart';
import 'package:alas_del_reino/features/resources/domain/chopping.dart';
import 'package:alas_del_reino/features/resources/domain/resource_nodes.dart';
import 'package:alas_del_reino/features/resources/domain/rock_shard.dart';
import 'package:alas_del_reino/features/resources/domain/world_authority.dart';
import 'package:alas_del_reino/features/resources/domain/world_changes.dart';
import 'package:alas_del_reino/features/scenery/data/rock_break.dart';
import 'package:alas_del_reino/features/scenery/data/rock_variants.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// Picar las piedras del mundo (`recursos.md` §5.12).

ResourceNode _rock({int id = 9001, double width = 1}) => ResourceNode(
      id: id,
      kind: NodeKind.rock,
      base: Vector3(0, 100, 0),
      up: Vector3(0, 1, 0),
      height: 0.6 * width,
      trunkRadius: 0,
      scale: width,
    );

/// Juega un golpe de pico como el anfitrión y lo aplica a [w] (y a
/// [also], otra PC). Devuelve lo que soltó.
List<Map<String, Object?>> _pick(
    WorldAuthority a, ResourceNode n, double t, double angle,
    {List<WorldChanges> also = const []}) {
  final dropped = <Map<String, Object?>>[];
  final changes = a.handle({
    'k': 'golpe',
    'n': n.id,
    'node': nodeJson(n),
    'a': angle,
    'd': 1.0,
    'p': vecJson(n.base + Vector3(0.5, 0.3, 0)),
    'j': 'yo',
  }, t);
  for (final c in changes) {
    a.world.apply(c, me: 'yo');
    for (final w in also) {
      w.apply(c, me: 'otro');
    }
    for (final d in (c['sueltos'] as List?) ?? const []) {
      dropped.add((d as Map).cast());
    }
  }
  return dropped;
}

int _count(List<Map<String, Object?>> drops, String item) => drops
    .where((d) => d['o'] == item)
    .fold(0, (s, d) => s + (d['c'] as num).toInt());

void main() {
  group('golpes y botín', () {
    test('las grandes aguantan más golpes (3 a 12)', () {
      expect(RockTuning.hitsToBreak(0.35), 4);
      expect(RockTuning.hitsToBreak(1), 6);
      expect(RockTuning.hitsToBreak(3.5), 12);
      expect(RockTuning.hitsToBreak(9), 12);
      expect(hitsFor(_rock(width: 1)), 6);
    });

    for (final width in [0.35, 1.0, 1.4, 2.5, 3.5]) {
      test('ancho $width: lascas con piedra y se parte al tope', () {
        final w = WorldChanges(), other = WorldChanges();
        final a = WorldAuthority(w);
        final n = _rock(width: width);
        final need = RockTuning.hitsToBreak(width);
        final drops = <Map<String, Object?>>[];
        var chips = 0;
        for (var h = 1; h <= need; h++) {
          expect(w.presenceOf(n.id, h.toDouble()).show, NodeShow.present);
          final d = _pick(a, n, h * 100.0, h * 0.7, also: [other]);
          drops.addAll(d);
          if (h < need && d.isNotEmpty) chips++;
        }
        // Una lasca por etapa (25, 50 y 75 %), cada una con 1 piedra.
        expect(chips, 3);
        expect(w.presenceOf(n.id, 1e6).show, NodeShow.gone);
        expect(w.chipped.containsKey(n.id), isFalse);
        final y = Yields.rock(width, rollOf(n.id, 6));
        expect(_count(drops, Items.piedra), y.stone);
        expect(_count(drops, Items.pedernal), y.flint);
        // La otra PC ve lo mismo.
        expect(other.presenceOf(n.id, 1e6).show, NodeShow.gone);
        // Rota no da más.
        expect(_pick(a, n, 1e7, 0), isEmpty);
      });
    }

    test('las lascas no se curan y se guardan', () {
      final w = WorldChanges();
      final a = WorldAuthority(w);
      final n = _rock(width: 2);
      _pick(a, n, 0, 0.3);
      _pick(a, n, 10, 0.4);
      // Mucho después (pasó la cura de la muesca) sigue en 2 golpes.
      _pick(a, n, 10 + ChopTuning.notchHeal * 10, 0.5);
      expect(w.chipped[n.id]!.damage, 3);
      final back = WorldChanges()
        ..loadJson(w.toJson(1e6).cast<String, Object?>());
      expect(back.chipped[n.id]!.damage, 3);
      expect(back.chipped[n.id]!.sides, [0.3, 0.4, 0.5]);
      // Y la rota sigue rota al cargar.
      for (var i = 0; i < RockTuning.hitsToBreak(2); i++) {
        _pick(a, n, 1e6 + i, 0);
      }
      final saved = WorldChanges()
        ..loadJson(w.toJson(1e9).cast<String, Object?>());
      expect(saved.presenceOf(n.id, 1e9).show, NodeShow.gone);
    });
  });

  group('la forma: lascas y pedazos', () {
    for (var v = 0; v < rockVariantCount; v++) {
      test('variante $v: cada lasca la achica con una cara fresca', () {
        final full = RockSolid.variant(7, v);
        expect(full.ids.where((i) => i >= RockSolid.freshId), isEmpty);
        var prev = full;
        final sides = <Vector3>[];
        for (var k = 0; k < 3; k++) {
          final a = k * 2.1;
          sides.add(Vector3(math.cos(a), 0, math.sin(a)));
          final s = RockBreaker.chipped(full, sides);
          final d = sides.last;
          final n = (d * math.cos(RockBreaker.chipTilt) +
              Vector3(0, math.sin(RockBreaker.chipTilt), 0))
            ..normalize();
          // Llega menos lejos del lado del golpe.
          expect(s.reach(n), lessThan(prev.reach(n) - 0.02));
          expect(s.ids.where((i) => i >= RockSolid.freshId).length,
              greaterThanOrEqualTo(1));
          // Todo lo nuevo queda dentro de la piedra de antes.
          for (final p in s.vertices) {
            for (final f in prev.faces) {
              final fn = _normal(f);
              expect(fn.dot(p - f.first), lessThan(1e-5));
            }
          }
          // Las caras que quedan conservan su tono (su índice).
          for (final id in s.ids) {
            if (id < RockSolid.freshId) expect(id, lessThan(full.faces.length));
          }
          prev = s;
        }
        // La malla: cerrada en triángulos, piedra (alfa 0,6), frescas más
        // claras.
        final m = prev.mesh;
        expect(m.indices.length % 3, 0);
        for (var i = 0; i < m.vertexCount; i++) {
          expect(m.colors[i * 4 + 3], closeTo(0.6, 1e-6));
        }
      });

      test('variante $v: se parte en 4 pedazos que suman la piedra', () {
        final s = RockBreaker.chipped(
            RockSolid.variant(7, v), [Vector3(1, 0, 0), Vector3(0, 0, 1)]);
        final parts = RockBreaker.shatter(s, 0.7);
        expect(parts.length, 4);
        expect(parts.fold(0.0, (t, p) => t + _volume(p)),
            closeTo(_volume(s), _volume(s) * 1e-3));
        for (final p in parts) {
          expect(_volume(p), greaterThan(_volume(s) * 0.05));
        }
      });
    }
  });

  group('los pedazos con física', () {
    test('caen, no se hunden en el suelo plano y se duermen', () {
      const ground = 100.0;
      double floor(Vector3 _) => ground;
      final corners = [
        for (final x in [-0.1, 0.1])
          for (final y in [-0.08, 0.08])
            for (final z in [-0.12, 0.12]) Vector3(x, y, z),
      ];
      final s = RockShard.burst(Vector3(0.2, ground + 0.4, 0), corners,
          Vector3(0, ground + 0.3, 0), Vector3(0, 1, 0), 0.15, 3);
      var t = 0.0;
      while (!s.asleep && t < 6) {
        s.advance(RockShard.step, floor);
        t += RockShard.step;
        for (final c in corners) {
          final p = s.center + s.orientation.rotated(c);
          expect(p.length, greaterThan(ground - 0.01));
        }
      }
      expect(s.asleep, isTrue);
      expect(t, lessThanOrEqualTo(RockShard.maxLife + 1e-6));
      // Apoyado: cerca del suelo, salió hacia afuera.
      expect(s.center.length - ground, lessThan(0.2));
      expect(s.center.x, greaterThan(0.2));
    });
  });
}

Vector3 _normal(List<Vector3> f) {
  final n = Vector3.zero();
  for (var i = 0; i < f.length; i++) {
    final a = f[i], b = f[(i + 1) % f.length];
    n.x += (a.y - b.y) * (a.z + b.z);
    n.y += (a.z - b.z) * (a.x + b.x);
    n.z += (a.x - b.x) * (a.y + b.y);
  }
  return n.normalized();
}

/// Volumen de un poliedro convexo (pirámides desde su centro).
double _volume(RockSolid s) {
  final c = s.center;
  var v = 0.0;
  for (final f in s.faces) {
    for (var i = 1; i + 1 < f.length; i++) {
      v += (f[0] - c).dot((f[i] - c).cross(f[i + 1] - c)).abs() / 6;
    }
  }
  return v;
}
