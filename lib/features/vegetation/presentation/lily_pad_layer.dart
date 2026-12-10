import 'dart:math' as math;

import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../../app/render_layers.dart';
import '../../mount/data/mesh_arrays.dart';
import '../data/lily_pad_field.dart';
import '../data/lily_pad_mesh.dart';
import '../domain/lily_pads.dart';

/// Dibuja los nenúfares cercanos (`water.md` §13.3): dos dibujos
/// instanciados (hojas y flores). Cada hoja se mece con las ondas del
/// agua y se aparta al pasar nadando; solo se tocan las instancias de lo
/// que está cerca de ti o todavía se mueve.
class LilyPadLayer {
  LilyPadLayer(this.scene, this.field) {
    final lit = PhysicallyBasedMaterial()
      ..baseColorFactor = vm.Vector4(1, 1, 1, 1)
      ..roughnessFactor = 0.55;
    _pads = InstancedMesh(geometry: _geo(LilyPadMesh.pad()), material: lit);
    _flowers =
        InstancedMesh(geometry: _geo(LilyPadMesh.flower()), material: lit);
    for (final (name, mesh) in [('nenufares', _pads), ('nenufar-flores', _flowers)]) {
      root.add(Node(name: name)
        ..addComponent(InstancedMeshComponent(mesh))
        ..shadowCastingMode = ShadowCastingMode.off
        ..layers = RenderLayers.clouds);
    }
    scene.add(root);
  }

  final Scene scene;
  final LilyPadField field;
  final Node root = Node(name: 'nenufares');
  late final InstancedMesh _pads, _flowers;

  /// Hasta dónde se dibujan (u). Son chicas: más lejos no se leen.
  static const range = 40.0;

  /// Lo que se mece y se aparta, a menos de esto de ti (u).
  static const liveRange = 6.0;

  static const fadeTime = 0.4;

  final List<_Shown> _shown = [];
  final Map<int, _Shown> _byId = {};
  double _now = 0, _refreshAt = -10;
  int _fieldRev = -1;
  vm.Vector3? _refreshFrom;

  final vm.Matrix4 _m = vm.Matrix4.zero();
  final vm.Vector3 _p = vm.Vector3.zero(), _away = vm.Vector3.zero();

  /// Avanza [dt] s. [camera] decide qué se dibuja; [swimmer] (el viajero,
  /// o su montura) empuja si está a ras del agua; [ripple] da el alto de
  /// las ondas.
  void update(double dt, vm.Vector3 camera, vm.Vector3? swimmer,
      double Function(vm.Vector3 p)? ripple) {
    _now += dt;
    if (_now - _refreshAt > 0.5 &&
        (_fieldRev != field.revision ||
            _refreshFrom == null ||
            _refreshFrom!.distanceTo(camera) > 2)) {
      _refresh(camera);
    }
    final r = field.grid.sampler.config.radius;
    for (var i = 0; i < _shown.length; i++) {
      final s = _shown[i];
      final pos = s.pad.dir * r;
      // Solo quien está en el agua (no volando por encima).
      final near = swimmer != null &&
          pos.distanceToSquared(swimmer) < liveRange * liveRange &&
          (swimmer.length - s.pad.level).abs() < 0.6;
      final fading = s.dying != null || _now - s.born < fadeTime;
      if (!near && s.push.resting && !fading && !s.moved) continue;
      vm.Vector3? away;
      if (near) {
        final up = s.pad.dir;
        _away
          ..setFrom(pos)
          ..sub(swimmer);
        _away.addScaled(up, -_away.dot(up));
        away = _away;
      }
      s.push.advance(dt, away);
      s.moved = !s.push.resting || near;
      _place(i, s, ripple, r);
    }
    _shown.removeWhere((s) {
      if (s.dying == null || _now - s.dying! < fadeTime) return false;
      _byId.remove(s.pad.id);
      return true;
    });
    // Al quitar se rearma el orden de las instancias.
    if (_pads.instanceCount != _shown.length) _rebuild(ripple, r);
  }

  void _refresh(vm.Vector3 camera) {
    _refreshAt = _now;
    _fieldRev = field.revision;
    _refreshFrom = camera.clone();
    field.forgetFar(camera, range * 3);
    final want = <int>{};
    for (final pad in field.near(camera, range)) {
      want.add(pad.id);
      final had = _byId[pad.id];
      if (had != null) {
        if (had.dying != null) {
          had
            ..dying = null
            ..born = _now;
        }
        continue;
      }
      final s = _Shown(pad, _now);
      _shown.add(s);
      _byId[pad.id] = s;
    }
    for (final s in _shown) {
      if (!want.contains(s.pad.id) && s.dying == null) s.dying = _now;
    }
  }

  void _rebuild(double Function(vm.Vector3 p)? ripple, double r) {
    _pads.clearInstances();
    _flowers.clearInstances();
    for (var i = 0; i < _shown.length; i++) {
      final s = _shown[i];
      s.flowerSlot = -1;
      _pads.addInstance(vm.Matrix4.zero());
      if (s.pad.flower) s.flowerSlot = _flowers.addInstance(vm.Matrix4.zero());
      _place(i, s, ripple, r);
    }
  }

  void _place(int i, _Shown s, double Function(vm.Vector3 p)? ripple, double r) {
    if (i >= _pads.instanceCount) return;
    final pad = s.pad;
    final up = pad.dir;
    _p
      ..setFrom(up)
      ..scale(r)
      ..add(s.push.offset);
    final d = _p.normalized();
    final wave = ripple == null ? 0.0 : ripple(d * pad.level);
    _p
      ..setFrom(d)
      ..scale(pad.level + wave + 0.004);
    // Fundido de entrada y salida (escala), nada aparece de golpe.
    final tIn = ((_now - s.born) / fadeTime).clamp(0.0, 1.0);
    final tOut = s.dying == null
        ? 1.0
        : 1 - ((_now - s.dying!) / fadeTime).clamp(0.0, 1.0);
    final k = math.max(0.001, _smooth(math.min(tIn, tOut)));
    // Gira apenas al correrse (se nota que la empujaron).
    final yaw = pad.yaw + s.push.offset.length * 1.5;
    final q = vm.Quaternion.fromTwoVectors(vm.Vector3(0, 1, 0), d) *
        vm.Quaternion.axisAngle(vm.Vector3(0, 1, 0), yaw);
    final size = pad.radius * k;
    _m.setFromTranslationRotationScale(_p, q, vm.Vector3.all(size));
    _pads.setInstanceTransform(i, _m);
    if (s.flowerSlot >= 0) _flowers.setInstanceTransform(s.flowerSlot, _m);
  }

  static double _smooth(double t) => t * t * (3 - 2 * t);

  void dispose() {
    scene.remove(root);
  }
}

class _Shown {
  _Shown(this.pad, this.born);
  final LilyPad pad;
  double born;
  double? dying;
  int flowerSlot = -1;
  bool moved = true;
  final LilyPush push = LilyPush();
}

MeshGeometry _geo(MeshArrays m) => MeshGeometry.fromArrays(
      positions: m.positions,
      normals: m.normals,
      colors: m.colors,
      indices: m.indices,
      bounds: m.bounds,
      retainCpuData: false,
    );
