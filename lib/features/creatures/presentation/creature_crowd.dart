import 'dart:io' show Platform;
import 'dart:math' as math;
import 'dart:typed_data';

// ignore: implementation_imports
import 'package:flutter_scene/src/gpu/gpu.dart' as gpu;
import 'package:flutter_scene/scene.dart';

import '../../../app/render_layers.dart';
import '../../../core/gpu/span_allocator.dart';
import 'creature_model.dart';

/// Todas las criaturas en una sola malla (`rendimiento.md` §10.17).
///
/// Cada una era un dibujo por pasada (color, profundidad y cada cascada de
/// sombra), con un nodo por hueso y su propia textura de huesos: en el bosque,
/// 117 de los ~400 dibujos de Alta. Acá sus vértices van seguidos en un buffer
/// y sus huesos seguidos en una tabla, así que se dibujan juntas. La que no se
/// ve tiene sus huesos en cero (sus triángulos no pintan nada). La cuenta de
/// cada vértice es la misma de antes: la imagen no cambia.
///
/// Solo el cuerpo opaco. Lo que brilla y la que tiene un tinte propio en el
/// momento (el destello de un golpe, el relleno del agua) van aparte, con su
/// propio material ([CreatureModel]).
class CreatureCrowd {
  CreatureCrowd._(this.scene) {
    final body = CreatureModel.bodyMaterial();
    _color = Node(name: 'manada', mesh: Mesh(_geometry, body))
      ..skin = _colorSkin
      ..shadowCastingMode = ShadowCastingMode.off
      ..layers = RenderLayers.clouds;
    _shadow = Node(name: 'manada-sombra', mesh: Mesh(_geometry, body))
      ..skin = _shadowSkin
      ..shadowCastingMode = ShadowCastingMode.shadowsOnly
      ..layers = RenderLayers.clouds;
  }

  /// `ALAS_MANADA=0`: cada criatura por su cuenta, para comparar.
  static final bool enabled = Platform.environment['ALAS_MANADA'] != '0';

  static final Expando<CreatureCrowd> _of = Expando();

  /// La de [scene], o null si está apagada.
  static CreatureCrowd? of(Scene scene) =>
      enabled ? _of[scene] ??= CreatureCrowd._(scene) : null;

  final Scene scene;
  late final Node _color, _shadow;
  final SkinnedGeometry _geometry = SkinnedGeometry();
  late final CrowdSkin _colorSkin = CrowdSkin(_gather);
  final CrowdSkin _shadowSkin = CrowdSkin(null);

  static const floatsPerVertex = 26, _jointsAt = 18;

  /// Escondida todo este rato (cuadros), devuelve su lugar.
  static const keepHidden = 240;

  final SpanAllocator _verts = SpanAllocator(1 << 16);
  final SpanAllocator _index = SpanAllocator(1 << 18);
  final SpanAllocator _joints = SpanAllocator(1024);
  gpu.DeviceBuffer? _vertexBuffer, _indexBuffer;
  int _shownIndices = -1;

  final List<CreatureModel> _members = [];

  /// Las que tienen lugar en la malla (para las pruebas y el contador).
  int get placed => _members.where((m) => m.slot != null).length;

  /// La suma a la malla; sale sola cuando deja la escena.
  void add(CreatureModel m) {
    if (m.inCrowd) return;
    m.inCrowd = true;
    _members.add(m);
    if (_color.parent == null) {
      // En este orden: la de color junta los huesos de las dos.
      scene
        ..add(_color)
        ..add(_shadow);
    }
  }

  /// Junta los huesos del cuadro. La llama el motor al preparar el dibujo,
  /// después de la lógica.
  void _gather() {
    _makeRoom(0, 0, 0);
    _colorSkin.fit(_joints.capacity);
    _shadowSkin.fit(_joints.capacity);
    for (var i = _members.length - 1; i >= 0; i--) {
      final m = _members[i];
      if (m.root.parent == null) {
        _free(m);
        m.inCrowd = false;
        _members
          ..[i] = _members.last
          ..removeLast();
        continue;
      }
      final seen = m.root.visible && m.joinsCrowd;
      if (!seen) {
        final s = m.slot;
        if (s == null) continue;
        if (s.shown) {
          _colorSkin.clear(s.joints, m.data.jointCount);
          s.shown = false;
        }
        if (s.shaded) {
          _shadowSkin.clear(s.joints, m.data.jointCount);
          s.shaded = false;
        }
        if (++s.hidden > keepHidden) _free(m);
        continue;
      }
      final s = m.slot ??= _place(m);
      s.hidden = 0;
      final fresh = m.takeMoved() || !s.shown;
      if (fresh) {
        m.writeJoints(_colorSkin.floats, s.joints * 16);
        s.shown = true;
      }
      if (m.castShadow) {
        if (fresh || !s.shaded) {
          final at = s.joints * 16;
          _shadowSkin.floats.setRange(
              at, at + m.data.jointCount * 16, _colorSkin.floats, at);
          s.shaded = true;
        }
      } else if (s.shaded) {
        _shadowSkin.clear(s.joints, m.data.jointCount);
        s.shaded = false;
      }
    }
    final end = math.max(3, _index.end);
    if (end != _shownIndices) {
      _shownIndices = end;
      _geometry.setIndices(
          gpu.BufferView(_indexBuffer!,
              offsetInBytes: 0, lengthInBytes: end * 4),
          gpu.IndexType.int32);
    }
  }

  CrowdSlot _place(CreatureModel m) {
    final verts = m.data.main.length ~/ floatsPerVertex;
    final indices = _lengthOf(m.data.mainIdx), joints = m.data.jointCount;
    _makeRoom(verts, indices, joints);
    final slot = CrowdSlot(
        _verts.take(verts)!, _index.take(indices)!, _joints.take(joints)!);
    _colorSkin.fit(_joints.capacity);
    _shadowSkin.fit(_joints.capacity);
    _upload(m, slot);
    return slot;
  }

  static int _lengthOf(TypedData idx) =>
      idx.lengthInBytes ~/ idx.elementSizeInBytes;

  /// Que quepan [verts], [indices] y [joints] más; si no, buffers del doble
  /// con lo que ya había en el mismo lugar.
  void _makeRoom(int verts, int indices, int joints) {
    var again = _vertexBuffer == null;
    for (final (a, n) in [(_verts, verts), (_index, indices)]) {
      while (!_fits(a, n)) {
        a.grow(a.capacity * 2);
        again = true;
      }
    }
    while (!_fits(_joints, joints)) {
      // La tabla es cuadrada y de lado potencia de 2.
      _joints.grow(_joints.capacity * 4);
    }
    if (!again) return;
    final vertexBytes = _verts.capacity * floatsPerVertex * 4;
    final indexBytes = _index.capacity * 4;
    _vertexBuffer = gpu.gpuContext
        .createDeviceBuffer(gpu.StorageMode.hostVisible, vertexBytes);
    _indexBuffer = gpu.gpuContext
        .createDeviceBuffer(gpu.StorageMode.hostVisible, indexBytes);
    // Los índices libres apuntan todos al mismo vértice: no dibujan.
    _write(_vertexBuffer!, 0, Float32List(_verts.capacity * floatsPerVertex));
    _write(_indexBuffer!, 0, Uint32List(_index.capacity));
    for (final m in _members) {
      final s = m.slot;
      if (s != null) _upload(m, s);
    }
    _geometry.setVertices(
        gpu.BufferView(_vertexBuffer!,
            offsetInBytes: 0, lengthInBytes: vertexBytes),
        _verts.capacity);
    _shownIndices = -1;
  }

  static bool _fits(SpanAllocator a, int n) {
    if (n == 0) return true;
    final at = a.take(n);
    if (at == null) return false;
    a.give(at, n);
    return true;
  }

  void _upload(CreatureModel m, CrowdSlot s) {
    final (verts, indices) = rebase(m.data, s.verts, s.joints);
    _write(_vertexBuffer!, s.verts * floatsPerVertex * 4, verts);
    _write(_indexBuffer!, s.indices * 4, indices);
  }

  /// Los vértices e índices de [data] corridos a su lugar en la malla común.
  static (Float32List, Uint32List) rebase(
      CreatureMeshData data, int firstVertex, int firstJoint) {
    final verts = Float32List.fromList(data.main);
    for (var o = _jointsAt; o < verts.length; o += floatsPerVertex) {
      verts[o] += firstJoint;
      verts[o + 1] += firstJoint;
      verts[o + 2] += firstJoint;
      verts[o + 3] += firstJoint;
    }
    final source = data.mainIdx as List<int>;
    final indices = Uint32List(source.length);
    for (var i = 0; i < indices.length; i++) {
      indices[i] = source[i] + firstVertex;
    }
    return (verts, indices);
  }

  static void _write(gpu.DeviceBuffer to, int at, TypedData data) {
    if (data.lengthInBytes == 0) return;
    to.overwrite(ByteData.sublistView(data), destinationOffsetInBytes: at);
    to.flush(offsetInBytes: at, lengthInBytes: data.lengthInBytes);
  }

  void _free(CreatureModel m) {
    final s = m.slot;
    if (s == null) return;
    m.slot = null;
    final indices = _lengthOf(m.data.mainIdx), joints = m.data.jointCount;
    _write(_indexBuffer!, s.indices * 4, Uint32List(indices));
    _colorSkin.clear(s.joints, joints);
    _shadowSkin.clear(s.joints, joints);
    _verts.give(s.verts, m.data.main.length ~/ floatsPerVertex);
    _index.give(s.indices, indices);
    _joints.give(s.joints, joints);
  }
}

/// El lugar de una criatura en la malla común.
class CrowdSlot {
  CrowdSlot(this.verts, this.indices, this.joints);
  final int verts, indices, joints;
  bool shown = false, shaded = false;
  int hidden = 0;
}

/// La tabla de huesos de la manada: los números los pone [CreatureCrowd], sin
/// un nodo por hueso.
base class CrowdSkin extends Skin {
  CrowdSkin(this._before);

  /// Lo que hay que hacer antes de usar los números de este cuadro.
  final void Function()? _before;

  Float32List floats = Float32List(0);
  int _edge = 0;
  static const _ringSize = 3;
  final List<gpu.Texture?> _ring = List.filled(_ringSize, null);
  int _at = 0;
  bool _pending = false;

  /// Que entren [joints] huesos (4 texeles cada uno).
  void fit(int joints) {
    var edge = 4;
    while (edge * edge < joints * 4) {
      edge *= 2;
    }
    if (edge == _edge) return;
    _edge = edge;
    floats = Float32List(edge * edge * 4)..setRange(0, floats.length, floats);
    _ring.fillRange(0, _ringSize, null);
    _pending = false;
  }

  void clear(int first, int count) =>
      floats.fillRange(first * 16, (first + count) * 16, 0);

  @override
  gpu.Texture getJointsTexture() {
    _before?.call();
    if (!_pending) _at = (_at + 1) % _ringSize;
    _pending = true;
    return _ring[_at] ??= gpu.gpuContext.createTexture(
      gpu.StorageMode.hostVisible,
      _edge,
      _edge,
      format: gpu.PixelFormat.r32g32b32a32Float,
    );
  }

  @override
  void flushJointsUpload() {
    if (!_pending) return;
    _pending = false;
    _ring[_at]!.overwrite(ByteData.sublistView(floats));
  }

  @override
  int getTextureWidth() => _edge;

  @override
  gpu.Texture getPreviousJointsTexture() =>
      _ring[(_at - 1 + _ringSize) % _ringSize] ?? _ring[_at]!;
}
