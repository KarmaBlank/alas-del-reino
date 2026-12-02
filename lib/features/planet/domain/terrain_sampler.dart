import 'dart:math' as math;

import 'package:flutter_scene/noise.dart';

import 'biome.dart';
import 'planet_config.dart';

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

  /// Humedad en [0, 1]: decide prado seco, prado verde o bosque.
  final double moisture;

  final Biome biome;
  final LinearColor color;
}

/// Función pura: dirección unitaria desde el centro → terreno.
///
/// Es determinista: la misma [PlanetConfig.seed] da el mismo planeta en
/// cualquier máquina (nativa), que es lo que permite el multijugador sin
/// enviar el mundo por la red.
class TerrainSampler {
  TerrainSampler(this.config) {
    final s = config.seed;
    // Las frecuencias están pensadas para un planeta de radio 500. Los
    // rasgos locales (lomas, colinas, lagos) se escalan para medir lo mismo
    // en el mundo; los continentes crecen un poco (raíz) y hay más.
    final local = config.scale;
    final broad = math.sqrt(config.scale);
    _continents = FastNoiseLite(seed: s)
      ..noiseType = NoiseType.openSimplex2
      ..fractalType = FractalType.fbm
      ..octaves = 4
      ..frequency = 1.1 * broad;
    _warp = FastNoiseLite(seed: s + 1)
      ..domainWarpType = DomainWarpType.openSimplex2
      ..domainWarpAmp = 0.35 / broad
      ..frequency = 1.5 * broad;
    _hills = FastNoiseLite(seed: s + 2)
      ..fractalType = FractalType.fbm
      ..octaves = 5
      ..frequency = 4.5 * local;
    _ridges = FastNoiseLite(seed: s + 3)
      ..fractalType = FractalType.ridged
      ..octaves = 5
      ..frequency = 2.2 * local;
    _lakes = FastNoiseLite(seed: s + 4)..frequency = 3.5 * local;
    _moisture = FastNoiseLite(seed: s + 5)
      ..fractalType = FractalType.fbm
      ..octaves = 3
      ..frequency = 2.0 * broad;
    _detail = FastNoiseLite(seed: s + 6)
      ..fractalType = FractalType.fbm
      ..octaves = 3
      ..frequency = 18 * local;
    _knolls = FastNoiseLite(seed: s + 7)
      ..fractalType = FractalType.fbm
      ..octaves = 4
      ..frequency = 26 * local;
  }

  final PlanetConfig config;

  late final FastNoiseLite _continents;
  late final FastNoiseLite _warp;
  late final FastNoiseLite _hills;
  late final FastNoiseLite _ridges;
  late final FastNoiseLite _lakes;
  late final FastNoiseLite _moisture;
  late final FastNoiseLite _detail;
  late final FastNoiseLite _knolls;

  /// Umbral superior de la playa (en elevación normalizada).
  static const beachTop = 0.005;

  /// La forma grande del terreno (continentes, colinas, montañas), sin
  /// los detalles chicos ni los lagos. Sirve para saber si un punto es mar
  /// abierto o agua encerrada entre tierras.
  double _broadElevation(double x, double y, double z) {
    // Deformar las coordenadas rompe el aspecto "redondito" del ruido y da
    // costas con bahías y penínsulas.
    final w = _warp.domainWarp3(x, y, z);
    final continent = _continents.getNoise3(w.x, w.y, w.z);

    var e = continent * 1.1 + 0.06; // sesgo leve hacia tierra firme
    e += _hills.getNoise3(x, y, z) * 0.16;

    // Montañas solo en el corazón de los continentes.
    final mountainMask = _smoothstep(0.15, 0.55, continent);
    if (mountainMask > 0) {
      final ridge = (_ridges.getNoise3(x, y, z) + 1) * 0.5;
      e += mountainMask * ridge * 0.5;
    }

    e = e.clamp(-1.0, 1.0);

    // Las tierras bajas se aplanan en llanuras; las altas conservan relieve.
    if (e > 0) e = math.pow(e, 1.35).toDouble();
    return e;
  }

  /// Cuánto oleaje del mar llega a este punto, de 0 a 1. Mar abierto: 1.
  /// Lagos (agua rodeada de tierra): 0, quietos. Cerca de la costa del mar
  /// el oleaje se va apagando, como en el agua baja de verdad.
  double swell(double x, double y, double z) =>
      1 - _smoothstep(-0.08, -0.005, _broadElevation(x, y, z));

  /// Altura normalizada en el punto (x, y, z) de la esfera unitaria.
  double elevation(double x, double y, double z) {
    var e = _broadElevation(x, y, z);

    // Lomas y ondulaciones a escala del viajero: sin esto, de cerca las
    // llanuras serían planas como una mesa. Se apagan en la costa para no
    // llenar el mar de islotes.
    if (e > 0) {
      final coast = _smoothstep(0.0, 0.03, e);
      e = math.min(1.0, e + _knolls.getNoise3(x, y, z) * 0.035 * coast);
    }

    // Lagos interiores: hundir algunas llanuras bajo el nivel del mar.
    if (e > 0 && e < 0.3) {
      final carve = _smoothstep(0.45, 0.65, _lakes.getNoise3(x, y, z));
      final fade = 1 - e / 0.3;
      e = _lerp(e, -0.04, carve * fade);
    }
    return e;
  }

  /// Distancia del centro a lo primero sólido en esa dirección: el suelo,
  /// o el agua si el suelo queda bajo el nivel del mar.
  double surfaceRadius(double x, double y, double z) {
    final e = elevation(x, y, z);
    return config.radius + (e > 0 ? e : 0) * config.maxElevation;
  }

  TerrainSample sample(double x, double y, double z) {
    final e = elevation(x, y, z);
    final m = ((_moisture.getNoise3(x, y, z) + 1) * 0.5).clamp(0.0, 1.0);
    final grain = _detail.getNoise3(x, y, z);
    return TerrainSample(
      elevation: e,
      moisture: m,
      biome: classify(e, m),
      color: _color(e, m).scale(1 + grain * 0.12),
    );
  }

  static Biome classify(double e, double m) {
    if (e < -0.25) return Biome.deepSea;
    if (e < 0) return Biome.shallowSea;
    if (e < beachTop) return Biome.beach;
    if (e > 0.86) return Biome.snow;
    if (e > 0.62) return Biome.rock;
    if (e > 0.42) return Biome.hills;
    if (m > 0.6) return Biome.forest;
    if (m < 0.35) return Biome.dryGrass;
    return Biome.meadow;
  }

  /// Color con transiciones suaves entre biomas (sin bandas duras).
  static LinearColor _color(double e, double m) {
    if (e < 0) {
      return BiomePalette.shallowSea.lerp(
        BiomePalette.deepSea,
        _smoothstep(0, 0.4, -e),
      );
    }
    final greens = BiomePalette.meadow.lerp(
      BiomePalette.lushMeadow,
      _smoothstep(0.4, 0.6, m),
    );
    var c = BiomePalette.dryGrass.lerp(greens, _smoothstep(0.25, 0.45, m));
    // Los bosques solo crecen en tierras bajas y húmedas.
    final forestAmount =
        _smoothstep(0.55, 0.68, m) * (1 - _smoothstep(0.35, 0.5, e));
    c = c.lerp(BiomePalette.forest, forestAmount);
    c = BiomePalette.beach.lerp(c, _smoothstep(beachTop * 0.4, beachTop, e));
    c = c.lerp(BiomePalette.hills, _smoothstep(0.38, 0.5, e));
    c = c.lerp(BiomePalette.rock, _smoothstep(0.58, 0.72, e));
    c = c.lerp(BiomePalette.snow, _smoothstep(0.84, 0.92, e));
    return c;
  }

  static double _lerp(double a, double b, double t) => a + (b - a) * t;

  static double _smoothstep(double e0, double e1, double x) {
    final t = ((x - e0) / (e1 - e0)).clamp(0.0, 1.0);
    return t * t * (3 - 2 * t);
  }
}
