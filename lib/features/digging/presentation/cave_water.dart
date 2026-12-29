import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../planet/presentation/ripple_uniforms.dart';

/// El agua de las cuevas (`water.md` §20): la misma de los lagos
/// (`lake.fmat`), con la luz de la cueva en lugar del cielo. Una sola para
/// las pozas de las salas y los lagos de los acuíferos.
class CaveWater {
  PreprocessedMaterial? material;
  bool _loading = false;

  /// Lo que refleja de canto y de frente: la roca en penumbra.
  static final _side = vm.Vector3(0.10, 0.12, 0.17);
  static final _above = vm.Vector3(0.045, 0.055, 0.08);

  /// El color propio del lago a la luz de la cueva.
  static final _own = vm.Vector3(0.035, 0.16, 0.17);

  Future<void> load() async {
    if (_loading) return;
    _loading = true;
    material = await loadFmatMaterial('assets/materials/lake.fmat')
      ..parameters.setVec3('sky_horizon', _side)
      ..parameters.setVec3('sky_zenith', _above)
      ..parameters.setVec3('shallow_color', _own)
      ..parameters.setFloat('daylight', 1)
      ..parameters.setFloat('lake_wind', 0.12)
      ..parameters.setFloat('mirror_on', 0)
      ..parameters.setFloat('water_shadow', 0)
      ..parameters.setVec4('cloud_shell', vm.Vector4(12550, 12670, 12500, 0));
  }

  /// Los rizos, los anillos de lo que toca el agua y la cámara. El sol va
  /// bajo el suelo: acá no brilla.
  void step(double clock, vm.Vector3 camera, RippleUniforms ripples) {
    final m = material;
    if (m == null) return;
    m.parameters
      ..setFloat('time', clock % 1000)
      ..setVec3('camera_pos', camera)
      ..setVec3('sun_dir', -camera.normalized());
    ripples.applyTo(m);
  }
}
