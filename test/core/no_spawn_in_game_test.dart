import 'dart:io';

import 'package:flutter_test/flutter_test.dart';

/// Regla de `rendimiento.md` §9.6.2: en pleno juego no se crea ningún
/// isolate (`compute`, `Isolate.run`); el trabajo va a `WorkerPool`.
/// Crear uno congela la UI ~100 ms en Windows.
///
/// Solo se permiten donde corren una vez, en la pantalla de carga o en
/// herramientas aparte. Cada excepción dice por qué.
const _allowed = {
  // Pantalla de carga: el atlas del planeta, en 6 núcleos.
  'lib/features/planet/data/atlas_loader.dart',
  // Pantalla de carga: arma todo lo visible de una vez (§7.0).
  'lib/features/planet/presentation/planet_renderer.dart:load',
  // Pantalla de carga: plan de pistas, arenas, aldeas y recursos del
  // escenario, una vez por planeta.
  'lib/features/race/presentation/track_controller.dart:load',
  'lib/features/villages/presentation/arena_controller.dart',
  'lib/features/villages/presentation/village_controller.dart:plan',
  'lib/features/scenery/presentation/scenery_renderer.dart',
  // Laboratorio de voxels: herramienta aparte, no es el juego.
  'lib/features/voxels/presentation/voxel_lab_page.dart',
  'lib/features/voxels/presentation/voxel_renderer.dart',
  // El grupo de los titanes se pasa al final (otra rama lo está tocando).
  'lib/features/colossi/presentation/colossus_controller.dart',
};

final _spawn = RegExp(r'\bcompute\(|Isolate\.run\(');

void main() {
  test('nada de compute ni Isolate.run en pleno juego', () {
    final offenders = <String>[];
    for (final f in Directory('lib').listSync(recursive: true)) {
      if (f is! File || !f.path.endsWith('.dart')) continue;
      final path = f.path.replaceAll('\\', '/');
      if (path.endsWith('core/workers/worker_pool.dart')) continue;
      final lines = f.readAsLinesSync();
      for (var i = 0; i < lines.length; i++) {
        final l = lines[i];
        if (l.trimLeft().startsWith('//') || !_spawn.hasMatch(l)) continue;
        if (_allowed.contains(path) || _allowed.contains('$path:${_site(lines, i)}')) {
          continue;
        }
        offenders.add('$path:${i + 1}: ${l.trim()}');
      }
    }
    expect(offenders, isEmpty,
        reason: 'Usá WorkerPool.shared (trozos) o WorkerPool.heavy (lento).');
  });
}

/// Nombre de la función que contiene la línea [i] (la última
/// declaración que empieza en la columna 0 o 2), para permitir solo el
/// sitio de carga de un archivo que también trabaja en pleno juego.
String _site(List<String> lines, int i) {
  final decl = RegExp(
      r'^ {0,2}(?:static )?(?:Future<[^>]*>|void|\w[\w<>?, ]*) (_?\w+)\(');
  for (var j = i; j >= 0; j--) {
    final m = decl.firstMatch(lines[j]);
    if (m != null) {
      final name = m.group(1)!;
      return name.startsWith('_') ? name.substring(1) : name;
    }
  }
  return '';
}
