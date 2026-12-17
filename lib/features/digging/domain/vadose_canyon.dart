import 'dart:math' as math;

import 'package:flutter_scene/noise.dart';

import 'cave_shaping.dart';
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
      ..frequency = 1 / 12;
    _width2 = FastNoiseLite(seed: g.seed * 523 + id * 11 + 3)
      ..noiseType = NoiseType.openSimplex2
      ..frequency = 1 / 4;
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

  /// El radio de las esquinas del fondo (u).
  static const floorRadius = 0.3;

  /// Un poco más corto que la galería en cada punta.
  static const endInset = 4.0;

  /// Las puntas del cañón suben en rampa hasta el piso del tubo: largo
  /// de la rampa por u de hondura (1,8: ~29°, se sube caminando; §7). Sin
  /// ella, quien cae al cañón queda frente a una pared de 3–6 u.
  static const rampRun = 1.8;

  final PhreaticGallery gallery;
  late final List<({double k, double amp, double phase})> _waves;
  late final double amplitude, depth, halfWidth, growth, startShare;
  late final FastNoiseLite _width, _width2, _wall;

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
    final (b0, b1, b2) = gallery.meander.eval(a);
    return (b0 + g * f, b1 + g * f1, b2 + g * f2);
  }

  /// El semiancho a [a] u del medio.
  /// Dos escalas: ±25 % en ~12 u y ±10 % en ~4 u.
  double widthAt(double a) => halfWidth *
      (1 + 0.25 * _width.getNoise2(a, 0) + 0.1 * _width2.getNoise2(a, 0));

  /// El piso del cañón, desde el techo del tubo (negativo).
  double floorAt(double a) => gallery.floorAt(a) - depth;

  /// La distancia de costado exacta en el nivel [z] al serpenteo (con
  /// signo), y dónde cae a lo largo.
  ({double lateral, double along}) _nearest(double a, double b, double z,
          [double? start]) =>
      Meander.nearest(a, b, (x) => _meander(x, z), start);

  double distance(double px, double py, double pz) =>
      evaluate(px, py, pz).distance;

  /// La distancia y la superficie (pared o piso de cantos), y [slab]: la
  /// distancia de costado a la pared (positiva en la roca), para el labio.
  ({double distance, GallerySurface surface, double slab}) evaluate(
      double px, double py, double pz,
      {GalleryCoords? at}) {
    final l = at ?? gallery.coords(px, py, pz);
    final x0 = l.nearest.along;
    final top = gallery.floorAt(x0);
    final bottom = floorAt(x0);
    // El nivel: cuánto bajo el piso del tubo, recortado al cañón.
    final tc = l.t.clamp(bottom, top + topAbove);
    final z = (top - tc).clamp(0.0, depth);
    // Newton desde el punto del tubo: el serpenteo del cañón se aparta
    // poco del de la galería.
    final n = _nearest(l.a, l.b, z, x0);
    final half = gallery.length / 2 - endInset;
    final s = n.lateral.abs();
    final side = n.lateral < 0 ? -1.0 : 1.0;
    // Las láminas en escalón, como en la galería (corridas a lo largo),
    // apagadas donde el serpenteo todavía crece.
    final fade = (z / growth).clamp(0.0, 1.0);
    final hw = widthAt(n.along);
    final w = hw +
        fade * recessShare * gallery.recessAt(tc + gallery.ceiling, n.along) +
        0.08 * hw * _wall.getNoise2(n.along, side * tc / 12);
    // Sección: rectángulo con las esquinas del fondo redondas; arriba
    // termina [topAbove] sobre el piso del tubo (ahí ya es aire).
    final sec = roundRect(s, l.t, w, bottom, top + topAbove, 0.05,
        math.min(floorRadius, 0.8 * hw));
    // La rampa de la punta: un plano de piso que sube del fondo al piso
    // del tubo (distancia al plano, |∇| = 1).
    final e = half - n.along.abs();
    final run = depth * rampRun;
    var body = sec;
    var floor = bottom;
    if (e < run) {
      floor = top - depth * (e / run).clamp(0.0, 1.0);
      const k = 1 / rampRun;
      body = math.max(sec, (floor - l.t) / math.sqrt(1 + k * k));
    }
    final d = capEnds(body, n.along.abs() - half);
    final kind = l.t < floor + 0.3 && s < w
        ? GallerySurface.sediment
        : GallerySurface.wall;
    return (distance: d, surface: kind, slab: s - w);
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
    final g = gallery.geology;
    facets = FacetRock(
      seed: g.seed * 977 + 31,
      base: (x, y, z) => evaluateBase(x, y, z).distance,
      kindOf: (x, y, z) {
        final at = gallery.coords(x, y, z);
        final t = gallery.evaluateBase(x, y, z, only: _blocks, at: at);
        final c = canyon.evaluate(x, y, z, at: at);
        final k = evaluateBase(x, y, z);
        if (k.surface != GallerySurface.wall) {
          return PhreaticGallery.facetKindOf(k.surface);
        }
        // La pared del cañón, el labio y lo que queda a menos de un
        // semilado de losa grande de la ranura: facetas de cañón (solo la
        // escala grande, sobresalen ≤ 0,12 u), para no cerrarla.
        if (c.distance < t.distance || c.distance < 1.8) {
          return FacetKind.canyon;
        }
        return FacetKind.wall;
      },
      bias: [gallery.normal, for (final f in g.families) f.pole],
      nearJoint: (x, y, z) =>
          g.fractureAt(x, y, z).distance < PhreaticGallery.blockFracture,
    );
  }

  final PhreaticGallery gallery;
  final VadoseCanyon canyon;

  /// La roca quebrada de las paredes del tubo y del cañón (§4.3).
  late final FacetRock facets;
  late final List<FallenBlock> _blocks;

  /// El radio del labio donde el cañón corta el piso del tubo (u).
  static const lipRadius = 0.4;

  List<FallenBlock> get blocks => _blocks;

  double distance(double px, double py, double pz) =>
      evaluate(px, py, pz).distance;

  GallerySurface surfaceAt(double px, double py, double pz) =>
      evaluate(px, py, pz).surface;

  ({double distance, GallerySurface surface}) evaluate(
      double px, double py, double pz) {
    final b = evaluateBase(px, py, pz);
    if (b.surface == GallerySurface.block) return b;
    final f = facets.apply(px, py, pz, b.distance);
    return f.facet ? (distance: f.distance, surface: GallerySurface.wall) : b;
  }

  /// La cerradura sin facetas.
  ({double distance, GallerySurface surface}) evaluateBase(
      double px, double py, double pz) {
    final at = gallery.coords(px, py, pz);
    final t = gallery.evaluateBase(px, py, pz, only: _blocks, at: at);
    // Un bloque del tubo es roca: si el punto está en un bloque, manda.
    if (t.surface == GallerySurface.block && t.distance > 0) return t;
    // Arriba del cañón (que termina [VadoseCanyon.topAbove] sobre el piso
    // del tubo) su distancia es al menos lo que el punto pasa de ese tope:
    // si eso ya no le gana al tubo, no se evalúa (ni el labio, que queda
    // bajo el piso).
    final over = at.t -
        (gallery.floorAt(at.nearest.along) + VadoseCanyon.topAbove);
    if (over >= t.distance && over > 0.1) return t;
    final c = canyon.evaluate(px, py, pz, at: at);
    var d = math.min(t.distance, c.distance);
    var kind = c.distance < t.distance ? c.surface : t.surface;
    // El labio redondeado, exacto: la roca del labio es un cuarto de plano
    // (bajo el piso del tubo y fuera de la ranura); se le redondea la
    // arista con radio [lipRadius] y el pedacito que se saca (dentro del
    // cuadrado r × r) se une al aire. Una unión suave (smin) bajaba |∇| al
    // 95 %.
    final xs = c.slab; // fuera de la ranura (+ en la roca)
    final yf = gallery.floorAt(at.nearest.along) - at.t; // bajo el piso
    if (xs > -0.1 && yf > -0.1 && xs < lipRadius + 0.5 && yf < lipRadius + 0.5) {
      final qx = lipRadius - xs, qy = lipRadius - yf;
      final ox = math.max(qx, 0.0), oy = math.max(qy, 0.0);
      // SDF de la roca redondeada (negativo adentro de la roca).
      final rock = math.sqrt(ox * ox + oy * oy) +
          math.min(math.max(qx, qy), 0.0) -
          lipRadius;
      // El aire del filete: dentro del cuadrado y fuera de la roca nueva.
      final square = math.max(math.max(-xs, xs - lipRadius),
          math.max(-yf, yf - lipRadius));
      // Con tapas donde termina el cañón: sin esto, el filete seguía más
      // allá de su punta (y de la del tubo) y dejaba burbujas de aire en
      // la roca, con saltos de 3 u en el SDF.
      final ends = at.nearest.along.abs() -
          (gallery.length / 2 - VadoseCanyon.endInset);
      final fillet = math.max(math.max(square, -rock), ends);
      if (fillet < d) {
        d = fillet;
        kind = GallerySurface.wall;
      }
    }
    return (distance: d, surface: kind);
  }
}
