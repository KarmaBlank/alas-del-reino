import 'dart:typed_data';

import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../data/mesh_arrays.dart';
import '../data/scenery_records.dart';
import '../data/tree_cut.dart';
import 'instance_layer.dart';

/// Los árboles que se están talando, dibujados con **su propia malla**
/// cortada (`recursos.md` §5.11): mientras uno tiene muesca o cae, la
/// escenografía no lo dibuja ([hidden]) y aquí va una copia con el mismo
/// registro (misma especie, giro, escala, tono y vaivén), así el cambio no
/// se nota. Cada pieza es una capa con una sola instancia:
///
/// - de pie: el árbol entero con la cuña;
/// - talado: el **tocón** (queda) y lo de arriba, **madera** y **hojas**,
///   que se mueven con la física del tronco ([poseTop]); las hojas se
///   achican al tocar el suelo ([shrinkLeaves]).
class TreeCutView {
  TreeCutView(this.material, this._meshOf, this._recordOf);

  final PreprocessedMaterial material;
  final Node root = Node(name: 'tree-cuts');

  /// La malla de detalle del prototipo (null si no es árbol).
  final MeshArrays? Function(int proto) _meshOf;

  /// El registro del árbol [id] si está cargado cerca.
  final Float32List? Function(int id) _recordOf;

  final Map<int, _Cut> _cuts = {};

  /// Sube cuando cambia [hidden] (la escenografía vuelve a filtrar).
  int revision = 0;

  /// Los árboles que dibuja esto y no la escenografía.
  bool hides(int id) => _cuts.containsKey(id);

  bool hasTop(int id) => _cuts[id]?.wood != null;
  bool hasStump(int id) => _cuts[id]?.stump != null;

  /// Muesca de [depth01] (0..1 de los golpes) en el árbol [id], del lado
  /// [sideWorld] (horizontal, unitario), a [heightWorld] sobre su pie, con
  /// un tronco de [radiusWorld]. False si no hay copia (lejos, no
  /// cargado): entonces no se ve muesca.
  bool notch(int id,
      {required vm.Vector3 sideWorld,
      required double heightWorld,
      required double depth01,
      required double radiusWorld}) {
    var c = _cuts[id];
    if (c != null && c.felled) return true;
    if (c == null) {
      final r = _recordOf(id);
      if (r == null) return false;
      final src = _meshOf(prototypeOf(r, 0));
      if (src == null) return false;
      c = _Cut.of(r, src);
    }
    final local = vm.Vector3(sideWorld.dot(c.x), 0, sideWorld.dot(c.z));
    if (local.length2 < 1e-8) return false;
    local.normalize();
    // Solo se rehace con un golpe nuevo (cambió la hondura o el lado).
    final key = (depth01 * 1000).round() * 4000 +
        ((local.x + 1) * 999).round();
    if (c.notchKey == key && c.whole != null) return true;
    // El fuste de verdad y el lado entre dos raíces (`recursos.md` §5.11).
    final bite = TreeCutter.bite(c.mesh, heightWorld, radiusWorld, local);
    if (bite == null) return false;
    final r = bite.radius;
    final n = TreeNotch(
      center: bite.center,
      side: bite.side,
      radius: r,
      // Siempre se ve (aun con el primer golpe) y nunca corta del todo.
      depth: (0.18 + 0.67 * depth01.clamp(0.0, 1.0)) * r,
    );
    c
      ..notch = n
      ..notchKey = key
      ..notched = TreeCutter.notch(c.mesh, n);
    c.whole?.dispose(root);
    c.whole = _Piece(material, c.notched!, c.record, root, 'muesca');
    if (!_cuts.containsKey(id)) {
      _cuts[id] = c;
      revision++;
    }
    return true;
  }

  /// El último golpe: el árbol muescado se parte en tocón y lo de arriba
  /// (si no tenía muesca a la vista, se le hace una honda del lado
  /// [sideWorld]). False si no hay copia.
  bool fell(int id,
      {required vm.Vector3 sideWorld,
      required vm.Vector3 cutPoint,
      required double radiusWorld}) {
    final c0 = _cuts[id];
    if (c0 != null && c0.felled) return true;
    if (c0 == null || c0.notch == null) {
      final r = _recordOf(id);
      if (r == null) return false;
      final origin = vm.Vector3(r[12], r[13], r[14]);
      final up = vm.Vector3(r[4], r[5], r[6]).normalized();
      if (!notch(id,
          sideWorld: sideWorld,
          heightWorld: (cutPoint - origin).dot(up),
          depth01: 1,
          radiusWorld: radiusWorld)) {
        return false;
      }
    }
    final c = _cuts[id]!;
    final parts = TreeCutter.fell(c.notched!, c.notch!);
    c.whole?.dispose(root);
    c
      ..whole = null
      ..felled = true
      ..stump = _Piece(material, parts.stump, c.record, root, 'tocon')
      // Lo de arriba no se mece con el viento (va cayendo).
      ..wood = _Piece(material, parts.wood, c.still, root, 'copa-madera')
      ..leaves = parts.leaves.isEmpty
          ? null
          : _Piece(material, parts.leaves, c.still, root, 'copa-hojas')
      ..leafCenter = _center(parts.leaves);
    return true;
  }

  /// Lo de arriba del árbol [id]: la base de su corte va de donde estaba
  /// ([from], en el mundo, con su arriba [fromUp]) a [to] con el eje [axis].
  void poseTop(int id, vm.Vector3 from, vm.Vector3 fromUp, vm.Vector3 to,
      vm.Vector3 axis) {
    final c = _cuts[id];
    if (c == null || c.wood == null) return;
    final q = vm.Quaternion.fromTwoVectors(
        fromUp.normalized(), axis.normalized());
    final rot = vm.Matrix4.compose(vm.Vector3.zero(), q, vm.Vector3.all(1));
    final delta = vm.Matrix4.translation(to)
      ..multiply(rot)
      ..multiply(vm.Matrix4.translation(-from));
    c.topPose = delta;
    _placeTop(c);
  }

  /// Achica las hojas de lo de arriba a [k] (1 enteras, 0 nada) hacia el
  /// centro de la copa; en 0 se quitan.
  void shrinkLeaves(int id, double k) {
    final c = _cuts[id];
    final leaves = c?.leaves;
    if (c == null || leaves == null) return;
    if (k <= 0.001) {
      leaves.dispose(root);
      c.leaves = null;
      return;
    }
    c.leafScale = k;
    _placeTop(c);
  }

  /// Hacia dónde mira la muesca del árbol [id] (en el mundo), o null.
  vm.Vector3? notchSide(int id) {
    final c = _cuts[id];
    final n = c?.notch;
    if (c == null || n == null) return null;
    return (c.x * n.side.x + c.z * n.side.z)..normalize();
  }

  /// Quita lo de arriba (se partió en troncos o se fue lejos).
  void dropTop(int id) {
    final c = _cuts[id];
    if (c == null) return;
    c.wood?.dispose(root);
    c.leaves?.dispose(root);
    c
      ..wood = null
      ..leaves = null;
    if (c.stump == null) forget(id);
  }

  /// Quita el tocón (se rompió, rebrotó o se fue lejos).
  void dropStump(int id) {
    final c = _cuts[id];
    if (c == null) return;
    c.stump?.dispose(root);
    c.stump = null;
    if (c.wood == null) forget(id);
  }

  /// Deja de dibujar el árbol [id]: vuelve a la escenografía (si sigue en
  /// pie) o a lo que dibuje la fase 3.
  void forget(int id) {
    final c = _cuts.remove(id);
    if (c == null) return;
    for (final p in [c.whole, c.stump, c.wood, c.leaves]) {
      p?.dispose(root);
    }
    revision++;
  }

  Iterable<int> get ids => _cuts.keys;

  void _placeTop(_Cut c) {
    final pose = c.topPose ?? vm.Matrix4.identity();
    c.wood?.place(pose.multiplied(c.frame));
    final leaves = c.leaves;
    if (leaves != null) {
      final lc = c.leafCenter;
      final k = c.leafScale;
      final shrink = vm.Matrix4.translation(lc)
        ..scaleByDouble(k, k, k, 1)
        ..translateByVector3(-lc);
      leaves.place(pose.multiplied(c.frame)..multiply(shrink));
    }
  }

  static vm.Vector3 _center(MeshArrays m) {
    if (m.vertexCount == 0) return vm.Vector3.zero();
    final s = vm.Vector3.zero();
    for (var i = 0; i < m.vertexCount; i++) {
      s.add(m.position(i));
    }
    return s / m.vertexCount.toDouble();
  }
}

/// Un árbol cortado: su registro, su marco derecho y su malla ahí.
class _Cut {
  _Cut._(this.record, this.still, this.frame, this.x, this.z, this.mesh);

  factory _Cut.of(Float32List source, MeshArrays variant) {
    final m = vm.Matrix4.fromList(source.sublist(0, 16));
    final origin = m.getTranslation();
    final lin = m.getRotation();
    final up = lin.getColumn(1).normalized();
    var x = lin.getColumn(0);
    x = (x - up * x.dot(up))..normalize();
    final z = x.cross(up)..normalize();
    final basis = vm.Matrix3.columns(x, up, z);
    final frame = vm.Matrix4.identity()
      ..setRotation(basis)
      ..setTranslation(origin);
    final mesh = TreeCutter.uprightTree(variant, lin, basis);
    // El registro con la matriz del marco (la malla ya trae la escala) y
    // el prototipo 0 de su capa; nace "desde siempre" (sin fundido).
    final record = Float32List.fromList(source.sublist(0, recordStride));
    for (var i = 0; i < 16; i++) {
      record[i] = frame.storage[i];
    }
    record[28] = 0;
    final still = Float32List.fromList(record);
    // Sin vaivén (w del musgo/viento, `scenery.fmat`).
    still[27] = 0;
    return _Cut._(record, still, frame, x, z, mesh);
  }

  final Float32List record, still;
  final vm.Matrix4 frame;
  final vm.Vector3 x, z;
  final MeshArrays mesh;

  TreeNotch? notch;
  int notchKey = -1;
  MeshArrays? notched;
  bool felled = false;
  _Piece? whole, stump, wood, leaves;
  vm.Vector3 leafCenter = vm.Vector3.zero();
  double leafScale = 1;
  vm.Matrix4? topPose;
}

/// Una pieza: una capa de `scenery.fmat` con una sola instancia.
class _Piece {
  _Piece(PreprocessedMaterial material, MeshArrays mesh, Float32List record,
      Node parent, String name)
      : _record = Float32List.fromList(record),
        _layer = InstanceLayer(
          material,
          [(lod0: _data(mesh), lod1: _data(mesh))],
          name: 'tala-$name',
          singleLod: true,
          shadowLods: const {1},
        ) {
    parent.add(_layer.root);
    _put();
  }

  final Float32List _record;
  final InstanceLayer _layer;
  static final _ids = Int64List.fromList([0]);

  void place(vm.Matrix4 m) {
    for (var i = 0; i < 16; i++) {
      _record[i] = m.storage[i];
    }
    _put();
  }

  void _put() => _layer.put(0, _record, _ids,
      born: -1e6, tier: PatchTier.detail);

  void dispose(Node parent) {
    _layer.remove(0);
    parent.remove(_layer.root);
  }

  static MeshData _data(MeshArrays m) => MeshData.build(
        positions: m.positions,
        normals: m.normals,
        colors: m.colors,
        texCoords: m.uvs,
        indices: m.indices,
      );
}
