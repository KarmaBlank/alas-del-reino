import 'dart:convert';
import 'dart:io';

import 'package:alas_del_reino/features/building/data/building_store.dart';
import 'package:alas_del_reino/features/building/domain/build_state.dart';
import 'package:flutter_test/flutter_test.dart';

/// Respaldo antes de migrar un mundo de antes de v3
/// (`construccion_v3.md` §9).
void main() {
  late Directory root;
  setUp(() => root = Directory.systemTemp.createTempSync('obra_bak'));
  tearDown(() => root.deleteSync(recursive: true));

  File world() => File([root.path, 'mundos', '7', 'bases.json']
      .join(Platform.pathSeparator));
  File bak() => File('${world().path}.pre_v3.bak');

  test('un mundo de antes de v3 se copia tal cual antes de migrarse', () {
    final old = jsonEncode({'v': 2, 'bases': []});
    world()
      ..parent.createSync(recursive: true)
      ..writeAsStringSync(old);
    final d = BuildingStore(root: root).loadWorld(7);
    expect(d, isNotNull);
    expect(bak().readAsStringSync(), old);
    // Guardar el mundo migrado no toca el respaldo, y cargar otra vez
    // (ya en v3) no lo pisa.
    BuildingStore(root: root)
        .saveWorld(7, {'v': BuildState.formatVersion, 'bases': []});
    BuildingStore(root: root).loadWorld(7);
    expect(bak().readAsStringSync(), old);
  });

  test('sin versión también es de antes; uno de v3 no se respalda', () {
    world()
      ..parent.createSync(recursive: true)
      ..writeAsStringSync(jsonEncode({'bases': []}));
    BuildingStore(root: root).loadWorld(7);
    expect(bak().existsSync(), isTrue);
    bak().deleteSync();
    world().writeAsStringSync(
        jsonEncode({'v': BuildState.formatVersion, 'bases': []}));
    BuildingStore(root: root).loadWorld(7);
    expect(bak().existsSync(), isFalse);
  });
}
