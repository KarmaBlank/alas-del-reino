import 'dart:math' as math;
import 'dart:typed_data';

import 'package:flutter/foundation.dart';
import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../../app/render_layers.dart';
import '../../coop/presentation/coop_controller.dart';
import '../../planet/domain/world_atlas.dart';
import '../../race/presentation/race_controller.dart';
import '../../scenery/domain/scenery_obstacles.dart';
import '../../world/presentation/world_game.dart';
import '../data/progress_store.dart';
import '../domain/beam_gate.dart';
import '../domain/feather_field.dart';
import '../domain/flight_progress.dart';
import '../domain/shrine_field.dart';
import '../domain/track_air_gate.dart';
import '../../../core/session/paused_features.dart';

/// Lo que muestra el HUD de plumas (arriba al centro, 3 s).
typedef LoopHud = ({String line, String? detail, bool levelUp});

/// Plumas de luz, nivel de vuelo, estela y santuarios dormidos
/// (`coop_loop.md` §2, §4, §5). Se engancha al juego como las carreras.
class LoopController {
  LoopController(this.game, this.coop, {this.race, ProgressStore? store})
      : _store = store ?? ProgressStore() {
    game
      ..onLoopFrame = _frame
      ..loopTags = _tags;
    // Las carreras salen de los santuarios despiertos (`coop_loop.md` §3.1).
    race
      ?..startPoint = _raceStart
      ..onNoStart = () => _say(
          'Las carreras salen de los santuarios y de las pistas',
          detail: 'Despierta un santuario (sus 3 aros) y cruza volando su '
              'rayo dorado');
    // El santuario dormido más cercano, en el radar (dorado).
    coop.extraBlips = _radarShrine;
    // Las carreras ya escuchan los eventos de la sala: se encadena.
    final previous = coop.onGame;
    coop.onGame = (from, data) {
      if (!_onGame(from, data)) previous?.call(from, data);
    };
    loadFmatMaterial('assets/materials/trail.fmat').then((m) {
      _trailMat = m;
      _buildTrail(m);
    });
    loadFmatMaterial('assets/materials/beam.fmat').then((m) => _beamDormant = m);
    loadFmatMaterial('assets/materials/beam.fmat').then((m) {
      m.parameters.setVec4('tint', vm.Vector4(1.0, 0.82, 0.35, 0.45));
      _beamAwake = m;
    });
  }

  final WorldGame game;
  final CoopController coop;
  final RaceController? race;

  /// Hasta dónde del santuario se puede largar su carrera.
  static const raceReach = 120.0;
  final ProgressStore _store;

  /// Contador de plumas y avisos (null: escondido).
  final ValueNotifier<LoopHud?> hud = ValueNotifier(null);
  double _hudUntil = 0;

  final Stopwatch _clock = Stopwatch()..start();
  double get _now => _clock.elapsedMicroseconds / 1e6;

  int? _seed;
  FeatherField? _feathers;
  ShrineField? _shrines;
  PlanetProgress _progress = PlanetProgress();
  FlightProgress get flight => FlightProgress(_progress.total);

  /// Si tienes alguna criatura que vuela o planea (`fauna_por_planeta.md`
  /// §5). Sin ella, la brisa se guarda para cuando la tengas.
  bool Function() hasFlyer = () => true;

  /// Plumas juntadas y santuarios despiertos en este mundo (`guia.md`).
  int get featherCount => _progress.feathers.length;
  int get shrineCount => _progress.shrines.length;

  /// Los santuarios dormidos a menos de [reach] de [p] (para las pistas
  /// del Códice, `codice_v2.md` §3).
  List<vm.Vector3> dormantShrinesNear(vm.Vector3 p, double reach) => [
        for (final s in _shrines?.near(p, reach) ?? const <Shrine>[])
          if (!_progress.shrines.contains(s.id)) s.position,
      ];

  vm.Vector3? _last;
  double _scanAt = -1, _shrineScanAt = -1;

  // ── Plumas ─────────────────────────────────────────────────────────

  final Map<int, ({FeatherSpot spot, Node node})> _shown = {};
  final Map<Node, ({double start, bool grow, bool remove})> _fades = {};
  static const _fadeTime = 0.6;
  static const _showRadius = 420.0;
  static const _pickRadius = 4.5;

  static final _featherMat = PhysicallyBasedMaterial()
    ..baseColorFactor = vm.Vector4(1, 0.85, 0.4, 1)
    ..emissiveFactor = vm.Vector4(1.0, 0.75, 0.25, 1)
    ..roughnessFactor = 0.4;
  static final _flashMat = PhysicallyBasedMaterial()
    ..baseColorFactor = vm.Vector4(1, 0.95, 0.75, 1)
    ..emissiveFactor = vm.Vector4(1.0, 0.9, 0.55, 1)
    ..roughnessFactor = 1;

  // ── Santuarios ─────────────────────────────────────────────────────

  final Map<int, _ShrineView> _shrineViews = {};
  final Map<int, LanternRules> _rules = {};
  final Set<int> _explained = {};
  double _countdownAt = 0;
  PreprocessedMaterial? _beamDormant, _beamAwake;
  static final _stoneMat = PhysicallyBasedMaterial()
    ..baseColorFactor = vm.Vector4(0.78, 0.76, 0.72, 1)
    ..roughnessFactor = 0.9;
  static final _lampOff = PhysicallyBasedMaterial()
    ..baseColorFactor = vm.Vector4(0.7, 0.85, 1.0, 1)
    ..emissiveFactor = vm.Vector4(0.35, 0.55, 0.8, 1)
    ..roughnessFactor = 0.8;
  static final _lampOn = PhysicallyBasedMaterial()
    ..baseColorFactor = vm.Vector4(1, 0.8, 0.4, 1)
    ..emissiveFactor = vm.Vector4(1.0, 0.7, 0.25, 1)
    ..roughnessFactor = 0.5;

  // ── Estela ─────────────────────────────────────────────────────────

  // Arcos de vuelo de las pistas (`coop_loop.md` §3.2).

  /// Los aros dorados de las pistas cercanas, por id de sitio.
  final Map<int, ({ShrineGate gate, Node node})> _trackGates = {};

  /// Arcos que ya largaron (se rearman al alejarte).
  final Set<int> _trackUsed = {};

  /// La salida que pidió el arco recién cruzado (la lee [_raceStart]).
  ({vm.Vector3 at, vm.Vector3 forward})? _gateStart;
  double _trackScanAt = -1;

  PreprocessedMaterial? _trailMat;
  Node? _trail;
  final List<vm.Vector3> _trailPts = [];
  double _trailAt = 0;
  static const _trailPoints = 16;

  void dispose() {
    coop.extraBlips = null;
    race
      ?..startPoint = null
      ..onNoStart = null;
    game
      ..onLoopFrame = null
      ..loopTags = null
      ..boostScale = 1
      ..topSpeedScale = 1;
    hud.dispose();
  }

  // ── Cuadro ─────────────────────────────────────────────────────────

  void _frame(double dt) {
    final seed = game.planetSeed;
    if (seed == null) return;
    if (seed != _seed) _loadPlanet(seed);
    final now = _now;
    final body = game.localState.active;
    final pos = body.position.clone();

    if (now >= _scanAt) {
      _scanAt = now + 0.4;
      _scanFeathers(pos);
    }
    if (now >= _shrineScanAt) {
      _shrineScanAt = now + 1.0;
      _scanShrines(pos);
    }
    // Los arcos de vuelo de las pistas, en pausa con las carreras (dueño
    // 2026-12-11).
    if (!Paused.races) {
      if (now >= _trackScanAt) {
        _trackScanAt = now + 1.0;
        _scanTrackGates(pos, now);
      }
      _stepTrackGates(pos);
    }
    _pickFeathers(pos);
    _animateFeathers(now);
    _stepShrines(pos, now);
    _stepTrail(now);
    _stepFades(now);
    if (hud.value != null && now > _hudUntil) hud.value = null;
    _last = pos;
  }

  void _loadPlanet(int seed) {
    for (final v in _shown.values) {
      game.scene.remove(v.node);
    }
    _shown.clear();
    for (final e in _shrineViews.entries) {
      game.scene.remove(e.value.root);
      game.flightWorld.obstacles.remove(('santuario', e.key));
      game.flightWorld.floors.remove(('santuario', e.key));
    }
    _shrineViews.clear();
    _rules.clear();
    for (final g in _trackGates.values) {
      game.scene.remove(g.node);
    }
    _trackGates.clear();
    _trackUsed.clear();
    _seed = seed;
    final world = game.flightWorld;
    final clouds = game.cloudField;
    _feathers = FeatherField(
      seed: seed,
      seaRadius: world.seaRadius,
      surfaceRadius: world.surfaceRadius,
      cloudBottom: clouds?.innerRadius,
      cloudTop: clouds?.outerRadius,
    );
    _shrines = ShrineField(
      seed: seed,
      seaRadius: world.seaRadius,
      surfaceRadius: world.surfaceRadius,
      seabed: world.floorRadius,
    );
    _progress = _store.load(seed);
    _applyLevel();
    _last = null;
  }

  void _applyLevel() {
    final f = flight;
    game
      ..boostScale = f.boostScale
      ..topSpeedScale = f.topSpeedScale;
    _trailMat?.parameters.setFloat('rainbow', f.trail >= 4 ? 1 : 0);
    final tint = switch (f.trail) {
      1 => vm.Vector4(0.55, 0.9, 1.0, 1),
      2 => vm.Vector4(0.55, 1.0, 0.6, 1),
      _ => vm.Vector4(1.0, 0.82, 0.35, 1),
    };
    _trailMat?.parameters.setVec4('tint', tint);
  }

  void _say(String line, {String? detail, bool levelUp = false}) {
    hud.value = (line: line, detail: detail, levelUp: levelUp);
    _hudUntil = _now + (levelUp ? 5 : 3);
  }

  String get _countLine {
    final f = flight;
    final next = f.toNext;
    return next == 0
        ? 'Plumas ${_progress.total} · brisa ${f.level} (máxima)'
        : 'Plumas ${_progress.total} · brisa ${f.level} · faltan $next';
  }

  // ── Plumas ─────────────────────────────────────────────────────────

  void _scanFeathers(vm.Vector3 pos) {
    final field = _feathers;
    if (field == null) return;
    final want = <int, FeatherSpot>{
      for (final f in field.near(pos, _showRadius))
        if (!_progress.feathers.contains(f.id)) f.id: f,
    };
    for (final id in _shown.keys.toList()) {
      if (!want.containsKey(id)) {
        _fadeOut(_shown.remove(id)!.node, remove: true);
      }
    }
    for (final e in want.entries) {
      if (_shown.containsKey(e.key)) continue;
      final node = Node(
        name: 'pluma',
        mesh: Mesh(SphereGeometry(radius: 0.55, segments: 4, rings: 2),
            _featherMat),
      )
        ..shadowCastingMode = ShadowCastingMode.off
        // Fuera del reflejo del agua: una esfera chica por pluma era un
        // dibujo más por pluma en la captura (`rendimiento.md` §4.6).
        ..layers = RenderLayers.clouds
        ..position = e.value.position;
      game.scene.add(node);
      _fadeIn(node);
      _shown[e.key] = (spot: e.value, node: node);
    }
  }

  void _animateFeathers(double now) {
    for (final v in _shown.values) {
      final up = v.spot.position.normalized();
      final i = v.spot.id % 97;
      v.node
        ..position = v.spot.position + up * (0.35 * math.sin(now * 1.8 + i))
        ..rotation = vm.Quaternion.axisAngle(up, now * 1.4 + i) *
            vm.Quaternion.fromTwoVectors(vm.Vector3(0, 1, 0), up);
    }
  }

  void _pickFeathers(vm.Vector3 pos) {
    final from = _last ?? pos;
    for (final id in _shown.keys.toList()) {
      final v = _shown[id]!;
      // Todo el tramo del cuadro: a toda velocidad se saltan metros.
      if (_segmentDistance(v.spot.position, from, pos) > _pickRadius) continue;
      _shown.remove(id);
      _fadeOut(v.node, remove: true);
      _flash(v.spot.position);
      final before = flight.level;
      _progress.feathers.add(id);
      _save();
      coop.session?.sendGame({
        'k': 'pluma',
        'p': [v.spot.position.x, v.spot.position.y, v.spot.position.z],
      });
      final after = flight.level;
      if (after > before) {
        _applyLevel();
        _say('¡Brisa $after!',
            detail: !hasFlyer()
                ? 'Se guarda para cuando tengas una voladora'
                : after == 2
                ? 'Tus voladoras dejan estela y el impulso (Shift) rinde más'
                : 'Más impulso y una estela nueva para tus voladoras',
            levelUp: true);
      } else {
        _say(_countLine);
      }
    }
  }

  void _flash(vm.Vector3 at) {
    final node = Node(
      name: 'pluma-destello',
      mesh: Mesh(SphereGeometry(radius: 1.6, segments: 8, rings: 5), _flashMat),
    )
      ..shadowCastingMode = ShadowCastingMode.off
      ..layers = RenderLayers.clouds
      ..position = at;
    game.scene.add(node);
    _fadeIn(node);
    Future.delayed(const Duration(milliseconds: 250), () => _fadeOut(node, remove: true));
  }

  void _save() {
    final seed = _seed;
    if (seed != null) _store.save(seed, _progress);
  }

  // ── Santuarios ─────────────────────────────────────────────────────

  void _scanShrines(vm.Vector3 pos) {
    final field = _shrines;
    if (field == null) return;
    final want = {for (final s in field.near(pos, 2500)) s.id: s};
    for (final id in _shrineViews.keys.toList()) {
      if (!want.containsKey(id)) {
        _fadeOut(_shrineViews.remove(id)!.root, remove: true);
        game.flightWorld.obstacles.remove(('santuario', id));
        game.flightWorld.floors.remove(('santuario', id));
      }
    }
    for (final s in want.values) {
      if (_shrineViews.containsKey(s.id)) continue;
      final view = _buildShrine(s);
      if (view == null) continue;
      _shrineViews[s.id] = view;
      game.flightWorld.obstacles.put(('santuario', s.id), _solids(s));
      game.scene.add(view.root);
      _fadeIn(view.root);
    }
  }

  _ShrineView? _buildShrine(Shrine s) {
    final dormant = _beamDormant, awake = _beamAwake;
    if (dormant == null || awake == null) return null;
    final up = s.position.normalized();
    final root = Node(name: 'santuario')
      ..position = s.position
      ..rotation = vm.Quaternion.fromTwoVectors(vm.Vector3(0, 1, 0), up);
    // Lo de cerca (pedestal, columnas, aros) va en [detail]: de lejos
    // solo se dibuja la columna de luz (cada nodo cuesta en 4 pases).
    final detail = Node(name: 'santuario-detalle');
    root.add(detail);
    // Pedestal de piedra con un anillo de columnas bajas.
    detail.add(Node(
      mesh: Mesh(
          CylinderGeometry(bottomRadius: 3.2, topRadius: 2.6, height: 1.2,
              radialSegments: 8),
          _stoneMat),
    )..position = vm.Vector3(0, 0.3, 0));
    for (var k = 0; k < 6; k++) {
      final a = k / 6 * 2 * math.pi;
      detail.add(Node(
        mesh: Mesh(CuboidGeometry(vm.Vector3(0.45, 2.4, 0.45)), _stoneMat),
      )..position = vm.Vector3(math.cos(a) * 2.6, 1.9, math.sin(a) * 2.6));
    }
    final beamDormant = Node(
      mesh: Mesh(
          CylinderGeometry(bottomRadius: 1.4, topRadius: 1.4, height: 1,
              radialSegments: 16, bottomCap: false, topCap: false),
          dormant),
    )
      ..shadowCastingMode = ShadowCastingMode.off
      ..position = vm.Vector3(0, 45, 0)
      ..scale = vm.Vector3(1, 90, 1);
    final beamAwake = Node(
      mesh: Mesh(
          CylinderGeometry(bottomRadius: 2.0, topRadius: 2.0, height: 1,
              radialSegments: 16, bottomCap: false, topCap: false),
          awake),
    )
      ..shadowCastingMode = ShadowCastingMode.off
      ..position = vm.Vector3(0, 70, 0)
      ..scale = vm.Vector3(1, 140, 1);
    root
      ..add(beamDormant)
      ..add(beamAwake);
    // Los faroles son **aros de luz** (de vuelo, flotando) o **puertas
    // de luz** (de tierra, paradas en el suelo): se entiende solo que hay
    // que pasar por ellos. Azul pálido apagados, dorados encendidos (y se
    // encogen mientras se acaba su tiempo). Todo va al marco del nodo por
    // [ShrineFrame] (la matriz del motor, no `Quaternion.rotated`).
    final lamps = <({Node off, Node on})>[];
    for (final g in s.gates) {
      final local = ShrineFrame.toLocal(g.center - s.position, up);
      final turn = vm.Quaternion.fromTwoVectors(
          vm.Vector3(0, 1, 0), ShrineFrame.toLocal(g.axis, up));
      final tube = g.radius / 11;
      final off = Node(
        mesh: Mesh(
            TorusGeometry(radius: g.radius, tubeRadius: tube,
                radialSegments: 32, tubularSegments: 8),
            _lampOff),
      )
        ..shadowCastingMode = ShadowCastingMode.off
        ..position = local
        ..rotation = turn;
      final on = Node(
        mesh: Mesh(
            TorusGeometry(radius: g.radius, tubeRadius: tube * 1.4,
                radialSegments: 32, tubularSegments: 8),
            _lampOn),
      )
        ..shadowCastingMode = ShadowCastingMode.off
        ..position = local
        ..rotation = turn
        ..visible = false;
      detail
        ..add(off)
        ..add(on);
      // Un hilo de luz baja del aro al suelo: se ve de lejos dónde está.
      final floor = g.ground;
      final gUp = g.center.normalized();
      final bottom = g.center - gUp * g.radius;
      final drop = floor == null ? 0.0 : (bottom - floor).dot(gUp);
      if (floor != null && drop > 0.5) {
        final mid = (bottom + floor) * 0.5;
        detail.add(Node(
          mesh: Mesh(CuboidGeometry(vm.Vector3(0.12, 1, 0.12)), _lampOff),
        )
          ..shadowCastingMode = ShadowCastingMode.off
          ..position = ShrineFrame.toLocal(mid - s.position, up)
          ..rotation = vm.Quaternion.fromTwoVectors(
              vm.Vector3(0, 1, 0), ShrineFrame.toLocal(gUp, up))
          ..scale = vm.Vector3(1, drop, 1));
      }
      lamps.add((off: off, on: on));
    }
    final view = _ShrineView(s, root, beamDormant, beamAwake, lamps)
      ..detail = detail;
    view.setAwake(_progress.shrines.contains(s.id));
    return view;
  }

  /// Hasta dónde se dibuja el santuario entero (más lejos, solo la luz).
  static const detailRange = 500.0;

  /// Lo sólido del santuario (`scenery_obstacles.dart`): el costado del
  /// pedestal (elipsoide achatado **más bajo que el piso**: no empuja a
  /// quien está arriba, `coop_loop.md` §4.2) y sus 6 columnas. Arriba, el
  /// piso firme lo da [ShrinePedestal.floorAt].
  static Float32List _solids(Shrine s) {
    final up = s.position.normalized();
    final out = <double>[];
    Obstacle(s.position, up, ShrinePedestal.sideRadius,
            squash: ShrinePedestal.sideTop / ShrinePedestal.sideRadius)
        .writeTo(out);
    for (var k = 0; k < 6; k++) {
      final a = k / 6 * 2 * math.pi;
      final local = vm.Vector3(math.cos(a) * 2.6, 1.9, math.sin(a) * 2.6);
      Obstacle(s.position + ShrineFrame.toWorld(local, up), up, 0.35,
              halfLength: 1.0)
          .writeTo(out);
    }
    return Float32List.fromList(out);
  }

  LanternRules _rulesOf(Shrine s) =>
      _rules.putIfAbsent(
          s.id, () => LanternRules(s.gates.length, window: s.window));

  static String _gateWord(Shrine s) => switch (s.kind) {
        ShrineKind.tierra => 'Puertas',
        ShrineKind.agua => 'Aros de agua',
        ShrineKind.vuelo => 'Aros',
      };

  double _shrineStepAt = 0;

  void _stepShrines(vm.Vector3 pos, double now) {
    final last = _shrineStepAt;
    _shrineStepAt = now;
    _stepShrineViews(pos, now, last);
  }

  void _stepShrineViews(vm.Vector3 pos, double now, double last) {
    final camera = game.cameraPosition;
    for (final m in [_beamDormant, _beamAwake]) {
      m?.parameters
        ?..setFloat('time', now)
        ..setVec3('camera', camera);
    }
    for (final v in _shrineViews.values) {
      final s = v.shrine;
      final near = s.position.distanceToSquared(pos) < detailRange * detailRange;
      // Fundido de escala al cruzar el borde (nada aparece de golpe).
      final step = (now - last).clamp(0.0, 0.1) / _fadeTime;
      v.detailK = (v.detailK + (near ? step : -step)).clamp(0.0, 1.0);
      final k = v.detailK * v.detailK * (3 - 2 * v.detailK);
      v.detail
        ?..visible = k > 0.01
        ..scale = vm.Vector3.all(math.max(k, 0.001));
      // Parado en el pedestal: su piso plano manda (no resbala).
      final floorKey = ('santuario', s.id);
      if (near && ShrinePedestal.above(s, pos)) {
        game.flightWorld.floors[floorKey] =
            (d) => ShrinePedestal.floorAt(s, d);
      } else {
        game.flightWorld.floors.remove(floorKey);
      }
      if (!near) continue;
      if (_progress.shrines.contains(s.id)) {
        _stepBeamGate(s, pos);
        continue;
      }
      final rules = _rulesOf(s);
      final from = _last;
      for (var i = 0; i < s.gates.length; i++) {
        if (from != null &&
            !rules.isLit(i, now) &&
            s.gates[i].crossed(from, pos, slack: s.slack)) {
          _light(s, i, now, broadcast: true);
        }
        final lit = rules.isLit(i, now);
        v.lamps[i].on
          ..visible = lit
          ..scale = vm.Vector3.all(0.35 + 0.65 * rules.remaining(i, now));
        v.lamps[i].off.visible = !lit;
      }
      // Mientras haya alguno encendido: cuántos van y cuánto queda.
      final lit = [
        for (var i = 0; i < s.lanterns.length; i++)
          if (rules.isLit(i, now)) i,
      ];
      if (lit.isNotEmpty && now >= _countdownAt) {
        _countdownAt = now + 0.2;
        final left = lit
            .map((i) => rules.remaining(i, now) * rules.window)
            .reduce(math.min);
        _say('${_gateWord(s)} ${lit.length} de ${s.lanterns.length}',
            detail: '¡Rápido! El primero se apaga en ${left.toStringAsFixed(1)} s');
      }
      // La primera vez que te acercas a uno dormido, se explica.
      if (!_explained.contains(s.id) && s.position.distanceTo(pos) < 450) {
        _explained.add(s.id);
        _say('Santuario dormido',
            detail: switch (s.kind) {
              ShrineKind.tierra =>
                'Pasa por sus 3 puertas de luz, a pie o en montura, en '
                    'menos de ${s.window.round()} s para despertarlo',
              ShrineKind.agua =>
                'Nada o bucea por sus 3 aros de agua en menos de '
                    '${s.window.round()} s para despertarlo',
              ShrineKind.vuelo => 'Vuela por sus 3 aros de luz en menos de '
                  '${s.window.round()} s para despertarlo',
            },
            levelUp: true);
      }
    }
  }

  /// Santuarios cuyo rayo ya largó (se rearman al alejarte).
  final Set<int> _gateUsed = {};

  /// Cruzar volando el rayo de un santuario despierto larga su carrera (o
  /// la revancha desde el podio) (`coop_loop.md` §3.1, 2026-12-07).
  void _stepBeamGate(Shrine s, vm.Vector3 pos) {
    final r = race;
    final from = _last;
    if (r == null || from == null) return;
    if (_gateUsed.contains(s.id)) {
      if (BeamGate.offAxis(s.position, pos) > BeamGate.rearm) {
        _gateUsed.remove(s.id);
      }
      return;
    }
    final state = game.localState;
    if (!state.mounted || state.active.isGrounded) return;
    if (!BeamGate.crossed(s.position, from, pos)) return;
    _gateUsed.add(s.id);
    r.startFromGate();
  }

  void _light(Shrine s, int index, double now, {required bool broadcast}) {
    final rules = _rulesOf(s);
    if (broadcast) {
      coop.session?.sendGame({'k': 'farol', 's': s.id, 'i': index});
    }
    final lit = [for (var i = 0; i < s.lanterns.length; i++) rules.isLit(i, now)];
    final awake = rules.light(index, now);
    if (awake) {
      _awaken(s.id, broadcast: broadcast);
    } else if (broadcast) {
      final count = lit.where((x) => x).length + 1;
      _say('${_gateWord(s)} $count de ${s.lanterns.length}',
          detail: 'Pasa por los demás en ${rules.window.round()} s');
    }
  }

  void _awaken(int id, {required bool broadcast}) {
    if (_progress.shrines.contains(id)) return;
    _progress.shrines.add(id);
    _progress.bonus += 5;
    _save();
    _shrineViews[id]?.setAwake(true);
    if (broadcast) coop.session?.sendGame({'k': 'despierta', 's': id});
    final before = flight.level;
    _applyLevel();
    _say('¡Santuario despierto! +5 plumas',
        detail: flight.level > before
            ? 'Brisa ${flight.level} para tus voladoras'
            : 'Su circuito queda abierto: cruza su rayo volando para correr',
        levelUp: true);
  }

  /// Plumas de regalo (premio, `codice_v2.md` §2): suben la brisa de tus
  /// voladoras como las de un santuario (`fauna_por_planeta.md` §5).
  void grantFeathers(int n, String why) {
    _progress.bonus += n;
    _save();
    final before = flight.level;
    _applyLevel();
    _say('$why: +$n plumas para tus voladoras',
        detail: flight.level > before ? 'Brisa ${flight.level}' : null,
        levelUp: flight.level > before);
  }

  /// La salida del santuario despierto más cercano (a menos de
  /// [raceReach]): 14 u sobre el pedestal, mirando hacia un rumbo que
  /// sale de su semilla. Todos los jugadores arman el mismo circuito.
  ({vm.Vector3 at, vm.Vector3 forward})? _raceStart() {
    final forced = _gateStart;
    if (forced != null) return forced;
    final pos = game.localState.active.position;
    for (final v in _shrineViews.values) {
      final s = v.shrine;
      if (!_progress.shrines.contains(s.id)) continue;
      if (s.position.distanceTo(pos) > raceReach) continue;
      final up = s.position.normalized();
      final ref = up.x.abs() < 0.9 ? vm.Vector3(1, 0, 0) : vm.Vector3(0, 0, 1);
      final a = up.cross(ref)..normalize();
      final b = up.cross(a)..normalize();
      final angle = ((s.id * 0.6180339887) % 1.0) * 2 * math.pi;
      // En uno de agua el pedestal está en el fondo: se sale del mar.
      final base = s.kind == ShrineKind.agua
          ? up * math.max(s.position.length, game.flightWorld.seaRadius)
          : s.position;
      return (
        at: base + up * 14,
        forward: a * math.cos(angle) + b * math.sin(angle),
      );
    }
    // Las pistas del atlas (`worldgen.md` §14): su arco de vuelo, si
    // está cerca (N desde ahí).
    for (final g in _trackGates.values) {
      if (g.gate.center.distanceTo(pos) <= raceReach) {
        return TrackAirGate.start(g.gate);
      }
    }
    return null;
  }

  /// Para el radar: el santuario dormido más cercano de los cargados
  /// (se ven hasta 2,5 km; lejos va pegado al borde con su distancia).
  List<({int id, String name, vm.Vector3 at})> _radarShrine() {
    final pos = game.localState.active.position;
    Shrine? best;
    var bestD = double.infinity;
    for (final v in _shrineViews.values) {
      if (_progress.shrines.contains(v.shrine.id)) continue;
      final d = v.shrine.position.distanceToSquared(pos);
      if (d < bestD) {
        bestD = d;
        best = v.shrine;
      }
    }
    if (best == null) return const [];
    return [(id: -1, name: 'Santuario', at: best.position)];
  }

  // ── Marcas en pantalla ─────────────────────────────────────────────

  List<NameTag> _tags() {
    final pos = game.localState.active.position;
    final out = <NameTag>[];
    _ShrineView? nearest;
    var best = double.infinity;
    for (final v in _shrineViews.values) {
      final d = v.shrine.position.distanceTo(pos);
      if (d < best) {
        best = d;
        nearest = v;
      }
    }
    if (nearest != null && best < 1800) {
      final s = nearest.shrine;
      final awake = _progress.shrines.contains(s.id);
      final up = s.position.normalized();
      final String name;
      if (awake) {
        name = best < raceReach
            ? 'Santuario despierto · cruza su rayo volando: carrera'
            : 'Santuario despierto · ${best.round()} u';
      } else if (best < 120) {
        final rules = _rulesOf(s);
        final lit = [
          for (var i = 0; i < s.lanterns.length; i++)
            if (rules.isLit(i, _now)) i,
        ].length;
        name = switch (s.kind) {
          ShrineKind.tierra =>
            'Puertas $lit/${s.gates.length} · pasa a pie o en montura',
          ShrineKind.agua =>
            'Aros de agua $lit/${s.gates.length} · nada o bucea por ellos',
          ShrineKind.vuelo =>
            'Aros $lit/${s.gates.length} · vuela a través de ellos',
        };
      } else {
        name = 'Santuario dormido · ${best.round()} u · pasa por sus 3 '
            '${_gateWord(s).toLowerCase()}';
      }
      final tagBase = s.kind == ShrineKind.agua
          ? up * math.max(s.position.length, game.flightWorld.seaRadius)
          : s.position;
      out.add((at: tagBase + up * 8, name: name, far: 0.0));
    }
    // El arco de vuelo más cercano (§3.2).
    ShrineGate? gate;
    var gateD = double.infinity;
    for (final g in _trackGates.values) {
      final d = g.gate.center.distanceTo(pos);
      if (d < gateD) {
        gateD = d;
        gate = g.gate;
      }
    }
    if (gate != null && gateD < 900) {
      out.add((
        at: gate.center + gate.center.normalized() * (gate.radius + 2),
        name: gateD < 200
            ? 'Arco de vuelo · crúzalo volando en tu ave: carrera'
            : 'Arco de vuelo · ${gateD.round()} u',
        far: 0.0,
      ));
    }
    return out;
  }

  // ── Arcos de vuelo (§3.2) ──────────────────────────────────────────

  /// Cada 1 s: aparecen con fundido los arcos de las pistas a ≤
  /// [TrackAirGate.showRange] u y se van los que quedaron lejos.
  void _scanTrackGates(vm.Vector3 pos, double now) {
    final atlas = game.config?.atlas;
    if (atlas == null) return;
    final sites = atlas.sitesNear(pos.normalized(), TrackAirGate.showRange,
        kinds: const {SiteKind.track});
    final seen = <int>{};
    for (final site in sites) {
      seen.add(site.id);
      if (_trackGates.containsKey(site.id)) continue;
      final gate = TrackAirGate.of(site, game.flightWorld.surfaceRadius);
      final node = _trackGateNode(gate);
      game.scene.add(node);
      node.scale = vm.Vector3.all(0.001);
      _fades[node] = (start: now, grow: true, remove: false);
      _trackGates[site.id] = (gate: gate, node: node);
    }
    for (final id in _trackGates.keys.toList()) {
      if (seen.contains(id)) continue;
      final g = _trackGates.remove(id)!;
      _fades[g.node] = (start: now, grow: false, remove: true);
      _trackUsed.remove(id);
    }
  }

  /// El aro dorado parado y un hilo de luz hasta el suelo. El nodo queda
  /// sin giro en su centro: el aro y el hilo giran cada uno lo suyo.
  Node _trackGateNode(ShrineGate g) {
    final up = g.center.normalized();
    final root = Node(name: 'arco-de-vuelo')..position = g.center;
    root.add(Node(
      mesh: Mesh(
          TorusGeometry(radius: g.radius, tubeRadius: g.radius / 12,
              radialSegments: 40, tubularSegments: 8),
          _lampOn),
    )
      ..shadowCastingMode = ShadowCastingMode.off
      ..rotation = vm.Quaternion.fromTwoVectors(vm.Vector3(0, 1, 0), g.axis));
    final floor = g.ground;
    if (floor != null) {
      final bottom = g.center - up * g.radius;
      final drop = (bottom - floor).dot(up);
      if (drop > 0.5) {
        root.add(Node(
          mesh: Mesh(CuboidGeometry(vm.Vector3(0.12, 1, 0.12)), _lampOff),
        )
          ..shadowCastingMode = ShadowCastingMode.off
          ..position = (bottom + floor) * 0.5 - g.center
          ..rotation = vm.Quaternion.fromTwoVectors(vm.Vector3(0, 1, 0), up)
          ..scale = vm.Vector3(1, drop, 1));
      }
    }
    return root;
  }

  /// Cruzar volando un arco, montado en el ave, larga la carrera aérea de
  /// esa pista (o, desde el podio, la revancha), como el rayo de un
  /// santuario. Se rearma al alejarte [TrackAirGate.rearm] u.
  void _stepTrackGates(vm.Vector3 pos) {
    final r = race;
    final from = _last;
    if (r == null || from == null || _trackGates.isEmpty) return;
    final state = game.localState;
    final flying = state.mounted && !state.active.isGrounded;
    for (final e in _trackGates.entries) {
      final g = e.value.gate;
      if (_trackUsed.contains(e.key)) {
        if (g.center.distanceTo(pos) > TrackAirGate.rearm + g.radius) {
          _trackUsed.remove(e.key);
        }
        continue;
      }
      if (!flying || !g.crossed(from, pos, slack: TrackAirGate.slack)) {
        continue;
      }
      _trackUsed.add(e.key);
      _gateStart = TrackAirGate.start(g);
      try {
        r.startFromGate();
      } finally {
        _gateStart = null;
      }
      return;
    }
  }


  // ── Online ─────────────────────────────────────────────────────────

  /// Devuelve true si el evento era de plumas o santuarios.
  bool _onGame(int from, Map<String, Object?> d) {
    switch (d['k']) {
      case 'pluma':
        final p = d['p'];
        if (p is List && p.length == 3) {
          _flash(vm.Vector3((p[0] as num).toDouble(), (p[1] as num).toDouble(),
              (p[2] as num).toDouble()));
        }
        return true;
      case 'farol':
        final id = (d['s'] as num?)?.toInt();
        final i = (d['i'] as num?)?.toInt();
        final shrine = _shrineViews[id]?.shrine ??
            (id == null ? null : _shrineById(id));
        if (shrine != null && i != null && i < shrine.lanterns.length) {
          _light(shrine, i, _now, broadcast: false);
        }
        return true;
      case 'despierta':
        final id = (d['s'] as num?)?.toInt();
        if (id != null) _awaken(id, broadcast: false);
        return true;
    }
    return false;
  }

  Shrine? _shrineById(int id) {
    final x = ((id >> 16) & 0xff) - 128;
    final y = ((id >> 8) & 0xff) - 128;
    final z = (id & 0xff) - 128;
    return _shrines?.at(x, y, z);
  }

  // ── Estela ─────────────────────────────────────────────────────────

  void _buildTrail(PreprocessedMaterial m) {
    const n = _trailPoints;
    final positions = Float32List(n * 2 * 3);
    final normals = Float32List(n * 2 * 3);
    final colors = Float32List(n * 2 * 4);
    final indices = <int>[];
    for (var i = 0; i < n; i++) {
      for (var k = 0; k < 2; k++) {
        final v = i * 2 + k;
        normals[v * 3 + 1] = 1;
        colors
          ..[v * 4] = i / (n - 1)
          ..[v * 4 + 2] = k == 0 ? -1 : 1
          ..[v * 4 + 3] = 1;
      }
      if (i + 1 < n) {
        final a = i * 2;
        indices.addAll([a, a + 1, a + 2, a + 1, a + 3, a + 2]);
      }
    }
    final data = MeshData.build(
      positions: positions,
      normals: normals,
      colors: colors,
      indices: Uint32List.fromList(indices),
    );
    final node = Node(name: 'estela', mesh: Mesh(MeshGeometry.fromMeshData(data), m))
      ..shadowCastingMode = ShadowCastingMode.off
      // La cinta se mueve en el shader: que el motor no la recorte.
      ..visible = false;
    _trail = node;
    game.scene.add(node);
    // Para precompilar va un nodo aparte: uno con padre no se puede
    // meter en la escena de calentamiento.
    game.warmUpExtras.add(Node(name: 'estela-warm', mesh: node.mesh));
    _applyLevel();
  }

  void _stepTrail(double now) {
    final node = _trail, m = _trailMat;
    if (node == null || m == null) return;
    final state = game.localState;
    final bird = state.bird.body;
    final show = flight.trail > 0 && state.mounted && !bird.isGrounded;
    if (!show) {
      if (node.visible) {
        node.visible = false;
        _trailPts.clear();
      }
      return;
    }
    final size = state.bird.genome.size;
    final tail = bird.position - bird.forward * (0.9 * size);
    if (now - _trailAt >= 0.05 || _trailPts.isEmpty) {
      _trailAt = now;
      _trailPts.insert(0, tail);
      if (_trailPts.length > _trailPoints) _trailPts.removeLast();
    } else {
      _trailPts[0] = tail;
    }
    // El nodo va en la cola (el motor recorta por su posición).
    node
      ..position = tail
      ..visible = _trailPts.length > 2;
    final p = m.parameters
      ..setVec3('camera', game.cameraPosition)
      ..setFloat('width', 0.22 * size);
    for (var i = 0; i < _trailPoints; i++) {
      final v = _trailPts[math.min(i, _trailPts.length - 1)];
      // Posición relativa al nodo no: el shader escribe la posición del mundo.
      p.setVec4('pt$i', vm.Vector4(v.x, v.y, v.z, 0));
    }
  }

  // ── Fundidos ───────────────────────────────────────────────────────

  void _fadeIn(Node n) {
    n
      ..visible = true
      ..scale = vm.Vector3.all(0.001);
    _fades[n] = (start: _now, grow: true, remove: false);
  }

  void _fadeOut(Node n, {bool remove = false}) {
    final f = _fades[n];
    if (f != null && !f.grow) return;
    _fades[n] = (start: _now, grow: false, remove: remove);
  }

  void _stepFades(double now) {
    final done = <Node>[];
    _fades.forEach((n, f) {
      final t = ((now - f.start) / _fadeTime).clamp(0.0, 1.0);
      final k = t * t * (3 - 2 * t);
      final s = f.grow ? k : 1 - k;
      n.scale = vm.Vector3.all(math.max(s, 0.001));
      if (t >= 1) {
        done.add(n);
        if (!f.grow && f.remove) game.scene.remove(n);
      }
    });
    for (final n in done) {
      _fades.remove(n);
    }
  }

  static double _segmentDistance(vm.Vector3 p, vm.Vector3 a, vm.Vector3 b) {
    final ab = b - a;
    final len2 = ab.length2;
    final t = len2 < 1e-9 ? 0.0 : ((p - a).dot(ab) / len2).clamp(0.0, 1.0);
    return (a + ab * t).distanceTo(p);
  }
}

class _ShrineView {
  _ShrineView(this.shrine, this.root, this.beamDormant, this.beamAwake,
      this.lamps);
  final Shrine shrine;
  final Node root, beamDormant, beamAwake;
  Node? detail;
  double detailK = 0;
  final List<({Node off, Node on})> lamps;

  void setAwake(bool awake) {
    beamDormant.visible = !awake;
    beamAwake.visible = awake;
    for (final l in lamps) {
      l.on.visible = awake;
      l.off.visible = !awake;
    }
  }
}
