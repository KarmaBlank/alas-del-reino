import 'dart:io';

import 'package:alas_del_reino/core/session/test_sandbox.dart';
import 'package:flutter_test/flutter_test.dart';

void main() {
  final sep = Platform.pathSeparator;

  test('--prueba guarda junto al real, nunca en alas_del_reino', () {
    final root = TestSandbox.rootFor('C:${sep}AD', ['--prueba']);
    expect(root, 'C:${sep}AD${sep}alas_del_reino_prueba');
    // Los sistemas escriben en <APPDATA>\alas_del_reino: con APPDATA en
    // la carpeta de prueba, eso queda dentro de ella.
    expect('$root${sep}alas_del_reino'.startsWith('C:${sep}AD${sep}alas_del_reino$sep'),
        isFalse);
  });

  test('--prueba con --jugador 2 usa otra carpeta', () {
    expect(TestSandbox.rootFor('X', ['--prueba', '--jugador', '2']),
        'X${sep}alas_del_reino_prueba_2');
    expect(TestSandbox.rootFor('X', ['--jugador', '1', '--prueba']),
        'X${sep}alas_del_reino_prueba');
  });

  test('solo se copian los ajustes', () {
    expect(TestSandbox.copied, ['ajustes.json']);
  });
}
