import 'package:alas_del_reino/features/fire/domain/fire_field.dart';
import 'package:alas_del_reino/features/inventory/domain/item_catalog.dart';
import 'package:alas_del_reino/features/resources/domain/chopping.dart';
import 'package:alas_del_reino/features/resources/domain/resource_nodes.dart';
import 'package:alas_del_reino/features/resources/domain/world_authority.dart';
import 'package:alas_del_reino/features/resources/domain/world_changes.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// `fuego.md` §7.1: el fuego quema los árboles; quedan chamuscados,
/// sueltan carbón y rebrotan.
void main() {
  final tree = ResourceNode(
    id: 4242,
    kind: NodeKind.tree,
    base: Vector3(0, 100, 0),
    up: Vector3(0, 1, 0),
    species: 1,
    height: 3,
    trunkRadius: 0.2,
  );
  Map<String, Object?> burn(ResourceNode n) =>
      {'k': 'quemar', 'n': n.id, 'node': nodeJson(n), 'j': '0'};

  test('quemar un árbol de pie lo deja chamuscado y suelta carbón', () {
    final w = WorldChanges();
    final a = WorldAuthority(w);
    final out = a.handle(burn(tree), 10);
    expect(out, hasLength(1));
    for (final c in out) {
      w.apply(c);
    }
    final f = w.felled[tree.id]!;
    expect(f.burned, isTrue);
    expect(f.cutHeight, closeTo(3 * Yields.burntStump, 1e-9));
    expect(w.presenceOf(tree.id, 11).show, NodeShow.stump);
    final coal = w.drops.values.where((d) => d.item == Items.carbon);
    expect(coal, hasLength(1));
    expect(coal.single.count, inInclusiveRange(2, 4));
    // Ya quemado no se vuelve a quemar.
    expect(a.handle(burn(tree), 12), isEmpty);
  });

  test('rebrota como uno talado', () {
    final w = WorldChanges();
    for (final c in WorldAuthority(w).handle(burn(tree), 0)) {
      w.apply(c);
    }
    expect(w.presenceOf(tree.id, ChopTuning.sproutAt + 1).show,
        NodeShow.growing);
    expect(w.presenceOf(tree.id, ChopTuning.grownAt + 1).show,
        NodeShow.present);
  });

  test('lo quemado se guarda y vuelve', () {
    final w = WorldChanges();
    for (final c in WorldAuthority(w).handle(burn(tree), 5)) {
      w.apply(c);
    }
    final back = WorldChanges()..loadJson(w.toJson(6));
    expect(back.felled[tree.id]!.burned, isTrue);
    expect(back.drops.values.single.item, Items.carbon);
  });

  test('una mata o una piedra no se queman así', () {
    final bush = ResourceNode(
        id: 7, kind: NodeKind.bush, base: Vector3(0, 100, 0), up: Vector3(0, 1, 0));
    expect(WorldAuthority(WorldChanges()).handle(burn(bush), 0), isEmpty);
  });

  test('el árbol se quema cuando su celda se apaga', () {
    final tracked = <int, Vector3>{};
    final lit = [
      [0, 11, 1.0, 2.0, 3.0, FireFuel.tree.index, 14, 0],
      [0, 12, 4.0, 5.0, 6.0, FireFuel.grass.index, 3, 0],
    ];
    expect(FireField.treesBurnt(lit, tracked), isEmpty);
    final out = FireField.treesBurnt([
      [1, 12, 30],
      [1, 11, 60],
    ], tracked);
    expect(out.single, Vector3(1, 2, 3));
    expect(tracked, isEmpty);
  });
}
