import 'dart:async';
import 'dart:isolate';
import 'dart:typed_data';

import '../../planet/domain/planet_config.dart';
import '../../planet/domain/terrain_lod.dart';
import '../../planet/domain/terrain_sampler.dart';
import 'grass_patch_builder.dart';

/// Hilos fijos que arman la hierba (`grass.md`, "Carga suave").
///
/// Antes cada tanda abría un isolate nuevo con `compute` (y rehacía el
/// muestreador del terreno), armaba 8 parches juntos y los devolvía todos
/// a la vez: al volar rápido no alcanzaba y luego aparecían de golpe. Aquí
/// cada hilo vive todo el juego, arma de a un parche y lo devuelve apenas
/// está, sin copiar los arreglos ([TransferableTypedData]).
class GrassWorkers {
  GrassWorkers._();

  static Future<GrassWorkers> start(PlanetConfig config, {int count = 2}) async {
    final w = GrassWorkers._();
    final ready = Completer<void>();
    // Cada hilo primero manda su puerto; después, parches.
    w._replies.listen((m) {
      if (m is SendPort) {
        w._ports.add(m);
        if (w._ports.length == count) ready.complete();
      } else {
        w._onReply(m);
      }
    });
    for (var i = 0; i < count; i++) {
      await Isolate.spawn(_main, (config: config, reply: w._replies.sendPort));
    }
    await ready.future;
    return w;
  }

  final List<SendPort> _ports = [];
  final ReceivePort _replies = ReceivePort();
  final Map<int, Completer<List<GrassMesh>>> _waiting = {};
  final List<int> _busy = [0, 0, 0, 0, 0, 0, 0, 0];
  final Map<int, int> _workerOf = {};
  int _next = 0;

  int get workers => _ports.length;

  /// Pedidos en curso en total.
  int get inFlight => _waiting.length;

  /// Pide un parche al hilo menos ocupado. Llega en pedazos (los vacíos
  /// no vienen; sin hierba, la lista está vacía).
  Future<List<GrassMesh>> build(PatchKey key, {required bool far}) {
    var best = 0;
    for (var i = 1; i < _ports.length; i++) {
      if (_busy[i] < _busy[best]) best = i;
    }
    final id = _next++;
    final done = Completer<List<GrassMesh>>();
    _waiting[id] = done;
    _workerOf[id] = best;
    _busy[best]++;
    _ports[best].send((id: id, key: key, far: far));
    return done.future;
  }

  void _onReply(Object? m) {
    if (m is! _Reply) return;
    final done = _waiting.remove(m.id);
    final w = _workerOf.remove(m.id);
    if (w != null) _busy[w]--;
    if (done == null) return;
    done.complete([
      for (final d in m.parts)
        GrassMesh(
          positions: d.positions.materialize().asFloat32List(),
          normals: d.normals.materialize().asFloat32List(),
          uvs: d.uvs.materialize().asFloat32List(),
          colors: d.colors.materialize().asFloat32List(),
          indices: d.indices.materialize().asUint32List(),
          bounds: d.bounds,
        ),
    ]);
  }

  void dispose() {
    for (final p in _ports) {
      p.send(null);
    }
    _replies.close();
  }
}

typedef _Start = ({PlanetConfig config, SendPort reply});
typedef _Request = ({int id, PatchKey key, bool far});
typedef _Data = ({
  TransferableTypedData positions,
  TransferableTypedData normals,
  TransferableTypedData uvs,
  TransferableTypedData colors,
  TransferableTypedData indices,
  Float32List bounds,
});

class _Reply {
  const _Reply(this.id, this.parts);
  final int id;
  final List<_Data> parts;
}

void _main(_Start start) {
  final sampler = TerrainSampler(start.config);
  final res = start.config.patchResolution;
  final inbox = ReceivePort();
  start.reply.send(inbox.sendPort);
  inbox.listen((m) {
    if (m == null) {
      inbox.close();
      return;
    }
    final r = m as _Request;
    final parts = buildGrassPatchParts(
      sampler,
      r.key,
      res,
      maxRank: r.far ? grassFarRank : 1,
      // La lejana es liviana (~40 mil vértices): de una.
      split: r.far ? 1 : 2,
    );
    TransferableTypedData t(TypedData d) => TransferableTypedData.fromList([d]);
    start.reply.send(
      _Reply(r.id, [
        for (final mesh in parts)
          if (!mesh.isEmpty)
            (
              positions: t(mesh.positions),
              normals: t(mesh.normals),
              uvs: t(mesh.uvs),
              colors: t(mesh.colors),
              indices: t(mesh.indices),
              bounds: GrassMesh.measure(mesh.positions),
            ),
      ]),
    );
  });
}
