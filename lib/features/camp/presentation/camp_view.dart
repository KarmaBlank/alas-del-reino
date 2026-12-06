import 'dart:math' as math;
import 'dart:typed_data';

import 'package:flutter_scene/scene.dart' hide ParticleSystem;
import 'package:vector_math/vector_math.dart' as vm;

import '../../inventory/domain/item_catalog.dart';
import '../../mount/data/mesh_arrays.dart';
import '../../resources/data/resource_meshes.dart';
import '../../resources/domain/chopping.dart';
import '../../resources/domain/resource_nodes.dart';
import '../../resources/domain/world_authority.dart';
import '../../resources/domain/world_changes.dart';
import '../../resources/presentation/particles.dart';

final _y = vm.Vector3(0, 1, 0);

/// Gira +Y hacia [up] y luego [yaw] alrededor de [up].
vm.Quaternion _orient(vm.Vector3 up, [double yaw = 0]) {
  final q = vm.Quaternion.fromTwoVectors(_y, up.normalized());
  return yaw == 0 ? q : q * vm.Quaternion.axisAngle(_y, yaw);
}

MeshGeometry _geo(MeshArrays m) => MeshGeometry.fromArrays(
      positions: m.positions,
      normals: m.normals,
      colors: m.colors,
      indices: m.indices,
      bounds: m.bounds,
      retainCpuData: false,
    );

/// Un tipo de nodo chico dibujado con instancias (§11: un draw call por
/// tipo). Quitar mueve la última instancia al hueco.
class _Layer {
  _Layer(MeshArrays mesh, Material mat)
      : mesh = InstancedMesh(geometry: _geo(mesh), material: mat) {
    node = Node(name: 'nodos')
      ..addComponent(InstancedMeshComponent(this.mesh))
      ..shadowCastingMode = ShadowCastingMode.off;
  }

  final InstancedMesh mesh;
  late final Node node;
  final List<int> ids = [];
  final List<vm.Matrix4> full = [];
  final Map<int, int> slot = {};

  /// Nacimiento (s) de los que entran con fundido.
  final Map<int, double> born = {};

  void add(int id, vm.Matrix4 m, double now) {
    slot[id] = ids.length;
    ids.add(id);
    full.add(m);
    mesh.addInstance(m.clone()..scaleByDouble(0.001, 0.001, 0.001, 1));
    born[id] = now;
  }

  void remove(int id) {
    final i = slot.remove(id);
    if (i == null) return;
    born.remove(id);
    final last = ids.length - 1;
    if (i != last) {
      ids[i] = ids[last];
      full[i] = full[last];
      slot[ids[i]] = i;
      mesh.setInstanceTransform(i, full[i]);
    }
    ids.removeLast();
    full.removeLast();
    mesh.removeInstanceAt(last);
  }

  /// Fundido de entrada (0,4 s, escala).
  void fade(double now) {
    if (born.isEmpty) return;
    final done = <int>[];
    born.forEach((id, t0) {
      final i = slot[id]!;
      final t = ((now - t0) / 0.4).clamp(0.0, 1.0);
      final k = t * t * (3 - 2 * t);
      mesh.setInstanceTransform(i, full[i].clone()..scaleByDouble(math.max(k, 0.001), math.max(k, 0.001), math.max(k, 0.001), 1));
      if (t >= 1) done.add(id);
    });
    for (final id in done) {
      born.remove(id);
    }
  }
}

/// Una fogata colocada: piezas, llamas y charco de luz.
class _Fire {
  _Fire(this.root, this.pool, this.poolMat, this.at, this.up);
  final Node root;
  final Node pool;
  final UnlitMaterial poolMat;
  final vm.Vector3 at, up;
  double emit = 0, sparkT = 0, smokeT = 0;
}

/// Lo que se dibuja de la fase 3 (`recursos.md` §5–7, §9.2). Recibe el
/// estado y lo muestra; no decide nada.
class CampView {
  CampView(this.scene, this.surfaceRadius) {
    final lit = PhysicallyBasedMaterial()
      ..baseColorFactor = vm.Vector4(1, 1, 1, 1)
      ..roughnessFactor = 0.9;
    _lit = lit;
    _layers = {
      NodeKind.tallGrass: _Layer(ResourceMeshes.tallGrass(), lit),
      NodeKind.pebble: _Layer(ResourceMeshes.pebble(seed: 1), lit),
      NodeKind.flint: _Layer(ResourceMeshes.pebble(flint: true, seed: 2), lit),
      NodeKind.branch: _Layer(ResourceMeshes.branch(), lit),
    };
    for (final l in _layers.values) {
      root.add(l.node);
    }
    _logGeo = _geo(ResourceMeshes.log());
    _notchGeo = _geo(ResourceMeshes.notch());
    root.add(particles.root);
    scene.add(root);
    _buildTools();
  }

  final Scene scene;
  final double Function(vm.Vector3 unitDirection) surfaceRadius;
  final Node root = Node(name: 'fase3');
  final ParticleSystem particles = ParticleSystem();
  late final PhysicallyBasedMaterial _lit;
  late final Map<NodeKind, _Layer> _layers;
  late final MeshGeometry _logGeo, _notchGeo;

  final Map<int, Node> _logs = {}, _stumps = {}, _notches = {}, _drops = {};
  final Map<int, Node> _placed = {};
  final Map<int, _Fire> _fires = {};
  final Map<String, MeshGeometry> _itemGeo = {};

  double _now = 0;

  // ── Nodos chicos ───────────────────────────────────────────────────

  /// Deja dibujados exactamente [want] (los que están presentes y cerca).
  void syncSmall(Map<int, ResourceNode> want) {
    for (final entry in _layers.entries) {
      final layer = entry.value;
      for (final id in layer.ids.toList()) {
        final n = want[id];
        if (n == null || _kindOf(n) != entry.key) layer.remove(id);
      }
    }
    for (final n in want.values) {
      final layer = _layers[_kindOf(n)];
      if (layer == null || layer.slot.containsKey(n.id)) continue;
      final yaw = rollOf(n.id, 9) * 2 * math.pi;
      final m = vm.Matrix4.compose(
          n.base, _orient(n.up, yaw), vm.Vector3.all(n.scale));
      layer.add(n.id, m, _now);
    }
  }

  NodeKind _kindOf(ResourceNode n) => n.kind == NodeKind.pebble &&
          Yields.isFlint(rollOf(n.id, 2))
      ? NodeKind.flint
      : n.kind;

  // ── Troncos, tocones y muescas ─────────────────────────────────────

  Node _logNode(double length, double radius, double scaleLen) {
    final n = Node(name: 'tronco')
      ..shadowCastingMode = ShadowCastingMode.on;
    n.add(Node(mesh: Mesh(_logGeo, _lit))
      ..scale = vm.Vector3(radius, length * scaleLen, radius));
    return n;
  }

  /// Pone el tronco [id] con su eje [axis] centrado en [center].
  void showLog(int id, vm.Vector3 center, vm.Vector3 axis, double length,
      double radius) {
    final n = _logs[id] ??= () {
      final node = _logNode(length, radius, 1);
      root.add(node);
      return node;
    }();
    n
      ..position = center
      ..rotation = vm.Quaternion.fromTwoVectors(_y, axis.normalized());
  }

  void removeLog(int id) {
    final n = _logs.remove(id);
    if (n != null) root.remove(n);
  }

  Iterable<int> get logIds => _logs.keys;

  void syncStumps(Map<int, Felled> stumps) {
    for (final id in _stumps.keys.toList()) {
      if (!stumps.containsKey(id)) root.remove(_stumps.remove(id)!);
    }
    for (final e in stumps.entries) {
      if (_stumps.containsKey(e.key)) continue;
      final f = e.value;
      final h = math.min(0.12, f.height * 0.2);
      final node = _logNode(h, f.radius, 1)
        ..position = f.base + f.up * (h / 2 - 0.01)
        ..rotation = _orient(f.up);
      _stumps[e.key] = node;
      root.add(node);
    }
  }

  /// Muescas de los árboles golpeados: [depth] 0..1, del lado [side].
  void syncNotches(Map<int, ({ResourceNode node, double depth, double side})> m) {
    for (final id in _notches.keys.toList()) {
      if (!m.containsKey(id)) root.remove(_notches.remove(id)!);
    }
    for (final e in m.entries) {
      final n = e.value.node;
      final node = _notches[e.key] ??= () {
        final x = Node(name: 'muesca', mesh: Mesh(_notchGeo, _lit));
        root.add(x);
        return x;
      }();
      final r = n.trunkRadius * n.scale;
      final dir = dirAt(n.up, e.value.side);
      final depth = (0.15 + 0.85 * e.value.depth) * r;
      // La cuña mira hacia afuera del tronco, del lado de los golpes.
      final frame = vm.Matrix3.columns(n.up.cross(dir)..normalize(), n.up, dir);
      node
        ..position = n.base + n.up * n.hitHeight + dir * (r - depth)
        ..rotation = vm.Quaternion.fromRotation(frame)
        ..scale = vm.Vector3(r * 1.1, r * 0.9, depth * 1.05);
    }
  }

  // ── Objetos sueltos ────────────────────────────────────────────────

  MeshGeometry _item(String id) =>
      _itemGeo[id] ??= _geo(ResourceMeshes.item(id));

  void syncDrops(Map<int, DropRecord> drops, vm.Vector3 near, double radius) {
    final r2 = radius * radius;
    for (final id in _drops.keys.toList()) {
      final d = drops[id];
      if (d == null || d.position.distanceToSquared(near) > r2) {
        root.remove(_drops.remove(id)!);
      }
    }
    for (final d in drops.values) {
      if (_drops.containsKey(d.id) ||
          d.position.distanceToSquared(near) > r2) {
        continue;
      }
      final node = Node(name: 'suelto', mesh: Mesh(_item(d.item), _lit))
        ..shadowCastingMode = ShadowCastingMode.off
        ..position = d.position;
      _drops[d.id] = node;
      root.add(node);
    }
  }

  /// Gira y sube y baja; [pull] los que vuelan hacia el jugador.
  void animateDrops(Map<int, DropRecord> drops, Map<int, vm.Vector3> pull) {
    _drops.forEach((id, node) {
      final d = drops[id];
      if (d == null) return;
      final up = d.position.normalized();
      final bob = 0.012 + 0.008 * math.sin(_now * 2.5 + id);
      final at = pull[id] ?? d.position;
      node
        ..position = at + up * bob
        ..rotation = _orient(up, _now * 1.2 + id)
        ..scale = vm.Vector3.all(1.6);
    });
  }

  // ── Fogatas y lechos ───────────────────────────────────────────────

  void syncPlaced(Map<int, PlacedRecord> placed) {
    for (final id in _placed.keys.toList()) {
      if (!placed.containsKey(id)) {
        root.remove(_placed.remove(id)!);
        final f = _fires.remove(id);
        if (f != null) root.remove(f.pool);
      }
    }
    for (final p in placed.values) {
      if (_placed.containsKey(p.id)) continue;
      final mesh = p.type == Items.fogata
          ? ResourceMeshes.campfire()
          : ResourceMeshes.bed();
      final node = Node(name: p.type, mesh: Mesh(_geo(mesh), _lit))
        ..position = p.position
        ..rotation = _orient(p.up, p.yaw);
      _placed[p.id] = node;
      root.add(node);
      particles.dust(p.position, p.up);
      if (p.type == Items.fogata) {
        final (pool, mat) = _lightPool(p.position, p.up, FireLook.poolRadius);
        root.add(pool);
        _fires[p.id] = _Fire(node, pool, mat, p.position, p.up);
      }
    }
  }

  /// Charco de luz (§9.2): disco con alfa que baja al borde, pegado al
  /// terreno (se arma una vez).
  (Node, UnlitMaterial) _lightPool(vm.Vector3 at, vm.Vector3 up, double radius,
      {bool conform = true}) {
    final disk = ResourceMeshes.lightPool(16);
    final (t1, t2) = tangentFrame(up);
    final pos = <double>[];
    for (var k = 0; k < disk.pos.length; k += 3) {
      final off = t1 * (disk.pos[k] * radius) + t2 * (disk.pos[k + 2] * radius);
      if (!conform) {
        pos.addAll([off.x, off.y, off.z]);
        continue;
      }
      final d = (at + off).normalized();
      final g = d * (surfaceRadius(d) + 0.012) - at;
      pos.addAll([g.x, g.y, g.z]);
    }
    final normals = <double>[
      for (var k = 0; k < pos.length; k += 3) ...[up.x, up.y, up.z],
    ];
    final mat = UnlitMaterial()
      ..alphaMode = AlphaMode.blend
      ..baseColorFactor = vm.Vector4(1, 0.6, 0.28, 0);
    final geo = MeshGeometry.fromArrays(
      positions: Float32List.fromList(pos),
      normals: Float32List.fromList(normals),
      colors: Float32List.fromList(disk.col),
      indices: disk.idx,
      bounds: vm.Aabb3.minMax(vm.Vector3.all(-radius - 1), vm.Vector3.all(radius + 1)),
      retainCpuData: false,
    );
    final node = Node(name: 'charco-luz', mesh: Mesh(geo, mat))
      ..shadowCastingMode = ShadowCastingMode.off
      ..position = at;
    return (node, mat);
  }

  // ── Herramientas en la mano y vista de 1ª persona ──────────────────

  late final Node axeInHand, torchInHand, viewArm, viewAxe, viewTorch;
  late final Node torchFlameAnchor;

  void _buildTools() {
    final axe = _geo(ResourceMeshes.axe());
    final torch = _geo(ResourceMeshes.torch());
    axeInHand = Node(name: 'hacha', mesh: Mesh(axe, _lit))
      ..position = vm.Vector3(0, -0.044, 0)
      ..visible = false;
    torchInHand = Node(name: 'antorcha', mesh: Mesh(torch, _lit))
      ..position = vm.Vector3(0, -0.044, 0)
      ..rotation = vm.Quaternion.axisAngle(vm.Vector3(1, 0, 0), math.pi)
      ..visible = false;
    torchFlameAnchor = Node(name: 'llama')..position = vm.Vector3(0, -0.09, 0);
    torchInHand.add(torchFlameAnchor);
    // 1ª persona: antebrazo y herramienta delante de la cámara.
    final skin = PhysicallyBasedMaterial()
      ..baseColorFactor = vm.Vector4(0.96, 0.78, 0.62, 1)
      ..roughnessFactor = 0.85;
    viewArm = Node(name: 'brazo-vista')..visible = false;
    viewArm.add(Node(
        mesh: Mesh(CapsuleGeometry(radius: 0.0095, height: 0.05,
            radialSegments: 8, capRings: 2), skin)));
    viewAxe = Node(mesh: Mesh(axe, _lit))..position = vm.Vector3(0, -0.03, 0);
    viewArm.add(viewAxe);
    viewTorch = Node(name: 'antorcha-vista', mesh: Mesh(torch, _lit))
      ..visible = false;
  }

  // ── Fantasma al colocar (§7.4) ─────────────────────────────────────

  Node? _ghost;
  String? _ghostType;
  bool? _ghostOk;
  static final _ghostGood = UnlitMaterial()
    ..alphaMode = AlphaMode.blend
    ..baseColorFactor = vm.Vector4(0.45, 1, 0.5, 0.45);
  static final _ghostBad = UnlitMaterial()
    ..alphaMode = AlphaMode.blend
    ..baseColorFactor = vm.Vector4(1, 0.35, 0.3, 0.45);

  void showGhost(String? type, vm.Vector3 at, vm.Vector3 up, double yaw, bool ok) {
    if (type == null) {
      if (_ghost != null) root.remove(_ghost!);
      _ghost = null;
      _ghostType = null;
      return;
    }
    if (_ghost == null || _ghostType != type || _ghostOk != ok) {
      if (_ghost != null) root.remove(_ghost!);
      final mesh = type == Items.fogata
          ? ResourceMeshes.campfire()
          : ResourceMeshes.bed();
      _ghost = Node(name: 'fantasma',
          mesh: Mesh(_geo(mesh), ok ? _ghostGood : _ghostBad))
        ..shadowCastingMode = ShadowCastingMode.off;
      root.add(_ghost!);
      _ghostType = type;
      _ghostOk = ok;
    }
    _ghost!
      ..position = at
      ..rotation = _orient(up, yaw);
  }

  // ── Cuadro ─────────────────────────────────────────────────────────

  /// Avanza lo visual: fundidos, fuego, partículas. [night] 0..1.
  void update(double dt, vm.Vector3 camera, double night,
      {vm.Vector3? torchAt, vm.Vector3? torchUp, vm.Vector3? torchLean}) {
    _now += dt;
    for (final l in _layers.values) {
      l.fade(_now);
    }
    // Fuego de las fogatas cercanas (lejos no se emite nada).
    final glow = 0.25 + 0.75 * night;
    for (final f in _fires.values) {
      final far = f.at.distanceTo(camera) > 60;
      final flick = FireLook.flicker(_now + f.at.x);
      f.poolMat.baseColorFactor =
          vm.Vector4(1, 0.6, 0.28, FireLook.poolAlpha * glow * flick);
      if (far) continue;
      f.emit += dt * FireLook.flamesPerSecond;
      while (f.emit >= 1) {
        f.emit -= 1;
        particles.flame(f.at + f.up * 0.012, f.up, 1);
      }
      f.sparkT += dt;
      if (f.sparkT > 0.25) {
        f.sparkT = 0;
        particles.spark(f.at + f.up * 0.03, f.up, 1);
      }
      f.smokeT += dt;
      if (f.smokeT > 0.35) {
        f.smokeT = 0;
        particles.smoke(f.at + f.up * 0.08, f.up);
      }
    }
    if (torchAt != null && torchUp != null) {
      _torchEmit += dt * 30;
      while (_torchEmit >= 1) {
        _torchEmit -= 1;
        particles.flame(torchAt, torchUp, 0.45, lean: torchLean);
      }
    }
    particles.update(dt, camera);
  }

  double _torchEmit = 0;

  /// Para el charco de luz de la antorcha (se mueve con el jugador).
  (Node, UnlitMaterial)? _torchPool;
  void torchPool(vm.Vector3? at, vm.Vector3 up, double night) {
    if (at == null) {
      _torchPool?.$1.visible = false;
      return;
    }
    final pool = _torchPool ??= () {
      final (n, m) = _lightPool(vm.Vector3.zero(), _y, FireLook.torchRadius,
          conform: false);
      root.add(n);
      return (n, m);
    }();
    // El disco se arma plano; sigue al jugador orientado a su "arriba".
    final d = at.normalized();
    pool.$1
      ..visible = true
      ..position = d * (surfaceRadius(d) + 0.012)
      ..rotation = _orient(up);
    pool.$2.baseColorFactor = vm.Vector4(1, 0.62, 0.3,
        FireLook.poolAlpha * 0.8 * (0.25 + 0.75 * night) * FireLook.flicker(_now * 1.3));
  }

  void dispose() {
    scene.remove(root);
  }
}

/// Números del fuego (§7.3, §7.5, §9.2), a la escala del viajero.
abstract final class FireLook {
  static const poolRadius = 2.5, torchRadius = 1.4;
  static const poolAlpha = 0.42;
  static const flamesPerSecond = 45.0;

  /// Titileo: dos senos y algo de ruido (±12 %, 6–9 Hz).
  static double flicker(double t) =>
      1 + 0.07 * math.sin(t * 6.3 * 2 * math.pi / 6) +
      0.05 * math.sin(t * 8.7 * 2 * math.pi / 6 + 1.3);
}
