import 'dart:math' as math;
import 'dart:typed_data';

import 'package:flutter_scene/scene.dart' hide ParticleSystem;
import 'package:vector_math/vector_math.dart' as vm;

import '../../../app/render_layers.dart';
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

/// Nada de la fase 3 entra al reflejo del agua (presupuesto de FPS: son
/// cosas chicas). Es la capa que el reflejo ya excluye (nubes y rayas de
/// viento).
const noReflection = RenderLayers.clouds;

/// Una tanda instanciada: un draw por tipo, sin importar cuántos haya
/// (`recursos.md` §11). Quitar mueve la última instancia al hueco. Sin
/// instancias, el nodo se esconde (no cuesta un draw).
class _Layer {
  _Layer(MeshGeometry geo, Material mat, {bool shadow = false})
      : mesh = InstancedMesh(geometry: geo, material: mat) {
    node = Node(name: 'fase3')
      ..addComponent(InstancedMeshComponent(mesh))
      ..shadowCastingMode =
          shadow ? ShadowCastingMode.on : ShadowCastingMode.off
      ..layers = noReflection
      ..visible = false;
  }

  final InstancedMesh mesh;
  late final Node node;
  final List<int> ids = [];
  final List<vm.Matrix4> full = [];
  final List<vm.Vector4> cols = [];
  final Map<int, int> slot = {};

  /// Nacimiento (s) de los que entran con fundido de escala.
  final Map<int, double> born = {};

  bool has(int id) => slot.containsKey(id);

  void add(int id, vm.Matrix4 m, {double? fadeFrom, vm.Vector4? color}) {
    slot[id] = ids.length;
    ids.add(id);
    full.add(m);
    cols.add(color?.clone() ?? vm.Vector4(1, 1, 1, 1));
    if (fadeFrom != null) {
      mesh.addInstance(_scaled(m, 0.001), color: color);
      born[id] = fadeFrom;
    } else {
      mesh.addInstance(m, color: color);
    }
    node.visible = true;
  }

  void move(int id, vm.Matrix4 m) {
    final i = slot[id];
    if (i == null) return;
    full[i] = m;
    if (!born.containsKey(id)) mesh.setInstanceTransform(i, m);
  }

  void color(int id, vm.Vector4 c) {
    final i = slot[id];
    if (i == null) return;
    cols[i].setFrom(c);
    mesh.setInstanceColor(i, c);
  }

  void remove(int id) {
    final i = slot.remove(id);
    if (i == null) return;
    born.remove(id);
    final last = ids.length - 1;
    if (i != last) {
      // La última pasa al hueco, con su color.
      ids[i] = ids[last];
      full[i] = full[last];
      cols[i] = cols[last];
      slot[ids[i]] = i;
      mesh
        ..setInstanceTransform(i, full[i])
        ..setInstanceColor(i, cols[i]);
    }
    ids.removeLast();
    full.removeLast();
    cols.removeLast();
    mesh.removeInstanceAt(last);
    node.visible = ids.isNotEmpty;
  }

  static vm.Matrix4 _scaled(vm.Matrix4 m, double k) =>
      m.clone()..scaleByDouble(k, k, k, 1);

  /// Fundido de entrada (0,4 s, escala).
  void fade(double now) {
    if (born.isEmpty) return;
    List<int>? done;
    born.forEach((id, t0) {
      final i = slot[id]!;
      final t = ((now - t0) / 0.4).clamp(0.0, 1.0);
      final k = t * t * (3 - 2 * t);
      mesh.setInstanceTransform(i, _scaled(full[i], math.max(k, 0.001)));
      if (t >= 1) (done ??= []).add(id);
    });
    for (final id in done ?? const <int>[]) {
      born.remove(id);
    }
  }
}

/// Una fogata colocada (para sus llamas y su charco de luz).
class _Fire {
  _Fire(this.id, this.at, this.up);
  final int id;
  final vm.Vector3 at, up;
  double emit = 0, sparkT = 0, smokeT = 0;
}

/// Lo que se dibuja de la fase 3 (`recursos.md` §5–7, §9.2, §11). Recibe
/// el estado y lo muestra; no decide nada. Todo lo que se repite va
/// instanciado (un draw por tipo); solo troncos, tocones y piezas
/// colocadas hacen sombra, y nada entra al reflejo.
class CampView {
  CampView(this.scene, this.surfaceRadius) {
    _lit = PhysicallyBasedMaterial()
      ..baseColorFactor = vm.Vector4(1, 1, 1, 1)
      ..roughnessFactor = 0.9;
    _small = {
      NodeKind.tallGrass: _Layer(_geo(ResourceMeshes.tallGrass()), _lit),
      NodeKind.pebble: _Layer(_geo(ResourceMeshes.pebble(seed: 1)), _lit),
      NodeKind.flint:
          _Layer(_geo(ResourceMeshes.pebble(flint: true, seed: 2)), _lit),
      NodeKind.branch: _Layer(_geo(ResourceMeshes.branch()), _lit),
    };
    _logs = _Layer(_geo(ResourceMeshes.log()), _lit, shadow: true);
    _notches = _Layer(_geo(ResourceMeshes.notch()), _lit);
    _fires = _Layer(_geo(ResourceMeshes.campfire()), _lit, shadow: true);
    _beds = _Layer(_geo(ResourceMeshes.bed()), _lit, shadow: true);
    _traps = _Layer(_geo(ResourceMeshes.trap()), _lit);
    final poolMat = UnlitMaterial()
      ..alphaMode = AlphaMode.blend
      ..baseColorFactor = vm.Vector4(1, 1, 1, 1);
    _pools = _Layer(_poolGeo(), poolMat);
    for (final l in [
      ..._small.values,
      _logs,
      _notches,
      _fires,
      _beds,
      _traps,
      _pools,
    ]) {
      root.add(l.node);
    }
    particles.root.layers = noReflection;
    for (final c in particles.root.children) {
      c.layers = noReflection;
    }
    root.add(particles.root);
    scene.add(root);
    _buildTools();
  }

  final Scene scene;
  final double Function(vm.Vector3 unitDirection) surfaceRadius;
  final Node root = Node(name: 'fase3');
  final ParticleSystem particles = ParticleSystem();
  late final PhysicallyBasedMaterial _lit;
  late final Map<NodeKind, _Layer> _small;
  late final _Layer _logs, _notches, _fires, _beds, _traps, _pools;
  final Map<String, _Layer> _drops = {};
  final Map<int, String> _dropItem = {};

  /// Pose ya subida de cada tronco (para no resubirla si no cambió).
  final Map<int, (vm.Vector3, vm.Vector3)> _logPose = {};
  final Set<int> _stumps = {};
  final Map<int, _Fire> _fireAt = {};
  final Set<int> _placedIds = {};

  double _now = 0;

  // Reusado en cada cuadro (sin basura en los bucles calientes).
  final vm.Vector3 _tmp = vm.Vector3.zero();

  // ── Nodos chicos ───────────────────────────────────────────────────

  /// Deja dibujados exactamente [want] (los que están presentes y cerca).
  void syncSmall(Map<int, ResourceNode> want) {
    for (final entry in _small.entries) {
      final layer = entry.value;
      for (final id in layer.ids.toList()) {
        final n = want[id];
        if (n == null || _kindOf(n) != entry.key) layer.remove(id);
      }
    }
    for (final n in want.values) {
      final layer = _small[_kindOf(n)];
      if (layer == null || layer.has(n.id)) continue;
      final yaw = rollOf(n.id, 9) * 2 * math.pi;
      final m = vm.Matrix4.compose(
          n.base, _orient(n.up, yaw), vm.Vector3.all(n.scale));
      layer.add(n.id, m, fadeFrom: _now);
    }
  }

  NodeKind _kindOf(ResourceNode n) => n.kind == NodeKind.pebble &&
          Yields.isFlint(rollOf(n.id, 2))
      ? NodeKind.flint
      : n.kind;

  // ── Troncos, tocones y muescas (troncos y tocones: una tanda) ──────

  /// Los tocones usan ids negativos para no chocar con los de troncos.
  static int _stumpKey(int treeId) => -1 - treeId;

  /// Pone el tronco [id] con su eje [axis] centrado en [center] (si no
  /// se movió, no hace nada).
  void showLog(int id, vm.Vector3 center, vm.Vector3 axis, double length,
      double radius) {
    final last = _logPose[id];
    if (last != null && last.$1 == center && last.$2 == axis) return;
    _logPose[id] = (center.clone(), axis.clone());
    final m = vm.Matrix4.compose(
        center,
        vm.Quaternion.fromTwoVectors(_y, axis.normalized()),
        vm.Vector3(radius, length, radius));
    _logs.has(id) ? _logs.move(id, m) : _logs.add(id, m);
  }

  void removeLog(int id) {
    _logPose.remove(id);
    _logs.remove(id);
  }

  Iterable<int> get logIds => _logPose.keys;

  void syncStumps(Map<int, Felled> stumps) {
    for (final id in _stumps.toList()) {
      if (!stumps.containsKey(id)) {
        _stumps.remove(id);
        _logs.remove(_stumpKey(id));
      }
    }
    for (final e in stumps.entries) {
      if (!_stumps.add(e.key)) continue;
      final f = e.value;
      final h = math.min(0.12, f.height * 0.2);
      _logs.add(
          _stumpKey(e.key),
          vm.Matrix4.compose(f.base + f.up * (h / 2 - 0.01), _orient(f.up),
              vm.Vector3(f.radius, h, f.radius)));
    }
  }

  /// Muescas de los árboles golpeados: [depth] 0..1, del lado [side].
  void syncNotches(
      Map<int, ({ResourceNode node, double depth, double side})> m) {
    for (final id in _notches.ids.toList()) {
      if (!m.containsKey(id)) _notches.remove(id);
    }
    for (final e in m.entries) {
      final n = e.value.node;
      final r = n.trunkRadius * n.scale;
      final dir = dirAt(n.up, e.value.side);
      final depth = (0.15 + 0.85 * e.value.depth) * r;
      // La cuña mira hacia afuera del tronco, del lado de los golpes.
      final frame =
          vm.Matrix3.columns(n.up.cross(dir)..normalize(), n.up, dir);
      final mat = vm.Matrix4.compose(
          n.base + n.up * n.hitHeight + dir * (r - depth),
          vm.Quaternion.fromRotation(frame),
          vm.Vector3(r * 1.1, r * 0.9, depth * 1.05));
      _notches.has(e.key)
          ? _notches.move(e.key, mat)
          : _notches.add(e.key, mat);
    }
  }

  // ── Objetos sueltos (una tanda por objeto) ─────────────────────────

  _Layer _dropLayer(String item) => _drops[item] ??= () {
        final l = _Layer(_geo(ResourceMeshes.item(item)), _lit);
        root.add(l.node);
        return l;
      }();

  void syncDrops(Map<int, DropRecord> drops, vm.Vector3 near, double radius) {
    final r2 = radius * radius;
    for (final id in _dropItem.keys.toList()) {
      final d = drops[id];
      if (d == null || d.position.distanceToSquared(near) > r2) {
        _drops[_dropItem.remove(id)]!.remove(id);
      }
    }
    for (final d in drops.values) {
      if (_dropItem.containsKey(d.id) ||
          d.position.distanceToSquared(near) > r2) {
        continue;
      }
      _dropItem[d.id] = d.item;
      _dropLayer(d.item).add(d.id, vm.Matrix4.translation(d.position));
    }
  }

  /// Gira y sube y baja; [pull] los que vuelan hacia el jugador.
  void animateDrops(Map<int, DropRecord> drops, Map<int, vm.Vector3> pull) {
    _dropItem.forEach((id, item) {
      final d = drops[id];
      if (d == null) return;
      final up = d.position.normalized();
      final bob = 0.012 + 0.008 * math.sin(_now * 2.5 + id);
      _tmp
        ..setFrom(pull[id] ?? d.position)
        ..addScaled(up, bob);
      _drops[item]!.move(
          id,
          vm.Matrix4.compose(
              _tmp, _orient(up, _now * 1.2 + id), vm.Vector3.all(1.6)));
    });
  }

  // ── Fogatas y lechos ───────────────────────────────────────────────

  void syncPlaced(Map<int, PlacedRecord> placed) {
    for (final id in _placedIds.toList()) {
      if (placed.containsKey(id)) continue;
      _placedIds.remove(id);
      _fires.remove(id);
      _beds.remove(id);
      _traps.remove(id);
      if (_fireAt.remove(id) != null) _pools.remove(id);
    }
    for (final p in placed.values) {
      if (!_placedIds.add(p.id)) continue;
      final m = vm.Matrix4.compose(
          p.position, _orient(p.up, p.yaw), vm.Vector3.all(1));
      if (p.type == Items.fogata) {
        _fires.add(p.id, m, fadeFrom: _now);
        _fireAt[p.id] = _Fire(p.id, p.position, p.up);
        _pools.add(p.id, _poolMatrix(p.position, p.up, FireLook.poolRadius),
            color: vm.Vector4(1, 0.6, 0.28, 0));
      } else if (p.type == Items.trampa) {
        // Trampa (fase 8): sin sombra, es chica.
        _traps.add(p.id, m, fadeFrom: _now);
      } else {
        _beds.add(p.id, m, fadeFrom: _now);
      }
      particles.dust(p.position, p.up);
    }
  }

  /// Charco de luz (§9.2): disco plano de radio 1 con alfa que baja al
  /// borde; cada fuego es una instancia escalada y orientada a su arriba.
  static MeshGeometry _poolGeo() {
    final disk = ResourceMeshes.lightPool(16);
    final normals = <double>[
      for (var k = 0; k < disk.pos.length; k += 3) ...[0, 1, 0],
    ];
    return MeshGeometry.fromArrays(
      positions: Float32List.fromList(disk.pos),
      normals: Float32List.fromList(normals),
      colors: Float32List.fromList(disk.col),
      indices: disk.idx,
      bounds:
          vm.Aabb3.minMax(vm.Vector3(-1, -0.1, -1), vm.Vector3(1, 0.1, 1)),
      retainCpuData: false,
    );
  }

  vm.Matrix4 _poolMatrix(vm.Vector3 at, vm.Vector3 up, double radius) {
    final d = at.normalized();
    return vm.Matrix4.compose(d * (surfaceRadius(d) + 0.03), _orient(up),
        vm.Vector3(radius, 1, radius));
  }

  // ── Herramientas en la mano y vista de 1ª persona ──────────────────

  late final Node axeInHand, torchInHand, viewArm, viewAxe, viewTorch;
  late final Node torchFlameAnchor;

  void _buildTools() {
    final axe = _geo(ResourceMeshes.axe());
    final torch = _geo(ResourceMeshes.torch());
    Node tool(String name, MeshGeometry g, Material m) =>
        Node(name: name, mesh: Mesh(g, m))
          ..shadowCastingMode = ShadowCastingMode.off
          ..layers = noReflection;
    axeInHand = tool('hacha', axe, _lit)
      ..position = vm.Vector3(0, -0.044, 0)
      ..visible = false;
    torchInHand = tool('antorcha', torch, _lit)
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
    viewArm.add(tool(
        'antebrazo',
        CapsuleGeometry(
            radius: 0.0095, height: 0.05, radialSegments: 8, capRings: 2),
        skin));
    viewAxe = tool('hacha-vista', axe, _lit)
      ..position = vm.Vector3(0, -0.03, 0);
    viewArm.add(viewAxe);
    viewTorch = tool('antorcha-vista', torch, _lit)..visible = false;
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

  void showGhost(
      String? type, vm.Vector3 at, vm.Vector3 up, double yaw, bool ok) {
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
      _ghost = Node(
          name: 'fantasma',
          mesh: Mesh(_geo(mesh), ok ? _ghostGood : _ghostBad))
        ..shadowCastingMode = ShadowCastingMode.off
        ..layers = noReflection;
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
    for (final l in _small.values) {
      l.fade(_now);
    }
    _fires.fade(_now);
    _beds.fade(_now);
    // Fuego de las fogatas cercanas (lejos no se emite nada).
    final glow = 0.25 + 0.75 * night;
    for (final f in _fireAt.values) {
      if (f.at.distanceToSquared(camera) > 60 * 60) continue;
      final flick = FireLook.flicker(_now + f.at.x);
      _pools.color(
          f.id, vm.Vector4(1, 0.6, 0.28, FireLook.poolAlpha * glow * flick));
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

  /// El charco de luz de la antorcha (se mueve con el jugador): una
  /// instancia más de la tanda de charcos.
  static const _torchPoolId = -1;
  void torchPool(vm.Vector3? at, vm.Vector3 up, double night) {
    if (at == null) {
      _pools.remove(_torchPoolId);
      return;
    }
    final m = _poolMatrix(at, up, FireLook.torchRadius);
    _pools.has(_torchPoolId)
        ? _pools.move(_torchPoolId, m)
        : _pools.add(_torchPoolId, m);
    _pools.color(
        _torchPoolId,
        vm.Vector4(
            1,
            0.62,
            0.3,
            FireLook.poolAlpha *
                0.8 *
                (0.25 + 0.75 * night) *
                FireLook.flicker(_now * 1.3)));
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
      1 +
      0.07 * math.sin(t * 6.3 * 2 * math.pi / 6) +
      0.05 * math.sin(t * 8.7 * 2 * math.pi / 6 + 1.3);
}
