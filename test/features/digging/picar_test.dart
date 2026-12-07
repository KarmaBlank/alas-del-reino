import 'dart:typed_data';

import 'package:alas_del_reino/features/digging/data/voxel_chunk_mesher.dart';
import 'package:alas_del_reino/features/digging/domain/dig_materials.dart';
import 'package:alas_del_reino/features/digging/domain/terrain_edits.dart';
import 'package:alas_del_reino/features/digging/domain/voxel_grid.dart';
import 'package:alas_del_reino/features/inventory/domain/item_catalog.dart';
import 'package:alas_del_reino/features/inventory/domain/recipes.dart';
import 'package:alas_del_reino/features/planet/domain/biome.dart';
import 'package:flutter_test/flutter_test.dart';

/// Un trozo sintético: todo pradera plana con la capa de arriba en [top].
ChunkNature _flat(int chunk, int top) {
  const n = ChunkNature.side * ChunkNature.side;
  return ChunkNature(
    chunk: chunk,
    tops: Int32List(n)..fillRange(0, n, top),
    biomes: Uint8List(n)..fillRange(0, n, Biome.meadow.index),
    colors: Float32List(n * 3)..fillRange(0, n * 3, 0.4),
    wet: Uint8List(n),
  );
}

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
      for (final m in DigMaterial.values) {
        final item = DigRules.yieldOf(m);
        if (item == null) continue;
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

  group('Cambios (picar.md §4)', () {
    final cell = VoxelGrid.cellKey(VoxelGrid.columnKey(1, 400, 900), 7);

    test('volver a poner lo natural borra el cambio', () {
      final e = TerrainEdits();
      e.set(cell, DigMaterial.air, DigMaterial.stone);
      expect(e.at(cell), DigMaterial.air);
      expect(e.chunks, hasLength(1));
      e.set(cell, DigMaterial.stone, DigMaterial.stone);
      expect(e.at(cell), isNull);
      expect(e.chunks, isEmpty);
    });

    test('el guardado va y vuelve', () {
      final e = TerrainEdits()
        ..set(cell, DigMaterial.air, DigMaterial.stone)
        ..set(cell + 1, DigMaterial.sand, DigMaterial.air);
      final back = TerrainEdits()..loadJson(e.toJson());
      expect(back.length, 2);
      expect(back.at(cell), DigMaterial.air);
      expect(back.at(cell + 1), DigMaterial.sand);
      expect(back.inChunk(VoxelGrid.chunkOfColumn(VoxelGrid.columnOf(cell))),
          hasLength(2));
    });

    test('el mensaje de coop va y vuelve', () {
      final msg = TerrainEdits.message(cell, DigMaterial.mud);
      expect(TerrainEdits.readMessage(msg), (cell, DigMaterial.mud));
      expect(TerrainEdits.readMessage({'k': 'otro'}), isNull);
      expect(TerrainEdits.readMessage({'k': 'voxel', 'c': cell, 'm': 99}),
          isNull);
    });
  });

  group('Malla de un trozo (picar.md §5)', () {
    const r = 12500.0;
    final chunk = VoxelGrid.chunkKey(0, 4000, 4000);
    final n = _flat(chunk, 20);

    test('plano: solo las 256 tapas', () {
      final m = buildChunkMesh(n, r, (_) => null);
      expect(m.faceCount, 256);
      expect(m.positions.length, m.normals.length);
      expect(m.colors.length, m.positions.length ~/ 3 * 4);
    });

    test('un hoyo de un cubito agrega su fondo y 4 paredes', () {
      final hole = VoxelGrid.cellKey(n.column(5, 5), 20);
      final m = buildChunkMesh(
          n, r, (c) => c == hole ? DigMaterial.air : null);
      expect(m.faceCount, 256 + 4);
    });

    test('un cubito puesto encima: 5 caras nuevas y tapa la de abajo', () {
      final up = VoxelGrid.cellKey(n.column(5, 5), 21);
      final m = buildChunkMesh(
          n, r, (c) => c == up ? DigMaterial.stone : null);
      expect(m.faceCount, 256 - 1 + 5);
    });

    test('la tapa sólida sigue lo picado y lo puesto', () {
      final col = n.column(3, 3);
      expect(topSolid(n, 3, 3, (_) => null), 20);
      final dug = {
        VoxelGrid.cellKey(col, 20): DigMaterial.air,
        VoxelGrid.cellKey(col, 19): DigMaterial.air,
      };
      expect(topSolid(n, 3, 3, (c) => dug[c]), 18);
      final put = {VoxelGrid.cellKey(col, 23): DigMaterial.sand};
      expect(topSolid(n, 3, 3, (c) => put[c]), 23);
    });
  });
}
