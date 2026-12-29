import 'dart:math' as math;

import 'package:flutter_scene/scene.dart' hide ParticleSystem;
import 'package:vector_math/vector_math.dart' as vm;

import '../../../app/render_layers.dart';
import '../../building/data/piece_meshes.dart';
import '../../mount/data/mesh_arrays.dart' as meshes;
import '../../resources/presentation/particles.dart';
import '../../wildlife/data/part_mesh.dart';
import '../../wildlife/presentation/wild_view.dart';
import '../data/vein_mesh.dart';
import '../domain/energy_rules.dart';
import '../domain/vein_field.dart';

/// Lo que se mueve de la energía (`energia_y_maquinas.md` §8): aspas,
/// rueda, barrena, hilos y sus cuentas de luz; y los peñascos de las vetas.
class EnergyView {
  EnergyView(this.scene) {
    final lit = PhysicallyBasedMaterial()
      ..vertexColorWeight = 1
      ..metallicFactor = 0
      ..roughnessFactor = 0.9;
    for (final p in EnergyPart.values) {
      _parts[p] = _Pool(_geoOf(energyPart(p)), lit, shadow: true);
      scene.add(_parts[p]!.node);
    }
    final (tube, bead) = glowParts();
    _threads = tube;
    _beads = bead;
    scene
      ..add(_threads.node)
      ..add(_beads.node)
      ..add(particles.root);
    particles.root.layers = RenderLayers.clouds;
    for (final c in particles.root.children) {
      c.layers = RenderLayers.clouds;
    }
  }

  final Scene scene;
  final Map<EnergyPart, _Pool> _parts = {};
  late final PartBatch _threads, _beads;
  final ParticleSystem particles = ParticleSystem();

  /// Tramos de hilo dibujados en este cuadro, y su tope.
  int segments = 0;
  static const maxSegments = 1500, perLink = 12;

  /// Dorado con energía y pálido sin ella (hex sRGB).
  static const _gold = 0xffc24d, _pale = 0x9a8f78, _bead = 0xfff0c0;

  static MeshGeometry _geoOf(dynamic m) => MeshGeometry.fromArrays(
        positions: m.positions,
        normals: m.normals,
        // La marca de material va en el alfa: aquí todo es opaco.
        colors: () {
          final c = m.colors.sublist(0);
          for (var i = 3; i < c.length; i += 4) {
            c[i] = 1.0;
          }
          return c;
        }(),
        indices: m.indices,
        retainCpuData: false,
      );

  /// Tubos y cuentas de luz, sin agregar a la escena.
  static (PartBatch, PartBatch) glowParts() {
    final glow = UnlitMaterial()..vertexColorWeight = 1;
    return (
      PartBatch(soft(PartMesh.tube()), glow, shadow: false),
      PartBatch(soft(PartMesh.ellipsoid(sides: 6, rings: 4)), glow,
          shadow: false),
    );
  }

  static MeshGeometry soft(meshes.MeshArrays m) => MeshGeometry.fromArrays(
        positions: m.positions,
        normals: m.normals,
        colors: m.colors,
        indices: m.indices,
        bounds: m.bounds,
        retainCpuData: false,
      );

  void begin() {
    for (final p in _parts.values) {
      p.used = 0;
    }
    segments = 0;
    _threads.begin();
    _beads.begin();
  }

  /// Una parte en [at] con sus ejes (derecha [r], arriba [u], frente [f]) y
  /// girada [spin] en su frente, agrandada [k].
  void part(EnergyPart p, vm.Vector3 at, vm.Vector3 r, vm.Vector3 u,
      vm.Vector3 f, double spin, double k) {
    if (k <= 0.001) return;
    final c = math.cos(spin), s = math.sin(spin);
    final x = (r * c + u * s)..scale(k), y = (u * c - r * s)..scale(k);
    final z = f * k;
    _parts[p]!.put(vm.Matrix4(x.x, x.y, x.z, 0, y.x, y.y, y.z, 0, z.x, z.y,
        z.z, 0, at.x, at.y, at.z, 1));
  }

  final List<vm.Vector3> _pts = [
    for (var i = 0; i <= perLink; i++) vm.Vector3.zero(),
  ];

  /// Un hilo que cuelga de [a] a [b] y lleva [flow] (0–1) de energía; las
  /// cuentas corren de [a] a [b] según [phase] (u recorridas).
  void thread(vm.Vector3 a, vm.Vector3 b, vm.Vector3 up, vm.Vector3 eye,
      double flow, double phase, {double sway = 0, bool tight = false}) {
    if (segments + perLink > maxSegments) return;
    segments += perLink;
    final d = b - a;
    final len = d.length;
    if (len < 0.02) return;
    final sag = EnergyRules.sagOf(len, tight: tight);
    final side = d.cross(up);
    if (side.length2 > 1e-9) side.normalize();
    vm.Vector3 at(double t, [vm.Vector3? into]) {
      final q = 4 * t * (1 - t);
      return (into ?? vm.Vector3.zero())
        ..setFrom(a)
        ..addScaled(d, t)
        ..addScaled(up, -sag * q)
        ..addScaled(side, sway * q);
    }

    for (var i = 0; i <= perLink; i++) {
      at(i / perLink, _pts[i]);
    }
    final rgb = _mix(_pale, _gold, flow <= 0 ? 0 : 0.55 + 0.45 * flow);
    for (var i = 0; i < perLink; i++) {
      final p = _pts[i], q = _pts[i + 1];
      final over = (q - p)..scale(0.02);
      final w = math.max(0.0055, 0.0017 * p.distanceTo(eye));
      _threads.stretch(p - over, q + over, w, rgb);
    }
    if (flow <= 0.01) return;
    const gap = 1.7;
    for (var s = phase % gap; s < len; s += gap) {
      final t = s / len;
      // Nacen y mueren suave en las puntas.
      final edge = (math.min(s, len - s) / 0.4).clamp(0.0, 1.0);
      final p = at(t);
      final far = p.distanceTo(eye);
      if (far > 90) continue;
      final r = math.max(0.016, 0.0024 * far) * (0.55 + 0.45 * flow) * edge;
      final h = 0.8 / len;
      final ahead = (at(math.min(1, t + h)) - p)..normalize();
      _beads.stretch(p - ahead * (r * 1.6), p + ahead * (r * 1.6), r, _bead);
    }
  }

  /// El cristal de una máquina forzada (§5.1): late según [k] (0–1) y tres
  /// chispas le dan vueltas.
  void gem(vm.Vector3 at, vm.Vector3 side, vm.Vector3 up, double clock,
      double k, double show) {
    final beat = 1 + (0.06 + 0.14 * k) * math.sin(clock * (3 + 4 * k));
    final p = at + up * (0.02 * math.sin(clock * 1.7));
    final r = 0.066 * show, h = 0.15 * show;
    if (r < 0.002) return;
    _beads
      ..stretch(p - up * h, p + up * h, r, _mix(0x2f8fb0, 0x46d4f2, k))
      ..stretch(p - up * (h * 0.6), p + up * (h * 0.6), r * 1.08 * beat,
          _mix(0x58a8c0, 0xc8f8ff, k));
    final f = side.cross(up);
    for (var i = 0; i < 3; i++) {
      final a = clock * (1.2 + 3 * k) + i * 2 * math.pi / 3;
      final q = p +
          side * (0.15 * show * math.cos(a)) +
          f * (0.15 * show * math.sin(a)) +
          up * (0.05 * show * math.sin(a * 2 + i));
      final s = 0.013 * show * (0.4 + 0.6 * k);
      _beads.stretch(q - up * s, q + up * s, s, 0xc8f8ff);
    }
  }

  /// El fuego de la caldera: cuatro lenguas que suben y se apagan, cada una
  /// a su paso.
  void fire(vm.Vector3 at, vm.Vector3 side, vm.Vector3 up, double clock,
      double k, double scale) {
    for (var i = 0; i < 4; i++) {
      final t = (clock * (1.5 + 0.23 * i) + i * 0.37) % 1.0;
      final r = 0.075 * scale * k * (1 - t * 0.75) * math.min(1, t * 8);
      if (r < 0.002) continue;
      final p = at +
          side * (scale * (0.075 * (i - 1.5) +
              0.012 * math.sin(clock * 5 + i * 2))) +
          up * (scale * 0.14 * t);
      _beads.stretch(p - up * r, p + up * (r * 1.7), r,
          _mix(0xffa53a, 0xe8400f, t));
    }
  }

  static int _mix(int a, int b, double t) {
    int ch(int s) {
      final x = (a >> s) & 255, y = (b >> s) & 255;
      return (x + (y - x) * t).round() << s;
    }

    return ch(16) | ch(8) | ch(0);
  }

  void end(double dt, vm.Vector3 camera) {
    for (final p in _parts.values) {
      p.finish();
    }
    _threads.end();
    _beads.end();
    particles.update(dt, camera);
  }

  // ── Vetas ──────────────────────────────────────────────────────────

  static final Map<int, Geometry> _rocks = {};
  static final Map<(int, VeinKind), Geometry> _ores = {};
  static final Map<VeinKind, Material> _oreMats = {};
  static final _rockMat = PhysicallyBasedMaterial()
    ..vertexColorWeight = 1
    ..metallicFactor = 0
    ..roughnessFactor = 0.95;

  /// El nodo de la veta [v], sin agregar a la escena.
  static Node vein(LivingVein v) {
    final up = v.position.normalized();
    final root = Node(name: 'veta')
      ..position = v.position
      ..rotation = vm.Quaternion.fromTwoVectors(vm.Vector3(0, 1, 0), up) *
          vm.Quaternion.axisAngle(vm.Vector3(0, 1, 0), v.yaw);
    final rock = _rocks[v.shape] ??= soft(VeinMesh.rock(v.shape));
    final ore =
        _ores[(v.shape, v.kind)] ??= soft(VeinMesh.ore(v.shape, v.kind));
    final mat = _oreMats[v.kind] ??= () {
      final c = VeinMesh.colorOf(v.kind);
      final g = switch (v.kind) {
        VeinKind.cobre => 0.16,
        VeinKind.hierro => 0.12,
        VeinKind.carbon => 0.0,
        VeinKind.piedra => 0.05,
      };
      return PhysicallyBasedMaterial()
        ..vertexColorWeight = 1
        ..metallicFactor = v.kind == VeinKind.carbon ? 0.0 : 0.35
        ..roughnessFactor = v.kind == VeinKind.carbon ? 0.25 : 0.4
        ..emissiveFactor = vm.Vector4(c.x * g, c.y * g, c.z * g, 1);
    }();
    root
      ..add(Node(mesh: Mesh(rock, _rockMat)))
      ..add(Node(mesh: Mesh(ore, mat)));
    return root;
  }

  void dispose() {
    for (final p in _parts.values) {
      scene.remove(p.node);
    }
    scene
      ..remove(_threads.node)
      ..remove(_beads.node)
      ..remove(particles.root);
  }
}

/// Una tanda de una misma malla: crece y las que sobran se achican a cero.
class _Pool {
  _Pool(MeshGeometry geo, Material mat, {required bool shadow})
      : mesh = InstancedMesh(geometry: geo, material: mat) {
    node = Node(name: 'energia')
      ..addComponent(InstancedMeshComponent(mesh))
      ..shadowCastingMode =
          shadow ? ShadowCastingMode.on : ShadowCastingMode.off
      ..visible = false;
  }

  final InstancedMesh mesh;
  late final Node node;
  int used = 0, _count = 0;
  static final _white = vm.Vector4(1, 1, 1, 1);

  void put(vm.Matrix4 m) {
    if (used >= _count) {
      mesh.addInstance(m, color: _white);
      _count++;
    } else {
      mesh.setInstanceTransform(used, m);
    }
    used++;
  }

  void finish() {
    while (_count > used) {
      mesh.removeInstanceAt(--_count);
    }
    node.visible = _count > 0;
  }
}
