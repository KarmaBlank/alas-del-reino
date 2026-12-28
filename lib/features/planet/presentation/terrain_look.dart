import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

/// Los parámetros de luz y estilo de `terrain.fmat`, que comparten el
/// terreno, las rocas y los árboles (así todo se ve del mismo mundo).
void setTerrainLook(
  PreprocessedMaterial material, {
  required vm.Vector3 camera,
  vm.Vector3? sunDirection,
  vm.Vector3? fillColor,
  vm.Vector3? rimColor,
  vm.Vector3? bounceColor,
  double? time,
}) {
  eyeOf(material).setFrom(camera);
  final p = material.parameters
    ..setVec3('camera', camera)
    ..setVec3('pattern_origin', patternOriginOf(camera));
  if (time != null) p.setFloat('time', time);
  if (sunDirection != null) p.setVec3('sun_dir', sunDirection);
  if (fillColor != null) p.setVec3('fill_color', fillColor);
  if (rimColor != null) p.setVec3('rim_color', rimColor);
  if (bounceColor != null) p.setVec3('bounce_color', bounceColor);
}

final Expando<vm.Vector3> _eyes = Expando();

/// La cámara con la que [material] mide su fundido por distancia (el mismo
/// vector siempre, al día; NaN hasta la primera vez): con ella el motor se
/// salta lo que el shader pintaría en cero (`rendimiento.md` §10.8).
vm.Vector3 eyeOf(PreprocessedMaterial material) =>
    _eyes[material] ??= vm.Vector3.all(double.nan);

/// Origen del moteado del pasto (`pattern_origin`): la cámara redondeada
/// a 64 u. Lo que se mande al shader en coordenadas del moteado (las
/// huellas en la nieve, `clima.md` §10.8) se resta de aquí.
vm.Vector3 patternOriginOf(vm.Vector3 camera) => vm.Vector3(
      (camera.x / 64).floorToDouble() * 64,
      (camera.y / 64).floorToDouble() * 64,
      (camera.z / 64).floorToDouble() * 64,
    );
