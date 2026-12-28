import 'dart:math' as math;
import 'dart:typed_data';

import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../../app/render_layers.dart';
import '../../mount/data/mesh_arrays.dart';
import '../data/part_mesh.dart';
import '../domain/animal_rig.dart';

/// Todo lo de la fase 8 queda fuera del reflejo del agua (presupuesto):
/// la capa que el reflejo ya excluye.
const _noReflection = RenderLayers.clouds;

MeshGeometry _geo(MeshArrays m) => MeshGeometry.fromArrays(
      positions: m.positions,
      normals: m.normals,
      colors: m.colors,
      indices: m.indices,
      bounds: m.bounds,
      retainCpuData: false,
    );

/// Una tanda de piezas que se rellena cada cuadro (`pesca_y_cocina.md`
/// §10): 1 draw sin importar cuántas piezas. Sin piezas, se esconde.
/// Sin `Matrix4` nuevas por cuadro: una matriz de trabajo que el motor
/// copia.
class PartBatch {
  PartBatch(MeshGeometry geo, Material mat, {required bool shadow})
      : mesh = InstancedMesh(geometry: geo, material: mat) {
    node = Node(name: 'fase8')
      ..addComponent(InstancedMeshComponent(mesh))
      ..shadowCastingMode =
          shadow ? ShadowCastingMode.on : ShadowCastingMode.off
      ..layers = _noReflection
      ..visible = false;
  }

  final InstancedMesh mesh;
  late final Node node;
  int _count = 0, _used = 0;
  final List<int> _colorKey = [];

  /// La última matriz de cada pieza (16 por pieza): si no cambió no se
  /// toca, y si no cambia ninguna el motor no re-empaca la tanda ni
  /// recalcula su caja (rendimiento, 2026-12-14: ~9 % del hilo volando).
  Float32List _last = Float32List(0);
  final vm.Matrix4 _m = vm.Matrix4.identity();
  final vm.Vector4 _c = vm.Vector4.zero();

  /// Empieza un cuadro.
  void begin() => _used = 0;

  /// Agrega una pieza con la matriz armada en [matrix] y color [rgb]
  /// (hex) × [shade].
  void _put(vm.Matrix4 matrix, int rgb, double shade) {
    final i = _used++;
    final key = rgb ^ ((shade * 255).round() << 24);
    final src = matrix.storage;
    if (i >= _count) {
      _rgb(rgb, shade);
      mesh.addInstance(matrix, color: _c);
      _count++;
      _colorKey.add(key);
      if (_last.length < _count * 16) {
        final grown = Float32List(math.max(64, _count * 32))
          ..setRange(0, _last.length, _last);
        _last = grown;
      }
      _last.setRange(i * 16, i * 16 + 16, src);
      return;
    }
    final o = i * 16;
    var same = true;
    for (var j = 0; j < 16; j++) {
      if (_last[o + j] != src[j]) {
        same = false;
        break;
      }
    }
    if (!same) {
      _last.setRange(o, o + 16, src);
      mesh.setInstanceTransform(i, matrix);
    }
    if (_colorKey[i] != key) {
      _colorKey[i] = key;
      _rgb(rgb, shade);
      mesh.setInstanceColor(i, _c);
    }
  }

  void _rgb(int rgb, double shade) => _c.setValues(
      ((rgb >> 16) & 255) / 255 * shade,
      ((rgb >> 8) & 255) / 255 * shade,
      (rgb & 255) / 255 * shade,
      1);

  /// Termina el cuadro: quita las que sobran (desde el final).
  void end() {
    while (_count > _used) {
      _count--;
      _colorKey.removeLast();
      mesh.removeInstanceAt(_count);
    }
    node.visible = _count > 0;
  }

  /// Una pieza [p] de un cuerpo con base (derecha [r], arriba [u],
  /// adelante [f]) en [at], escalada por [k] (fundido).
  void part(PartPose p, vm.Vector3 at, vm.Vector3 r, vm.Vector3 u,
      vm.Vector3 f, double k, int rgb, double shade) {
    // O = Y(yaw)·X(pitch)·Z(roll), columnas en el marco del animal.
    // Muchas piezas no giran en algún eje: sin seno ni coseno ahí.
    final yaw = p.yaw, pitch = p.pitch, roll = p.roll;
    final cy = yaw == 0 ? 1.0 : math.cos(yaw),
        sy = yaw == 0 ? 0.0 : math.sin(yaw);
    final cx = pitch == 0 ? 1.0 : math.cos(pitch),
        sx = pitch == 0 ? 0.0 : math.sin(pitch);
    final cz = roll == 0 ? 1.0 : math.cos(roll),
        sz = roll == 0 ? 0.0 : math.sin(roll);
    // X·Z
    final a00 = cz, a01 = -sz, a02 = 0.0;
    final a10 = cx * sz, a11 = cx * cz, a12 = -sx;
    final a20 = sx * sz, a21 = sx * cz, a22 = cx;
    // Y·(X·Z)
    final o00 = cy * a00 + sy * a20, o01 = cy * a01 + sy * a21;
    final o02 = cy * a02 + sy * a22;
    final o10 = a10, o11 = a11, o12 = a12;
    final o20 = -sy * a00 + cy * a20, o21 = -sy * a01 + cy * a21;
    final o22 = -sy * a02 + cy * a22;
    final s = _m.storage;
    final scaleX = p.sx * k, scaleY = p.sy * k, scaleZ = p.sz * k;
    // Columna j del mundo = base · O[:, j] · escala j.
    void col(int o, double x, double y, double z, double sc) {
      s[o] = (r.x * x + u.x * y + f.x * z) * sc;
      s[o + 1] = (r.y * x + u.y * y + f.y * z) * sc;
      s[o + 2] = (r.z * x + u.z * y + f.z * z) * sc;
      s[o + 3] = 0;
    }

    col(0, o00, o10, o20, scaleX);
    col(4, o01, o11, o21, scaleY);
    col(8, o02, o12, o22, scaleZ);
    final px = p.x * k, py = p.y * k, pz = p.z * k;
    s[12] = at.x + r.x * px + u.x * py + f.x * pz;
    s[13] = at.y + r.y * px + u.y * py + f.y * pz;
    s[14] = at.z + r.z * px + u.z * py + f.z * pz;
    s[15] = 1;
    _put(_m, rgb, shade);
  }

  /// Un paño de cuatro puntas ([a] [b] arriba, [c] [d] abajo) de grosor
  /// [thick]: el tubo aplastado, un poco más grande para que no se vean
  /// juntas (la vela de una balsa).
  void panel(vm.Vector3 a, vm.Vector3 b, vm.Vector3 c, vm.Vector3 d,
      double thick, int rgb) {
    final x = (b - a + d - c) * 0.27, y = (c - a + d - b) * 0.27;
    final n = x.cross(y);
    if (n.length2 < 1e-14) return;
    n.scale(thick / n.length);
    final o = (a + b + c + d) * 0.25;
    _m.setValues(x.x, x.y, x.z, 0, y.x, y.y, y.z, 0, n.x, n.y, n.z, 0, o.x,
        o.y, o.z, 1);
    _put(_m, rgb, 1);
  }

  /// Una pieza estirada de [a] a [b] (la línea de pesca) con radio [rad].
  void stretch(vm.Vector3 a, vm.Vector3 b, double rad, int rgb) {
    final s = _m.storage;
    final dx = (b.x - a.x) / 2, dy = (b.y - a.y) / 2, dz = (b.z - a.z) / 2;
    final len = math.sqrt(dx * dx + dy * dy + dz * dz);
    if (len < 1e-7) return;
    // Dos ejes perpendiculares a la línea.
    var px = -dz, py = 0.0, pz = dx;
    var pl = math.sqrt(px * px + pz * pz);
    if (pl < 1e-9) {
      px = 1;
      pz = 0;
      pl = 1;
    }
    px /= pl;
    pz /= pl;
    final ux = dy * pz - dz * py, uy = dz * px - dx * pz, uz = dx * py - dy * px;
    final ul = math.sqrt(ux * ux + uy * uy + uz * uz);
    s[0] = px * rad;
    s[1] = py * rad;
    s[2] = pz * rad;
    s[3] = 0;
    s[4] = dx;
    s[5] = dy;
    s[6] = dz;
    s[7] = 0;
    s[8] = ux / ul * rad;
    s[9] = uy / ul * rad;
    s[10] = uz / ul * rad;
    s[11] = 0;
    s[12] = a.x + dx;
    s[13] = a.y + dy;
    s[14] = a.z + dz;
    s[15] = 1;
    _put(_m, rgb, 1);
  }

  /// Una esfera de radio [rad] en [at] (la boya).
  void ball(vm.Vector3 at, double rad, int rgb) {
    _m.setIdentity();
    final s = _m.storage;
    s[0] = rad;
    s[5] = rad;
    s[10] = rad;
    s[12] = at.x;
    s[13] = at.y;
    s[14] = at.z;
    _put(_m, rgb, 1);
  }
}

/// La vista de la fase 8: animales de tierra y aves (1 draw, con sombra),
/// peces, mariposas, boya y línea (1 draw, sin sombra), luciérnagas
/// (1 draw sin luz) y la caña en la mano (§10 y §13.6).
class WildView {
  WildView(Scene scene) {
    final geo = _geo(PartMesh.ellipsoid());
    final mat = PhysicallyBasedMaterial()
      ..baseColorFactor = vm.Vector4(1, 1, 1, 1)
      ..vertexColorWeight = 1
      ..roughnessFactor = 0.9;
    land = PartBatch(geo, mat, shadow: true);
    landFar = PartBatch(geo, mat, shadow: true);
    water = PartBatch(geo, mat, shadow: false);
    // Luciérnagas (§13.2): sin luz, brillan solas con el bloom.
    final glowMat = UnlitMaterial()..vertexColorWeight = 1;
    glow = PartBatch(geo, glowMat, shadow: false);
    root
      ..add(land.node)
      ..add(landFar.node)
      ..add(water.node)
      ..add(glow.node);
    // La caña: la misma malla, estirada (una vara fina de ~0,13 u).
    rodInHand = Node(name: 'cana', mesh: Mesh(geo, _rodMat))
      ..shadowCastingMode = ShadowCastingMode.off
      ..layers = _noReflection
      ..visible = false
      ..position = vm.Vector3(0, -0.1, 0.02)
      // El doble de largo que antes (§4.2.5): se lee en 3.ª persona.
      ..scale = vm.Vector3(0.0035, 0.11, 0.0035);
    rodTip = Node(name: 'punta')..position = vm.Vector3(0, -1, 0);
    rodInHand.add(rodTip);
    rodView = Node(name: 'cana-vista', mesh: Mesh(geo, _rodMat))
      ..shadowCastingMode = ShadowCastingMode.off
      ..layers = _noReflection
      ..visible = false
      ..scale = vm.Vector3(0.003, 0.065, 0.003);
    root.add(rodView);
    // El carrete de la caña de la mano (§4.2.3): un disco bajo el palo,
    // cerca del puño, con la manivela que gira al recoger. En unidades de
    // la malla `held` de la caña (la cuelga `WildController`).
    reel = Node(name: 'carrete')..position = vm.Vector3(0, -0.035, -0.011);
    Node piece(vm.Vector3 at, vm.Vector3 size, Material m) =>
        Node(mesh: Mesh(geo, m))
          ..shadowCastingMode = ShadowCastingMode.off
          ..layers = RenderLayers.clouds
          ..position = at
          ..scale = size;
    reel
      ..add(piece(vm.Vector3.zero(), vm.Vector3(0.0025, 0.008, 0.008),
          _reelMat))
      ..add(piece(vm.Vector3(0.0042, 0.0065, 0), vm.Vector3.all(0.0018),
          _rodMat))
      ..add(piece(vm.Vector3(0.003, 0.0032, 0),
          vm.Vector3(0.0012, 0.0036, 0.0012), _reelMat));
    scene.add(root);
  }

  static final _reelMat = PhysicallyBasedMaterial()
    ..baseColorFactor = vm.Vector4(0.42, 0.44, 0.48, 1)
    ..metallicFactor = 0.6
    ..roughnessFactor = 0.45;

  static final _rodMat = PhysicallyBasedMaterial()
    ..baseColorFactor = vm.Vector4(0.55, 0.38, 0.2, 1)
    ..roughnessFactor = 0.8;

  final Node root = Node(name: 'fase8-raiz');
  /// [land] se rehace cada cuadro (los cercanos, trampas, aves chicas);
  /// [landFar], los animales lejanos, solo cada 3 cuadros
  /// (`WildController`).
  late final PartBatch land, landFar, water, glow;
  late final Node rodInHand, rodTip, rodView, reel;

  void dispose() => root.parent?.remove(root);
}
