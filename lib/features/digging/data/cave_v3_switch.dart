import 'dart:io' show Platform;

import 'package:vector_math/vector_math.dart';

import '../../planet/domain/planet_config.dart';
import '../domain/cave_field.dart';
import '../domain/cave_geology.dart';
import '../domain/cave_network.dart';
import '../domain/cave_surface.dart';
import '../domain/cave_world_v3.dart';
import '../domain/rock_shape.dart';
import '../domain/voxel_grid.dart';
import 'dig_base.dart';

/// El interruptor de las cuevas v3 (`cuevas_v3.md` §6.1, paso 3):
/// `ALAS_CUEVAS_V3=1` reemplaza las cuevas de ruido de v2 por la red de
/// galerías en el mallado, la luz, la ocupación y la física. Se lee del
/// entorno del proceso, así que los isolates ven lo mismo que el juego.
final bool cavesV3 = Platform.environment['ALAS_CUEVAS_V3'] == '1';

/// `ALAS_BOCAS_ALTAS=1`: las entradas rajan los acantilados como antes de
/// `cuevas_v2.md` §13.11, para comparar.
final bool _banded = Platform.environment['ALAS_BOCAS_ALTAS'] != '1';

/// `ALAS_ROCA=0`: sin la forma de roca ([RockShape]), para comparar.
final bool _noRock = Platform.environment['ALAS_ROCA'] == '0';

/// El campo de cuevas de [config] para este isolate ([CaveField.of]), con
/// las cuevas v3 enganchadas si el interruptor está prendido. [base]: el
/// suelo natural del picado (el agua cuenta como el mar, como en
/// `buildDigCaves`: ninguna galería pasa bajo un lago).
CaveField caveFieldOf(PlanetConfig config, DigBase base) {
  final f = CaveField.of(config.seed, config.radius);
  if (_noRock) RockShape.on = false;
  if (_banded) {
    f.groundAt ??= (x, y, z) {
      final uv = VoxelGrid.faceUv(Vector3(x, y, z).normalized());
      return base.at(uv.face, uv.u, uv.v).radius;
    };
  }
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

/// Dónde las cuevas abrieron la superficie para [config] ([CaveSurface]:
/// el campo y las cuevas de picar), para preguntar desde afuera del
/// picado (el pasto, la vegetación, el terreno de lejos): uno por isolate
/// y semilla. `caveSurfaceOf(config).openAt(x, y, z, suelo)`.
CaveSurface caveSurfaceOf(PlanetConfig config) {
  final hit = _surface;
  if (hit != null &&
      hit.seed == config.seed &&
      hit.field.sea == config.radius) {
    return hit;
  }
  final base = DigBase.shared(config);
  final sea = config.radius;
  return _surface = CaveSurface(config.seed, caveFieldOf(config, base),
      (d) {
    final f = VoxelGrid.faceUv(d);
    final g = base.at(f.face, f.u, f.v);
    return g.wet ? sea : g.radius;
  });
}

CaveSurface? _surface;

/// Un pedido de red v3 para un isolate: la del juego no se arma en su
/// hilo ([CaveWorldV3.waitForNetworks]).
typedef CaveNetworkJob = ({PlanetConfig config, (int, int, int) region});

/// Arma la red de la región del pedido (para `compute`): la misma que
/// armaría el hilo del juego, porque todo sale de la semilla y del suelo.
CaveNetwork buildCaveNetwork(CaveNetworkJob job) {
  final base = DigBase.shared(job.config);
  final sea = job.config.radius;
  return CaveNetwork(CaveGeology(job.config.seed, sea), job.region,
      (x, y, z) {
    final uv = VoxelGrid.faceUv(Vector3(x, y, z).normalized());
    final g = base.at(uv.face, uv.u, uv.v);
    return g.wet ? sea : g.radius;
  });
}
