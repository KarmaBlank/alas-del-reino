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

  bool get active => _course != null;

  /// Cuánto se espera entre la orden y la largada (s).
  static const lead = 5.0;

  // ── Empezar ───────────────────────────────────────────────────────

  /// C: arma una carrera aquí (o la abandona si ya hay una).
  void toggle() {
    if (active) {
      _end();
      return;
    }
    final s = coop.session;
    if (s != null && !s.isHost) {
      // El invitado se la pide al anfitrión, que da la largada a todos.
      s.sendGame({'k': 'pide'});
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
    });
    _begin(at, forward, lead);
  }

  void _begin(vm.Vector3 at, vm.Vector3 forward, double delay) {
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
        if (s != null && s.isHost && !active) toggle();
      case 'carrera':
        final pos = _vec(d['pos']), fr = _vec(d['fr']);
        final en = d['en'];
        if (pos == null || fr == null || en is! num) return;
        // La largada llega con medio ping de atraso.
        final late = (s?.pingTo(from) ?? 0) / 2000;
        _begin(pos, fr, en.toDouble() - late);
      case 'aro':
        final o = _others[from];
        final n = d['n'];
        if (o != null && n is num) {
          _others[from] = (name: o.name, next: n.toInt() + 1, time: o.time);
        }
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
    }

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
    hud.value = (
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
          radialSegments: 24,
          tubularSegments: 24,
        ),
        material,
      ),
    )
      ..position = ring.center
      // El toro está en el plano XY (eje Z): el eje va al sentido del aro.
      ..rotation = vm.Quaternion.fromTwoVectors(vm.Vector3(0, 0, 1), ring.normal);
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
