import 'dart:convert';
import 'dart:io';

import '../../../core/save/save_paths.dart';
import '../domain/world_list.dart';

/// La lista de mundos en `%APPDATA%\alas_del_reino\mundos.json`
/// (`mundos.md` §3). Es de la máquina, no de una partida: va en la raíz.
///
/// La migración: si no hay lista, se crea con «Mi primer mundo» apuntando
/// a la raíz, donde ya está la partida de siempre. No se mueve, copia ni
/// borra nada; correrla otra vez no cambia nada (idempotente).
class WorldStore {
  WorldStore({File? file}) : _override = file;

  final File? _override;

  File? get _file => _override ?? SavePaths.rootFile('mundos.json');

  /// La lista (creándola si no existe).
  WorldList load() {
    final f = _file;
    if (f == null) return WorldList.initial();
    try {
      if (f.existsSync()) {
        return WorldList.fromJson(jsonDecode(f.readAsStringSync()));
      }
    } catch (_) {
      // Ilegible: no se pisa; se juega con la lista de siempre.
      return WorldList.initial();
    }
    final list = WorldList.initial();
    save(list);
    return list;
  }

  /// Escribe la lista (atómico: a un temporal y luego se renombra).
  void save(WorldList list) {
    final f = _file;
    if (f == null) return;
    try {
      f.parent.createSync(recursive: true);
      final tmp = File('${f.path}.tmp')
        ..writeAsStringSync(const JsonEncoder.withIndent('  ')
            .convert(list.toJson()));
      tmp.renameSync(f.path);
    } catch (_) {
      // Sin quejarse.
    }
  }
}
