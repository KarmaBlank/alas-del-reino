import 'dart:async';
import 'dart:isolate';

import '../../planet/domain/planet_config.dart';
import '../../planet/domain/terrain_lod.dart';
import '../../planet/domain/terrain_sampler.dart';
import '../domain/scenery_keepout.dart';
import 'scenery_placement.dart';

/// Un pedido de reparto: los parches [pieces] (cercano o no) con las
/// medidas de las plantas y lo que queda despejado.
typedef SceneryPlaceJob = ({
  PlantMeasures measures,
  List<SceneryKeepout> keepouts,
  List<({PatchKey key, bool near})> pieces,
});

/// Un hilo fijo que reparte la escenografía (`scenery_v2.md` §2.2), como
/// el del pasto. Antes cada tanda era un `compute` (un isolate nuevo):
/// el muestreador y el índice de las cuevas (`caveSurfaceOf`, ~1 s por
/// región en v3) se rearmaban en cada tanda. Aquí quedan calientes. Uno
/// por planeta: otro [PlanetConfig] cierra el anterior.
class SceneryPlaceWorker {
  SceneryPlaceWorker._(this.config);

  final PlanetConfig config;
  late final SendPort _port;
  final ReceivePort _replies = ReceivePort();
  final Map<int, Completer<List<SceneryPatch>>> _waiting = {};
  int _next = 0;

  static SceneryPlaceWorker? _live;
  static Future<SceneryPlaceWorker>? _starting;

  /// El del planeta [config] (lo arranca la primera vez).
  static Future<SceneryPlaceWorker> of(PlanetConfig config) {
    final live = _live;
    if (live != null && identical(live.config, config)) {
      return Future.value(live);
    }
    final starting = _starting;
    if (starting != null && live == null) return starting;
    live?.dispose();
    _live = null;
    return _starting = _start(config).then((w) {
      _live = w;
      _starting = null;
      return w;
    });
  }

  static Future<SceneryPlaceWorker> _start(PlanetConfig config) async {
    final w = SceneryPlaceWorker._(config);
    final ready = Completer<void>();
    w._replies.listen((msg) {
      if (msg is SendPort) {
        w._port = msg;
        ready.complete();
      } else if (msg is (int, List<SceneryPatch>)) {
        w._waiting.remove(msg.$1)?.complete(msg.$2);
      } else if (msg is (int, String)) {
        w._waiting.remove(msg.$1)?.completeError(StateError(msg.$2));
      }
    });
    await Isolate.spawn(_main, (config: config, reply: w._replies.sendPort),
        debugName: 'reparto');
    await ready.future;
    return w;
  }

  /// Reparte [job] en el hilo (en el orden de sus piezas).
  Future<List<SceneryPatch>> place(SceneryPlaceJob job) {
    final id = _next++;
    final done = _waiting[id] = Completer<List<SceneryPatch>>();
    _port.send((id, job));
    return done.future;
  }

  void dispose() {
    for (final c in _waiting.values) {
      c.completeError(StateError('reparto cerrado'));
    }
    _waiting.clear();
    _port.send(null);
    _replies.close();
  }
}

void _main(({PlanetConfig config, SendPort reply}) start) {
  final sampler = TerrainSampler(start.config);
  final inbox = ReceivePort();
  start.reply.send(inbox.sendPort);
  inbox.listen((m) {
    if (m == null) {
      inbox.close();
      return;
    }
    final (id, job) = m as (int, SceneryPlaceJob);
    try {
      start.reply.send((
        id,
        [
          for (final p in job.pieces)
            placeScenery(sampler, p.key,
                near: p.near, measures: job.measures, keepouts: job.keepouts),
        ],
      ));
    } catch (e) {
      // Un parche que falla no tumba el hilo: se avisa y sigue.
      start.reply.send((id, '$e'));
    }
  });
}
