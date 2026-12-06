import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import '../../planet/domain/world_atlas.dart';
import 'terrain_course.dart';

/// Una pista del mundo: dónde está su poste (o muelle) y hacia dónde
/// sale (`carreras_tierra_agua.md` §3). El circuito se arma aparte, con
/// [TerrainCourse.build].
class RaceTrack {
  const RaceTrack({
    required this.id,
    required this.siteId,
    required this.kind,
    required this.start,
    required this.forward,
  });

  /// Estable: sitio × 2 (+1 si es de agua).
  final int id;
  final int siteId;
  final RaceKind kind;

  /// Dirección unitaria de la salida (el poste o el muelle).
  final Vector3 start;
  final Vector3 forward;

  String get name =>
      kind == RaceKind.water ? 'Pista de agua' : 'Pista de tierra';
}

/// Las pistas que salen de los sitios `track` del atlas (§3).
abstract final class RaceTracks {
  /// Hasta dónde se busca agua honda para el muelle (u).
  static const waterReach = 400.0;

  static const _golden = 2.399963229728653;

  /// Las pistas de los sitios `track` a ≤ [range] u de [dir] (todos si
  /// [dir] es null).
  static List<RaceTrack> near(
    WorldAtlas atlas,
    CourseGround ground, {
    Vector3? dir,
    double range = double.infinity,
  }) {
    final sites = dir == null
        ? atlas.sites.where((s) => s.kind == SiteKind.track)
        : atlas.sitesNear(dir, range, kinds: {SiteKind.track});
    return [for (final s in sites) ...ofSite(s, ground)];
  }

  /// La de tierra del sitio y, si hay agua honda cerca, la de agua.
  static List<RaceTrack> ofSite(Site s, CourseGround ground) {
    final up = Vector3(s.x, s.y, s.z)..normalize();
    final (e1, e2) = _basis(up);
    final a = s.id * _golden;
    final forward = e1 * math.cos(a) + e2 * math.sin(a);
    // Los sitios de la costa caen a veces en el bajo: el poste va a la
    // tierra firme más cercana.
    final post = nearestLand(up, ground);
    final out = <RaceTrack>[
      if (post != null)
        RaceTrack(
          id: s.id * 2,
          siteId: s.id,
          kind: RaceKind.land,
          start: post,
          forward: forward,
        ),
    ];
    final water = nearestWater(up, ground);
    if (water != null) {
      // Corre a lo largo de la costa: de costado a la dirección del agua.
      final toWater = water - up * water.dot(up);
      final along = toWater.length2 > 1e-14
          ? up.cross(toWater.normalized())
          : forward;
      out.add(
        RaceTrack(
          id: s.id * 2 + 1,
          siteId: s.id,
          kind: RaceKind.water,
          start: water,
          forward: along..normalize(),
        ),
      );
    }
    return out;
  }

  /// Hasta dónde se corre el poste para quedar en tierra firme (u).
  static const landReach = 200.0;

  /// [up] si es tierra firme (≥ [TerrainCourse.minLand] sobre el mar, sin
  /// lago); si no, la más cercana a ≤ [landReach] u, o null.
  static Vector3? nearestLand(Vector3 up, CourseGround ground) {
    bool dry(Vector3 p) {
      final q = ground.probe(p);
      return q.water == null && q.height >= TerrainCourse.minLand + 1;
    }

    if (dry(up)) return up;
    final (e1, e2) = _basis(up);
    for (var d = 20.0; d <= landReach; d += 20) {
      for (var k = 0; k < 12; k++) {
        final a = k * math.pi / 6;
        final p =
            (up + (e1 * math.cos(a) + e2 * math.sin(a)) * (d / ground.radius))
              ..normalize();
        if (dry(p)) return p;
      }
    }
    return null;
  }

  /// Agua honda alrededor del muelle: un disco de este radio (u). Así no
  /// sale de una laguna chica de los llanos.
  static const roomRadius = 60.0;

  /// El agua honda más cercana a ≤ [waterReach] u de [up] con lugar para
  /// correr (un disco de [roomRadius] u, todo de ≥
  /// [TerrainCourse.minDepth] de hondo), o null.
  static Vector3? nearestWater(Vector3 up, CourseGround ground) {
    final (e1, e2) = _basis(up);
    bool deep(Vector3 p) {
      final q = ground.probe(p);
      final w = q.water;
      return w != null && w - q.height >= TerrainCourse.minDepth;
    }

    for (var d = 30.0; d <= waterReach; d += 30) {
      for (var k = 0; k < 12; k++) {
        final a = k * math.pi / 6;
        final p =
            (up + (e1 * math.cos(a) + e2 * math.sin(a)) * (d / ground.radius))
              ..normalize();
        if (!deep(p)) continue;
        final (f1, f2) = _basis(p);
        var room = true;
        for (var j = 0; j < 8 && room; j++) {
          final b = j * math.pi / 4;
          final q =
              (p +
                    (f1 * math.cos(b) + f2 * math.sin(b)) *
                        (roomRadius / ground.radius))
                ..normalize();
          if (!deep(q)) room = false;
        }
        if (room) return p;
      }
    }
    return null;
  }

  static (Vector3, Vector3) _basis(Vector3 up) {
    final helper = up.y.abs() < 0.9 ? Vector3(0, 1, 0) : Vector3(1, 0, 0);
    final e1 = up.cross(helper)..normalize();
    final e2 = up.cross(e1)..normalize();
    return (e1, e2);
  }
}
