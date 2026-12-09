import 'dart:async';
import 'dart:isolate';

import 'package:vector_math/vector_math.dart' as vm;

import '../domain/colossus_pathfinder.dart';
import '../domain/colossus_plan.dart';
import '../domain/terrain_cost_map.dart';

/// Un isolate que vive mientras dure el mundo con su copia del mapa de
/// costo: cada tramo nuevo manda solo de dónde sale (unos bytes) en vez
/// de copiar el mapa entero en el hilo principal (~0,7 ms).
class ColossusPlanWorker {
  ColossusPlanWorker._(this._isolate, this._inbox);

  final Isolate _isolate;
  final ReceivePort _inbox;
  SendPort? _out;
  final Map<int, Completer<ColossusRoute?>> _pending = {};
  int _id = 0;

  static Future<ColossusPlanWorker> start(TerrainCostMap map) async {
    final inbox = ReceivePort();
    final ready = Completer<SendPort>();
    late final ColossusPlanWorker w;
    inbox.listen((m) {
      if (m is SendPort) {
        ready.complete(m);
      } else if (m is (int, ColossusRoute?)) {
        w._pending.remove(m.$1)?.complete(m.$2);
      }
    });
    final iso = await Isolate.spawn(_main, (inbox.sendPort, map));
    w = ColossusPlanWorker._(iso, inbox);
    w._out = await ready.future;
    return w;
  }

  /// El tramo siguiente por su continente ([ColossusPlan.next]).
  Future<ColossusRoute?> next(
    vm.Vector3 from,
    int seed,
    int leg,
    ColossusGait gait,
  ) => _ask((_next, from, null, seed, leg, gait));

  /// «Ir hacia donde miras» ([ColossusPlan.toward], §11.4).
  Future<ColossusRoute?> toward(
    vm.Vector3 from,
    vm.Vector3 target,
    int seed,
    ColossusGait gait,
  ) => _ask((_toward, from, target, seed, 0, gait));

  /// Que lo vea pronto ([ColossusPlan.approach], §11.1).
  Future<ColossusRoute?> approach(
    vm.Vector3 from,
    vm.Vector3 viewer,
    int seed,
    ColossusGait gait,
  ) => _ask((_approach, from, viewer, seed, 0, gait));

  Future<ColossusRoute?> _ask(_Job job) {
    final out = _out;
    if (out == null) return Future.value();
    final id = ++_id;
    final c = Completer<ColossusRoute?>();
    _pending[id] = c;
    out.send((id, job));
    return c.future;
  }

  void dispose() {
    _out = null;
    _isolate.kill(priority: Isolate.immediate);
    _inbox.close();
    for (final c in _pending.values) {
      c.complete(null);
    }
    _pending.clear();
  }
}

const _next = 0, _toward = 1, _approach = 2;

/// Un pedido: qué, de dónde, adónde (o a quién), semilla, tramo y paso.
typedef _Job = (int, vm.Vector3, vm.Vector3?, int, int, ColossusGait);

/// Arma el tramo de [job] con [map] (en el isolate, o en `Isolate.run`).
ColossusRoute? solvePlanJob(
  TerrainCostMap map,
  (int, vm.Vector3, vm.Vector3?, int, int, ColossusGait) job,
) {
  final (what, from, to, seed, leg, gait) = job;
  try {
    return switch (what) {
      _toward => ColossusPlan.toward(map, from, to!, seed, gait),
      _approach => ColossusPlan.approach(map, from, to!, seed, gait),
      _ => ColossusPlan.next(map, from, seed, leg, gait: gait),
    };
  } catch (_) {
    return null;
  }
}

void _main((SendPort, TerrainCostMap) args) {
  final (out, map) = args;
  final inbox = ReceivePort();
  out.send(inbox.sendPort);
  inbox.listen((m) {
    final (id, job) = m as (int, _Job);
    out.send((id, solvePlanJob(map, job)));
  });
}
