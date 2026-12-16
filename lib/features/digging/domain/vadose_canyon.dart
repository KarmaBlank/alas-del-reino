import 'dart:math' as math;

import 'package:flutter_scene/noise.dart';

import 'phreatic_gallery.dart';

/// Un cañón vadoso (`cuevas_v3.md` §4, etapa 3): cuando el nivel del agua
/// bajó, el arroyo siguió cortando hacia abajo el piso de la galería
/// freática. Queda una ranura angosta y alta que serpentea, y con el tubo
/// arriba forma la **cerradura** ([KeyholeCave]).
///
/// - **Eje:** el de la galería más un serpenteo de onda
///   [minMeanderWave]–[maxMeanderWave] u y amplitud
///   [minMeanderAmp]–[maxMeanderAmp] u, que crece con la profundidad (arriba
///   el cañón nace en el medio del tubo) y **migra** con ella: cada nivel
///   está corrido respecto del de arriba, como las curvas encajadas reales.
/// - **Sección:** paredes casi verticales a ±W (semiancho
///   [minHalfWidth]–[maxHalfWidth] u), con las mismas láminas en escalón
///   que la galería, y un piso plano de cantos a [minDepth]–[maxDepth] u
///   bajo el piso de sedimento del tubo.
///
/// [distance] es un SDF (negativo en el aire). La distancia de costado al
/// serpenteo es exacta (Newton sobre la curva de cada nivel): con esta
/// curvatura la de primer orden no alcanza.
class VadoseCanyon {
  VadoseCanyon(this.gallery, {int id = 0}) {
    final g = gallery.geology;
    var h = (g.seed * 7349 + id * 31 + 0xCA10) & 0x7FFFFFFF;
    double next() {
      h = (h * 1103515245 + 12345) & 0x7FFFFFFF;
      return h / 0x7FFFFFFF;
    }

    double between(double a, double b) => a + next() * (b - a);
    // Dos senos: el principal y uno más corto y chico.
    final k1 = 2 * math.pi / between(minMeanderWave, maxMeanderWave);
    final k2 = k1 * between(1.6, 2.4);
    final a1 = between(minMeanderAmp, maxMeanderAmp);
    _waves = [
      (k: k1, amp: a1, phase: next() * 2 * math.pi),
      (k: k2, amp: a1 * between(0.15, 0.3), phase: next() * 2 * math.pi),
    ];
    amplitude = _waves.fold(0.0, (s, w) => s + w.amp);
    depth = between(minDepth, maxDepth);
    halfWidth = between(minHalfWidth, maxHalfWidth);
    // Arriba el cañón ya puede serpentear dentro del ancho del tubo
    // ([startShare] de la amplitud); el resto crece en los primeros
    // [growth] u bajo el tubo, con pendiente [growthSlope].
    final room = 0.5 * gallery.baseWidth - halfWidth - 0.4;
    startShare = (room / amplitude).clamp(0.0, 1.0);
    growth = math.max(0.01, amplitude * (1 - startShare) / growthSlope);
    _width = FastNoiseLite(seed: g.seed * 523 + id * 11 + 1)
      ..noiseType = NoiseType.openSimplex2
      ..frequency = 1 / 30;
    _wall = FastNoiseLite(seed: g.seed * 523 + id * 11 + 2)
      ..noiseType = NoiseType.openSimplex2
      ..frequency = 1 / 6;
  }

  // Constantes del spec (§4).
  static const minHalfWidth = 0.4, maxHalfWidth = 1.0;
  static const minDepth = 3.0, maxDepth = 6.0;
  static const minMeanderWave = 6.0, maxMeanderWave = 14.0;
  static const minMeanderAmp = 1.0, maxMeanderAmp = 2.2;

  /// Cuánto migra el serpenteo a lo largo por unidad de profundidad
  /// ([migration]) y cuánto crece su amplitud ([growthSlope]). La pared se
  /// corre en vertical con pendiente ≤ A·k·migration (≤ 0,18) más
  /// [growthSlope] mientras crece; las láminas (× [recessShare]) y la
  /// irregularidad suman el resto, y todo queda ≤ 0,45 para |∇| ≤ 1,1.
  static const migration = 0.06, growthSlope = 0.2, recessShare = 0.6;

  /// Hasta dónde sube el cañón sobre el piso del tubo (u).
  static const topAbove = 0.5;

  /// Un poco más corto que la galería en cada punta.
  static const endInset = 4.0;

  final PhreaticGallery gallery;
  late final List<({double k, double amp, double phase})> _waves;
  late final double amplitude, depth, halfWidth, growth, startShare;
  late final FastNoiseLite _width, _wall;

  /// El corrimiento de costado del cañón a [a] u del medio y [z] u bajo el
  /// piso del tubo, y sus derivadas en a.
  (double, double, double) _meander(double a, double z) {
    final g = startShare + (1 - startShare) * (z / growth).clamp(0.0, 1.0);
    final shift = migration * z;
    var f = 0.0, f1 = 0.0, f2 = 0.0;
    for (final w in _waves) {
      final x = w.k * (a + shift) + w.phase;
      final sn = math.sin(x), cs = math.cos(x);
      f += w.amp * sn;
      f1 += w.amp * w.k * cs;
      f2 -= w.amp * w.k * w.k * sn;
    }
    final base = gallery.meanderAt(a);
    final base1 = gallery.meanderAt(a + 0.5) - gallery.meanderAt(a - 0.5);
    return (base + g * f, base1 + g * f1, g * f2);
  }

  /// El semiancho a [a] u del medio.
  double widthAt(double a) => halfWidth * (1 + 0.25 * _width.getNoise2(a, 0));

  /// El piso del cañón, desde el techo del tubo (negativo).
  double floorAt(double a) => gallery.floorAt(a) - depth;

  /// La distancia de costado exacta en el nivel [z] al serpenteo (con
  /// signo), y dónde cae a lo largo.
  ({double lateral, double along}) _nearest(double a, double b, double z) {
    var x = a;
    for (var i = 0; i < 6; i++) {
      final (f, f1, f2) = _meander(x, z);
      final g1 = (x - a) + (f - b) * f1;
      final g2 = 1 + f1 * f1 + (f - b) * f2;
      final step = g2 > 0.2 ? g1 / g2 : g1.sign * 0.5;
      x -= step.clamp(-1.5, 1.5);
      if (step.abs() < 1e-4) break;
    }
    final (f, f1, _) = _meander(x, z);
    final dx = a - x, dy = b - f;
    final d = math.sqrt(dx * dx + dy * dy);
    // El signo: de qué lado de la curva (con la normal (−f′, 1)).
    final sign = (dy - f1 * dx) < 0 ? -1.0 : 1.0;
    return (lateral: sign * d, along: x);
  }

  double distance(double px, double py, double pz) =>
      evaluate(px, py, pz).distance;

  /// La distancia y la superficie (pared o piso de cantos).
  ({double distance, GallerySurface surface}) evaluate(
      double px, double py, double pz) {
    final l = gallery.local(px, py, pz);
    final top = gallery.floorAt(l.a);
    final bottom = floorAt(l.a);
    // El nivel: cuánto bajo el piso del tubo, recortado al cañón.
    final tc = l.t.clamp(bottom, 0.0);
    final z = (top - tc).clamp(0.0, depth);
    final n = _nearest(l.a, l.b, z);
    final half = gallery.length / 2 - endInset;
    final over = math.max(0.0, n.along.abs() - half);
    final s = math.sqrt(n.lateral * n.lateral + over * over);
    final side = n.lateral < 0 ? -1.0 : 1.0;
    // Las láminas en escalón, como en la galería, apagadas donde el
    // serpenteo todavía crece (ahí la pared ya se corre en vertical).
    final fade = (z / growth).clamp(0.0, 1.0);
    final w = widthAt(n.along) +
        fade * recessShare * gallery.recessAt(tc + gallery.ceiling) +
        0.08 * widthAt(n.along) * _wall.getNoise2(n.along, side * tc / 12);
    var d = s - w;
    var kind = GallerySurface.wall;
    // Arriba termina apenas sobre el piso del tubo ([topAbove]): más arriba
    // el tubo ya es aire.
    d = math.max(d, l.t - (top + topAbove));
    if (bottom - l.t > d) {
      d = bottom - l.t;
      kind = s < w ? GallerySurface.sediment : GallerySurface.wall;
    }
    return (distance: d, surface: kind);
  }
}

/// La cerradura (`cuevas_v3.md` §4, etapa 3): el tubo freático arriba y el
/// cañón vadoso abajo, unidos (min de los dos SDF). Los bloques caídos que
/// quedarían sobre el cañón se sacan (caen al fondo del cañón en la
/// etapa 4).
class KeyholeCave {
  KeyholeCave(this.gallery, this.canyon) {
    _blocks = [
      for (final b in gallery.blocks)
        if (canyon.distance(b.c.$1, b.c.$2, b.c.$3) >
            b.half.$1 + b.half.$2 + b.half.$3)
          b,
    ];
  }

  final PhreaticGallery gallery;
  final VadoseCanyon canyon;
  late final List<FallenBlock> _blocks;

  List<FallenBlock> get blocks => _blocks;

  double distance(double px, double py, double pz) =>
      evaluate(px, py, pz).distance;

  GallerySurface surfaceAt(double px, double py, double pz) =>
      evaluate(px, py, pz).surface;

  ({double distance, GallerySurface surface}) evaluate(
      double px, double py, double pz) {
    final t = gallery.evaluate(px, py, pz, only: _blocks);
    final c = canyon.evaluate(px, py, pz);
    // Aire = aire del tubo ∪ aire del cañón. Pero un bloque del tubo es
    // roca: si el punto está en un bloque, manda el bloque.
    if (t.surface == GallerySurface.block && t.distance > 0) return t;
    // Unión exacta (min). Una unión suave para redondear el labio bajaba
    // |∇| al 94–95 % (los pisos y techos de los dos son casi paralelos); la
    // malla de 0,5 u de la etapa 6 ya bisela esa arista.
    return c.distance < t.distance ? c : t;
  }
}
