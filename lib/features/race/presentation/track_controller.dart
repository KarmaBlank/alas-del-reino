import 'dart:convert';
import 'dart:io';
import 'dart:isolate';
import 'dart:math' as math;

import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../../app/render_layers.dart';
import '../../creatures/domain/creature_family.dart';
import '../../planet/domain/planet_config.dart';
import '../../planet/domain/terrain_sampler.dart';
import '../../scenery/data/mesh_arrays.dart';
import '../../world/presentation/world_game.dart';
import '../data/gate_meshes.dart';
import '../domain/race.dart';
import '../domain/race_tracks.dart';
import '../domain/skill_crystals.dart';
import '../domain/terrain_course.dart';
import 'race_controller.dart';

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

  static MeshGeometry? _postGeo, _dockGeo;
  static final _mat = PhysicallyBasedMaterial()
    ..baseColorFactor = vm.Vector4(1, 1, 1, 1)
    ..vertexColorWeight = 1
    ..emissiveFactor = vm.Vector4(0.04, 0.035, 0.03, 1)
    ..roughnessFactor = 0.9;

  String _key(RaceTrack t) => '${_seed ?? 0}:${t.id}';

  // ── Cuadro ─────────────────────────────────────────────────────────

  void _frame(double dt) {
    final config = game.config;
    if (config?.atlas == null) return;
    if (config!.seed != _seed && !_loading) _load(config);
    _clock += dt;
    _stepFades();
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

  double _range(RaceTrack t) =>
      crystals.opened.contains(_key(t)) ? openRange : seeRange;

  void _scan() {
    final me = _me;
    final up = me.normalized();
    final radius = game.config?.radius ?? 1;
    RaceTrack? near;
    var nearD = double.infinity;
    RaceTrack? toBuild;
    var buildD = double.infinity;
    final seen = <int>{};
    for (final t in _tracks) {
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
      final course = await Isolate.run(
        () => TerrainCourse.build(
          at: t.start,
          forward: t.forward,
          kind: t.kind,
          ground: SamplerCourseGround(TerrainSampler(config)),
        ),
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
      ..position = up * (config.radius + surface)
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
            ? 'Monta una compañera de tierra para correr aquí'
            : 'Monta una compañera de agua para correr aquí',
      );
      return;
    }
    race.startCourse(
      at: t.start * config.radius,
      forward: t.forward,
      kind: t.kind,
      track: _key(t),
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

  /// El altar de la base (§5): abre las pistas a ≤ [openRange] u y larga
  /// la carrera aérea desde ahí. Devuelve cuántas abrió.
  int openFromAltar(vm.Vector3 at) {
    final config = _config;
    if (config == null) return 0;
    final up = at.normalized();
    var opened = 0;
    for (final t in _tracks) {
      final d = math.acos(up.dot(t.start).clamp(-1.0, 1.0)) * config.radius;
      if (d <= openRange && crystals.opened.add(_key(t))) opened++;
    }
    final total = _tracks.where((t) => crystals.opened.contains(_key(t)));
    say(
      opened > 0
          ? 'El altar abrió $opened pistas cercanas (se ven desde lejos)'
          : '${total.length} pistas abiertas cerca: sigue los banderines',
    );
    _save();
    // Y larga la carrera aérea desde el altar (§5), como un santuario.
    if (!race.active || race.finishedRace) {
      final helper = up.y.abs() < 0.9
          ? vm.Vector3(0, 1, 0)
          : vm.Vector3(1, 0, 0);
      race.startCourse(
        at: at,
        forward: up.cross(helper)..normalize(),
        kind: RaceKind.air,
      );
    }
    return opened;
  }

  List<NameTag> _tags() {
    final me = _me;
    final out = <NameTag>[];
    for (final e in _nodes.entries) {
      final t = _tracks.firstWhere((t) => t.id == e.key);
      final at = e.value.position;
      final close = at.distanceTo(me) < 40;
      final mine = crystals.finishedTracks.contains(_key(t));
      out.add((
        at: at + at.normalized() * 4.5,
        name: close
            ? '${t.name} · E largar · 1–6 cristal'
            : (mine ? '${t.name} ✓' : t.name),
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
    final base = Platform.environment['APPDATA'];
    if (base == null) return null;
    final sep = Platform.pathSeparator;
    return File('$base${sep}alas_del_reino${sep}jugador_carreras.json');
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
