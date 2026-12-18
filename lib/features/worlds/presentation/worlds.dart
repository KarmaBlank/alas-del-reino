import 'package:flutter/foundation.dart';
import 'package:flutter/scheduler.dart';

import '../../../app/native_loading.dart';
import '../../../core/save/save_fence.dart';
import '../../../core/save/save_paths.dart';
import '../data/world_store.dart';
import '../domain/world_list.dart';

/// El mundo de esta partida (`mundos.md` §4). Se elige al arrancar, antes
/// de que nada lea un guardado: `--mundo <id>` o el último jugado. Cambiar
/// de mundo pasa dentro del proceso ([open], `mundos.md` §8): se desmonta
/// la página del juego entera y se vuelve a montar, así cada sistema lee
/// su guardado al arrancar y nada queda a medias de un mundo y del otro.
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

  /// La partida montada (`mundos.md` §8): cambia en cada cambio de mundo
  /// y es la clave de la página del juego; null mientras se desmonta el
  /// mundo viejo y se cambia de carpeta.
  static final ValueNotifier<int?> page = ValueNotifier(0);

  /// Lo que hay que soltar entre un mundo y otro, además de la página
  /// (estáticos con estado del mundo, hilos fijos): lo ponen los sistemas
  /// al arrancar y se corre con la página ya desmontada.
  static final List<Future<void> Function()> resets = [];

  /// Si está cambiando de mundo ahora.
  static bool get switching => _switching;
  static bool _switching = false;

  /// Cuántos cambios de mundo van en este proceso.
  static int get switches => _switches;
  static int _switches = 0;

  /// Abre [id] sin cerrar el juego (`mundos.md` §8): si es el de ahora,
  /// nada (false). Si no: la carga tapa todo, se desmonta el mundo de ahora
  /// (cada sistema guarda al soltarse), se espera a los guardados que
  /// siguen escribiendo, se apunta [SavePaths] a la carpeta nueva, se
  /// sueltan los estáticos y hilos del mundo viejo y se monta la página
  /// otra vez, que lee cada guardado y carga el planeta con la semilla
  /// nueva.
  static Future<bool> open(String id) async {
    final next = _list.byId(id);
    if (id == _current.id || next == null || _switching) return false;
    _switching = true;
    try {
      NativeLoading.again('Guardando ${_current.name}…');
      await _frames(2); // que la carga tape antes de soltar nada
      page.value = null; // desmonta: cada sistema guarda en su dispose
      await _frames(2);
      NativeLoading.stage('Cerrando ${_current.name}…');
      await SaveFence.drain();
      for (final reset in resets) {
        await reset();
      }
      _current = next;
      SavePaths.useWorld(next.folder);
      _list.played(next.id);
      _store.save(_list);
      _switches++;
      NativeLoading.stage('Despertando ${next.name}…');
      await _frames(1);
      page.value = _switches;
      return true;
    } finally {
      _switching = false;
    }
  }

  static Future<void> _frames(int n) async {
    for (var i = 0; i < n; i++) {
      SchedulerBinding.instance.scheduleFrame();
      await SchedulerBinding.instance.endOfFrame;
    }
  }
}
