import 'dart:io';
import 'dart:isolate';
import 'dart:math' as math;
import 'dart:typed_data';

import 'package:flutter/foundation.dart' show debugPrint, setEquals;
import 'package:flutter_scene/scene.dart' show Occlusion;
import 'package:vector_math/vector_math.dart';

import '../../digging/domain/voxel_grid.dart';
import '../domain/planet_config.dart';
import '../domain/terrain_horizon.dart';
import '../domain/terrain_sampler.dart';

/// Le dice al motor qué queda detrás del terreno (`rendimiento.md` §10.11).
/// El horizonte se arma en un hilo propio, que nace en la carga y guarda el
/// planeta (mandarlo en cada pedido copiaría el atlas), y vale un trecho
/// alrededor de la cámara: el siguiente se pide a mitad de camino.
class TerrainOcclusion extends Occlusion {
  TerrainOcclusion(this.config) {
    _replies.listen(_reply);
    Isolate.spawn(_main, (_replies.sendPort, config),
        debugName: 'horizonte', onError: _replies.sendPort);
  }

  final PlanetConfig config;

  /// Las casillas nuevas que se preguntan por cuadro, como mucho.
  static const _perFrame = 1500;

  /// Desde más alto casi nada se tapa.
  static const maxHeight = 60.0;

  static final bool _off = Platform.environment['ALAS_TAPAR'] == '0';

  TerrainHorizon? _now, _before;
  int _version = 0;
  bool _building = false;
  Set<int> _sinks = const {};
  Float64List? _holes;
  int _epoch = 0;
  int _budget = 0;
  final Vector3 _eye = Vector3.zero(), _velocity = Vector3.zero();
  double _speed = 0;

  /// Un cuadro con la cámara en [eye]. [trust]: el terreno de
  /// alrededor ya es el definitivo y la cámara va por fuera y a baja altura.
  void frame(Vector3 eye, double dt, Set<int> sinks, {required bool trust}) {
    if (_off) return;
    if (dt > 0) {
      // Suavizada: el paso y el golpe sacuden la cámara.
      final k = 1 - math.exp(-dt * 8);
      _velocity.addScaled((eye - _eye) / dt - _velocity, k);
      if (!(_velocity.length2 < 1e6)) _velocity.setZero();
    }
    _speed = _velocity.length;
    Occlusion.active = this;
    _budget = _perFrame;
    _eye.setFrom(eye);
    if (!identical(sinks, _sinks)) {
      // Cada aviso trae un conjunto nuevo, casi siempre con lo mismo.
      final same = setEquals(sinks, _sinks);
      _sinks = sinks;
      if (!same) {
        _holes = null;
        _drop();
      }
    }
    if (!trust) {
      _drop();
      return;
    }
    if (_building) return;
    final now = _now;
    if (now != null &&
        eye.distanceToSquared(now.eye) < now.slack * now.slack / 4) {
      return;
    }
    // Cuanto menos margen, más atrapa (con 1 u, casi el doble que con 4,5):
    // el justo para un par de décimas de segundo, y adelantado hacia donde
    // va la cámara.
    final slack = (0.6 + _speed * 0.12).clamp(0.6, 6.0);
    final ahead = _speed > 0.5 ? _velocity * (slack * 0.4 / _speed) : _velocity * 0.0;
    _build(eye + ahead, slack);
  }

  void _drop() {
    if (_now == null && !_building) return;
    _now = _before = null;
    _version++;
    _epoch++;
  }

  final ReceivePort _replies = ReceivePort('horizonte');
  SendPort? _ask;
  int _asked = 0;

  void _build(Vector3 eye, double slack) {
    final ask = _ask;
    if (ask == null) return;
    _building = true;
    _asked = _epoch;
    ask.send((eye, slack, _holes ??= _centers()));
  }

  void _reply(Object? m) {
    if (m is SendPort) {
      _ask = m;
      return;
    }
    _building = false;
    if (m is! TerrainHorizon) {
      // Sin horizonte se dibuja todo.
      debugPrint('horizonte: $m');
      _ask = null;
      return;
    }
    if (_asked != _epoch) return;
    _before = _now;
    _now = m;
    _version++;
  }

  Float64List _centers() {
    final out = Float64List(_sinks.length * 3);
    var i = 0;
    const w = 2 / VoxelGrid.chunks;
    for (final c in _sinks) {
      final p = VoxelGrid.direction(
              VoxelGrid.faceOfChunk(c),
              -1 + (VoxelGrid.ciOf(c) + 0.5) * w,
              -1 + (VoxelGrid.cjOf(c) + 0.5) * w) *
          config.radius;
      out[i++] = p.x;
      out[i++] = p.y;
      out[i++] = p.z;
    }
    return out;
  }

  static void _main((SendPort, PlanetConfig) start) {
    final (reply, config) = start;
    final inbox = ReceivePort();
    final sampler = TerrainSampler(config);
    reply.send(inbox.sendPort);
    inbox.listen((m) {
      if (m == null) {
        inbox.close();
        return;
      }
      final (eye, slack, holes) = m as (Vector3, double, Float64List);
      reply.send(TerrainHorizon.build(
        eye: eye,
        slack: slack,
        radius: config.radius,
        ground: (x, y, z) =>
            config.radius + sampler.elevation(x, y, z) * config.maxElevation,
        holes: holes,
      ));
    });
  }

  void dispose() {
    _drop();
    _ask?.send(null);
    _replies.close();
    if (identical(Occlusion.active, this)) Occlusion.active = null;
  }

  /// Para la cuenta de `ALAS_TAPADO`: si hay horizonte vigente.
  String get state => _now == null ? 'sin' : 'con v$_version';

  @override
  int get version => _version;

  @override
  bool accepts(Vector3 eye) => _now?.accepts(eye) ?? false;

  @override
  bool stillHolds(int version) =>
      version == _version - 1 && (_before?.accepts(_eye) ?? false);

  @override
  bool granted = false;

  @override
  bool spend(int count) {
    // Una malla con más casillas que el tope pasa sola, no nunca.
    granted = _budget > 0;
    if (granted) _budget -= count;
    return granted;
  }

  @override
  bool hides(double x0, double y0, double z0, double x1, double y1, double z1) =>
      _now!.hides(x0, y0, z0, x1, y1, z1);
}
