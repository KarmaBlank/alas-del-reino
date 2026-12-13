import 'package:alas_del_reino/features/inventory/domain/item_catalog.dart';
import 'package:alas_del_reino/features/resources/domain/chopping.dart';
import 'package:alas_del_reino/features/resources/domain/planted_trees.dart';
import 'package:alas_del_reino/features/resources/domain/resource_nodes.dart';
import 'package:alas_del_reino/features/resources/domain/world_authority.dart';
import 'package:alas_del_reino/features/resources/domain/world_changes.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

const _r = 100.0;

/// Juega un pedido como el anfitrión: decide y aplica.
Map<String, int> _play(
  WorldAuthority a,
  Map<String, Object?> req,
  double t, {
  String me = 'yo',
}) {
  final gained = <String, int>{};
  for (final c in a.handle({...req, 'j': me}, t)) {
    a.world
        .apply(c, me: me)
        .forEach((k, v) => gained[k] = (gained[k] ?? 0) + v);
  }
  return gained;
}

Map<String, Object?> _plantReq(String item, Vector3 p) => {
  'k': 'plantar',
  'o': item,
  'p': vecJson(p),
  'u': vecJson(Vector3(0, 1, 0)),
  'g': 0.3,
};

/// `recursos.md` §5.16.
void main() {
  group('Semillas', () {
    test('una por especie de árbol, en el catálogo', () {
      expect(TreeSeeds.items, hasLength(5));
      for (final id in TreeSeeds.items) {
        expect(Items.of(id).id, id);
        expect(id.startsWith('semilla_'), isFalse);
      }
      expect(TreeSeeds.itemOf(1), TreeSeeds.bellota);
      // Del nodo de recurso: el pino es la especie 0.
      expect(TreeSeeds.itemOf(TreeSeeds.kindOfNode(0)), TreeSeeds.pina);
      expect(TreeSeeds.kindOfNode(TreeSeeds.nodeSpeciesOf(3)), 3);
    });

    test('al talar, a veces suelta semillas de su especie', () {
      var withSeeds = 0, total = 0;
      for (var id = 1; id <= 60; id++) {
        final w = WorldChanges();
        final a = WorldAuthority(w);
        final tree = ResourceNode(
          id: id * 1000,
          kind: NodeKind.tree,
          species: 2, // roble
          base: Vector3(0, _r, 0),
          up: Vector3(0, 1, 0),
          height: 3,
          trunkRadius: 0.1,
        );
        for (var i = 0; i < 12 && !w.felled.containsKey(tree.id); i++) {
          _play(a, {
            'k': 'golpe',
            'n': tree.id,
            'a': 0.0,
            'd': 1.0,
            'node': nodeJson(tree),
          }, 10.0 + i);
        }
        expect(w.felled.containsKey(tree.id), isTrue);
        total++;
        final seeds = w.drops.values
            .where((d) => d.item == TreeSeeds.bellota)
            .fold<int>(0, (s, d) => s + d.count);
        expect(seeds, lessThanOrEqualTo(2));
        if (seeds > 0) withSeeds++;
      }
      // «A veces»: ni nunca ni siempre (la mitad, más o menos).
      expect(withSeeds, greaterThan(total * 0.25));
      expect(withSeeds, lessThan(total * 0.75));
    });

    test('una rama bajo la copa a veces trae la semilla del árbol', () {
      var seeds = 0;
      for (var id = 1; id <= 200; id++) {
        final w = WorldChanges();
        final a = WorldAuthority(w);
        final branch = ResourceNode(
          id: id,
          kind: NodeKind.branch,
          base: Vector3(0, _r, 0),
          up: Vector3(0, 1, 0),
        );
        final got = _play(a, {
          'k': 'tomar',
          'n': id,
          'node': nodeJson(branch),
          'bajo': 0, // pino
        }, 5);
        expect(got[Items.palo], 1);
        seeds += got[TreeSeeds.pina] ?? 0;
      }
      expect(seeds, greaterThan(20));
      expect(seeds, lessThan(70));
    });
  });

  group('Plantar y crecer', () {
    test('plantar gasta la semilla y deja un brote', () {
      final w = WorldChanges();
      final a = WorldAuthority(w);
      final c = a.handle({
        ..._plantReq(TreeSeeds.bellota, Vector3(0, _r, 0)),
        'j': 'yo',
      }, 100);
      expect(c.single['k'], 'plantado');
      w.apply(c.single, me: 'yo');
      final t = w.planted.values.single;
      expect(PlantedIds.isPlanted(t.id), isTrue);
      expect(t.kind, 1);
      expect(t.stage(100), TreeStage.sprout);
      // No otra encima, ni con algo que no es semilla.
      expect(
        a.handle(_plantReq(TreeSeeds.bellota, Vector3(0.5, _r, 0)), 101),
        isEmpty,
      );
      expect(
        a.handle(_plantReq(Items.madera, Vector3(5, _r, 0)), 101),
        isEmpty,
      );
    });

    test('etapas: brote → arbolito → árbol; seco tarda 1/0,4 más', () {
      final t = PlantedTree(
        id: PlantedIds.of(1),
        kind: 0,
        position: Vector3(0, _r, 0),
        up: Vector3(0, 1, 0),
        yaw: 0,
        plantedAt: 0,
      );
      const full = PlantTuning.growSec / PlantTuning.dryRate; // 3000 s
      expect(t.stage(0), TreeStage.sprout);
      expect(t.stage(full * 0.2), TreeStage.sprout);
      expect(t.stage(full * 0.3), TreeStage.sapling);
      expect(t.stage(full * 0.99), TreeStage.sapling);
      expect(t.stage(full), TreeStage.adult);
    });

    test('regado crece más rápido', () {
      final dry = PlantedTree(
        id: PlantedIds.of(1),
        kind: 0,
        position: Vector3.zero(),
        up: Vector3(0, 1, 0),
        yaw: 0,
        plantedAt: 0,
      );
      final wet = PlantedTree(
        id: PlantedIds.of(2),
        kind: 0,
        position: Vector3.zero(),
        up: Vector3(0, 1, 0),
        yaw: 0,
        plantedAt: 0,
      );
      // Regado cada 4 min: siempre mojado.
      for (var s = 0.0; s < 1200; s += PlantTuning.wetSec) {
        wet.water(s);
      }
      expect(wet.isAdult(1200), isTrue);
      expect(dry.isAdult(1200), isFalse);
      expect(dry.growth(1200), closeTo(0.4, 1e-9));
    });

    test('crece aunque nadie mire: sale de la hora, no de pasos', () {
      final w = WorldChanges();
      final a = WorldAuthority(w);
      for (final c in a.handle({
        ..._plantReq(TreeSeeds.pina, Vector3(0, _r, 0)),
        'j': 'yo',
      }, 0)) {
        w.apply(c, me: 'yo');
      }
      // Guardado y vuelto a abrir mucho después: ya es árbol.
      final saved = w.toJson(10);
      final again = WorldChanges()..loadJson(saved.cast());
      final t = again.planted.values.single;
      expect(t.isAdult(4000), isTrue);
      expect(t.kind, 2);
      expect(t.position.y, closeTo(_r, 1e-6));
    });

    test('sin cortes: el tamaño cambia de a poco entre etapas', () {
      // Segundo a segundo creciendo regado (lo más rápido): nunca salta
      // más de un 3 % del tamaño.
      var prev = PlantedTree.lookAt(0);
      const steps = PlantTuning.growSec;
      for (var i = 1; i <= steps; i++) {
        final g = i / steps;
        final l = PlantedTree.lookAt(g);
        expect((l.sprout - prev.sprout).abs(), lessThan(0.03), reason: '$g');
        expect((l.tree - prev.tree).abs(), lessThan(0.03), reason: '$g');
        prev = l;
      }
      expect(PlantedTree.lookAt(0.1).sprout, 1);
      expect(PlantedTree.lookAt(0.1).tree, 0);
      expect(PlantedTree.lookAt(0.5).sprout, 0);
      expect(PlantedTree.lookAt(0.5).tree, inInclusiveRange(0.25, 0.55));
      expect(PlantedTree.lookAt(1).tree, closeTo(1, 1e-9));
    });

    test('regar con la autoridad; el adulto no se riega', () {
      final w = WorldChanges();
      final a = WorldAuthority(w);
      for (final c in a.handle({
        ..._plantReq(TreeSeeds.bellota, Vector3(0, _r, 0)),
        'j': 'yo',
      }, 0)) {
        w.apply(c, me: 'yo');
      }
      final t = w.planted.values.single;
      for (final c in a.handle({'k': 'regarArbol', 'i': t.id}, 10)) {
        w.apply(c);
      }
      expect(t.wetAt(11), isTrue);
      expect(a.handle({'k': 'regarArbol', 'i': t.id}, 5000), isEmpty);
    });
  });

  group('El adulto se tala', () {
    test('de pie solo de adulto; talado suelta madera y rebrota', () {
      final w = WorldChanges();
      final a = WorldAuthority(w);
      for (final c in a.handle({
        ..._plantReq(TreeSeeds.bellota, Vector3(0, _r, 0)),
        'j': 'yo',
      }, 0)) {
        w.apply(c, me: 'yo');
      }
      final t = w.planted.values.single;
      final node = ResourceNode(
        id: t.id,
        kind: NodeKind.tree,
        species: TreeSeeds.nodeSpeciesOf(t.kind),
        base: t.position,
        up: t.up,
        height: 6,
        trunkRadius: 0.12,
      );
      Map<String, Object?> hit() => {
        'k': 'golpe',
        'n': t.id,
        'a': 0.0,
        'd': 1.0,
        'node': nodeJson(node),
      };
      // Arbolito: no se tala.
      expect(w.treeStanding(t.id, 100), isFalse);
      expect(a.handle(hit(), 100), isEmpty);
      // Adulto: sí, igual que uno del mundo.
      const adult = 3100.0;
      expect(w.treeStanding(t.id, adult), isTrue);
      for (var i = 0; i < 20 && !w.felled.containsKey(t.id); i++) {
        _play(a, hit(), adult + i);
      }
      expect(w.felled.containsKey(t.id), isTrue);
      expect(w.logs, isNotEmpty);
      expect(w.presenceOf(t.id, adult + 30).show, NodeShow.stump);
      // Vuelve a crecer del tocón como los del mundo (§5.6).
      final fellAt = w.felled[t.id]!.time;
      expect(
        w.presenceOf(t.id, fellAt + ChopTuning.grownAt + 1).show,
        NodeShow.present,
      );
      // Sigue plantado (vuelve a dar semillas al talarlo otra vez).
      expect(w.planted.containsKey(t.id), isTrue);
    });
  });
}
