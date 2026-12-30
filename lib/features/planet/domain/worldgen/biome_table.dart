import 'dart:math' as math;
import 'dart:typed_data';

import '../biome.dart';

/// Un bioma de tierra y el "clima" donde se da mejor.
class BiomePoint {
  const BiomePoint(
    this.biome,
    this.color, {
    required this.temperature,
    required this.humidity,
    required this.altitude,
  });

  final Biome biome;
  final LinearColor color;

  /// Temperatura ya corregida por altura, en [-1, 1].
  final double temperature;

  /// Humedad en [-1, 1].
  final double humidity;

  /// Altura sobre el mar, en unidades del mundo.
  final double altitude;
}

/// Resultado de elegir bioma: el más cercano y el color mezclado de los
/// vecinos (así no hay bordes duros entre biomas).
class BiomeBlend {
  const BiomeBlend(this.biome, this.color);
  final Biome biome;
  final LinearColor color;
}

/// La tabla de biomas de tierra (`worldgen.md` §2 y §5). Se elige por
/// cercanía en (temperatura, humedad, altura), como el generador
/// multi-ruido, pero con biomas y números propios.
abstract final class BiomeTable {
  static const land = [
    BiomePoint(
      Biome.meadow,
      BiomePalette.meadow,
      temperature: 0.1,
      humidity: 0,
      altitude: 2,
    ),
    BiomePoint(
      Biome.meadow,
      BiomePalette.lushMeadow,
      temperature: 0.05,
      humidity: 0.32,
      altitude: 2,
    ),
    BiomePoint(
      Biome.dryGrass,
      BiomePalette.dryGrass,
      temperature: 0.45,
      humidity: -0.35,
      altitude: 2,
    ),
    BiomePoint(
      Biome.plateau,
      BiomePalette.plateau,
      temperature: 0.4,
      humidity: -0.5,
      altitude: 25,
    ),
    BiomePoint(
      Biome.forest,
      BiomePalette.forest,
      temperature: 0.15,
      humidity: 0.55,
      altitude: 4,
    ),
    BiomePoint(
      Biome.swamp,
      BiomePalette.swamp,
      temperature: 0.35,
      humidity: 0.75,
      altitude: 0,
    ),
    BiomePoint(
      Biome.coldForest,
      BiomePalette.coldForest,
      temperature: -0.4,
      humidity: 0.35,
      altitude: 10,
    ),
    BiomePoint(
      Biome.tundra,
      BiomePalette.tundra,
      temperature: -0.5,
      humidity: -0.3,
      altitude: 8,
    ),
    BiomePoint(
      Biome.hills,
      BiomePalette.hills,
      temperature: 0.05,
      humidity: 0,
      altitude: 25,
    ),
    BiomePoint(
      Biome.rock,
      BiomePalette.rock,
      temperature: -0.1,
      humidity: 0,
      altitude: 70,
    ),
    BiomePoint(
      Biome.snow,
      BiomePalette.snow,
      temperature: -0.95,
      humidity: 0,
      altitude: 85,
    ),
  ];

  /// Cuántas unidades de altura equivalen a un paso de temperatura o
  /// humedad (más chico: la altura pesa más).
  static const _altitudeScale = 35.0;

  /// Qué tan suave es el paso de un bioma a otro (más grande, más mezcla).
  static const _softness = 0.13;

  static final _d2 = Float64List(land.length);

  static BiomeBlend pick(double temperature, double humidity, double altitude) {
    final d2 = _d2;
    var nearest = 0;
    for (var i = 0; i < land.length; i++) {
      final p = land[i];
      final dt = temperature - p.temperature;
      final dh = humidity - p.humidity;
      final da = (altitude - p.altitude) / _altitudeScale;
      d2[i] = dt * dt + dh * dh + da * da;
      if (d2[i] < d2[nearest]) nearest = i;
    }
    // Pesos relativos al más cercano: nunca se anulan todos.
    var r = 0.0, g = 0.0, b = 0.0, total = 0.0;
    for (var i = 0; i < land.length; i++) {
      final w = math.exp(-(d2[i] - d2[nearest]) / (_softness * _softness));
      final c = land[i].color;
      r += c.r * w;
      g += c.g * w;
      b += c.b * w;
      total += w;
    }
    return BiomeBlend(
      land[nearest].biome,
      LinearColor(r / total, g / total, b / total),
    );
  }
}
