import 'dart:math' as math;
import 'package:flutter/foundation.dart';
import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../data/mesh_arrays.dart';
import '../data/scenery_records.dart';
import '../data/tree_cut.dart';
import 'scenery_piece.dart';
import '../../../core/workers/worker_pool.dart';

/// Los árboles que se están talando, dibujados con **su propia malla**
/// cortada (`recursos.md` §5.11): mientras uno tiene muesca o cae, la
/// escenografía no lo dibuja ([hidden]) y aquí va una copia con el mismo
/// registro (misma especie, giro, escala, tono y vaivén), así el cambio no
/// se nota. Cada pieza es una capa con una sola instancia:
///
/// - de pie: el árbol repartido una vez ([TreeCutter.split], en un
///   isolate) en piezas quietas (madera de abajo, madera de arriba y
///   hojas) y la **franja** del corte, lo único que se rehace con cada
///   golpe (`recursos.md` §5.11.2). Hasta que llega el reparto, la
///   escenografía lo sigue dibujando;
/// - talado: el **tocón** (queda) y lo de arriba, **madera** y **hojas**,
///   que se mueven con la física del tronco ([poseTop]); las hojas se
///   achican al tocar el suelo ([shrinkLeaves]).
class TreeCutView {
  TreeCutView(PreprocessedMaterial material, this._meshOf, this._recordOf) {
    this.material = material;
    _pieceOf = (m, record, root, name) =>
        SceneryPiece(material, m, record, root, name);
  }

  /// Con piezas de prueba (sin GPU ni material).
  @visibleForTesting
  TreeCutView.withPieces(
      CutPiece Function(MeshArrays m, Float32List record, Node root, String name)
          pieceOf,
      this._meshOf,
      this._recordOf) {
    _pieceOf = pieceOf;
  }

  late final PreprocessedMaterial material;
  late final CutPiece Function(
      MeshArrays m, Float32List record, Node root, String name) _pieceOf;
  final Node root = Node(name: 'tree-cuts');

  /// La malla de detalle del prototipo (null si no es árbol).
  final MeshArrays? Function(int proto) _meshOf;

  /// El registro del árbol [id] si está cargado cerca.
  final Float32List? Function(int id) _recordOf;

  final Map<int, _Cut> _cuts = {};

  /// Árboles cuyo fuste no se pudo morder a esa altura ([TreeCutter.bite]
  /// da null, ~1 de cada 5 golpes de pino a 0,1–0,15 u): se sueltan y no
  /// se vuelven a repartir con cada golpe a la misma altura.
  final Map<int, double> _noBite = {};

  /// La malla de detalle del prototipo [proto] (null si no es árbol): la
  /// usan también los árboles plantados (`recursos.md` §5.16).
  MeshArrays? meshOf(int proto) => _meshOf(proto);

  /// Sube cuando cambia [hidden] (la escenografía vuelve a filtrar).
  int revision = 0;

  /// Los árboles que dibuja esto y no la escenografía (ya repartidos).
  bool hides(int id) => _cuts[id]?.split != null;

  bool hasTop(int id) {
    final c = _cuts[id];
    return c != null && c.felled && (c.aboveWood != null || c.woodCut != null);
  }

  bool hasStump(int id) {
    final c = _cuts[id];
    return c != null && c.felled && (c.below != null || c.stumpCut != null);
  }

  /// Muesca de [depth01] (0..1 de los golpes) en el árbol [id], del lado
  /// [sideWorld] (horizontal, unitario), a [heightWorld] sobre su pie, con
  /// un tronco de [radiusWorld]. False si no hay copia (lejos, no
  /// cargado): entonces no se ve muesca. El primer golpe reparte el árbol
  /// en un isolate: la muesca se ve uno o dos cuadros después.
  bool notch(int id,
      {required vm.Vector3 sideWorld,
      required double heightWorld,
      required double depth01,
      required double radiusWorld}) {
    var c = _cuts[id];
    if (c != null && c.felled) return true;
    if (c == null) {
      final failed = _noBite[id];
      if (failed != null && (failed - heightWorld).abs() < 0.02) return false;
      final r = _recordOf(id);
      if (r == null) return false;
      final src = _meshOf(prototypeOf(r, 0));
      if (src == null) return false;
      c = _Cut.of(r);
      _cuts[id] = c;
      final job = (
        variant: src,
        linear: c.linear,
        basis: c.basis,
        y: heightWorld,
        radius: radiusWorld,
      );
      final cut = c;
      WorkerPool.shared.run(_splitTree, job).then((s) {
        if (_cuts[id] != cut || cut.split != null) return;
        _adopt(cut, s);
        final w = cut.want;
        if (w != null && cut.notched == null) _giveUp(id, w.height);
      });
    }
    c.want = (
      side: sideWorld.clone(),
      height: heightWorld,
      depth: depth01,
      radius: radiusWorld,
    );
    if (c.split == null) return true;
    if (_applyNotch(c)) return true;
    if (c.notched == null) _giveUp(id, heightWorld);
    return false;
  }

  /// No hay muesca posible en la copia (el fuste no se deja morder): se
  /// suelta, y el árbol vuelve a la escenografía con la cuña genérica. Si
  /// la copia quedara, seguiría tapando al de la escenografía sin muesca ni
  /// caída: al talarlo caía el tronco genérico y la copia quedaba en pie,
  /// entera y sin poder talarse (bug del dueño, 2026-12-18).
  void _giveUp(int id, double height) {
    forget(id);
    _noBite[id] = height;
  }

  /// Llega el reparto: piezas quietas una vez, la muesca pedida y la
  /// escenografía deja de dibujar el árbol.
  void _adopt(_Cut c, _Split s) {
    c
      ..mesh = s.mesh
      ..split = s.split
      ..leafCenter = s.leafCenter
      ..leafRadius = s.leafRadius
      ..below = _piece(s.split.below, c.record, 'tala-abajo')
      ..aboveWood = _piece(s.split.aboveWood, c.record, 'tala-arriba')
      ..leaves = _piece(s.split.leaves, c.record, 'tala-hojas');
    if (c.want != null) _applyNotch(c);
    revision++;
  }

  CutPiece? _piece(MeshArrays m, Float32List record, String name) =>
      m.indices.isEmpty ? null : _pieceOf(m, record, root, name);

  bool _applyNotch(_Cut c) {
    final w = c.want!;
    var s = c.split!;
    // Otro golpe muy lejos de la franja: se reparte de nuevo (raro).
    if (!s.covers(w.height, w.radius)) {
      for (final p in [c.below, c.aboveWood, c.leaves]) {
        p?.dispose(root);
      }
      _adopt(c, _splitUpright(c.mesh!, w.height, w.radius));
      return c.band != null;
    }
    final local = vm.Vector3(w.side.dot(c.x), 0, w.side.dot(c.z));
    if (local.length2 < 1e-8) return false;
    local.normalize();
    // Solo se rehace con un golpe nuevo (cambió la hondura o el lado).
    final key = (w.depth * 1000).round() * 4000 +
        ((local.x + 1) * 999).round();
    if (c.notchKey == key && c.band != null) return true;
    // El fuste de verdad y el lado entre dos raíces (`recursos.md` §5.11),
    // mirando solo la franja (da lo mismo que el árbol entero: test).
    s = c.split!;
    final bite = TreeCutter.bite(s.band, w.height, w.radius, local);
    if (bite == null) return false;
    final r = bite.radius;
    final n = TreeNotch(
      center: bite.center,
      side: bite.side,
      radius: r,
      // Siempre se ve (aun con el primer golpe) y nunca corta del todo.
      depth: (0.18 + 0.67 * w.depth.clamp(0.0, 1.0)) * r,
    );
    c
      ..notch = n
      ..notchKey = key
      ..notched = TreeCutter.notch(s.band, n);
    c.band?.dispose(root);
    c.band = _piece(c.notched!, c.record, 'tala-franja');
    return true;
  }

  /// El último golpe: el árbol muescado se parte en tocón y lo de arriba
  /// (si no tenía muesca a la vista, se le hace una honda del lado
  /// [sideWorld]). False si no hay copia. Solo se corta la franja; las
  /// piezas quietas pasan a moverse sin rehacerse.
  bool fell(int id,
      {required vm.Vector3 sideWorld,
      required vm.Vector3 cutPoint,
      required double radiusWorld}) {
    final c0 = _cuts[id];
    if (c0 != null && c0.felled) return true;
    final r = c0?.record ?? _recordOf(id);
    if (r == null) return false;
    final origin = vm.Vector3(r[12], r[13], r[14]);
    final up = vm.Vector3(r[4], r[5], r[6]).normalized();
    final height = (cutPoint - origin).dot(up);
    if (c0 == null || c0.notch == null) {
      if (!notch(id,
          sideWorld: sideWorld,
          heightWorld: height,
          depth01: 1,
          radiusWorld: radiusWorld)) {
        return false;
      }
    }
    final c = _cuts[id]!;
    // Talado de un golpe, antes de que llegue el reparto: se hace aquí.
    if (c.split == null) {
      final src = _meshOf(prototypeOf(c.record, 0));
      if (src == null) {
        forget(id);
        return false;
      }
      _adopt(c, _splitUpright(
          TreeCutter.uprightTree(src, c.linear, c.basis), height, radiusWorld));
    }
    if (c.notched == null) {
      _giveUp(id, height);
      return false;
    }
    final parts = TreeCutter.fell(c.notched!, c.notch!);
    c.band?.dispose(root);
    c
      ..band = null
      ..felled = true
      // El tocón y lo de arriba no se mueven con el viento (§24.1).
      ..stumpCut = _piece(parts.stump, c.still, 'tocon')
      ..woodCut = _piece(parts.wood, c.still, 'copa-madera');
    for (final p in [c.below, c.aboveWood, c.leaves]) {
      p?.setValue(27, 0);
    }
    return true;
  }

  /// Inclina [angle] rad hacia [dir] el árbol en pie golpeado [id], desde
  /// su base (`recursos.md` §5.18.3; 0: derecho). Solo mueve las piezas.
  void lean(int id, vm.Vector3 dir, double angle) {
    final c = _cuts[id];
    if (c == null || c.felled || c.split == null) return;
    var m = c.frame;
    if (angle != 0) {
      final base = c.frame.getTranslation();
      final axis = c.frame.getColumn(1).xyz.cross(dir);
      if (axis.length2 < 1e-8) return;
      m = vm.Matrix4.compose(base,
          vm.Quaternion.axisAngle(axis.normalized(), angle), vm.Vector3.all(1))
        ..multiply(vm.Matrix4.translation(-base))
        ..multiply(c.frame);
    }
    for (final p in [c.band, c.below, c.aboveWood, c.leaves]) {
      p?.place(m);
    }
  }

  /// Lo de arriba del árbol [id]: la base de su corte va de donde estaba
  /// ([from], en el mundo, con su arriba [fromUp]) a [to] con el eje [axis].
  ///
  /// [fade] < 1 lo achica hacia [fadeCenter] (el fundido de salida del
  /// tronco que nadie tocó, `rendimiento.md` §9.6).
  void poseTop(int id, vm.Vector3 from, vm.Vector3 fromUp, vm.Vector3 to,
      vm.Vector3 axis, {double fade = 1, vm.Vector3? fadeCenter}) {
    final c = _cuts[id];
    if (c == null || !hasTop(id)) return;
    final q = vm.Quaternion.fromTwoVectors(
        fromUp.normalized(), axis.normalized());
    final rot = vm.Matrix4.compose(vm.Vector3.zero(), q, vm.Vector3.all(1));
    var delta = vm.Matrix4.translation(to)
      ..multiply(rot)
      ..multiply(vm.Matrix4.translation(-from));
    if (fade < 1 && fadeCenter != null) {
      final k = math.max(fade, 0.001);
      delta = vm.Matrix4.translation(fadeCenter)
        ..scaleByDouble(k, k, k, 1)
        ..multiply(vm.Matrix4.translation(-fadeCenter))
        ..multiply(delta);
    }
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

  /// Dónde está ahora la copa de lo de arriba del árbol [id] (centro en
  /// el mundo y radio), o null si ya no tiene hojas.
  ({vm.Vector3 center, double radius})? crown(int id) {
    final c = _cuts[id];
    if (c == null || c.leaves == null) return null;
    final pose = (c.topPose ?? vm.Matrix4.identity()).multiplied(c.frame);
    return (center: pose.transformed3(c.leafCenter), radius: c.leafRadius);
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
    for (final p in [c.aboveWood, c.woodCut, c.leaves]) {
      p?.dispose(root);
    }
    c
      ..aboveWood = null
      ..woodCut = null
      ..leaves = null;
    if (c.below == null && c.stumpCut == null) forget(id);
  }

  /// Quita el tocón (se rompió, rebrotó o se fue lejos).
  void dropStump(int id) {
    final c = _cuts[id];
    if (c == null) return;
    c.below?.dispose(root);
    c.stumpCut?.dispose(root);
    c
      ..below = null
      ..stumpCut = null;
    if (c.aboveWood == null && c.woodCut == null) forget(id);
  }

  /// Deja de dibujar el árbol [id]: vuelve a la escenografía (si sigue en
  /// pie) o a lo que dibuje la fase 3.
  void forget(int id) {
    final c = _cuts.remove(id);
    if (c == null) return;
    for (final p in [c.band, c.below, c.aboveWood, c.leaves, c.stumpCut, c.woodCut]) {
      p?.dispose(root);
    }
    if (c.split != null) revision++;
  }

  Iterable<int> get ids => _cuts.keys;

  void _placeTop(_Cut c) {
    final pose = c.topPose ?? vm.Matrix4.identity();
    final at = pose.multiplied(c.frame);
    c.aboveWood?.place(at);
    c.woodCut?.place(at);
    final leaves = c.leaves;
    if (leaves != null) {
      final lc = c.leafCenter;
      final k = c.leafScale;
      final shrink = vm.Matrix4.translation(lc)
        ..scaleByDouble(k, k, k, 1)
        ..translateByVector3(-lc);
      leaves.place(at..multiply(shrink));
    }
  }
}

/// Lo que arma el isolate del primer golpe: la malla en el marco derecho,
/// su reparto y el centro y radio medio de las hojas.
typedef _Split = ({
  MeshArrays mesh,
  TreeSplit split,
  vm.Vector3 leafCenter,
  double leafRadius,
});

_Split _splitTree(
        ({
          MeshArrays variant,
          vm.Matrix3 linear,
          vm.Matrix3 basis,
          double y,
          double radius,
        }) job) =>
    _splitUpright(TreeCutter.uprightTree(job.variant, job.linear, job.basis),
        job.y, job.radius);

_Split _splitUpright(MeshArrays mesh, double y, double radius) {
  final split = TreeCutter.split(mesh, y, radius);
  final l = split.leaves;
  final center = vm.Vector3.zero();
  for (var i = 0; i < l.vertexCount; i++) {
    center.add(l.position(i));
  }
  if (l.vertexCount > 0) center.scale(1 / l.vertexCount);
  var s = 0.0;
  for (var i = 0; i < l.vertexCount; i++) {
    s += l.position(i).distanceTo(center);
  }
  return (
    mesh: mesh,
    split: split,
    leafCenter: center,
    leafRadius: l.vertexCount == 0 ? 0.0 : s / l.vertexCount,
  );
}

/// Un árbol cortado: su registro, su marco derecho y sus piezas.
class _Cut {
  _Cut._(this.record, this.still, this.frame, this.x, this.z, this.linear,
      this.basis);

  factory _Cut.of(Float32List source) {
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
    return _Cut._(record, still, frame, x, z, lin, basis);
  }

  final Float32List record, still;
  final vm.Matrix4 frame;
  final vm.Vector3 x, z;
  final vm.Matrix3 linear, basis;

  /// Llegan del isolate.
  MeshArrays? mesh;
  TreeSplit? split;

  /// El último golpe pedido (se aplica al llegar el reparto).
  ({vm.Vector3 side, double height, double depth, double radius})? want;

  TreeNotch? notch;
  int notchKey = -1;
  MeshArrays? notched;
  bool felled = false;

  /// De pie: [band] (la franja con la cuña) y las piezas quietas; talado:
  /// tocón = [below] + [stumpCut], arriba = [aboveWood] + [woodCut] y
  /// [leaves].
  CutPiece? band, below, aboveWood, leaves, stumpCut, woodCut;
  vm.Vector3 leafCenter = vm.Vector3.zero();
  double leafRadius = 0;
  double leafScale = 1;
  vm.Matrix4? topPose;
}
