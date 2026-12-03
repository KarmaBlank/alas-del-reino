import 'dart:math' as math;

import 'package:flutter_scene/noise.dart';

import 'biome.dart';
import 'planet_config.dart';
import 'worldgen/biome_table.dart';
import 'worldgen/terrain_spline.dart';
import 'worldgen/world_shape.dart';

/// Lo que el planeta "es" en un punto de su superficie.
class TerrainSample {
  const TerrainSample({
    required this.elevation,
    required this.moisture,
    required this.biome,
    required this.color,
  });

  /// Altura normalizada en [-1, 1]. 0 es el nivel del mar.
  final double elevation;

  /// Humedad en [0, 1].
  final double moisture;

  final Biome biome;
  final LinearColor color;
}

/// Los valores "climáticos" de un punto (`worldgen.md` §2).
class Climate {
  const Climate({
    required this.continentalness,
    required this.erosion,
    required this.weirdness,
    required this.temperature,
    required this.humidity,
  });

  final double continentalness;
  final double erosion;

  /// Rareza: de aquí salen picos y valles; sus ceros son los cauces.
  final double weirdness;
  final double temperature;
  final double humidity;

  /// Picos y valles: −1 en el fondo de un valle, 1 en una cresta.
  double get peaksValleys => 1 - (3 * weirdness.abs() - 2).abs();
}

/// Generador del planeta (v2, multi-ruido): dirección unitaria → terreno.
///
/// Unos pocos ruidos grandes (continentalidad, erosión, rareza,
/// temperatura y humedad) pasan por las curvas de [WorldShape] y la tabla
/// de [BiomeTable]. Todas las frecuencias están en unidades del mundo, así
/// que lomas, valles y cordilleras miden lo mismo con cualquier radio.
///
/// Es determinista: la misma [PlanetConfig.seed] da el mismo planeta en
/// cualquier máquina, que es lo que permite el multijugador sin enviar el
/// mundo por la red.
class TerrainSampler {
  TerrainSampler(this.config) {
    final s = config.seed;
    FastNoiseLite fbm(int seed, double wavelength, int octaves) =>
        FastNoiseLite(seed: s * 31 + seed)
          ..noiseType = NoiseType.openSimplex2
          ..fractalType = FractalType.fbm
          ..octaves = octaves
          ..frequency = 1 / wavelength;
    _continents = fbm(1, 2600, 4);
    _warp = FastNoiseLite(seed: s * 31 + 2)
      ..domainWarpType = DomainWarpType.openSimplex2
      ..domainWarpAmp = 260
      ..frequency = 1 / 1500;
    _erosion = fbm(3, 1300, 3);
    _weirdness = fbm(4, 900, 3);
    _temperature = fbm(5, 2200, 3);
    _humidity = fbm(6, 1500, 3);
    _islands = fbm(7, 320, 3);
    _rivers = fbm(8, 1400, 2);
    _lakes = FastNoiseLite(seed: s * 31 + 9)..frequency = 1 / 140;
    _hills = fbm(10, 110, 4);
    _jagged = FastNoiseLite(seed: s * 31 + 11)
      ..fractalType = FractalType.ridged
      ..octaves = 4
      ..frequency = 1 / 70;
    _knolls = fbm(12, 19, 4);
    _detail = fbm(13, 28, 3);
  }

  final PlanetConfig config;

  late final FastNoiseLite _continents;
  late final FastNoiseLite _warp;
  late final FastNoiseLite _erosion;
  late final FastNoiseLite _weirdness;
  late final FastNoiseLite _temperature;
  late final FastNoiseLite _humidity;
  late final FastNoiseLite _islands;
  late final FastNoiseLite _rivers;
  late final FastNoiseLite _lakes;
  late final FastNoiseLite _hills;
  late final FastNoiseLite _jagged;
  late final FastNoiseLite _knolls;
  late final FastNoiseLite _detail;

  /// Hasta dónde llega la playa sobre el agua, en unidades del mundo.
  static const beachTop = 0.14;

  /// Arreglo reutilizable para las curvas (evita crear uno por muestra).
  final _axes = List<double>.filled(ClimateAxis.count, 0);

  /// Los ruidos climáticos en la dirección (x, y, z) de la esfera unitaria.
  Climate climate(double x, double y, double z) {
    final r = config.radius;
    final wx = x * r, wy = y * r, wz = z * r;
    // Deformar las coordenadas da costas con bahías y penínsulas.
    final w = _warp.domainWarp3(wx, wy, wz);
    // Los polos son más fríos: casquetes y bosques fríos hacia el norte y
    // el sur, praderas cálidas en el ecuador.
    final latitude = math.pow(y.abs(), 1.5).toDouble();
    return Climate(
      continentalness: _continents.getNoise3(w.x, w.y, w.z) * 1.6 - 0.02,
      erosion: _erosion.getNoise3(wx, wy, wz) * 1.7,
      weirdness: _weirdness.getNoise3(wx, wy, wz) * 2.2,
      temperature:
          _temperature.getNoise3(wx, wy, wz) * 0.7 + 0.35 - latitude * 0.9,
      humidity: _humidity.getNoise3(wx, wy, wz) * 1.6,
    );
  }

  /// La forma grande del terreno (continentes, cordilleras, islas), sin
  /// lomas, ríos ni lagos, en unidades del mundo. Sirve para saber si un
  /// punto es mar abierto o agua encerrada entre tierras.
  double _broadHeight(Climate c, double wx, double wy, double wz) {
    _axes[ClimateAxis.continentalness] = c.continentalness;
    _axes[ClimateAxis.erosion] = c.erosion;
    _axes[ClimateAxis.peaksValleys] = c.peaksValleys;
    var h = WorldShape.offset.at(_axes);

    // Riscos en las crestas de las cordilleras.
    final jag = WorldShape.jaggedness.at(_axes);
    if (jag > 0) {
      h += (_jagged.getNoise3(wx, wy, wz) + 1) * 0.5 * jag;
    }

    // Islas: en mar medio, algunos montes asoman sobre el agua.
    final sea =
        _smoothstep(-0.05, -0.2, c.continentalness) *
        _smoothstep(-0.75, -0.45, c.continentalness);
    if (sea > 0) {
      final n = _islands.getNoise3(wx, wy, wz);
      h += _smoothstep(0.18, 0.5, n) * sea * 20;
    }
    return h;
  }

  /// Cuánto oleaje del mar llega a este punto, de 0 a 1. Mar abierto: 1.
  /// Lagos y ríos (agua rodeada de tierra): 0, quietos. Cerca de la costa
  /// del mar el oleaje se va apagando, como en el agua baja de verdad.
  double swell(double x, double y, double z) {
    final r = config.radius;
    final broad = _broadHeight(climate(x, y, z), x * r, y * r, z * r);
    return 1 - _smoothstep(-2.2, -0.14, broad);
  }

  /// Altura normalizada en el punto (x, y, z) de la esfera unitaria: 1 es
  /// [PlanetConfig.maxElevation] sobre el mar.
  double elevation(double x, double y, double z) =>
      _height(climate(x, y, z), x, y, z) / config.maxElevation;

  /// Altura sobre el nivel del mar, en unidades del mundo.
  double _height(Climate c, double x, double y, double z) {
    final r = config.radius;
    final wx = x * r, wy = y * r, wz = z * r;
    final top = config.maxElevation;
    var h = _broadHeight(c, wx, wy, wz);
    if (h <= 0) return math.max(h, -top);

    // Relieve a escala del viajero, apagado en la costa (sin islotes). En
    // terreno abrupto, más.
    final coast = _smoothstep(0.0, 0.84, h);
    final rugged = 1 - _smoothstep(0.1, 0.55, c.erosion);
    h += _hills.getNoise3(wx, wy, wz) * coast * (1.0 + 3.0 * rugged);
    h += _knolls.getNoise3(wx, wy, wz) * 1.0 * coast;

    // Ríos por el fondo de los valles (ceros de la rareza), a nivel del
    // mar. Solo donde "llueve" lo bastante; si no, queda un valle seco.
    final flow = _smoothstep(-0.15, 0.15, _rivers.getNoise3(wx, wy, wz));
    if (flow > 0) {
      // Más anchos cuanto más cerca del mar.
      final width =
          0.024 + 0.024 * (1 - _smoothstep(0.0, 0.5, c.continentalness));
      final bank = -0.84 + math.max(0.0, c.weirdness.abs() - width) * 36;
      final riverBed = bank + (1 - flow) * 400;
      if (riverBed < h) h = riverBed;
    }

    // Lagos en las llanuras: hunden algunos bajos bajo el nivel del mar.
    if (h > 0 && h < 8.4) {
      // Solo en tierras llanas y gastadas.
      final carve =
          _smoothstep(0.55, 0.72, _lakes.getNoise3(wx, wy, wz)) *
          _smoothstep(0.0, 0.4, c.erosion);
      final fade = 1 - h / 8.4;
      h = _lerp(h, -1.1, carve * fade);
    }
    return math.min(h, top);
  }

  /// Distancia del centro a lo primero sólido en esa dirección: el suelo,
  /// o el agua si el suelo queda bajo el nivel del mar.
  double surfaceRadius(double x, double y, double z) {
    final e = elevation(x, y, z);
    return config.radius + (e > 0 ? e : 0) * config.maxElevation;
  }

  TerrainSample sample(double x, double y, double z) {
    final c = climate(x, y, z);
    final h = _height(c, x, y, z);
    final r = config.radius;
    final grain = _detail.getNoise3(x * r, y * r, z * r);
    final humidity = c.humidity.clamp(-1.0, 1.0);
    final land = BiomeTable.pick(
      // Más frío cuanto más alto: cumbres nevadas.
      c.temperature - math.max(h, 0) * 0.013,
      humidity,
      math.max(h, 0),
    );

    final Biome biome;
    LinearColor color;
    if (h < -7) {
      biome = Biome.deepSea;
    } else if (h < 0) {
      biome = Biome.shallowSea;
    } else if (h < beachTop) {
      biome = Biome.beach;
    } else {
      biome = land.biome;
    }

    if (h < 0) {
      color = BiomePalette.shallowSea.lerp(
        BiomePalette.deepSea,
        _smoothstep(0, 11, -h),
      );
    } else {
      color = land.color;
      // Acantilados: costa alta y poco erosionada.
      final cliff =
          _smoothstep(-0.25, -0.55, c.erosion) *
          _smoothstep(0.12, 0.0, c.continentalness) *
          _smoothstep(1, 4, h);
      color = color.lerp(BiomePalette.cliffs, cliff);
      color = BiomePalette.beach.lerp(
        color,
        _smoothstep(beachTop * 0.4, beachTop, h),
      );
    }
    return TerrainSample(
      elevation: h / config.maxElevation,
      moisture: (humidity + 1) * 0.5,
      biome: biome,
      color: color.scale(1 + grain * 0.12),
    );
  }

  static double _lerp(double a, double b, double t) => a + (b - a) * t;

  static double _smoothstep(double e0, double e1, double x) {
    final t = ((x - e0) / (e1 - e0)).clamp(0.0, 1.0);
    return t * t * (3 - 2 * t);
  }
}
