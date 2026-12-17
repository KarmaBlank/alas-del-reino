import 'dart:io' show Platform;

import 'package:vector_math/vector_math.dart';

import '../../planet/domain/planet_config.dart';
import '../domain/cave_field.dart';
import '../domain/cave_geology.dart';
import '../domain/cave_world_v3.dart';
import '../domain/voxel_grid.dart';
import 'dig_base.dart';

/// El interruptor de las cuevas v3 (`cuevas_v3.md` §6.1, paso 3):
/// `ALAS_CUEVAS_V3=1` reemplaza las cuevas de ruido de v2 por la red de
/// galerías en el mallado, la luz, la ocupación y la física. Se lee del
/// entorno del proceso, así que los isolates ven lo mismo que el juego.
final bool cavesV3 = Platform.environment['ALAS_CUEVAS_V3'] == '1';

/// El campo de cuevas de [config] para este isolate ([CaveField.of]), con
/// las cuevas v3 enganchadas si el interruptor está prendido. [base]: el
/// suelo natural del picado (el agua cuenta como el mar, como en
/// `buildDigCaves`: ninguna galería pasa bajo un lago).
CaveField caveFieldOf(PlanetConfig config, DigBase base) {
  final f = CaveField.of(config.seed, config.radius);
  if (cavesV3 && f.v3 == null) {
    final sea = config.radius;
    f.v3 = CaveWorldV3(CaveGeology(config.seed, sea), (x, y, z) {
      final uv = VoxelGrid.faceUv(Vector3(x, y, z).normalized());
      final g = base.at(uv.face, uv.u, uv.v);
      return g.wet ? sea : g.radius;
    });
  }
  return f;
}

/// El campo de cuevas de [config] para preguntar desde afuera del picado
/// (el pasto, la vegetación, el terreno de lejos), con su propio suelo
/// natural ([DigBase]): uno por isolate y semilla. Para
/// [CaveField.openAt].
CaveField caveSurfaceOf(PlanetConfig config) {
  final hit = _surface;
  if (hit != null && hit.seed == config.seed && hit.sea == config.radius) {
    return hit;
  }
  return _surface = caveFieldOf(config, DigBase.of(config));
}

CaveField? _surface;
