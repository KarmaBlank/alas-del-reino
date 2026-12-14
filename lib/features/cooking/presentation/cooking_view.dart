// Lo que se ve de la cocina en la fogata (`pesca_y_cocina.md` §6.3, §6.4):
// la brocheta en su horquilla y la olla en su trípode.

import 'dart:math' as math;

import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../mount/data/mesh_arrays.dart';
import '../domain/skewer.dart';
import '../domain/stew_pot.dart';

MeshGeometry _geo(MeshArrays m) => MeshGeometry.fromArrays(
      positions: m.positions,
      normals: m.normals,
      colors: m.colors,
      indices: m.indices,
      bounds: m.bounds,
      retainCpuData: false,
    );

PhysicallyBasedMaterial _mat(double r, double g, double b,
        {double rough = 0.85, double metal = 0}) =>
    PhysicallyBasedMaterial()
      ..baseColorFactor = vm.Vector4(r, g, b, 1)
      ..roughnessFactor = rough
      ..metallicFactor = metal;

final vm.Vector3 _white = vm.Vector3(1, 1, 1);

/// Un palo de [a] a [b] de radio [r] (prisma de [n] caras).
void _stick(MeshArrays m, vm.Vector3 a, vm.Vector3 b, double r,
    {int n = 5, vm.Vector3? color}) {
  final c = color ?? _white;
  final axis = (b - a)..normalize();
  final ref = axis.y.abs() < 0.9 ? vm.Vector3(0, 1, 0) : vm.Vector3(1, 0, 0);
  final u = axis.cross(ref)..normalize();
  final v = axis.cross(u)..normalize();
  for (var k = 0; k < n; k++) {
    final a0 = k * 2 * math.pi / n, a1 = (k + 1) * 2 * math.pi / n;
    final o0 = u * (math.cos(a0) * r) + v * (math.sin(a0) * r);
    final o1 = u * (math.cos(a1) * r) + v * (math.sin(a1) * r);
    m.tri2(a + o0, b + o0, b + o1, c, c, c);
    m.tri2(a + o0, b + o1, a + o1, c, c, c);
  }
}

/// La brocheta: horquillas, palo y la pieza en [Skewer.sides] gajos
/// (cada uno con su material: su color es su punto).
class SkewerView {
  SkewerView({required this.fish, this.rawColor}) {
    final wood = _mat(0.52, 0.36, 0.22);
    final frame = MeshArrays();
    // Dos horquillas a los lados del fuego y el palo que cruza.
    for (final s in [-1.0, 1.0]) {
      final x = s * span;
      _stick(frame, vm.Vector3(x, 0, 0), vm.Vector3(x, height + 0.006, 0),
          0.0028);
      _stick(frame, vm.Vector3(x, height - 0.004, 0),
          vm.Vector3(x + s * 0.004, height + 0.012, 0.006), 0.0018);
      _stick(frame, vm.Vector3(x, height - 0.004, 0),
          vm.Vector3(x + s * 0.004, height + 0.012, -0.006), 0.0018);
    }
    root.add(Node(name: 'horquillas', mesh: Mesh(_geo(frame), wood))
      ..shadowCastingMode = ShadowCastingMode.off);
    spit.position = vm.Vector3(0, height, 0);
    root.add(spit);
    final rod = MeshArrays();
    _stick(rod, vm.Vector3(-span - 0.01, 0, 0), vm.Vector3(span + 0.012, 0, 0),
        0.0016);
    // La manija para girarlo.
    _stick(rod, vm.Vector3(span + 0.012, 0, 0),
        vm.Vector3(span + 0.012, -0.012, 0), 0.0014);
    spit.add(Node(name: 'palo', mesh: Mesh(_geo(rod), wood))
      ..shadowCastingMode = ShadowCastingMode.off);
    for (var i = 0; i < Skewer.sides; i++) {
      final mat = _mat(0.8, 0.5, 0.5, rough: 0.7);
      _sideMats.add(mat);
      spit.add(Node(name: 'gajo$i', mesh: Mesh(_geo(_wedge(i)), mat))
        ..shadowCastingMode = ShadowCastingMode.off);
    }
    if (fish) {
      // La cola del pez (toma el color de la cara de abajo).
      final tail = MeshArrays();
      final t0 = vm.Vector3(-length / 2 - 0.001, 0, 0);
      tail.tri2(t0, vm.Vector3(-length / 2 - 0.012, 0.008, 0),
          vm.Vector3(-length / 2 - 0.012, -0.008, 0), _white, _white, _white);
      spit.add(Node(name: 'cola', mesh: Mesh(_geo(tail), _tailMat))
        ..shadowCastingMode = ShadowCastingMode.off);
    }
  }

  final bool fish;

  /// Color crudo de un cultivo (papa, calabaza, masa); null: carne o pez.
  final int? rawColor;
  final Node root = Node(name: 'brocheta');
  final Node spit = Node(name: 'giro');
  final List<PhysicallyBasedMaterial> _sideMats = [];
  late final PhysicallyBasedMaterial _tailMat = _mat(0.6, 0.6, 0.62);

  /// Altura del palo sobre la fogata y medio largo del palo (u).
  static const height = 0.07, span = 0.05;

  /// Largo y radio de la pieza.
  double get length => fish ? 0.05 : 0.04;
  double get radius => fish ? 0.011 : 0.012;

  /// El gajo [i]: su centro mira a −Y girado i·(2π/caras) en X.
  MeshArrays _wedge(int i) {
    final m = MeshArrays();
    const slices = 6, sub = 2;
    final step = 2 * math.pi / Skewer.sides;
    final a0 = i * step - step / 2;
    double r(double x) {
      final t = (2 * x / length).clamp(-1.0, 1.0);
      var k = math.sqrt(math.max(0, 1 - t * t));
      // El pez se afina hacia la cola (−X); la carne, trozos parejos.
      if (fish) k *= 0.75 + 0.25 * (t + 1) / 2;
      return radius * (0.25 + 0.75 * k);
    }

    vm.Vector3 at(double x, double a) =>
        vm.Vector3(x, -r(x) * math.cos(a), -r(x) * math.sin(a));
    for (var s = 0; s < slices; s++) {
      final x0 = -length / 2 + length * s / slices;
      final x1 = -length / 2 + length * (s + 1) / slices;
      for (var j = 0; j < sub; j++) {
        final b0 = a0 + step * j / sub, b1 = a0 + step * (j + 1) / sub;
        m.tri2(at(x0, b0), at(x1, b0), at(x1, b1), _white, _white, _white);
        m.tri2(at(x0, b0), at(x1, b1), at(x0, b1), _white, _white, _white);
      }
    }
    return m;
  }

  /// Pone el giro y el color de cada gajo según [s].
  void update(Skewer s) {
    spit.rotation = vm.Quaternion.axisAngle(vm.Vector3(1, 0, 0), s.angle);
    for (var i = 0; i < Skewer.sides; i++) {
      final (r, g, b) =
          Skewer.colorOf(s.cook[i], fish: fish, rawColor: rawColor);
      _sideMats[i].baseColorFactor = vm.Vector4(r, g, b, 1);
    }
    if (fish) {
      final (r, g, b) = Skewer.colorOf(s.least, fish: true);
      _tailMat.baseColorFactor = vm.Vector4(r * 0.9, g * 0.9, b * 0.9, 1);
    }
  }

  /// Dónde gotea (en el marco de la fogata): bajo la pieza.
  vm.Vector3 dripPoint(double along) =>
      vm.Vector3(along * length * 0.4, height - radius, 0);
}

/// La olla: trípode, olla de hierro, caldo, trozos que flotan y la
/// cuchara que da vueltas.
class PotView {
  PotView() {
    final wood = _mat(0.5, 0.34, 0.2);
    final tri = MeshArrays();
    final apex = vm.Vector3(0, 0.13, 0);
    for (var k = 0; k < 3; k++) {
      final a = k * 2 * math.pi / 3 + 0.3;
      _stick(tri, vm.Vector3(math.cos(a) * 0.075, 0, math.sin(a) * 0.075),
          apex, 0.0026);
    }
    // El colgador.
    _stick(tri, apex, vm.Vector3(0, potBottom + potHeight + 0.012, 0), 0.0012,
        n: 4, color: vm.Vector3(0.25, 0.25, 0.27));
    root.add(Node(name: 'tripode', mesh: Mesh(_geo(tri), wood))
      ..shadowCastingMode = ShadowCastingMode.off);
    root.add(Node(name: 'olla', mesh: Mesh(_geo(_pot()), _iron))
      ..shadowCastingMode = ShadowCastingMode.off);
    final soup = MeshArrays();
    const n = 12;
    final c = vm.Vector3(0, 0, 0);
    for (var k = 0; k < n; k++) {
      final a0 = k * 2 * math.pi / n, a1 = (k + 1) * 2 * math.pi / n;
      soup.tri(
          c,
          vm.Vector3(math.cos(a1), 0, math.sin(a1)) * (potRadius * 0.92),
          vm.Vector3(math.cos(a0), 0, math.sin(a0)) * (potRadius * 0.92),
          _white,
          _white,
          _white);
    }
    _soup = Node(name: 'caldo', mesh: Mesh(_geo(soup), _soupMat))
      ..shadowCastingMode = ShadowCastingMode.off
      ..visible = false;
    root.add(_soup);
    final bit = MeshArrays();
    const h = 0.0035;
    final corners = [
      vm.Vector3(h, 0, 0), vm.Vector3(-h, 0, 0), vm.Vector3(0, h, 0),
      vm.Vector3(0, -h, 0), vm.Vector3(0, 0, h), vm.Vector3(0, 0, -h),
    ];
    for (final (a, b, d) in [
      (0, 2, 4), (2, 1, 4), (1, 3, 4), (3, 0, 4),
      (2, 0, 5), (1, 2, 5), (3, 1, 5), (0, 3, 5),
    ]) {
      bit.tri(corners[a], corners[b], corners[d], _white, _white, _white);
    }
    final bitGeo = _geo(bit);
    for (var i = 0; i < StewPot.maxItems; i++) {
      final m = _mat(1, 1, 1, rough: 0.6);
      _bitMats.add(m);
      final node = Node(name: 'trozo$i', mesh: Mesh(bitGeo, m))
        ..shadowCastingMode = ShadowCastingMode.off
        ..visible = false;
      _bits.add(node);
      root.add(node);
    }
    final spoon = MeshArrays();
    _stick(spoon, vm.Vector3(0, 0, 0), vm.Vector3(0.006, 0.05, 0), 0.0014);
    _stick(spoon, vm.Vector3(-0.003, -0.002, 0), vm.Vector3(0.003, 0.002, 0),
        0.0032,
        n: 6);
    _spoon.add(Node(name: 'cuchara-palo', mesh: Mesh(_geo(spoon), wood))
      ..shadowCastingMode = ShadowCastingMode.off);
    root.add(_spoon);
  }

  final Node root = Node(name: 'olla-fogata');
  late final Node _soup;
  final Node _spoon = Node(name: 'cuchara');
  final List<Node> _bits = [];
  final List<PhysicallyBasedMaterial> _bitMats = [];
  final PhysicallyBasedMaterial _iron =
      _mat(0.4, 0.38, 0.36, rough: 0.9);
  final PhysicallyBasedMaterial _soupMat = _mat(0.5, 0.6, 0.66, rough: 0.25);
  double _spoonShown = 0;

  static const potBottom = 0.035, potHeight = 0.03, potRadius = 0.03;

  /// La superficie del caldo (en el marco de la fogata).
  static vm.Vector3 get surface =>
      vm.Vector3(0, potBottom + potHeight * 0.8, 0);

  static MeshArrays _pot() {
    final m = MeshArrays();
    const n = 12;
    for (var k = 0; k < n; k++) {
      final a0 = k * 2 * math.pi / n, a1 = (k + 1) * 2 * math.pi / n;
      // Panza: más ancha al medio.
      vm.Vector3 ring(double a, double y, double r) =>
          vm.Vector3(math.cos(a) * r, y, math.sin(a) * r);
      const y0 = potBottom, y1 = potBottom + potHeight * 0.5;
      const y2 = potBottom + potHeight;
      const r0 = potRadius * 0.75, r1 = potRadius * 1.08, r2 = potRadius;
      m.tri2(ring(a0, y0, r0), ring(a1, y0, r0), ring(a1, y1, r1), _white,
          _white, _white);
      m.tri2(ring(a0, y0, r0), ring(a1, y1, r1), ring(a0, y1, r1), _white,
          _white, _white);
      m.tri2(ring(a0, y1, r1), ring(a1, y1, r1), ring(a1, y2, r2), _white,
          _white, _white);
      m.tri2(ring(a0, y1, r1), ring(a1, y2, r2), ring(a0, y2, r2), _white,
          _white, _white);
      // Fondo.
      m.tri2(vm.Vector3(0, y0, 0), ring(a1, y0, r0), ring(a0, y0, r0), _white,
          _white, _white);
    }
    return m;
  }

  /// Color de cada ingrediente flotando (RGB).
  static vm.Vector3 colorOf(String item) => switch (item) {
        'hoja' => vm.Vector3(0.3, 0.55, 0.2),
        'carne' => vm.Vector3(0.62, 0.28, 0.24),
        'baya' => vm.Vector3(0.45, 0.16, 0.42),
        'hueso' => vm.Vector3(0.92, 0.9, 0.82),
        'huevo' => vm.Vector3(0.96, 0.86, 0.5),
        _ => vm.Vector3(0.7, 0.72, 0.76), // pez
      };

  void update(StewPot p, double time) {
    final has = !p.isEmpty;
    _soup
      ..visible = true
      ..position = surface;
    final (r, g, b) = p.color;
    _soupMat.baseColorFactor = vm.Vector4(r, g, b, 1);
    // Los trozos dan vueltas con la cuchara y se mueven con el hervor.
    _spoonShown += (p.spoon - _spoonShown) * 0.25;
    for (var i = 0; i < _bits.length; i++) {
      final n = _bits[i];
      if (i >= p.added.length) {
        n.visible = false;
        continue;
      }
      final a = _spoonShown * 0.7 + i * 2.4;
      final rr = potRadius * (0.25 + 0.5 * ((i * 0.37) % 1));
      final bob = math.sin(time * 3 + i) * 0.0015 * p.steam;
      final c = colorOf(p.added[i]);
      final k = 1 - 0.35 * (p.cook / StewPot.readyAt).clamp(0.0, 1.0);
      _bitMats[i].baseColorFactor = vm.Vector4(c.x * k, c.y * k, c.z * k, 1);
      n
        ..visible = true
        ..position = surface + vm.Vector3(math.cos(a) * rr, bob, math.sin(a) * rr)
        ..rotation = vm.Quaternion.axisAngle(vm.Vector3(0, 1, 0), a + i);
    }
    _spoon
      ..visible = has
      ..position = surface +
          vm.Vector3(math.cos(_spoonShown) * potRadius * 0.45, -0.004,
              math.sin(_spoonShown) * potRadius * 0.45)
      ..rotation = vm.Quaternion.axisAngle(vm.Vector3(0, 1, 0), -_spoonShown);
  }
}
