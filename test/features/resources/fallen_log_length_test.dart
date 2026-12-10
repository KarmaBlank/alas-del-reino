import 'dart:math' as math;

import 'package:alas_del_reino/features/resources/domain/chopping.dart';
import 'package:alas_del_reino/features/resources/domain/resource_nodes.dart';
import 'package:alas_del_reino/features/resources/domain/world_authority.dart';
import 'package:alas_del_reino/features/resources/domain/world_changes.dart';
import 'package:alas_del_reino/features/scenery/data/plant_generator.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// El tronco caído mide lo que el fuste del árbol en pie
/// (`recursos.md` §5.11.2), en todas las especies.
void main() {
  const seed = 7;

  /// Hasta dónde llega la corteza del tronco (cerca del eje) en la malla
  /// del árbol en pie, como fracción de su alto: el fuste que se ve.
  double barkOnAxis(PlantVariant p) {
    final m = p.lod0;
    var top = 0.0;
    for (var i = 0; i < m.vertexCount; i++) {
      if ((m.colors[i * 4 + 3] - 0.3).abs() > 0.05) continue; // corteza
      final v = m.position(i);
      // Cerca del eje (el pino a veces se inclina un poco).
      if (math.sqrt(v.x * v.x + v.z * v.z) > p.trunkRadius * 6) continue;
      top = math.max(top, v.y);
    }
    return top / p.height;
  }

  /// Tala con la autoridad un árbol de [height] u y fuste [stemTop].
  double fell(double height, double stemTop) {
    final w = WorldChanges();
    final a = WorldAuthority(w);
    final n = ResourceNode(
      id: 5,
      kind: NodeKind.tree,
      base: Vector3(0, 12500, 0),
      up: Vector3(0, 1, 0),
      height: height,
      trunkRadius: 0.18,
      stemTop: stemTop,
    );
    for (var k = 0; k < 20 && w.logs.isEmpty; k++) {
      for (final c in a.handle({
        'k': 'golpe',
        'n': n.id,
        'a': 0.3,
        'd': 1.0,
        'node': nodeJson(n),
        'j': 'yo',
      }, k * 0.5)) {
        w.apply(c, me: 'yo');
      }
    }
    expect(w.logs, isNotEmpty);
    return w.logs.values.single.length;
  }

  for (final kind in PlantKind.values.where((k) => k.isTree)) {
    test('${kind.name}: el tronco caído mide el fuste en pie (±10 %)', () {
      for (var v = 0; v < plantVariantsOf(kind); v++) {
        final proto = plantPrototype(kind, v);
        final share = plantStemShare(seed, proto);
        final plant = buildPlant(kind, seed, v);
        // El fuste que dice la escenografía es el del árbol armado: hasta
        // donde empieza su copa, o en el pino hasta donde llega la
        // corteza del eje.
        final standing = kind == PlantKind.pine
            ? barkOnAxis(plant)
            : (plant.crownCenter.y - plant.crownRadii.y) / plant.height;
        expect(share, closeTo(standing, standing * 0.1),
            reason: '${kind.name} v$v: fuste ${share.toStringAsFixed(2)}, '
                'en pie ${standing.toStringAsFixed(2)}');
        // Y el tronco caído mide eso, del corte para arriba.
        final h = plant.height;
        final stem = h * share;
        final cut = ResourceNode.cutHeight(h);
        final log = fell(h, stem);
        expect(log, closeTo(stem - cut, (stem - cut) * 0.1),
            reason: '${kind.name} v$v');
        // Nunca el árbol entero cuando tiene copa arriba del fuste.
        if (share < 0.8) expect(log, lessThan((h - cut) * 0.7));
      }
    });
  }

  test('sin fuste conocido (un pedido viejo), el alto de siempre', () {
    expect(ChopTuning.fallenLength(6, 0, 0.2), closeTo(5.8, 1e-9));
    expect(ChopTuning.fallenLength(6, 2.5, 0.2), closeTo(2.3, 1e-9));
    expect(ChopTuning.fallenLength(6, 0.3, 0.2), closeTo(5.8, 1e-9));
  });
}
