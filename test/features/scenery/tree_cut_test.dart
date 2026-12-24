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

  // Por especie y variante, la primera semilla desde 42 que se puede
  // morder al pie con la V libre de raíces. Algunas no: medido en 60
  // semillas (2026-12-15, §25), ~10 % de los robles no se dejan morder y
  // ~7 % de los árboles tienen una raíz a menos de 15° del lado de la V
  // (el pino se muerde siempre desde que sus ramas bajas no llevan tubo).
  // Es un problema aparte; aquí se prueba la tala en un árbol talable.
  PlantVariant choppable(PlantKind k, int v) {
    for (var seed = 42; seed < 82; seed++) {
      final p = buildPlant(k, seed, v);
      final m = upright(p);
      final r = p.trunkRadius * 1.3;
      const y = 0.05;
      final b = TreeCutter.bite(m, y, r, Vector3(1, 0, 0.3)..normalize());
      if (b == null) continue;
      var clean = true;
      for (var i = 0; i < m.vertexCount && clean; i++) {
        if (m.colors[i * 4 + 3] >= 0.45) continue;
        final q = m.position(i);
        if ((q.y - y).abs() > b.radius * 0.5) continue;
        final d = Vector3(q.x - b.center.x, 0, q.z - b.center.z);
        if (d.length < b.radius * 1.12) continue;
        if (d.normalized().dot(b.side) >= math.cos(math.pi / 12)) clean = false;
      }
      if (clean) return p;
    }
    return buildPlant(k, 42, v);
  }

  final trees = [
    for (final k in PlantKind.values)
      if (k.isTree)
        for (var v = 0; v < 2; v++) choppable(k, v),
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
    final trunk = TreeCutter.trunkAt(m, y, r)!;
    final notch = TreeNotch(
        center: trunk.center,
        side: Vector3(1, 0, 0.3)..normalize(),
        radius: trunk.radius,
        depth: trunk.radius * 0.7);
    final parts = TreeCutter.fell(TreeCutter.notch(m, notch), notch);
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

  for (final v in trees) {
    group('${v.kind.name} ${trees.indexOf(v)}', () {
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
          // Dentro del tronco no queda nada en la cuña (las raíces que
          // pasan por delante, afuera del tronco, siguen enteras).
          final d = cut.position(i) - notch.center;
          d.y = 0;
          if (d.length > trunk.radius * 0.9 ||
              cut.position(i).distanceTo(notch.apex) > trunk.radius * 2) {
            continue;
          }
          expect(notch.removes(cut.position(i)) &&
                  notch.upper(cut.position(i)) > 1e-4 &&
                  notch.lower(cut.position(i)) > 1e-4,
              isFalse);
        }
        // Lo que deja a la vista es madera clara y tibia (color liso,
        // R > G > B): la más oscura, en la arista de la cara de arriba,
        // es la madera × 0,74 × 0,58 (§5.11.6), nunca corteza ni negro.
        var caps = 0;
        for (var i = 0; i < cut.vertexCount; i++) {
          if ((cut.colors[i * 4 + 3] - SurfaceMark.cutWood).abs() > 1e-4) continue;
          caps++;
          final rgb = Vector3(cut.colors[i * 4], cut.colors[i * 4 + 1],
              cut.colors[i * 4 + 2]);
          expect(rgb.x, greaterThan(0.38));
          expect(rgb.x, greaterThan(rgb.y));
          expect(rgb.y, greaterThan(rgb.z));
        }
        expect(caps, greaterThanOrEqualTo(6));
        // Y no sale del tronco (el octógono: 1,15 r de lado; antes, una raíz abierta la estiraba como
        // una tabla enorme).
        for (var i = 0; i < cut.vertexCount; i++) {
          if ((cut.colors[i * 4 + 3] - SurfaceMark.cutWood).abs() > 1e-4) continue;
          final d = cut.position(i) - notch.center;
          d.y = 0;
          expect(d.length, lessThanOrEqualTo(trunk.radius * 1.25 + 1e-4));
        }
        // Solo las dos caras de la V (del fuste): nada de láminas sueltas
        // de las raíces, y cada una del lado que le toca de la otra.
        final faces = <int>{};
        for (var i = 0; i < cut.vertexCount; i++) {
          if ((cut.colors[i * 4 + 3] - SurfaceMark.cutWood).abs() > 1e-4) continue;
          final nrm = Vector3(cut.normals[i * 3], cut.normals[i * 3 + 1],
              cut.normals[i * 3 + 2]);
          final up = nrm.dot(notch.upperNormal) > 0.99;
          final low = nrm.dot(notch.lowerNormal) > 0.99;
          expect(up || low, isTrue);
          faces.add(up ? 0 : 1);
          final p = cut.position(i);
          if (up) expect(notch.lower(p), greaterThan(-1e-4));
          if (low) expect(notch.upper(p), greaterThan(-1e-4));
        }
        expect(faces, {0, 1});
        // El resto del árbol queda igual (la copa entera).
        expect(cut.triangleCount, greaterThan(m.triangleCount * 0.95));
      });

      // §5.11.6: la V se lee por sus tonos aun en la sombra: la cara de
      // arriba (mira al suelo) más oscura que la de abajo, y las dos se
      // oscurecen hacia la arista del fondo (oclusión) hasta el borde.
      test('la V se lee por sus tonos', () {
        final cut = TreeCutter.notch(m, notch);
        double lum(int i) =>
            0.299 * cut.colors[i * 4] +
            0.587 * cut.colors[i * 4 + 1] +
            0.114 * cut.colors[i * 4 + 2];
        final face = [<double>[], <double>[]];
        final crease = <double>[], rim = <double>[];
        // Lo más lejos de la arista que llega la madera (el borde).
        var far = 0.0;
        for (var i = 0; i < cut.vertexCount; i++) {
          if ((cut.colors[i * 4 + 3] - SurfaceMark.cutWood).abs() > 1e-4) continue;
          far = math.max(far, notch.creaseDistance(cut.position(i)));
        }
        for (var i = 0; i < cut.vertexCount; i++) {
          if ((cut.colors[i * 4 + 3] - SurfaceMark.cutWood).abs() > 1e-4) continue;
          final nrm = Vector3(cut.normals[i * 3], cut.normals[i * 3 + 1],
              cut.normals[i * 3 + 2]);
          final top = nrm.dot(notch.upperNormal) > 0.99;
          face[top ? 0 : 1].add(lum(i));
          // La oclusión sola (sin el tono de la cara).
          final ao = lum(i) / (top ? TreeCutter.upperTone : 1.0);
          final d = notch.creaseDistance(cut.position(i));
          if (d < notch.depth * 0.05) crease.add(ao);
          if (d > far * 0.85) rim.add(ao);
        }
        double avg(List<double> l) => l.reduce((a, b) => a + b) / l.length;
        double maxOf(List<double> l) => l.reduce(math.max);
        expect(face[0], isNotEmpty);
        expect(face[1], isNotEmpty);
        // Los mismos puntos más claros de cada cara: la de arriba × 0,74.
        expect(maxOf(face[0]) / maxOf(face[1]),
            closeTo(TreeCutter.upperTone, 0.02));
        expect(crease, isNotEmpty);
        expect(rim, isNotEmpty);
        // Contraste de la arista: al menos 1,4 veces entre borde y fondo.
        expect(avg(rim) / avg(crease), greaterThan(1.4));
      });

      test('la V va entre dos raíces y en el fuste de verdad', () {
        final want = Vector3(1, 0, 0.3)..normalize();
        final b = TreeCutter.bite(m, y, r, want)!;
        // El radio es el del tramo del tronco, no el de las raíces.
        expect(b.radius, inInclusiveRange(r * 0.5, r * 1.5));
        // Ninguna raíz asoma a menos de 15° del lado elegido.
        for (var i = 0; i < m.vertexCount; i++) {
          if (m.colors[i * 4 + 3] >= 0.45) continue;
          final p = m.position(i);
          if ((p.y - y).abs() > b.radius * 0.5) continue;
          final d = Vector3(p.x - b.center.x, 0, p.z - b.center.z);
          if (d.length < b.radius * 1.12) continue;
          expect(d.normalized().dot(b.side), lessThan(math.cos(math.pi / 12)));
        }
        // Y no se va al otro lado del árbol.
        expect(b.side.dot(want), greaterThan(0));
      });

      test('la V queda cerca de donde entró el filo, no detrás', () {
        // El dueño (2026-12-13): la muesca se abre donde pega el hacha; el
        // hueco más ancho entre raíces la llevaba casi al otro lado.
        var sum = 0.0, worst = 0.0;
        for (var i = 0; i < 12; i++) {
          final a = i * math.pi / 6;
          final want = Vector3(math.cos(a), 0, math.sin(a));
          final b = TreeCutter.bite(m, y, r, want)!;
          final off = math.acos(b.side.dot(want).clamp(-1.0, 1.0));
          sum += off;
          worst = math.max(worst, off);
        }
        expect(worst, lessThanOrEqualTo(math.pi / 2 + 1e-6));
        // Con raíces muy juntas (robles, pinos) el hueco libre queda lejos.
        expect(sum / 12, lessThan(40 * math.pi / 180));
      });

      test('al caer se parte por la arista: tocón, madera y hojas', () {
        final cut = TreeCutter.notch(m, notch);
        final parts = TreeCutter.fell(cut, notch);
        for (var i = 0; i < parts.stump.vertexCount; i++) {
          expect(parts.stump.position(i).y, lessThan(notch.apex.y + 1e-4));
        }
        for (var i = 0; i < parts.wood.vertexCount; i++) {
          expect(parts.wood.position(i).y, greaterThan(notch.apex.y - 1e-4));
        }
        // Ninguna hoja en el tocón: se van todas con la copa.
        for (var i = 0; i < parts.stump.vertexCount; i++) {
          final a = parts.stump.colors[i * 4 + 3];
          expect(a > 0.8 && a < 0.97, isFalse);
        }
        expect(parts.stump.triangleCount, greaterThan(4));
        expect(parts.wood.triangleCount, greaterThan(20));
        expect(parts.leaves.triangleCount, greaterThan(20));
        // La cara del tocón, clara.
        var light = 0;
        for (var i = 0; i < parts.stump.vertexCount; i++) {
          if ((parts.stump.colors[i * 4 + 3] - SurfaceMark.cutWood).abs() < 1e-4 &&
              (parts.stump.position(i).y - notch.apex.y).abs() < 1e-4) {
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

    var cases = 0;
    for (final k in PlantKind.values.where((k) => k.isTree)) {
      for (var v = 0; v < plantVariantsOf(k); v++) {
        final p = choppable(k, v);
        final m = upright(p);
        final r = p.trunkRadius * 1.3;
        for (final y in [0.05, 0.25]) {
          for (final a in [0.0, 2.1, 4.0]) {
            final side = Vector3(math.cos(a), 0, math.sin(a));
            final full = TreeCutter.bite(m, y, r, side);
            final s = TreeCutter.split(m, y, r);
            expect(s.covers(y, r), isTrue);
            final part = TreeCutter.bite(s.band, y, r, side);
            expect(part == null, full == null, reason: '${k.name} $v');
            if (full == null || part == null) continue;
            expect(part.center.distanceTo(full.center), lessThan(1e-5));
            expect(part.radius, closeTo(full.radius, 1e-5));
            expect(part.side.dot(full.side), greaterThan(0.9999));
            for (final d in [0.3, 1.0]) {
              final n = TreeNotch(
                  center: full.center, side: full.side, radius: full.radius,
                  depth: (0.18 + 0.67 * d) * full.radius);
              final whole = TreeCutter.notch(m, n);
              final band = TreeCutter.notch(s.band, n);
              expect(tris([band, s.below, s.aboveWood, s.leaves]), tris([whole]),
                  reason: '${k.name} v$v y$y a$a d$d: muesca');
              final f0 = TreeCutter.fell(whole, n);
              final f1 = TreeCutter.fell(band, n);
              expect(f1.leaves.indices, isEmpty);
              expect(tris([f1.stump, s.below]), tris([f0.stump]),
                  reason: '${k.name} v$v: tocón');
              expect(tris([f1.wood, s.aboveWood]), tris([f0.wood]),
                  reason: '${k.name} v$v: madera de arriba');
              expect(tris([s.leaves]), tris([f0.leaves]),
                  reason: '${k.name} v$v: hojas');
              // Lo que se rehace por golpe es una parte chica del árbol.
              expect(s.band.triangleCount, lessThan(m.triangleCount ~/ 4));
              cases++;
            }
          }
        }
      }
    }
    expect(cases, greaterThan(20));
  });
}
