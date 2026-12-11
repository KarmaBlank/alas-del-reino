import 'dart:math' as math;

import 'package:flutter/foundation.dart';
import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../coop/presentation/coop_controller.dart';
import '../../flight/domain/flight_state.dart';
import '../../mount/domain/bird.dart';
import '../../mount/domain/bird_genome.dart';
import '../../mount/presentation/bird_model.dart';
import '../../world/presentation/world_game.dart';
import '../../scenery/data/mesh_arrays.dart';
import '../data/gate_meshes.dart';
import '../domain/race.dart';
import '../domain/skill_crystals.dart';
import '../domain/terrain_course.dart';
import '../../../core/session/paused_features.dart';

/// Lo que la pantalla muestra de la carrera.
typedef RaceHud = ({
  /// «3», «2», «1», «¡Ya!» o null.
  String? countdown,

  /// Tiempo de carrera.
  String time,
  int ring,
  int rings,

  /// Lugar (1 = primero) y cuántos corren.
  int place,
  int racers,

  /// Flecha al próximo aro: ángulo respecto de hacia dónde mira la
  /// cámara (0 = derecho, + a la derecha), distancia y si está más arriba
  /// (+1) o más abajo (−1). Null si ya terminó.
  double? arrow,
  String? distance,
  int climb,

  /// Poder que llevas (Q), si tienes escudo, si el aletazo (F) está
  /// listo, un aviso corto («¡Ráfaga de Ana!») y si estás en la neblina.
  String? power,
  bool shield,
  bool slapReady,
  String? notice,
  bool fogged,

  /// Al terminar: el podio (nombre y tiempo, en orden).
  List<({String name, String time})>? podium,

  /// Solo, en revancha: tu mejor tiempo en este circuito.
  String? best,
});

/// Carreras aéreas (`coop_loop.md` §3, §3.1): C arma la carrera del
/// santuario despierto donde estás (su circuito sale de su semilla). En una sala corren todos: el anfitrión da la largada con la
/// hora y cada uno mide su tiempo; al pasar un aro se avisa y al terminar
/// se manda el tiempo para el podio.
class RaceController {
  RaceController(this.game, this.coop) {
    game
      ..onRaceFrame = _frame
      ..raceTags = _tags;
    coop.onGame = _onGame;
    // La burbuja del escudo (se carga una vez, la comparten todos).
    loadFmatMaterial('assets/materials/shield.fmat').then((m) {
      _shieldMat = m;
      game.warmUpExtras.add(Node(
          name: 'race-shield-warm',
          mesh: Mesh(SphereGeometry(radius: 1.8, segments: 28, rings: 16), m)));
    });
  }

  /// Dónde se puede largar una carrera (`coop_loop.md` §3.1): el
  /// santuario despierto en el que estás. null: aquí no hay carrera.
  /// Lo pone `LoopController`.
  ({vm.Vector3 at, vm.Vector3 forward})? Function()? startPoint;

  /// Se pidió una carrera lejos de un santuario despierto.
  void Function()? onNoStart;

  // ── Fase 12 (`carreras_tierra_agua.md`) ──
  /// El suelo para armar los circuitos de tierra y agua.
  CourseGround? ground;

  /// El cristal de la montura con que se larga (§4).
  RaceEffects Function()? effects;

  /// Terminaste: tipo, pista (o null) y tiempo (s).
  void Function(RaceKind kind, String? track, double time)? onFinish;

  RaceKind _kind = RaceKind.air;
  String? _track;
  RaceEffects _fx = RaceEffects.none;
  RaceKind get kind => _kind;

  /// Material de la burbuja del escudo (`shield.fmat`).
  PreprocessedMaterial? _shieldMat;

  final WorldGame game;
  final CoopController coop;

  /// TEMPORAL (`--prueba-carrera`): arma una carrera sola al cargar.
  static bool autoStart = false;

  final ValueNotifier<RaceHud?> hud = ValueNotifier(null);

  final Stopwatch _clock = Stopwatch()..start();
  double get _now => _clock.elapsedMicroseconds / 1e6;

  RaceCourse? _course;
  RaceProgress? _progress;
  double _startAt = 0;
  bool _racing = false;
  double? _finishedAt;

  /// Cuándo llegó el primero (cualquiera), cuándo se cortó la carrera
  /// ([RaceRules.cutoff] después) y si nos cortó sin llegar.
  double? _firstFinish;
  double? _cutAt;
  bool _dnf = false;

  /// Ya no corremos: llegamos o se acabó el tiempo.
  bool get _over => (_progress?.finished ?? false) || _dnf;
  vm.Vector3? _prev;
  double _lastHud = 0;

  /// Los demás corredores: nombre, aros pasados y tiempo final.
  final Map<int, ({String name, int next, double? time})> _others = {};

  final List<(Node bright, Node faint)> _rings = [];

  // ── Revancha y fantasma ──
  /// La última largada: la revancha la repite tal cual (mismo circuito).
  ({
    vm.Vector3 at,
    vm.Vector3 forward,
    bool powers,
    RaceKind kind,
    String? track,
  })?
  _last;

  /// Solo: la mejor vuelta en este circuito y la que se graba ahora.
  RaceGhost? _best;
  RaceGhost? _recording;
  BirdModel? _ghostModel;
  BirdState? _ghostState;

  /// Fundido propio del fantasma: la escala del nodo ya es el tamaño del
  /// ave, así que se multiplica después de dibujarla.
  double _ghostFadeAt = 0;
  bool _ghostLeaving = false;
  vm.Matrix4? _ghostBase;

  // ── Poderes (`coop_loop.md` §3) ──
  List<vm.Vector3> _feathers = const [];
  final Set<int> _taken = {};
  final List<Node> _featherNodes = [];
  RacePower? _held;
  bool _shield = false;
  double _slapReadyAt = 0;
  final vm.Vector3 _push = vm.Vector3.zero();
  double _fogUntil = 0;
  String? _notice;
  double _noticeUntil = 0;
  final math.Random _random = math.Random();

  /// Nubes de neblina: dónde, hasta cuándo, quién la tiró y sus nodos.
  final List<({vm.Vector3 at, double until, int owner, List<Node> nodes})>
      _fogs = [];
  final Set<vm.Vector3> _fogHit = {};

  /// Ráfagas visibles de los poderes: nodos que se van a [until].
  final List<({double until, List<Node> nodes})> _bursts = [];

  /// Anillo del escudo alrededor del ave mientras dura.
  Node? _shieldNode;

  /// Los escudos de los demás (por id), para que todos los vean.
  final Map<int, Node> _remoteShields = {};

  // Fundidos (regla del juego: nada aparece ni desaparece de golpe). Cada
  // nodo crece o se encoge en [_fadeTime]; al encogerse del todo se
  // esconde (o se saca de la escena).
  static const _fadeTime = 0.6;
  final Map<Node, ({double start, bool grow, bool remove})> _fades = {};

  void _fadeIn(Node n) {
    n
      ..visible = true
      ..scale = vm.Vector3.all(0.001);
    _fades[n] = (start: _now, grow: true, remove: false);
  }

  void _fadeOut(Node n, {bool remove = false}) {
    if (!n.visible) return;
    final f = _fades[n];
    if (f != null && !f.grow) return;
    _fades[n] = (start: _now, grow: false, remove: remove);
  }

  void _stepFades() {
    final now = _now;
    final done = <Node>[];
    _fades.forEach((n, f) {
      final t = ((now - f.start) / _fadeTime).clamp(0.0, 1.0);
      final k = t * t * (3 - 2 * t);
      final size = f.grow ? k : 1 - k;
      n.scale = vm.Vector3.all(math.max(size, 0.001));
      if (t >= 1) {
        done.add(n);
        if (!f.grow) {
          n.visible = false;
          if (f.remove) game.scene.remove(n);
        }
      }
    });
    for (final n in done) {
      _fades.remove(n);
    }
  }

  bool get active => _course != null;

  /// Ya llegamos (o se cortó): en el podio.
  bool get finishedRace => _over;

  /// Cuánto se espera entre la orden y la largada (s).
  static const lead = 5.0;

  // ── Empezar ───────────────────────────────────────────────────────

  /// C: arma la carrera del santuario (o la abandona si ya hay una).
  /// [clean] (Mayús+C): carrera limpia, sin plumas de poder.
  /// N: desde el podio, la carrera del santuario donde estás ahora.
  void newRace({bool clean = false}) {
    if (Paused.races) return;
    final finished = _over;
    if (active && !finished) return;
    final from = _startHere();
    if (from == null) return;
    final s = coop.session;
    if (s != null && !s.isHost) {
      s.sendGame({'k': 'pide', 'limpia': clean, 'revancha': false, ..._wire(from)});
      return;
    }
    _start(clean: clean, rematch: false, from: from);
  }

  /// La salida del santuario donde estás, o avisa que aquí no hay.
  ({vm.Vector3 at, vm.Vector3 forward})? _startHere() {
    final from = startPoint?.call();
    if (from == null) onNoStart?.call();
    return from;
  }

  static Map<String, Object?> _wire(({vm.Vector3 at, vm.Vector3 forward}) f) => {
        'pos': [f.at.x, f.at.y, f.at.z],
        'fr': [f.forward.x, f.forward.y, f.forward.z],
      };

  /// Larga desde el rayo de un santuario (`coop_loop.md` §3.1): la
  /// carrera de ahí o, desde el podio, la revancha. Corriendo, nada.
  void startFromGate() {
    if (active && !_over) return;
    toggle();
  }

  /// Abandona la carrera en curso (N). false si no había una.
  bool abandon() {
    if (!active || _over) return false;
    _end();
    return true;
  }

  /// En el podio, la revancha en el mismo circuito; corriendo, abandona.
  void toggle({bool clean = false}) {
    final finished = _over;
    if (active && !finished) {
      _end();
      return;
    }
    final rematch = finished && _last != null;
    final from = rematch ? null : _startHere();
    if (!rematch && from == null) return;
    final s = coop.session;
    if (s != null && !s.isHost) {
      // El invitado se la pide al anfitrión, que da la largada a todos.
      s.sendGame({
        'k': 'pide',
        'limpia': clean,
        'revancha': rematch,
        if (from != null) ..._wire(from),
      });
      return;
    }
    _start(clean: clean, rematch: rematch, from: from);
  }

  /// Fase 12: larga una carrera de tierra o agua (§3, §5) desde [at] con
  /// rumbo [forward]; [track] es la clave de la pista (null: el altar).
  void startCourse({
    required vm.Vector3 at,
    required vm.Vector3 forward,
    required RaceKind kind,
    String? track,
  }) {
    if (active && !_over) return;
    final from = (at: at, forward: forward);
    final s = coop.session;
    if (s != null && !s.isHost) {
      s.sendGame({
        'k': 'pide',
        'limpia': false,
        'revancha': false,
        'tipo': kind.index,
        'pista': ?track,
        ..._wire(from),
      });
      return;
    }
    _start(clean: false, rematch: false, from: from, kind: kind, track: track);
  }

  void _start({
    required bool clean,
    required bool rematch,
    ({vm.Vector3 at, vm.Vector3 forward})? from,
    RaceKind kind = RaceKind.air,
    String? track,
  }) {
    // Las carreras están en pausa (dueño 2026-12-11): ni C, ni N, ni el
    // rayo del santuario, ni lo que pida un invitado.
    if (Paused.races) return;
    final last = _last;
    late final vm.Vector3 at, forward;
    late final bool powers;
    if (rematch && last != null) {
      (at, forward, powers) = (last.at, last.forward, last.powers);
      (kind, track) = (last.kind, last.track);
    } else if (from != null) {
      // El circuito del santuario: siempre el mismo para todos.
      (at, forward, powers) = (from.at, from.forward, !clean);
    } else {
      return;
    }
    coop.session?.sendGame({
      'k': 'carrera',
      'pos': [at.x, at.y, at.z],
      'fr': [forward.x, forward.y, forward.z],
      'en': lead,
      'poderes': powers,
      'tipo': kind.index,
      'pista': ?track,
    });
    _begin(at, forward, lead, powers: powers, kind: kind, track: track);
  }

  void _begin(vm.Vector3 at, vm.Vector3 forward, double delay,
      {bool powers = true, RaceKind kind = RaceKind.air, String? track}) {
    // Tierra y agua: el circuito sobre el terreno (§2). Si no cabe, no se
    // larga (la pista no aparece si no cabe, así que es raro).
    final g = ground;
    final RaceCourse? course = kind == RaceKind.air
        ? RaceCourse.around(
            position: at,
            forward: forward,
            groundRadius: game.groundRadius,
            cloudRadius: game.raceCloudRadius,
          )
        : (g == null
              ? null
              : TerrainCourse.build(
                  at: at, forward: forward, kind: kind, ground: g));
    if (course == null) return;
    _clear();
    _kind = kind;
    _track = track;
    // Otro circuito: la mejor vuelta guardada ya no sirve.
    final last = _last;
    final same = last != null &&
        last.at.distanceTo(at) < 0.01 &&
        last.forward.distanceTo(forward) < 1e-4 &&
        last.powers == powers &&
        last.kind == kind;
    if (!same) _best = null;
    _last = (
      at: at.clone(),
      forward: forward.clone(),
      powers: powers,
      kind: kind,
      track: track,
    );
    _recording = coop.session == null ? RaceGhost() : null;
    if (coop.session == null && _best != null) _showGhost();
    _course = course;
    _progress = RaceProgress(course);
    _startAt = _now + delay;
    _racing = false;
    _finishedAt = null;
    _firstFinish = null;
    _cutAt = null;
    _dnf = false;
    _others.clear();
    final s = coop.session;
    if (s != null) {
      for (final p in s.players.values) {
        _others[p.id] = (name: p.name, next: 0, time: null);
      }
    }
    for (final ring in course.rings) {
      final bright = _ringNode(ring, _bright),
          faint = kind == RaceKind.air ? _ringNode(ring, _faint) : _gateNode(ring);
      bright.visible = false;
      _fadeIn(faint);
      _rings.add((bright, faint));
    }
    _feathers = powers ? RacePowers.feathersOf(course) : const [];
    for (final f in _feathers) {
      final node = Node(
        name: 'race-feather',
        // Un cristal (octaedro) grande que gira y flota: se ve de lejos.
        mesh: Mesh(SphereGeometry(radius: 1.5, segments: 4, rings: 2),
            _featherMat),
      )..position = f;
      game.scene.add(node);
      _fadeIn(node);
      _featherNodes.add(node);
    }
    // El cristal de la montura (§4).
    _fx = effects?.call() ?? RaceEffects.none;
    _held = _fx.startPower;
    if (_fx.startShield) {
      _shield = true;
      _showShield();
    }
    _place();
  }

  void _place() {
    // En tierra y agua no hay teletransporte (§3): cada uno sale de donde
    // está.
    if (_kind != RaceKind.air) return;
    final course = _course!;
    game.placeForRace(course.slot(coop.session?.localId ?? 0), course.forward);
  }

  // ── Red ───────────────────────────────────────────────────────────

  void _onGame(int from, Map<String, Object?> d) {
    final s = coop.session;
    switch (d['k']) {
      case 'pide':
        final finished = _over;
        if (s != null && s.isHost && (!active || finished)) {
          final pos = _vec(d['pos']), fr = _vec(d['fr']);
          final track = d['pista'];
          _start(
              clean: d['limpia'] == true,
              rematch: d['revancha'] == true && _last != null,
              from: pos == null || fr == null ? null : (at: pos, forward: fr),
              kind: RaceKind.of(d['tipo']),
              track: track is String ? track : null);
        }
      case 'carrera':
        final pos = _vec(d['pos']), fr = _vec(d['fr']);
        final en = d['en'];
        if (pos == null || fr == null || en is! num) return;
        // La largada llega con medio ping de atraso.
        final late = (s?.pingTo(from) ?? 0) / 2000;
        final track = d['pista'];
        _begin(pos, fr, en.toDouble() - late,
            powers: d['poderes'] != false,
            kind: RaceKind.of(d['tipo']),
            track: track is String ? track : null);
      case 'aro':
        final o = _others[from];
        final n = d['n'];
        if (o != null && n is num) {
          _others[from] = (name: o.name, next: n.toInt() + 1, time: o.time);
        }
      case 'golpe':
        if (s == null || d['a'] != s.localId || !active) return;
        final dir = _vec(d['dir']) ?? vm.Vector3.zero();
        _hit('${d['tipo']}', dir, _nameOf(from));
      case 'efecto':
        _onEffect(from, d);
      case 'niebla':
        final pos = _vec(d['pos']);
        if (pos != null && active) _spawnFog(pos, from);
      case 'meta':
        final o = _others[from];
        final t = d['t'];
        if (o != null && t is num) {
          if (active) _firstFinish ??= _now;
          _others[from] =
              (name: o.name, next: _course?.rings.length ?? 0, time: t.toDouble());
        }
    }
  }

  // ── Cada cuadro ───────────────────────────────────────────────────

  void _frame(double dt) {
    // Los fundidos siguen aunque la carrera haya terminado.
    if (_course == null) {
      if (_fades.isNotEmpty) _stepFades();
      _stepGhostFade();
      return;
    }
    final course = _course;
    final progress = _progress;
    if (course == null || progress == null) return;
    final now = _now;
    final t = now - _startAt;
    final body = game.localState.active;
    final pos = body.position.clone();

    if (!_racing) {
      // Cuenta regresiva: quietos en la línea de salida.
      _place();
      if (t >= 0) {
        _racing = true;
        _prev = game.localState.active.position.clone();
      }
    } else if (!progress.finished && !_dnf) {
      _recording?.record(t, pos, body.forward);
      final from = _prev ?? pos;
      final ring = progress.advance(_prev ?? pos, pos, t);
      if (ring != null) {
        final place = _place_();
        game.addSpeed(
            RaceRules.boostFor(place: place, racers: _racers) * _fx.ringBoost);
        if (_fx.tailwindEvery case final n? when (ring + 1) % n == 0) {
          game.addSpeed(RacePowers.tailwindBoost);
          _say('¡Viento a favor del cristal!');
        }
        coop.session?.sendGame({'k': 'aro', 'n': ring});
        if (progress.finished) {
          _finishedAt = now;
          _firstFinish ??= now;
          final lap = _recording;
          final best = _best;
          if (lap != null) {
            lap.time = progress.finishTime;
            if (best == null || lap.time! < best.time!) {
              _best = lap;
              if (best != null) _say('¡Nuevo récord!');
            }
          }
          _recording = null;
          coop.session?.sendGame({'k': 'meta', 't': progress.finishTime});
          onFinish?.call(_kind, _track, progress.finishTime!);
        }
      }
      // Rebufo detrás de otro corredor.
      final s = coop.session;
      if (s != null) {
        final others = [
          for (final p in s.players.values)
            if (p.hasState) p.view.active.position,
        ];
        // Cristal de estela: los demás cuentan como más cerca.
        final range = _fx.draftRange;
        final accel = RaceRules.draft(pos, body.forward, [
          for (final o in others) pos + (o - pos) / range,
        ]);
        if (accel > 0) game.addSpeed(accel * dt);
      }
      _prev = pos;
      // Plumas de poder: se toma pasando cerca, si no llevas otra.
      if (_held == null) {
        for (var i = 0; i < _feathers.length; i++) {
          if (_taken.contains(i)) continue;
          if (!RacePowers.passes(_feathers[i], from, pos)) continue;
          _taken.add(i);
          _fadeOut(_featherNodes[i]);
          _held = RacePowers.draw(
              place: _place_(), racers: _racers, roll: _random.nextDouble());
          _say('Tomaste ${_held!.label} · Q para usarla');
          break;
        }
      }
      // Neblina de otros: frena y nubla al cruzarla (una vez por nube).
      for (final f in _fogs) {
        if (f.owner == (coop.session?.localId ?? 0)) continue;
        if (_fogHit.contains(f.at)) continue;
        if (f.at.distanceTo(pos) > RacePowers.fogRadius) continue;
        _fogHit.add(f.at);
        _hit('neblina', vm.Vector3.zero(), _nameOf(f.owner));
      }
    }
    _moveGhost(t, dt);
    if (_ghostLeaving) _stepGhostFade();
    // Empujones: se apagan en ~0,5 s.
    if (_push.length2 > 1e-4) {
      game.nudge(_push * dt);
      _push.scale(math.exp(-RacePowers.pushDecay * dt));
    }
    // Las nubes de neblina se van.
    _fogs.removeWhere((f) {
      if (now < f.until) return false;
      for (final n in f.nodes) {
        _fadeOut(n, remove: true);
      }
      return true;
    });

    // Aros: el próximo brilla, los que siguen se ven tenues, los pasados
    // se esconden.
    for (var i = 0; i < _rings.length; i++) {
      final (bright, faint) = _rings[i];
      if (i == progress.next) {
        // Le toca: el tenue se va y el dorado crece en su lugar.
        if (!bright.visible) _fadeIn(bright);
        _fadeOut(faint);
      } else if (i < progress.next) {
        _fadeOut(bright);
        _fadeOut(faint);
      }
    }
    _bursts.removeWhere((b) {
      if (now < b.until) return false;
      for (final n in b.nodes) {
        _fadeOut(n, remove: true);
      }
      return true;
    });
    // El escudo envuelve al ave; las rayitas giran acostadas.
    _shieldMat?.parameters
      ?..setFloat('time', now)
      ..setVec3('camera', game.cameraPosition);
    if (_shieldNode case final n?) {
      final up = pos.normalized();
      n
        ..position = pos + up * 0.15
        ..rotation = vm.Quaternion.fromTwoVectors(vm.Vector3(0, 1, 0), up);
    }
    // Los escudos de los demás siguen a su ave.
    final session = coop.session;
    for (final id in _remoteShields.keys.toList()) {
      final at = session?.players[id]?.view.active.position;
      if (at == null) {
        _dropRemoteShield(id);
        continue;
      }
      final up = at.normalized();
      _remoteShields[id]!
        ..position = at + up * 0.15
        ..rotation = vm.Quaternion.fromTwoVectors(vm.Vector3(0, 1, 0), up);
    }
    // Las plumas giran y flotan.
    for (var i = 0; i < _featherNodes.length; i++) {
      if (_taken.contains(i)) continue;
      final up = _feathers[i].normalized();
      _featherNodes[i]
        ..position = _feathers[i] + up * (0.4 * math.sin(now * 2 + i))
        ..rotation = vm.Quaternion.axisAngle(up, now * 1.5 + i);
    }
    _stepFades();

    // 20 s después de que llega el primero se corta: los que no llegaron
    // quedan en el lugar que iban.
    final first = _firstFinish;
    if (first != null && _cutAt == null && now - first > RaceRules.cutoff) {
      _cutAt = now;
      if (!progress.finished) {
        _dnf = true;
        _finishedAt ??= now;
        _say('¡Tiempo! Quedas ${_place_()}.º');
      }
    }
    // Se termina cuando llegaron todos (8 s de podio) o 12 s después del
    // corte.
    final done = _finishedAt;
    if (done != null) {
      final allIn = _others.values.every((o) => o.time != null);
      final cut = _cutAt;
      if ((allIn && now - done > 8) || (cut != null && now - cut > 12)) {
        _end();
        return;
      }
    }
    if (now - _lastHud > 0.05) {
      _lastHud = now;
      _publish(t, pos);
    }
  }

  int get _racers => _others.length + 1;

  /// Nuestro lugar ahora.
  int _place_() {
    final progress = _progress!;
    final pos = game.localState.active.position;
    final s = coop.session;
    return RaceRules.placeOf(
      (next: progress.next, dist: progress.distanceToNext(pos)),
      [
        for (final e in _others.entries)
          (
            next: e.value.next,
            dist: e.value.next >= progress.course.rings.length
                ? 0
                : (s?.players[e.key]?.view.active.position.distanceTo(
                        progress.course.rings[e.value.next].center) ??
                    1e9),
          ),
      ],
    );
  }

  void _publish(double t, vm.Vector3 pos) {
    final progress = _progress!;
    List<({String name, String time})>? podium;
    final rings = progress.course.rings;
    final now = _now;
    if (_over) {
      final s = coop.session;
      final rows = <({String name, double? time, int next, double dist})>[
        (
          name: coop.name,
          time: progress.finishTime,
          next: progress.next,
          dist: progress.finished ? 0 : progress.distanceToNext(pos),
        ),
        for (final e in _others.entries)
          (
            name: e.value.name,
            time: e.value.time,
            next: e.value.next,
            dist: e.value.next >= rings.length
                ? 0
                : (s?.players[e.key]?.view.active.position
                        .distanceTo(rings[e.value.next].center) ??
                    1e9),
          ),
      ];
      final order = RaceRules.standings([
        for (final r in rows) (time: r.time, next: r.next, dist: r.dist),
      ]);
      final first = _firstFinish;
      final left = first == null
          ? 0
          : math.max(0, (RaceRules.cutoff - (now - first)).ceil());
      podium = [
        for (final i in order)
          (
            name: rows[i].name,
            time: switch (rows[i].time) {
              final t? => formatRaceTime(t),
              _ when _cutAt != null =>
                'sin llegar · aro ${math.min(rows[i].next + 1, rings.length)}/${rings.length}',
              _ => 'volando… ${left}s',
            },
          ),
      ];
    }
    // Flecha: el aro proyectado en el suelo, contra el rumbo de la cámara
    // (derecha de pantalla = arriba × adelante, como el radar).
    double? arrow;
    String? distance;
    var climb = 0;
    if (!_over) {
      final ring = progress.course.rings[progress.next].center;
      final up = pos.normalized();
      final d = ring - pos;
      final height = d.dot(up);
      final flat = d - up * height;
      final heading = game.cameraHeading;
      if (heading.length2 > 0.5 && flat.length2 > 1e-6) {
        final right = up.cross(heading);
        arrow = math.atan2(flat.dot(right), flat.dot(heading));
      }
      distance = '${d.length.round()} m';
      climb = height > 6 ? 1 : (height < -6 ? -1 : 0);
    }
    // Alguien llegó y seguimos volando: cuánto queda antes del corte.
    var notice = now < _noticeUntil ? _notice : null;
    final first = _firstFinish;
    if (notice == null && first != null && !_over) {
      final left = math.max(0, (RaceRules.cutoff - (now - first)).ceil());
      notice = 'Ya llegó alguien · quedan $left s';
    }
    hud.value = (
      power: _held?.label,
      shield: _shield,
      slapReady: _racing && _others.isNotEmpty && now >= _slapReadyAt,
      notice: notice,
      fogged: now < _fogUntil,
      countdown: countdownLabel(-t),
      arrow: arrow,
      distance: distance,
      climb: climb,
      time: formatRaceTime(progress.finished
          ? progress.finishTime!
          : (_dnf ? (_cutAt ?? now) - _startAt : t)),
      ring: math.min(progress.next + 1, progress.course.rings.length),
      rings: progress.course.rings.length,
      place: _place_(),
      racers: _racers,
      podium: podium,
      best: coop.session == null && _best?.time != null
          ? formatRaceTime(_best!.time!)
          : null,
    );
  }

  // ── Fantasma de la mejor vuelta (solo) ────────────────────────────

  void _showGhost() {
    final genome = BirdGenome.fromSeed(game.birdSeed);
    final start = _best!.sample(0)!;
    final state = BirdState(
      genome: genome,
      body: FlightState(
        position: start.at,
        forward: start.forward,
        mode: MotionMode.airborne,
        speed: 10,
        lift: 2,
      ),
    );
    final model = BirdModel(genome);
    game.scene.add(model.root);
    model.update(state, 1 / 60);
    _ghostModel = model;
    _ghostState = state;
    _ghostFadeAt = _now;
    _ghostLeaving = false;
    _stepGhostFade();
  }

  void _ghostOut() {
    if (_ghostModel == null || _ghostLeaving) return;
    _ghostLeaving = true;
    _ghostFadeAt = _now;
    _ghostBase = _ghostModel!.root.localTransform.clone();
  }

  void _stepGhostFade() {
    final model = _ghostModel;
    if (model == null) return;
    final t = ((_now - _ghostFadeAt) / _fadeTime).clamp(0.0, 1.0);
    final k = t * t * (3 - 2 * t);
    final size = math.max(_ghostLeaving ? 1 - k : k, 0.001);
    final base = _ghostLeaving ? _ghostBase! : model.root.localTransform;
    model.root.localTransform = base.clone()..scaleByDouble(size, size, size, 1);
    if (_ghostLeaving && t >= 1) {
      game.scene.remove(model.root);
      _ghostModel = null;
      _ghostState = null;
    }
  }

  void _moveGhost(double t, double dt) {
    final model = _ghostModel, state = _ghostState, best = _best;
    if (model == null || state == null || best == null) return;
    final s = best.sample(math.max(t, 0));
    if (s == null) return;
    final b = state.body;
    final speed = b.position.distanceTo(s.at) / math.max(dt, 1e-3);
    b
      ..position.setFrom(s.at)
      ..forward.setFrom(s.forward)
      ..speed = t > 0 ? speed.clamp(0.0, 40.0) : 0
      ..wingPhase += dt * 5;
    // Mientras se va queda quieta (si no, la escala se acumula).
    if (!_ghostLeaving) model.update(state, dt);
    // Al llegar a la meta se desvanece.
    if (t > best.duration + 0.5) _ghostOut();
    if (!_ghostLeaving) _stepGhostFade();
  }

  // ── Poderes ───────────────────────────────────────────────────────

  /// Los demás corredores con posición: (id, dónde).
  List<(int, vm.Vector3)> _otherPositions() {
    final s = coop.session;
    if (s == null) return const [];
    return [
      for (final p in s.players.values)
        if (p.hasState && _others.containsKey(p.id))
          (p.id, p.view.active.position),
    ];
  }

  String _nameOf(int id) =>
      coop.session?.players[id]?.name ?? 'alguien';

  void _say(String text) {
    _notice = text;
    _noticeUntil = _now + 2.5;
  }

  void _send(int target, String kind, vm.Vector3 dir) =>
      coop.session?.sendGame({
        'k': 'golpe',
        'a': target,
        'tipo': kind,
        'dir': [dir.x, dir.y, dir.z],
      });

  /// Q: usa el poder que llevas.
  void usePower() {
    final power = _held;
    if (power == null || !_racing || (_progress?.finished ?? true)) return;
    final body = game.localState.active;
    final me = body.position;
    switch (power) {
      case RacePower.gust:
        final target =
            RacePowers.gustTarget(me, body.forward, _otherPositions());
        if (target == null) {
          _say('Nadie adelante al alcance');
          return;
        }
        final at = coop.session!.players[target]!.view.active.position;
        // De lado: la dirección hacia él sin lo que va hacia adelante.
        final up = at.normalized();
        var side = up.cross(body.forward)..normalize();
        if ((at - me).dot(side) < 0) side = -side;
        _send(target, 'rafaga', side);
        _effect('soplo', at, target: target);
        _say('¡Ráfaga a ${_nameOf(target)}!');
      case RacePower.fog:
        final at = me - body.forward * 5;
        _spawnFog(at, coop.session?.localId ?? 0);
        coop.session?.sendGame({
          'k': 'niebla',
          'pos': [at.x, at.y, at.z],
        });
        _say('Dejaste neblina detrás');
      case RacePower.whirl:
        final target = _justAhead();
        if (target == null) {
          _say('Vas primero: nadie adelante');
          return;
        }
        _send(target, 'remolino', vm.Vector3.zero());
        final at = coop.session?.players[target]?.view.active.position;
        if (at != null) _effect('remolino', at, target: target);
        _say('¡Remolino a ${_nameOf(target)}!');
      case RacePower.shield:
        _shield = true;
        _showShield();
        coop.session?.sendGame({'k': 'efecto', 'tipo': 'escudo'});
        _say('Escudo de viento listo');
      case RacePower.tailwind:
        game.addSpeed(RacePowers.tailwindBoost);
        _effect('soplo', me - body.forward * 3);
        _say('¡Viento a favor!');
    }
    _held = null;
  }

  /// F: aletazo al que esté pegado a tu lado.
  void slap() {
    if (!_racing || (_progress?.finished ?? true) || _now < _slapReadyAt) {
      return;
    }
    final body = game.localState.active;
    final me = body.position;
    final target = RacePowers.slapTarget(me, _otherPositions());
    if (target == null) {
      // Igual se ve el aletazo (un soplo a tu lado), pero no gasta la
      // recarga y avisa por qué no pegó.
      final up = me.normalized();
      _burst(me + up.cross(body.forward).normalized() * 2.5, _windMat,
          size: 0.5);
      _say(_others.isEmpty
          ? 'El aletazo es contra otros corredores'
          : 'Nadie al alcance del aletazo (${RacePowers.slapRange.round()} m)');
      return;
    }
    _slapReadyAt = _now + RacePowers.slapCooldown;
    final at = coop.session!.players[target]!.view.active.position;
    _send(target, 'aletazo', RacePowers.pushDirection(me, at));
    _effect('soplo', at, target: target, size: 0.6);
    _say('¡Aletazo a ${_nameOf(target)}!');
  }

  /// El corredor que va justo adelante (el de menor ventaja).
  int? _justAhead() {
    final progress = _progress!;
    final s = coop.session;
    if (s == null) return null;
    final pos = game.localState.active.position;
    final myDist = progress.distanceToNext(pos);
    int? best;
    var bestLead = double.infinity;
    for (final e in _others.entries) {
      final o = e.value;
      if (o.time != null) continue;
      final at = s.players[e.key]?.view.active.position;
      if (at == null) continue;
      final ringsAhead = o.next - progress.next;
      final dist = o.next >= progress.course.rings.length
          ? 0.0
          : at.distanceTo(progress.course.rings[o.next].center);
      // Ventaja aproximada: aros de más (×100 u) y distancia que le falta.
      final lead = ringsAhead * 100.0 + (myDist - dist);
      if (lead > 0 && lead < bestLead) {
        bestLead = lead;
        best = e.key;
      }
    }
    return best;
  }

  /// Nos llegó un golpe ([kind]: rafaga, aletazo, remolino, neblina).
  void _hit(String kind, vm.Vector3 dir, String from) {
    final (label, title) = switch (kind) {
      'rafaga' => ('la ráfaga', 'Ráfaga'),
      'aletazo' => ('el aletazo', 'Aletazo'),
      'remolino' => ('el remolino', 'Remolino'),
      _ => ('la neblina', 'Neblina'),
    };
    final me = game.localState.active.position;
    if (_shield) {
      _shield = false;
      _hideShield();
      _effect('escudo-roto', me);
      _say('Tu escudo paró $label de $from');
      return;
    }
    if (kind != 'neblina') {
      _burst(me, kind == 'remolino' ? _whirlMat : _windMat);
    }
    final speed = game.localState.active.speed;
    switch (kind) {
      case 'rafaga' || 'aletazo':
        _push.setFrom(dir * RacePowers.pushSpeed * _fx.hitTime);
      case 'remolino':
        game
          ..turnBy((_random.nextBool() ? 1 : -1) * RacePowers.whirlTurn)
          ..addSpeed(-speed * RacePowers.slowdown / 2 * _fx.hitTime);
      default:
        game.addSpeed(-speed * RacePowers.slowdown * _fx.hitTime);
        _fogUntil = _now + RacePowers.fogSeconds * _fx.hitTime;
    }
    _say('¡$title de $from!');
  }

  /// Un soplo visible: 7 bolitas que crecen y se van en ~0,8 s.
  void _burst(vm.Vector3 at, Material material, {double size = 1}) {
    final up = at.normalized();
    final a = up.cross(vm.Vector3(0, 0, 1)).normalized();
    final b = up.cross(a);
    final nodes = <Node>[];
    for (var k = 0; k < 7; k++) {
      final angle = k / 7 * math.pi * 2;
      final offset = (a * math.cos(angle) + b * math.sin(angle)) * 1.6 * size +
          up * (0.4 * math.sin(angle * 2));
      final node = Node(
        name: 'race-burst',
        mesh: Mesh(
            SphereGeometry(radius: 0.45 * size, segments: 6, rings: 4),
            material),
      )..position = at + offset;
      game.scene.add(node);
      _fadeIn(node);
      nodes.add(node);
    }
    _bursts.add((until: _now + 0.5, nodes: nodes));
  }

  /// Un efecto que ven todos en la sala: aquí y avisando a los demás. El
  /// golpeado ([target]) ya lo ve al recibir el golpe.
  void _effect(String kind, vm.Vector3 at, {int? target, double size = 1}) {
    _burst(at, _effectMat(kind), size: size);
    coop.session?.sendGame({
      'k': 'efecto',
      'tipo': kind,
      'pos': [at.x, at.y, at.z],
      'a': ?target,
      's': size,
    });
  }

  Material _effectMat(String kind) => switch (kind) {
        'remolino' => _whirlMat,
        'escudo-roto' => _featherMat,
        _ => _windMat,
      };

  /// Llegó un efecto de otro jugador ([from]).
  void _onEffect(int from, Map<String, Object?> d) {
    final s = coop.session;
    if (s == null || !active || d['a'] == s.localId) return;
    final kind = '${d['tipo']}';
    if (kind == 'escudo') {
      _dropRemoteShield(from);
      _remoteShields[from] = _newShield();
      return;
    }
    if (kind == 'escudo-roto') {
      _dropRemoteShield(from);
    }
    final pos = _vec(d['pos']);
    final size = d['s'];
    if (pos != null) {
      _burst(pos, _effectMat(kind), size: size is num ? size.toDouble() : 1);
    }
  }

  void _dropRemoteShield(int id) {
    final n = _remoteShields.remove(id);
    if (n != null) _fadeOut(n, remove: true);
  }

  Node _newShield() {
    final node = Node(
      name: 'race-shield',
      // Una burbuja de viento que envuelve al ave (antes era un aro
      // celeste opaco flotando encima: se veía muy mal).
      mesh: Mesh(SphereGeometry(radius: 1.8, segments: 28, rings: 16),
          _shieldMat ?? _featherMat),
    )..shadowCastingMode = ShadowCastingMode.off;
    game.scene.add(node);
    _fadeIn(node);
    return node;
  }

  void _showShield() {
    _hideShield();
    _shieldNode = _newShield();
  }

  void _hideShield() {
    final n = _shieldNode;
    if (n != null) _fadeOut(n, remove: true);
    _shieldNode = null;
  }

  void _spawnFog(vm.Vector3 at, int owner) {
    final up = at.normalized();
    final side = up.cross(vm.Vector3(0, 0, 1)).normalized();
    final nodes = <Node>[];
    for (var k = 0; k < 6; k++) {
      final a = k / 6 * 2 * math.pi;
      final offset = side * (math.cos(a) * 2.2) +
          up.cross(side) * (math.sin(a) * 2.2) +
          up * ((k % 3) - 1.0);
      final node = Node(
        name: 'race-fog',
        mesh: Mesh(SphereGeometry(radius: 1.6 + 0.4 * (k % 2), segments: 8,
            rings: 5), _fogMat),
      )..position = at + offset;
      game.scene.add(node);
      _fadeIn(node);
      nodes.add(node);
    }
    _fogs.add((
      at: at,
      until: _now + RacePowers.fogLife,
      owner: owner,
      nodes: nodes,
    ));
  }

  List<NameTag> _tags() {
    final progress = _progress;
    if (progress == null || progress.finished || _dnf) return const [];
    final ring = progress.course.rings[progress.next];
    final n = progress.next + 1;
    final last = n == progress.course.rings.length;
    final ghost = _ghostState?.body;
    return [
      if (ghost != null && !_ghostLeaving)
        (
          at: ghost.position + ghost.position.normalized() * 1.2,
          name: 'Tu mejor vuelta',
          far: 0.0,
        ),
      (
        at: ring.center + ring.center.normalized() * (RaceRing.radius + 1),
        name: last ? 'Meta' : (_kind == RaceKind.air ? 'Aro $n' : 'Puerta $n'),
        far: 0.0,
      ),
    ];
  }

  // ── Aros en el mundo ──────────────────────────────────────────────

  static final _bright = PhysicallyBasedMaterial()
    ..baseColorFactor = vm.Vector4(1, 0.7, 0.15, 1)
    // Con más brillo se lavaba a blanco: oro que se distinga de los demás.
    ..emissiveFactor = vm.Vector4(0.9, 0.5, 0.05, 1)
    ..roughnessFactor = 0.5;
  static final _featherMat = PhysicallyBasedMaterial()
    ..baseColorFactor = vm.Vector4(0.3, 0.9, 1, 1)
    ..emissiveFactor = vm.Vector4(0.2, 0.75, 0.95, 1)
    ..roughnessFactor = 0.5;
  static final _windMat = PhysicallyBasedMaterial()
    ..baseColorFactor = vm.Vector4(0.95, 0.98, 1, 1)
    ..emissiveFactor = vm.Vector4(0.6, 0.65, 0.7, 1)
    ..roughnessFactor = 1;
  static final _whirlMat = PhysicallyBasedMaterial()
    ..baseColorFactor = vm.Vector4(0.75, 0.6, 1, 1)
    ..emissiveFactor = vm.Vector4(0.45, 0.3, 0.8, 1)
    ..roughnessFactor = 1;
  static final _fogMat = PhysicallyBasedMaterial()
    ..baseColorFactor = vm.Vector4(0.92, 0.94, 0.98, 1)
    ..emissiveFactor = vm.Vector4(0.45, 0.47, 0.5, 1)
    ..roughnessFactor = 1;
  static final _faint = PhysicallyBasedMaterial()
    ..baseColorFactor = vm.Vector4(0.85, 0.95, 1, 1)
    ..emissiveFactor = vm.Vector4(0.35, 0.45, 0.55, 1)
    ..roughnessFactor = 0.7;

  Node _ringNode(RaceRing ring, Material material) {
    final node = Node(
      name: 'race-ring',
      mesh: Mesh(
        TorusGeometry(
          radius: RaceRing.radius,
          tubeRadius: 0.4,
          radialSegments: 32,
          tubularSegments: 8,
        ),
        material,
      ),
    )
      ..position = ring.center
      // El toro de flutter_scene está en el plano XZ (eje Y): su eje va al
      // sentido del aro. Con el eje Z, el aro dibujado quedaba a 90° del
      // que cuenta y casi nunca contaba (lo reportó el dueño).
      ..rotation = vm.Quaternion.fromTwoVectors(vm.Vector3(0, 1, 0), ring.normal);
    game.scene.add(node);
    return node;
  }

  // ── Puertas de tierra y agua (§1) ──
  static final _gateMat = PhysicallyBasedMaterial()
    ..baseColorFactor = vm.Vector4(1, 1, 1, 1)
    ..vertexColorWeight = 1
    ..emissiveFactor = vm.Vector4(0.05, 0.045, 0.04, 1)
    ..roughnessFactor = 0.9;
  static MeshGeometry? _archGeo, _buoyGeo;

  static MeshGeometry _geo(MeshArrays m) =>
      MeshGeometry.fromMeshData(MeshData.build(
        positions: m.positions,
        normals: m.normals,
        colors: m.colors,
        texCoords: m.uvs,
        indices: m.indices,
      ));

  /// Arco de piedra o par de boyas, de pie en el suelo (o el agua) bajo
  /// la puerta y de cara a donde va el circuito.
  Node _gateNode(RaceRing ring) {
    final land = _kind == RaceKind.land;
    final geo = land
        ? (_archGeo ??= _geo(GateMeshes.arch()))
        : (_buoyGeo ??= _geo(GateMeshes.buoys()));
    final up = ring.center.normalized();
    final z = (ring.normal - up * ring.normal.dot(up))..normalize();
    final x = up.cross(z)..normalize();
    final lift =
        land ? TerrainCourse.landGateHeight : TerrainCourse.waterGateHeight;
    final node = Node(name: 'race-gate', mesh: Mesh(geo, _gateMat))
      ..position = ring.center - up * lift
      ..rotation = vm.Quaternion.fromRotation(vm.Matrix3.columns(x, up, z));
    game.scene.add(node);
    return node;
  }

  // ── Terminar ──────────────────────────────────────────────────────

  void _end() {
    _clear(fade: true);
    hud.value = null;
  }

  /// Saca los aros, plumas y nubes: encogiéndose ([fade]) o de una (al
  /// armar otra carrera o al cerrar).
  void _clear({bool fade = false}) {
    final nodes = [
      for (final (a, b) in _rings) ...[a, b],
      ..._featherNodes,
      for (final f in _fogs) ...f.nodes,
      for (final b in _bursts) ...b.nodes,
      ?_shieldNode,
      ..._remoteShields.values,
    ];
    if (!fade) {
      for (final n in _fades.keys) {
        if (!nodes.contains(n)) game.scene.remove(n);
      }
      _fades.clear();
    }
    for (final n in nodes) {
      if (fade && n.visible) {
        _fadeOut(n, remove: true);
      } else {
        game.scene.remove(n);
      }
    }
    if (fade) {
      _ghostOut();
    } else if (_ghostModel case final g?) {
      game.scene.remove(g.root);
      _ghostModel = null;
      _ghostState = null;
    }
    _recording = null;
    _rings.clear();
    _featherNodes.clear();
    _feathers = const [];
    _taken.clear();
    _fogs.clear();
    _bursts.clear();
    _shieldNode = null;
    _remoteShields.clear();
    _fogHit.clear();
    _held = null;
    _shield = false;
    _push.setZero();
    _fogUntil = 0;
    _notice = null;
    _course = null;
    _progress = null;
    _racing = false;
    _finishedAt = null;
    _firstFinish = null;
    _cutAt = null;
    _dnf = false;
  }

  void dispose() {
    _clear();
    game
      ..onRaceFrame = null
      ..raceTags = null;
    coop.onGame = null;
  }

  static vm.Vector3? _vec(Object? v) {
    if (v is! List || v.length != 3) return null;
    final [x, y, z] = v;
    if (x is! num || y is! num || z is! num) return null;
    return vm.Vector3(x.toDouble(), y.toDouble(), z.toDouble());
  }
}
