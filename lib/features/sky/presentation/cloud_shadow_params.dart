import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../domain/cloud_field.dart';

/// Pasa a un material con `CloudShadow` (terreno, hierba) la capa de nubes
/// para que sus sombras caigan en el mismo lugar que las nubes que se ven.
void setCloudShadowParams(PreprocessedMaterial material, CloudField field) {
  material.parameters
    ..setVec4(
      'cloud_shell',
      vm.Vector4(
        field.innerRadius,
        field.outerRadius,
        field.seaRadius,
        field.coverage,
      ),
    )
    ..setFloat('cloud_scale', field.coverageScale)
    ..setVec3('cloud_wind', CloudField.wind)
    ..setVec3('cloud_seed', field.seedOffset);
}
