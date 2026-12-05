import 'dart:math' as math;

import 'package:flutter/foundation.dart';
import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../coop/presentation/coop_controller.dart';
import '../../world/presentation/world_game.dart';
import '../domain/race.dart';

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
});

/// Carreras aéreas (`coop_loop.md` §3, fase 1): C arma una carrera donde
/// estás. En una sala corren todos: el anfitrión da la largada con la
/// hora y cada uno mide su tiempo; al pasar un aro se avisa y al terminar
/// se manda el tiempo para el podio.
class RaceController {
  RaceController(this.game, this.coop) {
    game
      ..onRaceFrame = _frame
      ..raceTags = _tags;
    coop.onGame = _onGame;
  }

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
  vm.Vector3? _prev;
  double _lastHud = 0;

  /// Los demás corredores: nombre, aros pasados y tiempo final.
  final Map<int, ({String name, int next, double? time})> _others = {};

  final List<(Node bright, Node faint)> _rings = [];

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

  bool get active => _course != null;

  /// Cuánto se espera entre la orden y la largada (s).
  static const lead = 5.0;

  // ── Empezar ───────────────────────────────────────────────────────

  /// C: arma una carrera aquí (o la abandona si ya hay una). [clean]
  /// (Mayús+C): carrera limpia, sin plumas de poder.
  void toggle({bool clean = false}) {
    if (active) {
      _end();
      return;
    }
    final s = coop.session;
    if (s != null && !s.isHost) {
      // El invitado se la pide al anfitrión, que da la largada a todos.
      s.sendGame({'k': 'pide', 'limpia': clean});
      return;
    }
    final body = game.localState.active;
    final heading = game.cameraHeading;
    final forward = heading.length2 > 0.5 ? heading : body.forward;
    final at = body.position.clone();
    s?.sendGame({
      'k': 'carrera',
      'pos': [at.x, at.y, at.z],
      'fr': [forward.x, forward.y, forward.z],
      'en': lead,
      'poderes': !clean,
    });
    _begin(at, forward, lead, powers: !clean);
  }

  void _begin(vm.Vector3 at, vm.Vector3 forward, double delay,
      {bool powers = true}) {
    _clear();
    final course = RaceCourse.around(
      position: at,
      forward: forward,
      groundRadius: game.groundRadius,
    );
    _course = course;
    _progress = RaceProgress(course);
    _startAt = _now + delay;
    _racing = false;
    _finishedAt = null;
    _others.clear();
    final s = coop.session;
    if (s != null) {
      for (final p in s.players.values) {
        _others[p.id] = (name: p.name, next: 0, time: null);
      }
    }
    for (final ring in course.rings) {
      _rings.add((_ringNode(ring, _bright), _ringNode(ring, _faint)));
    }
    _feathers = powers ? RacePowers.feathersOf(course) : const [];
    for (final f in _feathers) {
      final node = Node(
        name: 'race-feather',
        mesh: Mesh(SphereGeometry(radius: 0.7, segments: 6, rings: 4),
            _featherMat),
      )..position = f;
      game.scene.add(node);
      _featherNodes.add(node);
    }
    _place();
  }

  void _place() {
    final course = _course!;
    game.placeForRace(course.slot(coop.session?.localId ?? 0), course.forward);
  }

  // ── Red ───────────────────────────────────────────────────────────

  void _onGame(int from, Map<String, Object?> d) {
    final s = coop.session;
    switch (d['k']) {
      case 'pide':
        if (s != null && s.isHost && !active) {
          toggle(clean: d['limpia'] == true);
        }
      case 'carrera':
        final pos = _vec(d['pos']), fr = _vec(d['fr']);
        final en = d['en'];
        if (pos == null || fr == null || en is! num) return;
        // La largada llega con medio ping de atraso.
        final late = (s?.pingTo(from) ?? 0) / 2000;
        _begin(pos, fr, en.toDouble() - late,
            powers: d['poderes'] != false);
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
      case 'niebla':
        final pos = _vec(d['pos']);
        if (pos != null && active) _spawnFog(pos, from);
      case 'meta':
        final o = _others[from];
        final t = d['t'];
        if (o != null && t is num) {
          _others[from] =
              (name: o.name, next: _course?.rings.length ?? 0, time: t.toDouble());
        }
    }
  }

  // ── Cada cuadro ───────────────────────────────────────────────────

  void _frame(double dt) {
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
    } else if (!progress.finished) {
      final ring = progress.advance(_prev ?? pos, pos, t);
      if (ring != null) {
        final place = _place_();
        game.addSpeed(RaceRules.boostFor(place: place, racers: _racers));
        coop.session?.sendGame({'k': 'aro', 'n': ring});
        if (progress.finished) {
          _finishedAt = now;
          coop.session?.sendGame({'k': 'meta', 't': progress.finishTime});
        }
      }
      // Rebufo detrás de otro corredor.
      final s = coop.session;
      if (s != null) {
        final others = [
          for (final p in s.players.values)
            if (p.hasState) p.view.active.position,
        ];
        final accel = RaceRules.draft(pos, body.forward, others);
        if (accel > 0) game.addSpeed(accel * dt);
      }
      _prev = pos;
      // Plumas de poder: se toma pasando cerca, si no llevas otra.
      if (_held == null) {
        for (var i = 0; i < _feathers.length; i++) {
          if (_taken.contains(i)) continue;
          if (_feathers[i].distanceTo(pos) > RacePowers.pickRadius) continue;
          _taken.add(i);
          _featherNodes[i].visible = false;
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
    // Empujones: se apagan en ~0,5 s.
    if (_push.length2 > 1e-4) {
      game.nudge(_push * dt);
      _push.scale(math.exp(-6 * dt));
    }
    // Las nubes de neblina se van.
    _fogs.removeWhere((f) {
      if (now < f.until) return false;
      for (final n in f.nodes) {
        game.scene.remove(n);
      }
      return true;
    });

    // Aros: el próximo brilla, los que siguen se ven tenues, los pasados
    // se esconden.
    for (var i = 0; i < _rings.length; i++) {
      final (bright, faint) = _rings[i];
      bright.visible = i == progress.next;
      faint.visible = i > progress.next;
    }

    // Se termina cuando llegaron todos, o 40 s después de llegar uno.
    final done = _finishedAt;
    if (done != null) {
      final allIn = _others.values.every((o) => o.time != null);
      if ((allIn && now - done > 8) || now - done > 40) {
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
    if (progress.finished) {
      final rows = <({String name, double time})>[
        (name: coop.name, time: progress.finishTime!),
        for (final o in _others.values)
          if (o.time != null) (name: o.name, time: o.time!),
      ]..sort((a, b) => a.time.compareTo(b.time));
      podium = [
        for (final r in rows) (name: r.name, time: formatRaceTime(r.time)),
        for (final o in _others.values)
          if (o.time == null) (name: o.name, time: 'volando…'),
      ];
    }
    // Flecha: el aro proyectado en el suelo, contra el rumbo de la cámara
    // (derecha de pantalla = arriba × adelante, como el radar).
    double? arrow;
    String? distance;
    var climb = 0;
    if (!progress.finished) {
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
    final now = _now;
    hud.value = (
      power: _held?.label,
      shield: _shield,
      slapReady: _racing && now >= _slapReadyAt,
      notice: now < _noticeUntil ? _notice : null,
      fogged: now < _fogUntil,
      countdown: countdownLabel(-t),
      arrow: arrow,
      distance: distance,
      climb: climb,
      time: formatRaceTime(progress.finished ? progress.finishTime! : t),
      ring: math.min(progress.next + 1, progress.course.rings.length),
      rings: progress.course.rings.length,
      place: _place_(),
      racers: _racers,
      podium: podium,
    );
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
        _say('¡Remolino a ${_nameOf(target)}!');
      case RacePower.shield:
        _shield = true;
        _say('Escudo de viento listo');
      case RacePower.tailwind:
        game.addSpeed(RacePowers.tailwindBoost);
        _say('¡Viento a favor!');
    }
    _held = null;
  }

  /// F: aletazo al que esté pegado a tu lado.
  void slap() {
    if (!_racing || (_progress?.finished ?? true) || _now < _slapReadyAt) {
      return;
    }
    final me = game.localState.active.position;
    final target = RacePowers.slapTarget(me, _otherPositions());
    if (target == null) return;
    _slapReadyAt = _now + RacePowers.slapCooldown;
    final at = coop.session!.players[target]!.view.active.position;
    _send(target, 'aletazo', RacePowers.pushDirection(me, at));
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
    if (_shield) {
      _shield = false;
      _say('Tu escudo paró $label de $from');
      return;
    }
    final speed = game.localState.active.speed;
    switch (kind) {
      case 'rafaga' || 'aletazo':
        _push.setFrom(dir * RacePowers.pushSpeed);
      case 'remolino':
        game
          ..turnBy((_random.nextBool() ? 1 : -1) * RacePowers.whirlTurn)
          ..addSpeed(-speed * RacePowers.slowdown / 2);
      default:
        game.addSpeed(-speed * RacePowers.slowdown);
        _fogUntil = _now + RacePowers.fogSeconds;
    }
    _say('¡$title de $from!');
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
    if (progress == null || progress.finished) return const [];
    final ring = progress.course.rings[progress.next];
    final n = progress.next + 1;
    final last = n == progress.course.rings.length;
    return [
      (
        at: ring.center + ring.center.normalized() * (RaceRing.radius + 1),
        name: last ? 'Meta' : 'Aro $n',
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
    ..baseColorFactor = vm.Vector4(0.4, 0.95, 1, 1)
    ..emissiveFactor = vm.Vector4(0.25, 0.8, 0.9, 1)
    ..roughnessFactor = 0.5;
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

  // ── Terminar ──────────────────────────────────────────────────────

  void _end() {
    _clear();
    hud.value = null;
  }

  void _clear() {
    for (final (a, b) in _rings) {
      game.scene
        ..remove(a)
        ..remove(b);
    }
    _rings.clear();
    for (final n in _featherNodes) {
      game.scene.remove(n);
    }
    _featherNodes.clear();
    _feathers = const [];
    _taken.clear();
    for (final f in _fogs) {
      for (final n in f.nodes) {
        game.scene.remove(n);
      }
    }
    _fogs.clear();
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
