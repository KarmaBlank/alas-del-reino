import 'dart:async';
import 'dart:isolate';
import 'dart:typed_data';

import '../../scenery/data/mesh_arrays.dart';
import 'obra_mesh.dart';

/// Un trozo de malla unida empacado para cruzar de hilo sin copiarse
/// (`construccion_v3.md` §10): posiciones, normales, colores, uv e índices
/// (de 16 bits: un trozo no pasa de [ObraMeshes.chunkVertices]) en un solo
/// búfer transferible, más la caja que lo encierra (así el motor no
/// recorre las posiciones al subirlo).
class PackedChunk {
  PackedChunk._(this.stone, this.vertexCount, this.indexCount, this._bytes,
      this.bounds);

  final bool stone;
  final int vertexCount, indexCount;
  final TransferableTypedData _bytes;

  /// min x, y, z, max x, y, z.
  final Float32List bounds;

  /// Empaca [m] (en el hilo del horneado).
  factory PackedChunk.pack(MeshArrays m, {required bool stone}) {
    final v = m.vertexCount, n = m.indices.length;
    final floats = v * 12;
    final bytes = Uint8List(floats * 4 + n * 2);
    final f = bytes.buffer.asFloat32List(0, floats);
    f.setRange(0, v * 3, m.positions);
    f.setRange(v * 3, v * 6, m.normals);
    f.setRange(v * 6, v * 10, m.colors);
    f.setRange(v * 10, v * 12, m.uvs);
    final idx = bytes.buffer.asUint16List(floats * 4, n);
    for (var k = 0; k < n; k++) {
      idx[k] = m.indices[k];
    }
    final b = Float32List(6)
      ..[0] = double.infinity
      ..[1] = double.infinity
      ..[2] = double.infinity
      ..[3] = -double.infinity
      ..[4] = -double.infinity
      ..[5] = -double.infinity;
    for (var k = 0; k < v; k++) {
      for (var a = 0; a < 3; a++) {
        final p = m.positions[k * 3 + a];
        if (p < b[a]) b[a] = p;
        if (p > b[3 + a]) b[3 + a] = p;
      }
    }
    return PackedChunk._(stone, v, n,
        TransferableTypedData.fromList([bytes]), b);
  }

  /// Las vistas sobre el búfer (sin copiar). Se puede abrir una sola vez.
  ({
    Float32List positions,
    Float32List normals,
    Float32List colors,
    Float32List uvs,
    Uint16List indices,
  }) open() {
    final buf = _bytes.materialize();
    final v = vertexCount;
    return (
      positions: buf.asFloat32List(0, v * 3),
      normals: buf.asFloat32List(v * 12, v * 3),
      colors: buf.asFloat32List(v * 24, v * 4),
      uvs: buf.asFloat32List(v * 40, v * 2),
      indices: buf.asUint16List(v * 48, indexCount),
    );
  }
}

/// Una obra unida, empacada: de cerca y de lejos, en trozos.
class PackedObra {
  PackedObra(this.near, this.far);

  final List<PackedChunk> near, far;

  static PackedObra of(FusedObra f) => PackedObra(
        [for (final c in f.near) PackedChunk.pack(c.mesh, stone: c.stone)],
        [for (final c in f.far) PackedChunk.pack(c.mesh, stone: c.stone)],
      );
}

/// El hilo fijo que hornea las obras y las casas de aldea (§10, corrida
/// 19): antes cada horneado era un `compute` (un isolate nuevo, con su
/// arranque y su basura) y quedaba un tirón de ~200 ms fuera del tick
/// cada tanto. Las mallas de las piezas quedan en su caché y el
/// resultado vuelve en búferes transferibles, sin copiarse.
class ObraFuseWorker {
  ObraFuseWorker._();

  SendPort? _port;
  final ReceivePort _replies = ReceivePort();
  final Map<int, Completer<PackedObra>> _waiting = {};
  final List<Object> _early = [];
  int _next = 0;

  static ObraFuseWorker? _live;

  /// El de todo el juego (lo arranca la primera vez).
  static ObraFuseWorker get instance => _live ??= ObraFuseWorker._().._start();

  void _start() {
    _replies.listen((msg) {
      if (msg is SendPort) {
        _port = msg;
        _early.forEach(msg.send);
        _early.clear();
      } else if (msg is (int, PackedObra)) {
        _waiting.remove(msg.$1)?.complete(msg.$2);
      } else if (msg is (int, String)) {
        _waiting.remove(msg.$1)?.completeError(StateError(msg.$2));
      }
    });
    Isolate.spawn(_main, _replies.sendPort, debugName: 'horneado de obras');
  }

  void _send(Object m) {
    final port = _port;
    port == null ? _early.add(m) : port.send(m);
  }

  /// Une [parts] en el hilo. Con [house] (aldea, casa), el hilo guarda la
  /// malla de lejos para juntar la aldea con [fuseTown].
  Future<PackedObra> fuse(List<FusePart> parts, {(int, int)? house}) {
    final id = _next++;
    final done = _waiting[id] = Completer<PackedObra>();
    _send((id, parts, house));
    return done.future;
  }

  /// Junta las casas ya unidas de la aldea [town], cada una con su matriz
  /// casa → aldea, y suelta lo guardado. Solo trae `far`.
  Future<PackedObra> fuseTown(int town, Map<int, Float32List> toTown) {
    final id = _next++;
    final done = _waiting[id] = Completer<PackedObra>();
    _send((id, town, toTown));
    return done.future;
  }

  /// La aldea [town] se fue: suelta lo guardado.
  void forgetTown(int town) => _send(town);
}

void _main(SendPort reply) {
  final inbox = ReceivePort();
  reply.send(inbox.sendPort);
  final towns = <int, Map<int, List<FusedChunk>>>{};
  inbox.listen((m) {
    if (m is int) {
      towns.remove(m);
      return;
    }
    final id = (m is (int, int, Map<int, Float32List>))
        ? m.$1
        : (m as (int, List<FusePart>, (int, int)?)).$1;
    try {
      if (m is (int, int, Map<int, Float32List>)) {
        final far = towns.remove(m.$2)!;
        reply.send((
          id,
          PackedObra.of(FusedObra(
              const [],
              ObraMeshes.joinTown([
                for (final e in m.$3.entries)
                  (far: far[e.key]!, toTown: e.value),
              ])))
        ));
        return;
      }
      final (_, parts, house) = m as (int, List<FusePart>, (int, int)?);
      final f = ObraMeshes.fuse(parts);
      if (house != null) (towns[house.$1] ??= {})[house.$2] = f.far;
      reply.send((id, PackedObra.of(f)));
    } catch (e) {
      // Una obra que falla no tumba el hilo: se avisa y sigue.
      reply.send((id, '$e'));
    }
  });
}
