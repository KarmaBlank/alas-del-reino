import 'dart:math' as math;

import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../../app/render_layers.dart';
import '../../mount/data/mesh_arrays.dart';

/// Un nido a dibujar: dónde, qué tan grande y el color del huevo (0xRRGGBB;
/// null si ya no tiene huevo).
typedef NestDraw = ({
  int id,
  vm.Vector3 position,
  vm.Vector3 up,
  double eggHeight,
  int? eggColor,
});

/// Los nidos salvajes y los huevos que se incuban (`criaturas.md` §16.5):
/// dos tandas instanciadas (ramitas y huevo), 2 draws en total sin
/// importar cuántos haya. Entran y salen con fundido de escala (nada
/// aparece de golpe).
class EggNestView {
  EggNestView() {
    _nests = InstancedMesh(geometry: _nestGeo(), material: _mat);
    _eggs = InstancedMesh(geometry: _eggGeo(), material: _mat);
    for (var i = 0; i < maxNests; i++) {
      _nests.addInstance(_zero, color: vm.Vector4(1, 1, 1, 1));
      _eggs.addInstance(_zero, color: vm.Vector4(1, 1, 1, 1));
    }
    for (final (mesh, name) in [(_nests, 'nidos'), (_eggs, 'huevos')]) {
      final node = Node(name: name)
        ..addComponent(InstancedMeshComponent(mesh))
        ..shadowCastingMode = ShadowCastingMode.off
        ..layers = RenderLayers.clouds
        ..visible = false;
      _nodes.add(node);
      root.add(node);
    }
  }

  static const maxNests = 24;
  static const fadeTime = 0.5;
  static final _zero = vm.Matrix4.zero();

  final Node root = Node(name: 'nidos-de-huevos');
  late final InstancedMesh _nests, _eggs;
  final List<Node> _nodes = [];
  final _mat = PhysicallyBasedMaterial()
    ..baseColorFactor = vm.Vector4(1, 1, 1, 1)
    ..vertexColorWeight = 1
    ..roughnessFactor = 0.9;

  /// Por id: la ranura, cuánto se ve (0–1) y lo último que se pidió.
  final Map<int, _Slot> _slots = {};

  int get drawCost => _nodes.where((n) => n.visible).length;

  /// Pone los nidos de [want]; los que faltan se encogen y se van.
  /// Algo se está fundiendo (hay que seguir llamando a [update]).
  bool get busy => _slots.isNotEmpty;

  // Sin basura por cuadro.
  final Set<int> _seen = {};
  final List<int> _gone = [];
  final vm.Matrix4 _m = vm.Matrix4.identity();
  final vm.Vector4 _c = vm.Vector4.zero();
  final vm.Vector3 _p = vm.Vector3.zero();

  void update(double dt, Iterable<NestDraw> want) {
    final seen = _seen..clear();
    for (final w in want) {
      seen.add(w.id);
      var s = _slots[w.id];
      if (s == null) {
        final free = _freeIndex();
        if (free == null) continue;
        s = _slots[w.id] = _Slot(free);
      }
      if (s.settled && !_same(s.draw, w)) s.settled = false;
      s.draw = w;
    }
    final m = _m, c = _c;
    var any = false, anyEgg = false;
    final gone = _gone..clear();
    for (final e in _slots.entries) {
      final s = e.value;
      final target = seen.contains(e.key) ? 1.0 : 0.0;
      // Quieto y entero: no se toca (lo común con nidos cerca).
      if (s.settled && target == 1) {
        any = true;
        anyEgg = anyEgg || s.egg > 0;
        continue;
      }
      s.show = (s.show + (target > s.show ? dt : -dt) / fadeTime).clamp(
        0.0,
        1.0,
      );
      final eggTarget = target > 0 && s.draw.eggColor != null ? 1.0 : 0.0;
      s.egg = (s.egg + (eggTarget > s.egg ? dt : -dt) / fadeTime).clamp(
        0.0,
        1.0,
      );
      if (s.show <= 0) {
        _nests.setInstanceTransform(s.index, _zero);
        _eggs.setInstanceTransform(s.index, _zero);
        gone.add(e.key);
        continue;
      }
      any = true;
      final d = s.draw;
      final h = d.eggHeight;
      _frame(m, d.position, d.up, h * 1.5 * _ease(s.show));
      _nests.setInstanceTransform(s.index, m);
      if (s.egg > 0) {
        _p
          ..setFrom(d.up)
          ..scale(h * 0.25)
          ..add(d.position);
        _frame(m, _p, d.up, h * _ease(s.egg));
        _eggs.setInstanceTransform(s.index, m);
        final col = d.eggColor ?? 0xffffff;
        c.setValues(
          0.25 + 0.75 * ((col >> 16) & 255) / 255,
          0.25 + 0.75 * ((col >> 8) & 255) / 255,
          0.25 + 0.75 * (col & 255) / 255,
          1,
        );
        _eggs.setInstanceColor(s.index, c);
      } else {
        _eggs.setInstanceTransform(s.index, _zero);
      }
      anyEgg = anyEgg || s.egg > 0;
      s.settled = s.show >= 1 && (s.egg >= 1 || (s.egg <= 0 && eggTarget == 0));
    }
    gone.forEach(_slots.remove);
    _nodes[0].visible = any;
    _nodes[1].visible = anyEgg;
  }

  static bool _same(NestDraw a, NestDraw b) =>
      a.eggColor == b.eggColor &&
      a.eggHeight == b.eggHeight &&
      a.position.x == b.position.x &&
      a.position.y == b.position.y &&
      a.position.z == b.position.z;

  int? _freeIndex() {
    final used = {for (final s in _slots.values) s.index};
    for (var i = 0; i < maxNests; i++) {
      if (!used.contains(i)) return i;
    }
    return null;
  }

  static double _ease(double t) => t * t * (3 - 2 * t);

  /// +Y hacia [up], escala [k], en [at].
  static void _frame(vm.Matrix4 m, vm.Vector3 at, vm.Vector3 up, double k) {
    final q = vm.Quaternion.fromTwoVectors(vm.Vector3(0, 1, 0), up);
    m
      ..setFromTranslationRotation(at, q)
      ..scaleByDouble(k, k, k, 1);
  }

  /// Un cuenco de ramitas facetado de radio ~1 y alto 0,35.
  static MeshGeometry _nestGeo() {
    final m = MeshArrays();
    const n = 10;
    final r = math.Random(7);
    vm.Vector3 twig() {
      final g = 0.85 + r.nextDouble() * 0.3;
      return vm.Vector3(0.48 * g, 0.36 * g, 0.22 * g);
    }

    vm.Vector3 at(int k, double radius, double y) {
      final a = k * 2 * math.pi / n;
      return vm.Vector3(math.cos(a) * radius, y, math.sin(a) * radius);
    }

    for (var k = 0; k < n; k++) {
      final j = k + 1;
      final o0 = at(k, 1.0, 0.05), o1 = at(j, 1.0, 0.05);
      final t0 = at(k, 0.85, 0.35), t1 = at(j, 0.85, 0.35);
      final i0 = at(k, 0.5, 0.12), i1 = at(j, 0.5, 0.12);
      final b0 = at(k, 0.0, 0.02);
      // Afuera, borde y adentro.
      m.tri(o0, t1, o1, twig(), twig(), twig());
      m.tri(o0, t0, t1, twig(), twig(), twig());
      m.tri(t0, i1, t1, twig(), twig(), twig());
      m.tri(t0, i0, i1, twig(), twig(), twig());
      m.tri(i0, b0, i1, twig(), twig(), twig());
    }
    return _geo(m);
  }

  /// Un huevo facetado de alto 1 (más ancho abajo), blanco con pintas.
  static MeshGeometry _eggGeo() {
    final m = MeshArrays();
    const rings = 6, seg = 9;
    final r = math.Random(11);
    vm.Vector3 p(int i, int k) {
      final t = i / rings;
      final y = t;
      final w = math.sin(t * math.pi) * (t < 0.5 ? 0.42 : 0.36);
      final a = k * 2 * math.pi / seg;
      return vm.Vector3(math.cos(a) * w, y, math.sin(a) * w);
    }

    vm.Vector3 col() => r.nextDouble() < 0.2
        ? vm.Vector3(0.55, 0.5, 0.45)
        : vm.Vector3(1, 1, 1);
    for (var i = 0; i < rings; i++) {
      for (var k = 0; k < seg; k++) {
        final a = p(i, k), b = p(i, k + 1);
        final c = p(i + 1, k), d = p(i + 1, k + 1);
        final x = col();
        m.tri(a, d, b, x, x, x);
        final y = col();
        m.tri(a, c, d, y, y, y);
      }
    }
    return _geo(m);
  }

  static MeshGeometry _geo(MeshArrays m) => MeshGeometry.fromArrays(
    positions: m.positions,
    normals: m.normals,
    colors: m.colors,
    indices: m.indices,
    bounds: m.bounds,
    retainCpuData: false,
  );

  void dispose() => root.parent?.remove(root);
}

class _Slot {
  _Slot(this.index);
  final int index;
  double show = 0, egg = 0;
  bool settled = false;
  late NestDraw draw;
}
