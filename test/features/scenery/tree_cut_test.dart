import 'dart:math' as math;

import 'package:alas_del_reino/features/scenery/data/leaf_atlas.dart';
import 'package:alas_del_reino/features/scenery/data/mesh_arrays.dart';
import 'package:alas_del_reino/features/scenery/data/plant_generator.dart';
import 'package:alas_del_reino/features/scenery/data/tree_cut.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// La tala en la misma malla (`recursos.md` §5.11).
void main() {
  // La malla de la variante al marco derecho, como en el juego (escala 1,3
  // y algo girada).
  MeshArrays upright(PlantVariant v) {
    final lin = Matrix3.rotationY(0.7)..scale(1.3);
    return TreeCutter.uprightTree(v.lod0, lin, Matrix3.identity());
  }

  final trees = [
    for (final k in PlantKind.values)
      if (k.isTree)
        for (var v = 0; v < 2; v++) buildPlant(k, 42, v),
  ];

  test('la sombra de una pieza la da la madera metida hacia adentro', () {
    // Rayas negras al hachar (2026-12-17): la pieza daba sombra con la
    // misma superficie que se ve y el tronco se tapaba a sí mismo.
    final m = upright(trees.first);
    final s = shadowInset(m, by: 0.025);
    var wood = 0, leaves = 0;
    for (var i = 0; i < m.vertexCount; i++) {
      final a = m.colors[i * 4 + 3];
      final moved = m.position(i) - s.position(i);
      final n = m.normal(i);
      if (a < 0.45 && n.length > 1e-6) {
        wood++;
        // Hacia adentro: contra la normal, 0,025.
        expect(moved.length, closeTo(0.025, 1e-5));
        expect(moved.normalized().dot(n.normalized()), closeTo(1, 1e-4));
      } else if (a > 0.8 && a < 0.97) {
        leaves++;
        expect(moved.length, lessThan(1e-9));
      }
    }
    expect(wood, greaterThan(50));
    expect(leaves, greaterThan(50));
    expect(s.indices, m.indices);
  });

  test('pino cortado arriba de su primer piso: el piso se va con el tronco', () {
    final v = trees.firstWhere((t) => t.kind == PlantKind.pine);
    final m = upright(v);
    // La hoja más baja y el corte apenas arriba de ella.
    var low = double.infinity;
    var leafTris = 0;
    for (var t = 0; t < m.indices.length; t += 3) {
      final a = m.colors[m.indices[t] * 4 + 3];
      if (a <= 0.8 || a >= 0.97) continue;
      leafTris++;
      for (var k = 0; k < 3; k++) {
        low = math.min(low, m.position(m.indices[t + k]).y);
      }
    }
    final y = low + 0.15;
    final r = v.trunkRadius * 1.3;
    final trunk = TreeTrunk(m);
    final parts = trunk
        .fell([trunk.bite(y, r, Vector3(1, 0, 0.3)..normalize(), 1)!], y);
    for (var i = 0; i < parts.stump.vertexCount; i++) {
      final a = parts.stump.colors[i * 4 + 3];
      expect(a > 0.8 && a < 0.97, isFalse, reason: 'hoja en el tocón');
    }
    // Y hay hojas debajo del corte, en la copa.
    var below = 0;
    for (var i = 0; i < parts.leaves.vertexCount; i++) {
      if (parts.leaves.position(i).y < y - 1e-3) below++;
    }
    expect(leafTris, greaterThan(0));
    expect(below, greaterThan(0));
  });

  bool isCut(MeshArrays m, int i) =>
      (m.colors[i * 4 + 3] - SurfaceMark.cutWood).abs() < 1e-4;

  for (final v in trees) {
    group('${v.kind.name} ${trees.indexOf(v)}', () {
      final m = upright(v);
      final r = v.trunkRadius * 1.3;
      const y = 0.15;
      final trunk = TreeTrunk(m);
      final side = Vector3(1, 0, 0.3)..normalize();
      final notch = trunk.bite(y, r, side, 0.8)!;

      test('la mordida se lleva la madera de donde entró el filo', () {
        final cut = trunk.carve([notch]);
        var caps = 0;
        for (var i = 0; i < cut.vertexCount; i++) {
          if (cut.colors[i * 4 + 3] >= 0.45 && !isCut(cut, i)) continue;
          // Ni corteza ni madera adentro de lo quitado.
          expect(notch.removes(cut.position(i), 1e-4), isFalse);
          if (!isCut(cut, i)) continue;
          caps++;
          // Madera clara y tibia: la más oscura, en el fondo de la cara de
          // arriba, es la madera × 0,74 × 0,58 (§5.11.6).
          final rgb = Vector3(cut.colors[i * 4], cut.colors[i * 4 + 1],
              cut.colors[i * 4 + 2]);
          expect(rgb.x, greaterThan(0.38));
          expect(rgb.x, greaterThan(rgb.y));
          expect(rgb.y, greaterThan(rgb.z));
          // Y pegada a la mordida: nada sale de ella.
          expect(notch.removes(cut.position(i), -1e-3), isTrue);
        }
        expect(caps, greaterThanOrEqualTo(6));
        expect(cut.triangleCount, greaterThan(m.triangleCount * 0.95));
      });

      // §5.11.6: la V se lee por sus tonos aun en la sombra: la cara de
      // arriba (mira al suelo) más oscura que la de abajo, y las dos se
      // oscurecen hacia la arista del fondo hasta el borde.
      test('la V se lee por sus tonos', () {
        final far = notch.entry;
        final crease = notch.apex;
        expect(notch.tone(0, far) / notch.tone(1, far),
            closeTo(TreeCutter.upperTone, 1e-9));
        expect(notch.tone(2, far), inExclusiveRange(
            notch.tone(0, far), notch.tone(1, far)));
        expect(notch.tone(1, far) / notch.tone(1, crease), greaterThan(1.4));
        // Y así sale en la malla: la cara de arriba más oscura.
        final cut = trunk.carve([notch]);
        final lum = {true: <double>[], false: <double>[]};
        for (var i = 0; i < cut.vertexCount; i++) {
          if (!isCut(cut, i)) continue;
          final ny = cut.normal(i).y;
          if (ny.abs() < 0.3) continue;
          lum[ny < 0]!.add(cut.colors[i * 4]);
        }
        expect(lum[true]!.reduce(math.max),
            lessThan(lum[false]!.reduce(math.max) * 0.9));
      });

      test('al caer se parte a la altura del corte: tocón, madera y hojas', () {
        final parts = trunk.fell([notch], y);
        for (var i = 0; i < parts.stump.vertexCount; i++) {
          expect(parts.stump.position(i).y, lessThan(y + 1e-4));
          // Ninguna hoja en el tocón: se van todas con la copa.
          final a = parts.stump.colors[i * 4 + 3];
          expect(a > 0.8 && a < 0.97, isFalse);
        }
        for (var i = 0; i < parts.wood.vertexCount; i++) {
          expect(parts.wood.position(i).y, greaterThan(y - 1e-4));
        }
        expect(parts.stump.triangleCount, greaterThan(4));
        expect(parts.wood.triangleCount, greaterThan(20));
        expect(parts.leaves.triangleCount, greaterThan(20));
        // La cara del tocón, clara.
        var light = 0;
        for (var i = 0; i < parts.stump.vertexCount; i++) {
          if (isCut(parts.stump, i) &&
              (parts.stump.position(i).y - y).abs() < 1e-3) {
            light++;
          }
        }
        expect(light, greaterThan(3));
      });
    });
  }

  // El dueño vio el árbol golpeado «plano» (2026-12-17): la copia de la
  // tala (matriz = marco, sin escala) dibujaba las hojas sueltas y las
  // frondas con la normal del plano del modelo sin girar, y las matas
  // que miran a la cámara sin la escala del árbol.
  test('la copia de la tala ve las hojas igual que el árbol de pie', () {
    for (final k in [PlantKind.oak, PlantKind.pine]) {
      final p = buildPlant(k, 42, 0).lod0;
      // Como el reparto: giro, escala y estirado a lo alto.
      final lin = Matrix3.rotationY(0.7) *
          Matrix3.columns(Vector3(1.15, 0, 0), Vector3(0, 1.15 * 1.1, 0),
              Vector3(0, 0, 1.15));
      final x = lin.getColumn(0).normalized();
      final up = lin.getColumn(1).normalized();
      final z = x.cross(up)..normalize();
      final basis = Matrix3.columns(x, up, z);
      final c = TreeCutter.uprightTree(p, lin, basis);
      var cards = 0, clumps = 0, facets = 0;
      for (var i = 0; i < p.vertexCount; i++) {
        final a = p.colors[i * 4 + 3];
        final u0 = p.uvs[i * 2], v0 = p.uvs[i * 2 + 1];
        final u1 = c.uvs[i * 2], v1 = c.uvs[i * 2 + 1];
        if ((a - SurfaceMark.facetLeaves).abs() < 1e-4) {
          // Pieza facetada (§3.16): la fase y el peso del vaivén, igual.
          facets++;
          expect(u1, u0);
          expect(v1, v0);
        } else if (a > 0.8 && a < 0.845) {
          cards++;
          final was = (lin.transformed(unpackCardNormal(u0, v0)))..normalize();
          final now = (basis.transformed(unpackCardNormal(u1, v1)))..normalize();
          expect(was.dot(now), greaterThan(0.995), reason: k.name);
        } else if (a > 0.845 && a < 0.875) {
          clumps++;
          final (w0, r0) = unpackBillboard(u0, v0);
          final (w1, r1) = unpackBillboard(u1, v1);
          expect(w1, closeTo(w0 * 1.15, 1 / 32 + 1e-9), reason: k.name);
          expect(r1, r0);
        }
        // El atlas no cambia.
        expect(u1 - u1.floorToDouble(), closeTo(u0 - u0.floorToDouble(), 1e-6));
      }
      expect(cards + clumps + facets, greaterThan(0), reason: k.name);
    }
  });

  // recursos.md §5.11.2: los golpes rehacen solo la franja del corte, y
  // eso da los mismos triángulos que cortar el árbol entero.
  test('la franja del corte da la misma muesca y la misma tala que el árbol entero', () {
    List<String> tris(Iterable<MeshArrays> ms) {
      final out = <String>[];
      for (final m in ms) {
        for (var t = 0; t < m.indices.length; t += 3) {
          final vs = [
            for (var k = 0; k < 3; k++)
              () {
                final p = m.position(m.indices[t + k]);
                return '${(p.x * 2000).round()},${(p.y * 2000).round()},${(p.z * 2000).round()}';
              }(),
          ]..sort();
          out.add(vs.join('|'));
        }
      }
      return out..sort();
    }

    // Lo que cambia (triángulos que se van y que aparecen). Lo demás no se
    // toca; las tapas de las bocas abiertas de lejos solo van en el entero.
    Set<String> change(List<String> after, List<String> before) {
      final a = after.toSet(), b = before.toSet();
      return {
        for (final t in a)
          if (!b.contains(t)) '+$t',
        for (final t in b)
          if (!a.contains(t)) '-$t',
      };
    }

    var cases = 0;
    for (final k in PlantKind.values.where((k) => k.isTree)) {
      for (var v = 0; v < plantVariantsOf(k); v++) {
        final p = buildPlant(k, 42, v);
        final m = upright(p);
        final r = p.trunkRadius * 1.3;
        final s = TreeCutter.split(m, 0.05, r, top: 0.5);
        expect(s.covers(0.05) && s.covers(0.5), isTrue);
        expect(tris([s.band, s.below, s.aboveWood, s.leaves]), tris([m]));
        final all = TreeTrunk(m), part = TreeTrunk(s.band);
        final all0 = tris([all.carve(const [])]);
        final part0 = tris([part.carve(const [])]);
        for (final y in [0.05, 0.25, 0.5]) {
          for (final a in [0.0, 2.1, 4.0]) {
            final side = Vector3(math.cos(a), 0, math.sin(a));
            final n = all.bite(y, r, side, 0.7)!;
            expect(part.bite(y, r, side, 0.7)!.apex.distanceTo(n.apex),
                lessThan(1e-5));
            expect(change(tris([part.carve([n])]), part0),
                change(tris([all.carve([n])]), all0),
                reason: '${k.name} v$v y$y a$a: mordida');
            final f0 = all.fell([n], y), f1 = part.fell([n], y);
            expect(f1.leaves.indices, isEmpty);
            expect(tris([s.leaves]), tris([f0.leaves]),
                reason: '${k.name} v$v: hojas');
            // Entre el tocón y la madera de arriba, los mismos cortes.
            expect(change(tris([f1.stump, f1.wood]), part0),
                change(tris([f0.stump, f0.wood, f0.leaves]), all0),
                reason: '${k.name} v$v: caída');
            // Lo que se rehace por golpe es una parte chica del árbol.
            expect(s.band.triangleCount, lessThan(m.triangleCount ~/ 4));
            cases++;
          }
        }
      }
    }
    expect(cases, greaterThan(20));
  });
}
