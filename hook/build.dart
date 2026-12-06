import 'package:flutter_scene/build_hooks.dart';
import 'package:hooks/hooks.dart';

void main(List<String> args) async {
  await build(args, (input, output) async {
// flutter_scene:init:start
    // Import .glb and .fscene sources under assets/, loadable by source path
    // with loadScene (and hot-reloadable). A no-op when there are no scenes.
    buildScenes(buildInput: input, buildOutput: output);
    // Compile .fmat materials under assets/, loadable by source path with
    // loadFmatMaterial (and hot-reloadable). A no-op when there are none.
    await buildMaterials(buildInput: input, buildOutput: output);
// flutter_scene:init:end
    // Shaders propios de pantalla: las nubes a media resolución
    // (`docs/specs/clouds.md` §3, `CloudPass`).
    await buildTargetShaderBundleJson(
      buildInput: input,
      buildOutput: output,
      manifestFileName: 'shaders/clouds.shaderbundle.json',
      // El mismo dialecto que los shaders del motor (GLSL ES 3.00): si no,
      // OpenGL no enlaza el fragmento con su vértice de pantalla completa.
      glesLanguageVersion: 300,
    );
  });
}
