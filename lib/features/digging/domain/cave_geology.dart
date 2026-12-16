import 'dart:math' as math;

import 'package:flutter_scene/noise.dart';

/// La geología de las cuevas v3 (`cuevas_v3.md` §3): estratos y fracturas
/// desde la semilla, deterministas y continuos en todo el planeta (sin
/// costuras entre regiones). Las cuevas se disuelven a lo largo de estas
/// superficies (etapas siguientes); acá solo se dice dónde están.
///
/// - **Estratos:** capas casi horizontales de [minThickness]–[maxThickness]
///   u, apiladas por la altura sobre el mar corrida por un pliegue lento
///   (onda [foldWave] u, hasta [foldAmp] u): la inclinación queda en
///   0–[maxDip]°. Dureza alternada: blanda, dura, con alguna doble.
/// - **Fracturas:** [familiesMin]–[familiesMax] familias de planos
///   verticales, cada una con su rumbo y su separación
///   ([minSpacing]–[maxSpacing] u), un poco onduladas.
class CaveGeology {
  CaveGeology(this.seed, this.sea) {
    FastNoiseLite n(int k, double wavelength) =>
        FastNoiseLite(seed: seed * 977 + 6151 * k)
          ..noiseType = NoiseType.openSimplex2
          ..fractalType = FractalType.none
          ..frequency = 1 / wavelength;
    _fold = n(1, foldWave);
    _wave = n(2, fractureWaveLength);
    _gate = n(3, fractureGateWave);
    var h = _mix(seed, 0x5EED);
    double next() {
      h = _mix(h, 0x9E37);
      return (h & 0xFFFFF) / 0x100000;
    }

    final count =
        familiesMin + (next() * (familiesMax - familiesMin + 1)).floor();
    families = [
      for (var i = 0; i < count; i++)
        () {
          // Un polo al azar (uniforme en la esfera).
          final z = next() * 2 - 1, a = next() * 2 * math.pi;
          final r = math.sqrt(1 - z * z);
          return (
            pole: (r * math.cos(a), r * math.sin(a), z),
            spacing: minSpacing + next() * (maxSpacing - minSpacing),
          );
        }(),
    ];
  }

  final int seed;
  final double sea;

  // ── Estratos ───────────────────────────────────────────────────────

  /// Espesor medio de un estrato y su variación (u): de 2,4 a 5,6.
  static const meanThickness = 4.0, thicknessJitter = 1.6;
  static const minThickness = meanThickness - thicknessJitter;
  static const maxThickness = meanThickness + thicknessJitter;

  /// El pliegue: onda y amplitud (u). Pendiente máxima ≈ amp·2,9/onda.
  static const foldWave = 900.0, foldAmp = 32.0;

  /// La inclinación más grande que deja el pliegue (grados, medida).
  static const maxDip = 12.0;

  // ── Fracturas ──────────────────────────────────────────────────────

  static const familiesMin = 2, familiesMax = 3;
  static const minSpacing = 8.0, maxSpacing = 30.0;

  /// Ondulación de los planos de fractura: onda y amplitud (u).
  static const fractureWaveLength = 220.0, fractureWaveAmp = 2.5;

  /// Las fracturas no cruzan todo: cada plano existe solo donde un ruido
  /// propio (onda [fractureGateWave] u a lo largo) pasa [fractureGateCut]
  /// (~60 % de su largo). Así no se lee una cuadrícula.
  static const fractureGateWave = 45.0, fractureGateCut = -0.25;

  /// La distancia que se devuelve cuando no hay ningún plano cerca (u).
  static const noFracture = 2 * maxSpacing;

  /// Corrimiento de cada plano (en separaciones): hasta ±0,4.
  static const fractureJitter = 0.8;

  late final FastNoiseLite _fold, _wave, _gate;

  /// Las familias de fracturas: un polo y la separación (u). Los planos de
  /// una familia son los círculos de ángulo constante alrededor de su polo:
  /// verticales en todo el planeta (contienen la vertical del lugar), con
  /// el rumbo perpendicular a la dirección al polo.
  late final List<({(double, double, double) pole, double spacing})>
      families;

  /// La altura estratigráfica en (x, y, z): la altura sobre el mar más el
  /// pliegue. Los estratos son rebanadas de esta altura.
  double strataHeight(double x, double y, double z) {
    final len = math.sqrt(x * x + y * y + z * z);
    return len - sea + foldAmp * _fold.getNoise3(x, y, z);
  }

  /// El borde inferior del estrato [k] (en altura estratigráfica).
  double _bottom(int k) =>
      k * meanThickness + thicknessJitter * (_unit(k) - 0.5) * 2 * 0.5;

  /// El estrato en (x, y, z): su índice, dónde está el punto dentro de él
  /// (0 abajo, 1 arriba), su espesor y si es duro.
  ({int layer, double along, double thickness, bool hard}) stratumAt(
      double x, double y, double z) {
    final h = strataHeight(x, y, z);
    var k = (h / meanThickness).floor();
    if (_bottom(k) > h) k--;
    if (_bottom(k + 1) <= h) k++;
    final b0 = _bottom(k), b1 = _bottom(k + 1);
    final t = b1 - b0;
    return (layer: k, along: (h - b0) / t, thickness: t, hard: isHard(k));
  }

  /// Si el estrato [k] es duro: alternan, y uno de cada ~5 repite.
  bool isHard(int k) {
    final alt = k.isOdd;
    return _unit(k * 7 + 3) < 0.2 ? !alt : alt;
  }

  /// La fractura más cercana a (x, y, z): su familia y la distancia (u)
  /// en el plano al plano más cercano de esa familia.
  ({int family, double distance}) fractureAt(double x, double y, double z) {
    final len = math.sqrt(x * x + y * y + z * z);
    final ux = x / len, uy = y / len, uz = z / len;
    // En la esfera del mar: la ondulación no cambia con la altura (el plano
    // sigue vertical).
    final w = fractureWaveAmp * _wave.getNoise3(ux * sea, uy * sea, uz * sea);
    var best = double.infinity;
    var fam = 0;
    for (var i = 0; i < families.length; i++) {
      final f = families[i];
      final c = (ux * f.pole.$1 + uy * f.pole.$2 + uz * f.pole.$3)
          .clamp(-1.0, 1.0);
      // Distancia sobre el mar desde el polo, más la ondulación.
      final u = sea * math.acos(c) + w;
      // El plano j está en j·s más un corrimiento propio (hasta ±s/4).
      final s = f.spacing;
      final j0 = (u / s).floor();
      for (var j = j0 - 1; j <= j0 + 1; j++) {
        final at =
            (j + (_unit(j * 131 + i * 17 + 5) - 0.5) * fractureJitter) * s;
        // ¿Existe este plano acá? Un ruido propio por plano, en la esfera.
        final g = _gate.getNoise3(
            ux * sea + j * 97.0 + i * 1013.0, uy * sea, uz * sea);
        if (g < fractureGateCut) continue;
        final d = (u - at).abs();
        if (d < best) {
          best = d;
          fam = i;
        }
      }
    }
    // Sin plano cerca (todos cortados): lejos.
    return (family: fam, distance: math.min(best, noFracture));
  }

  /// Un número de 0 a 1 por entero (y la semilla).
  double _unit(int k) => (_mix(seed, k) & 0xFFFFF) / 0x100000;

  static int _mix(int a, int b) {
    var h = (a * 0x27D4EB2D) ^ (b * 0x165667B1);
    h = ((h ^ (h >> 15)) * 0x2C1B3C6D) & 0x7FFFFFFF;
    h = ((h ^ (h >> 12)) * 0x297A2D39) & 0x7FFFFFFF;
    return h ^ (h >> 15);
  }
}
