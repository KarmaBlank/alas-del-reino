import 'dart:io';

import 'package:flutter_test/flutter_test.dart';

import '../tool/luz_comun.dart';

/// Cada material con la luz común lleva la copia al día de
/// `tool/luz_comun.glsl` (`docs/specs/iluminacion.md` §1).
void main() {
  final bloque = File('tool/luz_comun.glsl').readAsStringSync();
  for (final p in lucesComunes) {
    test('$p lleva la luz común al día', () {
      final m = File(p).readAsStringSync().replaceAll('\r\n', '\n');
      final nuevo = conLuzComun(m, bloque.replaceAll('\r\n', '\n'));
      expect(nuevo, isNotNull, reason: 'sin las marcas luz_comun');
      expect(nuevo, m,
          reason: 'desparejo: correr `dart run tool/luz_comun.dart`');
    });
  }
}
