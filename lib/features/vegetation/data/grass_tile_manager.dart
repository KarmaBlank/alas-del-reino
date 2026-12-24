import '../../digging/data/cave_surface_openings.dart';
import 'dart:async';
import 'dart:isolate';
import 'dart:typed_data';

import 'package:vector_math/vector_math.dart';

import '../../planet/domain/planet_config.dart';
import '../../planet/domain/terrain_sampler.dart';
import '../domain/grass_tile_grid.dart';
import 'grass_tile_data.dart';

/// Lo que cambió en los anillos de la hierba v2 desde la revisión anterior.
class GrassTileChanges {
  const GrassTileChanges({
    required this.removed,
    required this.added,
    required this.rings,
    required this.fresh,
    required this.data,
  });

  /// Teselas que salen de su anillo (las que solo cambian de anillo salen
  /// aquí y vuelven a entrar en [added]).
  final Int64List removed;

  /// Teselas que entran, con su anillo en [rings].
  final Int64List added;
  final Uint8List rings;

  /// 1 si la tesela no estaba en ningún anillo (sus datos vienen en [data],
  /// en el orden de [added], [grassTileFloats] floats cada una).
  final Uint8List fresh;
  final Float32List data;
}

/// Un hilo que lleva toda la cuenta de la hierba v2 (`grass_v2.md`): qué
/// teselas hay alrededor del viajero, en qué anillo va cada una y los datos
/// de las nuevas (9 alturas y bioma: ~11 µs cada una). El hilo principal
/// solo aplica los cambios.
///
/// Recorrer las ~11 000 teselas del alcance en el hilo principal costaba
/// 4–8 ms por revisión; aquí no toca el cuadro.
class GrassTileManager {
  GrassTileManager._();

  static Future<GrassTileManager> start(PlanetConfig config) async {
    final m = GrassTileManager._();
    final ready = Completer<void>();
    m._replies.listen((msg) {
      if (msg is SendPort) {
        m._port = msg;
        ready.complete();
      } else if (msg is _Reply) {
        m._pending?.complete(
          GrassTileChanges(
            removed: msg.removed,
            added: msg.added,
            rings: msg.rings,
            fresh: msg.fresh,
            data: msg.data.materialize().asFloat32List(),
          ),
        );
        m._pending = null;
      }
    });
    await Isolate.spawn(_main, (config: config, reply: m._replies.sendPort));
    await ready.future;
    return m;
  }

  late SendPort _port;
  final ReceivePort _replies = ReceivePort();
  Completer<GrassTileChanges>? _pending;

  /// Si hay una revisión en curso.
  bool get busy => _pending != null;

  /// Revisa alrededor de [player] ([on] = false: quita todo). Una a la vez.
  /// [scale]: la distancia de dibujado (`rendimiento.md` §9.8, etapa C):
  /// los anillos llegan [scale] veces más lejos.
  Future<GrassTileChanges> check(Vector3 player,
      {required bool on, double scale = 1}) {
    final done = _pending = Completer<GrassTileChanges>();
    _port.send((x: player.x, y: player.y, z: player.z, on: on, scale: scale));
    return done.future;
  }

  void dispose() {
    _port.send(null);
    _replies.close();
  }
}

typedef _Start = ({PlanetConfig config, SendPort reply});
typedef _Request = ({double x, double y, double z, bool on, double scale});

class _Reply {
  const _Reply(this.removed, this.added, this.rings, this.fresh, this.data);
  final Int64List removed;
  final Int64List added;
  final Uint8List rings;
  final Uint8List fresh;
  final TransferableTypedData data;
}

/// Hasta dónde se piden teselas (u, sobre el suelo).
const grassTileRings = GrassRings();

void _main(_Start start) {
  final sampler = TerrainSampler(start.config);
  // Sin pasto sobre las bocas de las cuevas (`grass_v2.md`).
  final openings = caveOpeningsOf(start.config);
  final grid = GrassTileGrid(
    radius: start.config.radius,
    maxLevel: start.config.maxLevel,
    patchResolution: start.config.patchResolution,
  );
  final placed = <int, int>{};
  // Donde no crece hierba (agua, roca…): se recuerda para no recalcular.
  final empty = <int>{};
  const maxEmpty = 80000;

  final inbox = ReceivePort();
  start.reply.send(inbox.sendPort);
  inbox.listen((m) {
    if (m == null) {
      inbox.close();
      return;
    }
    final r = m as _Request;
    final removed = <int>[];
    final added = <int>[];
    final rings = <int>[];
    final fresh = <int>[];
    final data = <Float32List>[];
    final seen = <int>{};
    if (r.on) {
      final around = grid.around(
        Vector3(r.x, r.y, r.z),
        (grassTileRings.far + grassTileRings.margin) * r.scale,
      );
      for (final t in around) {
        if (empty.contains(t.id)) continue;
        final current = placed[t.id] ?? -1;
        final ring = grassTileRings.ringFor(t.distance / r.scale, current);
        if (ring >= 0) seen.add(t.id);
        if (ring == current) continue;
        if (current >= 0) {
          // Sale de su anillo (y quizá entra en otro, con los mismos datos).
          removed.add(t.id);
          if (ring < 0) {
            placed.remove(t.id);
            continue;
          }
          placed[t.id] = ring;
          added.add(t.id);
          rings.add(ring);
          fresh.add(0);
          continue;
        }
        if (ring < 0) continue;
        // Nueva: se calcula aquí mismo (~11 µs).
        final d = buildGrassTile(sampler, grid, t.id, openings: openings);
        if (d == null) {
          empty.add(t.id);
          if (empty.length > maxEmpty) empty.remove(empty.first);
          seen.remove(t.id);
          continue;
        }
        placed[t.id] = ring;
        added.add(t.id);
        rings.add(ring);
        fresh.add(1);
        data.add(d);
      }
    }
    for (final id in placed.keys.where((id) => !seen.contains(id)).toList()) {
      placed.remove(id);
      removed.add(id);
    }
    final packed = Float32List(data.length * grassTileFloats);
    for (var k = 0; k < data.length; k++) {
      packed.setAll(k * grassTileFloats, data[k]);
    }
    start.reply.send(
      _Reply(
        Int64List.fromList(removed),
        Int64List.fromList(added),
        Uint8List.fromList(rings),
        Uint8List.fromList(fresh),
        TransferableTypedData.fromList([packed]),
      ),
    );
  });
}
