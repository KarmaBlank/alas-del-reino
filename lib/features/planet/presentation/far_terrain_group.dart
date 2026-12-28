import 'dart:math' as math;
import 'dart:typed_data';

import 'package:flutter/foundation.dart';
import 'package:flutter_scene/scene.dart';
// ignore: implementation_imports
import 'package:flutter_scene/src/gpu/gpu.dart' as gpu;
import 'package:vector_math/vector_math.dart' as vm;

import '../../../core/gpu/pooled_geometry.dart';
import '../data/terrain_patch_builder.dart';
import '../data/terrain_vertex_pack.dart';
import '../domain/terrain_lod.dart';

/// Un parche lejano: su nodo suelto, sus vértices empacados y su caja.
typedef FarPatch = ({Node node, Float32List packed, vm.Aabb3 box});

/// El terreno lejano en un solo dibujo (`rendimiento.md` §9.10).
///
/// Los parches lejanos (más de la mitad de los que se ven) comparten
/// resolución y son livianos: sus vértices se copian seguidos en un buffer
/// y se dibujan de una vez. Los sueltos quedan en la escena sin pintarse,
/// solo para la sombra. Es la misma malla con el mismo material: cambiar
/// de unos a otro no se nota.
class FarTerrainGroup {
  FarTerrainGroup(this._root, this._material, this._layout, this.res);

  final Node _root;
  final Material _material;
  final VertexBufferDescriptor _layout;

  /// Celdas por lado de los parches que junta.
  final int res;

  /// Lo que pasa de aquí se dibuja suelto (al ras se ven ~30 en total).
  static const maxPatches = 40;

  /// Parches copiados por cuadro (~140 kB cada uno).
  static const _perFrame = 6;

  static ({gpu.BufferView view, gpu.IndexType type})? _indices;
  static int _indicesPerPatch = 0;

  Map<PatchKey, FarPatch> _members = const {};
  Node? _node;
  bool _shown = false;

  Map<PatchKey, FarPatch> _next = const {};
  PackedAssembly? _assembly;
  int _copied = 0;

  /// El nodo del grupo (null: no hay).
  Node? get node => _node;

  /// Si el grupo se está dibujando en lugar de sus parches.
  bool get shown => _shown;

  bool contains(PatchKey k) => _members.containsKey(k);

  int get _patchVerts => (res + 1) * (res + 1) + 4 * res;

  /// Empieza a juntar [far] (se copia en varios cuadros, con [step]).
  void gather(Map<PatchKey, FarPatch> far) {
    _assembly?.cancel();
    _assembly = null;
    _next = Map.fromEntries(far.entries.take(maxPatches));
    if (_next.length < 2) {
      _next = const {};
      return;
    }
    _copied = 0;
    _assembly = PackedAssembly(
        _next.length * _patchVerts * TerrainVertexPack.bytesPerVertex,
        site: 'terrenoLejos');
  }

  /// Un cuadro de copia. Al terminar, el grupo queda listo (sin mostrarse).
  void step() {
    final a = _assembly;
    if (a == null) return;
    final end = math.min(_copied + _perFrame, _next.length);
    for (final p in _next.values.skip(_copied).take(end - _copied)) {
      a.add(p.packed);
    }
    _copied = end;
    if (end < _next.length) return;
    final box = vm.Aabb3.copy(_next.values.first.box);
    for (final p in _next.values) {
      box.hull(p.box);
    }
    final all = _indices ??= PooledGeometry.sharedIndexBuffer(
        repeatedIndices(terrainPatchIndices(res), _patchVerts, maxPatches),
        _patchVerts * maxPatches);
    _indicesPerPatch = terrainPatchIndices(res).length;
    final width = all.type == gpu.IndexType.int32 ? 4 : 2;
    final geometry = a.finish(
      stride: TerrainVertexPack.bytesPerVertex,
      layout: _layout,
      indices: gpu.BufferView(all.view.buffer,
          offsetInBytes: 0,
          lengthInBytes: _next.length * _indicesPerPatch * width),
      indexType: all.type,
      bounds: box,
    );
    _assembly = null;
    _members = _next;
    _next = const {};
    final n = _node = Node(name: 'far-group', mesh: Mesh(geometry, _material))
      ..shadowCastingMode = ShadowCastingMode.off
      ..visible = false;
    _root.add(n);
  }

  /// Dibuja el grupo (true) o sus parches sueltos (false).
  void show(bool on) {
    final n = _node;
    if (n == null || on == _shown) return;
    _shown = on;
    n.visible = on;
    for (final p in _members.values) {
      // Solo el color: la sombra de cada suelto sigue igual, así que las
      // sombras guardadas no se rehacen.
      p.node.mesh!.primitives.first.visible = !on;
    }
  }

  /// Deshace el grupo: vuelven los sueltos y el buffer va al pool.
  void clear() {
    _assembly?.cancel();
    _assembly = null;
    _next = const {};
    show(false);
    final n = _node;
    if (n != null) {
      _root.remove(n);
      PooledGeometry.releaseOf(n);
    }
    _node = null;
    _members = const {};
  }

  /// Los índices [one] de una malla de [verts] vértices, repetidos para
  /// [count] mallas iguales puestas una tras otra.
  @visibleForTesting
  static Uint32List repeatedIndices(Uint32List one, int verts, int count) {
    final out = Uint32List(one.length * count);
    var o = 0;
    for (var p = 0; p < count; p++) {
      final base = p * verts;
      for (var i = 0; i < one.length; i++) {
        out[o++] = base + one[i];
      }
    }
    return out;
  }
}
