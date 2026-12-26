import 'dart:isolate';
import 'dart:math' as math;

import 'package:flutter/foundation.dart';
import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../../app/render_layers.dart';
import '../../../core/perf/sub_laps.dart';
import '../../../core/session/test_mode.dart';
import '../../creatures/data/creature_mesh.dart';
import '../../creatures/data/creature_world_adapter.dart';
import '../../creatures/domain/body/creature_body.dart';
import '../../creatures/domain/body/verlet_chain.dart';
import '../../creatures/domain/creature_family.dart';
import '../../creatures/domain/creature_genome.dart';
import '../../creatures/presentation/creature_controller.dart';
import '../../creatures/presentation/creature_model.dart';
import '../../camp/domain/local_lights.dart';
import '../../interaction/domain/interact_target.dart';
import '../../inventory/domain/inventory.dart';
import '../../inventory/domain/item_catalog.dart';
import '../../planet/domain/planet_config.dart';
import '../../scenery/domain/scenery_keepout.dart';
import '../../sky/domain/day_cycle.dart';
import '../../world/presentation/world_game.dart';
import '../data/person_mesh.dart';
import '../data/smoke_mesh.dart';
import '../data/village_mesh_builder.dart';
import '../data/village_store.dart';
import 'folk_towns.dart';
import '../domain/chatter.dart';
import '../domain/culture.dart';
import '../domain/duel.dart';
import '../domain/guardian_mood.dart';
import '../domain/league.dart';
import '../domain/legendaries.dart';
import '../domain/recruit.dart';
import '../domain/routine.dart';
import '../domain/village.dart';
import '../domain/village_planner.dart';
import '../domain/village_progress.dart';
import '../domain/harvest_barter.dart';
import '../domain/village_rules.dart';
import '../../../core/session/paused_features.dart';
import '../../../core/display/draw_distance.dart';
import '../../../core/workers/worker_pool.dart';

/// Un aviso arriba (se va solo) o una invitación (queda hasta responder).
class VillageHud {
  const VillageHud(this.line, {this.detail});
  final String line;
  final String? detail;
}

/// El panel de un aldeano (§11): quién es, qué dice y sus opciones
/// numeradas.
class VillagePanel {
  const VillagePanel({
    required this.title,
    required this.subtitle,
    required this.talk,
    required this.options,
    this.message,
  });
  final String title, subtitle, talk;
  final List<String> options;
  final String? message;
}

/// Aldeas, aldeanos, liga y legendarios en el juego (`aldeas_y_liga.md`).
///
/// Presupuesto (§10): 2 draws por aldea cercana, 2 para todos los
/// aldeanos (instanciados) y 1–2 por legendario visible; nada en el
/// reflejo del agua; la lógica por cuadro solo mueve a la gente cercana.
class VillageController {
  VillageController(
    this.game, {
    required this.inventory,
    required this.creatures,
    VillageStore? store,
    DuelHost? duels,
  }) : _store = store ?? VillageStore() {
    live = this;
    this.duels = duels ?? PendingDuelHost((l) => _notice(l));
    game
      ..onVillageFrame = _frame
      ..villageTags = _tags;
    // El atajo F12 reaparece en el borde de un asentamiento (§14.9).
    final previousSpawn = game.spawnSpot;
    game.spawnSpot = () => _jumpSpot ?? previousSpawn?.call();
  }

  /// El de ahora (para las tomas y las pruebas).
  static VillageController? live;

  final WorldGame game;

  /// El inventario del jugador (lo tiene el campamento).
  final Inventory Function() inventory;
  final CreatureController creatures;
  final VillageStore _store;

  /// El combate (fase 6) lo reemplaza cuando exista (§8).
  late DuelHost duels;

  /// Ganaste la pelea de guardián de un legendario: para la doma (fase
  /// 5/10).
  void Function(int species)? onLegendaryDefeated;

  final ValueNotifier<VillageHud?> hud = ValueNotifier(null);
  final ValueNotifier<VillagePanel?> panel = ValueNotifier(null);

  /// Lo que dice en voz alta el vecino más cercano: un solo globo a la
  /// vez, abajo al centro (§14.4).
  final ValueNotifier<({String who, String line})?> speech =
      ValueNotifier(null);
  double _speechUntil = 0;

  /// Opciones que agregan otros sistemas al hablar con alguien (la
  /// granja: contratar a un pariente, `granja.md` §9.4). Cada una
  /// devuelve el mensaje que se muestra después (o null).
  final List<
      List<({String label, String? Function() run})> Function(
          Village v, Villager p, int friendship)> extraOptions = [];
  double _hudUntil = 0;

  /// Reclutar aldeanos (§15.4): los engancha la granja. Null: la opción
  /// no aparece.
  /// - [recruitCheck]: null si se puede mudar, o el motivo.
  /// - [recruitMove]: la muda (pedido de la granja); devuelve el texto.
  /// - [isRecruited]: ese aldeano ya vive en una base (no se dibuja aquí).
  String? Function(Recruit r)? recruitCheck;
  String Function(Recruit r)? recruitMove;
  bool Function(String villagerId)? isRecruited;

  int? _seed;
  bool _loading = false;
  VillageWorld? _world;
  VillageProgress _progress = VillageProgress();
  bool _dirty = false;
  double _clock = 0, _scanAt = 0, _legendAt = 0, _saveAt = 0;

  VillageWorld? get world => _world;
  VillageProgress get progress => _progress;

  static const _cycle = DayCycle();
  static double get secondsPerHour => _cycle.dayLength / 24;

  /// Distancias (§10).
  static const loadReach = 2000.0, forget = 2300.0, shadowReach = 300.0;
  static const peopleReach = 120.0, talkReach = 1.2, inviteReach = 5.0;
  static const legendReach = 400.0, legendTalk = 6.0;

  final Node _root = Node(name: 'aldeas');
  bool _rootAdded = false;

  /// Las casas de piezas (§16).
  late final FolkTowns folk = FolkTowns(game);

  /// Luz de verdad de los faroles de las casas y la calle (§16.5): la pide
  /// el campamento cada cuadro (`CampController.lightHooks`).
  void houseLights(LocalLightPicker lights) =>
      folk.lights(lights, _nightness());

  void dispose() {
    _save();
    folk.dispose();
    SceneryClearings.put(_clearingOwner, const []);
    game.scene.remove(_root);
    game
      ..onVillageFrame = null
      ..villageTags = null;
  }

  int get day =>
      (game.worldTime / _cycle.dayLength + _cycle.startHour / 24).floor();
  double get hour => game.hour.value;
  vm.Vector3 get _me => game.localState.active.position;

  // ── Cuadro ─────────────────────────────────────────────────────────

  void _frame(double dt) {
    final config = game.config;
    if (config?.atlas == null) return;
    if (config!.seed != _seed && !_loading) _load(config);
    final world = _world;
    if (world == null) return;
    if (!_rootAdded) {
      game.scene.add(_root);
      _rootAdded = true;
    }
    _clock += dt;
    SubLaps.start();
    if (_clock >= _scanAt) {
      _scanAt = _clock + 0.5;
      _scanVillages(world);
      SubLaps.mark('aldeas:aldeas');
      _scanPeople(world);
      SubLaps.mark('aldeas:gente');
      _scanInvite();
      _scanSmoke(world);
      _scanArrival(world);
      _scanChatter(world);
      SubLaps.mark('aldeas:otros');
    }
    if (_clock >= _legendAt) {
      _legendAt = _clock + 1;
      _scanLegends(world);
      SubLaps.mark('aldeas:leyendas');
    }
    _uploadPart();
    SubLaps.mark('aldeas:subir');
    _animatePeople(dt);
    SubLaps.mark('aldeas:animar');
    // Las puertas se abren al paso de los aldeanos que se ven (§16.3).
    folk.update(dt, _me,
        _people.where((s) => s.visible && s.fade > 0).map((s) => s.at),
        _nightness());
    _animateSmoke();
    _stepLegends(dt);
    _windows.emissiveFactor = _windowGlow();
    if (speech.value != null &&
        (_clock > _speechUntil || panel.value != null)) {
      speech.value = null;
    }
    if (hud.value != null && _invite == null && _clock > _hudUntil) {
      hud.value = null;
    }
    if (_dirty && _clock > _saveAt) {
      _saveAt = _clock + 5;
      _save();
    }
  }

  Future<void> _load(PlanetConfig config) async {
    _loading = true;
    _save();
    _clearScene();
    _seed = config.seed;
    _world = null;
    _progress = _store.load(config.seed);
    SceneryClearings.put(_clearingOwner, const []);
    try {
      final world = await _plan(config);
      if (_seed == config.seed) {
        _world = world;
        // Un claro sin árboles alrededor de cada asentamiento (§14.10).
        final r = config.radius;
        SceneryClearings.put(_clearingOwner, [
          for (final v in world.villages)
            if (v.buildings.isNotEmpty)
              SceneryKeepout(v.direction * (r + v.ground),
                  v.direction * (r + v.ground), v.clearRadius),
        ]);
      }
    } finally {
      _loading = false;
    }
  }

  static const _clearingOwner = 'aldeas';

  void _save() {
    final seed = _seed;
    if (seed == null || !_dirty) return;
    _dirty = false;
    _store.save(seed, _progress);
  }

  void _changed() => _dirty = true;

  /// Otro sistema cambió el progreso (las arenas,
  /// `carreras_tierra_agua.md` §6): se guarda con lo demás.
  void markChanged() => _changed();

  void _clearScene() {
    for (final n in _villageNodes.values) {
      if (n != null) _root.remove(n);
    }
    for (final id in _villageNodes.keys) {
      folk.drop(id);
    }
    _villageNodes.clear();
    _parts.clear();
    _people.clear();
    _bodies?.clearInstances();
    _heads?.clearInstances();
    _activeVillages.clear();
    _chimneys.clear();
    _smokeIds.clear();
    _puffs?.clearInstances();
    _lights?.clearInstances();
    _steles.clear();
    for (final l in _legends.values) {
      l.model?.dispose();
    }
    _legends.clear();
    _invite = null;
    panel.value = null;
    speech.value = null;
  }

  void _notice(String line, {String? detail, double secs = 4}) {
    hud.value = VillageHud(line, detail: detail);
    _hudUntil = _clock + secs;
  }

  // ── Casas (§10) ────────────────────────────────────────────────────

  final Map<int, Node?> _villageNodes = {};
  final Set<int> _building = {};
  final _solid = PhysicallyBasedMaterial()
    ..baseColorFactor = vm.Vector4(1, 1, 1, 1)
    ..vertexColorWeight = 1
    ..emissiveFactor = vm.Vector4(0.08, 0.075, 0.068, 1)
    ..roughnessFactor = 0.9;
  final _windows = PhysicallyBasedMaterial()
    ..baseColorFactor = vm.Vector4(0.3, 0.3, 0.34, 1)
    ..vertexColorWeight = 1
    ..roughnessFactor = 0.3;

  /// 0 de día, 1 de noche, con fundido al atardecer y al amanecer.
  double _nightness() {
    final h = hour;
    final dusk = ((h - 17.5) / 1.5).clamp(0.0, 1.0);
    final dawn = ((6.5 - h) / 1.5).clamp(0.0, 1.0);
    return math.max(dusk, h < 12 ? dawn : 0.0);
  }

  vm.Vector4 _windowGlow() {
    final n = _nightness();
    return vm.Vector4(1.0 * n * 1.4, 0.72 * n * 1.4, 0.38 * n * 1.4, 1);
  }

  double _distanceTo(Village v) {
    final d = _me.normalized();
    final dot = (d.x * v.x + d.y * v.y + d.z * v.z).clamp(-1.0, 1.0);
    return math.acos(dot) * game.config!.radius;
  }

  void _scanVillages(VillageWorld world) {
    final r = game.config!.radius;
    // De a uno, el más cercano primero: cada aldea se arma en un isolate y
    // se sube en trozos, uno por cuadro (§14.6).
    if (_building.isEmpty && _parts.isEmpty) {
      Village? next;
      var nd = double.infinity;
      for (final v in world.near(_me, forget, r)) {
        if (v.buildings.isEmpty && v.kind == VillageKind.camp) continue;
        if (_villageNodes.containsKey(v.id)) continue;
        final d = _distanceTo(v);
        if (d > _reachOf(v) || d >= nd) continue;
        nd = d;
        next = v;
      }
      if (next != null) _buildVillage(next, r);
    }
    final gone = <int>[];
    for (final e in _villageNodes.entries) {
      final d = _distanceTo(world.village(e.key));
      if (d > forget) {
        gone.add(e.key);
      } else {
        final mode =
            d < shadowReach ? ShadowCastingMode.on : ShadowCastingMode.off;
        for (final part in e.value?.children ?? const <Node>[]) {
          if (part.name == 'aldea-malla') part.shadowCastingMode = mode;
        }
      }
    }
    for (final id in gone) {
      final n = _villageNodes.remove(id);
      if (n != null) _root.remove(n);
      folk.drop(id);
    }
  }

  /// Hasta dónde se carga la malla según el tamaño (§14.5): a esas
  /// distancias una casa mide menos de un píxel; el humo es lo lejano.
  /// La distancia de dibujado (`rendimiento.md` §9.7.2) la escala, sin
  /// pasar de lo que se carga; vale para las aldeas que se cargan después.
  static double _reachOf(Village v) => math.min(
      loadReach - 100,
      DrawDistance.scale *
          switch (v.kind) {
            VillageKind.hamlet => 1300,
            VillageKind.town => 1600,
            _ => loadReach,
          });

  Future<void> _buildVillage(Village v, double radius) async {
    _building.add(v.id);
    final seed = _seed;
    try {
      final parts = await WorkerPool.heavy.run(_villageMeshes, (radius: radius, village: v));
      if (seed != _seed) return;
      final node = Node(name: 'aldea-${v.id}');
      _villageNodes[v.id] = node;
      _root.add(node);
      folk.load(v, _reachOf(v));
      for (final part in parts) {
        _parts.add((node, part));
      }
    } finally {
      _building.remove(v.id);
    }
  }

  /// Trozos de aldea por subir a la GPU, uno por cuadro (§14.6).
  final List<(Node, VillageMeshes)> _parts = [];

  void _uploadPart() {
    if (_parts.isEmpty) return;
    final (node, meshes) = _parts.removeAt(0);
    // Si la aldea ya se olvidó, su trozo no se sube.
    if (node.parent == null) return;
    for (final (m, mat) in [(meshes.solid, _solid), (meshes.windows, _windows)]) {
      if (m.indices.isEmpty) continue;
      node.add(Node(
        name: 'aldea-malla',
        mesh: Mesh(
          MeshGeometry.fromMeshData(MeshData.build(
            positions: m.positions,
            normals: m.normals,
            colors: m.colors,
            texCoords: m.uvs,
            indices: m.indices,
          )),
          mat,
        ),
      )
        ..shadowCastingMode = ShadowCastingMode.off
        ..layers = RenderLayers.clouds);
    }
  }

  /// Draws de las aldeas en escena (para el presupuesto).
  int get villageDraws => _villageNodes.values
      .fold(0, (n, node) => n + (node?.children.length ?? 0));

  // ── Aldeanos (§6, §10) ─────────────────────────────────────────────

  final List<_Person> _people = [];

  /// Una matriz por aldeano (se escriben una vez y van a las dos mallas).
  final List<vm.Matrix4> _mats = [];
  InstancedMesh? _bodies, _heads;
  final Set<int> _activeVillages = {};
  final VillagerPose _pose = VillagerPose();
  final vm.Vector3 _p = vm.Vector3.zero(),
      _up = vm.Vector3.zero(),
      _fwd = vm.Vector3.zero(),
      _side = vm.Vector3.zero(),
      _tu = vm.Vector3.zero(),
      _tf = vm.Vector3.zero();

  void _ensurePeopleMeshes() {
    if (_bodies != null) return;
    final (body, head) = PersonMesh.build();
    InstancedMesh make(VillageMesh m) => InstancedMesh(
      geometry: MeshGeometry.fromMeshData(MeshData.build(
        positions: m.positions,
        normals: m.normals,
        colors: m.colors,
        texCoords: m.uvs,
        indices: m.indices,
      )),
      material: PhysicallyBasedMaterial()
        ..baseColorFactor = vm.Vector4(1, 1, 1, 1)
        ..vertexColorWeight = 1
        ..emissiveFactor = vm.Vector4(0.04, 0.035, 0.03, 1)
        ..roughnessFactor = 0.85,
      cullInstances: true,
    );
    _bodies = make(body);
    _heads = make(head);
    for (final (mesh, name) in [(_bodies!, 'aldeanos'), (_heads!, 'cabezas')]) {
      _root.add(Node(name: name)
        ..addComponent(InstancedMeshComponent(mesh))
        ..shadowCastingMode = ShadowCastingMode.off
        ..layers = RenderLayers.clouds);
    }
  }

  /// Aldeanos de los asentamientos activos que viven en una base.
  final Set<String> _awayIds = {};

  void _scanPeople(VillageWorld world) {
    final r = game.config!.radius;
    final now = <int>{
      for (final v in world.near(_me, peopleReach + 30, r))
        if (_distanceTo(v) - v.radius < peopleReach) v.id,
    };
    // Quién de ahí se mudó a una base (§15.1): si cambia, se rearma.
    final gone = <String>{
      if (isRecruited != null)
        for (final id in now)
          for (final p in world.village(id).people)
            if (isRecruited!(p.id)) p.id,
    };
    if (setEquals(now, _activeVillages) && setEquals(gone, _awayIds)) return;
    _awayIds
      ..clear()
      ..addAll(gone);
    _activeVillages
      ..clear()
      ..addAll(now);
    _ensurePeopleMeshes();
    final old = {for (final p in _people) p.person.id: p.fade};
    _people.clear();
    _steles.clear();
    _bodies!.clearInstances();
    _heads!.clearInstances();
    final zero = vm.Matrix4.zero();
    for (final id in now) {
      final v = world.village(id);
      final (e1, e2) = v.basis;
      for (final p in v.people) {
        if (gone.contains(p.id)) continue;
        // La liga en pausa (dueño 2026-12-11): sin maestros, consejo ni
        // campeón; el estadio queda como edificio.
        if (Paused.league && p.role == VillagerRole.master) continue;
        final c = _linear(p.tint);
        // La raza da el cuerpo (alto y ancho) y el color de la piel (§14.1).
        final folk = world.roster[p.folk >= 0 ? p.folk : v.folk];
        final skin = _linear(folk.skin);
        skin
          ..x /= _skin0.x
          ..y /= _skin0.y
          ..z /= _skin0.z;
        _bodies!.addInstance(zero, color: vm.Vector4(c.x, c.y, c.z, 1));
        _heads!.addInstance(
          zero,
          color: vm.Vector4(
            skin.x.clamp(0.0, 1.6),
            skin.y.clamp(0.0, 1.6),
            skin.z.clamp(0.0, 1.6),
            1,
          ),
        );
        _people.add(
          _Person(v, p, e1, e2)
            ..fade = old[p.id] ?? 0
            ..tall = folk.height
            ..wide = folk.girth,
        );
        if (_mats.length < _people.length) _mats.add(vm.Matrix4.zero());
      }
      // Las estelas de las ruinas cercanas (§14.3).
      for (var i = 0; i < v.buildings.length; i++) {
        final b = v.buildings[i];
        if (b.kind != BuildingKind.stele) continue;
        final k = _steles.where((x) => x.village == v).length;
        final up = v.at(b.u, b.v, r);
        _steles.add(
          _Stele(v, k, up * (r + b.floor + b.height * 0.6)),
        );
      }
    }
  }

  /// El color de piel de la malla, en lineal (el de los Llaneros): las
  /// demás razas se tiñen relativo a él.
  static final vm.Vector3 _skin0 = _linear(0xdcb08e);

  static vm.Vector3 _linear(int hex) {
    double lin(int c) => math.pow(c / 255, 2.2).toDouble();
    return vm.Vector3(lin((hex >> 16) & 255), lin((hex >> 8) & 255), lin(hex & 255));
  }

  void _animatePeople(double dt) {
    final bodies = _bodies, heads = _heads;
    if (bodies == null || heads == null || _people.isEmpty) return;
    final r = game.config!.radius;
    final me = _me;
    final h = hour;
    final sph = secondsPerHour;
    {
      final ms = _mats;
      for (var i = 0; i < _people.length; i++) {
        final s = _people[i];
        final p = s.person, v = s.village;
        Routine.pose(p, h, sph, _pose, pace: Routine.speed * v.scale);
        // Dirección del punto (u, v) y posición sobre el suelo.
        _up
          ..setValues(
            v.x + (s.e1.x * _pose.u + s.e2.x * _pose.v) / r,
            v.y + (s.e1.y * _pose.u + s.e2.y * _pose.v) / r,
            v.z + (s.e1.z * _pose.u + s.e2.z * _pose.v) / r,
          )
          ..normalize();
        _p.setFrom(_up);
        _p.scale(r + _pose.h);
        final dx = me.x - _p.x, dy = me.y - _p.y, dz = me.z - _p.z;
        final dist = math.sqrt(dx * dx + dy * dy + dz * dz);
        s.distance = dist;
        // Para el objetivo único de la E (`recursos.md` §5.1).
        s.at.setFrom(_p);
        s.visible = _pose.visible;
        final target = _pose.visible && dist < peopleReach ? 1.0 : 0.0;
        s.fade = (s.fade + (target > s.fade ? dt : -dt) * 2).clamp(0.0, 1.0);
        final m = ms[i];
        if (s.fade <= 0) {
          m.setZero();
          continue;
        }
        // Hacia dónde mira: su camino, o hacia ti si está quieto y cerca.
        final heading = _pose.heading;
        _fwd.setValues(
          s.e1.x * math.cos(heading) + s.e2.x * math.sin(heading),
          s.e1.y * math.cos(heading) + s.e2.y * math.sin(heading),
          s.e1.z * math.cos(heading) + s.e2.z * math.sin(heading),
        );
        if (!_pose.moving && dist < 3) {
          _fwd.setValues(dx, dy, dz);
        }
        final along = _fwd.dot(_up);
        _fwd
          ..x -= _up.x * along
          ..y -= _up.y * along
          ..z -= _up.z * along;
        if (_fwd.length2 < 1e-10) _fwd.setFrom(s.e1);
        _fwd.normalize();
        // Vaivén quieto, paso al caminar y ritmo al trabajar (§14.4).
        s.phase += dt * (_pose.moving ? 9 : (_pose.working ? 3.2 : 0.8));
        final sway = _pose.moving || _pose.working
            ? 0.0
            : math.sin(s.phase + s.seed) * 0.12;
        if (sway != 0) {
          _side.setFrom(_up);
          _side.crossInto(_fwd, _side);
          _fwd.scale(math.cos(sway));
          _fwd.addScaled(_side, math.sin(sway));
          _fwd.normalize();
        }
        final bob =
            _pose.moving ? (math.sin(s.phase)).abs() * 0.008 * v.scale : 0.0;
        _side.setFrom(_up);
        _side.crossInto(_fwd, _side); // derecha = arriba × frente
        // Trabaja: se agacha y se alza (cavar, martillar), desde los pies.
        _tu.setFrom(_up);
        if (_pose.working) {
          final bend = 0.42 * (0.5 + 0.5 * math.sin(s.phase + s.seed));
          final cb = math.cos(bend), sb = math.sin(bend);
          _tf.setFrom(_fwd);
          _fwd
            ..scale(cb)
            ..addScaled(_up, -sb);
          _tu
            ..scale(cb)
            ..addScaled(_tf, sb);
        }
        final k = s.fade * s.fade * (3 - 2 * s.fade);
        final kw = k * s.wide * v.scale, kh = k * s.tall * v.scale;
        final st = m.storage;
        st[0] = _side.x * kw;
        st[1] = _side.y * kw;
        st[2] = _side.z * kw;
        st[3] = 0;
        st[4] = _tu.x * kh;
        st[5] = _tu.y * kh;
        st[6] = _tu.z * kh;
        st[7] = 0;
        st[8] = _fwd.x * kw;
        st[9] = _fwd.y * kw;
        st[10] = _fwd.z * kw;
        st[11] = 0;
        st[12] = _p.x + _up.x * bob;
        st[13] = _p.y + _up.y * bob;
        st[14] = _p.z + _up.z * bob;
        st[15] = 1;
      }
    }

    void copy(List<vm.Matrix4> out) {
      for (var i = 0; i < out.length && i < _mats.length; i++) {
        out[i].setFrom(_mats[i]);
      }
    }

    bodies.updateInstanceTransforms(copy, recomputeWinding: false);
    heads.updateInstanceTransforms(copy, recomputeWinding: false);
  }

  /// Aldeanos dibujándose ahora (para la medición).
  int get peopleShown => _people.where((p) => p.fade > 0).length;

  _Person? _nearestPerson(double reach) {
    _Person? best;
    for (final s in _people) {
      if (!s.visible || s.fade < 0.9 || s.distance > reach) continue;
      if (best == null || s.distance < best.distance) best = s;
    }
    return best;
  }

  // ── Humo de chimeneas y luces lejanas (§14.5) ──────────────────────

  static const smokeReach = 3500.0, smokeFade = 3000.0, maxChimneys = 40;
  static const _puffsPer = 10;
  InstancedMesh? _puffs, _lights;
  final List<_Chimney> _chimneys = [];
  final Set<int> _smokeIds = {};
  // Humo fino: bocanadas chicas y translúcidas (alfa por instancia).
  final _smokeMat = PhysicallyBasedMaterial()
    ..alphaMode = AlphaMode.blend
    ..baseColorFactor = vm.Vector4(1, 1, 1, 1)
    ..vertexColorWeight = 1
    ..emissiveFactor = vm.Vector4(0.12, 0.12, 0.13, 1)
    ..roughnessFactor = 1;
  final vm.Vector4 _puffColor = vm.Vector4.zero();
  final _lightMat = PhysicallyBasedMaterial()
    ..baseColorFactor = vm.Vector4(0, 0, 0, 1)
    ..vertexColorWeight = 0
    ..emissiveFactor = vm.Vector4(2.2, 1.5, 0.75, 1)
    ..roughnessFactor = 1;
  final vm.Vector3 _q = vm.Vector3.zero();

  void _ensureSmokeMeshes() {
    if (_puffs != null) return;
    InstancedMesh make(VillageMesh m, Material mat) => InstancedMesh(
      geometry: MeshGeometry.fromMeshData(MeshData.build(
        positions: m.positions,
        normals: m.normals,
        colors: m.colors,
        texCoords: m.uvs,
        indices: m.indices,
      )),
      material: mat,
      cullInstances: true,
    );
    _puffs = make(SmokeMesh.puff(), _smokeMat);
    _lights = make(SmokeMesh.light(), _lightMat);
    for (final (mesh, name) in [(_puffs!, 'humo'), (_lights!, 'luces-lejanas')]) {
      _root.add(Node(name: name)
        ..addComponent(InstancedMeshComponent(mesh))
        ..shadowCastingMode = ShadowCastingMode.off
        ..layers = RenderLayers.clouds);
    }
  }

  void _scanSmoke(VillageWorld world) {
    final r = game.config!.radius;
    final now = <int>{
      for (final v in world.near(_me, smokeReach, r))
        if (v.inhabited && v.buildings.isNotEmpty) v.id,
    };
    if (setEquals(now, _smokeIds)) return;
    _smokeIds
      ..clear()
      ..addAll(now);
    _ensureSmokeMeshes();
    _chimneys.clear();
    _puffs!.clearInstances();
    _lights!.clearInstances();
    final windAngle = (world.villages.length * 1.7 + (_seed ?? 0) * 0.37) % 6.28;
    final ids = now.toList()
      ..sort((a, b) => _distanceTo(world.village(a))
          .compareTo(_distanceTo(world.village(b))));
    for (final id in ids) {
      final v = world.village(id);
      final (n, height, size) = switch (v.kind) {
        VillageKind.hamlet => (1, 10.0, 0.9),
        VillageKind.city || VillageKind.metropolis => (4, 20.0, 1.6),
        _ => (2, 14.0, 1.2),
      };
      final (e1, e2) = v.basis;
      var made = 0;
      for (final b in v.buildings) {
        if (made >= n || _chimneys.length >= maxChimneys) break;
        if (b.kind != BuildingKind.house && b.kind != BuildingKind.market) {
          continue;
        }
        final up = v.at(b.u, b.v, r);
        final wind = (e1 * math.cos(windAngle) + e2 * math.sin(windAngle))
          ..normalize();
        _chimneys.add(_Chimney(
          up * (r + b.floor + b.height + b.depth * 0.35),
          up,
          wind,
          height,
          size,
          (v.id * 0.618 + made * 0.37) % 1,
        ));
        made++;
      }
    }
    final zero = vm.Matrix4.zero();
    for (var i = 0; i < _chimneys.length; i++) {
      for (var k = 0; k < _puffsPer; k++) {
        _puffs!.addInstance(zero);
      }
      _lights!.addInstance(zero);
    }
  }

  static double _smooth(double a, double b, double x) {
    final t = ((x - a) / (b - a)).clamp(0.0, 1.0);
    return t * t * (3 - 2 * t);
  }

  void _animateSmoke() {
    final puffs = _puffs, lights = _lights;
    if (puffs == null || lights == null || _chimneys.isEmpty) return;
    final night = _nightness();
    // De día blanco cálido; de noche casi no se ve.
    final day = 1 - night * 0.8;
    _smokeMat.baseColorFactor = vm.Vector4(day, day, day * 1.02, 1);
    final me = _me;
    final t = _clock;
    puffs.updateInstanceTransforms((out) {
      for (var c = 0; c < _chimneys.length; c++) {
        final ch = _chimneys[c];
        final d = ch.base.distanceTo(me);
        // Lejos se encoge hasta desaparecer: nada aparece de golpe.
        final far = 1 - _smooth(smokeFade, smokeReach, d);
        for (var k = 0; k < _puffsPer; k++) {
          final i = c * _puffsPer + k;
          final m = out[i];
          // Cada bocanada tarda ~14 s en subir toda la columna: nace chica
          // y casi opaca, crece y se desvanece al subir.
          final ph = (t / 14 + k / _puffsPer + ch.seed) % 1;
          final sc = ch.size * (0.15 + 0.85 * ph) * _smooth(0, 0.08, ph) * far;
          final alpha =
              0.5 * math.pow(1 - ph, 1.3) * _smooth(0, 0.1, ph) * far;
          puffs.setInstanceColor(
            i,
            _puffColor..setValues(1, 1, 1, alpha.toDouble()),
          );
          if (sc <= 1e-4 || alpha <= 0.005) {
            m.setZero();
            continue;
          }
          final wob = math.sin(t * 0.7 + k * 1.9 + ch.seed * 6) * 0.15 * ph;
          _q
            ..setFrom(ch.base)
            ..addScaled(ch.up, ph * ch.height)
            ..addScaled(ch.wind, math.pow(ph, 1.5) * ch.height * 0.35 + wob);
          m.setIdentity();
          m.setTranslation(_q);
          m.scaleByDouble(sc, sc, sc, 1);
        }
      }
    }, recomputeWinding: false);
    lights.updateInstanceTransforms((out) {
      for (var c = 0; c < _chimneys.length; c++) {
        final ch = _chimneys[c];
        final d = ch.base.distanceTo(me);
        // ~3 px a cualquier distancia; de cerca ya se ven las ventanas.
        final sc = 0.0013 * d * night *
            _smooth(200, 300, d) *
            (1 - _smooth(smokeFade, smokeReach, d));
        final m = out[c];
        if (sc <= 1e-4) {
          m.setZero();
          continue;
        }
        _q
          ..setFrom(ch.base)
          ..addScaled(ch.up, -0.2);
        m.setIdentity();
        m.setTranslation(_q);
        m.scaleByDouble(sc, sc, sc, 1);
      }
    }, recomputeWinding: false);
  }

  /// Bocanadas y luces lejanas en escena (para la medición).
  int get smokeColumns => _chimneys.length;

  // ── Atajo de prueba (§14.9) ────────────────────────────────────────

  static const _testKinds = [
    VillageKind.hamlet,
    VillageKind.town,
    VillageKind.metropolis,
    VillageKind.ruin,
  ];
  int _testNext = 0;

  /// Dónde reaparece en el próximo `respawn` del atajo (o null).
  (vm.Vector3, vm.Vector3)? _jumpSpot;

  /// Solo con `--prueba`: deja al jugador a pie, desmontado, en el borde
  /// del asentamiento más cercano del tipo que toca (caserío, pueblo,
  /// ciudad, ruina; cada llamada pasa al siguiente), mirando a su centro.
  /// True si lo hizo (§14.9).
  bool testJump({bool dev = false}) {
    final world = _world, config = game.config;
    if ((!TestMode.on && !dev) || world == null || config == null) {
      return false;
    }
    final r = config.radius;
    final me = _me.normalized();
    for (var tries = 0; tries < _testKinds.length; tries++) {
      final kind = _testKinds[_testNext];
      _testNext = (_testNext + 1) % _testKinds.length;
      Village? best;
      var bd = double.infinity;
      for (final v in world.villages) {
        if (v.kind != kind) continue;
        // El ermitaño no cuenta como caserío.
        if (kind == VillageKind.hamlet && v.people.length < 2) continue;
        final d = math.acos(v.direction.dot(me).clamp(-1.0, 1.0)) * r;
        if (d < bd) {
          bd = d;
          best = v;
        }
      }
      if (best == null) continue;
      final up = best.direction;
      // Desde el lado del jugador (o desde e1 si ya está encima), justo
      // pasando la última casa, en seco.
      var side = me - up * me.dot(up);
      if (side.length2 < 1e-12) side = best.basis.$1;
      side.normalize();
      final foot = _edgeSpot(best, side, r) ?? up;
      _jumpSpot = (foot * game.flightWorld.surfaceRadius(foot), up * r);
      game.respawn();
      _jumpSpot = null;
      final folk = world.roster[best.folk];
      _notice(
        'Prueba: ${best.kindLabel} ${best.name}',
        detail: '${folk.name} (${folk.fate.name}) · estaba a '
            '${(bd / 100).round() * 100} u · F12: el siguiente tipo',
        secs: 6,
      );
      return true;
    }
    return false;
  }

  /// Un punto en seco, pasando el edificio más lejano (muralla incluida),
  /// a ≥ 3 u de todo muro y calle y en suelo parejo; empieza por el lado
  /// [side] y gira. Null si no hay ninguno (§14.9).
  vm.Vector3? _edgeSpot(Village v, vm.Vector3 side, double r) {
    final (e1, e2) = v.basis;
    final edge = v.clearRadius -
        (v.kind == VillageKind.ruin ? 3 : Village.clearMargin);
    final a0 = math.atan2(side.dot(e2), side.dot(e1));
    vm.Vector3 at(double u, double w) =>
        (v.direction + (e1 * u + e2 * w) / r)..normalize();
    double g(double u, double w) => game.flightWorld.surfaceRadius(at(u, w)) - r;
    vm.Vector3? dry;
    for (final out in [4.0, 7.0, 11.0]) {
      for (var t = 0; t < 16; t++) {
        // 0, +1, −1, +2, −2…: lo más cerca posible de tu lado.
        final step = (t + 1) ~/ 2 * (t.isOdd ? 1 : -1);
        final ang = a0 + step * math.pi / 8;
        final u = math.cos(ang) * (edge + out), w = math.sin(ang) * (edge + out);
        final h = g(u, w);
        if (h <= 0.8) continue;
        dry ??= at(u, w);
        if (!v.clearOf(u, w, 3)) continue;
        // Parejo: sin barranco ni pared de roca delante.
        final hu = g(u + math.cos(ang) * 1.5, w + math.sin(ang) * 1.5);
        final hd = g(u - math.cos(ang) * 1.5, w - math.sin(ang) * 1.5);
        if ((hu - h).abs() > 1.2 || (hd - h).abs() > 1.2) continue;
        return at(u, w);
      }
    }
    return dry;
  }

  // ── En la brújula (§14.5) ──────────────────────────────────────────

  /// Hasta dónde marca la brújula un asentamiento (u).
  static const compassReach = 3000.0;

  /// Los 2 asentamientos (o ruinas) más cercanos a ≤ [compassReach], con
  /// su nombre: para la brújula de todos los jugadores.
  List<({int id, String name, vm.Vector3 at})> radarBlips() {
    final world = _world, config = game.config;
    if (world == null || config == null) return const [];
    final r = config.radius;
    final near = <(double, Village)>[];
    for (final v in world.near(_me, compassReach, r)) {
      if (v.kind == VillageKind.camp) continue;
      near.add((_distanceTo(v), v));
    }
    near.sort((a, b) => a.$1.compareTo(b.$1));
    return [
      for (final (_, v) in near.take(2))
        (
          id: -1000 - v.id,
          name: v.kind == VillageKind.village ? v.name : '${v.name} · ${v.kindLabel}',
          at: v.direction * (r + v.ground),
        ),
    ];
  }

  // ── Llegar a un lugar (§14.5) ──────────────────────────────────────

  void _scanArrival(VillageWorld world) {
    final r = game.config!.radius;
    for (final v in world.near(_me, 80, r)) {
      if (v.kind == VillageKind.camp || _progress.visited.contains(v.id)) {
        continue;
      }
      if (_distanceTo(v) > 60) continue;
      _progress.visited.add(v.id);
      _changed();
      final folk = world.roster[v.folk];
      if (v.kind == VillageKind.ruin) {
        _notice('Ruinas de ${v.name}',
            detail: 'Aquí vivían los ${folk.name}. Busca sus estelas.', secs: 6);
      } else {
        _notice('Llegaste a ${v.name}',
            detail: '${v.kindLabel[0].toUpperCase()}${v.kindLabel.substring(1)} '
                '${folk.ofThem}',
            secs: 5);
      }
      return;
    }
  }

  // ── Charla suelta (§14.4) ──────────────────────────────────────────

  static const chatterReach = 10.0, chatterEvery = 3.0, chatterLasts = 3.5;
  double _chatterAt = 0;
  int _chatterSalt = 0;

  void _scanChatter(VillageWorld world) {
    if (_clock < _chatterAt || panel.value != null) return;
    _Person? who;
    for (final s in _people) {
      if (!s.visible || s.fade < 0.9 || s.distance > chatterReach) continue;
      if (s.sayUntil > _clock || s.person.role == VillagerRole.master) continue;
      if (who == null || s.distance < who.distance) who = s;
    }
    if (who == null) return;
    _chatterAt = _clock + chatterEvery;
    final p = who.person, v = who.village;
    final folk = world.roster[p.folk >= 0 ? p.folk : v.folk];
    final lines = VillageChatter.lines(v, p, folk, hour);
    _chatterSalt = _chatterSalt * 1103515245 + 12345 + p.id.hashCode;
    who
      ..said = VillageChatter.pick(lines, _chatterSalt >> 8, who.said)
      ..sayUntil = _clock + chatterLasts;
    speech.value = (who: '${p.name} · ${folk.name}', line: who.said!);
    _speechUntil = who.sayUntil;
  }

  // ── Estelas de las ruinas (§14.3) ──────────────────────────────────

  static const steleReach = 2.0;
  final List<_Stele> _steles = [];

  _Stele? _nearestStele() {
    _Stele? best;
    var bd = steleReach;
    for (final st in _steles) {
      final d = st.at.distanceTo(_me);
      if (d < bd) {
        bd = d;
        best = st;
      }
    }
    return best;
  }

  void _readStele(_Stele st) {
    final world = _world!;
    final v = st.village;
    final folk = world.roster[v.folk];
    final story = world.chronicles[v.folk];
    final firstOfFolk = !_progress.lore.any((id) {
      final parts = id.split(':');
      final vid = parts.length > 1 ? int.tryParse(parts[1]) : null;
      return vid != null &&
          vid < world.villages.length &&
          world.village(vid).folk == v.folk;
    });
    if (_progress.lore.add(st.id)) _changed();
    _options = const [];
    panel.value = VillagePanel(
      title: 'Estela de ${v.name}',
      subtitle: 'Ruinas ${folk.ofThem} · ${st.k + 1} de 3',
      talk: story.stele(st.k),
      options: const [],
      message: firstOfFolk ? 'Nuevo en la Crónica: los ${folk.name}' : null,
    );
  }

  // ── Invitaciones de entrenadores (§8) ──────────────────────────────

  _Person? _invite;
  final Map<String, double> _declined = {};

  void _scanInvite() {
    final current = _invite;
    if (current != null) {
      if (current.distance > inviteReach + 3 || !current.visible) {
        _invite = null;
        hud.value = null;
      }
      return;
    }
    if (panel.value != null || duels.busy) return;
    for (final s in _people) {
      final p = s.person;
      if (p.role != VillagerRole.trainer || !s.visible || s.fade < 1) continue;
      if (s.distance > inviteReach) continue;
      if (_progress.trainersBeaten[p.id] == day) continue;
      if ((_declined[p.id] ?? -1e9) > _clock - 120) continue;
      _invite = s;
      hud.value = VillageHud(
        '${p.name} te invita a un duelo (Nv ${p.team.last.level})',
        detail: 'E: aceptar · Esc: no, gracias',
      );
      return;
    }
  }

  // ── Teclas (§11) ───────────────────────────────────────────────────

  /// E: acepta una invitación, habla con el aldeano cercano o enfrenta a
  /// un legendario. True si lo atendió.
  bool interact() {
    if (_world == null) return false;
    final inv = _invite;
    if (inv != null) {
      _invite = null;
      hud.value = null;
      _duelTrainer(inv);
      return true;
    }
    if (panel.value != null) {
      close();
      return true;
    }
    final legend = _nearestLegend();
    if (legend != null) {
      _duelLegend(legend);
      return true;
    }
    final s = _nearestPerson(talkReach);
    if (s == null) {
      final st = _nearestStele();
      if (st == null) return false;
      _readStele(st);
      return true;
    }
    _open(s, talk: true);
    return true;
  }

  /// Hay una invitación a duelo o un panel abierto: la E es de ellos
  /// antes que del objetivo único (`recursos.md` §5.1).
  bool get wantsE => _invite != null || panel.value != null;

  /// Aldeanos y legendarios que la E puede tomar como objetivo único
  /// (`recursos.md` §5.1).
  Iterable<InteractOffer> interactOffers() sync* {
    if (_world == null) return;
    for (final l in _legends.values) {
      final body = l.body;
      if (body == null || l.fade <= 0.9) continue;
      final size = body.genome.size;
      final r = size * 0.8;
      yield InteractOffer(
        key: ('legendario', l.legend.number),
        point: body.center.clone(),
        radius: r,
        reach: legendTalk + size - r,
        label: 'E  Enfrentar a ${l.legend.species.name}',
        name: l.legend.species.name,
        act: () {
          _duelLegend(l);
          return true;
        },
      );
    }
    for (final st in _steles) {
      if (st.at.distanceTo(_me) > InteractPicker.maxRange + 1) continue;
      yield InteractOffer(
        key: ('estela', st.id),
        point: st.at.clone(),
        radius: 0.15,
        reach: steleReach,
        label: 'E  Leer la estela',
        name: 'Estela de ${st.village.name}',
        act: () {
          _readStele(st);
          return true;
        },
      );
    }
    for (final s in _people) {
      if (!s.visible || s.fade < 0.9 || s.distance > InteractPicker.maxRange + 1) {
        continue;
      }
      final up = s.at.normalized();
      yield InteractOffer(
        key: ('aldeano', s.person.id),
        point: s.at + up * 0.11,
        radius: 0.08,
        reach: talkReach,
        label: 'E  Hablar con ${s.person.name}',
        name: s.person.name,
        act: () {
          _open(s, talk: true);
          return true;
        },
      );
    }
  }

  /// Esc: rechaza la invitación o cierra el panel. True si lo atendió.
  bool cancel() {
    final inv = _invite;
    if (inv != null) {
      _declined[inv.person.id] = _clock;
      _invite = null;
      hud.value = null;
      return true;
    }
    if (panel.value != null) {
      close();
      return true;
    }
    return false;
  }

  bool get panelOpen => panel.value != null;

  /// Abre el panel de [p], de una aldea que no está en el mundo de las
  /// aldeas: el pueblo del lomo de un colosal (`colosales.md` §10.1).
  /// Sus trueques, enseñanzas y amistad se guardan como los de cualquiera.
  void talkTo(Village v, Villager p) {
    final (e1, e2) = v.basis;
    _open(_Person(v, p, e1, e2), talk: true);
  }

  void close() {
    panel.value = null;
    _options = const [];
  }

  /// 1–6 con el panel abierto: elige una opción.
  bool choose(int index) {
    if (panel.value == null) return false;
    if (index >= 0 && index < _options.length) _options[index].run();
    return true;
  }

  // ── El panel de un aldeano ─────────────────────────────────────────

  String _talkLine = '';
  List<_Option> _options = const [];

  static const _roleLabel = {
    VillagerRole.trader: 'comerciante',
    VillagerRole.sage: 'sabio',
    VillagerRole.master: 'maestro de la liga',
    VillagerRole.trainer: 'entrenador',
    VillagerRole.neighbor: 'vecino',
  };

  void _open(_Person s, {bool talk = false, String? message}) {
    final p = s.person, v = s.village;
    if (talk) {
      _talkLine = VillageRules.talk(p, v, _progress, day, hour);
      _changed();
    }
    final opts = <_Option>[];
    final inv = inventory();
    switch (p.role) {
      case VillagerRole.trader:
        final offers = VillageRules.offers(p, v);
        final n = VillageRules.visibleOffers(p, _progress);
        for (var i = 0; i < n; i++) {
          final o = offers[i];
          opts.add(_Option(
            'Trueque: ${o.label} (quedan ${VillageRules.usesLeft(o, _progress, day)})',
            () {
              final why = VillageRules.tradeBlocked(o, _progress, inv, day);
              if (why == null) {
                VillageRules.trade(o, p, _progress, inv, day);
                _changed();
              }
              _open(s, message: why ?? 'Hecho: recibes ${Items.of(o.get).name} ×${o.getCount}');
            },
          ));
        }
        if (n < offers.length) {
          opts.add(_Option('(más ofertas con más confianza)',
              () => _open(s, message: 'Vuelve a charlar otro día')));
        }
        // Cosecha y pesca por semillas raras y equipo de montura
        // (`pesca_y_cocina.md` §6.6).
        for (final o in HarvestBarter.offers(p)) {
          opts.add(_Option(
            'Trueque: ${o.label} (quedan ${VillageRules.usesLeft(o, _progress, day)})',
            () {
              final why = VillageRules.tradeBlocked(o, _progress, inv, day);
              if (why == null) {
                VillageRules.trade(o, p, _progress, inv, day);
                _changed();
              }
              _open(s, message: why ?? 'Hecho: recibes ${Items.of(o.get).name} ×${o.getCount}');
            },
          ));
        }
      case VillagerRole.sage:
        final w = _world;
        if (w != null && w.chronicles.isNotEmpty) {
          final folk = w.roster[p.folk >= 0 ? p.folk : v.folk];
          final story = w.chronicles[folk.id];
          opts.add(_Option('Historia de los ${folk.name}', () {
            final k = (day + p.id.hashCode).abs() % story.chapters.length;
            _open(s, message: story.chapters[k]);
          }));
        }
        final melody = _melodyFor(v);
        for (final t in VillageRules.teachings(v, melody: melody)) {
          if (_progress.learned.contains(t)) continue;
          opts.add(_Option('Aprender: ${_pretty(t)}', () {
            final why = VillageRules.teachBlocked(p, _progress, t);
            if (why == null) {
              VillageRules.teach(p, _progress, t);
              _changed();
            }
            _open(s, message: why ?? 'Aprendiste ${_pretty(t)}');
          }));
        }
      case VillagerRole.trainer:
        if (_progress.trainersBeaten[p.id] != day) {
          opts.add(_Option('Duelo (Nv ${p.team.last.level})', () {
            close();
            _duelTrainer(s);
          }));
        }
      case VillagerRole.master:
        final m = _memberFor(p);
        if (m != null) {
          final why = _world!.league.blocked(m, _progress);
          opts.add(_Option(
            why ?? 'Retar: ${m.title} · Nv ${m.level}',
            () {
              if (why != null) return _open(s, message: why);
              close();
              _duelLeague(m, s);
            },
          ));
        }
      case VillagerRole.neighbor:
        break;
    }
    final w = _world;
    if (w != null &&
        recruitMove != null &&
        RecruitRules.canRecruit(v, p) &&
        !(isRecruited?.call(p.id) ?? false)) {
      opts.add(_Option('Invitar a vivir en tu base', () => _openRecruit(s)));
    }
    for (final hook in extraOptions) {
      for (final o in hook(v, p, _progress.friendOf(p.id))) {
        opts.add(_Option(o.label, () => _open(s, message: o.run())));
      }
    }
    final q = p.quest;
    if (q != null) {
      final st = VillageRules.questStatus(p, _progress);
      final text = VillageRules.questText(q, speciesName: _speciesName);
      if (st == QuestStatus.offered) {
        opts.add(_Option('Encargo: $text', () {
          VillageRules.accept(p, _progress);
          _changed();
          _open(s, message: 'Aceptaste: $text');
        }));
      } else if (st == QuestStatus.accepted) {
        opts.add(_Option('Entregar: $text', () {
          final out = VillageRules.turnIn(p, _progress, inv, _companion());
          if (out != null) _changed();
          _open(s, message: out == null ? 'Todavía no: $text' : 'Gracias. Recibes $out');
        }));
      }
    }
    // Encargo de comida («tráeme 5 truchas», §6.6).
    final food = HarvestBarter.quest(p.id);
    if (food != null &&
        (p.role == VillagerRole.neighbor || p.role == VillagerRole.trader)) {
      final st = VillageRules.questStatus(p, _progress, quest: food);
      final text = VillageRules.questText(food);
      final reward = Items.of(food.rewardItem).name.toLowerCase();
      if (st == QuestStatus.offered) {
        opts.add(_Option('Encargo: $text (da $reward)', () {
          VillageRules.accept(p, _progress, quest: food);
          _changed();
          _open(s, message: 'Aceptaste: $text');
        }));
      } else if (st == QuestStatus.accepted) {
        opts.add(_Option('Entregar: $text', () {
          final out =
              VillageRules.turnIn(p, _progress, inv, null, quest: food);
          if (out != null) _changed();
          _open(s, message: out == null ? 'Todavía no: $text' : 'Gracias. Recibes $out');
        }));
      }
    }
    _options = opts;
    final friend = _progress.friendOf(p.id);
    panel.value = VillagePanel(
      title: p.name,
      subtitle: '${_roleLabel[p.role]} de ${v.name}'
          '${_world == null ? '' : ' · ${_world!.roster[p.folk >= 0 ? p.folk : v.folk].name}'}'
          ' · amistad $friend',
      talk: _talkLine,
      options: [for (final o in opts) o.label],
      message: message,
    );
  }

  // ── Reclutar (§15) ─────────────────────────────────────────────────

  /// El panel de las tres vías para que [s] se mude a tu base.
  void _openRecruit(_Person s, {String? message}) {
    final w = _world;
    if (w == null) return;
    final p = s.person, v = s.village;
    final t = RecruitRules.terms(w, v, p);
    final f = _progress.friendOf(p.id);
    final m = t.mission;
    String list(Map<String, int> items) => [
      for (final e in items.entries)
        '${Items.of(e.key).name.toLowerCase()} ×${e.value}',
    ].join(', ');
    final taken = RecruitRules.missionTaken(p, _progress);
    final opts = <_Option>[
      _Option(
        'Por amistad ($f de ${RecruitRules.friendNeeded})',
        () => _recruit(s, RecruitWay.friendship, t),
      ),
      _Option('Pagar: ${list(t.pay)}', () => _recruit(s, RecruitWay.payment, t)),
      if (!taken)
        _Option('Misión: ${m.text}', () {
          if (f < RecruitRules.listenFrom) {
            return _openRecruit(s,
                message: RecruitRules.blocked(
                    RecruitWay.mission, t, p, _progress, has: _has));
          }
          _progress.recruitMissions.add(p.id);
          _changed();
          _openRecruit(s, message: 'Aceptaste: ${m.text}');
        })
      else
        _Option('Cumplir la misión: ${m.text}',
            () => _recruit(s, RecruitWay.mission, t)),
      _Option('Volver', () => _open(s)),
    ];
    _options = opts;
    final folk = RecruitRules.folkOf(w, v, p);
    panel.value = VillagePanel(
      title: 'Invitar a ${p.name}',
      subtitle: '${RecruitRules.trade(v, p)} de ${v.name} · ${folk.name}'
          ' · amistad $f',
      talk: _recruitLine(p, folk.name),
      options: [for (final o in opts) o.label],
      message: message,
    );
  }

  String _recruitLine(Villager p, String folk) => switch (p.temper) {
    Temper.kind => '¿Vivir en tu base? Me gustaría ayudar.',
    Temper.grumpy => 'No dejo mi casa por cualquiera.',
    Temper.curious => '¿Cómo es tu base? Nunca vi una de cerca.',
    Temper.shy => 'Los $folk no solemos irnos lejos…',
  };

  bool _has(String item, int count) => inventory().count(item) >= count;

  void _recruit(_Person s, RecruitWay way, RecruitTerms t) {
    final w = _world, move = recruitMove;
    if (w == null || move == null) return;
    final p = s.person, v = s.village;
    final why = RecruitRules.blocked(way, t, p, _progress, has: _has);
    if (why != null) return _openRecruit(s, message: why);
    final r = RecruitRules.recruitOf(w, v, p, way);
    // La granja dice si hay base, cama y lugar antes de cobrar (§15.3).
    final no = recruitCheck?.call(r);
    if (no != null) return _openRecruit(s, message: no);
    final inv = inventory();
    for (final e in RecruitRules.cost(way, t).entries) {
      inv.remove(e.key, e.value);
    }
    _progress.recruitMissions.remove(p.id);
    _changed();
    final said = move(r);
    close();
    _notice('${p.name}: «Junto mis cosas y voy»', detail: said, secs: 6);
    // Se va de la aldea: se rearma la gente en el próximo vistazo.
    _activeVillages.clear();
  }

  String _pretty(String id) {
    if (id.startsWith('melodia_')) {
      final l = legendByNumber(int.tryParse(id.substring(8)) ?? 0);
      return 'la melodía ${_progress.legendSeen.contains(l?.number) ? 'de ${l?.species.name}' : 'antigua'}';
    }
    final words = id.split('_').skip(1).join(' ');
    return id.startsWith('receta_') ? 'receta: $words' : 'pieza: $words';
  }

  String? _melodyFor(Village v) {
    final w = _world!;
    for (var i = 0; i < legends.length; i++) {
      if (legends[i].condition == LegendCondition.melody &&
          w.legendHomes[i].teacherVillage == v.id) {
        return legends[i].melody;
      }
    }
    return null;
  }

  String _speciesName(int n) {
    final level = creatures.codex.levelOf(n);
    final s = speciesOf(n);
    return s == null ? '#$n' : (level.index >= 1 ? s : 'una criatura rara (#$n)');
  }

  /// Nombre de la especie (del Códice o de los legendarios).
  static String? speciesOf(int n) =>
      legendByNumber(n)?.species.name ?? speciesByNumber(n)?.name;

  (int, String)? _companion() {
    final c = creatures.party.out;
    if (c == null) return null;
    return (c.genome.species.number, c.genome.species.family.name);
  }

  LeagueMember? _memberFor(Villager p) {
    final league = _world!.league;
    for (final m in [...league.masters, ...league.council, league.champion]) {
      if (m.villagerId == p.id) return m;
    }
    return null;
  }

  // ── Duelos (§8) ────────────────────────────────────────────────────

  void _duelTrainer(_Person s) {
    final p = s.person;
    duels.requestDuel(
      DuelRequest(
        id: 'entrenador:${p.id}',
        kind: DuelKind.trainer,
        title: 'Entrenador ${p.name}',
        center: _worldPos(s),
        zoneRadius: 6,
        team: p.team,
        coop: false,
      ),
      (out) {
        if (!out.won) return _notice('${p.name}: ¡buen duelo! Vuelve cuando quieras');
        _progress.trainersBeaten[p.id] = day;
        _progress.addFriend(p.id, 10);
        final c = Culture.of(s.village.culture);
        final reward = c.trades[p.name.length % c.trades.length].$3;
        inventory().add(reward, 2);
        _changed();
        _notice('Venciste a ${p.name}', detail: 'Recibes ${Items.of(reward).name} ×2');
      },
    );
  }

  void _duelLeague(LeagueMember m, _Person s) {
    final league = _world!.league;
    duels.requestDuel(
      DuelRequest(
        id: m.id,
        kind: m.kind,
        title: m.title,
        center: _worldPos(s),
        zoneRadius: m.kind == DuelKind.master ? 8 : 10,
        team: m.team,
      ),
      (out) {
        if (!out.won) return _notice('${m.title}: entrena y vuelve');
        league.win(m, _progress);
        _changed();
        switch (m.kind) {
          case DuelKind.master:
            _notice('¡Insignia de ${m.elementLabel}!',
                detail: '${_progress.badges.length}/${League.badgesNeeded} insignias');
          case DuelKind.council:
            _notice('Venciste a ${m.name} del consejo',
                detail: '${_progress.council.length}/${league.council.length}');
          default:
            _notice('¡Eres campeón de la liga!',
                detail: 'Algo despertó en el estadio, a mediodía…', secs: 8);
        }
      },
    );
  }

  vm.Vector3 _worldPos(_Person s) {
    final r = game.config!.radius;
    Routine.pose(s.person, hour, secondsPerHour, _pose,
        pace: Routine.speed * s.village.scale);
    final d = s.village.at(_pose.u, _pose.v, r);
    return d * (r + _pose.h);
  }

  // ── Legendarios (§9) ───────────────────────────────────────────────

  final Map<int, _LegendLive> _legends = {};
  FlightCreatureWorld? _creatureWorld;

  void _scanLegends(VillageWorld world) {
    final me = _me;
    final r = game.config!.radius;
    final dir = me.normalized();
    final clouds = game.cloudField;
    for (var i = 0; i < legends.length; i++) {
      final legend = legends[i];
      final home = world.legendHomes[i];
      final hd = home.direction;
      final dist = math.acos(dir.dot(hd).clamp(-1.0, 1.0)) * r;
      final near = dist < legendReach;
      var wanted = false;
      if (near && !_progress.legendDefeated.contains(legend.number)) {
        var cover = 0.0;
        if (clouds != null) {
          final mid = (clouds.innerRadius + clouds.outerRadius) / 2;
          cover = clouds.patch(hd * mid);
        }
        final c = creatures.party.out;
        wanted = legend.met(LegendContext(
          day: day,
          hour: hour,
          cloudCover: cover,
          leagueWon: _progress.leagueWon,
          learned: _progress.learned,
          companionFamily: c?.genome.species.family.name,
          bondedSpecies: creatures.codex.bondedSpecies,
        ));
      }
      final live = _legends[legend.number];
      if (wanted && live == null) {
        _spawnLegend(legend, home, r);
      } else if (live != null) {
        live.wanted = wanted;
      }
    }
  }

  void _spawnLegend(Legend legend, LegendHome home, double r) {
    final live = _LegendLive(legend, home)..wanted = true;
    _legends[legend.number] = live;
    final seed = (_seed ?? 0) * 31 + legend.number;
    _legendMeshAsync(legend.number, seed).then((data) {
      if (!identical(_legends[legend.number], live)) return;
      final g = CreatureGenome(legend.species, seed);
      final world = _creatureWorld ??= FlightCreatureWorld(game.flightWorld);
      final up = home.direction;
      // Solo la manta flota en el aire (sobre su roca, §9). Las demás,
      // serpientes incluidas, se apoyan en el suelo de verdad (o nadan en
      // el agua de verdad): antes las serpientes flotaban a la altura del
      // atlas y quedaban medio enterradas (pedido del dueño, 2026-12-06).
      final swimmer = legend.species.plan == BodyPlan.manta;
      final LocalGround ground;
      final vm.Vector3 at;
      if (swimmer) {
        at = up * (r + home.height);
        // Flota: una columna de «agua» de mentira bajo él.
        ground = LocalGround(point: up * (r + home.height - 2), normal: up,
            waterHeight: 4);
      } else {
        ground = _broadGround(world, world.groundPoint(up * r), g.size);
        final lying = legend.species.plan != BodyPlan.quadruped;
        at = lying
            ? ground.point +
                up * (ground.waterHeight > 0
                    ? ground.waterHeight * 0.5
                    : g.spineRadii()[0])
            : ground.point;
      }
      var heading = _me - at;
      heading -= up * heading.dot(up);
      if (heading.length2 < 1e-6) heading = up.cross(vm.Vector3(0, 1, 0));
      live
        ..swimmer = swimmer
        ..body = (CreatureBody(g,
                position: at,
                heading: heading.normalized(),
                ground: ground)
              ..footQuery = swimmer ? null : world.groundPoint)
        ..model = CreatureModel(
          data,
          glowColor: _linear(legend.species.palette.glow ?? 0xffffff),
        );
      live.shown = Float64List(live.body!.joints.length * 12);
      live.homePos.setFrom(at);
      if (!swimmer) live.body!.settleFeet();
      _root.add(live.model!.root);
    });
  }

  void _stepLegends(double dt) {
    if (_legends.isEmpty) return;
    final me = _me;
    final gone = <int>[];
    for (final live in _legends.values) {
      final body = live.body, model = live.model;
      if (body == null || model == null) {
        if (!live.wanted) gone.add(live.legend.number);
        continue;
      }
      final target = live.wanted ? 1.0 : 0.0;
      live.fade = (live.fade + (target > live.fade ? dt : -dt) / 2).clamp(0.0, 1.0);
      if (live.fade <= 0 && !live.wanted) {
        gone.add(live.legend.number);
        continue;
      }
      // Suelo a 10 Hz (los que flotan, no).
      live.groundAcc += dt;
      if (!live.swimmer && live.groundAcc > 0.1) {
        live.groundAcc = 0;
        final g = _broadGround(
            _creatureWorld!, body.center, body.genome.size);
        body.ground.point.setFrom(g.point);
        body.ground.normal.setFrom(g.normal);
        body.ground.waterHeight = g.waterHeight;
        body.settleFeet();
      }
      _guardianStep(live, body, me, dt);
      const step = 1 / 60;
      live.stepAcc += dt;
      var n = 0;
      while (live.stepAcc >= step && n < 4) {
        body.step(step);
        live.stepAcc -= step;
        n++;
      }
      if (live.stepAcc > step) live.stepAcc = 0;
      body.interpolatedFrames(live.stepAcc / step, live.shown!);
      final ease = live.fade * live.fade * (3 - 2 * live.fade);
      model.root.visible = live.fade > 0;
      final dist = body.center.distanceTo(me);
      model.castShadow = dist < 60;
      model.pose(live.shown!, ease, body.center);
      live.distance = dist;
      if (live.fade > 0.5 && dist < 150 &&
          _progress.legendSeen.add(live.legend.number)) {
        _changed();
        _notice('Algo enorme te observa…', detail: live.legend.clue, secs: 6);
      }
    }
    for (final n in gone) {
      _legends.remove(n)?.model?.dispose();
    }
  }

  /// Un plano de suelo que abarca el cuerpo (§9.4): de cuatro puntos del
  /// suelo de verdad a los lados del centro, no de un punto. Así una
  /// serpiente larga o un ciervo en una loma se apoyan sin hundirse.
  static LocalGround _broadGround(
      FlightCreatureWorld world, vm.Vector3 at, double size) {
    final local = world.localGround(at);
    final up = at.normalized();
    var t = up.cross(vm.Vector3(0, 1, 0));
    if (t.length2 < 1e-6) t = up.cross(vm.Vector3(1, 0, 0));
    t.normalize();
    final b = up.cross(t)..normalize();
    final span = math.max(0.6, size * 0.5);
    final pf = world.groundPoint(at + t * span);
    final pb = world.groundPoint(at - t * span);
    final pr = world.groundPoint(at + b * span);
    final pl = world.groundPoint(at - b * span);
    final n = (pf - pb).cross(pr - pl);
    if (n.dot(up) < 0) n.negate();
    if (n.length2 < 1e-12) return local;
    n.normalize();
    // El punto: el más alto entre el centro y el promedio (que nada quede
    // bajo el suelo en una loma convexa).
    final mid = (pf + pb + pr + pl) / 4;
    final point = mid.dot(up) > local.point.dot(up) ? mid : local.point;
    return LocalGround(
        point: point, normal: n, waterHeight: local.waterHeight);
  }

  /// La conducta del guardián (`aldeas_y_liga.md` §9.4): reposo con
  /// respiración y mirada; al acercarte se alza, se sacuden y te mira;
  /// gira el cuerpo hacia ti con pasos cortos sin dejar su lugar.
  void _guardianStep(
      _LegendLive live, CreatureBody body, vm.Vector3 me, double dt) {
    final up = body.center.normalized();
    final toMe = me - body.center;
    final flat = toMe - up * toMe.dot(up);
    final fwd = body.forward;
    final err = flat.length2 < 1e-8
        ? 0.0
        : math.acos(flat.normalized().dot(fwd).clamp(-1.0, 1.0));
    final want = live.mood.step(dt, live.distance, err);
    final legged = body.genome.species.legCount > 0;
    if (legged) {
      if (want.shake) {
        body.gesture = BodyGesture.shake;
      } else if (body.gesture != BodyGesture.shake) {
        body.gesture = want.resting ? BodyGesture.sit : BodyGesture.stand;
      }
    }
    if (want.noticed && live.fade > 0.5 &&
        _progress.legendSeen.contains(live.legend.number)) {
      // Sin «acércate» (`ui.md` §12): de cerca sale «E» bajo la mira.
      _notice('${live.legend.species.name} se alza y te mira', secs: 4);
    }
    if (want.lookAtPlayer) {
      body.lookTarget = me + up * 0.15;
    } else {
      final side = up.cross(fwd)..normalize();
      final dir = fwd * math.cos(want.idleYaw) +
          side * math.sin(want.idleYaw) +
          up * want.idlePitch;
      body.lookTarget = body.headPosition + dir * 8;
    }
    // Girar hacia ti: pasos cortos, sin alejarse más de 2,5 u de su
    // lugar ni echarse encima del jugador.
    final size = body.genome.size;
    if (want.facePlayer &&
        flat.length > legendTalk * 0.6 &&
        body.center.distanceTo(live.homePos) < 2.5 + size) {
      body.desiredVelocity.setFrom(flat.normalized() * (0.3 * size));
    } else {
      body.desiredVelocity.setZero();
    }
  }

  _LegendLive? _nearestLegend() {
    for (final l in _legends.values) {
      final reach = legendTalk + (l.body?.genome.size ?? 0);
      if (l.fade > 0.9 && l.distance < reach) return l;
    }
    return null;
  }

  void _duelLegend(_LegendLive l) {
    final legend = l.legend;
    final lvl = 60 + legends.indexOf(legend) * 2;
    duels.requestDuel(
      DuelRequest(
        id: 'guardian:${legend.number}',
        kind: DuelKind.guardian,
        title: legend.species.name,
        center: l.body!.center.clone(),
        zoneRadius: 14,
        team: [DuelCreature(legend.number, lvl, (_seed ?? 0) * 31 + legend.number)],
      ),
      (out) {
        if (!out.won) return _notice('${legend.species.name} se aleja… por ahora');
        _progress.legendDefeated.add(legend.number);
        _changed();
        l.wanted = false;
        _notice('Venciste a ${legend.species.name}',
            detail: 'Ahora puedes vincularte con su ofrenda', secs: 8);
        onLegendaryDefeated?.call(legend.number);
      },
    );
  }

  /// Legendarios a la vista (para la medición).
  int get legendsShown => _legends.values.where((l) => l.fade > 0).length;

  // ── Marcas en pantalla (§11) ───────────────────────────────────────

  List<NameTag> _tags() {
    final world = _world;
    if (world == null) return const [];
    final out = <NameTag>[];
    final r = game.config!.radius;
    for (final id in _activeVillages) {
      final v = world.village(id);
      if (v.kind == VillageKind.camp) continue;
      final d = _distanceTo(v);
      if (d > 60 || d < 4) continue;
      final up = v.direction;
      out.add((
        at: up * (r + v.ground + 2.2 * v.scale),
        name: v.kind == VillageKind.village ? v.name : '${v.name} · ${v.kindLabel}',
        far: (d / 60).clamp(0.0, 1.0),
      ));
    }
    // Lo que se ve volando: los 3 más cercanos entre 60 y 1200 u (§14.5).
    final far = <(double, Village)>[];
    for (final v in world.near(_me, 1200, r)) {
      if (v.kind == VillageKind.camp) continue;
      final d = _distanceTo(v);
      if (d > 60 && d <= 1200) far.add((d, v));
    }
    far.sort((a, b) => a.$1.compareTo(b.$1));
    for (final (d, v) in far.take(3)) {
      final label = _progress.visited.contains(v.id) ? v.name : v.kindLabel;
      final lift = v.kind == VillageKind.ruin ? 14.0 : 16.0;
      out.add((
        at: v.direction * (r + v.ground + lift),
        name: '$label · ${(d / 50).round() * 50} u',
        far: (d / 1200).clamp(0.0, 1.0),
      ));
    }
    for (final s in _people) {
      if (s.fade < 0.9 || s.distance > 25) continue;
      final p = s.person;
      String? label;
      if (p.role == VillagerRole.master) {
        final m = _memberFor(p);
        if (m != null) label = '${m.title} · Nv ${m.level}';
      } else if (s.distance < talkReach * 2.5) {
        label = '${p.name} · E: hablar';
      }
      if (label == null) continue;
      final pos = _worldPos(s);
      out.add((
        at: pos + pos.normalized() * (0.32 * s.village.scale),
        name: label,
        far: (s.distance / 25).clamp(0.0, 1.0),
      ));
    }
    for (final l in _legends.values) {
      final body = l.body;
      if (body == null || l.fade < 0.5 || l.distance > 200) continue;
      final seen = _progress.legendSeen.contains(l.legend.number);
      out.add((
        at: body.center + body.center.normalized() * (body.genome.size * 0.8),
        name: seen
            ? (l.distance < legendTalk + body.genome.size
                ? '${l.legend.species.name} · E: enfrentar'
                : l.legend.species.name)
            : '???',
        far: (l.distance / 200).clamp(0.0, 1.0),
      ));
    }
    return out;
  }
}

class _Option {
  const _Option(this.label, this.run);
  final String label;
  final void Function() run;
}

class _Person {
  _Person(this.village, this.person, this.e1, this.e2)
    : seed = (person.id.hashCode & 0xffff) / 0xffff * 6.28;
  final Village village;
  final Villager person;
  final vm.Vector3 e1, e2;
  final double seed;

  /// Dónde está parado (pies), al día con el cuadro.
  final vm.Vector3 at = vm.Vector3.zero();
  double fade = 0, phase = 0, distance = 1e9;
  bool visible = false;

  /// Cuerpo de su raza: alto y ancho (§14.1).
  double tall = 1, wide = 1;

  /// Lo que dice en voz alta y hasta cuándo (§14.4).
  String? said;
  double sayUntil = 0;
}

/// Una estela de unas ruinas: su capítulo [k] y dónde está (§14.3).
class _Stele {
  _Stele(this.village, this.k, this.at);
  final Village village;
  final int k;
  final vm.Vector3 at;
  String get id => 'estela:${village.id}:$k';
}

/// Una chimenea con su columna de humo y su luz lejana (§14.5).
class _Chimney {
  _Chimney(this.base, this.up, this.wind, this.height, this.size, this.seed);
  final vm.Vector3 base, up, wind;
  final double height, size, seed;
}

class _LegendLive {
  _LegendLive(this.legend, this.home) : mood = GuardianMood(legend.number);
  final Legend legend;
  final LegendHome home;

  /// Reposo, alzarse y mirarte (§9.4).
  final GuardianMood mood;

  /// Dónde apareció (no se aleja de ahí al girar hacia el jugador).
  final vm.Vector3 homePos = vm.Vector3.zero();
  CreatureBody? body;
  CreatureModel? model;
  Float64List? shown;
  bool wanted = false, swimmer = false;
  double fade = 0, stepAcc = 0, groundAcc = 0, distance = 1e9;
}

typedef _VillageJob = ({double radius, Village village});

// Fuera de la clase: el cierre no debe capturar el controlador.
Future<VillageWorld> _plan(PlanetConfig config) =>
    Isolate.run(() => VillagePlanner.build(config));

Future<CreatureMeshData> _legendMeshAsync(int number, int seed) =>
    WorkerPool.heavy.run((Object? _) => _legendMesh(number, seed), null);

// Corre en un isolate.
List<VillageMeshes> _villageMeshes(_VillageJob job) =>
    VillageMeshBuilder(job.radius).buildParts(job.village);

// Corre en un isolate: la malla con skinning de un legendario (fase 5).
CreatureMeshData _legendMesh(int number, int seed) {
  final g = CreatureGenome(legendByNumber(number)!.species, seed);
  final m = CreatureMesh(g);
  return CreatureMeshData(
    m.main.interleaved(),
    m.main.indices(),
    m.glow.interleaved(),
    m.glow.indices(),
    Float64List.fromList(m.restFrames),
    m.body.joints.length,
  );
}
