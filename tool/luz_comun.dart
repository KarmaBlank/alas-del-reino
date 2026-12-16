// Copia la luz común (`tool/luz_comun.glsl`) entre las marcas
// `// luz_comun:inicio` y `// luz_comun:fin` de cada material que la usa
// (`docs/specs/iluminacion.md` §1). El motor no deja `#include` de
// archivos propios en los `.fmat`; así hay una sola fuente.
//
// Uso: `dart run tool/luz_comun.dart` (la prueba `luz_comun_test` falla si
// algún material quedó desparejo).
import 'dart:io';

/// Los materiales con la luz común.
const lucesComunes = [
  'assets/materials/terrain.fmat',
  'assets/materials/grass.fmat',
  'assets/materials/grass_tiles.fmat',
  'assets/materials/foliage.fmat',
  'assets/materials/scenery.fmat',
];

const _inicio = '  // luz_comun:inicio';
const _fin = '  // luz_comun:fin';

/// [material] con el bloque reemplazado por [bloque] (que ya trae sus
/// marcas). null si el material no tiene las marcas.
String? conLuzComun(String material, String bloque) {
  final a = material.indexOf(_inicio);
  final b = material.indexOf(_fin);
  if (a < 0 || b < a) return null;
  final fin = material.indexOf('\n', b);
  return material.substring(0, a) +
      bloque.trimRight() +
      material.substring(fin < 0 ? material.length : fin);
}

void main() {
  final bloque = File('tool/luz_comun.glsl').readAsStringSync();
  for (final p in lucesComunes) {
    final f = File(p);
    final viejo = f.readAsStringSync();
    final nuevo = conLuzComun(viejo, bloque);
    if (nuevo == null) {
      stderr.writeln('$p: sin las marcas de luz_comun');
      exitCode = 1;
      continue;
    }
    if (nuevo != viejo) {
      f.writeAsStringSync(nuevo);
      stdout.writeln('$p: actualizado');
    }
  }
}
