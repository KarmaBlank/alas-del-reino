import 'dart:math' as math;

import 'cave_geology.dart';
import 'cave_shaping.dart';
import 'phreatic_gallery.dart';

typedef Vec3 = (double, double, double);

/// La bajada de una boca sobre el terreno real (`cuevas_v3.md` §5.2,
/// paso 3 de §6.1): un pasillo recto de [slopeDeg]° que sube desde la
/// punta de una galería del nivel alto hasta salir por el suelo del
/// planeta. Piso plano de sedimento, techo redondo y las facetas del cañón
/// (solo la escala grande, como los pozos: sin astillas).
///
/// El SDF de base es exacto: una cápsula de radio [radius] cortada por el
/// plano del piso, [floorBelow] u bajo el eje.
class CaveRamp {
  /// La bajada desde [start] (el eje, [floorBelow] sobre el piso de la
  /// galería) en el rumbo horizontal [heading], hasta [length] u (ya pasa
  /// [overshoot] u el suelo). [up]: la vertical del lugar.
  CaveRamp(this.geology, this.start, Vec3 heading, this.up, this.length,
      {int id = 0}) {
    const a = slopeDeg * math.pi / 180;
    dir = _unit(_add(_scale(heading, math.cos(a)), _scale(up, math.sin(a))));
    end = _add(start, _scale(dir, length));
    // La normal del piso: la vertical sin lo que tiene del eje.
    floorN = _unit(_sub(up, _scale(dir, _dot(up, dir))));
    facets = FacetRock(
      seed: geology.seed * 7457 + id * 23 + 11,
      base: (x, y, z) => evaluateBase(x, y, z).distance,
      kindOf: (x, y, z) => _onFloor(x, y, z) ? FacetKind.none : FacetKind.canyon,
      bias: [for (final f in geology.families) f.pole],
      nearJoint: (x, y, z) => false,
    );
  }

  /// La pendiente (°): se camina y cabe con la montura.
  static const slopeDeg = 35.0;

  /// Radio del pasillo y cuánto bajo el eje va el piso (u): 3 u de alto y
  /// ~3 u de ancho en el piso.
  static const radius = 1.9, floorBelow = 1.1;

  /// Cuánto sigue afuera del suelo (u): abre la boca entera.
  static const overshoot = 3.0;

  /// Lo más largo que se acepta (u): más es una boca lejos de la
  /// galería.
  static const maxLength = 70.0;

  final CaveGeology geology;
  final Vec3 start, up;
  final double length;
  late final Vec3 dir, end, floorN;
  late final FacetRock facets;

  ({double distance, GallerySurface surface}) evaluate(
      double x, double y, double z) {
    final b = evaluateBase(x, y, z);
    final f = facets.apply(x, y, z, b.distance);
    return (
      distance: f.facet ? f.distance : b.distance,
      surface: f.facet ? GallerySurface.wall : b.surface
    );
  }

  ({double distance, GallerySurface surface}) evaluateBase(
      double x, double y, double z) {
    final (cap, floor) = _parts(x, y, z);
    return floor > cap
        ? (distance: floor, surface: GallerySurface.sediment)
        : (distance: cap, surface: GallerySurface.wall);
  }

  (double, double) _parts(double x, double y, double z) {
    final px = x - start.$1, py = y - start.$2, pz = z - start.$3;
    final t = (px * dir.$1 + py * dir.$2 + pz * dir.$3).clamp(0.0, length);
    final qx = px - dir.$1 * t, qy = py - dir.$2 * t, qz = pz - dir.$3 * t;
    final cap = math.sqrt(qx * qx + qy * qy + qz * qz) - radius;
    final h = qx * floorN.$1 + qy * floorN.$2 + qz * floorN.$3;
    return (cap, -(h + floorBelow));
  }

  bool _onFloor(double x, double y, double z) {
    final (cap, floor) = _parts(x, y, z);
    return floor > cap - 0.3;
  }

  static Vec3 _add(Vec3 a, Vec3 b) => (a.$1 + b.$1, a.$2 + b.$2, a.$3 + b.$3);
  static Vec3 _sub(Vec3 a, Vec3 b) => (a.$1 - b.$1, a.$2 - b.$2, a.$3 - b.$3);
  static Vec3 _scale(Vec3 a, double s) => (a.$1 * s, a.$2 * s, a.$3 * s);
  static double _dot(Vec3 a, Vec3 b) => a.$1 * b.$1 + a.$2 * b.$2 + a.$3 * b.$3;
  static Vec3 _unit(Vec3 a) {
    final l = math.sqrt(_dot(a, a));
    return (a.$1 / l, a.$2 / l, a.$3 / l);
  }
}
