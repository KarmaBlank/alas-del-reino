import 'dart:math' as math;
import 'dart:typed_data';

import 'package:flutter_scene/gpu.dart' as gpu;
import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../../app/render_layers.dart';
import '../../mount/data/mesh_arrays.dart';
import '../data/colossus_mesh.dart';

/// La tortuga colosal dibujada (`colosales.md` §7.2): dos mallas con
/// *skinning* sobre las mismas 12 articulaciones (cerca, con sombra;
/// lejos, liviana y sin sombra) que se funden por distancia, y una tanda
/// instanciada de polvo. ≤ 4 llamadas de dibujo; casi siempre 1.
class ColossusView {
  ColossusView(this.data, {bool skyShadow = false}) {
    final skin = Skin();
    for (var j = 0; j < data.rest.length ~/ 12; j++) {
      final node = Node(name: 'colosal-j$j');
      final rest = vm.Matrix4.zero();
      _matrix(data.rest, j, rest);
      node.localTransform = rest.clone();
      skin.joints.add(node);
      skin.inverseBindMatrices.add(vm.Matrix4.inverted(rest));
      _joints.add(node);
      root.add(node);
    }
    _near = _mesh(data.near, data.nearIdx, _nearMat, skin, shadow: true);
    _far = _mesh(data.far, data.farIdx, _farMat, skin, shadow: false);
    _dust = InstancedMesh(geometry: _puff(), material: _dustMat);
    for (var i = 0; i < _maxPuffs; i++) {
      _dust.addInstance(_zero, color: vm.Vector4.zero());
      _puffs.add(_Puff());
    }
    _dustNode = Node(name: 'colosal-polvo')
      ..addComponent(InstancedMeshComponent(_dust))
      ..shadowCastingMode = ShadowCastingMode.off
      ..layers = RenderLayers.clouds
      ..visible = false;
    root.add(_dustNode);
    if (skyShadow) {
      _shadowNode = Node(name: 'colosal-sombra')
        ..shadowCastingMode = ShadowCastingMode.off
        ..layers = RenderLayers.clouds
        ..visible = false;
      root.add(_shadowNode!);
    }
  }

  /// La sombra del de cielo (`colosales.md` §12.3): una mancha oscura y
  /// suave, grande, pegada al terreno (1 dibujo).
  Node? _shadowNode;
  final _shadowMat = UnlitMaterial()
    ..alphaMode = AlphaMode.blend
    ..baseColorFactor = vm.Vector4(0.04, 0.06, 0.14, _shadowAlpha);

  /// Opacidad de cada uno de los 3 discos (el centro suma ~0,5).
  static const _shadowAlpha = 0.2;

  /// Rayos y anillos de la malla de la sombra, y cada cuánto se vuelve a
  /// pegar al terreno (s).
  static const _spokes = 16, _rings = 4, _redrape = 2.0;
  double _drapeAge = _redrape;

  /// Pone la sombra bajo [at] (dirección del centro del cuerpo), de
  /// [radius] u, alargada por el rumbo [forward]; pegada al terreno que da
  /// [surface] (radio en una dirección). Se funde con la distancia de
  /// [camera] como el cuerpo.
  void shadow(
    double dt,
    vm.Vector3 at,
    vm.Vector3 forward,
    double radius,
    vm.Vector3 camera,
    double Function(vm.Vector3 dir) surface,
  ) {
    final node = _shadowNode;
    if (node == null) return;
    final up = at.normalized();
    final anchor = up * surface(up);
    final d = camera.distanceTo(anchor);
    final a = 1 - ((d - farIn) / (farOut - farIn)).clamp(0.0, 1.0);
    node.visible = a > 0.002;
    if (!node.visible) {
      _drapeAge = _redrape;
      return;
    }
    _shadowMat.baseColorFactor = vm.Vector4(
      0.04,
      0.06,
      0.14,
      _shadowAlpha * a,
    );
    final f = (forward - up * forward.dot(up))..normalize();
    final r = up.cross(f)..normalize();
    // Se vuelve a pegar al terreno cada tanto (~65 muestras): entre medio
    // la malla va con el cuerpo.
    _drapeAge += dt;
    if (_drapeAge >= _redrape) {
      _drapeAge = 0;
      node.mesh = Mesh(_drape(anchor, up, r, f, radius, surface), _shadowMat);
    }
    node.localTransform = vm.Matrix4.columns(
      vm.Vector4(r.x, r.y, r.z, 0),
      vm.Vector4(up.x, up.y, up.z, 0),
      vm.Vector4(f.x, f.y, f.z, 0),
      vm.Vector4(anchor.x, anchor.y, anchor.z, 1),
    );
  }

  /// Tres discos (radio 1, 0,75 y 0,5 de [radius], más largos por [f])
  /// en una malla, con cada punto a 6 u sobre el terreno, en el marco
  /// ([r], [up], [f]) con origen en [anchor].
  static MeshGeometry _drape(
    vm.Vector3 anchor,
    vm.Vector3 up,
    vm.Vector3 r,
    vm.Vector3 f,
    double radius,
    double Function(vm.Vector3 dir) surface,
  ) {
    // Alturas en una grilla polar: el centro y [_rings] anillos.
    final pts = <List<vm.Vector3>>[];
    for (var k = 0; k <= _rings; k++) {
      final row = <vm.Vector3>[];
      for (var s = 0; s < (k == 0 ? 1 : _spokes); s++) {
        final ang = s / _spokes * 2 * math.pi;
        final x = math.cos(ang) * radius * k / _rings;
        final z = math.sin(ang) * radius * 1.25 * k / _rings;
        final dir = (anchor + r * x + f * z)..normalize();
        final w = dir * (surface(dir) + 6) - anchor;
        row.add(vm.Vector3(w.dot(r), w.dot(up), w.dot(f)));
      }
      pts.add(row);
    }
    final m = MeshArrays();
    final c = vm.Vector3(1, 1, 1);
    // Cada disco usa los anillos hasta el suyo (4, 3 y 2 de 4).
    for (final last in const [4, 3, 2]) {
      for (var k = 0; k < last; k++) {
        for (var s = 0; s < _spokes; s++) {
          final s1 = (s + 1) % _spokes;
          final b0 = pts[k + 1][s], b1 = pts[k + 1][s1];
          if (k == 0) {
            m.tri(pts[0][0], b1, b0, c, c, c);
          } else {
            final a0 = pts[k][s], a1 = pts[k][s1];
            m.tri(a0, a1, b0, c, c, c);
            m.tri(a1, b1, b0, c, c, c);
          }
        }
      }
    }
    return MeshGeometry.fromArrays(
      positions: m.positions,
      normals: m.normals,
      colors: m.colors,
      indices: m.indices,
      bounds: m.bounds,
      retainCpuData: false,
    );
  }

  /// Distancias del fundido (§7.2): cerca ↔ lejos, y lejos ↔ nada (antes
  /// del plano lejano de la cámara, 4000 u).
  static const nearIn = 1000.0, nearOut = 1200.0;
  static const farIn = 3500.0, farOut = 3800.0;

  /// El polvo solo si la pisada está a menos de esto.
  static const dustReach = 1500.0;

  static const _maxPuffs = 64;
  static final _zero = vm.Matrix4.zero();

  final ColossusMeshData data;
  final Node root = Node(name: 'colosal');
  final List<Node> _joints = [];
  late final Node _near, _far, _dustNode;
  late final InstancedMesh _dust;
  final List<_Puff> _puffs = [];
  int _nextPuff = 0;
  final math.Random _rng = math.Random(18);

  final _nearMat = _skinMaterial();
  final _farMat = _skinMaterial();
  final _dustMat = UnlitMaterial()
    ..alphaMode = AlphaMode.blend
    ..baseColorFactor = vm.Vector4(1, 1, 1, 1);

  /// Cuántas llamadas de dibujo cuesta ahora (sin contar la sombra).
  int get drawCost =>
      (_near.visible ? 1 : 0) +
      (_far.visible ? 1 : 0) +
      (_dustNode.visible ? 1 : 0) +
      ((_shadowNode?.visible ?? false) ? 1 : 0);

  static PhysicallyBasedMaterial _skinMaterial() => PhysicallyBasedMaterial()
    ..baseColorFactor = vm.Vector4(1, 1, 1, 1)
    ..vertexColorWeight = 1
    ..emissiveFactor = vm.Vector4(0.03, 0.028, 0.025, 1)
    ..roughnessFactor = 0.9;

  Node _mesh(
    Float32List verts,
    TypedData idx,
    PhysicallyBasedMaterial material,
    Skin skin, {
    required bool shadow,
  }) {
    final geometry = SkinnedGeometry()
      ..uploadVertexData(
        verts,
        verts.length ~/ 26,
        idx,
        indexType: idx is Uint16List
            ? gpu.IndexType.int16
            : gpu.IndexType.int32,
      );
    final node = Node(mesh: Mesh(geometry, material))
      ..skin = skin
      ..shadowCastingMode = shadow
          ? ShadowCastingMode.on
          : ShadowCastingMode.off
      // Fuera del reflejo del agua, como las criaturas.
      ..layers = RenderLayers.clouds
      ..visible = false;
    root.add(node);
    return node;
  }

  /// Una bola facetada de radio 1 (cada bocanada de polvo).
  static MeshGeometry _puff() {
    final m = MeshArrays();
    final w = vm.Vector3(1, 1, 1);
    const n = 6;
    final top = vm.Vector3(0, 1, 0), bot = vm.Vector3(0, -0.6, 0);
    final ring = [
      for (var k = 0; k < n; k++)
        vm.Vector3(
          math.cos(k * 2 * math.pi / n),
          0.15,
          math.sin(k * 2 * math.pi / n),
        ),
    ];
    for (var k = 0; k < n; k++) {
      final a = ring[k], b = ring[(k + 1) % n];
      m.tri(top, b, a, w, w, w);
      m.tri(bot, a, b, w, w, w);
    }
    return MeshGeometry.fromArrays(
      positions: m.positions,
      normals: m.normals,
      colors: m.colors,
      indices: m.indices,
      bounds: m.bounds,
      retainCpuData: false,
    );
  }

  /// Pone el cuerpo en [frames] y funde por la distancia de [camera] a
  /// [center].
  void update(
    double dt,
    Float64List frames,
    vm.Vector3 center,
    vm.Vector3 camera,
  ) {
    final d = camera.distanceTo(center);
    // Cruce sin transparencia: primero aparece el lejano sobre el cercano
    // (que sigue opaco) y después se va el cercano (con el lejano ya
    // opaco). Antes los dos quedaban a medias y el cuerpo se veía como un
    // fantasma (prueba 2026-12-08: la Manta desde el suelo).
    final t = ((d - nearIn) / (nearOut - nearIn)).clamp(0.0, 1.0);
    final out = 1 - ((d - farIn) / (farOut - farIn)).clamp(0.0, 1.0);
    final near = t < 0.5 ? 1.0 : 2 - 2 * t;
    final far = (t < 0.5 ? 2 * t : 1.0) * out;
    _fade(_near, _nearMat, near);
    _fade(_far, _farMat, far);
    if (near > 0 || far > 0) {
      for (var j = 0; j < _joints.length; j++) {
        final node = _joints[j];
        final m = node.localTransform;
        _matrix(frames, j, m);
        node.localTransform = m;
      }
    }
    _stepDust(dt);
  }

  static void _fade(Node node, PhysicallyBasedMaterial m, double a) {
    node.visible = a > 0.002;
    if (!node.visible) return;
    final mode = a >= 0.998 ? AlphaMode.opaque : AlphaMode.blend;
    if (m.alphaMode != mode) m.alphaMode = mode;
    final c = m.baseColorFactor;
    final alpha = a >= 0.998 ? 1.0 : a;
    if ((c.w - alpha).abs() > 1e-3) {
      m.baseColorFactor = vm.Vector4(1, 1, 1, alpha);
    }
  }

  // ── Polvo ────────────────────────────────────────────────────────────

  /// Una nube de polvo en la pisada [at] (§7.2): bolas que crecen, suben
  /// y se desvanecen en ~4 s.
  void footfall(vm.Vector3 at) {
    final up = at.normalized();
    var t = up.cross(vm.Vector3(0, 1, 0));
    if (t.length2 < 1e-6) t = up.cross(vm.Vector3(1, 0, 0));
    t.normalize();
    final b = up.cross(t)..normalize();
    for (var k = 0; k < 14; k++) {
      final p = _puffs[_nextPuff];
      _nextPuff = (_nextPuff + 1) % _maxPuffs;
      final a = _rng.nextDouble() * 2 * math.pi;
      final out = t * math.cos(a) + b * math.sin(a);
      p
        ..alive = true
        ..age = 0
        ..life = 3 + _rng.nextDouble() * 2
        ..size = 8 + _rng.nextDouble() * 8;
      p.pos
        ..setFrom(at)
        ..addScaled(out, 22 + _rng.nextDouble() * 14)
        ..addScaled(up, 3);
      p.vel
        ..setFrom(out * (6 + _rng.nextDouble() * 8))
        ..addScaled(up, 2 + _rng.nextDouble() * 3);
      final g = 0.62 + _rng.nextDouble() * 0.1;
      // Suave: con 0,55 y bolas de hasta 50 u, de cerca hacía una pared
      // gris semitransparente junto al cuerpo (pedido 2026-12-08).
      p.color.setValues(g + 0.08, g, g - 0.12, 0.32);
    }
  }

  final vm.Matrix4 _m = vm.Matrix4.identity();
  final vm.Vector4 _c = vm.Vector4.zero();

  void _stepDust(double dt) {
    var any = false;
    for (var i = 0; i < _puffs.length; i++) {
      final p = _puffs[i];
      if (!p.alive) continue;
      p.age += dt;
      if (p.age >= p.life) {
        p.alive = false;
        _dust.setInstanceTransform(i, _zero);
        continue;
      }
      any = true;
      // Frena (arrastre del aire) y sube despacio.
      p.vel.scale(math.exp(-1.2 * dt));
      p.pos.addScaled(p.vel, dt);
      final t = p.age / p.life;
      final fade = math.min(1.0, math.min(t * 5, (1 - t) * 1.6));
      final s = p.size * (1 + 1.4 * t);
      _m
        ..setIdentity()
        ..setTranslation(p.pos)
        ..scaleByDouble(s, s * 0.8, s, 1);
      _dust.setInstanceTransform(i, _m);
      _c.setValues(p.color.x, p.color.y, p.color.z, p.color.w * fade);
      _dust.setInstanceColor(i, _c);
    }
    _dustNode.visible = any;
  }

  static void _matrix(Float64List f, int j, vm.Matrix4 m) {
    final o = j * 12;
    final s = m.storage;
    s[0] = f[o + 3];
    s[1] = f[o + 4];
    s[2] = f[o + 5];
    s[3] = 0;
    s[4] = f[o + 6];
    s[5] = f[o + 7];
    s[6] = f[o + 8];
    s[7] = 0;
    s[8] = f[o + 9];
    s[9] = f[o + 10];
    s[10] = f[o + 11];
    s[11] = 0;
    s[12] = f[o];
    s[13] = f[o + 1];
    s[14] = f[o + 2];
    s[15] = 1;
  }

  void dispose() => root.parent?.remove(root);
}

class _Puff {
  final vm.Vector3 pos = vm.Vector3.zero(), vel = vm.Vector3.zero();
  final vm.Vector4 color = vm.Vector4.zero();
  double age = 0, life = 0, size = 0;
  bool alive = false;
}
