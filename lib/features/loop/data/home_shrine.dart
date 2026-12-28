import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import '../../guide/data/practice_site.dart';
import '../../planet/domain/planet_config.dart';
import '../../planet/domain/terrain_sampler.dart';
import '../../scenery/domain/scenery_keepout.dart';
import '../domain/shrine_field.dart';

/// El santuario del inicio (`santuarios_y_mazmorras.md` §1.1): a ~1 min
/// corriendo de donde apareces, en un llano, con sus anillos a la vista
/// desde ahí. Solo del terreno natural y la semilla: el mismo en todas
/// las PCs y en cualquier isolate.
abstract final class HomeShrine {
  /// A qué distancia del inicio (u): a 4,2 u/s son 35–75 s. Gana el más
  /// cercano de los que se ven.
  static const nearest = 150.0, farthest = 315.0;

  /// Lo que la escenografía deja libre: el santuario y los primeros pasos
  /// hacia él, para que un árbol pegado a la cara no lo tape.
  static const clearRadius = 17.0, lane = 40.0, laneRadius = 2.5;

  static final Map<String, Vector3?> _memo = {};
  static final Map<String, List<SceneryKeepout>> _keep = {};
  static String _key(PlanetConfig c) => '${c.seed}/${c.radius}';

  /// El pie del pedestal, o null si no hay dónde.
  static Vector3? of(TerrainSampler s) =>
      _memo.putIfAbsent(_key(s.config), () => _find(s));

  static List<SceneryKeepout> keepoutsOf(TerrainSampler s) {
    final at = of(s);
    if (at == null) return const [];
    final from = PracticeSite.startOf(s);
    final to = at - from;
    final end = from + to * (lane / to.length);
    return [
      SceneryKeepout(at, at, clearRadius),
      SceneryKeepout(from, end, laneRadius),
    ];
  }

  static List<SceneryKeepout> keepoutsFor(PlanetConfig c) =>
      _keep.putIfAbsent(_key(c), () => keepoutsOf(TerrainSampler(c)));

  static Vector3? _find(TerrainSampler s) {
    final cfg = s.config;
    final start = PracticeSite.startOf(s);
    final up = start.normalized();
    final a = up.cross(up.y.abs() < 0.9 ? Vector3(0, 1, 0) : Vector3(1, 0, 0))
      ..normalize();
    final b = up.cross(a);
    double ground(Vector3 d) => s.surfaceRadius(d.x, d.y, d.z);
    bool wet(Vector3 d) {
      final e = s.elevation(d.x, d.y, d.z);
      if (e * cfg.maxElevation < 2) return true;
      final lake = s.lakeLevel(d.x, d.y, d.z);
      return lake != null && e * cfg.maxElevation < lake + 0.5;
    }

    final clearing = PracticeSite.of(s).center;
    final eye = start + up * 0.3;
    Vector3? best;
    var bestCost = double.infinity;
    for (var r = nearest; r <= farthest; r += 15) {
      for (var k = 0; k < 36; k++) {
        final t = 2 * math.pi * k / 36;
        final d = (start + a * (r * math.cos(t)) + b * (r * math.sin(t)))
            .normalized();
        if (wet(d)) continue;
        final p = d * ground(d);
        if (p.distanceTo(clearing) < 60) continue;
        if (cfg.atlas?.sitesNear(d, 90).isNotEmpty ?? false) continue;
        final slope = ShrineField.ringSlope(p, ground, wet);
        if (slope == null || slope > 0.4) continue;
        // Que se vean los anillos desde el inicio.
        final top = p + d * ShrineRings.height;
        var hidden = 0;
        for (var i = 1; i < 60 && hidden < 4; i++) {
          final q = eye + (top - eye) * (i / 60);
          if (ground(q.normalized()) > q.length) hidden++;
        }
        final cost = slope + hidden * 0.5 + (r - nearest) * 0.001;
        if (cost < bestCost) {
          bestCost = cost;
          best = p;
        }
      }
    }
    return best;
  }
}

/// Los santuarios del planeta (`santuarios_y_mazmorras.md` §2.1). Salen del
/// terreno de la semilla y no del que se pisa: así cavar, regar o construir
/// al lado no mueve un santuario, y todos los ven en el mismo lugar.
ShrineField shrineFieldOf(TerrainSampler s) => ShrineField(
      seed: s.config.seed,
      seaRadius: s.config.radius,
      surfaceRadius: (d) => s.surfaceRadius(d.x, d.y, d.z),
      seabed: (d) =>
          s.config.radius + s.elevation(d.x, d.y, d.z) * s.config.maxElevation,
      drowned: (d) {
        final lake = s.lakeLevel(d.x, d.y, d.z);
        return lake != null &&
            s.surfaceRadius(d.x, d.y, d.z) < s.config.radius + lake + 0.3;
      },
      homeSpot: HomeShrine.of(s),
    );
