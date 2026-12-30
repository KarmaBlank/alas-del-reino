import 'dart:collection';
import 'dart:math' as math;
import 'dart:typed_data';

import 'package:flutter_scene/scene.dart';
// Lo que el motor usa por dentro para dibujar instancias: el pasto le da sus
// datos ya hechos (`rendimiento.md` §4.10).
// ignore: implementation_imports
import 'package:flutter_scene/src/render/bvh.dart' show aabbDepthLowerBound;
// ignore: implementation_imports
import 'package:flutter_scene/src/render/frame_transients.dart';
// ignore: implementation_imports
import 'package:flutter_scene/src/render/render_scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../../core/workers/frame_helper.dart';
import '../data/grass_ahead.dart';
import '../data/grass_ring_store.dart';

// Al subir de versión el motor hay que volver a mirar este archivo: reemplaza
// a InstancedMeshComponent.refreshRenderItem y a dos métodos de RenderItem.
// ignore_for_file: invalid_use_of_internal_member

/// Dibuja un [GrassRingStore] como un [InstancedMesh], pero sin que el motor
/// rehaga las miles de instancias cada vez que cambia una.
class GrassRingComponent extends InstancedMeshComponent {
  GrassRingComponent(this.store, MeshGeometry geometry, Material material)
      // El [InstancedMesh] queda vacío: solo lleva la malla y el material.
      : super(InstancedMesh(geometry: geometry, material: material));

  /// La caja de la malla ([GrassRingStore.boxCenter]).
  static vm.Aabb3 get tileBox {
    final (cx, cy, cz) = GrassRingStore.boxCenter;
    final (hx, hy, hz) = GrassRingStore.boxHalf;
    return vm.Aabb3.centerAndHalfExtents(
        vm.Vector3(cx, cy, cz), vm.Vector3(hx, hy, hz));
  }

  /// El almacén para esta malla.
  static GrassRingStore storeFor(MeshGeometry geometry) =>
      GrassRingStore(sourceFlipped: geometry.sourceWindingFlipped);

  final GrassRingStore store;
  _GrassItem? _item;

  /// Pide al ayudante lo que se verá desde [view] (`rendimiento.md` §10.18).
  void lookAhead(vm.Frustum view) => _item?.lookAhead(view);

  @override
  void onMount() {
    final scene = node.internalRenderScene;
    if (scene == null) return;
    final item = _GrassItem(store,
        geometry: instancedMesh.geometry, material: instancedMesh.material)
      ..sourceNode = node;
    _item = item;
    scene.add(item);
  }

  @override
  void onUnmount() {
    final item = _item;
    if (item == null) return;
    node.internalRenderScene?.remove(item);
    _item = null;
  }

  @override
  void refreshRenderItem() {
    final item = _item;
    if (item == null) return;
    item
      ..debugView =
          Node.debugViewOverrideCount == 0 ? null : node.effectiveDebugView
      ..visible = store.length > 0 && !item.material.drawsNothing
      ..frustumCulled = node.frustumCulled
      ..layers = node.layers
      ..renderOrder = node.renderOrder
      ..shadowCastingMode = node.shadowCastingMode
      ..lightChannelMask = node.lightChannelMask
      ..refreshStore();
  }

  @override
  void hideRenderItem() => _item?.visible = false;
}

class _GrassItem extends RenderItem {
  _GrassItem(this.store, {required super.geometry, required super.material}) {
    // El anillo rodea a la cámara: siempre está a la vista, y así el motor no
    // rehace su árbol de cajas. Cada tesela se recorta sola.
    instanceBounds = vm.Aabb3.minMax(vm.Vector3.all(-1e6), vm.Vector3.all(1e6));
    instanceTransforms = _Transforms(store);
    instanceColors = _Colors(store);
    cullInstances = true;
    refreshWorldBounds();
  }

  final GrassRingStore store;

  void refreshStore() {
    final records = store.records;
    instanceWorldData = records;
    instanceWorldWindingFlipped = store.flipped;
    // El motor solo la lee si no hay [instanceWorldData], pero mira que esté.
    instanceAttributeData = records;
    instanceAttributeFloats = material.instanceAttributes?.floatCount ?? 0;
    assert(20 + instanceAttributeFloats == GrassRingStore.recordFloats);
  }

  @override
  void refreshInstanceData() => refreshStore();

  /// Los últimos recortes: la pasada de profundidad y la de color miran desde
  /// la misma cámara y pedían la misma cuenta dos veces.
  final List<_Cut> _cuts = [_Cut(), _Cut()];
  int _nextCut = 0;
  Float64List _planes = Float64List(24);

  void _load(vm.Frustum frustum, List<vm.Plane> additionalPlanes) {
    var at = 0;
    void put(vm.Plane p) {
      _planes[at++] = p.normal.x;
      _planes[at++] = p.normal.y;
      _planes[at++] = p.normal.z;
      _planes[at++] = p.constant;
    }

    put(frustum.plane0);
    put(frustum.plane1);
    put(frustum.plane2);
    put(frustum.plane3);
    put(frustum.plane4);
    put(frustum.plane5);
    additionalPlanes.forEach(put);
  }

  GrassAhead? _ahead;

  void lookAhead(vm.Frustum view) {
    if (!FrameHelper.shared.ready || !visible) return;
    if (_planes.length != 24) _planes = Float64List(24);
    _load(view, const []);
    (_ahead ??= GrassAhead(store)).post(_planes);
  }

  @override
  bool cullVisibleInstances(
      vm.Frustum frustum, List<vm.Plane> additionalPlanes) {
    final n = 24 + additionalPlanes.length * 4;
    if (_planes.length != n) _planes = Float64List(n);
    _load(frustum, additionalPlanes);
    for (final c in _cuts) {
      if (c.fits(_planes, store.version)) {
        visibleInstanceIndices = c.slots;
        currentCut = c;
        return c.slots.isNotEmpty;
      }
    }
    final c = _cuts[_nextCut];
    _nextCut = (_nextCut + 1) % _cuts.length;
    c
      ..version = store.version
      ..planes = Float64List.fromList(_planes);
    final ahead = _ahead;
    if (additionalPlanes.isEmpty && ahead != null && ahead.take(_planes)) {
      c.slots
        ..clear()
        ..addAll(ahead.slots);
      final front = ahead.front, back = ahead.back;
      c
        ..uploaded = ahead.count
        ..uploadedFrame = CullViews.frame
        ..recordFloats = GrassRingStore.recordFloats
        ..ccwCount = ahead.count - ahead.flippedCount
        ..cwCount = ahead.flippedCount
        ..ccw = front.isEmpty ? null : instanceTransients.emplaceTyped(front)
        ..cw = back.isEmpty ? null : instanceTransients.emplaceTyped(back);
    } else {
      store.visible(_planes, c.slots);
      c.uploaded = -1;
    }
    currentCut = c;
    visibleInstanceIndices = c.slots;
    return c.slots.isNotEmpty;
  }

  /// Igual que el del motor: lo más cerca que puede haber una tesela a la
  /// vista (ajusta el plano cercano). Con más de 2048 no afina.
  @override
  double depthLowerBound(vm.Frustum frustum, vm.Vector3 eye,
      vm.Vector3 forward, double cosHalfAngle, double best,
      {double floor = 0.0}) {
    if (best <= 0 || store.length > 2048) return 0;
    cullVisibleInstances(frustum, const []);
    final b = store.bounds;
    var nearest = double.infinity;
    for (final i in visibleInstanceIndices!) {
      final o = i * 6;
      nearest = math.min(
          nearest,
          aabbDepthLowerBound(b[o], b[o + 1], b[o + 2], b[o + 3], b[o + 4],
              b[o + 5], eye.x, eye.y, eye.z, forward.x, forward.y, forward.z,
              cosHalfAngle));
      if (nearest <= floor) break;
    }
    return nearest;
  }
}

/// El del motor, para que las dos pasadas también compartan lo subido.
class _Cut extends InstanceCut {
  Float64List planes = Float64List(0);
  List<int> get slots => indices;

  bool fits(Float64List p, int v) {
    if (v != version || p.length != planes.length) return false;
    for (var i = 0; i < p.length; i++) {
      if (p[i] != planes[i]) return false;
    }
    return true;
  }
}

/// Las matrices, para lo del motor que solo mira cuántas hay (y las
/// herramientas de depuración, que las leen).
class _Transforms extends ListBase<vm.Matrix4> {
  _Transforms(this.store);
  final GrassRingStore store;

  @override
  int get length => store.length;
  @override
  set length(int v) => throw UnsupportedError('solo lectura');
  @override
  vm.Matrix4 operator [](int i) => vm.Matrix4.fromList(store.records
      .sublist(i * GrassRingStore.recordFloats,
          i * GrassRingStore.recordFloats + 16));
  @override
  void operator []=(int i, vm.Matrix4 v) =>
      throw UnsupportedError('solo lectura');
}

class _Colors extends ListBase<vm.Vector4> {
  _Colors(this.store);
  final GrassRingStore store;

  @override
  int get length => store.length;
  @override
  set length(int v) => throw UnsupportedError('solo lectura');
  @override
  vm.Vector4 operator [](int i) =>
      vm.Vector4.array(store.records, i * GrassRingStore.recordFloats + 16);
  @override
  void operator []=(int i, vm.Vector4 v) =>
      throw UnsupportedError('solo lectura');
}
