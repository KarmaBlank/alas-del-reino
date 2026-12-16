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
          // Un polo al azar (uniforme en la esfera) y una base a su
          // alrededor para medir a lo largo de los planos.
          final z = next() * 2 - 1, a = next() * 2 * math.pi;
          final r = math.sqrt(1 - z * z);
          final c = (r * math.cos(a), r * math.sin(a), z);
          // e1 ⟂ c, e2 = c × e1.
          var e1 = z.abs() < 0.9 ? (-c.$2, c.$1, 0.0) : (0.0, -c.$3, c.$2);
          final l = math.sqrt(e1.$1 * e1.$1 + e1.$2 * e1.$2 + e1.$3 * e1.$3);
          e1 = (e1.$1 / l, e1.$2 / l, e1.$3 / l);
          final e2 = (
            c.$2 * e1.$3 - c.$3 * e1.$2,
            c.$3 * e1.$1 - c.$1 * e1.$3,
            c.$1 * e1.$2 - c.$2 * e1.$1,
          );
          // La primera familia manda: más junta y casi entera; las otras,
          // separadas y ralas.
          final main = i == 0;
          return (
            pole: c,
            e1: e1,
            e2: e2,
            spacing: main
                ? minSpacing + next() * (mainMaxSpacing - minSpacing)
                : minorMinSpacing + next() * (maxSpacing - minorMinSpacing),
            presence: main ? mainPresence : minorPresence,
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
  static const foldWave = 900.0, foldAmp = 30.0;

  /// La inclinación más grande que deja el pliegue (grados, medida).
  static const maxDip = 12.0;

  // ── Fracturas ──────────────────────────────────────────────────────

  static const familiesMin = 2, familiesMax = 3;
  static const minSpacing = 8.0, maxSpacing = 30.0;

  /// Ondulación de los planos de fractura: onda y amplitud (u).
  static const fractureWaveLength = 220.0, fractureWaveAmp = 2.5;

  /// Las fracturas van en tramos (`cuevas_v3.md` §3): cada plano se parte
  /// en tramos de [segmentLength] u (± 35 %); cada tramo existe con la
  /// probabilidad de su familia, gira hasta ±[segmentTurn] rad y se corre
  /// de costado hasta ±[segmentShift] de la separación (en escalón). Se
  /// estiran [segmentOverlap] de su largo en cada punta para solaparse con
  /// el vecino, como las grietas en échelon.
  static const segmentLength = 26.0, segmentTurn = 0.23;
  static const segmentShift = 0.12, segmentOverlap = 0.15;

  /// La familia principal: separación hasta [mainMaxSpacing] u y casi
  /// entera; las otras, desde [minorMinSpacing] u y ralas.
  static const mainMaxSpacing = 16.0, minorMinSpacing = 18.0;
  static const mainPresence = 0.8, minorPresence = 0.35;

  /// La distancia que se devuelve cuando no hay ningún plano cerca (u).
  static const noFracture = 2 * maxSpacing;

  /// Corrimiento de cada plano (en separaciones): hasta ±0,4.
  static const fractureJitter = 0.8;

  late final FastNoiseLite _fold, _wave;

  /// Las familias de fracturas: un polo y la separación (u). Los planos de
  /// una familia son los círculos de ángulo constante alrededor de su polo:
  /// verticales en todo el planeta (contienen la vertical del lugar), con
  /// el rumbo perpendicular a la dirección al polo.
  late final List<
      ({
        (double, double, double) pole,
        (double, double, double) e1,
        (double, double, double) e2,
        double spacing,
        double presence,
      })> families;

  /// La altura estratigráfica en (x, y, z): la altura sobre el mar más el
  /// pliegue. Los estratos son rebanadas de esta altura.
  double strataHeight(double x, double y, double z) {
    final len = math.sqrt(x * x + y * y + z * z);
    // El pliegue se mide en la esfera del mar: no cambia con la altura, así
    // que |∇h| = 1/cos(inclinación) (casi 1; las galerías lo usan de SDF).
    final k = sea / len;
    return len - sea + foldAmp * _fold.getNoise3(x * k, y * k, z * k);
  }

  /// El borde inferior del estrato [k] (en altura estratigráfica).
  double layerBottom(int k) => _bottom(k);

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

  /// El estrato que contiene la altura estratigráfica [h].
  int layerAtHeight(double h) {
    var k = (h / meanThickness).floor();
    if (_bottom(k) > h) k--;
    if (_bottom(k + 1) <= h) k++;
    return k;
  }

  /// Un número de 0 a 1 fijo por entero [k] (y la semilla), para quien
  /// necesite decidir algo por capa, lámina o bloque.
  double unit(int k) => _unit(k);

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
      // Través: distancia sobre el mar desde el polo, más la ondulación.
      final theta = math.acos(c);
      final u = sea * theta + w;
      // A lo largo: el ángulo alrededor del polo por el radio del círculo.
      final v = sea *
          math.sin(theta) *
          math.atan2(ux * f.e2.$1 + uy * f.e2.$2 + uz * f.e2.$3,
              ux * f.e1.$1 + uy * f.e1.$2 + uz * f.e1.$3);
      final s = f.spacing;
      final j0 = (u / s).floor();
      for (var j = j0 - 1; j <= j0 + 1; j++) {
        final at =
            (j + (_unit(j * 131 + i * 17 + 5) - 0.5) * fractureJitter) * s;
        // Los tramos del plano j: largo propio por plano.
        final sl = segmentLength * (0.65 + 0.7 * _unit(j * 53 + i * 29 + 1));
        final k0 = (v / sl).floor();
        for (var k = k0 - 1; k <= k0 + 1; k++) {
          final id = j * 7919 + k * 31 + i * 104729;
          if (_unit(id) >= f.presence) continue;
          final mid = (k + 0.5) * sl;
          final half = sl * (0.5 + segmentOverlap);
          final dv = v - mid;
          if (dv.abs() > half) continue;
          final turn = (_unit(id + 1) - 0.5) * 2 * segmentTurn;
          final shift = (_unit(id + 2) - 0.5) * 2 * segmentShift * s;
          // Recta girada por el medio del tramo: distancia perpendicular.
          final d = (u - at - shift - dv * math.tan(turn)).abs() *
              math.cos(turn);
          if (d < best) {
            best = d;
            fam = i;
          }
        }
      }
    }
    // Sin tramo cerca: lejos.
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
