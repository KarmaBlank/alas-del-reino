import 'dart:io';

import '../../../core/save/save_paths.dart';
import '../data/world_store.dart';
import '../domain/world_list.dart';

/// El mundo de esta partida (`mundos.md` §4). Se elige al arrancar, antes
/// de que nada lea un guardado: `--mundo <id>` o el último jugado. Cambiar
/// de mundo relanza el juego con `--mundo <id>`: cada sistema lee su
/// guardado al arrancar y así nada queda a medias de un mundo y del otro.
abstract final class Worlds {
  static WorldList _list = WorldList.initial();
  static WorldEntry _current = _list.worlds.first;
  static final WorldStore _store = WorldStore();

  static WorldList get list => _list;
  static WorldEntry get current => _current;

  /// Elige el mundo de [args] (o el último) y apunta los guardados a su
  /// carpeta. La primera vez crea la lista con «Mi primer mundo» (la
  /// partida de siempre, sin moverla).
  static void choose(List<String> args) {
    _list = _store.load();
    final i = args.indexOf('--mundo');
    final asked = i >= 0 && i + 1 < args.length ? _list.byId(args[i + 1]) : null;
    _current = asked ?? _list.last;
    SavePaths.useWorld(_current.folder);
    _list.played(_current.id);
    _store.save(_list);
  }

  /// Crea un mundo nuevo (sin jugarlo todavía).
  static WorldEntry create(String name, int seed) {
    final w = _list.create(name, seed);
    _store.save(_list);
    return w;
  }

  /// Renombra [id].
  static void rename(String id, String name) {
    final w = _list.byId(id);
    if (w == null || name.trim().isEmpty) return;
    w.name = name.trim();
    _store.save(_list);
  }

  /// Los argumentos de este proceso (los pone `main`).
  static List<String> args = const [];

  /// Abre [id]: si es el de ahora, nada (false); si no, relanza el juego en
  /// ese mundo y cierra este proceso.
  static Future<bool> open(String id) async {
    if (id == _current.id || _list.byId(id) == null) return false;
    _list.lastId = id;
    _store.save(_list);
    final rest = <String>[];
    for (var k = 0; k < args.length; k++) {
      if (args[k] == '--mundo') {
        k++;
        continue;
      }
      rest.add(args[k]);
    }
    await Process.start(
      Platform.resolvedExecutable,
      [...rest, '--mundo', id],
      mode: ProcessStartMode.detached,
    );
    exit(0);
  }
}
