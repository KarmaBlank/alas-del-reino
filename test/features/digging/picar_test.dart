import 'dart:math' as math;
import 'dart:typed_data';

import 'package:alas_del_reino/features/digging/data/dig_base.dart';
import 'package:alas_del_reino/features/digging/data/dig_chunk_mesher.dart';
import 'package:alas_del_reino/features/digging/domain/dig_lattice.dart';
import 'package:alas_del_reino/features/digging/domain/dig_materials.dart';
import 'package:alas_del_reino/features/digging/domain/dig_ops.dart';
import 'package:alas_del_reino/features/digging/domain/voxel_grid.dart';
import 'package:alas_del_reino/features/inventory/domain/item_catalog.dart';
import 'package:alas_del_reino/features/inventory/domain/recipes.dart';
import 'package:alas_del_reino/features/planet/domain/biome.dart';
import 'package:alas_del_reino/features/planet/data/terrain_patch_builder.dart';
import 'package:alas_del_reino/features/planet/domain/planet_config.dart';
import 'package:alas_del_reino/features/planet/domain/terrain_lod.dart';
import 'package:alas_del_reino/features/planet/domain/terrain_sampler.dart';
import 'package:alas_del_reino/features/vegetation/data/grass_tile_data.dart';
import 'package:alas_del_reino/features/vegetation/domain/grass_tile_grid.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

const _r = 12500.0;

/// Un punto del suelo plano de radio [_r] en la dirección (x, y, z).
Vector3 _surface(double x, double y, double z) =>
    Vector3(x, y, z).normalized() * _r;

/// Puntos de muestra alrededor de [c] (en una caja de ±0,8 u).
List<Vector3> _samples(Vector3 c) {
  final rnd = math.Random(7);
  return [
    for (var k = 0; k < 200; k++)
      c +
          Vector3(rnd.nextDouble() - 0.5, rnd.nextDouble() - 0.5,
                  rnd.nextDouble() - 0.5) *
              1.6,
  ];
}

double _f(Vector3 p, Iterable<DigOp> ops) =>
    DigOps.densityWith(_r, p.x, p.y, p.z, ops);

void main() {
  group('Rejilla (picar.md §2)', () {
    test('claves de columna, cubito y trozo van y vuelven', () {
      for (final (face, i, j) in [(0, 0, 0), (3, 12345, 99999), (5, 131071, 7)]) {
        final c = VoxelGrid.columnKey(face, i, j);
        expect(VoxelGrid.faceOfColumn(c), face);
        expect(VoxelGrid.iOf(c), i);
        expect(VoxelGrid.jOf(c), j);
        for (final l in [-1024, -3, 0, 200, 3071]) {
          final cell = VoxelGrid.cellKey(c, l);
          expect(VoxelGrid.columnOf(cell), c);
          expect(VoxelGrid.layerOf(cell), l);
        }
        final k = VoxelGrid.chunkOfColumn(c);
        expect(VoxelGrid.faceOfChunk(k), face);
        expect(VoxelGrid.ciOf(k), i ~/ VoxelGrid.chunk);
        expect(VoxelGrid.cjOf(k), j ~/ VoxelGrid.chunk);
      }
    });

    test('la dirección de una columna vuelve a la misma columna', () {
      for (final (face, i, j) in [
        (0, 65536, 65536),
        (1, 10, 131000),
        (4, 70000, 3000),
        (5, 131071, 0),
      ]) {
        final c = VoxelGrid.columnKey(face, i, j);
        expect(VoxelGrid.columnAt(VoxelGrid.columnDirection(c)), c);
      }
    });

    test('capas: la natural de arriba contiene el suelo', () {
      const r = 12500.0;
      final top = VoxelGrid.naturalTop(r, r + 3.07);
      expect(VoxelGrid.layerBottom(r, top), lessThanOrEqualTo(r + 3.07));
      expect(VoxelGrid.layerBottom(r, top + 1), greaterThan(r + 3.07));
      expect(VoxelGrid.layerAt(r, r + 3.07), top);
    });

    test('los trozos de alrededor solo cruzan el borde si hace falta', () {
      final c = VoxelGrid.columnKey(2, 1000 * 16 + 8, 500 * 16 + 8);
      expect(VoxelGrid.chunksAround(c, 4), hasLength(1));
      expect(VoxelGrid.chunksAround(c, 12), hasLength(9));
      expect(VoxelGrid.chunksAround(c, 12),
          contains(VoxelGrid.chunkOfColumn(c)));
    });
  });

  group('Materiales (picar.md §3)', () {
    test('perfil de la pradera: pasto, tierra y piedra', () {
      expect(DigRules.natural(Biome.meadow, 0), DigMaterial.sod);
      expect(DigRules.natural(Biome.meadow, 3), DigMaterial.soil);
      expect(DigRules.natural(Biome.meadow, 9), DigMaterial.stone);
      expect(DigRules.natural(Biome.beach, 2), DigMaterial.sand);
      expect(DigRules.natural(Biome.snow, 0), DigMaterial.snow);
      expect(DigRules.natural(Biome.swamp, 1), DigMaterial.mud);
      expect(DigRules.natural(Biome.cliffs, 0), DigMaterial.stone);
    });

    test('la piedra aguanta 3 golpes y da piedra', () {
      expect(DigRules.hits(DigMaterial.stone), 3);
      expect(DigRules.hits(DigMaterial.soil), 1);
      expect(DigRules.yieldOf(DigMaterial.stone), Items.piedra);
      expect(DigRules.yieldOf(DigMaterial.sod), DigItems.tierra);
      expect(DigRules.yieldOf(DigMaterial.air), isNull);
    });

    test('lo que da cada material se puede volver a poner', () {
      // Las menas (§14) no se ponen: sus objetos se funden o van a la
      // obra (`estaciones.md` §2).
      const ores = {
        DigMaterial.copper,
        DigMaterial.iron,
        DigMaterial.crystal,
        DigMaterial.coal,
      };
      for (final m in DigMaterial.values) {
        final item = DigRules.yieldOf(m);
        if (item == null || ores.contains(m)) continue;
        expect(DigItems.isBlock(item), isTrue, reason: item);
        expect(Items.isKnown(item), isTrue, reason: item);
      }
    });

    test('el pico existe y se craftea', () {
      expect(Items.of(DigItems.pico).kind, ItemKind.tool);
      expect(Items.reserved, isNot(contains(DigItems.pico)));
      expect(Recipes.byId(DigItems.pico), isNotNull);
    });
  });

  group('Densidad (picar.md §2)', () {
    final c = _surface(0.3, 1, 0.2);

    test('cavar resta una esfera redonda y no toca lo lejano', () {
      final op = DigOp.dig(c);
      expect(_f(c, [op]), closeTo(-DigOps.pickAmount, 1e-4));
      final far = c + Vector3(1, 0, 0);
      expect(_f(far, [op]), _f(far, const []));
      // Redondo: igual a la misma distancia en cualquier dirección.
      final up = c.normalized();
      final side = up.cross(Vector3(1, 0, 0)).normalized();
      final w1 = op.weight(c.x + side.x * 0.2, c.y + side.y * 0.2,
          c.z + side.z * 0.2);
      final w2 = op.weight(c.x + up.x * 0.2, c.y + up.y * 0.2, c.z + up.z * 0.2);
      expect(w1, closeTo(w2, 1e-6));
    });

    test('restar y sumar lo mismo es reversible', () {
      final ops = [
        DigOp.dig(c),
        DigOp.dig(c + Vector3(0.1, 0, 0)),
        DigOp.add(c + Vector3(0.1, 0, 0), DigMaterial.soil),
        DigOp.add(c, DigMaterial.soil),
      ];
      for (final p in _samples(c)) {
        expect(_f(p, ops), closeTo(_f(p, const []), 1e-9));
      }
    });

    test('aplanar deja el plano en el centro', () {
      final plane = _r - 0.3;
      final op = DigOp.flat(c, plane);
      final d = c.normalized();
      final s = DigOps.surfaceBelow(
          (r) => DigOps.densityWith(_r, d.x * r, d.y * r, d.z * r, [op]),
          _r + 2,
          _r - 3);
      expect(s, closeTo(plane, 0.02));
    });

    test('el material: lo sumado arriba, el perfil abajo', () {
      DigMaterial nat(int d) => DigRules.natural(Biome.meadow, d);
      expect(DigOps.materialAt(0.2, DigMaterial.sand, nat), DigMaterial.sand);
      expect(DigOps.materialAt(-0.01, DigMaterial.sand, nat), DigMaterial.sod);
      expect(DigOps.materialAt(-1.5, null, nat), DigMaterial.stone);
    });
  });

  group('Operaciones (picar.md §4)', () {
    final c = _surface(-0.4, 0.2, 1);

    test('una operación va y vuelve en JSON', () {
      for (final op in [
        DigOp.dig(c),
        DigOp.add(c, DigMaterial.sand),
        DigOp.flat(c, _r - 0.2),
      ]) {
        expect(DigOp.fromList(op.toList()), op);
      }
      expect(DigOp.fromList([9, 0, 0, 0, 1, 1, 0, 0]), isNull);
      expect(DigOp.fromList([0, 0, 0, 0, 99, 1, 0, 0]), isNull);
    });

    test('el guardado va y vuelve', () {
      final a = DigOps(_r)
        ..push(DigOp.dig(c))
        ..push(DigOp.add(c, DigMaterial.stone));
      final b = DigOps(_r)..loadJson(a.toJson());
      expect(b.done, a.done);
      expect(b.opsFor(VoxelGrid.chunkOfColumn(VoxelGrid.columnAt(c / _r))),
          hasLength(2));
    });

    test('el orden del anfitrión da lo mismo en dos máquinas', () {
      final rnd = math.Random(3);
      final host = DigOps(_r);
      final msgs = <Map<String, Object?>>[];
      for (var k = 0; k < 30; k++) {
        final p = c +
            Vector3(rnd.nextDouble(), rnd.nextDouble(), rnd.nextDouble()) *
                0.6;
        final op = k % 3 == 2
            ? DigOp.add(p, DigMaterial.soil)
            : k % 5 == 4
                ? DigOp.flat(p, _r - 0.1)
                : DigOp.dig(p);
        final n = host.push(op);
        msgs.add(DigOps.message(n, op));
      }
      DigOps replay(List<Map<String, Object?>> order) {
        final g = DigOps(_r);
        for (final m in order) {
          g.confirm((m['n']! as num).toInt(), DigOp.fromList(m['op'])!);
        }
        return g;
      }

      final inOrder = replay(msgs);
      final shuffled = replay([...msgs, ...msgs.take(5)]..shuffle(rnd));
      expect(shuffled.done, inOrder.done);
      expect(inOrder.done, host.done);
      for (final p in _samples(c)) {
        expect(_f(p, shuffled.done), _f(p, host.done));
      }
    });

    test('lo que pide el invitado queda pendiente hasta que confirman', () {
      final guest = DigOps(_r)..pushPending('b-0', DigOp.dig(c));
      expect(guest.pendingCount, 1);
      expect(guest.all, hasLength(1));
      guest.confirm(0, DigOp.dig(c), id: 'b-0');
      expect(guest.pendingCount, 0);
      expect(guest.length, 1);
    });

    test('la v1 de cubitos se migra a esferas', () {
      final col = VoxelGrid.columnAt(c / _r);
      final top = VoxelGrid.layerAt(_r, _r - 0.01);
      final dug = VoxelGrid.cellKey(col, top);
      final put = VoxelGrid.cellKey(col, top + 3);
      // Un pozo de 4 cubitos y un cubito puesto en el aire.
      final ops = DigOps.migrateV1({
        'v': 1,
        'c': [
          dug, DigMaterial.air.index, //
          put, DigMaterial.stone.index,
          for (var l = 1; l <= 3; l++) ...[
            VoxelGrid.cellKey(col, top - l),
            DigMaterial.air.index,
          ],
        ],
      }, _r, baseAt: (_) => _r);
      expect(ops, hasLength(5));
      expect(ops[0].kind, DigOpKind.dig);
      expect(ops[1].kind, DigOpKind.add);
      expect(ops[1].material, DigMaterial.stone);
      // El centro del cubito picado queda hueco; el puesto, sólido.
      final dc = VoxelGrid.columnDirection(col) *
          (VoxelGrid.layerBottom(_r, top) + VoxelGrid.layer / 2);
      final pc = VoxelGrid.columnDirection(col) *
          (VoxelGrid.layerBottom(_r, top + 3) + VoxelGrid.layer / 2);
      expect(_f(dc, ops), lessThan(0));
      expect(_f(pc, ops), greaterThan(0));
      // El pozo queda hueco de arriba abajo, sin tapones entre cubitos.
      final dir = VoxelGrid.columnDirection(col);
      for (var r = VoxelGrid.layerBottom(_r, top - 3) + 0.05;
          r < _r;
          r += 0.02) {
        expect(_f(dir * r, ops), lessThan(0), reason: '${_r - r}');
      }
      expect(DigOps.migrateV1({'v': 1, 'c': 'basura'}, _r), isEmpty);
    });
  });

  group('Física (picar.md §6)', () {
    test('una criatura que cae en un cráter queda sobre el fondo', () {
      final c = _surface(0.7, -0.2, 0.5);
      final d = c.normalized();
      final ops = [DigOp.dig(c), DigOp.dig(c - d * 0.2)];
      double ground(double from) => DigOps.surfaceBelow(
          (r) => DigOps.densityWith(_r, d.x * r, d.y * r, d.z * r, ops),
          from,
          _r - 3)!;
      final bottom = ground(_r + 3.6);
      expect(bottom, lessThan(_r - 0.2));
      expect(bottom, greaterThan(_r - 0.75));
      // Cae a paso fijo desde 2 u de alto hasta posarse.
      var r = _r + 2, v = 0.0;
      for (var k = 0; k < 600; k++) {
        v -= 9.8 / 60;
        r += v / 60;
        final g = ground(math.max(r, bottom) + 0.35);
        if (r <= g) {
          r = g;
          v = 0;
        }
      }
      expect(r, closeTo(bottom, 1e-3));
      // Enterrado, sube al techo del sólido.
      expect(ground(_r - 1), closeTo(bottom, 1e-3));
    });
  });

  group('Hierba (picar.md §1)', () {
    test('las más cercanas van al shader y la esfera las contiene', () {
      final c = _surface(-0.6, 0.3, 0.7);
      final up = c.normalized();
      final side = up.cross(Vector3(0, 1, 0)).normalized();
      final ops = DigOps(_r);
      for (var k = 0; k < 20; k++) {
        ops.push(DigOp.dig(c + side * (k * 0.4)));
      }
      ops.push(DigOp.dig(c + side * 40)); // lejos
      final near = ops.nearest(c);
      expect(near, hasLength(DigOps.shaderSlots));
      expect(near.first, ops.done.first);
      expect(near, isNot(contains(ops.done.last)));
      final h = DigOps.shaderHoles(near);
      expect(h.holes, hasLength(DigOps.shaderSlots));
      final b = Vector3(h.bound.x, h.bound.y, h.bound.z);
      for (final hole in h.holes) {
        expect(hole.w, closeTo(DigOps.pickRadius + DigOps.bladeMargin, 1e-6));
        // La esfera cubre el hoyo y su fundido.
        expect(b.distanceTo(Vector3(hole.x, hole.y, hole.z)) + hole.w + 0.15,
            lessThanOrEqualTo(h.bound.w + 1e-3));
      }
      expect(DigOps.shaderHoles(const []).bound.w, 0);
      // Las matas: solo muy cerca del hoyo (R + 0,1 u).
      expect(ops.bareAt(c + side * 40 + up * 0.4, margin: 0.1), isTrue);
      expect(ops.bareAt(c + side * 40 + up * 0.5, margin: 0.1), isFalse);
      // Las que recorta el shader ya no esconden teselas enteras; las
      // demás sí.
      final inShader = near.toSet();
      expect(ops.bareAt(c, except: inShader), isFalse);
      expect(ops.bareAt(c + side * 40, except: inShader), isTrue);
      // Sin ninguna en el shader, el comportamiento de antes.
      expect(ops.bareAt(c), isTrue);
    });

    test('no crece en lo picado, aplanado o sumado; sí más allá', () {
      final c = _surface(0.2, 0.9, -0.4);
      final up = c.normalized();
      final side = up.cross(Vector3(0, 0, 1)).normalized();
      final ops = DigOps(_r);
      expect(ops.bareAt(c), isFalse);
      ops.push(DigOp.dig(c));
      expect(ops.bareAt(c), isTrue);
      // Un centro de tesela un poco por debajo, al lado del hoyo.
      expect(ops.bareAt(c + side * 1.1 - up * 0.2), isTrue);
      expect(ops.bareAt(c + side * 1.4), isFalse);
      final far = c + side * 5;
      expect(ops.bareAt(far), isFalse);
      ops.push(DigOp.flat(far, _r - 0.1));
      expect(ops.bareAt(far + side * 1.2), isTrue);
      final other = c - side * 5;
      final guest = DigOps(_r)..pushPending('b-0', DigOp.add(other, DigMaterial.soil));
      expect(guest.bareAt(other), isTrue);
    });
  });

  group('Hierba escondida (picar.md §1)', () {
    test('la tesela escondida se entierra entera, sin ejes nulos', () {
      const config = PlanetConfig(seed: 42);
      final sampler = TerrainSampler(config);
      final grid = GrassTileGrid(
          radius: config.radius,
          maxLevel: config.maxLevel,
          patchResolution: config.patchResolution);
      Float32List? d;
      for (var t = 0; d == null && t < 4000; t += 37) {
        d = buildGrassTile(sampler, grid,
            grid.id(2, grid.tilesPerSide ~/ 3 + t, grid.tilesPerSide ~/ 2 + t));
      }
      expect(d, isNotNull);
      final before = Float32List.fromList(d!);
      final m = buriedGrassTransform(d);
      expect(d, before); // no toca los datos de la tesela
      // Los ejes (de donde el shader saca «arriba» y la pendiente) siguen.
      for (var k = 0; k < 12; k++) {
        expect(m[k], d[k]);
      }
      final origin = Vector3(d[12], d[13], d[14]);
      final buried = Vector3(m[12], m[13], m[14]);
      expect(origin.length - buried.length,
          closeTo(grassBuryDepth, 0.01));
      // Bajo el hoyo más hondo y el parche hundido.
      expect(grassBuryDepth, greaterThan(VoxelGrid.sink + 1));
    });
  });

  group('Retícula y malla (picar.md §5)', () {
    test('el parche hundido conserva las normales del suelo natural', () {
      final sampler = TerrainSampler(const PlanetConfig(seed: 42));
      final cfg = sampler.config;
      // Un parche fino y un trozo que cae adentro.
      const key = PatchKey(2, 10, 300, 310);
      final res = cfg.patchResolution;
      final plain = buildTerrainPatch(sampler, key, res);
      final mid = key.size / 2;
      final dir = VoxelGrid.direction(2, key.u0 + mid, key.v0 + mid);
      final chunk = VoxelGrid.chunkOfColumn(VoxelGrid.columnAt(dir));
      final sunk = buildTerrainPatch(sampler, key, res, sinkChunks: {chunk});
      var lowered = 0;
      final n = (res + 1) * (res + 1);
      for (var v = 0; v < n; v++) {
        final a = Vector3(plain.positions[v * 3], plain.positions[v * 3 + 1],
            plain.positions[v * 3 + 2]);
        final b = Vector3(sunk.positions[v * 3], sunk.positions[v * 3 + 1],
            sunk.positions[v * 3 + 2]);
        if (a.length - b.length > 1) lowered++;
        for (var k = 0; k < 3; k++) {
          expect(sunk.normals[v * 3 + k],
              closeTo(plain.normals[v * 3 + k], 1e-6));
        }
      }
      expect(lowered, greaterThan(0));
    });

    test('la interpolación sigue los dos triángulos del parche', () {
      final l = DigLattice(maxLevel: 10, patchResolution: 32);
      expect(l.uvStep, closeTo(2 / 32768, 1e-15));
      final (a, s) = l.locate(l.uOf(100) + l.uvStep * 0.25);
      expect(a, 100);
      expect(s, closeTo(0.25, 1e-6));
      expect(DigLattice.interp(0, 1, 2, 3, 0, 0), 0);
      expect(DigLattice.interp(0, 1, 2, 3, 1, 1), 3);
      expect(DigLattice.interp(0, 1, 2, 3, 0.5, 0.5), closeTo(1.5, 1e-12));
      final (w00, w10, w01, w11) = DigLattice.weights(0.7, 0.6);
      expect(w00 + w10 + w01 + w11, closeTo(1, 1e-12));
    });

    test('un trozo del planeta real: liso sin operaciones, hoyo con una', () {
      final base = DigBase.of(const PlanetConfig(seed: 42));
      final chunk = VoxelGrid.chunkKey(2, 3000, 3100);
      final flat = buildDigChunk(base, chunk, const [], 0);
      expect(flat.triangleCount, greaterThan(400));
      // Sin operaciones la malla sigue el suelo natural.
      final face = VoxelGrid.faceOfChunk(chunk);
      for (var k = 0; k < flat.positions.length; k += 3 * 17) {
        final p = flat.origin +
            Vector3(flat.positions[k], flat.positions[k + 1],
                flat.positions[k + 2]);
        final len = p.length;
        final f = VoxelGrid.faceUv(p / len);
        expect(f.face, face);
        final ground = base.radiusAt(f.face, f.u, f.v);
        // Lo de abajo de la falda del borde (`cuevas_v2.md` §13.12).
        if ((len - ground + digHemDepth(1)).abs() < 3e-3) continue;
        expect(len, closeTo(ground, 0.08));
      }
      // Un hoyo en el centro baja vértices.
      final i = VoxelGrid.ciOf(chunk) * VoxelGrid.chunk + 8;
      final j = VoxelGrid.cjOf(chunk) * VoxelGrid.chunk + 8;
      final dir = VoxelGrid.columnDirection(VoxelGrid.columnKey(face, i, j));
      final f = VoxelGrid.faceUv(dir);
      final c = dir * base.radiusAt(f.face, f.u, f.v);
      final dug = buildDigChunk(base, chunk, [DigOp.dig(c)], 0);
      var deepest = 0.0;
      for (var k = 0; k < dug.positions.length; k += 3) {
        final p = dug.origin +
            Vector3(
                dug.positions[k], dug.positions[k + 1], dug.positions[k + 2]);
        final ff = VoxelGrid.faceUv(p.normalized());
        deepest = math.max(
            deepest, base.radiusAt(ff.face, ff.u, ff.v) - p.length);
      }
      expect(deepest, greaterThan(0.12));
      expect(dug.normals.length, dug.positions.length);
      // Sin vecinos, el borde queda en el suelo natural (sin rendija) y lo
      // de adentro sube digLift.
      final i0 = VoxelGrid.ciOf(chunk) * VoxelGrid.chunk;
      final uEdge = VoxelGrid.edge(i0);
      var onEdge = 0;
      for (var k = 0; k < flat.positions.length; k += 3) {
        final p = flat.origin +
            Vector3(flat.positions[k], flat.positions[k + 1],
                flat.positions[k + 2]);
        final ff = VoxelGrid.faceUv(p.normalized());
        if ((ff.u - uEdge).abs() > 1e-9) continue;
        final h = p.length - base.radiusAt(ff.face, ff.u, ff.v);
        if ((h + digHemDepth(1)).abs() < 3e-3) continue;
        onEdge++;
        expect(p.length, closeTo(base.radiusAt(ff.face, ff.u, ff.v), 2e-3));
      }
      expect(onEdge, greaterThan(4));
      // Origen en la rejilla (costuras sin rendijas de redondeo).
      for (final x in [dug.origin.x, dug.origin.y, dug.origin.z]) {
        expect(x % originGrid, 0);
      }
      // Lejos del hoyo no hay caras que miren hacia abajo (el borde no
      // deja cuadros sin área volteados).
      for (var t = 0; t < dug.indices.length; t += 3) {
        Vector3 at(int k) => dug.origin +
            Vector3(dug.positions[k * 3], dug.positions[k * 3 + 1],
                dug.positions[k * 3 + 2]);
        final a = at(dug.indices[t]), b = at(dug.indices[t + 1]),
            cc = at(dug.indices[t + 2]);
        final nrm = (b - a).cross(cc - a);
        if (nrm.length < 1e-9 || a.distanceTo(c) < 1) continue;
        // La falda del borde es vertical (`cuevas_v2.md` §13.12).
        bool hem(Vector3 p) {
          final g = VoxelGrid.faceUv(p.normalized());
          final h = p.length - base.radiusAt(g.face, g.u, g.v);
          return (h + digHemDepth(1)).abs() < 3e-3;
        }

        if (hem(a) || hem(b) || hem(cc)) continue;
        expect(nrm.normalized().dot(a.normalized()), greaterThan(0.3));
      }
      expect(dug.uvs.length, dug.positions.length ~/ 3 * 2);
    });

    test('las paredes de un túnel son de tierra, no del pasto', () {
      final base = DigBase.of(const PlanetConfig(seed: 42));
      final chunk = VoxelGrid.chunkKey(2, 3000, 3100);
      final face = VoxelGrid.faceOfChunk(chunk);
      final i = VoxelGrid.ciOf(chunk) * VoxelGrid.chunk + 8;
      final j = VoxelGrid.cjOf(chunk) * VoxelGrid.chunk + 8;
      final dir = VoxelGrid.columnDirection(VoxelGrid.columnKey(face, i, j));
      final f = VoxelGrid.faceUv(dir);
      final top = base.radiusAt(f.face, f.u, f.v);
      final side = dir.cross(Vector3(0, 1, 0)).normalized();
      // Picando hacia adelante y abajo, como en 1.ª persona.
      final ops = [
        for (var k = 0; k < 5; k++)
          DigOp.dig(dir * (top - 0.08 - 0.12 * k) + side * (0.12 * k)),
      ];
      final m = buildDigChunk(base, chunk, ops, 0);
      final g = base.at(f.face, f.u, f.v).color;
      var walls = 0;
      for (var k = 0; k < m.positions.length ~/ 3; k++) {
        final p = m.origin +
            Vector3(m.positions[k * 3], m.positions[k * 3 + 1],
                m.positions[k * 3 + 2]);
        final dug = ops.fold(0.0, (w, o) => math.max(w, o.weight(p.x, p.y, p.z)));
        if (dug < 0.25) continue;
        walls++;
        // Ni un vértice cavado con el verde del pasto.
        final cr = m.colors[k * 4], cg = m.colors[k * 4 + 1];
        expect((cr - g.r).abs() + (cg - g.g).abs(), greaterThan(0.05));
        expect(cg, lessThan(cr + 0.05)); // tierra: no más verde que roja
      }
      expect(walls, greaterThan(10));
    });

    test('una duna real: hoyo de arena y borde sin dobleces', () {
      // Duna del interior del mundo 1 (meseta pintada de arena).
      final base = DigBase.of(const PlanetConfig(seed: 1));
      final d0 = Vector3(0.9199986211338924, -0.28552634096712354,
              -0.2684720576254864)
          .normalized();
      double nat(Vector3 p) {
        final f = VoxelGrid.faceUv(p.normalized());
        return base.radiusAt(f.face, f.u, f.v);
      }

      final f0 = VoxelGrid.faceUv(d0);
      final g0 = base.at(f0.face, f0.u, f0.v);
      expect(DigRules.layer(g0.biome, g0.color, 2), DigMaterial.sand);
      final t0 = d0 * nat(d0);
      final e1 = d0.cross(Vector3(0, 0, 1)).normalized(), e2 = d0.cross(e1);
      for (var k = 0; k < 4; k++) {
        // 5 golpes en el mismo hoyo, desde cada lado, como en 1.ª persona.
        final s = e1 * math.cos(k * math.pi / 2) + e2 * math.sin(k * math.pi / 2);
        final ops = <DigOp>[];
        final eye0 = t0 - s * 1.4;
        final eye = eye0.normalized() * (nat(eye0) + 1.6);
        final look = (s * math.cos(0.6) - d0 * math.sin(0.6))..normalize();
        for (var hit = 0; hit < 5; hit++) {
          for (var j = 0; j < 200; j++) {
            final p = eye + look * (j * 0.03);
            if (DigOps.densityWith(nat(p), p.x, p.y, p.z, ops) > 0) {
              ops.add(DigOp.dig(p + look * 0.08));
              break;
            }
          }
        }
        expect(ops.length, 5);
        final chunks = <int>{
          for (final o in ops)
            for (final a in [-0.6, 0.0, 0.6])
              for (final b in [-0.6, 0.0, 0.6])
                () {
                  final f = VoxelGrid.faceUv(
                      (o.center + e1 * a + e2 * b).normalized());
                  return VoxelGrid.chunkAtUv(f.face, f.u, f.v);
                }(),
        };
        int sides(int c) {
          final face = VoxelGrid.faceOfChunk(c);
          final a = VoxelGrid.ciOf(c), b = VoxelGrid.cjOf(c);
          bool has(int aa, int bb) =>
              chunks.contains(VoxelGrid.chunkKey(face, aa, bb));
          return (has(a - 1, b) ? DigSides.lowI : 0) |
              (has(a + 1, b) ? DigSides.highI : 0) |
              (has(a, b - 1) ? DigSides.lowJ : 0) |
              (has(a, b + 1) ? DigSides.highJ : 0);
        }

        var sand = 0;
        for (final c in chunks) {
          final m = buildDigChunk(base, c, ops, sides(c));
          Vector3 at(int v) => m.origin +
              Vector3(m.positions[v * 3], m.positions[v * 3 + 1],
                  m.positions[v * 3 + 2]);
          double far(Vector3 p) =>
              ops.map((o) => o.center.distanceTo(p)).reduce(math.min);
          // Lejos del hoyo nada mira hacia abajo (ni caras ni normales).
          for (var t = 0; t < m.indices.length; t += 3) {
            final a = at(m.indices[t]), b = at(m.indices[t + 1]),
                cc = at(m.indices[t + 2]);
            final n = (b - a).cross(cc - a);
            if (n.length < 1e-9 || far(a) < 0.6) continue;
            expect(n.normalized().dot(a.normalized()), greaterThan(-0.3));
          }
          for (var v = 0; v < m.positions.length ~/ 3; v++) {
            final p = at(v);
            if (far(p) > 0.7) {
              final nn = Vector3(m.normals[v * 3], m.normals[v * 3 + 1],
                  m.normals[v * 3 + 2]);
              expect(nn.dot(p.normalized()), greaterThan(0.5));
            }
            // Las paredes del hoyo: arena del color de la duna.
            final dug = ops.fold(
                0.0, (w, o) => math.max(w, o.weight(p.x, p.y, p.z)));
            if (dug < 0.5) continue;
            final f = VoxelGrid.faceUv(p.normalized());
            final top = base.at(f.face, f.u, f.v).color;
            expect(m.colors[v * 4], closeTo(top.r, 0.02));
            expect(m.colors[v * 4 + 2], closeTo(top.b, 0.02));
            sand++;
          }
        }
        expect(sand, greaterThan(10));
      }
    });
  });
}
