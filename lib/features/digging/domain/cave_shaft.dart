import 'dart:math' as math;

import 'cave_geology.dart';
import 'cave_shaping.dart';
import 'phreatic_gallery.dart';

/// Un pozo entre dos niveles de la red (`cuevas_v3.md` §4 y §6.1): sube
/// por una fractura desde el techo de una galería de abajo hasta el aire
/// de una de arriba.
///
/// - **Planta:** un paralelogramo con los lados en los planos de las dos
///   familias de fractura del lugar (las paredes son diaclasas), de
///   [minHalf]–[maxHalf] u de semilado.
/// - **Por estrato,** como el pozo de la dolina (§5.1): los duros entran
///   ([hardInset]) y los blandos salen ([softOutset]), así la pared queda
///   escalonada. Prismas apilados, con puentes entre uno y otro (sin
///   ellos el `min` da caras de adentro en pleno aire, §5.1).
/// - Con las facetas del cañón (§4.3): es angosto como la ranura de la
///   grieta.
///
/// [distance] es un SDF (negativo en el aire).
class CaveShaft {
  CaveShaft(this.geology, this.center, this.up, this.bottom, this.top,
      {int id = 0}) {
    final g = geology;
    var h = g.seed * 6151 + id * 409 + 29;
    double next() {
      h = (h * 1103515245 + 12345) & 0x7FFFFFFF;
      return g.unit(h);
    }

    // Los lados: las normales de las dos familias en el horizonte.
    (double, double, double) flat((double, double, double) p) {
      final d = _dot(p, up);
      return _unit((p.$1 - up.$1 * d, p.$2 - up.$2 * d, p.$3 - up.$3 * d));
    }

    n1 = flat(g.families.first.pole);
    var second = g.families.length > 1 ? flat(g.families[1].pole) : n1;
    if (_dot(second, n1).abs() > math.cos(40 * math.pi / 180)) {
      // Casi paralelas: la otra, a 90°.
      second = _cross(up, n1);
    }
    n2 = second;
    final half1 = minHalf + next() * (maxHalf - minHalf);
    final half2 = minHalf + next() * (maxHalf - minHalf);
    // Las bandas: de estrato en estrato desde el fondo hasta arriba.
    var k = g.stratumAt(center.$1, center.$2, center.$3).layer;
    while (g.layerBottom(k + 1) <= bottom) {
      k++;
    }
    while (g.layerBottom(k) < top) {
      final hard = g.isHard(k);
      double side() => hard
          ? -hardInset * (0.4 + 0.6 * next())
          : softOutset * next();
      bands.add((
        lo: bands.isEmpty ? bottom : g.layerBottom(k),
        hi: math.min(top, g.layerBottom(k + 1)),
        a: math.max(minClear, half1 + side()),
        b: math.max(minClear, half2 + side()),
      ));
      k++;
    }
    facets = FacetRock(
      seed: g.seed * 31337 + id * 17 + 3,
      base: (x, y, z) => evaluateBase(x, y, z).distance,
      // Angosto como la ranura de la grieta: las facetas del cañón (solo
      // la escala grande y tope chico), que no dejan astillas sueltas.
      kindOf: (x, y, z) => FacetKind.canyon,
      bias: [for (final f in g.families) f.pole],
      nearJoint: (x, y, z) => false,
    );
  }

  /// Semilado de la planta (u) y lo que cambia por estrato.
  static const minHalf = 1.0, maxHalf = 1.8;
  static const hardInset = 0.5, softOutset = 0.4;

  /// Nunca más angosto que esto (u): pasa el viajero con su montura.
  static const minClear = 0.8;

  /// Medio alto de un puente entre bandas (u).
  static const bridge = 1.4;

  final CaveGeology geology;

  /// El centro (en el mundo), la vertical y el fondo y el tope en altura
  /// estratigráfica.
  final (double, double, double) center, up;
  final double bottom, top;
  late final (double, double, double) n1, n2;
  final bands = <({double lo, double hi, double a, double b})>[];
  late final FacetRock facets;

  ({double distance, GallerySurface surface}) evaluate(
      double x, double y, double z) {
    final b = evaluateBase(x, y, z);
    final f = facets.apply(x, y, z, b.distance);
    return (distance: f.facet ? f.distance : b.distance, surface: b.surface);
  }

  ({double distance, GallerySurface surface}) evaluateBase(
      double x, double y, double z) {
    final p = (x - center.$1, y - center.$2, z - center.$3);
    final u = _dot(p, n1).abs(), v = _dot(p, n2).abs();
    final hs = geology.strataHeight(x, y, z);
    var d = double.infinity;
    double prism(double a, double b, double lo, double hi) {
      final side = math.max(u - a, v - b);
      final vert = math.max(lo - hs, hs - hi);
      return math.max(side, vert);
    }

    for (var i = 0; i < bands.length; i++) {
      final bd = bands[i];
      d = math.min(d, prism(bd.a, bd.b, bd.lo, bd.hi));
      if (i > 0) {
        final pr = bands[i - 1];
        final hb = math.min(bridge,
            0.5 * math.min(bd.hi - bd.lo, pr.hi - pr.lo));
        d = math.min(
            d,
            prism(math.min(bd.a, pr.a), math.min(bd.b, pr.b), bd.lo - hb,
                bd.lo + hb));
      }
    }
    return (distance: d, surface: GallerySurface.wall);
  }

  /// El semilado más grande (para el alcance).
  double get reach => bands.fold(
      0.0, (m, b) => math.max(m, math.max(b.a, b.b))) * math.sqrt2;

  static double _dot((double, double, double) a, (double, double, double) b) =>
      a.$1 * b.$1 + a.$2 * b.$2 + a.$3 * b.$3;
  static (double, double, double) _cross(
          (double, double, double) a, (double, double, double) b) =>
      (
        a.$2 * b.$3 - a.$3 * b.$2,
        a.$3 * b.$1 - a.$1 * b.$3,
        a.$1 * b.$2 - a.$2 * b.$1,
      );
  static (double, double, double) _unit((double, double, double) a) {
    final l = math.sqrt(_dot(a, a));
    return (a.$1 / l, a.$2 / l, a.$3 / l);
  }
}
