import 'dart:math' as math;
import 'dart:typed_data';

import 'package:flutter_scene/scene.dart' hide ParticleSystem;
import 'package:vector_math/vector_math.dart' as vm;

import '../../building/data/piece_records.dart';
import '../../energy/presentation/energy_view.dart';
import '../../resources/data/resource_meshes.dart';

/// Dónde está un tramo y su marco: [f] hacia donde lleva, [r] a la derecha,
/// [n] hacia arriba de la banda. [legs]: (a cuánto del comienzo, cuánto baja).
class BeltRun {
  BeltRun(this.p, this.q, this.up)
      : length = p.distanceTo(q),
        f = (q - p)..normalize() {
    r = up.cross(f)..normalize();
    n = f.cross(r);
  }

  final vm.Vector3 p, q, up, f;
  late final vm.Vector3 r, n;
  final double length;
  List<(double, double)> legs = const [];

  vm.Vector3 at(double s, [double over = 0]) => vm.Vector3(
      p.x + f.x * s + n.x * over,
      p.y + f.y * s + n.y * over,
      p.z + f.z * s + n.z * over);
}

/// Las cintas y su carga (`cintas.md` §7), por tandas: una de cajas para
/// bandas, barandas, patas y listones, y una por cosa que viaja.
class BeltsView {
  BeltsView(this.scene) {
    _boxes = _Pool(_unitBox(), _lit);
    _fixed = _Pool(_unitBox(), _lit);
    scene
      ..add(_boxes.node)
      ..add(_fixed.node);
  }

  final Scene scene;
  /// Lo que se mueve (listones y la punta en la mano) y lo quieto.
  late final _Pool _boxes, _fixed;
  final Map<String, _Pool> _cargo = {};
  final Map<String, double> _lift = {};
  int _things = 0;

  static final Material _lit = PhysicallyBasedMaterial()
    ..vertexColorWeight = 1
    ..metallicFactor = 0
    ..roughnessFactor = 0.9;

  static const slatRange = 22.0, cargoRange = 70.0, maxThings = 500;
  static const slatGap = 0.5, itemScale = 2.3;

  static final _cloth = _rgb(0x8c3a34), _gold = _rgb(0xc4934a);
  static final _wood = _rgb(0x8a6440), _dark = _rgb(0x6b4c30);

  static vm.Vector4 _rgb(int c) =>
      vm.Vector4(_lin((c >> 16) & 255), _lin((c >> 8) & 255), _lin(c & 255), 1);

  /// De sRGB a luz lineal: la malla se pinta en lineal.
  static double _lin(int v) => math.pow(v / 255, 2.2).toDouble();

  /// Un cubo de lado 1 al centro, blanco: el color lo pone cada pieza.
  static MeshGeometry _unitBox() {
    final pos = <double>[], nor = <double>[], idx = <int>[];
    for (var axis = 0; axis < 3; axis++) {
      for (final s in const [-1.0, 1.0]) {
        final n = vm.Vector3.zero()..[axis] = s;
        final u = vm.Vector3.zero()..[(axis + 1) % 3] = 1;
        final v = n.cross(u);
        final o = pos.length ~/ 3;
        for (final (a, b) in const [(-1, -1), (1, -1), (1, 1), (-1, 1)]) {
          final p = (n + u * a.toDouble() + v * b.toDouble()) * 0.5;
          pos.addAll([p.x, p.y, p.z]);
          nor.addAll([n.x, n.y, n.z]);
        }
        idx.addAll([o, o + 1, o + 2, o, o + 2, o + 3]);
      }
    }
    return MeshGeometry.fromArrays(
      positions: Float32List.fromList(pos),
      normals: Float32List.fromList(nor),
      colors: Float32List(pos.length ~/ 3 * 4)
        ..fillRange(0, pos.length ~/ 3 * 4, 1),
      indices: Uint16List.fromList(idx),
      retainCpuData: false,
    );
  }

  /// Con [fresh] se rearma también lo quieto ([frame]).
  void begin({required bool fresh}) {
    _things = 0;
    if (fresh) _fixed.used = 0;
    _boxes.used = 0;
    for (final p in _cargo.values) {
      p.used = 0;
    }
  }

  static final _m = vm.Matrix4.identity();

  void _put(_Pool pool, vm.Vector3 at, vm.Vector3 x, vm.Vector3 y,
      vm.Vector3 z, double sx, double sy, double sz, vm.Vector4 color) {
    _m.setValues(x.x * sx, x.y * sx, x.z * sx, 0, y.x * sy, y.y * sy, y.z * sy,
        0, z.x * sz, z.y * sz, z.z * sz, 0, at.x, at.y, at.z, 1);
    pool.put(_m, color);
  }

  static double _smooth(double x) {
    final t = x.clamp(0.0, 1.0);
    return t * t * (3 - 2 * t);
  }

  /// La banda de [run], sus barandas y patas.
  void frame(BeltRun run, vm.Vector3 eye, {bool held = false}) {
    final far = _distance(run, eye);
    if (far > PieceRecords.fadeOutEnd) return;
    final pool = held ? _boxes : _fixed;
    final k = _smooth((PieceRecords.fadeOutEnd - far) /
        (PieceRecords.fadeOutEnd - PieceRecords.fadeOutStart));
    final mid = run.at(run.length / 2), len = run.length;
    void bar(double side, double over, double w, double h, vm.Vector4 c,
            [double more = 0]) =>
        _put(pool, mid + run.r * (side * k) + run.n * over, run.r, run.n,
            run.f, w * k, h * k, len + more, c);
    bar(0, 0, 0.25, 0.012, _cloth);
    for (final s in const [-1.0, 1.0]) {
      if (far < 90) bar(0.105 * s, 0.0065, 0.018, 0.004, _gold);
      bar(0.138 * s, 0.002, 0.026, 0.036, _wood, 0.03);
    }
    for (final (s, drop) in run.legs) {
      final at = run.at(s);
      for (final side in const [-1.0, 1.0]) {
        _put(pool, at + run.r * (0.13 * side * k) - run.up * (drop / 2),
            run.r, run.up, run.r.cross(run.up), 0.028 * k, drop, 0.028 * k,
            _dark);
      }
    }
  }

  /// Los listones de [run], corridos [phase] u.
  void slats(BeltRun run, vm.Vector3 eye, double phase) {
    final show = _smooth((slatRange - _distance(run, eye)) / 6);
    if (show <= 0) return;
    for (var s = phase % slatGap; s < run.length; s += slatGap) {
      // Nacen y mueren en las puntas, donde la banda da la vuelta.
      final edge = _smooth(math.min(s, run.length - s) / 0.1);
      _put(_boxes, run.at(s, 0.009), run.r, run.n, run.f, 0.19,
          0.007 * show * edge, 0.03 * show * edge, _dark);
    }
  }

  static double _distance(BeltRun run, vm.Vector3 eye) {
    final s = (eye - run.p).dot(run.f).clamp(0.0, run.length);
    return run.at(s).distanceTo(eye);
  }

  /// Una cosa que viaja a [s] u del comienzo.
  void ride(BeltRun run, String item, double s, vm.Vector3 eye) {
    final at = run.at(s, 0.012);
    // Sale del cofre creciendo.
    thing(item, at, run.n, run.f, _smooth(0.25 + s / 0.25), eye);
  }

  void thing(String item, vm.Vector3 at, vm.Vector3 up, vm.Vector3 f,
      double k, vm.Vector3 eye) {
    if (_things >= maxThings) return;
    final show = k * _smooth((cargoRange - at.distanceTo(eye)) / 12);
    if (show <= 0.01) return;
    _things++;
    // Lo mismo en el mismo tramo va igual girado: se calcula una vez.
    if (item != _lastItem || !identical(f, _lastF)) {
      _lastItem = item;
      _lastF = f;
      _pool = _cargo[item] ??= () {
        final p = _Pool(EnergyView.soft(ResourceMeshes.item(item)), _lit);
        scene.add(p.node);
        return p;
      }();
      _lifted = _lift[item] ??=
          math.max(0.0, -ResourceMeshes.item(item).bounds.min.y);
      final a = (item.hashCode % 7) * 0.18 - 0.5;
      _z = f * math.cos(a) + up.cross(f) * math.sin(a);
      _x = up.cross(_z);
    }
    final s = itemScale * show;
    at.addScaled(up, _lifted * s);
    _put(_pool!, at, _x, up, _z, s, s, s, _white);
  }

  String? _lastItem;
  vm.Vector3? _lastF;
  _Pool? _pool;
  double _lifted = 0;
  vm.Vector3 _x = vm.Vector3.zero(), _z = vm.Vector3.zero();

  static final _white = vm.Vector4(1, 1, 1, 1);

  void end() {
    _boxes.finish();
    _fixed.finish();
    for (final p in _cargo.values) {
      p.finish();
    }
  }

  void dispose() {
    scene
      ..remove(_boxes.node)
      ..remove(_fixed.node);
    for (final p in _cargo.values) {
      scene.remove(p.node);
    }
  }

  /// Lo que se dibuja, para las pruebas.
  int get things => _things;
  int get boxes => _boxes.used + _fixed.used;
}

/// Una tanda de la misma malla. Lo que no cambió no se vuelve a subir.
class _Pool {
  _Pool(MeshGeometry geo, Material mat)
      : mesh = InstancedMesh(geometry: geo, material: mat) {
    node = Node(name: 'cintas')
      ..addComponent(InstancedMeshComponent(mesh))
      ..shadowCastingMode = ShadowCastingMode.on
      ..visible = false;
  }

  final InstancedMesh mesh;
  late final Node node;
  int used = 0, _count = 0;
  final List<vm.Vector4> _colors = [];
  Float32List _last = Float32List(16 * 64);

  void put(vm.Matrix4 m, vm.Vector4 color) {
    final i = used++, o = i * 16, src = m.storage;
    if (i >= _count) {
      if (_last.length < o + 16) {
        _last = Float32List(_last.length * 2)..setRange(0, _last.length, _last);
      }
      _last.setRange(o, o + 16, src);
      mesh.addInstance(m, color: color);
      _colors.add(color);
      _count++;
      return;
    }
    for (var j = 0; j < 16; j++) {
      if (_last[o + j] == src[j]) continue;
      _last.setRange(o, o + 16, src);
      mesh.setInstanceTransform(i, m);
      break;
    }
    if (!identical(_colors[i], color)) {
      _colors[i] = color;
      mesh.setInstanceColor(i, color);
    }
  }

  void finish() {
    while (_count > used) {
      _colors.removeLast();
      mesh.removeInstanceAt(--_count);
    }
    node.visible = _count > 0;
  }
}
