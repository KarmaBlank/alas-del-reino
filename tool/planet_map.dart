// Dibuja el planeta entero como mapa (proyección equirectangular) para
// revisar el generador sin abrir el juego, y mide cuánto tarda una muestra.
//
// Uso: ver tool/planet_map_test.dart. Argumentos: semilla ancho salida.png
// y, opcional, un acercamiento cuadrado: lado_en_unidades lon lat (grados).
// Con la variable MAP_ATLAS=1 arma el atlas (`worldgen.md` §17): el terreno
// sale con los puntos de interés y, en el mapa entero, se marcan los
// bordes de los continentes y cada punto de interés con un color por tipo.
import 'dart:io';
import 'dart:math' as math;
import 'dart:typed_data';

import 'package:alas_del_reino/features/planet/domain/biome.dart';
import 'package:alas_del_reino/features/planet/domain/planet_config.dart';
import 'package:alas_del_reino/features/planet/domain/terrain_sampler.dart';
import 'package:alas_del_reino/features/planet/domain/world_atlas.dart';
import 'package:alas_del_reino/features/planet/domain/worldgen/atlas_builder.dart';

void main(List<String> args) {
  final seed = args.isNotEmpty ? int.parse(args[0]) : 42;
  final width = args.length > 1 ? int.parse(args[1]) : 1024;
  final out = args.length > 2 ? args[2] : 'planet_map.png';
  final span = args.length > 3 ? double.parse(args[3]) : null;
  final height = span == null ? width ~/ 2 : width;

  var config = PlanetConfig(seed: seed);
  final withAtlas = Platform.environment['MAP_ATLAS'] == '1';
  if (withAtlas) {
    final w = Stopwatch()..start();
    config = config.withAtlas(AtlasBuilder.build(config));
    stdout.writeln('atlas: ${w.elapsedMilliseconds} ms, '
        '${config.atlas!.landmarks.length} puntos de interés');
  }
  final sampler = TerrainSampler(config);

  // Acercamiento: un cuadrado tangente a la esfera alrededor de (lon, lat).
  final lon0 = args.length > 4 ? double.parse(args[4]) * math.pi / 180 : 0.0;
  final lat0 = args.length > 5 ? double.parse(args[5]) * math.pi / 180 : 0.0;
  final center = [
    math.cos(lat0) * math.cos(lon0),
    math.sin(lat0),
    math.cos(lat0) * math.sin(lon0),
  ];
  final east = [-math.sin(lon0), 0.0, math.cos(lon0)];
  final north = [
    -math.sin(lat0) * math.cos(lon0),
    math.cos(lat0),
    -math.sin(lat0) * math.sin(lon0),
  ];
  // Unidades del mundo por píxel (para el sombreado del relieve).
  final pixel = span == null
      ? 2 * math.pi * config.radius / width
      : span / width;
  final rgb = Uint8List(width * height * 3);
  final elevations = Float64List(width * height);
  final biomes = <Biome, int>{};
  var land = 0;

  final watch = Stopwatch()..start();
  for (var j = 0; j < height; j++) {
    final lat = math.pi / 2 - (j + 0.5) / height * math.pi;
    for (var i = 0; i < width; i++) {
      final double x, y, z;
      if (span == null) {
        final lon = (i + 0.5) / width * 2 * math.pi - math.pi;
        x = math.cos(lat) * math.cos(lon);
        y = math.sin(lat);
        z = math.cos(lat) * math.sin(lon);
      } else {
        final u = ((i + 0.5) / width - 0.5) * span / config.radius;
        final v = (0.5 - (j + 0.5) / height) * span / config.radius;
        final px = center[0] + east[0] * u + north[0] * v;
        final py = center[1] + east[1] * u + north[1] * v;
        final pz = center[2] + east[2] * u + north[2] * v;
        final len = math.sqrt(px * px + py * py + pz * pz);
        x = px / len;
        y = py / len;
        z = pz / len;
      }
      final s = sampler.sample(x, y, z);
      elevations[j * width + i] = s.elevation;
      biomes[s.biome] = (biomes[s.biome] ?? 0) + 1;
      if (s.elevation > 0) land++;
      var c = s.color;
      if (s.elevation <= 0) {
        // Agua: azul más hondo cuanto más profundo.
        final depth = math.min(1.0, -s.elevation / 0.5);
        c = const LinearColor(
          0.25,
          0.55,
          0.6,
        ).lerp(const LinearColor(0.02, 0.1, 0.25), depth);
      }
      final p = (j * width + i) * 3;
      rgb[p] = _srgb(c.r);
      rgb[p + 1] = _srgb(c.g);
      rgb[p + 2] = _srgb(c.b);
    }
  }
  watch.stop();
  final total = width * height;

  // Sombreado de relieve (luz del noroeste) para ver las cordilleras.
  for (var j = 1; j < height - 1; j++) {
    for (var i = 1; i < width - 1; i++) {
      final e = elevations[j * width + i];
      if (e <= 0) continue;
      final dx = e - elevations[j * width + i - 1];
      final dy = e - elevations[(j - 1) * width + i];
      final slope = (dx + dy) * config.maxElevation / pixel;
      final shade = (1 + slope * (span == null ? 12 : 0.9)).clamp(0.55, 1.45);
      final p = (j * width + i) * 3;
      for (var k = 0; k < 3; k++) {
        rgb[p + k] = (rgb[p + k] * shade).round().clamp(0, 255);
      }
    }
  }

  final atlas = config.atlas;
  if (atlas != null && span == null) _overlay(atlas, sampler, rgb, width, height);

  File(out).writeAsBytesSync(_png(width, height, rgb));
  stdout
    ..writeln('mapa: $out ($width×$height, semilla $seed)')
    ..writeln('tierra: ${(land / total * 100).toStringAsFixed(1)} %')
    ..writeln(
      'muestra: ${(watch.elapsedMicroseconds / total).toStringAsFixed(2)} µs',
    );
  final sorted = biomes.entries.toList()
    ..sort((a, b) => b.value.compareTo(a.value));
  for (final e in sorted) {
    stdout.writeln(
      '  ${e.key.name.padRight(12)} ${(e.value / total * 100).toStringAsFixed(1)} %',
    );
  }
}

/// Bordes de los continentes y puntos de interés sobre el mapa entero.
void _overlay(WorldAtlas atlas, TerrainSampler sampler, Uint8List rgb,
    int width, int height) {
  (double, double, double) dirAt(int i, int j) {
    final lat = math.pi / 2 - (j + 0.5) / height * math.pi;
    final lon = (i + 0.5) / width * 2 * math.pi - math.pi;
    return (math.cos(lat) * math.cos(lon), math.sin(lat),
        math.cos(lat) * math.sin(lon));
  }

  final plate = Int32List(width * height);
  for (var j = 0; j < height; j++) {
    for (var i = 0; i < width; i++) {
      final (x, y, z) = dirAt(i, j);
      plate[j * width + i] = sampler.plates.continentAt(x, y, z).id;
    }
  }
  for (var j = 0; j < height - 1; j++) {
    for (var i = 0; i < width - 1; i++) {
      final k = j * width + i;
      if (plate[k] != plate[k + 1] || plate[k] != plate[k + width]) {
        for (var c = 0; c < 3; c++) {
          rgb[k * 3 + c] = 250;
        }
      }
    }
  }
  const colors = {
    LandmarkKind.spire: [255, 255, 255],
    LandmarkKind.arch: [255, 140, 0],
    LandmarkKind.waterfall: [0, 255, 255],
    LandmarkKind.flagshipIsland: [255, 0, 200],
    LandmarkKind.seaStack: [200, 120, 255],
    LandmarkKind.canyon: [255, 40, 40],
    LandmarkKind.mountainLake: [0, 120, 255],
    LandmarkKind.volcano: [255, 230, 0],
  };
  for (final l in atlas.landmarks) {
    final lat = math.asin(l.y.clamp(-1.0, 1.0));
    final lon = math.atan2(l.z, l.x);
    final ci = ((lon + math.pi) / (2 * math.pi) * width).floor();
    final cj = ((math.pi / 2 - lat) / math.pi * height).floor();
    final col = colors[l.kind]!;
    for (var dj = -1; dj <= 1; dj++) {
      for (var di = -1; di <= 1; di++) {
        final i = (ci + di) % width, j = cj + dj;
        if (j < 0 || j >= height) continue;
        final k = (j * width + i) * 3;
        rgb[k] = col[0];
        rgb[k + 1] = col[1];
        rgb[k + 2] = col[2];
      }
    }
  }
  final names = [
    for (final c in atlas.continents.plates) '${c.id}:${c.character.name}',
  ];
  stdout.writeln('continentes: ${names.join(' ')} (inicio ${atlas.continents.startId})');
}

int _srgb(double linear) {
  final v = linear <= 0.0031308
      ? linear * 12.92
      : 1.055 * math.pow(linear, 1 / 2.4) - 0.055;
  return (v * 255).round().clamp(0, 255);
}

List<int> _png(int w, int h, Uint8List rgb) {
  final raw = BytesBuilder();
  for (var j = 0; j < h; j++) {
    raw.addByte(0);
    raw.add(Uint8List.sublistView(rgb, j * w * 3, (j + 1) * w * 3));
  }
  final out = BytesBuilder()..add([137, 80, 78, 71, 13, 10, 26, 10]);
  void chunk(String type, List<int> data) {
    final len = ByteData(4)..setUint32(0, data.length);
    final body = [...type.codeUnits, ...data];
    final crc = ByteData(4)..setUint32(0, _crc32(body));
    out
      ..add(len.buffer.asUint8List())
      ..add(body)
      ..add(crc.buffer.asUint8List());
  }

  final ihdr = ByteData(13)
    ..setUint32(0, w)
    ..setUint32(4, h)
    ..setUint8(8, 8)
    ..setUint8(9, 2);
  chunk('IHDR', ihdr.buffer.asUint8List());
  chunk('IDAT', ZLibCodec().encode(raw.toBytes()));
  chunk('IEND', const []);
  return out.toBytes();
}

int _crc32(List<int> data) {
  var c = 0xffffffff;
  for (final b in data) {
    c ^= b;
    for (var k = 0; k < 8; k++) {
      c = (c & 1) != 0 ? 0xedb88320 ^ (c >>> 1) : c >>> 1;
    }
  }
  return c ^ 0xffffffff;
}
