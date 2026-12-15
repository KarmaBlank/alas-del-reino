import 'dart:convert';
import 'dart:io';

import 'package:alas_del_reino/core/save/save_paths.dart';
import 'package:alas_del_reino/features/creatures/data/creature_store.dart';
import 'package:alas_del_reino/features/creatures/domain/planet_codex.dart';
import 'package:alas_del_reino/features/worlds/presentation/worlds.dart';
import 'package:flutter_test/flutter_test.dart';

/// La migración contra una COPIA de una partida real (`mundos.md` §3):
/// `ALAS_MIGRACION_COPIA=1` y `APPDATA` apuntando a la carpeta que tiene
/// la copia de `alas_del_reino`. Sin eso, no corre.
void main() {
  final on = Platform.environment['ALAS_MIGRACION_COPIA'] == '1';
  test('la partida de siempre queda como «Mi primer mundo», intacta', () {
    final root = Directory(SavePaths.root!);
    Map<String, String> hashes() => {
          for (final e in root.listSync(recursive: true))
            if (e is File && !e.path.endsWith('mundos.json') &&
                !e.path.endsWith('mundos.json.tmp'))
              e.path: base64.encode(e.readAsBytesSync()),
        };
    final before = hashes();
    expect(before, isNotEmpty);
    Worlds.choose(const []);
    Worlds.choose(const []);
    expect(hashes(), before, reason: 'no se movió ni cambió nada');
    expect(Worlds.current.name, 'Mi primer mundo');
    expect(Worlds.current.seed, 42);
    expect(SavePaths.world, root.path);
    expect(Worlds.list.worlds, hasLength(1));
    expect(CreatureStore().modeOf(42), CodexMode.classic,
        reason: 'el Códice clásico de siempre');
    final j = jsonDecode(File('${root.path}${Platform.pathSeparator}mundos.json')
        .readAsStringSync()) as Map;
    expect((j['mundos'] as List).single['carpeta'], '');
  }, skip: on ? false : 'solo con ALAS_MIGRACION_COPIA=1');
}
