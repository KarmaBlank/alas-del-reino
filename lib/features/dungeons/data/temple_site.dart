import 'dart:math' as math;
import 'dart:typed_data';

import 'package:vector_math/vector_math.dart';

import '../../building/domain/base_grid.dart';
import '../../planet/domain/terrain_sampler.dart';
import '../../villages/domain/culture.dart';
import '../../villages/domain/folk_house.dart';
import '../../villages/domain/village.dart';
import '../domain/dungeon_field.dart';
import '../domain/temple_plan.dart';

/// El suelo seco del terreno original para buscar lugar (§3); donde hay
/// lago, 0: ahí no va un templo.
double Function(Vector3 d) dungeonGround(TerrainSampler s) => (d) {
  final g = s.surfaceRadius(d.x, d.y, d.z);
  final lake = s.lakeLevel(d.x, d.y, d.z);
  return lake != null && g < s.config.radius + lake + 0.5 ? 0 : g;
};

/// Un templo como un asentamiento de piezas sin gente, para que lo dibuje y
/// lo haga chocar el mismo `FolkTowns` de las aldeas (`mazmorras.md` §1).
class TempleSite {
  TempleSite(this.site, double planetRadius)
    : village = _village(site, planetRadius) {
    final up = site.center;
    final (e1, e2) = tangentBasis(up);
    final f = (e1 * _cos(site.yaw) + e2 * _sin(site.yaw))..normalize();
    frame = BaseFrame.axes(up * site.floor, up, -(up.cross(f)));
  }

  final DungeonSite site;
  final Village village;

  /// El marco del templo: x a lo ancho, z hacia el fondo, desde el medio.
  late final BaseFrame frame;

  static double _cos(double a) => math.cos(a);
  static double _sin(double a) => math.sin(a);

  /// Los ids de aldea que usan los templos: lejos de los de verdad.
  static const idBase = 1 << 28;

  Vector3 world(TempleSpot p, [double up = 0]) => frame.toWorld(
    p.x - TemplePlan.halfWidth,
    p.z - TemplePlan.halfDepth,
    p.h + up,
  );

  /// Dónde está [p] desde la esquina del frente.
  TempleSpot local(Vector3 p) {
    final l = frame.toLocal(p);
    return (
      x: l.x + TemplePlan.halfWidth,
      z: l.z + TemplePlan.halfDepth,
      h: l.h,
    );
  }

  static Village _village(DungeonSite s, double planetRadius) {
    final h0 = s.floor - planetRadius;
    final base = FolkPlan(u: 0, v: 0, yaw: s.yaw, h0: h0, pieces: const []);
    return Village(
      id: idBase + s.id,
      name: 'templo',
      kind: VillageKind.ruin,
      culture: CultureId.values.first,
      continentId: 0,
      x: s.center.x,
      y: s.center.y,
      z: s.center.z,
      ground: h0,
      radius: TemplePlan.halfDepth + 4,
      buildings: const [],
      people: const [],
      level: 1,
      streets: const <Float32List>[],
      plans: [
        for (final r in TempleRoom.values)
          () {
            // Cada sala con su propio centro: choca y se pisa por partes.
            final cz = (r.start + r.depth / 2) * TemplePlan.c;
            // `Village.at` mide a la altura del mar; el piso está más alto.
            final k = planetRadius / s.floor;
            final (u, v) = base.uvOf(0, (cz - TemplePlan.halfDepth) * k);
            return FolkPlan(
              u: u,
              v: v,
              yaw: s.yaw,
              h0: h0,
              house: FolkHouse.hall(
                width: TemplePlan.width,
                depth: r.depth,
                wallTop:
                    TemplePlan.l *
                    (r == TempleRoom.tesoro
                        ? TemplePlan.tower
                        : TemplePlan.height),
                apron: r == TempleRoom.atrio ? s.steps * TemplePlan.c + 1 : 0,
                below: (TemplePlan.podium + s.skirt) * TemplePlan.l,
              ),
              pieces: [
                for (final p in TemplePlan.room(
                  r,
                  steps: s.steps,
                  skirt: s.skirt,
                  seed: s.id,
                ))
                  (
                    type: p.type,
                    x: p.x - TemplePlan.halfWidth,
                    z: p.z - cz,
                    h: p.h,
                    yaw: p.yaw,
                  ),
              ],
            );
          }(),
      ],
    );
  }
}
