import 'dart:convert';
import 'dart:io';
import 'dart:isolate';
import 'dart:math' as math;

import 'package:flutter/foundation.dart';
import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../../app/render_layers.dart';
import '../../creatures/domain/creature_family.dart';
import '../../planet/domain/planet_config.dart';
import '../../planet/domain/terrain_sampler.dart';
import '../../scenery/data/mesh_arrays.dart';
import '../../world/presentation/world_game.dart';
import '../data/gate_meshes.dart';
import '../domain/altar_races.dart';
import '../domain/race.dart';
import '../domain/race_tracks.dart';
import '../domain/skill_crystals.dart';
import '../domain/terrain_course.dart';
import 'altar_panel.dart';
import 'race_controller.dart';
import '../../../core/session/paused_features.dart';
import '../../../core/save/save_paths.dart';
import '../../../core/workers/worker_pool.dart';

/// Las pistas del mundo, sus postes y muelles, la E para largar y los
/// cristales de habilidad (`carreras_tierra_agua.md` §3–§5). Se engancha
/// a [RaceController] (cuadro, nombres, fin de carrera) sin que este
/// sepa de pistas.
class TrackController {
  TrackController(
    this.game,
    this.race, {
    required this.mountKind,
    required this.mountKey,
    required this.say,
  }) {
    final frame = game.onRaceFrame;
    game.onRaceFrame = (dt) {
      frame?.call(dt);
      _frame(dt);
    };
    final tags = game.raceTags;
    game.raceTags = () => [...?tags?.call(), ..._tags()];
    race
      ..effects = (() => crystals.effectsFor(mountKey()))
      ..onFinish = _onFinish;
  }

  final WorldGame game;
  final RaceController race;

  /// Qué se monta ahora: null a pie o en el ave; si no, el tipo de la
  /// compañera montada.
  final MountKind? Function() mountKind;

  /// Clave de la montura para los cristales ('ave' o la compañera).
  final String Function() mountKey;

  /// Un aviso corto en pantalla.
  final void Function(String text) say;

  /// Se lee una vez: es del jugador, no del mundo.
  final RaceCrystals crystals = _Store.load();

  /// Hasta dónde se ven los postes (u) y desde cuánto se arma el circuito.
  static const seeRange = 1500.0;

  /// Postes abiertos por un altar: se ven desde aquí (u).
  static const openRange = 3000.0;

  /// Distancia a la que la E larga (u).
  static const reach = 6.0, dockReach = 9.0;

  int? _seed;
  PlanetConfig? _config;
  TerrainSampler? _sampler;
  List<RaceTrack> _tracks = const [];
  bool _loading = false;

  /// Circuitos armados por id de pista (null: no cabe).
  final Map<int, RaceCourse?> _courses = {};
  bool _building = false;

  /// Postes y muelles en escena, por id de pista.
  final Map<int, Node> _nodes = {};
  final Map<Node, ({double start, bool grow})> _fades = {};
  double _clock = 0, _scanAt = 0;
  RaceTrack? _near;

  // ── Altar (§5.1) ──

  /// El panel del altar abierto, o null.
  final ValueNotifier<AltarPanel?> altar = ValueNotifier(null);

  /// Más lejos que esto del altar, el panel se cierra (u).
  static const altarReach = 10.0;

  /// Ids de las salidas que pone el altar (no son pistas del atlas).
  static const altarLand = -2, altarWater = -1;

  vm.Vector3? _altarAt;
  AltarRaces? _altarPlan;
  bool _altarPlanning = false;
  String? _altarMessage;
  double _altarRefresh = 0;

  /// Las salidas del altar: postes y muelles como los de una pista.
  final List<RaceTrack> _extra = [];

  /// Dónde va el poste de una salida del altar (si no, sobre el terreno).
  final Map<int, vm.Vector3> _placeAt = {};

  bool get altarOpen => altar.value != null;

  Iterable<RaceTrack> get _all => _extra.isEmpty ? _tracks : [..._tracks, ..._extra];

  static MeshGeometry? _postGeo, _dockGeo;
  static final _mat = PhysicallyBasedMaterial()
    ..baseColorFactor = vm.Vector4(1, 1, 1, 1)
    ..vertexColorWeight = 1
    ..emissiveFactor = vm.Vector4(0.04, 0.035, 0.03, 1)
    ..roughnessFactor = 0.9;

  String _key(RaceTrack t) => '${_seed ?? 0}:${t.id}';

  // ── Cuadro ─────────────────────────────────────────────────────────

  void _frame(double dt) {
    // En pausa (dueño 2026-12-11): ni postes, ni muelles, ni altar.
    if (Paused.races) return;
    final config = game.config;
    if (config?.atlas == null) return;
    if (config!.seed != _seed && !_loading) _load(config);
    _clock += dt;
    _stepFades();
    _stepAltar();
    if (_clock < _scanAt) return;
    _scanAt = _clock + 0.5;
    _scan();
  }

  Future<void> _load(PlanetConfig config) async {
    _loading = true;
    for (final n in _nodes.values) {
      game.scene.remove(n);
    }
    _nodes.clear();
    _fades.clear();
    _courses.clear();
    _extra.clear();
    _placeAt.clear();
    _altarAt = null;
    _altarPlan = null;
    altar.value = null;
    _seed = config.seed;
    _config = config;
    _tracks = const [];
    final sampler = TerrainSampler(config);
    _sampler = sampler;
    race.ground = SamplerCourseGround(sampler);
    try {
      final tracks = await Isolate.run(() {
        final ground = SamplerCourseGround(TerrainSampler(config));
        return RaceTracks.near(config.atlas!, ground);
      });
      if (_seed == config.seed) _tracks = tracks;
    } catch (_) {
      // Sin pistas: el resto del juego sigue igual.
    } finally {
      _loading = false;
    }
  }

  vm.Vector3 get _me => game.localState.active.position;

  double _range(RaceTrack t) => t.id >= 0 && crystals.opened.contains(_key(t))
      ? openRange
      : seeRange;

  void _scan() {
    final me = _me;
    final up = me.normalized();
    final radius = game.config?.radius ?? 1;
    RaceTrack? near;
    var nearD = double.infinity;
    RaceTrack? toBuild;
    var buildD = double.infinity;
    final seen = <int>{};
    for (final t in _all) {
      final d = math.acos(up.dot(t.start).clamp(-1.0, 1.0)) * radius;
      if (d > _range(t)) continue;
      if (!_courses.containsKey(t.id)) {
        if (d < buildD) {
          buildD = d;
          toBuild = t;
        }
        continue;
      }
      if (_courses[t.id] == null) continue;
      seen.add(t.id);
      _nodes[t.id] ??= _addNode(t);
      final r = t.kind == RaceKind.water ? dockReach : reach;
      final at = _nodes[t.id]!.position;
      final dd = at.distanceTo(me);
      if (dd < r && dd < nearD) {
        nearD = dd;
        near = t;
      }
    }
    for (final id in _nodes.keys.toList()) {
      if (!seen.contains(id)) _fadeOut(_nodes.remove(id)!);
    }
    _near = near;
    if (toBuild != null && !_building) _build(toBuild);
  }

  /// Arma el circuito de [t] en un isolate (uno a la vez, §3).
  Future<void> _build(RaceTrack t) async {
    final config = _config;
    if (config == null) return;
    _building = true;
    final seed = _seed;
    try {
      final course = await WorkerPool.heavy.run(
        (Object? _) => TerrainCourse.build(
          at: t.start,
          forward: t.forward,
          kind: t.kind,
          ground: SamplerCourseGround(TerrainSampler(config)),
        ),
        null,
      );
      if (seed == _seed) _courses[t.id] = course;
    } catch (_) {
      if (seed == _seed) _courses[t.id] = null;
    } finally {
      _building = false;
    }
  }

  Node _addNode(RaceTrack t) {
    final water = t.kind == RaceKind.water;
    final geo = water
        ? (_dockGeo ??= _geo(GateMeshes.dock()))
        : (_postGeo ??= _geo(GateMeshes.post()));
    final config = _config!;
    final sampler = _sampler!;
    final d = t.start;
    final h = sampler.elevation(d.x, d.y, d.z) * config.maxElevation;
    final surface = water ? math.max(0.0, h) : h;
    final up = d.normalized();
    final z = (t.forward - up * t.forward.dot(up))..normalize();
    final x = up.cross(z)..normalize();
    final node = Node(name: 'pista-${t.id}', mesh: Mesh(geo, _mat))
      ..position = _placeAt[t.id] ?? up * (config.radius + surface)
      ..rotation = vm.Quaternion.fromRotation(vm.Matrix3.columns(x, up, z))
      ..shadowCastingMode = ShadowCastingMode.off
      ..layers = RenderLayers.clouds;
    game.scene.add(node);
    node.scale = vm.Vector3.all(0.001);
    _fades[node] = (start: _clock, grow: true);
    return node;
  }

  static MeshGeometry _geo(MeshArrays m) => MeshGeometry.fromMeshData(
    MeshData.build(
      positions: m.positions,
      normals: m.normals,
      colors: m.colors,
      texCoords: m.uvs,
      indices: m.indices,
    ),
  );

  // Fundidos: nada aparece ni se va de golpe.
  static const _fadeTime = 0.6;

  void _fadeOut(Node n) => _fades[n] = (start: _clock, grow: false);

  void _stepFades() {
    final done = <Node>[];
    _fades.forEach((n, f) {
      final t = ((_clock - f.start) / _fadeTime).clamp(0.0, 1.0);
      final k = t * t * (3 - 2 * t);
      n.scale = vm.Vector3.all(math.max(f.grow ? k : 1 - k, 0.001));
      if (t >= 1) done.add(n);
    });
    for (final n in done) {
      if (!_fades.remove(n)!.grow) game.scene.remove(n);
    }
  }

  // ── E y cristales ──────────────────────────────────────────────────

  /// Montado en una compañera con un poste o muelle al alcance: la E es
  /// suya (antes que bajarse). A pie la E sigue siendo para montar.
  bool get wantsE =>
      _near != null &&
      mountKind() != null &&
      !(race.active && !race.finishedRace);

  bool _canRide(RaceKind kind) {
    final m = mountKind();
    return switch (kind) {
      RaceKind.land => m == MountKind.land || m == MountKind.amphibious,
      RaceKind.water => m == MountKind.water || m == MountKind.amphibious,
      RaceKind.air => true,
    };
  }

  /// E junto al poste: larga su carrera si se va montado como toca.
  void interact() {
    final t = _near;
    final config = _config;
    if (t == null || config == null) return;
    if (!_canRide(t.kind)) {
      say(
        t.kind == RaceKind.land
            ? 'Monta una criatura de tierra para correr aquí'
            : 'Monta una criatura de agua para correr aquí',
      );
      return;
    }
    race.startCourse(
      at: t.start * config.radius,
      forward: t.forward,
      kind: t.kind,
      // Las salidas del altar no son pistas: sin cristal de primera vez.
      track: t.id < 0 ? null : _key(t),
    );
    final c = crystals.equipped[mountKey()];
    if (c != null) say('Llevas el ${c.label.toLowerCase()}');
  }

  /// 1–6 junto a un poste: pone o saca ese cristal en la montura actual
  /// (§4). true si la tecla era suya.
  bool equip(int index) {
    if (_near == null || index < 0 || index >= SkillCrystal.values.length) {
      return false;
    }
    final c = SkillCrystal.values[index];
    final mount = mountKey();
    final had = crystals.equipped[mount] == c;
    if (!crystals.toggle(mount, c)) {
      say('Aún no tienes el ${c.label.toLowerCase()}');
      return true;
    }
    say(
      had ? 'Sacaste el ${c.label.toLowerCase()}' : '${c.label}: ${c.effect}',
    );
    _save();
    return true;
  }

  /// E en el altar de la base (§5, §5.1): abre las pistas a ≤
  /// [openRange] u y abre el panel con las tres carreras (otra E lo
  /// cierra). Devuelve cuántas pistas abrió.
  int openFromAltar(vm.Vector3 at) {
    final config = _config;
    if (config == null || Paused.races) return 0;
    if (closeAltar()) return 0;
    final up = at.normalized();
    var opened = 0;
    for (final t in _tracks) {
      final d = math.acos(up.dot(t.start).clamp(-1.0, 1.0)) * config.radius;
      if (d <= openRange && crystals.opened.add(_key(t))) opened++;
    }
    if (opened > 0) _save();
    _altarMessage = opened > 0
        ? 'El altar abrió $opened pistas cercanas: sus banderines se ven '
              'desde lejos'
        : null;
    // Otro altar (o el mismo movido): sus circuitos se vuelven a armar.
    final before = _altarAt;
    if (before == null || before.distanceTo(at) > 1 || _altarPlan == null) {
      _altarAt = at.clone();
      _altarPlan = null;
      _planAltar(config, at.clone());
    }
    _refreshAltar();
    return opened;
  }

  /// Cierra el panel del altar. false si no estaba abierto.
  bool closeAltar() {
    if (altar.value == null) return false;
    altar.value = null;
    return true;
  }

  /// Arma las salidas del altar en un isolate (~40 ms, §5.1).
  Future<void> _planAltar(PlanetConfig config, vm.Vector3 at) async {
    _altarPlanning = true;
    final seed = _seed;
    try {
      final plan = await WorkerPool.heavy.run(
        (Object? _) =>
            AltarRaces.plan(at, SamplerCourseGround(TerrainSampler(config))),
        null,
      );
      if (seed == _seed && _altarAt?.distanceTo(at) == 0) _altarPlan = plan;
    } catch (_) {
      // Sin circuitos: queda la aérea.
    } finally {
      _altarPlanning = false;
      if (altarOpen) _refreshAltar();
    }
  }

  /// Con el panel abierto: se cierra lejos del altar y el rumbo de las
  /// pistas sigue a la cámara (cada 0,5 s).
  void _stepAltar() {
    final at = _altarAt;
    if (!altarOpen || at == null) return;
    if (at.distanceTo(_me) > altarReach) {
      closeAltar();
      return;
    }
    if (_clock >= _altarRefresh) _refreshAltar();
  }

  void _refreshAltar() {
    _altarRefresh = _clock + 0.5;
    final at = _altarAt;
    final config = _config;
    if (at == null || config == null) return;
    final plan = _altarPlan;
    final me = _me;
    final facing = game.cameraHeading;
    final mount = mountKind();
    String where(vm.Vector3 p) =>
        '${p.distanceTo(me).round()} u, ${AltarRaces.bearing(me, p, facing)}';
    final AltarOption land, water;
    if (plan == null) {
      final wait = _altarPlanning ? 'Buscando un circuito…' : 'Sin circuito';
      land = (label: 'Carrera de tierra', detail: wait, ready: false);
      water = (label: 'Carrera de agua', detail: wait, ready: false);
    } else {
      final l = plan.land, w = plan.water;
      land = l == null
          ? (
              label: 'Carrera de tierra',
              detail: 'Aquí no cabe un circuito de tierra',
              ready: false,
            )
          : (
              label: 'Carrera de tierra',
              detail: _canRide(RaceKind.land) && mount != null
                  ? 'Sale de aquí: larga ya'
                  : 'Pone la salida junto al altar · monta una criatura '
                        'de tierra',
              ready: true,
            );
      water = w == null
          ? (
              label: 'Carrera de agua',
              detail: 'No hay agua honda a menos de '
                  '${RaceTracks.waterReach.round()} u',
              ready: false,
            )
          : (
              label: 'Carrera de agua',
              detail: 'Pone las boyas de salida a ${where(w.at)}',
              ready: true,
            );
    }
    final open = <({double d, String text})>[];
    for (final t in _tracks) {
      if (!crystals.opened.contains(_key(t))) continue;
      final p = t.start * config.radius;
      final d = p.distanceTo(me);
      if (d > openRange * 1.2) continue;
      final best = crystals.bests[_key(t)];
      final done = crystals.finishedTracks.contains(_key(t));
      open.add((
        d: d,
        text: '${t.name} · ${where(p)}'
            '${done ? ' ✓' : ''}'
            '${best != null ? ' · mejor ${_time(best)}' : ''}',
      ));
    }
    open.sort((a, b) => a.d.compareTo(b.d));
    altar.value = AltarPanel(
      options: [
        (
          label: 'Carrera aérea',
          detail: 'Sale de aquí volando, como en un santuario',
          ready: true,
        ),
        land,
        water,
      ],
      tracks: [for (final o in open.take(5)) o.text],
      message: _altarMessage,
    );
  }

  static String _time(double s) {
    final m = s ~/ 60;
    final r = s - m * 60;
    return '$m:${r.toStringAsFixed(1).padLeft(4, '0')}';
  }

  /// 1–3 con el panel del altar abierto. true si la tecla era suya.
  bool altarPick(int index) {
    final at = _altarAt;
    final config = _config;
    if (!altarOpen || at == null || config == null) return false;
    if (index < 0 || index > 2) return index >= 0 && index < 9;
    final busy = race.active && !race.finishedRace;
    if (busy) {
      _altarMessage = 'Ya hay una carrera en curso';
      _refreshAltar();
      return true;
    }
    final plan = _altarPlan;
    switch (index) {
      case 0:
        closeAltar();
        race.startCourse(
          at: at,
          forward: AltarRaces.forwardAt(at),
          kind: RaceKind.air,
        );
      case 1:
        final l = plan?.land;
        if (plan == null || l == null) return true;
        final up = at.normalized();
        // El poste, 4 u adelante del altar y a su altura (sobre el piso
        // de la base, no bajo él).
        final post = at + l.forward * 4;
        final ground = _sampler!.elevation(post.x, post.y, post.z) *
                config.maxElevation +
            config.radius;
        _putStart(
          RaceTrack(
            id: altarLand,
            siteId: -1,
            kind: RaceKind.land,
            start: up,
            forward: l.forward,
          ),
          plan.landCourse,
          post.normalized() * math.max(at.length, ground),
        );
        closeAltar();
        if (_canRide(RaceKind.land) && mountKind() != null) {
          race.startCourse(at: at, forward: l.forward, kind: RaceKind.land);
        } else {
          say('Salida puesta junto al altar: monta una criatura de tierra '
              'y pulsa E en el poste');
        }
      case 2:
        final w = plan?.water;
        if (plan == null || w == null) return true;
        _putStart(
          RaceTrack(
            id: altarWater,
            siteId: -1,
            kind: RaceKind.water,
            start: w.at.normalized(),
            forward: w.forward,
          ),
          plan.waterCourse,
          null,
        );
        closeAltar();
        say('Boyas de salida a ${w.at.distanceTo(_me).round()} u, '
            '${AltarRaces.bearing(_me, w.at, game.cameraHeading)}: ve en '
            'una criatura de agua y pulsa E en el muelle');
    }
    return true;
  }

  /// Pone (o mueve) una salida del altar; el poste viejo se va con fundido.
  void _putStart(RaceTrack t, RaceCourse? course, vm.Vector3? at) {
    _extra.removeWhere((e) => e.id == t.id);
    _extra.add(t);
    _courses[t.id] = course;
    if (at != null) {
      _placeAt[t.id] = at;
    } else {
      _placeAt.remove(t.id);
    }
    final old = _nodes.remove(t.id);
    if (old != null) _fadeOut(old);
    _scanAt = 0; // aparece ya, sin esperar al próximo vistazo
  }

  List<NameTag> _tags() {
    if (Paused.races) return const [];
    final me = _me;
    final out = <NameTag>[];
    for (final e in _nodes.entries) {
      final t = _all.firstWhere((t) => t.id == e.key);
      final at = e.value.position;
      final close = at.distanceTo(me) < 40;
      final mine = t.id >= 0 && crystals.finishedTracks.contains(_key(t));
      final name = t.id < 0
          ? (t.kind == RaceKind.water ? 'Muelle del altar' : 'Salida del altar')
          : t.name;
      out.add((
        at: at + at.normalized() * 4.5,
        name: close
            ? '$name · E largar · 1–6 cristal'
            : (mine ? '$name ✓' : name),
        far: 0.0,
      ));
    }
    return out;
  }

  void _onFinish(RaceKind kind, String? track, double time) {
    final won = crystals.finish(trackKey: track, time: time);
    if (won.isNotEmpty) {
      say('Ganaste: ${won.map((c) => c.label).join(' y ')}');
    }
    _save();
  }

  void _save() => _Store.save(crystals);

  void dispose() {
    _save();
    altar.dispose();
    for (final n in _nodes.values) {
      game.scene.remove(n);
    }
    _nodes.clear();
  }
}

/// `%APPDATA%\alas_del_reino\jugador_carreras.json` (§8). Es del jugador,
/// no del mundo. Si falla, sigue sin quejarse.
abstract final class _Store {
  static File? get _file {
    return SavePaths.worldFile('jugador_carreras.json');
  }

  static RaceCrystals load() {
    try {
      final f = _file;
      if (f == null || !f.existsSync()) return RaceCrystals();
      return RaceCrystals.fromJson(jsonDecode(f.readAsStringSync()));
    } catch (_) {
      return RaceCrystals();
    }
  }

  static void save(RaceCrystals c) {
    try {
      final f = _file;
      if (f == null) return;
      f.parent.createSync(recursive: true);
      f.writeAsStringSync(jsonEncode(c.toJson()));
    } catch (_) {}
  }
}
