import 'package:alas_del_reino/features/scenery/data/mesh_arrays.dart';
import 'package:alas_del_reino/features/scenery/data/plant_generator.dart';
import 'package:alas_del_reino/features/scenery/data/tree_cut.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// La tala en la misma malla (`recursos.md` §5.11).
void main() {
  final trees = [
    for (final k in PlantKind.values)
      if (k.isTree) buildPlant(k, 42, 0),
  ];

  // La malla de la variante al marco derecho, como en el juego (escala 1,3
  // y algo girada).
  MeshArrays upright(PlantVariant v) {
    final lin = Matrix3.rotationY(0.7)..scale(1.3);
    return TreeCutter.uprightTree(v.lod0, lin, Matrix3.identity());
  }

  for (final v in trees) {
    group(v.kind.name, () {
      final m = upright(v);
      final r = v.trunkRadius * 1.3;
      final y = 0.25 * 0.2;
      final trunk = TreeCutter.trunkAt(m, y, r)!;
      final notch = TreeNotch(
          center: trunk.center,
          side: Vector3(1, 0, 0.3)..normalize(),
          radius: trunk.radius,
          depth: trunk.radius * 0.7);

      test('la cuña se lleva la madera del lado de los golpes', () {
        final cut = TreeCutter.notch(m, notch);
        for (var i = 0; i < cut.vertexCount; i++) {
          // Solo en el tronco (la cuña sigue hacia afuera sin fin).
          if (cut.position(i).distanceTo(notch.apex) > trunk.radius * 2) {
            continue;
          }
          expect(notch.removes(cut.position(i)) &&
                  notch.upper(cut.position(i)) > 1e-4 &&
                  notch.lower(cut.position(i)) > 1e-4,
              isFalse);
        }
        // Lo que deja a la vista es madera clara (color liso, nada oscuro).
        var caps = 0;
        for (var i = 0; i < cut.vertexCount; i++) {
          if (cut.colors[i * 4 + 3] != SurfaceMark.plain) continue;
          caps++;
          final rgb = Vector3(cut.colors[i * 4], cut.colors[i * 4 + 1],
              cut.colors[i * 4 + 2]);
          expect(rgb.x, greaterThan(0.6));
          expect(rgb.y, greaterThan(0.5));
        }
        expect(caps, greaterThanOrEqualTo(6));
        // Y no sale del tronco (el octógono: 1,15 r de lado; antes, una raíz abierta la estiraba como
        // una tabla enorme).
        for (var i = 0; i < cut.vertexCount; i++) {
          if (cut.colors[i * 4 + 3] != SurfaceMark.plain) continue;
          final d = cut.position(i) - notch.center;
          d.y = 0;
          expect(d.length, lessThanOrEqualTo(trunk.radius * 1.25 + 1e-4));
        }
        // El resto del árbol queda igual (la copa entera).
        expect(cut.triangleCount, greaterThan(m.triangleCount * 0.95));
      });

      test('al caer se parte por la arista: tocón, madera y hojas', () {
        final cut = TreeCutter.notch(m, notch);
        final parts = TreeCutter.fell(cut, notch);
        for (var i = 0; i < parts.stump.vertexCount; i++) {
          expect(parts.stump.position(i).y, lessThan(notch.apex.y + 1e-4));
        }
        for (final top in [parts.wood, parts.leaves]) {
          for (var i = 0; i < top.vertexCount; i++) {
            expect(top.position(i).y, greaterThan(notch.apex.y - 1e-4));
          }
        }
        expect(parts.stump.triangleCount, greaterThan(4));
        expect(parts.wood.triangleCount, greaterThan(20));
        expect(parts.leaves.triangleCount, greaterThan(20));
        // La cara del tocón, clara.
        var light = 0;
        for (var i = 0; i < parts.stump.vertexCount; i++) {
          if (parts.stump.colors[i * 4 + 3] == SurfaceMark.plain &&
              (parts.stump.position(i).y - notch.apex.y).abs() < 1e-4) {
            light++;
          }
        }
        expect(light, greaterThan(3));
      });
    });
  }
}
