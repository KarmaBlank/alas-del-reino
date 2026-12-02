// El ruido del motor importa Flutter, así que el mapa corre con
// `flutter test` en vez de `dart run`:
//   $env:MAP_ARGS = "42 1024 planet_map.png"; flutter test tool/planet_map_test.dart
import 'dart:io';

import 'package:flutter_test/flutter_test.dart';

import 'planet_map.dart' as planet_map;

void main() {
  test('mapa del planeta', () {
    final args = Platform.environment['MAP_ARGS'];
    planet_map.main(args == null ? const [] : args.split(' '));
  }, timeout: Timeout.none);
}
