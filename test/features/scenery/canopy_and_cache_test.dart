import 'dart:io';
import 'dart:typed_data';

import 'package:alas_del_reino/features/planet/data/terrain_patch_builder.dart';
import 'package:alas_del_reino/features/planet/domain/biome.dart';
import 'package:alas_del_reino/features/planet/domain/planet_config.dart';
import 'package:alas_del_reino/features/planet/domain/terrain_lod.dart';
import 'package:alas_del_reino/features/planet/domain/terrain_sampler.dart';
import 'package:alas_del_reino/features/scenery/data/impostor_baker.dart';
import 'package:alas_del_reino/features/scenery/data/impostor_cache.dart';
import 'package:alas_del_reino/features/scenery/data/plant_generator.dart';
import 'package:alas_del_reino/features/scenery/data/scenery_placement.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// `scenery_v2.md` §19: alfombra de copas y caché de impostores.
void main() {
  group('alfombra de copas', () {
    test('bosque tapa, prado poco, agua y roca nada', () {
      // Un punto cualquiera del mundo: la densidad cambia con el ruido,
      // así que se busca el máximo en una línea.
      var forest = 0.0, meadow = 0.0;
      for (var k = 0; k < 400; k++) {
        final p = Vector3(12500, k * 37.0, k * 11.0);
        forest = forest < canopyCover(p, Biome.forest, 20).cover
            ? canopyCover(p, Biome.forest, 20).cover
            : forest;
        final m = canopyCover(p, Biome.meadow, 20).cover;
        if (m > meadow) meadow = m;
      }
      expect(forest, greaterThan(0.95));
      expect(meadow, lessThan(forest));
      final p = Vector3(12500, 0, 0);
      expect(canopyCover(p, Biome.forest, 0.5).cover, 0, reason: 'orilla');
      expect(canopyCover(p, Biome.rock, 50).cover, 0);
      expect(canopyCover(p, Biome.deepSea, 50).cover, 0);
    });

    test('los pinares se marcan como pino', () {
      final p = Vector3(12500, 300, 40);
      expect(canopyCover(p, Biome.coldForest, 30).pine, greaterThan(0.5));
      expect(canopyCover(p, Biome.forest, 30).pine, 0);
    });

    test('el terreno lleva la cobertura en el uv, con la marca de terreno', () {
      final sampler = TerrainSampler(const PlanetConfig(seed: 42));
      const key = PatchKey(2, 3, 5, 1);
      final plain = buildTerrainPatch(sampler, key, 8);
      expect(plain.uvs, isNull);
      final mesh = buildTerrainPatch(sampler, key, 8,
          canopy: (p, s, h) => canopyCover(p, s.biome, h));
      final uv = mesh.uvs!;
      expect(uv.length, mesh.vertexCount * 2);
      for (var i = 0; i < mesh.vertexCount; i++) {
        expect(uv[i * 2], inInclusiveRange(0, 1));
        expect(uv[i * 2 + 1], inInclusiveRange(10, 11));
      }
      // La forma no cambia por llevar el uv.
      expect(mesh.positions, plain.positions);
    });
  });

  group('caché de impostores', () {
    final trees = [
      for (final p in buildPlantVariants(7))
        if (p.kind.isTree) p,
    ].take(2).toList();

    test('ida y vuelta en bytes', () {
      final a = bakeImpostors(trees, frame: 16);
      final b = decodeImpostorAtlas(encodeImpostorAtlas(a))!;
      expect([b.width, b.height, b.frame], [a.width, a.height, a.frame]);
      expect(b.color, a.color);
      expect(b.normal, a.normal);
      expect(b.tiles.length, a.tiles.length);
      expect(b.tiles[1].x, a.tiles[1].x);
      expect(b.tiles[1].radius, closeTo(a.tiles[1].radius, 1e-4));
      expect(decodeImpostorAtlas(encodeImpostorAtlas(a).sublist(0, 30)), isNull);
    });

    test('la segunda vez lee el disco y da lo mismo', () {
      final dir = Directory.systemTemp.createTempSync('impostores');
      addTearDown(() => dir.deleteSync(recursive: true));
      final first = bakeImpostorsCached(trees, frame: 16, dir: dir);
      expect(dir.listSync().whereType<File>().length, 1);
      final second = bakeImpostorsCached(trees, frame: 16, dir: dir);
      expect(second.color, first.color);
      expect(second.normal, first.normal);
    });

    test('caché corrupta, a medias o vieja: se rehornea y nunca da negro', () {
      final dir = Directory.systemTemp.createTempSync('impostores');
      addTearDown(() => dir.deleteSync(recursive: true));
      final good = bakeImpostorsCached(trees, frame: 16, dir: dir);
      expect(impostorAtlasLooksRight(good), isTrue);
      final file = dir.listSync().whereType<File>().single;
      final bytes = file.readAsBytesSync();
      final damaged = <String, List<int>>{
        'a medias': bytes.sublist(0, bytes.length ~/ 2),
        'vacía': <int>[],
        // Un byte de la imagen cambiado: la suma de control no cuadra.
        'corrupta': [...bytes]..[bytes.length - 100] ^= 0xff,
        // La imagen de color en negro con la cabecera rehecha: pasa la
        // suma de control pero no la revisión del atlas.
        'negra': () {
          final a = decodeImpostorAtlas(Uint8List.fromList(bytes))!;
          a.color.setAll(0, [
            for (var i = 0; i < a.color.length; i++) i % 4 == 3 ? a.color[i] : 0
          ]);
          return encodeImpostorAtlas(a);
        }(),
        // Otra versión del horneado.
        'vieja': [...bytes]..[7] ^= 0x01,
      };
      for (final MapEntry(key: why, value: data) in damaged.entries) {
        file.writeAsBytesSync(data);
        final again = bakeImpostorsCached(trees, frame: 16, dir: dir);
        expect(impostorAtlasLooksRight(again), isTrue, reason: why);
        expect(again.color, good.color, reason: why);
        // Y quedó una caché buena en el disco.
        expect(
            decodeImpostorAtlas(file.readAsBytesSync(),
                frame: 16, tiles: trees.length),
            isNotNull,
            reason: why);
      }
    });

    test('no se usa una caché de otra vista o de otros árboles', () {
      final a = encodeImpostorAtlas(bakeImpostors(trees, frame: 16));
      expect(decodeImpostorAtlas(a, frame: 16, tiles: trees.length), isNotNull);
      expect(decodeImpostorAtlas(a, frame: 32), isNull);
      expect(decodeImpostorAtlas(a, tiles: trees.length + 1), isNull);
    });

    test('la huella cambia si cambia el árbol o la vista', () {
      final h = impostorFingerprint(trees, 16);
      expect(impostorFingerprint(trees, 16), h);
      expect(impostorFingerprint(trees, 32), isNot(h));
      expect(impostorFingerprint(trees.reversed.toList(), 16), isNot(h));
      final other = [
        for (final p in buildPlantVariants(8))
          if (p.kind.isTree) p,
      ].take(2).toList();
      expect(impostorFingerprint(other, 16), isNot(h));
    });
  });
}
