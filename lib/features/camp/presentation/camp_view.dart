import 'dart:io';
import 'dart:math' as math;
import 'dart:typed_data';

import 'package:flutter_scene/scene.dart' hide ParticleSystem;
import 'package:vector_math/vector_math.dart' as vm;

import '../../../app/render_layers.dart';
import '../../combat/data/arrow_mesh.dart';
import '../../combat/domain/bow_tiers.dart';
import '../../combat/presentation/body_weapon.dart';
import '../../inventory/domain/item_catalog.dart';
import '../../mount/data/mesh_arrays.dart';
import '../../player/domain/traveler_body.dart';
import '../../resources/data/glow_meshes.dart';
import '../../liquid/domain/bucket_slosh.dart';
import '../../liquid/domain/liquid_items.dart';
import '../../resources/data/resource_meshes.dart';
import '../../resources/domain/chopping.dart';
import '../../resources/domain/drop_fall.dart';
import '../../resources/domain/glow_lights.dart';
import '../../resources/domain/night_glow.dart';
import '../../resources/domain/notch_voxels.dart';
import '../../resources/domain/pickup_feedback.dart';
import '../../resources/domain/planted_trees.dart';
import '../../resources/domain/resource_nodes.dart';
import '../../resources/domain/tree_chop.dart';
import '../../resources/domain/world_authority.dart';
import '../../resources/domain/world_changes.dart';
import '../../resources/presentation/particles.dart';
import '../../scenery/data/rock_break.dart';
import '../../scenery/presentation/scenery_renderer.dart';
import '../../scenery/presentation/tree_cut_view.dart';
import '../../sky/domain/cloud_field.dart';
import '../../vegetation/domain/grass_wind.dart';
import '../../world/domain/render_quality.dart';
import '../data/ground_decal_mesh.dart';
import '../domain/local_lights.dart';
import 'scenery_logs.dart';

final _y = vm.Vector3(0, 1, 0);

/// Un árbol a medio talar: la hondura, el lado y la altura de la grieta
/// que se está golpeando (el dibujo de respaldo solo sabe de esa), las
/// mordidas de todas y cuántos golpes lleva.
typedef ChoppedTree = ({
  ResourceNode node,
  double depth,
  double side,
  double height,
  List<ChopBite> bites,
  int hits,
});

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

/// Un objeto recogido volando a la mano.
class _Flight {
  _Flight(this.id, this.item, this.layer, this.from, this.up);
  final int id;
  final String item;
  final _Layer layer;
  final vm.Vector3 from, up;
  double t = 0;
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
    _voxels = _Layer(_geo(ResourceMeshes.voxel()), _lit);
    _fires = _Layer(_geo(ResourceMeshes.campfire()), _lit, shadow: true);
    _beds = _Layer(_geo(ResourceMeshes.bed()), _lit, shadow: true);
    _traps = _Layer(_geo(ResourceMeshes.trap()), _lit);
    _sprouts = _Layer(_geo(ResourceMeshes.sprout()), _lit);
    final poolMat = UnlitMaterial()
      ..alphaMode = AlphaMode.blend
      ..baseColorFactor = vm.Vector4(1, 1, 1, 1);
    _pools = _Layer(_poolGeo(), poolMat);
    _buildGlow();
    for (final l in [
      ..._glowBody.values,
      ..._glowTop.values,
      _glowPools,
      _cavePools,
      _glowHalos,
      _flies,
      _flyHalos,
      ..._small.values,
      _logs,
      _notches,
      _voxels,
      _fires,
      _beds,
      _traps,
      _sprouts,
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
  late final _Layer _logs, _notches, _voxels, _fires, _beds, _traps, _pools;

  /// Los brotes de los árboles plantados (`recursos.md` §5.16).
  late final _Layer _sprouts;

  /// Deja dibujados exactamente estos brotes (id → matriz, con su tamaño
  /// ya puesto): los que siguen solo se mueven.
  void syncSprouts(Map<int, vm.Matrix4> want) {
    for (final id in _sprouts.ids.toList()) {
      if (!want.containsKey(id)) _sprouts.remove(id);
    }
    want.forEach((id, m) {
      if (_sprouts.has(id)) {
        _sprouts.move(id, m);
      } else {
        _sprouts.add(id, m);
      }
    });
  }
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
      final m = vm.Matrix4.compose(n.base, _orient(n.up, yaw),
          vm.Vector3.all(n.scale * _smallScale(n.kind)));
      layer.add(n.id, m, fadeFrom: _now);
    }
    _syncGlow(want);
  }

  // ── Lo que brilla de noche (`scenery_v2.md` §21) ───────────────────

  late final Map<GlowSpecies, _Layer> _glowBody, _glowTop;
  late final Map<GlowSpecies, PhysicallyBasedMaterial> _glowMat;
  late final _Layer _glowPools, _cavePools, _glowHalos, _flies, _flyHalos;
  late final UnlitMaterial _glowPoolMat, _cavePoolMat;

  /// La cámara del último cuadro (los halos la miran de frente).
  final vm.Vector3 _cam = vm.Vector3.zero();

  /// Las plantas de luz a menos de [haloRange] (más que las que se
  /// dibujan enteras): su halo se ve de lejos (§21.1).
  final Map<int, ResourceNode> _haloNodes = {};
  static const haloRange = 40.0;

  /// Para medir (`cuevas_v2.md` §12): sin halos; sin las luces de las
  /// plantas (`ALAS_SIN_LUZ_HONGOS=1`).
  static bool debugNoHalos = false;

  /// Sin luciérnagas (tomas en las que su parpadeo sobre el pasto molesta).
  static bool noFlies = false;
  static bool debugNoGlowLights =
      Platform.environment['ALAS_SIN_LUZ_HONGOS'] == '1';

  /// Donde puede haber un enjambre (ids de las matas y las plantas de
  /// luz cercanas que lo tienen), y los enjambres vivos.
  final Map<int, (vm.Vector3, vm.Vector3)> _swarmSpots = {};
  final Map<int, FireflySwarm> _swarms = {};
  double _swarmPickAt = -10;
  final List<int> _activeSwarms = [];

  /// Enjambres a la vez según la calidad (Baja: ninguno).
  static int swarmsFor(QualityMode q) => switch (q) {
        QualityMode.low => 0,
        QualityMode.medium => 3,
        _ => 5,
      };

  static const _fliesMax = 5 * 6;

  /// Las plantas de luz cercanas agrupadas en luces de verdad
  /// (`lighting.md`, «Luz de verdad»); se arman al cambiar lo cercano.
  List<GlowCluster> _glowClusters = const [];
  final Map<int, GlowLightKey> _glowKeys = {};

  /// Cada enjambre activo: el centro de lo que alumbra y cuánto.
  final Map<int, (vm.Vector3, double)> _swarmGlow = {};
  final Map<int, SwarmLightKey> _swarmKeys = {};

  void _buildGlow() {
    _glowBody = {};
    _glowTop = {};
    _glowMat = {};
    for (final s in GlowSpecies.values) {
      final m = GlowMeshes.of(s);
      _glowBody[s] = _Layer(_geo(m.body), _lit);
      final mat = PhysicallyBasedMaterial()
        ..baseColorFactor = vm.Vector4(1, 1, 1, 1)
        ..roughnessFactor = 0.7
        ..emissiveFactor = vm.Vector4(0, 0, 0, 1);
      _glowMat[s] = mat;
      _glowTop[s] = _Layer(_geo(m.glow), mat);
    }
    _glowPoolMat = UnlitMaterial()
      ..alphaMode = AlphaMode.blend
      ..baseColorFactor = vm.Vector4(1, 1, 1, 0);
    _glowPools = _Layer(_poolGeo(), _glowPoolMat);
    // Los de cueva (§21.4), siempre encendidos.
    _cavePoolMat = UnlitMaterial()
      ..alphaMode = AlphaMode.blend
      ..baseColorFactor = vm.Vector4(1, 1, 1, 0.32);
    _cavePools = _Layer(_poolGeo(), _cavePoolMat);
    UnlitMaterial glowMat() => UnlitMaterial()
      ..alphaMode = AlphaMode.blend
      ..baseColorFactor = vm.Vector4(1, 1, 1, 1);
    // El halo de cada planta: el disco del charco, de frente a la cámara.
    _glowHalos = _Layer(_poolGeo(), glowMat());
    _flies = _Layer(_geo(ResourceMeshes.flame()), glowMat());
    _flyHalos = _Layer(_poolGeo(), glowMat());
    for (var i = 0; i < _fliesMax; i++) {
      _flies.add(-1 - i, vm.Matrix4.zero(), color: vm.Vector4.zero());
      _flyHalos.add(-1 - i, vm.Matrix4.zero(), color: vm.Vector4.zero());
    }
    _flies.node.visible = false;
    _flyHalos.node.visible = false;
  }

  void _syncGlow(Map<int, ResourceNode> want) {
    for (final s in GlowSpecies.values) {
      for (final layer in [_glowBody[s]!, _glowTop[s]!]) {
        for (final id in layer.ids.toList()) {
          final n = want[id];
          if (n == null || n.kind != NodeKind.glowPlant) layer.remove(id);
        }
      }
    }
    for (final pools in [_glowPools, _cavePools]) {
      for (final id in pools.ids.toList()) {
        if (!want.containsKey(id)) pools.remove(id);
      }
    }
    _swarmSpots.clear();
    for (final n in want.values) {
      if (n.kind == NodeKind.tallGrass && rollOf(n.id, 13) < 0.12) {
        _swarmSpots[n.id] = (n.base, n.up);
      }
      if (n.kind != NodeKind.glowPlant) continue;
      if (rollOf(n.id, 13) < 0.6) _swarmSpots[n.id] = (n.base, n.up);
      final s = GlowSpecies.of(n.species);
      final body = _glowBody[s]!;
      if (body.has(n.id)) continue;
      final yaw = rollOf(n.id, 9) * 2 * math.pi;
      final m = vm.Matrix4.compose(
          n.base, _orient(n.up, yaw), vm.Vector3.all(n.scale));
      body.add(n.id, m, fadeFrom: _now);
      _glowTop[s]!.add(n.id, m, fadeFrom: _now);
      // Charco falso de luz (sin luces de verdad): un disco tenue sobre
      // el pasto.
      final g = s.glow;
      (s.alwaysOn ? _cavePools : _glowPools).add(
          n.id,
          vm.Matrix4.compose(n.base + n.up * 0.02, _orient(n.up, 0),
              vm.Vector3.all(1.1 * n.scale * math.max(s.halo, 0.6))),
          color: vm.Vector4(g.x, g.y, g.z, 1));
    }
    _glowClusters = GlowLights.cluster([
      for (final n in want.values)
        if (n.kind == NodeKind.glowPlant)
          (
            id: n.id,
            base: n.base,
            up: n.up,
            species: GlowSpecies.of(n.species),
            scale: n.scale,
          ),
    ]);
    _glowKeys.removeWhere(
        (id, _) => !_glowClusters.any((c) => c.key == id));
  }

  /// Los grupos de plantas de luz cercanos (para las fotos).
  List<GlowCluster> get glowClusters => _glowClusters;

  /// Pide las luces de verdad de las plantas de luz (agrupadas) y de los
  /// enjambres de luciérnagas (`lighting.md`, «Luz de verdad»). [k]: el
  /// brillo de noche de las plantas de la superficie (las de cueva
  /// siempre); [quality] Baja: solo las de cueva.
  void glowLights(LocalLightPicker lights, double k, QualityMode quality) {
    if (debugNoGlowLights) return;
    for (final c in _glowClusters) {
      final kk = c.alwaysOn ? 1.0 : (quality == QualityMode.low ? 0.0 : k);
      if (kk < 0.01) continue;
      final pulse = 0.92 + 0.08 * math.sin(_now * 0.7 + c.key % 13);
      lights.ask(_glowKeys[c.key] ??= GlowLightKey(c.key))
        ..position.setFrom(c.position)
        ..range = c.range
        ..color.setFrom(c.color)
        ..intensity = c.intensity * kk * pulse
        ..weight = c.intensity * kk;
    }
    if (!_flies.node.visible) return;
    for (final e in _swarmGlow.entries) {
      final sw = _swarms[e.key];
      if (sw == null) continue;
      final (at, sum) = e.value;
      lights.ask(_swarmKeys[e.key] ??= SwarmLightKey(e.key))
        ..position.setFrom(at)
        ..range = 4.5
        ..color.setValues(1.0, 0.8, 0.38)
        ..intensity = (0.6 + 1.2 * sum) * _flyNight
        ..weight = (0.6 + 0.25 * sw.count) * _flyNight;
    }
  }

  /// Las plantas de luz a menos de [haloRange] (la lista la arma quien
  /// recorre el mundo): las que tienen halo.
  void syncGlowFar(Iterable<ResourceNode> plants) {
    final keep = <int>{};
    for (final n in plants) {
      if (n.kind != NodeKind.glowPlant) continue;
      keep.add(n.id);
      if (_haloNodes.containsKey(n.id)) continue;
      _haloNodes[n.id] = n;
      final g = GlowSpecies.of(n.species).glow;
      _glowHalos.add(n.id, vm.Matrix4.zero(),
          color: vm.Vector4(g.x, g.y, g.z, 0));
    }
    for (final id in _haloNodes.keys.toList()) {
      if (keep.contains(id)) continue;
      _haloNodes.remove(id);
      _glowHalos.remove(id);
    }
  }

  /// Lo de noche: el brillo de las plantas (con el fundido del atardecer
  /// que ya trae [night]) y las luciérnagas alrededor de [traveler].
  void updateNight(double dt, vm.Vector3 traveler, double night,
      {QualityMode quality = QualityMode.auto}) {
    final k = GlowPlants.strength(night);
    for (final s in GlowSpecies.values) {
      _glowBody[s]!.fade(_now);
      _glowTop[s]!.fade(_now);
      final e = s.glow *
          (2.2 * s.bright * (s.alwaysOn ? 1.0 : k) * GlowPlants.pulse(s, _now));
      _glowMat[s]!.emissiveFactor = vm.Vector4(e.x, e.y, e.z, 1);
    }
    final pools = quality != QualityMode.low && k > 0.01;
    _glowPools.node.visible = pools && _glowPools.ids.isNotEmpty;
    if (pools) _glowPoolMat.baseColorFactor = vm.Vector4(1, 1, 1, 0.34 * k);
    _cavePools.node.visible =
        quality != QualityMode.low && _cavePools.ids.isNotEmpty;
    _updateHalos(k);
    _updateFlies(dt, traveler, k, swarmsFor(quality));
  }

  final vm.Matrix4 _flyM = vm.Matrix4.zero();
  final vm.Vector4 _flyC = vm.Vector4.zero();
  final vm.Vector3 _toCam = vm.Vector3.zero(), _glowAt = vm.Vector3.zero();
  static final vm.Vector3 _yAxis = vm.Vector3(0, 1, 0);

  /// Pone un disco de frente a la cámara en [at], de radio [r].
  void _billboard(vm.Vector3 at, double r) {
    _toCam
      ..setFrom(_cam)
      ..sub(at);
    if (_toCam.length2 < 1e-8) _toCam.setValues(0, 1, 0);
    _toCam.normalize();
    _flyM.setFromTranslationRotationScale(
        at, vm.Quaternion.fromTwoVectors(_yAxis, _toCam), vm.Vector3.all(r));
  }

  /// El halo de cada planta de luz: un disco suave de frente, que crece
  /// un poco con la distancia para que se vea a 15–30 u (§21.1).
  void _updateHalos(double k) {
    if (_haloNodes.isEmpty || debugNoHalos) {
      _glowHalos.node.visible = false;
      return;
    }
    var any = false;
    // En una caverna son cientos: los de más de [haloNear] u se rehacen
    // uno de cada 3 cuadros (giran y laten despacio a esa distancia).
    _haloFrame = (_haloFrame + 1) % 3;
    for (var i = 0; i < _glowHalos.ids.length; i++) {
      final n = _haloNodes[_glowHalos.ids[i]];
      if (n == null) continue;
      final s = GlowSpecies.of(n.species);
      _glowAt
        ..setFrom(n.up)
        ..scale(0.16 * n.scale)
        ..add(n.base);
      final d2 = _glowAt.distanceToSquared(_cam);
      if (d2 > haloNear * haloNear && i % 3 != _haloFrame) {
        any = true;
        continue;
      }
      final kk = (s.alwaysOn ? 1.0 : k) * GlowPlants.pulse(s, _now);
      if (kk < 0.01) {
        _flyM.setZero();
        _glowHalos.mesh.setInstanceTransform(i, _flyM);
        continue;
      }
      any = true;
      final d = math.sqrt(d2);
      _billboard(_glowAt, (0.5 + 0.035 * d) * n.scale * s.halo);
      final g = s.glow;
      // Lejos, algo más opaco (el disco es más chico en pantalla); el
      // resplandor chico (halo < 1) va más tenue.
      final a = kk *
          (0.7 + 0.25 * (d / haloRange).clamp(0.0, 1.0)) *
          (s.halo < 1 ? 0.6 : 1.0);
      _flyC.setValues(g.x, g.y, g.z, a);
      _glowHalos.mesh
        ..setInstanceTransform(i, _flyM)
        ..setInstanceColor(i, _flyC);
    }
    _glowHalos.node.visible = any;
  }

  double _flyNight = 0;

  /// Hasta dónde se rehace el halo en cada cuadro (u).
  static const haloNear = 10.0;
  int _haloFrame = 0;

  void _updateFlies(double dt, vm.Vector3 traveler, double k, int maxSwarms) {
    if (k < 0.02 || maxSwarms == 0 || noFlies) {
      if (_flies.node.visible) {
        _flies.node.visible = false;
        _flyHalos.node.visible = false;
        _swarms.clear();
        _activeSwarms.clear();
        _swarmGlow.clear();
      }
      return;
    }
    // Una vez por segundo: los enjambres más cercanos (a menos de 35 u).
    if (_now - _swarmPickAt > 1) {
      _swarmPickAt = _now;
      final near = _swarmSpots.entries
          .where((e) => e.value.$1.distanceToSquared(traveler) < 35 * 35)
          .toList()
        ..sort((a, b) => a.value.$1
            .distanceToSquared(traveler)
            .compareTo(b.value.$1.distanceToSquared(traveler)));
      _activeSwarms
        ..clear()
        ..addAll(near.take(maxSwarms).map((e) => e.key));
      _swarms.removeWhere((id, _) => !_activeSwarms.contains(id));
      for (final id in _activeSwarms) {
        final (at, up) = _swarmSpots[id]!;
        // De 3 a 6 por enjambre (tirada del id).
        _swarms[id] ??= FireflySwarm(at.clone(), up.clone(), id & 0x3FFFFFFF,
            count: FireflySwarm.countFor(rollOf(id, 17)));
      }
      _swarmGlow.removeWhere((id, _) => !_swarms.containsKey(id));
      _swarmKeys.removeWhere((id, _) => !_swarms.containsKey(id));
    }
    _flyNight = k;
    _flies.node.visible = true;
    _flyHalos.node.visible = true;
    var slot = 0;
    for (final id in _activeSwarms) {
      final sw = _swarms[id];
      if (sw == null) continue;
      sw.advance(dt, traveler);
      final glow = _swarmGlow[id];
      final at = glow?.$1 ?? vm.Vector3.zero();
      _swarmGlow[id] = (at, sw.glowCenter(at));
      for (final f in sw.flies) {
        if (slot >= _fliesMax) break;
        final b = sw.brightness(f) * k;
        // El punto: chico y cálido.
        _flyM
          ..setIdentity()
          ..setTranslation(f.position)
          ..scaleByDouble(0.028, 0.028, 0.028, 1);
        _flyC.setValues(1.0, 0.9, 0.45, b);
        _flies.mesh
          ..setInstanceTransform(slot, _flyM)
          ..setInstanceColor(slot, _flyC);
        // Su halo: se lee de lejos.
        final d = f.position.distanceTo(_cam);
        _billboard(f.position, 0.14 + 0.014 * d);
        _flyC.setValues(1.0, 0.82, 0.35, b * 0.9);
        _flyHalos.mesh
          ..setInstanceTransform(slot, _flyM)
          ..setInstanceColor(slot, _flyC);
        slot++;
      }
    }
    _flyM.setZero();
    for (var i = slot; i < _fliesMax; i++) {
      _flies.mesh.setInstanceTransform(i, _flyM);
      _flyHalos.mesh.setInstanceTransform(i, _flyM);
    }
  }

  /// Guijarros y ramas a la escala del viajero (×1,8, `recursos.md`
  /// §2.1): ×1,5 para que se lean sin verse gigantes.
  static double _smallScale(NodeKind k) => switch (k) {
        NodeKind.pebble || NodeKind.flint || NodeKind.branch => 1.5,
        _ => 1.0,
      };

  // ── Mecida de las matas (`recursos.md` §2.1) ───────────────────────

  final vm.Vector3 _windTip = vm.Vector3.zero(),
      _swayUp = vm.Vector3.zero(),
      _swayPos = vm.Vector3.zero();
  final vm.Matrix4 _swayM = vm.Matrix4.zero();
  final Set<int> _swaying = {};
  double _swayAt = 0;

  /// Mece las matas de pasto alto cercanas con el mismo viento y reloj
  /// que el prado ([time]: `WorldGame.worldTime`). Inclina la mata con
  /// una cizalla: la base queda y la punta se corre. Solo a menos de
  /// 25 u (lejos no se nota) y a 30 Hz; sin reservas por cuadro.
  void swayGrass(vm.Vector3 camera, double time) {
    if (_now - _swayAt < 1 / 30) return;
    _swayAt = _now;
    final layer = _small[NodeKind.tallGrass];
    if (layer == null || layer.ids.isEmpty) return;
    const range2 = 25.0 * 25.0;
    // El tope de la mata es más alto que una brizna del prado: se mece un
    // poco más (×1,5) para que acompañe la ola.
    const k = 1.5 / ResourceMeshes.tallGrassTop;
    for (var i = 0; i < layer.ids.length; i++) {
      final id = layer.ids[i];
      if (layer.born.containsKey(id)) continue;
      final m = layer.full[i];
      _swayPos.setValues(m[12], m[13], m[14]);
      final near = _swayPos.distanceToSquared(camera) < range2;
      if (!near) {
        if (_swaying.remove(id)) layer.mesh.setInstanceTransform(i, m);
        continue;
      }
      _swaying.add(id);
      _swayUp.setValues(m[4], m[5], m[6]);
      final s = _swayUp.length;
      if (s < 1e-9) continue;
      _swayUp.scale(1 / s);
      GrassWind.tipOffset(_swayPos, _swayUp, CloudField.wind, time, _windTip);
      _swayM.setFrom(m);
      // Columna Y (el eje de la mata, con su escala) + la punta corrida.
      _swayM[4] += _windTip.x * k * s;
      _swayM[5] += _windTip.y * k * s;
      _swayM[6] += _windTip.z * k * s;
      layer.mesh.setInstanceTransform(i, _swayM);
    }
  }

  // ── Lo recogido vuela a la mano (`recursos.md` §5.9) ───────────────

  final List<_Flight> _flights = [];
  int _flightId = 0;

  /// El objeto [item] sale de [from] (con [up] arriba) y vuela a la mano
  /// (la da [update] cada cuadro). Al llegar late un destello.
  void flyPickup(String item, vm.Vector3 from, vm.Vector3 up) {
    if (_flights.length >= 6) return;
    final id = -1000000 - (_flightId++ % 100000);
    final layer = _dropLayer(item);
    final m = vm.Matrix4.compose(from, _orient(up), vm.Vector3.all(0.001));
    layer.add(id, m);
    _flights.add(_Flight(id, item, layer, from.clone(), up.clone()));
  }

  final vm.Vector3 _flyAt = vm.Vector3.zero();

  /// Avanza los vuelos hacia [hand]. Devuelve cuántos llegaron en este
  /// cuadro (para el gesto, el destello y el sonido).
  int _stepFlights(double dt, vm.Vector3? hand) {
    var arrived = 0;
    for (var i = _flights.length - 1; i >= 0; i--) {
      final f = _flights[i];
      f.t += dt;
      final to = hand ?? f.from;
      if (PickupFlight.done(f.t)) {
        f.layer.remove(f.id);
        _flights.removeAt(i);
        particles.glint(to, f.up);
        onPickupArrived?.call(f.item);
        arrived++;
        continue;
      }
      PickupFlight.position(f.t, f.from, to, f.up, _flyAt);
      final s = PickupFlight.scale(f.t) * TravelerBody.scale * 0.8;
      f.layer.move(
          f.id,
          vm.Matrix4.compose(_flyAt, _orient(f.up, f.t * 9),
              vm.Vector3.all(s)));
    }
    return arrived;
  }

  /// Llegaron a la mano en el último [update].
  int arrivedPickups = 0;

  /// Cada objeto que llega a la mano (el enganche del sonido).
  void Function(String item)? onPickupArrived;

  NodeKind _kindOf(ResourceNode n) => n.kind == NodeKind.pebble &&
          Yields.isFlint(rollOf(n.id, 2))
      ? NodeKind.flint
      : n.kind;

  // ── Troncos, tocones y muescas (troncos y tocones: una tanda) ──────

  /// Los tocones usan ids negativos para no chocar con los de troncos.
  static int _stumpKey(int treeId) => -1 - treeId;

  /// Troncos y tocones genéricos con el material de la escenografía
  /// (§5.11.5): la misma luz de noche que los árboles. Del mundo que se ve
  /// ahora; sin escenografía (pruebas), el PBR de [_logs].
  SceneryLogs? _sceneryLogs;
  SceneryRenderer? _sceneryLogsOf;

  SceneryLogs? get _logsLit {
    final r = SceneryRenderer.current;
    if (!identical(r, _sceneryLogsOf)) {
      _sceneryLogs?.dispose();
      _sceneryLogs = r == null ? null : SceneryLogs(r.cuts.material, root);
      _sceneryLogsOf = r;
      // Lo puesto con el material anterior se vuelve a poner.
      _logPose.clear();
      _stumps.clear();
    }
    return _sceneryLogs;
  }

  bool _logHas(int id) => _logsLit?.has(id) ?? _logs.has(id);

  void _logPut(int id, vm.Matrix4 m, {vm.Vector4? color}) {
    final lit = _logsLit;
    if (lit == null) {
      _logs.has(id) ? _logs.move(id, m) : _logs.add(id, m, color: color);
      return;
    }
    if (_logs.has(id)) _logs.remove(id);
    lit.put(id, m, tone: color?.rgb.clone()?..divide(logBark));
  }

  void _logRemove(int id) {
    _sceneryLogs?.remove(id);
    if (_logs.has(id)) _logs.remove(id);
  }

  /// Pone el tronco [id] con su eje [axis] centrado en [center] (si no
  /// se movió, no hace nada). Con [record] de un árbol que se acaba de
  /// talar, lo que cae es **el mismo árbol** (`recursos.md` §5.11): su
  /// copia cortada sigue la pose del tronco y la copa se deshace al tocar
  /// el suelo; el tronco genérico solo queda para los ya caídos de antes.
  /// [fade]: el fundido de salida del que nadie tocó (1 entero … 0;
  /// `rendimiento.md` §9.6), en escala como el de entrada.
  void showLog(int id, vm.Vector3 center, vm.Vector3 axis, double length,
      double radius, {LogRecord? record, double fade = 1}) {
    if (record != null &&
        _treeTop(id, record, center, axis, length, fade: fade)) {
      _logRemove(id);
      _logPose[id] = (center.clone(), axis.clone());
      return;
    }
    final last = _logPose[id];
    if (last != null &&
        last.$1 == center &&
        last.$2 == axis &&
        (_logFade[id] ?? 1) == fade) {
      return;
    }
    _logPose[id] = (center.clone(), axis.clone());
    if (fade < 1) {
      _logFade[id] = fade;
    } else {
      _logFade.remove(id);
    }
    final k = math.max(fade, 0.001);
    final m = vm.Matrix4.compose(
        center,
        vm.Quaternion.fromTwoVectors(_y, axis.normalized()),
        vm.Vector3(radius * k, length * k, radius * k));
    _logPut(id, m);
  }

  /// La escala del fundido de salida de cada tronco que se está yendo.
  final Map<int, double> _logFade = {};

  void removeLog(int id) {
    _logPose.remove(id);
    _logFade.remove(id);
    _logRemove(id);
    final tree = _logTree.remove(id);
    if (tree != null) {
      SceneryRenderer.current?.cuts.dropTop(tree);
      _topFrom.remove(tree);
    }
  }

  // ── La tala en la misma malla (`recursos.md` §5.11) ───────────────

  /// El árbol de cada tronco que se dibuja con la copia del árbol.
  final Map<int, int> _logTree = {};

  /// Por árbol talado: el punto del corte y su arriba al caer, y cuándo
  /// la punta llegó al suelo (para deshacer la copa).
  final Map<int, (vm.Vector3, vm.Vector3)> _topFrom = {};
  final Map<int, double> _landedAt = {};

  /// Lo de arriba del árbol cortado sigue al tronco [id]. False si no hay
  /// copia (un tronco de antes, o el árbol no está cargado).
  bool _treeTop(int id, LogRecord l, vm.Vector3 center, vm.Vector3 axis,
      double length, {double fade = 1}) {
    final cuts = SceneryRenderer.current?.cuts;
    if (cuts == null || l.short) return false;
    final tree = l.tree;
    if (!cuts.hasTop(tree)) {
      // Recién talado (cae ahora): se parte la copia por la grieta.
      final fall = l.fall;
      if (fall == null || l.settled || _topFrom.containsKey(tree)) {
        return false;
      }
      final from = l.center - l.axis * (length / 2);
      final up = l.axis.normalized();
      if (!cuts.fell(tree,
          sideWorld: fall,
          cutPoint: from,
          radiusWorld: l.radius,
          bites: _bitesOf(up, l.bites))) {
        return false;
      }
      _topFrom[tree] = (from, up);
    }
    final origin = _topFrom[tree];
    if (origin == null) return false;
    _logTree[id] = tree;
    final (from, up) = origin;
    final bottom = center - axis.normalized() * (length / 2);
    cuts.poseTop(tree, from, up, bottom, axis,
        fade: fade, fadeCenter: center);
    // La copa toca el suelo (o el tronco ya está tendido): «pum», se
    // deshace en un estallido de hojas y queda solo el tronco
    // (`recursos.md` §5.11.1). Las hojas que se recogen son el botín.
    if (!_landedAt.containsKey(tree)) {
      final crown = cuts.crown(tree);
      var down = axis.normalized().dot(up) < 0.35;
      if (crown != null && !down) {
        final dir = crown.center.normalized();
        final above = crown.center.length - surfaceRadius(dir);
        down = above < crown.radius * 0.6;
      }
      if (down) {
        _landedAt[tree] = _now;
        if (crown != null) {
          final up2 = crown.center.normalized();
          particles
            ..leaves(crown.center, crown.radius * 0.7, up2, 14)
            ..chips(crown.center, up2, up2,
                color: vm.Vector3(0.3, 0.5, 0.2),
                count: 24,
                speed: 1.2,
                size: 3.5);
        }
        // Queda solo el tronco (§5.11.2): la copia del árbol (ramas y
        // copa) se va y el tronco del largo del fuste sigue al cuerpo
        // que cae.
        cuts.dropTop(tree);
        return false;
      }
    }
    return true;
  }

  Iterable<int> get logIds => _logPose.keys;

  void syncStumps(Map<int, Felled> stumps) {
    final cuts = SceneryRenderer.current?.cuts;
    for (final id in _stumps.toList()) {
      if (!stumps.containsKey(id)) {
        _stumps.remove(id);
        _logRemove(_stumpKey(id));
        cuts?.dropStump(id);
      }
    }
    for (final e in stumps.entries) {
      // El tocón de la misma malla (§5.11), si lo hay; si no, el genérico.
      if (cuts != null && cuts.hasStump(e.key)) {
        if (_stumps.add(e.key) || _logHas(_stumpKey(e.key))) {
          _logRemove(_stumpKey(e.key));
        }
        continue;
      }
      if (!_stumps.add(e.key)) continue;
      final f = e.value;
      final h = f.cutHeight;
      _logPut(
          _stumpKey(e.key),
          vm.Matrix4.compose(f.base + f.up * (h / 2 - 0.01), _orient(f.up),
              vm.Vector3(f.radius, h, f.radius)),
          // El quemado, chamuscado (`fuego.md` §7.1).
          color: f.burned ? vm.Vector4(0.16, 0.13, 0.11, 1) : null);
    }
  }

  /// Las mordidas de un árbol con su arriba [up], para `TreeCutView`.
  static List<CutBite> _bitesOf(vm.Vector3 up, List<ChopBite> bites) => [
        for (final b in bites)
          (side: dirAt(up, b.angle), height: b.height, depth: b.depth),
      ];

  /// Los árboles golpeados y sus grietas (`golpes_reales.md` §2), donde
  /// entró el filo de cada golpe.
  void syncNotches(
      Map<int, ChoppedTree> m) {
    // Las grietas se tallan en el mismo tronco (`recursos.md` §5.11). La
    // cuña oscura y la franja de cubitos de antes solo quedan si no hay
    // copia.
    final cuts = SceneryRenderer.current?.cuts;
    if (cuts != null) {
      for (final id in _notched.toList()) {
        if (m.containsKey(id)) continue;
        // Curada (60 s sin golpes): vuelve el árbol de la escenografía.
        // Talada (ya tiene tocón: `syncStumps` va antes): la copia sigue,
        // y la parte el tronco que cae (`showLog`).
        _notched.remove(id);
        if (_stumps.contains(id) || _topFrom.containsKey(id)) continue;
        cuts.forget(id);
      }
      final rest = <int, ChoppedTree>{};
      for (final e in m.entries) {
        final n = e.value.node;
        final before = _notchHits[e.key];
        if (cuts.notch(e.key, _bitesOf(n.up, e.value.bites),
            radiusWorld: n.trunkRadius * n.scale)) {
          _notched.add(e.key);
          // Lo que salta del corte: astillas claras.
          if (before != null && e.value.hits > before) {
            final b = e.value.bites.last;
            final dir = dirAt(n.up, b.angle);
            final r = n.trunkRadius * n.scale;
            particles.chips(
                n.base + n.up * b.height + dir * r, dir, n.up,
                color: _woodLight.rgb,
                count: 3,
                speed: 0.6,
                size: (0.3 * r / 0.009).clamp(1.0, 4.0));
          }
          _notchHits[e.key] = e.value.hits;
        } else {
          rest[e.key] = e.value;
        }
      }
      _notchHits.removeWhere((id, _) => !m.containsKey(id));
      m = rest;
    }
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
          n.base + n.up * e.value.height + dir * (r - depth),
          vm.Quaternion.fromRotation(frame),
          vm.Vector3(r * 1.1, r * 0.9, depth * 1.05));
      _notches.has(e.key)
          ? _notches.move(e.key, mat)
          : _notches.add(e.key, mat);
    }
    _syncBand(m);
  }

  /// Piedras a medio picar (`recursos.md` §5.12): id → el lado (en el
  /// mundo) de cada lasca, en orden. Cada lasca nueva suelta lascas
  /// claras de piedra fresca.
  void syncRocks(Map<int, ({vm.Vector3 at, List<vm.Vector3> sides})> m) {
    final breaks = SceneryRenderer.current?.breaks;
    if (breaks == null) return;
    for (final id in _chipped.keys.toList()) {
      if (m.containsKey(id)) continue;
      _chipped.remove(id);
      // Partida: los pedazos siguen hasta que se van solos.
      if (!breaks.breaking(id)) breaks.forget(id);
    }
    for (final e in m.entries) {
      final before = _chipped[e.key];
      if (!breaks.chip(e.key, e.value.sides)) continue;
      final n = e.value.sides.length;
      if (before != null && n > before && n > 0) {
        final dir = e.value.sides.last;
        final up = e.value.at.normalized();
        final c = (breaks.stoneColor(e.key) ?? vm.Vector3.all(0.45)) *
            RockBreaker.freshTone;
        particles.chips(e.value.at, dir, up,
            color: c, count: 6, speed: 0.8, size: 2.5);
        particles.dust(e.value.at, up);
      }
      _chipped[e.key] = n;
    }
  }

  /// La piedra [id] se parte (`recursos.md` §5.12): pedazos con física,
  /// polvo y lascas.
  void breakRock(int id, List<vm.Vector3> sides) {
    final breaks = SceneryRenderer.current?.breaks;
    final at = breaks?.shatter(id, sides);
    _chipped.remove(id);
    if (at == null) return;
    final up = at.normalized();
    final c = breaks!.stoneColor(id) ?? vm.Vector3.all(0.45);
    particles
      ..dust(at, up)
      ..chips(at, up, up, color: c, count: 12, speed: 1.1, size: 3);
  }

  /// Lascas vistas de cada piedra a medio picar.
  final Map<int, int> _chipped = {};

  /// Árboles con las grietas en su propia malla, y los golpes vistos.
  final Set<int> _notched = {};
  final Map<int, int> _notchHits = {};

  // ── Franja de voxels del corte (`primera_persona.md` §5.3) ─────────

  /// Hondura con la que se armó la franja de cada árbol (para no
  /// rehacerla si no cambió) y estado de cada columna (capas que faltan).
  final Map<int, double> _bandDepth = {};
  final Map<int, int> _bandState = {};
  static final vm.Vector4 _bark = vm.Vector4(0.36, 0.25, 0.16, 1),
      _woodLight = vm.Vector4(0.86, 0.72, 0.5, 1),
      _woodDark = vm.Vector4(0.55, 0.4, 0.25, 1);

  /// 12 × 3 columnas alrededor del tronco a la altura del tajo. Cada una
  /// muestra cuántas capas faltan: 0 corteza (apenas saliente), 1 madera
  /// clara un poco hundida, 2 madera oscura al ras del corte. Al subir de
  /// estado salta un cubito de astilla. Solo se rehace al cambiar la
  /// hondura (en cada golpe), no por cuadro.
  void _syncBand(Map<int, ChoppedTree> m) {
    for (final id in _bandDepth.keys.toList()) {
      if (m.containsKey(id)) continue;
      _bandDepth.remove(id);
      for (var c = 0; c < NotchVoxels.around * NotchVoxels.rows; c++) {
        _voxels.remove((id << 6) | c);
        _bandState.remove((id << 6) | c);
      }
    }
    for (final e in m.entries) {
      final depth = e.value.depth;
      final first = !_bandDepth.containsKey(e.key);
      if (!first && _bandDepth[e.key] == depth) continue;
      _bandDepth[e.key] = depth;
      final n = e.value.node;
      final r = n.trunkRadius * n.scale;
      final side = e.value.side;
      for (var row = 0; row < NotchVoxels.rows; row++) {
        for (var a = 0; a < NotchVoxels.around; a++) {
          var state = 0;
          for (var l = 0; l < NotchVoxels.layers; l++) {
            if (NotchVoxels.missing(
                NotchVoxels.index(a, row, l), depth, side, e.key)) {
              state++;
            }
          }
          final col = row * NotchVoxels.around + a;
          final id = (e.key << 6) | col;
          final before = _bandState[id] ?? 0;
          _bandState[id] = state;
          if (!first && state == before && _voxels.has(id)) continue;
          // Radio de adentro y de afuera según lo que falta.
          final (lo, hi) = switch (state) {
            0 => (0.9, 1.08),
            1 => (0.86, 1.02),
            _ => (0.8, 1.0),
          };
          final dir = dirAt(n.up, NotchVoxels.angleOf(
              NotchVoxels.index(a, row, 0)));
          final at = n.base +
              n.up * (e.value.height + (row - 1) * 0.45 * r) +
              dir * ((lo + hi) / 2 * r);
          final frame =
              vm.Matrix3.columns(n.up.cross(dir)..normalize(), n.up, dir);
          final mat = vm.Matrix4.compose(at, vm.Quaternion.fromRotation(frame),
              vm.Vector3(0.52 * r, 0.45 * r, (hi - lo) * r));
          final color = switch (state) {
            0 => _bark,
            1 => _woodLight,
            _ => _woodDark,
          };
          if (_voxels.has(id)) {
            _voxels
              ..move(id, mat)
              ..color(id, color);
          } else {
            _voxels.add(id, mat, fadeFrom: _now, color: color);
          }
          if (!first && state > before) {
            // El cubito que se va salta como astilla grande.
            particles.chips(at + dir * (0.1 * r), dir, n.up,
                color: (state == 1 ? _bark : _woodLight).rgb,
                count: 1,
                speed: 0.5,
                size: (0.3 * r / 0.009).clamp(1.0, 4.0));
          }
        }
      }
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
        _dropSims.remove(id);
      }
    }
    for (final d in drops.values) {
      if (_dropItem.containsKey(d.id) ||
          d.position.distanceToSquared(near) > r2) {
        continue;
      }
      _dropItem[d.id] = d.item;
      _dropLayer(d.item).add(d.id, vm.Matrix4.translation(d.position));
      // Nada flota (§6.1): lo recién soltado sale con impulso y cae; lo
      // que ya estaba (al cargar o al llegar de lejos) solo cae al suelo.
      _dropSims[d.id] = _dropsPrimed && !_dropFar.contains(d.id)
          ? DropFall.thrown(d.position, d.id)
          : DropFall.resting(d.position);
    }
    _dropFar
      ..clear()
      ..addAll([
        for (final d in drops.values)
          if (!_dropItem.containsKey(d.id)) d.id,
      ]);
    _dropsPrimed = true;
  }

  /// La física de cada objeto suelto que se ve (§6.1).
  final Map<int, DropFall> _dropSims = {};

  /// Dónde se ve el suelto [id] (donde cayó, §6.1); null si no se dibuja.
  /// El imán de recoger mide desde aquí (§6.2).
  vm.Vector3? dropShownAt(int id) => _dropSims[id]?.position;

  /// Los que había lejos en la última vuelta (al acercarse no se tiran).
  final Set<int> _dropFar = {};
  bool _dropsPrimed = false;
  double _dropAcc = 0, _dropAt = 0;

  /// Cuánto sube cada malla para apoyarse con su parte de abajo.
  final Map<String, double> _dropLift = {};

  /// Dónde se ve el suelto [id] si está en el agua (lo pone el agua,
  /// `water.md` §12.11); null: no está en el agua.
  vm.Vector3? Function(int id)? dropAfloat;
  final Set<int> _dropWet = {};

  /// Caen, rebotan y se apoyan (§6.1); [pull] los que vuelan hacia el
  /// jugador. Quietos, no giran ni flotan: solo brillan.
  /// [age]: la hora del mundo, para el fundido de salida (§9.6).
  void animateDrops(
      Map<int, DropRecord> drops, Map<int, vm.Vector3> pull, double age) {
    _dropAcc = math.min(_dropAcc + (_now - _dropAt), 0.1);
    _dropAt = _now;
    const step = 1 / 120;
    while (_dropAcc >= step) {
      _dropAcc -= step;
      for (final f in _dropSims.values) {
        f.step(step, surfaceRadius);
        if (f.bouncedNow) particles.dust(f.position, f.position.normalized());
      }
    }
    // En el agua manda el agua (`water.md` §12.11): flota y lo lleva la
    // corriente, o se hunde; al salir vuelve a caer.
    final afloat = dropAfloat;
    if (afloat != null) {
      _dropSims.forEach((id, f) {
        final at = afloat(id);
        if (at != null) {
          f.position.setFrom(at);
          f.velocity.setZero();
          f.asleep = true;
          _dropWet.add(id);
        } else if (_dropWet.remove(id)) {
          f.asleep = false;
        }
      });
    }
    _dropItem.forEach((id, item) {
      final d = drops[id];
      if (d == null) return;
      final f = _dropSims[id];
      final at = pull[id] ?? f?.position ?? d.position;
      final up = at.normalized();
      final lift = _dropLift[item] ??=
          math.max(0.0, -ResourceMeshes.item(item).bounds.min.y) * 1.6;
      _tmp
        ..setFrom(at)
        ..addScaled(up, lift - (f == null ? 0 : DropFall.radius));
      // Lo que vuela a la mano no se funde.
      final k = pull.containsKey(id)
          ? 1.0
          : math.max(WorldChanges.fadeOf(d.touched, age), 0.001);
      _drops[item]!.move(
          id,
          vm.Matrix4.compose(_tmp, _orient(up, id * 2.39 + (f?.angle ?? 0)),
              vm.Vector3.all(1.6 * k)));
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
        // Sin charco plano: la alumbra una luz de verdad (§9.2).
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


  // ── Herramientas en la mano y vista de 1ª persona ──────────────────

  late final Node axeInHand, torchInHand;

  /// El hacha y la antorcha de las manos de la vista (1.ª persona,
  /// `primera_persona.md` §4), a la escala del viajero.
  late final Node handAxe, handTorch;

  /// El escudo de la mano izquierda de la vista (`combate.md` §17.2).
  late final Node handShield = Node(
    name: 'escudo-vista',
    mesh: Mesh(_geo(ResourceMeshes.shield()), _lit),
  )
    ..shadowCastingMode = ShadowCastingMode.off
    ..layers = noReflection
    ..scale = vm.Vector3.all(TravelerBody.scale);
  late final Node torchFlameAnchor;

  /// La luz de la mano de hechizos (`combate.md` §17.4): un centro claro
  /// del color del elemento y un halo grande y suave alrededor; la escala
  /// la pone la mano.
  late final UnlitMaterial _orbMat = UnlitMaterial()
    ..alphaMode = AlphaMode.blend
    ..baseColorFactor = vm.Vector4(1, 1, 1, 0.95);
  late final UnlitMaterial _orbHaloMat = UnlitMaterial()
    ..alphaMode = AlphaMode.blend
    ..baseColorFactor = vm.Vector4(1, 1, 1, 0.3);
  late final Node handOrb = Node(
    name: 'hechizo-vista',
    mesh: Mesh(SphereGeometry(radius: 0.009, segments: 8, rings: 6), _orbMat),
  )
    ..shadowCastingMode = ShadowCastingMode.off
    ..layers = noReflection
    ..scale = vm.Vector3.all(TravelerBody.scale)
    ..add(Node(
      name: 'halo',
      mesh: Mesh(SphereGeometry(radius: 0.017, segments: 10, rings: 7), _orbHaloMat),
    )
      ..shadowCastingMode = ShadowCastingMode.off
      ..layers = noReflection);

  /// Pinta la luz de la mano con [c]: lo lleva a que el canal más fuerte
  /// valga 1 (el tono saturado, sin lavarse a blanco); el halo, igual y
  /// translúcido.
  void tintOrb(vm.Vector3 c) {
    final m = math.max(1e-3, math.max(c.x, math.max(c.y, c.z)));
    final r = c.x / m, g = c.y / m, b = c.z / m;
    // El centro un poco más claro (se aclara hacia blanco un 25 %).
    _orbMat.baseColorFactor.setValues(
        r + (1 - r) * 0.25, g + (1 - g) * 0.25, b + (1 - b) * 0.25, 0.95);
    _orbHaloMat.baseColorFactor.setValues(r, g, b, 0.3);
  }

  /// Lo que se empuña, en la mano del cuerpo en 3.ª persona (`combate.md`
  /// §17.9): la misma malla de la vista, a la escala del modelo.
  final Map<String, Node?> _bodyItems = {};
  Node? bodyItem(String id) => _bodyItems.putIfAbsent(id, () {
        final arrays = ResourceMeshes.held(id);
        if (arrays == null) return null;
        return _withBucketWater(
            id,
            Node(name: 'cuerpo-$id', mesh: Mesh(_geo(arrays), _lit))
              ..shadowCastingMode = ShadowCastingMode.off
              ..layers = noReflection);
      });

  /// El agua de los baldes llenos (vista y cuerpo), con su chapoteo
  /// (`water.md` §12.4).
  final Map<Node, BucketSlosh> _bucketWaters = {};

  Node _withBucketWater(String id, Node item) {
    if (id != LiquidItems.baldeAgua) return item;
    final w = Node(
        name: 'agua-balde',
        mesh: Mesh(_geo(ResourceMeshes.bucketWater()), _lit))
      ..shadowCastingMode = ShadowCastingMode.off
      ..layers = noReflection
      ..position = vm.Vector3(0, -ResourceMeshes.bucketWaterAt, 0);
    item.add(w);
    _bucketWaters[w] = BucketSlosh();
    return item;
  }

  /// Mueve el agua de los baldes llenos que se ven: chapotea con la mano
  /// y queda casi nivelada con el mundo ([up]).
  void sloshBuckets(double dt, vm.Vector3 up) {
    for (final MapEntry(key: w, value: slosh) in _bucketWaters.entries) {
      final item = w.parent;
      if (item == null || item.parent == null) continue;
      final g = item.globalTransform;
      final cx = vm.Vector3(g[0], g[1], g[2]),
          cy = vm.Vector3(g[4], g[5], g[6]),
          cz = vm.Vector3(g[8], g[9], g[10]);
      if (cx.length2 < 1e-14 || cy.length2 < 1e-14 || cz.length2 < 1e-14) {
        continue;
      }
      cx.normalize();
      cy.normalize();
      cz.normalize();
      slosh.step(dt, g.transformed3(vm.Vector3(0, -ResourceMeshes.bucketWaterAt, 0)), up);
      final n = slosh.surfaceNormal(cy, up);
      final local = vm.Vector3(n.dot(cx), n.dot(cy), n.dot(cz))..normalize();
      w.rotation = vm.Quaternion.fromTwoVectors(vm.Vector3(0, 1, 0), local);
    }
  }

  /// El arco del cuerpo en 3.ª persona (`combate.md` §18.17): la madera
  /// con el agarre en el origen, la cuerda en dos tramos (cilindros de alto
  /// 1) y la flecha montada.
  /// Uno por tier: la madera con sus refuerzos (§5.0.2).
  Node bodyBowFor(String id) => _bodyBows.putIfAbsent(
        id,
        () => Node(
          name: 'arco-cuerpo-$id',
          mesh: Mesh(
              _geo(ResourceMeshes.bowLimbs(null, BowTiers.of(id))), _lit),
        )
          ..shadowCastingMode = ShadowCastingMode.off
          ..layers = noReflection,
      );
  final Map<String, Node> _bodyBows = {};
  late final List<Node> bodyBowString = [
    for (var k = 0; k < 2; k++)
      Node(
        name: 'cuerda-cuerpo',
        mesh: Mesh(
          CylinderGeometry(
              bottomRadius: 0.0011,
              topRadius: 0.0011,
              height: 1,
              radialSegments: 4),
          PhysicallyBasedMaterial()
            ..baseColorFactor = vm.Vector4(0.95, 0.92, 0.82, 1)
            ..roughnessFactor = 0.7
            ..metallicFactor = 0,
        ),
      )
        ..shadowCastingMode = ShadowCastingMode.off
        ..layers = noReflection,
  ];
  late final Node bodyBowArrow = Node(
    name: 'flecha-cuerpo',
    mesh: Mesh(_geo(ArrowMesh.build(scale: BodyWeapon.arrowScale)), _lit),
  )
    ..shadowCastingMode = ShadowCastingMode.off
    ..layers = noReflection;

  /// El escudo y la luz de la mano de hechizos del cuerpo (§17.9).
  late final Node bodyShield = Node(
    name: 'escudo-cuerpo',
    mesh: Mesh(_geo(ResourceMeshes.shield()), _lit),
  )
    ..shadowCastingMode = ShadowCastingMode.off
    ..layers = noReflection;
  late final Node bodyOrb = Node(
    name: 'hechizo-cuerpo',
    mesh: Mesh(SphereGeometry(radius: 0.008, segments: 8, rings: 6), _orbMat),
  )
    ..shadowCastingMode = ShadowCastingMode.off
    ..layers = noReflection
    ..add(Node(
      name: 'halo',
      mesh: Mesh(SphereGeometry(radius: 0.016, segments: 10, rings: 7), _orbHaloMat),
    )
      ..shadowCastingMode = ShadowCastingMode.off
      ..layers = noReflection);

  /// Modelos de vista de lo que se empuña sin modelo propio (azada,
  /// espada, regadera, balde, caña…), hechos la primera vez que se piden.
  final Map<String, Node?> _heldViews = {};

  /// El modelo de vista de [id] (null si no se empuña).
  Node? heldView(String id) => _heldViews.putIfAbsent(id, () {
        final arrays = ResourceMeshes.held(id);
        if (arrays == null) return null;
        return _withBucketWater(
            id,
            Node(name: 'vista-$id', mesh: Mesh(_geo(arrays), _lit))
              ..shadowCastingMode = ShadowCastingMode.off
              ..layers = noReflection
              ..scale = vm.Vector3.all(TravelerBody.scale));
      });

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
    handAxe = tool('hacha-vista', axe, _lit)
      ..scale = vm.Vector3.all(TravelerBody.scale);
    handTorch = tool('antorcha-vista', torch, _lit)
      ..scale = vm.Vector3.all(TravelerBody.scale);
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
          : TreeSeeds.speciesOf(type) != null
              ? ResourceMeshes.sprout()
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
      ..rotation = _orient(up, yaw)
      ..scale = vm.Vector3.all(TreeSeeds.speciesOf(type) != null
          ? ResourceMeshes.sproutScale
          : 1);
  }

  // ── Cuadro ─────────────────────────────────────────────────────────

  /// A dónde vuelan los objetos recogidos (la mano; null: al pecho de
  /// donde salieron). Lo pone el campamento cada cuadro.
  vm.Vector3? pickupHand;

  /// Avanza lo visual: fundidos, fuego, partículas. [night] 0..1.
  void update(double dt, vm.Vector3 camera, double night,
      {vm.Vector3? torchAt, vm.Vector3? torchUp, vm.Vector3? torchLean}) {
    _now += dt;
    _cam.setFrom(camera);
    // Los árboles cuya copa ya estalló: se olvidan al rato.
    _landedAt.removeWhere((_, at) => _now - at > 5);
    // Los pedazos de las piedras partidas (§5.12).
    SceneryRenderer.current?.breaks.update(dt, surfaceRadius);
    for (final l in _small.values) {
      l.fade(_now);
    }
    _fires.fade(_now);
    _voxels.fade(_now);
    arrivedPickups = _stepFlights(dt, pickupHand);
    _beds.fade(_now);
    // Fuego de las fogatas cercanas (lejos no se emite nada).
    for (final f in _fireAt.values) {
      if (f.at.distanceToSquared(camera) > 60 * 60) continue;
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
      // Llama más grande y más brillante, para que se vea de día (§7.3).
      _torchEmit += dt * 42;
      while (_torchEmit >= 1) {
        _torchEmit -= 1;
        particles.flame(torchAt, torchUp, 0.65,
            lean: torchLean, bright: 1.6 + 0.6 * (1 - night));
      }
    }
    _updateHalo(dt, camera, night, torchAt, torchUp);
    particles.update(dt, camera);
  }

  // ── Halo de la llama y luces de verdad (§7.3, §9.2) ────────────────

  /// Halo suave alrededor de la llama de la antorcha: un disco de cara a
  /// la cámara, con alfa que cae hasta 0 en el borde. 1 draw.
  late final UnlitMaterial _haloMat = UnlitMaterial()
    ..alphaMode = AlphaMode.blend
    ..baseColorFactor = vm.Vector4(1, 0.7, 0.35, 0);
  late final Node _halo = (() {
    final n = Node(name: 'halo-llama', mesh: Mesh(_poolGeo(), _haloMat))
      ..layers = noReflection
      ..shadowCastingMode = ShadowCastingMode.off
      ..visible = false;
    root.add(n);
    return n;
  })();
  double _haloAlpha = 0;
  final vm.Vector3 _haloAt = vm.Vector3.zero();

  void _updateHalo(double dt, vm.Vector3 camera, double night,
      vm.Vector3? at, vm.Vector3? up) {
    final want = at == null ? 0.0 : 0.38 + 0.17 * night;
    _haloAlpha += (want - _haloAlpha) * (1 - math.exp(-8 * dt));
    if (at != null && up != null) _haloAt.setFrom(at + up * 0.025);
    if (_haloAlpha < 0.004) {
      if (_halo.visible) _halo.visible = false;
      return;
    }
    final toCam = camera - _haloAt;
    if (toCam.length2 < 1e-10) return;
    toCam.normalize();
    final flick = FireLook.flicker(_now * 1.7);
    // Más brillante que 1: el bloom lo abre como luz.
    _haloMat.baseColorFactor =
        vm.Vector4(1.8, 1.15, 0.5, _haloAlpha * flick);
    _halo
      ..visible = true
      ..localTransform = vm.Matrix4.compose(
        _haloAt,
        vm.Quaternion.fromTwoVectors(vm.Vector3(0, 1, 0), toCam),
        vm.Vector3.all(FireLook.haloRadius * (0.95 + 0.05 * flick)),
      );
  }

  /// Nodos de las luces locales (a lo sumo 4), uno por lugar ocupado.
  final List<(Node, PointLight)> _lights = [];

  /// Pone las luces locales elegidas (`LocalLightPicker`, §9.2).
  void showLights(List<LocalLightSlot> slots) {
    while (_lights.length < slots.length) {
      final light = PointLight(
        // Cae suave con la distancia (no es un foco) y el motor la lleva
        // a 0 en el alcance, sin escalón.
        falloffExponent: FireLook.lightFalloff,
        radius: FireLook.lightSourceRadius,
      );
      final node = Node(name: 'luz-local')
        ..addComponent(PointLightComponent(light));
      root.add(node);
      _lights.add((node, light));
    }
    while (_lights.length > slots.length) {
      root.remove(_lights.removeLast().$1);
    }
    for (var i = 0; i < slots.length; i++) {
      final s = slots[i];
      final (node, light) = _lights[i];
      node.position = s.light.position;
      light
        ..color = s.light.color
        ..range = s.light.range
        ..intensity = s.shownIntensity;
    }
  }

  double _torchEmit = 0;

  /// El charco de luz de la antorcha (se mueve con el jugador): una
  /// instancia más de la tanda de charcos.
  /// El charco de luz de la antorcha (§9.2) y la sombra falsa del
  /// viajero (§7.3): manchas pegadas al terreno, 1 draw cada una.
  late final _Decal _torchLight =
      _Decal(root, vm.Vector3(1, 0.62, 0.3), rings: 5, segments: 18);
  late final _Decal _torchShadow =
      _Decal(root, vm.Vector3(0.05, 0.045, 0.09), rings: 3, segments: 14);

  /// Charco de luz de la antorcha en [at] (null: se apaga con fundido).
  void torchPool(vm.Vector3? at, vm.Vector3 up, double night,
      {double dt = 1 / 60}) {
    final alpha = at == null
        ? 0.0
        : FireLook.poolAlpha *
            0.8 *
            (0.25 + 0.75 * night) *
            FireLook.flicker(_now * 1.3);
    _torchLight.update(dt, surfaceRadius,
        center: at,
        up: up,
        major: null,
        rMajor: FireLook.torchRadius,
        rMinor: FireLook.torchRadius,
        alpha: alpha);
  }

  /// Sombra falsa del viajero con la antorcha (§7.3): una mancha oscura
  /// suave desde los pies [feet], en sentido contrario a la llama
  /// [flame], que se estira cuanto más de lado está la llama. Solo de
  /// noche ([night] la escala); null: se apaga con fundido.
  void torchShadow(vm.Vector3? feet, vm.Vector3? flame, vm.Vector3 up,
      double night, double dt) {
    if (feet == null || flame == null || night <= 0.02) {
      _torchShadow.update(dt, surfaceRadius,
          center: null, up: up, major: null, rMajor: 0, rMinor: 0, alpha: 0);
      return;
    }
    final u = up.normalized();
    final away = feet - flame;
    final height = math.max(0.03, flame.dot(u) - feet.dot(u));
    away.sub(u * away.dot(u));
    final side = away.length;
    // Largo: más de lado y más baja la llama, más larga la sombra.
    final rMajor = 0.08 + 0.12 * (side / height).clamp(0.0, 1.5);
    final dir = side > 1e-5 ? away / side : vm.Vector3.zero();
    _torchShadow.update(dt, surfaceRadius,
        center: feet + dir * (rMajor * 0.75),
        up: u,
        major: side > 1e-5 ? dir : null,
        rMajor: rMajor,
        rMinor: 0.055,
        alpha: 0.5 * night.clamp(0.0, 1.0));
  }

  void dispose() {
    scene.remove(root);
  }
}

/// Números del fuego (§7.3, §7.5, §9.2), a la escala del viajero.
abstract final class FireLook {
  static const poolRadius = 2.5, torchRadius = 1.4;

  /// Luces de verdad (§9.2): alcance, intensidad de noche y de día.
  static const torchRange = 6.0, fireRange = 8.0;
  // De noche más que antes: con la noche más oscura la antorcha tiene
  // que destacar (`lighting.md`, «Noche más oscura»).
  static const torchNight = 7.5, torchDay = 2.5;
  static const fireNight = 9.0, fireDay = 3.0;

  /// Caída con la distancia (exponente) y el radio de la fuente (no se
  /// pasa de su brillo pegado a la llama).
  static const lightFalloff = 0.5, lightSourceRadius = 0.35;

  /// Halo de la llama de la antorcha (u).
  static const haloRadius = 0.11;
  static const poolAlpha = 0.42;
  static const flamesPerSecond = 45.0;

  /// Titileo: dos senos y algo de ruido (±12 %, 6–9 Hz).
  static double flicker(double t) =>
      1 +
      0.07 * math.sin(t * 6.3 * 2 * math.pi / 6) +
      0.05 * math.sin(t * 8.7 * 2 * math.pi / 6 + 1.3);
}

/// Una mancha pegada al terreno (`GroundDecalMesh`): se rearma cuando el
/// centro se mueve (a lo sumo 30 veces por segundo) y su alfa entra y
/// sale con fundido.
class _Decal {
  _Decal(Node parent, this.tint, {required this.rings, required this.segments})
      : material = UnlitMaterial()
          ..alphaMode = AlphaMode.blend
          ..baseColorFactor = vm.Vector4(tint.x, tint.y, tint.z, 0) {
    node = Node(name: 'mancha')
      ..layers = noReflection
      ..shadowCastingMode = ShadowCastingMode.off
      ..visible = false;
    parent.add(node);
  }

  final vm.Vector3 tint;
  final int rings, segments;
  final UnlitMaterial material;
  late final Node node;
  vm.Vector3? _at;
  final vm.Vector3 _major = vm.Vector3.zero();
  double _rMajor = 0, _since = 1, _shown = 0;

  void update(
    double dt,
    double Function(vm.Vector3) surface, {
    required vm.Vector3? center,
    required vm.Vector3 up,
    required vm.Vector3? major,
    required double rMajor,
    required double rMinor,
    required double alpha,
  }) {
    _since += dt;
    final want = center == null ? 0.0 : alpha;
    _shown += (want - _shown) * (1 - math.exp(-8 * dt));
    if (center != null && _since >= 1 / 30) {
      final m = major ?? vm.Vector3.zero();
      final moved = _at == null ||
          _at!.distanceTo(center) > 0.03 ||
          m.distanceTo(_major) > 0.1 ||
          (rMajor - _rMajor).abs() > 0.01;
      if (moved) {
        _since = 0;
        _at = center.clone();
        _major.setFrom(m);
        _rMajor = rMajor;
        final d = GroundDecalMesh.build(
          center: center,
          up: up,
          major: m,
          rMajor: rMajor,
          rMinor: rMinor,
          surface: surface,
          rings: rings,
          segments: segments,
        );
        final n = d.pos.length ~/ 3;
        final u = up.normalized();
        node
          ..mesh = Mesh(
              MeshGeometry.fromArrays(
                positions: Float32List.fromList(d.pos),
                normals: Float32List.fromList(
                    [for (var i = 0; i < n; i++) ...[u.x, u.y, u.z]]),
                colors: Float32List.fromList(d.col),
                indices: d.idx,
                bounds: vm.Aabb3.minMax(
                    vm.Vector3.all(-rMajor - 0.5), vm.Vector3.all(rMajor + 0.5)),
                retainCpuData: false,
              ),
              material)
          ..position = center.clone();
      }
    }
    material.baseColorFactor = vm.Vector4(tint.x, tint.y, tint.z, _shown);
    node.visible = _at != null && _shown > 0.003;
  }
}

/// Clave de la luz de un grupo de plantas de luz (su menor id).
final class GlowLightKey {
  const GlowLightKey(this.id);
  final int id;
  @override
  bool operator ==(Object other) => other is GlowLightKey && other.id == id;
  @override
  int get hashCode => Object.hash('planta-luz', id);
}

/// Clave de la luz de un enjambre de luciérnagas (el id de su lugar).
final class SwarmLightKey {
  const SwarmLightKey(this.id);
  final int id;
  @override
  bool operator ==(Object other) => other is SwarmLightKey && other.id == id;
  @override
  int get hashCode => Object.hash('enjambre', id);
}
