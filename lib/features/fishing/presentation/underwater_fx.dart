import 'dart:math' as math;
import 'dart:typed_data';

import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../camp/presentation/camp_view.dart' show noReflection;
import '../../digging/data/dig_meshes.dart';
import '../../mount/data/mesh_arrays.dart';
import '../../resources/data/resource_meshes.dart';

/// Lo que se ve alrededor de la cámara bajo el agua (`water.md` §6.2):
/// columnas de luz desde la superficie, motas en suspensión y burbujas
/// del viajero. Tres mallas instanciadas sin luz, con alfa; se esconden
/// del todo fuera del agua (cero costo arriba).
class UnderwaterFx {
  UnderwaterFx(Scene scene) {
    _shafts = InstancedMesh(geometry: _shaftGeo(), material: _shaftMat);
    _motes = InstancedMesh(
      geometry: _geo(ResourceMeshes.flame()),
      material: _dotMat,
    );
    _bubbles = InstancedMesh(
      geometry: _geo(DigMeshes.sphere()),
      material: _bubbleMat,
    );
    for (var i = 0; i < shaftCount; i++) {
      _shafts.addInstance(_zero, color: vm.Vector4.zero());
      _shaft.add(_Shaft());
    }
    for (var i = 0; i < moteCount; i++) {
      _motes.addInstance(_zero, color: vm.Vector4.zero());
      _mote.add(vm.Vector3.zero());
    }
    for (var i = 0; i < bubbleCount; i++) {
      _bubbles.addInstance(_zero, color: vm.Vector4.zero());
      _bubble.add(_Bubble());
    }
    for (final (mesh, name) in [
      (_shafts, 'agua-rayos'),
      (_motes, 'agua-motas'),
      (_bubbles, 'agua-burbujas'),
    ]) {
      root.add(Node(name: name)
        ..addComponent(InstancedMeshComponent(mesh))
        ..shadowCastingMode = ShadowCastingMode.off
        ..layers = noReflection);
    }
    root.visible = false;
    scene.add(root);
  }

  /// Columnas de luz, motas y burbujas como mucho.
  static const shaftCount = 14, moteCount = 70, bubbleCount = 48;

  /// Hasta dónde llegan las columnas desde la cámara (en planta, u).
  static const shaftRange = 11.0;

  /// Lado del cubo de motas alrededor de la cámara (u).
  static const moteBox = 5.0;

  final Node root = Node(name: 'bajo-el-agua');
  late final InstancedMesh _shafts, _motes, _bubbles;
  final List<_Shaft> _shaft = [];
  final List<vm.Vector3> _mote = [];
  final List<_Bubble> _bubble = [];
  final math.Random _rng = math.Random(11);
  double _clock = 0, _dt = 0, _emit = 0, _exhale = 0;
  bool _seeded = false, _wasDiving = false;
  int _next = 0;

  static final _zero = vm.Matrix4.zero();
  final vm.Matrix4 _m = vm.Matrix4.identity();
  final vm.Vector4 _c = vm.Vector4.zero();

  late final UnlitMaterial _shaftMat = UnlitMaterial()
    ..alphaMode = AlphaMode.blend
    ..baseColorFactor = vm.Vector4(0.82, 1.0, 0.95, 1);
  late final UnlitMaterial _dotMat = UnlitMaterial()
    ..alphaMode = AlphaMode.blend
    ..baseColorFactor = vm.Vector4(1, 1, 1, 1);
  late final UnlitMaterial _bubbleMat = UnlitMaterial()
    ..alphaMode = AlphaMode.blend
    ..baseColorFactor = vm.Vector4(1, 1, 1, 1);

  /// Burbujas vivas (para las pruebas de fotos).
  int get bubblesAlive => _bubble.where((b) => b.alive).length;

  /// Avanza [dt]. [camera] la posición de la cámara; [under] cuánto está
  /// bajo el agua (0..1); [surface] el radio de la superficie sobre ella;
  /// [sun] dirección hacia el sol y [daylight] 0..1. [diver]: la cabeza
  /// del viajero si bucea a pie (null si no), con su rapidez [diverSpeed].
  /// [surfaceAt] da el radio del agua en una dirección.
  void update(
    double dt, {
    required vm.Vector3 camera,
    required double under,
    required double surface,
    required vm.Vector3 sun,
    required double daylight,
    vm.Vector3? diver,
    double diverSpeed = 0,
    required double Function(vm.Vector3 dir) surfaceAt,
  }) {
    _clock += dt;
    _dt = dt;
    _updateBubbles(dt, diver, diverSpeed, surfaceAt);
    final anyBubble = _bubble.any((b) => b.alive);
    if (under <= 0.001 && !anyBubble) {
      if (root.visible) root.visible = false;
      _seeded = false;
      return;
    }
    root.visible = true;
    final up = camera.normalized();
    final t1 = _tangent(up), t2 = up.cross(t1)..normalize();
    if (!_seeded) {
      _seeded = true;
      for (final s in _shaft) {
        _placeShaft(s, camera, up, t1, t2, anywhere: true);
      }
      for (final m in _mote) {
        m.setFrom(camera +
            t1 * ((_rng.nextDouble() - 0.5) * moteBox) +
            t2 * ((_rng.nextDouble() - 0.5) * moteBox) +
            up * ((_rng.nextDouble() - 0.5) * moteBox));
      }
    }
    _updateShafts(camera, up, t1, t2, under, surface, sun, daylight);
    _updateMotes(dt, camera, up, under, daylight);
  }

  // ── Columnas de luz ───────────────────────────────────────────────

  void _placeShaft(_Shaft s, vm.Vector3 camera, vm.Vector3 up, vm.Vector3 t1,
      vm.Vector3 t2, {bool anywhere = false}) {
    final a = _rng.nextDouble() * 2 * math.pi;
    final r = anywhere
        ? 1.5 + _rng.nextDouble() * (shaftRange - 1.5)
        : shaftRange * (0.75 + 0.25 * _rng.nextDouble());
    s.base.setFrom(camera + t1 * (r * math.cos(a)) + t2 * (r * math.sin(a)));
    s.width = 0.5 + _rng.nextDouble() * 1.1;
    s.length = 6 + _rng.nextDouble() * 7;
    s.seed = _rng.nextDouble() * 100;
    s.age = 0;
  }

  void _updateShafts(vm.Vector3 camera, vm.Vector3 up, vm.Vector3 t1,
      vm.Vector3 t2, double under, double surface, vm.Vector3 sun,
      double daylight) {
    // El sol bajo el agua: los rayos bajan inclinados hacia donde va la
    // luz, menos que afuera (la luz se dobla al entrar al agua).
    final sunUp = sun.dot(up);
    final sunFlat = sun - up * sunUp;
    final light = (daylight * ((sunUp + 0.05) / 0.4).clamp(0.0, 1.0)) * under;
    final down = (-up - sunFlat * 0.45)..normalize();
    for (var i = 0; i < _shaft.length; i++) {
      final s = _shaft[i];
      s.age += _dt;
      var flat = s.base - camera;
      flat -= up * flat.dot(up);
      final d = flat.length;
      if (d > shaftRange * 1.15) {
        _placeShaft(s, camera, up, t1, t2);
        flat = s.base - camera;
        flat -= up * flat.dot(up);
      }
      // Se mecen con las olas: corrimiento lento y respiración.
      final sway = t1 * (0.35 * math.sin(_clock * 0.37 + s.seed)) +
          t2 * (0.35 * math.cos(_clock * 0.29 + s.seed * 1.7));
      final dir = (camera + flat + sway).normalized();
      final top = dir * (surface - 0.05);
      // De frente a la cámara, girando sobre su eje.
      final toCam = camera - top;
      var right = down.cross(toCam);
      if (right.length2 < 1e-8) right = t1.clone();
      right.normalize();
      final normal = right.cross(down)..normalize();
      final pulse = 0.55 + 0.45 * math.sin(_clock * 0.6 + s.seed * 3.1);
      // Ni pegadas a la cámara (planos grandes en la cara) ni de golpe al
      // aparecer lejos.
      final near = ((d - 0.8) / 1.5).clamp(0.0, 1.0);
      final far = 1 - ((d - shaftRange * 0.8) / (shaftRange * 0.35)).clamp(0.0, 1.0);
      final grow = (s.age / 1.5).clamp(0.0, 1.0);
      final alpha = 0.13 * light * pulse * near * far * grow;
      final w = s.width, l = s.length;
      _m.setValues(
        right.x * w, right.y * w, right.z * w, 0,
        -down.x * l, -down.y * l, -down.z * l, 0,
        normal.x, normal.y, normal.z, 0,
        top.x, top.y, top.z, 1,
      );
      _shafts.setInstanceTransform(i, alpha > 0.002 ? _m : _zero);
      _shafts.setInstanceColor(i, _c..setValues(1, 1, 1, alpha));
    }
  }

  // ── Motas en suspensión ───────────────────────────────────────────

  void _updateMotes(double dt, vm.Vector3 camera, vm.Vector3 up, double under,
      double daylight) {
    const half = moteBox / 2;
    final glow = (0.25 + 0.75 * daylight) * under;
    for (var i = 0; i < _mote.length; i++) {
      final p = _mote[i];
      // Deriva lenta y propia, apenas hacia abajo.
      final k = i * 1.37;
      p.addScaled(
          vm.Vector3(math.sin(_clock * 0.3 + k), math.cos(_clock * 0.23 + k),
                  math.sin(_clock * 0.27 + k * 2)) *
              0.025,
          dt);
      p.addScaled(up, -0.01 * dt);
      // La caja sigue a la cámara: lo que sale por un lado entra por el
      // otro.
      final rel = p - camera;
      for (var a = 0; a < 3; a++) {
        if (rel[a] > half) {
          rel[a] -= moteBox;
        } else if (rel[a] < -half) {
          rel[a] += moteBox;
        }
      }
      p.setFrom(camera + rel);
      final dist = rel.length;
      final size = 0.006 + 0.006 * ((i * 7) % 5) / 4;
      final fade = (1 - (dist / half).clamp(0.0, 1.0)) *
          ((dist - 0.25) / 0.3).clamp(0.0, 1.0);
      _m
        ..setIdentity()
        ..setTranslation(p)
        ..scaleByDouble(size, size, size, 1);
      _motes.setInstanceTransform(i, fade > 0.01 ? _m : _zero);
      _motes.setInstanceColor(
          i, _c..setValues(0.85, 0.97, 0.92, 0.55 * glow * fade));
    }
  }

  // ── Burbujas ──────────────────────────────────────────────────────

  void _spawn(vm.Vector3 at, double spread) {
    final b = _bubble[_next];
    _next = (_next + 1) % _bubble.length;
    b
      ..alive = true
      ..age = 0
      ..size = 0.008 + _rng.nextDouble() * 0.018
      ..seed = _rng.nextDouble() * 10
      ..rise = 0.45 + _rng.nextDouble() * 0.35;
    b.pos.setValues(
        at.x + (_rng.nextDouble() - 0.5) * spread,
        at.y + (_rng.nextDouble() - 0.5) * spread,
        at.z + (_rng.nextDouble() - 0.5) * spread);
  }

  void _updateBubbles(double dt, vm.Vector3? diver, double speed,
      double Function(vm.Vector3 dir) surfaceAt) {
    if (diver != null) {
      // Al sumergirse, un puñado; nadando, una estela según la rapidez;
      // quieto, una exhalación cada ~3 s.
      if (!_wasDiving) {
        for (var k = 0; k < 14; k++) {
          _spawn(diver, 0.3);
        }
      }
      _emit += dt * (speed * 3.5);
      while (_emit >= 1) {
        _emit -= 1;
        _spawn(diver, 0.12);
      }
      _exhale -= dt;
      if (_exhale <= 0) {
        _exhale = 2.6 + _rng.nextDouble() * 1.2;
        for (var k = 0; k < 5; k++) {
          _spawn(diver, 0.06);
        }
      }
    }
    _wasDiving = diver != null;
    for (var i = 0; i < _bubble.length; i++) {
      final b = _bubble[i];
      if (!b.alive) {
        _bubbles.setInstanceTransform(i, _zero);
        continue;
      }
      b.age += dt;
      final up = b.pos.normalized();
      // Suben bamboleándose; las chicas, más despacio.
      final side = _tangent(up);
      final wob = math.sin(b.age * 7 + b.seed) * 0.12;
      b.pos.addScaled(up, b.rise * (0.6 + 20 * b.size) * dt);
      b.pos.addScaled(side, wob * dt);
      if (b.pos.length >= surfaceAt(up) - 0.02 || b.age > 12) {
        b.alive = false;
        _bubbles.setInstanceTransform(i, _zero);
        continue;
      }
      final s = b.size * (1 + 0.08 * math.sin(b.age * 11 + b.seed));
      _m
        ..setIdentity()
        ..setTranslation(b.pos)
        ..scaleByDouble(s, s * 1.1, s, 1);
      _bubbles.setInstanceTransform(i, _m);
      final a = (b.age / 0.15).clamp(0.0, 1.0);
      _bubbles.setInstanceColor(i, _c..setValues(0.86, 0.98, 1.0, 0.5 * a));
    }
  }

  // ── Mallas ────────────────────────────────────────────────────────

  /// Una cinta vertical de ancho 1 (x de −0,5 a 0,5) y alto 1 (y de −1
  /// arriba... a 0): y = 0 es la superficie y −1 la punta de abajo. El
  /// alfa se apaga hacia los bordes, arriba (no corta en la superficie) y
  /// abajo (se pierde en lo hondo).
  static MeshGeometry _shaftGeo() {
    const cols = [-0.5, -0.2, 0.0, 0.2, 0.5];
    const colA = [0.0, 0.7, 1.0, 0.7, 0.0];
    const rows = [0.0, -0.06, -0.25, -0.55, -0.8, -1.0];
    const rowA = [0.0, 0.8, 1.0, 0.65, 0.25, 0.0];
    final pos = <double>[], nor = <double>[], col = <double>[];
    final idx = <int>[];
    for (var r = 0; r < rows.length; r++) {
      for (var c = 0; c < cols.length; c++) {
        pos.addAll([cols[c], rows[r], 0]);
        nor.addAll([0, 0, 1]);
        col.addAll([1, 1, 1, colA[c] * rowA[r]]);
      }
    }
    final w = cols.length;
    for (var r = 0; r < rows.length - 1; r++) {
      for (var c = 0; c < w - 1; c++) {
        final a = r * w + c, b = a + 1, d = a + w, e = d + 1;
        idx.addAll([a, d, b, b, d, e]);
      }
    }
    return MeshGeometry.fromArrays(
      positions: Float32List.fromList(pos),
      normals: Float32List.fromList(nor),
      colors: Float32List.fromList(col),
      indices: idx,
      bounds: vm.Aabb3.minMax(vm.Vector3(-0.5, -1, -0.1), vm.Vector3(0.5, 0, 0.1)),
      retainCpuData: false,
    );
  }

  static MeshGeometry _geo(MeshArrays m) => MeshGeometry.fromArrays(
        positions: m.positions,
        normals: m.normals,
        colors: m.colors,
        indices: m.indices,
        bounds: m.bounds,
        retainCpuData: false,
      );

  static vm.Vector3 _tangent(vm.Vector3 up) =>
      up.cross(up.y.abs() < 0.9 ? vm.Vector3(0, 1, 0) : vm.Vector3(1, 0, 0))
        ..normalize();
}

class _Shaft {
  final vm.Vector3 base = vm.Vector3.zero();
  double width = 1, length = 8, seed = 0, age = 0;
}

class _Bubble {
  final vm.Vector3 pos = vm.Vector3.zero();
  bool alive = false;
  double age = 0, size = 0.01, seed = 0, rise = 0.5;
}
