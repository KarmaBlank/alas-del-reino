import 'package:vector_math/vector_math.dart';

import '../../flight/domain/spawn_point.dart';
import '../../planet/domain/planet_config.dart';
import '../../planet/domain/terrain_sampler.dart';
import '../../scenery/domain/scenery_keepout.dart';
import '../domain/practice_clearing.dart';

/// El claro de práctica de un planeta (`tutorial_combate.md` §2), solo
/// del terreno natural y la semilla: el mismo en todas las PCs y en
/// cualquier isolate.
abstract final class PracticeSite {
  static final Map<String, ClearingLayout> _memo = {};

  /// El punto de inicio del planeta (como `WorldGame.startPoint`, sin
  /// voxels ni fogatas).
  static Vector3 startOf(TerrainSampler s) {
    final dir = findSpawnDirection(
      elevationAt: (d) => s.elevation(d.x, d.y, d.z),
      preferred: TerrainSampler.startDirection,
      seed: s.config.seed,
      accept: (d) => s.plates.continentAt(d.x, d.y, d.z).id == s.plates.startId,
    );
    return dir * s.surfaceRadius(dir.x, dir.y, dir.z);
  }

  /// El claro de [s] (se calcula una vez por planeta).
  static ClearingLayout of(TerrainSampler s) =>
      _memo.putIfAbsent(_key(s.config), () => _find(s));

  static String _key(PlanetConfig c) => '${c.seed}/${c.radius}';

  static ClearingLayout _find(TerrainSampler s) {
    final cfg = s.config;
    return PracticeClearing.find(
      start: startOf(s),
      seed: cfg.seed,
      surface: (d) => s.surfaceRadius(d.x, d.y, d.z),
      water: (d) {
        final e = s.elevation(d.x, d.y, d.z);
        if (e <= 0) return true;
        final lake = s.lakeLevel(d.x, d.y, d.z);
        return lake != null && e * cfg.maxElevation < lake;
      },
    );
  }

  /// Lo que la escenografía deja vacío: del muñeco de brazo a la diana,
  /// [PracticeClearing.clearRadius] a cada lado (el claro y la línea de
  /// tiro).
  static List<SceneryKeepout> keepoutsOf(TerrainSampler s) {
    final l = of(s);
    return [
      SceneryKeepout(l.armDummy, l.target, PracticeClearing.clearRadius),
    ];
  }

  /// Lo mismo desde la configuración (para armar los trabajos).
  static List<SceneryKeepout> keepoutsFor(PlanetConfig c) =>
      _keep.putIfAbsent(_key(c), () => keepoutsOf(TerrainSampler(c)));

  static final Map<String, List<SceneryKeepout>> _keep = {};
}
