import 'dart:math' as math;

import 'package:alas_del_reino/features/digging/data/dig_base.dart';
import 'package:alas_del_reino/features/digging/data/dig_cave_job.dart';
import 'package:alas_del_reino/features/digging/data/dig_chunk_mesher.dart';
import 'package:alas_del_reino/features/digging/domain/cave_field.dart';
import 'package:alas_del_reino/features/digging/domain/dig_caves.dart';
import 'package:alas_del_reino/features/digging/domain/dig_ops.dart';
import 'package:alas_del_reino/features/digging/domain/voxel_grid.dart';
import 'package:alas_del_reino/features/planet/domain/planet_config.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

import 'cuevas_test.dart' show components;

/// Las cuevas v2 (`cuevas_v2.md` §11).
void main() {
  const config = PlanetConfig(seed: 42);
  final base = DigBase.of(config);
  final sea = config.radius;
  final field = CaveField(42, sea);
  double wetGround(Vector3 d) {
    final f = VoxelGrid.faceUv(d);
    final g = base.at(f.face, f.u, f.v);
    return g.wet ? sea : g.radius;
  }

  double ground(Vector3 d) {
    final f = VoxelGrid.faceUv(d);
    return base.radiusAt(f.face, f.u, f.v);
  }

  // Un lugar de tierra alta (el de la foto de la red, región (0, 25, 25)).
  late final Vector3 up;
  {
    Vector3? found;
    for (var a = 20; a < 40 && found == null; a++) {
      final u = -1 + (a + 0.5) * 2 / 48, v = -1 + 25.5 * 2 / 48;
      if (base.radiusAt(0, u, v) > sea + 20) {
        found = VoxelGrid.direction(0, u, v);
      }
    }
    up = found!;
  }
  final e1 = up.cross(Vector3(0, 0, 1)).normalized();
  final e2 = up.cross(e1).normalized();

  // Un bloque de 100 × 100 u en el plano, de 12 a 80 u bajo el suelo, de a
  // 1,25 u: hueco o roca.
  const step = 1.25, half = 40, depthN = 55;
  const n = 2 * half + 1;
  final air = List.filled(n * n * depthN, false);
  var hollow = 0;
  for (var a = 0; a < n; a++) {
    for (var b = 0; b < n; b++) {
      final dir =
          (up * sea + e1 * ((a - half) * step) + e2 * ((b - half) * step))
              .normalized();
      final g = ground(dir);
      for (var d = 0; d < depthN; d++) {
        final p = dir * (g - 12 - d * step);
        final h = field.density(p.x, p.y, p.z, g) <= 0;
        air[(d * n + b) * n + a] = h;
        if (h) hollow++;
      }
    }
  }

  test('es determinista: la misma semilla da el mismo campo', () {
    final other = CaveField(42, sea);
    final r = math.Random(3);
    for (var k = 0; k < 400; k++) {
      final dir =
          (up * sea +
                  e1 * (r.nextDouble() * 200 - 100) +
                  e2 * (r.nextDouble() * 200 - 100))
              .normalized();
      final g = ground(dir);
      final p = dir * (g - 14 - r.nextDouble() * 66);
      expect(other.air(p.x, p.y, p.z, g), field.air(p.x, p.y, p.z, g));
    }
    // Otra semilla, otras cuevas.
    final third = CaveField(43, sea);
    var differ = 0;
    for (var k = 0; k < 200; k++) {
      final dir =
          (up * sea +
                  e1 * (r.nextDouble() * 200 - 100) +
                  e2 * (r.nextDouble() * 200 - 100))
              .normalized();
      final g = ground(dir);
      final p = dir * (g - 30);
      if ((third.air(p.x, p.y, p.z, g) > 0) !=
          (field.air(p.x, p.y, p.z, g) > 0)) {
        differ++;
      }
    }
    expect(differ, greaterThan(5));
  });

  test('la rejilla del isolate da lo mismo que el punto suelto', () {
    final p0 = up * (ground(up) - 35);
    final lattice = CaveLattice(
      field,
      p0.x - 3,
      p0.y - 3,
      p0.z - 3,
      p0.x + 3,
      p0.y + 3,
      p0.z + 3,
    );
    final r = math.Random(4);
    for (var k = 0; k < 200; k++) {
      final p =
          p0 +
          Vector3(
            r.nextDouble() * 5.6 - 2.8,
            r.nextDouble() * 5.6 - 2.8,
            r.nextDouble() * 5.6 - 2.8,
          );
      final g = ground(p.normalized());
      expect(
        lattice.air(p.x, p.y, p.z, g),
        closeTo(field.air(p.x, p.y, p.z, g), 1e-9),
      );
    }
  });

  test('hay cavernas grandes y el hueco es una parte razonable', () {
    final frac = hollow / air.length;
    expect(frac, inInclusiveRange(0.05, 0.3));
    // La corrida horizontal más larga de hueco: una caverna de 15 u o más.
    var run = 0;
    for (var d = 0; d < depthN; d++) {
      for (var b = 0; b < n; b++) {
        var cur = 0;
        for (var a = 0; a < n; a++) {
          if (air[(d * n + b) * n + a]) {
            cur++;
            run = math.max(run, cur);
          } else {
            cur = 0;
          }
        }
      }
    }
    expect(run * step, greaterThanOrEqualTo(15));
  });

  test('los túneles conectan: el hueco grande es casi todo una pieza', () {
    final comp = List.filled(air.length, -1);
    var biggest = 0;
    var id = 0;
    for (var i = 0; i < air.length; i++) {
      if (!air[i] || comp[i] >= 0) continue;
      var size = 0;
      final st = [i];
      comp[i] = id;
      while (st.isNotEmpty) {
        final c = st.removeLast();
        size++;
        final a = c % n, b = (c ~/ n) % n, d = c ~/ (n * n);
        for (final (da, db, dd) in const [
          (1, 0, 0),
          (-1, 0, 0),
          (0, 1, 0),
          (0, -1, 0),
          (0, 0, 1),
          (0, 0, -1),
        ]) {
          final aa = a + da, bb = b + db, d2 = d + dd;
          if (aa < 0 ||
              bb < 0 ||
              d2 < 0 ||
              aa >= n ||
              bb >= n ||
              d2 >= depthN) {
            continue;
          }
          final k = (d2 * n + bb) * n + aa;
          if (air[k] && comp[k] < 0) {
            comp[k] = id;
            st.add(k);
          }
        }
      }
      biggest = math.max(biggest, size);
      id++;
    }
    expect(biggest / hollow, greaterThan(0.4));
  });

  test('la superficie no se agujerea: arriba de 14 u, macizo (fuera de '
      'las entradas, §13.7)', () {
    final r = math.Random(5);
    var checked = 0;
    for (var k = 0; k < 3000; k++) {
      final dir =
          (up * sea +
                  e1 * (r.nextDouble() * 400 - 200) +
                  e2 * (r.nextDouble() * 400 - 200))
              .normalized();
      final g = ground(dir);
      final depth = r.nextDouble() * CaveField.top;
      final p = dir * (g - depth);
      if (field.entrancesNear(p.x, p.y, p.z).isNotEmpty) continue;
      checked++;
      expect(field.density(p.x, p.y, p.z, g), closeTo(depth, 1e-3));
    }
    expect(checked, greaterThan(2500));
    // Y bajo la roca dura tampoco hay nada.
    for (var k = 0; k < 500; k++) {
      final dir =
          (up * sea +
                  e1 * (r.nextDouble() * 400 - 200) +
                  e2 * (r.nextDouble() * 400 - 200))
              .normalized();
      final g = ground(dir);
      final p = dir * (g - CaveField.bottom - r.nextDouble() * 10);
      expect(field.density(p.x, p.y, p.z, g), greaterThan(0));
    }
  });

  test('nunca hay cuevas bajo el mar abierto', () {
    var checked = 0;
    final r = math.Random(6);
    for (var k = 0; k < 20000 && checked < 300; k++) {
      final d = Vector3(
        r.nextDouble() * 2 - 1,
        r.nextDouble() * 2 - 1,
        r.nextDouble() * 2 - 1,
      ).normalized();
      final f = VoxelGrid.faceUv(d);
      final g = base.at(f.face, f.u, f.v);
      if (!g.wet || g.radius > sea) continue;
      checked++;
      for (var depth = 14.0; depth < 80; depth += 5) {
        final p = d * (g.radius - depth);
        expect(field.air(p.x, p.y, p.z, g.radius), lessThan(0));
      }
    }
    expect(checked, greaterThan(50));
  });

  test('picar sigue funcionando sobre la densidad nueva', () {
    // Un punto de roca junto a una caverna: picarlo lo vuelve hueco.
    Vector3? rock;
    final r = math.Random(7);
    for (var k = 0; k < 20000 && rock == null; k++) {
      final dir =
          (up * sea +
                  e1 * (r.nextDouble() * 100 - 50) +
                  e2 * (r.nextDouble() * 100 - 50))
              .normalized();
      final g = ground(dir);
      final p = dir * (g - 20 - r.nextDouble() * 40);
      final a = field.air(p.x, p.y, p.z, g);
      if (a < -0.5 && a > -1.0) rock = p;
    }
    expect(rock, isNotNull);
    final g = ground(rock!.normalized());
    expect(
      DigOps.densityWith(g, rock.x, rock.y, rock.z, const [], caves: field),
      greaterThan(0),
    );
    final op = DigOp.carve(rock);
    expect(
      DigOps.densityWith(g, rock.x, rock.y, rock.z, [op], caves: field),
      lessThan(0),
    );
    // Y la sección que lo contiene se re-malla distinta.
    final f = VoxelGrid.faceUv(rock.normalized());
    final chunk = VoxelGrid.chunkAtUv(f.face, f.u, f.v);
    final s = VoxelGrid.sectionOfLayer(
      ((rock.length - sea) / VoxelGrid.layer).floor(),
    );
    final key = VoxelGrid.sectionKey(chunk, s);
    final before = buildDigSection(base, field, key, const [], 15);
    final after = buildDigSection(base, field, key, [op], 15);
    expect(after.triangleCount, isNot(before.triangleCount));
  });

  for (final st in [1, 2]) {
    test('las secciones vecinas comparten la costura (sin rendija), '
        'resolución $st', () {
      // Una columna con cueva: soldar los vértices por posición y contar las
      // aristas sueltas lejos del borde del trozo (no debería haber).
      int? chunk;
      var secs = <int>[];
      for (var a = -20; a <= 20 && chunk == null; a += 2) {
        final dir = (up * sea + e1 * (a * 3.0)).normalized();
        final f = VoxelGrid.faceUv(dir);
        final k = VoxelGrid.chunkAtUv(f.face, f.u, f.v);
        final g = ground(dir);
        final list = [
          for (final s in sectionsBetween(sea, g - 70, g - 16))
            VoxelGrid.sectionKey(k, s),
        ];
        final meshes = [
          for (final s in list)
            buildDigSection(base, field, s, const [], 15, stride: st),
        ];
        final full = meshes.where((m) => !m.isEmpty).length;
        if (full >= 2) {
          chunk = k;
          secs = list;
        }
      }
      expect(chunk, isNotNull);
      final merged = mergeDigMeshes(chunk!, [
        for (final s in secs)
          buildDigSection(base, field, s, const [], 15, stride: st),
      ]);
      final pos = merged.positions;
      final weld = <String, int>{};
      int id(int v) {
        String q(double x) => (x * 1000).round().toString();
        final key =
            '${q(pos[v * 3])},${q(pos[v * 3 + 1])},${q(pos[v * 3 + 2])}';
        return weld[key] ??= weld.length;
      }

      final edges = <(int, int), int>{};
      final idx = merged.indices;
      for (var t = 0; t < idx.length; t += 3) {
        for (var e = 0; e < 3; e++) {
          final a = id(idx[t + e]), b = id(idx[t + (e + 1) % 3]);
          final k = a < b ? (a, b) : (b, a);
          edges[k] = (edges[k] ?? 0) + 1;
        }
      }
      // Las aristas sueltas solo pueden estar en el borde del trozo (donde
      // sigue el vecino del costado), nunca entre dos secciones.
      final face = VoxelGrid.faceOfChunk(chunk);
      final center = VoxelGrid.direction(
        face,
        VoxelGrid.edge(VoxelGrid.ciOf(chunk) * 16 + 8),
        VoxelGrid.edge(VoxelGrid.cjOf(chunk) * 16 + 8),
      );
      final (c1, c2) = (center.cross(Vector3(0, 0, 1)).normalized(), null);
      var inner = 0;
      final pts = <int, Vector3>{};
      for (var v = 0; v < pos.length ~/ 3; v++) {
        pts[id(v)] =
            Vector3(pos[v * 3], pos[v * 3 + 1], pos[v * 3 + 2]) + merged.origin;
      }
      for (final e in edges.entries) {
        if (e.value != 1) continue;
        final p = pts[e.key.$1]!;
        final f = VoxelGrid.faceUv(p.normalized());
        final i =
            ((f.u + 1) / VoxelGrid.cellSize).floor() -
            VoxelGrid.ciOf(chunk) * 16;
        final j =
            ((f.v + 1) / VoxelGrid.cellSize).floor() -
            VoxelGrid.cjOf(chunk) * 16;
        // La celda sale de la posición del vértice (aproximada): el borde
        // del trozo, con una celda de margen.
        if (i <= 1 || j <= 1 || i >= 14 || j >= 14) continue;
        inner++;
      }
      expect(c1, isNotNull);
      expect(c2, isNull);
      expect(inner, 0);
    });
  }

  test('lo que la ocupación descarta no tiene cueva', () {
    final keys = <int>[];
    for (var a = -6; a <= 6; a += 2) {
      for (var b = -6; b <= 6; b += 3) {
        final dir = (up * sea + e1 * (a * 4.0) + e2 * (b * 4.0)).normalized();
        final f = VoxelGrid.faceUv(dir);
        final k = VoxelGrid.chunkAtUv(f.face, f.u, f.v);
        final g = ground(dir);
        for (final s in sectionsBetween(sea, g - 75, g - 18)) {
          keys.add(VoxelGrid.sectionKey(k, s));
        }
      }
    }
    final occ = caveOccupancy((config: config, keys: keys));
    var empty = 0, full = 0;
    for (var i = 0; i < keys.length; i++) {
      final m = buildDigSection(base, field, keys[i], const [], 15);
      if (!occ[i]) {
        empty++;
        expect(m.isEmpty, isTrue, reason: 'sección ${keys[i]}');
      } else if (!m.isEmpty) {
        full++;
      }
    }
    expect(empty, greaterThan(0));
    expect(full, greaterThan(0));
  });

  test('las bocas bajan hasta las cuevas de ruido', () {
    var nets = 0, down = 0;
    for (var a = 10; a < 40; a += 4) {
      for (var b = 10; b < 40; b += 4) {
        final c = DigCaves.networkOf(42, (0, a, b), wetGround, sea, field: field);
        if (c == null) continue;
        nets++;
        if (c.descents.isEmpty) continue;
        down++;
        final goal = c.descents.first;
        final g = ground(goal.normalized());
        // Termina en un hueco del ruido, bajo los 14 u.
        expect(field.air(goal.x, goal.y, goal.z, g), greaterThan(0));
        expect(g - goal.length, greaterThan(CaveField.top));
        // Y sigue siendo una sola red.
        expect(
          components([
            for (final o in c.ops)
              if (o.kind == DigOpKind.carve) o,
          ]),
          1,
        );
      }
    }
    expect(nets, greaterThan(10));
    expect(down / nets, greaterThan(0.4));
  });

  test(
    'los puntos de piso y techo: deterministas, sobre roca y bajo hueco',
    () {
      var floors = 0, ceilings = 0;
      for (var a = -8; a <= 8; a += 2) {
        final dir = (up * sea + e1 * (a * 3.0)).normalized();
        final f = VoxelGrid.faceUv(dir);
        final k = VoxelGrid.chunkAtUv(f.face, f.u, f.v);
        final g = ground(dir);
        for (final s in sectionsBetween(sea, g - 70, g - 16)) {
          final key = VoxelGrid.sectionKey(k, s);
          final m = buildDigSection(base, field, key, const [], 15);
          final again = buildDigSection(base, field, key, const [], 15);
          expect(again.spots, m.spots);
          // A media resolución, los mismos (no saltan al cambiar).
          expect(
            buildDigSection(base, field, key, const [], 15, stride: 2).spots,
            m.spots,
          );
          for (var i = 0; i + 3 < m.spots.length; i += 4) {
            final p = Vector3(m.spots[i], m.spots[i + 1], m.spots[i + 2]);
            final pu = p.normalized();
            final gp = ground(pu);
            final floor = m.spots[i + 3] == spotFloor;
            if (floor) {
              floors++;
            } else {
              ceilings++;
            }
            final side = floor ? 1.0 : -1.0;
            // Del lado de la cueva, hueco; del otro, roca.
            final inCave = p + pu * (0.3 * side);
            final inRock = p - pu * (0.3 * side);
            expect(
              field.density(inCave.x, inCave.y, inCave.z, gp),
              lessThan(0),
            );
            expect(
              field.density(inRock.x, inRock.y, inRock.z, gp),
              greaterThan(0),
            );
            // Picar no los mueve: salen sin lo picado.
            final dug = buildDigSection(base, field, key, [
              DigOp.carve(p + pu * 0.5),
            ], 15);
            expect(dug.spots, m.spots);
          }
        }
      }
      expect(floors, greaterThan(3));
      expect(ceilings, greaterThan(3));
    },
  );

  test('media resolución: ~4 veces menos triángulos y la misma forma', () {
    var fine = 0, coarse = 0;
    for (var a = -8; a <= 8; a += 2) {
      final dir = (up * sea + e1 * (a * 3.0)).normalized();
      final f = VoxelGrid.faceUv(dir);
      final k = VoxelGrid.chunkAtUv(f.face, f.u, f.v);
      final g = ground(dir);
      for (final s in sectionsBetween(sea, g - 70, g - 16)) {
        final key = VoxelGrid.sectionKey(k, s);
        final m1 = buildDigSection(base, field, key, const [], 15);
        final m2 = buildDigSection(base, field, key, const [], 15, stride: 2);
        fine += m1.triangleCount;
        coarse += m2.triangleCount;
        // Cada vértice de la media cae cerca de la superficie del campo.
        for (var v = 0; v < m2.positions.length ~/ 3; v += 7) {
          final p =
              Vector3(
                m2.positions[v * 3],
                m2.positions[v * 3 + 1],
                m2.positions[v * 3 + 2],
              ) +
              m2.origin;
          final gp = ground(p.normalized());
          // Con el corrimiento de la pared (§7), hasta ~0,1 u más; y con
          // los cantos de la roca (§14), otro tanto.
          expect(field.density(p.x, p.y, p.z, gp).abs(), lessThan(0.85));
        }
      }
    }
    expect(fine, greaterThan(1000));
    expect(coarse / fine, inInclusiveRange(0.15, 0.35));
  });

  test('entre resoluciones, el faldón de la media tapa la rendija', () {
    // Dos secciones apiladas: abajo entera, arriba media con faldón abajo.
    // Cada arista suelta de la entera (en la costura) queda a menos de
    // 0,3 u de algún triángulo de la media.
    var checked = 0, extra = 0;
    for (var a = -20; a <= 20 && checked < 20; a += 2) {
      final dir = (up * sea + e1 * (a * 3.0)).normalized();
      final f = VoxelGrid.faceUv(dir);
      final k = VoxelGrid.chunkAtUv(f.face, f.u, f.v);
      final g = ground(dir);
      final list = sectionsBetween(sea, g - 70, g - 16).toList();
      for (var i = 0; i + 1 < list.length && checked < 20; i++) {
        final lowKey = VoxelGrid.sectionKey(k, list[i]);
        final highKey = VoxelGrid.sectionKey(k, list[i + 1]);
        final fine = buildDigSection(base, field, lowKey, const [], 15);
        final coarse = buildDigSection(
          base,
          field,
          highKey,
          const [],
          15,
          stride: 2,
          skirt: DigSides.low,
        );
        final bare = buildDigSection(
          base,
          field,
          highKey,
          const [],
          15,
          stride: 2,
        );
        if (fine.isEmpty || coarse.isEmpty) continue;
        if ((fine.touches & DigSides.high) == 0) continue;
        // El faldón nunca quita triángulos (y en total suma).
        expect(coarse.triangleCount, greaterThanOrEqualTo(bare.triangleCount));
        extra += coarse.triangleCount - bare.triangleCount;
        // Los vértices de la entera en su última capa: cerca de la media.
        final top =
            sea + (list[i + 1] * VoxelGrid.sectionLayers) * VoxelGrid.layer;
        final cp = <Vector3>[
          for (var v = 0; v < coarse.positions.length ~/ 3; v++)
            Vector3(
                  coarse.positions[v * 3],
                  coarse.positions[v * 3 + 1],
                  coarse.positions[v * 3 + 2],
                ) +
                coarse.origin,
        ];
        for (var v = 0; v < fine.positions.length ~/ 3; v++) {
          final p =
              Vector3(
                fine.positions[v * 3],
                fine.positions[v * 3 + 1],
                fine.positions[v * 3 + 2],
              ) +
              fine.origin;
          if ((p.length - top).abs() > 0.2) continue;
          var best = double.infinity;
          for (final c in cp) {
            best = math.min(best, c.distanceTo(p));
          }
          expect(best, lessThan(0.45));
          checked++;
        }
      }
    }
    expect(checked, greaterThan(5));
    expect(extra, greaterThan(0));
  });
}
