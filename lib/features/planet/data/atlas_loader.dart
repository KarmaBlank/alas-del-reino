import 'dart:io';
import 'dart:isolate';

import '../domain/planet_config.dart';
import '../domain/terrain_sampler.dart';
import '../domain/world_atlas.dart';
import '../domain/worldgen/atlas_builder.dart';

/// Arma el atlas de una semilla (`worldgen.md` §15): las 6 caras del cubo
/// en isolates a la vez y el armado final en otro. Lo guarda en disco por
/// semilla y versión: la segunda carga del mismo mundo lo lee.
abstract final class AtlasLoader {
  static Future<WorldAtlas> load(PlanetConfig config) async {
    final bare = config.withAtlas(null);
    final file = _cacheFile(config);
    try {
      if (file != null && file.existsSync()) {
        final bytes = file.readAsBytesSync();
        final data = bytes.buffer.asFloat64List(
            bytes.offsetInBytes, bytes.lengthInBytes ~/ 8);
        final atlas = WorldAtlas.decode(data, config.seed, config.radius,
            TerrainSampler(bare).plates);
        if (atlas != null) return atlas;
      }
    } catch (_) {
      // Caché rota: se vuelve a armar.
    }
    final faces = await Future.wait([
      for (var f = 0; f < 6; f++)
        Isolate.run(() => AtlasBuilder.proposeFace(bare, f)),
    ]);
    final encoded = await Isolate.run(() => AtlasBuilder.assemble(
          bare,
          [for (final f in faces) ...f],
        ).encode());
    try {
      file?.parent.createSync(recursive: true);
      file?.writeAsBytesSync(encoded.buffer.asUint8List(
          encoded.offsetInBytes, encoded.lengthInBytes));
    } catch (_) {
      // Sin caché no pasa nada.
    }
    return WorldAtlas.decode(encoded, config.seed, config.radius,
        TerrainSampler(bare).plates)!;
  }

  static File? _cacheFile(PlanetConfig c) {
    try {
      final dir = Directory.systemTemp.path;
      return File('$dir${Platform.pathSeparator}alas_atlas'
          '${Platform.pathSeparator}s${c.seed}_r${c.radius.round()}'
          '_v${WorldAtlas.version}.bin');
    } catch (_) {
      return null;
    }
  }
}

