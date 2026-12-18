import 'package:alas_del_reino/features/inventory/domain/item_catalog.dart';
import 'package:alas_del_reino/features/resources/domain/chopping.dart';
import 'package:alas_del_reino/features/resources/domain/resource_nodes.dart';
import 'package:alas_del_reino/features/resources/domain/world_authority.dart';
import 'package:alas_del_reino/features/resources/domain/world_changes.dart';
import 'package:alas_del_reino/features/scenery/data/plant_generator.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// Juega un pedido como el anfitrión: decide y aplica.
void _play(WorldAuthority a, Map<String, Object?> req, double t) {
  for (final c in a.handle({...req, 'j': 'yo'}, t)) {
    a.world.apply(c, me: 'yo');
  }
}

/// Talar y partir cada especie hasta el final (`recursos.md` §5.17.1,
/// bug del dueño 2026-12-18: «Partir tronco» se quedaba en 0 de 4 y el
/// pino en 2 de 4). Cada clic que el aviso ofrece suma un golpe: aquí,
/// los golpes que manda el tajo, con y sin la altura de la hoja.
void main() {
  test('el hacha pega por la mira a lo que se tala, y a nada más', () {
    expect(ChopTuning.axeByAim(ChopAimKind.tree), isTrue);
    expect(ChopTuning.axeByAim(ChopAimKind.stump), isTrue);
    expect(ChopTuning.axeByAim(ChopAimKind.log), isTrue);
    expect(ChopTuning.axeByAim(ChopAimKind.other), isFalse);
  });

  test('el tronco golpeado se sacude y vuelve a su lugar', () {
    expect(ChopTuning.jolt(0), 0);
    expect(ChopTuning.jolt(ChopTuning.joltTime), 0);
    var peak = 0.0;
    for (var t = 0.0; t < ChopTuning.joltTime; t += 0.005) {
      final j = ChopTuning.jolt(t).abs();
      expect(j, lessThanOrEqualTo(0.35));
      if (j > peak) peak = j;
    }
    // Se nota (más de un décimo del radio) sin salirse del tronco.
    expect(peak, greaterThan(0.1));
  });

  for (final kind in PlantKind.values.where((k) => k.isTree)) {
    test('${kind.name}: se tala, se parte y se hace leña hasta el final', () {
      var id = 1000;
      for (var seed = 1; seed <= 4; seed++) {
        final p = buildPlant(kind, seed, 0);
        for (final sc in [0.6, 1.0, 1.4]) {
          for (final withHeight in [false, true]) {
            final w = WorldChanges();
            final a = WorldAuthority(w);
            final n = ResourceNode(
              id: id++,
              kind: NodeKind.tree,
              species: kind == PlantKind.pine ? 0 : kind.index + 1,
              base: Vector3(0, 100, 0),
              up: Vector3(0, 1, 0),
              height: p.height * sc,
              trunkRadius: p.trunkRadius * sc,
            );
            final why = '${kind.name} s$seed ×$sc altura $withHeight';
            final need = ChopTuning.hitsToFell(n.trunkRadius);
            var t = 0.0;
            for (var i = 0; i < need; i++) {
              expect(w.treeStanding(n.id, t), isTrue, reason: '$why: golpe $i');
              _play(a, {
                'k': 'golpe',
                'n': n.id,
                'node': nodeJson(n),
                'a': 0.3,
                'd': 1.0,
                // La hoja pega un poco distinto cada vez (±4 cm).
                if (withHeight) 'y': 0.2 + 0.04 * (i % 3 - 1),
              }, t += 0.6);
              if (i < need - 1) {
                expect(w.hits[n.id]!.damage, i + 1.0,
                    reason: '$why: cada golpe suma');
              }
            }
            expect(w.treeStanding(n.id, t + 1), isFalse, reason: why);
            final log = w.logs.values.single;
            // Partir el tronco largo: cada golpe suma.
            for (var i = 0; i < ChopTuning.splitHits; i++) {
              expect(w.logs.containsKey(log.id), isTrue,
                  reason: '$why: partir $i');
              _play(a, {'k': 'golpeTronco', 'l': log.id, 'a': 0, 'd': 1.0},
                  t += 0.6);
              if (i < ChopTuning.splitHits - 1) {
                expect(w.logs[log.id]!.hits.damage, i + 1.0, reason: why);
              }
            }
            final shorts = w.logs.values.toList();
            expect(shorts, isNotEmpty, reason: why);
            expect(shorts.every((l) => l.short), isTrue, reason: why);
            // Cada corto, a leña.
            for (final s in shorts) {
              for (var i = 0; i < ChopTuning.logHits; i++) {
                _play(a, {'k': 'golpeTronco', 'l': s.id, 'a': 0, 'd': 1.0},
                    t += 0.6);
              }
            }
            expect(w.logs, isEmpty, reason: '$why: no queda tronco');
            final wood = w.drops.values
                .where((d) => d.item == Items.madera)
                .fold(0, (s, d) => s + d.count);
            expect(wood, greaterThanOrEqualTo(4 * shorts.length), reason: why);
          }
        }
      }
    });
  }
}
