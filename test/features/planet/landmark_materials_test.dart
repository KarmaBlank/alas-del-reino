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

/// Los materiales de los puntos de interés (`worldgen.md` §13) compilan con `impellerc` para
/// OpenGL ES (el de Windows) en todas sus variantes: color, sombras,
/// profundidad y vértices. Así se revisan sin `flutter build` (la carpeta
/// `build/` la usa otra sesión).
const _materials = [
  'assets/materials/waterfall.fmat',
  'assets/materials/lake.fmat',
];

void main() {
  final flutterRoot = Platform.environment['FLUTTER_ROOT'] ?? r'C:\tools\flutter';
  final impellerc = File(
    '$flutterRoot/bin/cache/artifacts/engine/windows-x64/impellerc.exe',
  );
  final sceneShaders = _packageRoot('flutter_scene')?.resolve('shaders/');

  test('el agua quieta del mar refleja también mirando hacia abajo '
      '(water.md §14.5)', () {
    final src = File('assets/materials/water.fmat').readAsStringSync();
    // Se puede apagar para comparar, y el piso es 35 % en calma y 15 %
    // con oleaje, solo donde hay captura del espejo.
    expect(src, contains('name: mirror_floor, default: 1.0'));
    expect(src, contains('mix(0.15, 0.35, calm_water)'));
    expect(src, contains('float kf = mix(fresnel, mirror_k, planar.a);'));
  });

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
      final temp = Directory.systemTemp.createTempSync('fmat_landmarks');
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
