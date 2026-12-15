import 'dart:io';

import 'package:alas_del_reino/features/worlds/data/world_store.dart';
import 'package:alas_del_reino/features/worlds/domain/world_list.dart';
import 'package:flutter_test/flutter_test.dart';

/// `mundos.md` (dueño, 2026-12-15): «un mundo que empiece desde cero» sin
/// perder el suyo.
void main() {
  test('la lista nueva es «Mi primer mundo» en la raíz, semilla 42', () {
    final l = WorldList.initial();
    expect(l.worlds, hasLength(1));
    final w = l.worlds.single;
    expect(w.name, 'Mi primer mundo');
    expect(w.seed, 42);
    expect(w.folder, isEmpty);
    expect(l.last.id, WorldList.firstId);
  });

  test('un mundo nuevo tiene su carpeta propia y queda primero al jugarlo',
      () {
    final l = WorldList.initial();
    final t = DateTime(2099, 1, 1);
    final w = l.create('  Prueba  ', 1234, now: t);
    expect(w.name, 'Prueba');
    expect(w.folder, w.id);
    expect(w.folder, isNotEmpty);
    final w2 = l.create('', 99, now: t);
    expect(w2.id, isNot(w.id));
    expect(w2.name, 'Mundo 3');
    l.played(w.id, now: t.add(const Duration(hours: 1)));
    expect(l.sorted.first.id, w.id);
    expect(l.last.id, w.id);
  });

  test('ida y vuelta por JSON; la partida de la raíz nunca se pierde', () {
    final l = WorldList.initial()..create('Otro', 7);
    final back = WorldList.fromJson(l.toJson());
    expect(back.worlds.map((w) => (w.id, w.seed, w.folder)),
        l.worlds.map((w) => (w.id, w.seed, w.folder)));
    final sinRaiz = WorldList.fromJson({
      'mundos': [
        {'id': 'x', 'nombre': 'X', 'semilla': 5, 'carpeta': 'x'},
      ],
    });
    expect(sinRaiz.worlds.any((w) => w.folder.isEmpty), isTrue);
    expect(WorldList.fromJson('basura').worlds.single.seed, 42);
  });

  test('semillas al azar positivas y < 2³⁰', () {
    for (var i = 0; i < 200; i++) {
      final s = WorldList.randomSeed();
      expect(s, inInclusiveRange(0, (1 << 30) - 1));
    }
  });

  test('la migración crea la lista una vez y no toca nada más', () {
    final dir = Directory.systemTemp.createTempSync('mundos_');
    try {
      final f = File('${dir.path}${Platform.pathSeparator}mundos.json');
      final store = WorldStore(file: f);
      final first = store.load();
      expect(f.existsSync(), isTrue);
      final text = f.readAsStringSync();
      final again = store.load();
      expect(f.readAsStringSync(), text);
      expect(again.worlds.single.id, first.worlds.single.id);
      // Una lista ilegible no se pisa.
      f.writeAsStringSync('{no es json');
      store.load();
      expect(f.readAsStringSync(), '{no es json');
    } finally {
      dir.deleteSync(recursive: true);
    }
  });
}
