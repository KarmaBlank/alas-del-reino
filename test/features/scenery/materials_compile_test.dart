@TestOn('vm')
library;

import 'dart:convert';
import 'dart:io';

// ignore: implementation_imports
import 'package:flutter_scene/src/fmat/build_materials.dart'
    show emitFragmentShaderVariants;
// ignore: implementation_imports
import 'package:flutter_scene/src/fmat/fmat.dart';
import 'package:flutter_test/flutter_test.dart';

/// Los materiales de la escenografía v2 y del suelo compilan con `impellerc` para
/// OpenGL ES (el de Windows) en todas sus variantes: color, sombras,
/// profundidad y vértices. Así se revisan sin `flutter build` (la carpeta
/// `build/` la usa otra sesión).
const _materials = [
  'assets/materials/scenery.fmat',
  'assets/materials/impostor.fmat',
  // El suelo que recibe la sombra de los árboles (`lighting.md` §7).
  'assets/materials/grass.fmat',
  'assets/materials/grass_tiles.fmat',
  'assets/materials/terrain.fmat',
  // El agua, también vista desde abajo (`water.md` §6.2).
  'assets/materials/water.fmat',
];

void main() {
  final flutterRoot = Platform.environment['FLUTTER_ROOT'] ?? r'C:\tools\flutter';
  final impellerc = File(
    '$flutterRoot/bin/cache/artifacts/engine/windows-x64/impellerc.exe',
  );
  final sceneShaders = _packageRoot('flutter_scene')?.resolve('shaders/');

  for (final path in _materials) {
    test('$path compila', () async {
      final compiled = compileFmat(
        File(path).readAsStringSync(),
        fileName: path,
      );
      final sources = <String, String>{
        ...emitFragmentShaderVariants(compiled, generateShadowVariant: true),
        ...compiled.vertexGlsl,
      };
      for (final kind in DepthSurfaceKind.values) {
        sources['${compiled.material.name}_${kind.name}'] =
            emitFragmentGlsl(compiled.material, depthSurface: kind);
      }
      final temp = Directory.systemTemp.createTempSync('fmat_scenery');
      try {
        for (final MapEntry(key: name, value: glsl) in sources.entries) {
          final vertex = compiled.vertexGlsl.containsKey(name);
          final input = File('${temp.path}/$name.${vertex ? 'vert' : 'frag'}')
            ..writeAsStringSync(glsl);
          final r = await Process.run(impellerc.path, [
            '--opengl-es',
            '--input-type=${vertex ? 'vert' : 'frag'}',
            '--input=${input.path}',
            '--sl=${temp.path}/$name.out',
            '--spirv=${temp.path}/$name.spirv',
            '--define=IMPELLER_TARGET_OPENGLES',
            '--include=${sceneShaders!.toFilePath()}',
            '--include=${impellerc.parent.path}/shader_lib',
            '--gles-language-version=300',
          ]);
          expect(r.exitCode, 0, reason: '$name\n${r.stdout}\n${r.stderr}');
        }
      } finally {
        temp.deleteSync(recursive: true);
      }
    }, skip: impellerc.existsSync() ? false : 'sin impellerc');
  }
}

Uri? _packageRoot(String name) {
  final config = File('.dart_tool/package_config.json');
  if (!config.existsSync()) return null;
  final json = jsonDecode(config.readAsStringSync()) as Map<String, Object?>;
  for (final p in (json['packages']! as List).cast<Map<String, Object?>>()) {
    if (p['name'] == name) {
      // Relativo a ese archivo si es la copia propia (`third_party/`).
      final root =
          config.absolute.uri.resolve(p['rootUri']! as String);
      return root.path.endsWith('/') ? root : Uri.parse('$root/');
    }
  }
  return null;
}
