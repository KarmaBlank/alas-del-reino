import 'dart:math' as math;

import 'package:vector_math/vector_math.dart' as vm;
import 'package:vector_math/vector_math_64.dart' as v64;

import '../../audio/domain/sfx_rules.dart';
import '../../audio/presentation/game_sounds.dart';
import '../../building/domain/base_grid.dart';
import '../../building/domain/build_state.dart';
import '../../building/domain/pieces.dart';
import '../../building/presentation/building_controller.dart';
import '../../coop/presentation/coop_controller.dart';
import '../../flight/domain/flight_input.dart';
import '../../flight/domain/flight_state.dart';
import '../../player/domain/traveler_body.dart';
import '../../weather/domain/wind_field.dart';
import '../../world/presentation/world_game.dart';
import '../domain/raft_body.dart';
import '../domain/raft_rules.dart';
import '../domain/raft_wind.dart';
import 'raft_view.dart';

class _Raft {
  _Raft(this.base, this.layout, this.body);
  final BuildBase base;
  RaftLayout layout;
  int rev = -1;
  final RaftBody body;
  Set<(int, int)> logs = {};
  List<PieceRecord> masts = const [];
  PieceRecord? oar;
  bool hoisted = false;
  double open = 0, fill = 0, swing = 0, stroke = 0, wakeAt = 0;

  /// El marco dibujado antes de este cuadro.
  BaseFrame? before;

  /// Lo último que mandó quien la mueve y quién fue.
  Map<String, Object?>? net;
  int? pilot;
  double pilotAt = -99;
}

/// Las balsas del mundo (`balsa_y_viento.md`): las mueve, lleva a quien va
/// encima, y atiende la espadilla y las velas.
class RaftController {
  RaftController(this.game, this.building, this.coop) : _view = RaftView(game.scene) {
    game
      ..onRaftFrame = _frame
      ..helm = _helm;
    building.onOar = take;
    final previous = coop.onGame;
    coop.onGame = (from, d) {
      if (!_onGame(from, d)) previous?.call(from, d);
    };
    live = this;
  }

  static RaftController? live;

  final WorldGame game;
  final BuildingController building;
  final CoopController coop;
  final RaftView _view;
  final Map<int, _Raft> _rafts = {};

  /// Más lejos que esto quedan quietas (§8, u).
  static const reach = 400.0;

  double _clock = 0, _sentAt = 0;
  int? _seed;
  _Raft? _mine;
  double _row = 0, _turn = 0;
  bool _hoistWas = false;
  double _faceLeft = 0;

  /// El soplo de ahora: de dónde, hacia dónde y hasta cuándo (§5).
  vm.Vector3? _blowFrom, _blowTo;
  double _blowLeft = 0;
  static const blowTime = 1.2, blowReach = 14.0, blowCos = 0.8;

  bool get steering => _mine != null;
  Iterable<RaftBody> get bodies => _rafts.values.map((r) => r.body);

  /// Para las fotos y las medidas.
  double lastMs = 0;
  ({double speed, double open, double fill})? get debugMine {
    final r = _under() ?? _rafts.values.firstOrNull;
    return r == null
        ? null
        : (speed: r.body.speed, open: r.open, fill: r.fill);
  }

  // ── Cada cuadro, antes de la física del viajero (§6) ───────────────

  void _frame(double dt) {
    final seed = game.planetSeed;
    if (seed == null) return;
    if (seed != _seed) {
      _seed = seed;
      _rafts.clear();
      _mine = null;
    }
    // Cada planeta trae su mundo.
    game.flightWorld.dryDeck = _onLogs;
    final w = Stopwatch()..start();
    _clock += dt;
    _sync();
    if (_blowLeft > 0) _blowLeft = math.max(0, _blowLeft - dt);
    final me = game.localState.active.position;
    _view.begin();
    for (final r in _rafts.values) {
      if (r.base.center.distanceTo(me) > reach) {
        game.flightWorld.decks.remove(('balsa', r.base.id));
        continue;
      }
      _move(r, dt);
      _draw(r, dt);
    }
    if (_blowLeft > 0) {
      _view.wind(_blowFrom!, _blowTo!, _blowFrom!.normalized(),
          1 - _blowLeft / blowTime);
    }
    _view.end();
    if (_rafts.isNotEmpty) {
      _carryAll();
      game.onDecksMoved?.call(_deckMotion);
      _boardFromWater(dt);
    }
    _keepAtHelm(dt);
    building.helmHint = _hint();
    lastMs = w.elapsedMicroseconds / 1000;
  }

  /// Las balsas de ahora, con su forma al día.
  void _sync() {
    final state = building.state;
    for (final b in state.bases.values) {
      if (!RaftRules.isRaft(b.carrier)) continue;
      final rev = state.pieces.revOf(b.id);
      final had = _rafts[b.id];
      if (had != null && had.rev == rev && identical(had.base, b)) continue;
      final pieces = state.piecesOf(b.id).toList();
      final l = RaftRules.layout(pieces);
      if (l == null) continue;
      _Raft r;
      if (had == null || !identical(had.base, b)) {
        r = _Raft(b, l, _newBody(b.frame));
        _rafts[b.id] = r;
      } else {
        r = had..layout = l;
      }
      // Cambió de forma: sigue donde está, girando sobre su nuevo centro.
      r.body.setFrame(l, _d(b.center), _d(b.up), _d(b.frame.east));
      r
        ..rev = rev
        ..logs = RaftRules.logsOf(pieces)
        ..masts = [
          for (final p in pieces)
            if (p.type == Pieces.mastilVela) p,
        ]
        ..oar = pieces.where((p) => p.id == l.oar).firstOrNull;
    }
    _rafts.removeWhere((id, r) {
      final gone = !identical(state.bases[id], r.base);
      if (gone) {
        game.flightWorld.decks.remove(('balsa', id));
        if (identical(_mine, r)) _mine = null;
      }
      return gone;
    });
    if (_mine case final m? when m.oar == null) release();
  }

  RaftBody _newBody(BaseFrame f) {
    final world = game.flightWorld;
    late final RaftBody b;
    b = RaftBody(
      pivot: _d(f.center),
      bow: _d(f.north),
      water: (d) => world.waterRadius(_s(d), b.time),
      floor: (d) => world.floorRadius(_s(d)),
    );
    return b;
  }

  static v64.Vector3 _d(vm.Vector3 v) => v64.Vector3(v.x, v.y, v.z);
  static vm.Vector3 _s(v64.Vector3 v) => vm.Vector3(v.x, v.y, v.z);

  /// Si esta máquina la mueve: quien lleva la espadilla; si nadie, el
  /// anfitrión (§7).
  bool _drives(_Raft r) {
    final s = coop.session;
    if (s == null || identical(r, _mine)) return true;
    if (r.pilot != null && _clock - r.pilotAt < 1.5) return false;
    return s.isHost;
  }

  void _move(_Raft r, double dt) {
    final f = r.base.frame;
    r.before = BaseFrame.axes(f.center.clone(), f.up.clone(), f.east.clone());
    final wind = _windAt(f.center);
    final mine = identical(r, _mine);
    final blow = _blowOn(r);
    final drives = _drives(r);
    r.body.advance(
      dt,
      r.layout,
      RaftDrive(
        row: mine ? _row : 0,
        turn: mine ? _turn : 0,
        hoisted: r.hoisted,
        wind: math.max(RaftWind.seaBreeze, wind.strength),
        windTo: _d(wind.direction),
        blow: blow,
        blowTo: blow > 0 ? _d(_blowTo!) : null,
      ),
      now: game.flightWorld.time,
    );
    if (!drives && r.net != null) {
      r.body.follow(r.net!, 1 - math.exp(-dt * 6));
    }
    final p = r.body.frame(r.layout);
    building.moveCarrier(r.base.carrier!, _s(p.center), _s(p.up), _s(p.east));
    if (r.body.speed.abs() > 0.05) building.movedCarried();
    game.flightWorld.decks[('balsa', r.base.id)] = (d) => _deckRadius(r, d);

    // La vela se abre y se llena de a poco.
    r.open += ((r.hoisted ? 1 : 0) - r.open).clamp(-dt / 0.9, dt / 0.9);
    final full =
        math.max(math.max(RaftWind.seaBreeze, wind.strength), blow);
    r.fill += (full * r.open - r.fill) * (1 - math.exp(-dt * 3));
    final k = 1 - math.exp(-dt * 8);
    if (mine) {
      r.stroke += dt * (_row == 0 ? 0 : 5.0 * _row.sign);
    }
    final sway = mine
        ? -0.45 * _turn + (_row == 0 ? 0 : 0.35 * math.sin(r.stroke))
        : 0.0;
    r.swing += (sway - r.swing) * k;
    _wake(r);
    _send(r, drives);
  }

  /// La estela sale de la popa, más fuerte cuanto más rápido (`water.md`
  /// §11.2).
  void _wake(_Raft r) {
    final v = r.body.speed.abs();
    if (v < 0.3 || _clock < r.wakeAt) return;
    r.wakeAt = _clock + 0.5 / math.max(1, v);
    final b = r.body;
    final end = b.bow * (b.speed > 0 ? -r.layout.halfLength : r.layout.halfLength);
    final d = _s((b.radial * b.radius + end)..normalize());
    game.flightWorld.waves.ripples
        .touch(d * game.flightWorld.waterRadius(d, b.time),
            0.2 + math.min(0.6, v / 7), splash: v > 4);
  }

  WindSample _windAt(vm.Vector3 p) {
    final w = game.weather;
    if (w == null) return WindSample.calm;
    final fixed = w.windBaseOverride;
    return fixed != null
        ? w.wind
        : WindField.sample(w.field.sample(p, game.worldTime), p, game.worldTime,
            seed: w.seed);
  }

  // ── La cubierta ────────────────────────────────────────────────────

  bool _over(_Raft r, double x, double z) =>
      r.logs.contains(RaftRules.cellOf(x, z));

  double? _deckRadius(_Raft r, vm.Vector3 d) {
    final f = r.base.frame;
    final c = d.dot(f.up);
    if (c < 0.5) return null;
    // Donde el rayo desde el centro cruza la cubierta.
    final t = (f.center.dot(f.up) + _deckTop) / c;
    final l = f.toLocal(d * t);
    return _over(r, l.x, l.z) ? t : null;
  }

  static const _deckTop = 0.03 * BaseRules.scale;

  /// Sobre los troncos manda la cubierta, aunque asome una cresta.
  bool _onLogs(vm.Vector3 d) {
    for (final r in _rafts.values) {
      if (r.base.center.normalized().distanceToSquared(d) > 1e-6) continue;
      if (_deckRadius(r, d) != null) return true;
    }
    return false;
  }

  /// La balsa bajo tus pies (hasta 3 u: también en su techo), o null.
  _Raft? _under([vm.Vector3? at, double above = 3]) {
    final p = at ?? game.localState.active.position;
    for (final r in _rafts.values) {
      final l = (r.before ?? r.base.frame).toLocal(p);
      if (l.h > -0.3 && l.h < above && _over(r, l.x, l.z)) return r;
    }
    return null;
  }

  /// Solo para medir: la primera balsa y quien va encima, a [to].
  void debugMoveTo(vm.Vector3 to) {
    final r = _rafts.values.first, f = r.base.frame;
    final up = to.normalized();
    final east = (f.east - up * f.east.dot(up))..normalize();
    final center = up * f.center.length;
    game.carry(center - f.center);
    r.body.setFrame(r.layout, _d(center), _d(up), _d(east));
  }

  bool get aboard => _under() != null;

  static vm.Vector3 _motion(_Raft r, vm.Vector3 p) {
    final l = r.before!.toLocal(p);
    return r.base.frame.toWorld(l.x, l.z, l.h) - p;
  }

  vm.Vector3? _deckMotion(vm.Vector3 p, double above) {
    final r = _under(p, math.min(above, 6));
    if (r == null || r.before == null) return null;
    final m = _motion(r, p);
    return m.length < 5 ? m : null;
  }

  void _carryAll() {
    final s = game.localState;
    final r = _under();
    if (r != null && r.before != null) {
      final m = _motion(r, s.active.position);
      if (m.length2 > 1e-12 && m.length < 5) game.carry(m);
      // La vista gira con la balsa.
      final f = r.before!, g = r.base.frame;
      final up = g.up;
      final a = math.atan2(f.east.cross(g.east).dot(up), f.east.dot(g.east));
      if (a.abs() > 1e-7 && a.abs() < 0.5) game.turnWithDeck(a);
    }
    if (s.mounted) return;
    final bird = s.bird.body.position;
    if (_deckMotion(bird, 3) case final m?) game.carryBird(m);
    if (_deckMotion(s.bird.anchor, 6) case final m?) game.carryBirdAnchor(m);
  }

  // ── Subir desde el agua ────────────────────────────────────────────

  double _climbT = -1;
  _Raft? _climbing;
  double _climbX = 0, _climbZ = 0, _climbFrom = 0;
  static const climbTime = 0.35, _climbKey = ('balsa', 'subir');

  /// Nadando contra el borde, te trepas (0,35 s).
  void _boardFromWater(double dt) {
    final s = game.localState, rider = s.rider;
    final floors = game.flightWorld.floors;
    if (_climbing case final r?) {
      _climbT += dt;
      final f = r.base.frame;
      final l = f.toLocal(rider.position);
      if (_climbT < climbTime) {
        final k = math.min(1.0, dt / (climbTime - _climbT + dt));
        game.carry(f.east * ((_climbX - l.x) * k) +
            f.north * ((_climbZ - l.z) * k));
      }
      // El suelo sube contigo: del agua a la cubierta, sin saltos.
      final up = math.min(1.0, _climbT / climbTime);
      final ease = up * up * (3 - 2 * up);
      floors[_climbKey] = (d) {
        final deck = _deckRadius(r, d);
        return deck == null ? null : _climbFrom + (deck - _climbFrom) * ease;
      };
      if (_climbT >= climbTime + 0.2) {
        _climbing = null;
        floors.remove(_climbKey);
      }
      return;
    }
    if (s.mounted || !rider.inWater || !game.onOwnFeet) return;
    final walk = game.lastInput.pitch;
    if (walk < 0.3) return;
    final look = game.cameraHeading;
    for (final r in _rafts.values) {
      final f = r.base.frame;
      final l = f.toLocal(rider.position);
      if (l.h.abs() > 0.9) continue;
      // Medio cuerpo adelante, ¿hay troncos?
      final x = l.x + look.dot(f.east) * 0.4, z = l.z + look.dot(f.north) * 0.4;
      if (!_over(r, x, z)) continue;
      _climbing = r;
      _climbT = 0;
      _climbFrom = rider.position.length - TravelerBody.feetBelowCenter;
      _climbX = x;
      _climbZ = z;
      GameSounds.combat(SfxKind.cloth, gain: 0.5);
      return;
    }
  }

  // ── La espadilla (§4) ──────────────────────────────────────────────

  /// E en la espadilla [p].
  bool take(PieceRecord p) {
    final r = _rafts[p.base];
    if (r == null || !identical(_under(), r)) return false;
    if (r.pilot != null && _clock - r.pilotAt < 1.5) {
      building.say('Otro la lleva');
      return true;
    }
    _mine = r;
    _faceLeft = 0.45;
    return true;
  }

  void release() {
    final r = _mine;
    _mine = null;
    _row = _turn = 0;
    if (r != null) {
      coop.session?.sendGame({'k': 'balsa_suelta', 'b': r.base.id});
    }
  }

  /// Con la espadilla en la mano, WASD y Espacio son de la balsa.
  FlightInput _helm(FlightInput input) {
    final r = _mine;
    if (r == null) return input;
    _row = input.pitch.clamp(-1.0, 1.0);
    _turn = input.turn.clamp(-1.0, 1.0);
    if (input.action && !_hoistWas && r.masts.isNotEmpty) hoist(r);
    _hoistWas = input.action;
    return FlightInput(interact: input.interact);
  }

  void hoist([Object? raft]) {
    final r = raft is _Raft ? raft : (_mine ?? _under());
    if (r == null) return;
    r.hoisted = !r.hoisted;
    GameSounds.combat(SfxKind.cloth, gain: 1);
    coop.session?.sendGame({'k': 'balsa_vela', 'b': r.base.id, 'v': r.hoisted});
  }

  /// De pie detrás de la espadilla, del lado de la proa.
  static const _standAhead = 0.27, _standSide = 0.21;

  /// Dónde se agarra la espadilla (mundo); null: no la llevas.
  vm.Vector3? grip() {
    final r = _mine, o = r?.oar;
    if (r == null || o == null) return null;
    final f = r.base.frame, l = r.layout;
    final bow = f.east * l.bowX + f.north * l.bowZ;
    final side = bow.cross(f.up);
    final along = bow * math.cos(r.swing) -
        side * math.sin(r.swing) +
        f.up * RaftView.oarDip;
    return f.toWorld(o.x, o.z, o.h + RaftView.oarPivot) +
        along.normalized() * (RaftView.oarGrip * 0.9) +
        // La mano, por encima del remo y de tu lado.
        f.up * 0.02 +
        f.up.cross(bow) * 0.01;
  }

  /// Hacia ese puño desde tu hombro, para el brazo del cuerpo.
  vm.Vector3? holding() {
    final g = grip();
    if (g == null) return null;
    final me = game.localState.rider.position;
    return (g - me - me.normalized() * 0.16)..normalize();
  }

  void _keepAtHelm(double dt) {
    final r = _mine, oar = r?.oar;
    if (r == null || oar == null) return;
    final s = game.localState;
    if (s.mounted || s.rider.mode == MotionMode.diving || !game.onOwnFeet) {
      return release();
    }
    final l = r.layout, f = r.base.frame;
    // A la derecha del puño (o a la izquierda, si ahí no hay troncos).
    var x = oar.x + l.bowX * _standAhead, z = oar.z + l.bowZ * _standAhead;
    final k = _over(r, x + l.bowZ * _standSide, z - l.bowX * _standSide)
        ? _standSide
        : -_standSide;
    x += l.bowZ * k;
    z -= l.bowX * k;
    // Al tomarla, la vista gira hacia la proa; después miras libre.
    if (_faceLeft > 0) {
      _faceLeft -= dt;
      final bow = f.east * l.bowX + f.north * l.bowZ;
      final h = game.cameraHeading;
      final a = math.atan2(h.cross(bow).dot(f.up), h.dot(bow));
      game.turnWithDeck(a * math.min(1, dt / math.max(dt, _faceLeft)));
    }
    final at = f.toLocal(s.rider.position);
    final dx = x - at.x, dz = z - at.z;
    final far = math.sqrt(dx * dx + dz * dz);
    if (far > 3 || at.h < -0.1) return release();
    // Solo de costado: el alto es de la cubierta. Llega en ~0,2 s y queda.
    final step = math.min(1.0, math.max(dt * 14, dt * 0.6 / math.max(far, 1e-4)));
    game.carry((f.east * dx + f.north * dz) * step);
  }

  String? _hint() {
    final r = _mine;
    if (r == null) return null;
    final sail = r.masts.isEmpty
        ? ''
        : '  ·  Espacio  ${r.hoisted ? 'Recoger' : 'Izar'} la vela';
    return 'W S  Remar  ·  A D  Doblar$sail  ·  E  Soltar';
  }

  // ── El soplo (§5) ──────────────────────────────────────────────────

  void blow(vm.Vector3 from, vm.Vector3 dir, {bool share = true}) {
    _blowFrom = from.clone();
    _blowTo = dir.normalized();
    _blowLeft = blowTime;
    if (share) {
      coop.session?.sendGame({
        'k': 'balsa_soplo',
        'a': [from.x, from.y, from.z],
        'd': [dir.x, dir.y, dir.z],
      });
    }
  }

  /// Lo que corre el agua en [p] por el soplo: lo que flota se va con él.
  vm.Vector3? currentAt(vm.Vector3 p) {
    final k = _blowAt(p);
    if (k <= 0) return null;
    final up = p.normalized();
    final to = _blowTo!;
    return (to - up * to.dot(up)) * (1.6 * k);
  }

  double _blowAt(vm.Vector3 p) {
    final from = _blowFrom;
    if (_blowLeft <= 0 || from == null) return 0;
    final d = p - from;
    final far = d.length;
    if (far > blowReach) return 0;
    if (far > 1.2 && d.dot(_blowTo!) / far < blowCos) return 0;
    return math.min(1, _blowLeft / 0.4) * (1 - 0.5 * far / blowReach);
  }

  double _blowOn(_Raft r) {
    if (_blowLeft <= 0) return 0;
    final f = r.base.frame;
    var most = _blowAt(f.toWorld(r.layout.cx, r.layout.cz, 0.3));
    for (final m in r.masts) {
      most = math.max(most, _blowAt(f.toWorld(m.x, m.z, m.h + 1.2)));
    }
    return most;
  }

  // ── Dibujo ─────────────────────────────────────────────────────────

  void _draw(_Raft r, double dt) {
    final f = r.base.frame, l = r.layout;
    final bow = f.east * l.bowX + f.north * l.bowZ;
    if (r.masts.isNotEmpty) {
      // La verga se orienta sola: a medio camino entre la proa y el viento.
      final w = _blowOn(r) > 0.2 ? _blowTo! : _windAt(f.center).direction;
      var to = (w - f.up * w.dot(f.up));
      to = to.length2 < 1e-9 ? bow.clone() : to.normalized();
      to = to.dot(bow) < -0.75 ? bow : (to + bow * 1.1).normalized();
      final across = f.up.cross(to)..normalize();
      for (final m in r.masts) {
        _view.sail(f.toWorld(m.x, m.z, m.h), across, f.up, to, r.open,
            r.fill, _clock + m.id);
      }
    }
    final o = r.oar;
    if (o != null) {
      _view.oar(f.toWorld(o.x, o.z, o.h + RaftView.oarPivot), -bow,
          bow.cross(f.up), f.up, r.swing);
    }
  }

  // ── Coop (§7) ──────────────────────────────────────────────────────

  void _send(_Raft r, bool drives) {
    final s = coop.session;
    if (s == null || !drives || _clock < _sentAt + 0.125) return;
    if (r.body.speed.abs() < 0.02 &&
        r.body.spin.abs() < 0.005 &&
        !identical(r, _mine)) {
      return;
    }
    // Con varias a la vez, cada una en su turno del mismo cuadro.
    if (identical(r, _rafts.values.last)) _sentAt = _clock;
    s.sendGame({
      'k': 'balsa_va',
      'b': r.base.id,
      'm': identical(r, _mine),
      'e': r.body.toJson(),
      'v': r.hoisted,
      't': r.swing,
    });
  }

  bool _onGame(int from, Map<String, Object?> d) {
    final k = d['k'];
    if (k is! String || !k.startsWith('balsa_')) return false;
    if (k == 'balsa_soplo') {
      final a = d['a'], to = d['d'];
      if (a is List && to is List && a.length == 3 && to.length == 3) {
        vm.Vector3 v(List l) => vm.Vector3((l[0] as num).toDouble(),
            (l[1] as num).toDouble(), (l[2] as num).toDouble());
        blow(v(a), v(to), share: false);
      }
      return true;
    }
    final r = _rafts[d['b']];
    if (r == null) return true;
    switch (k) {
      case 'balsa_va':
        final e = d['e'];
        if (e is! Map || identical(r, _mine)) return true;
        r.net = e.cast<String, Object?>();
        if (d['m'] == true) {
          r
            ..pilot = from
            ..pilotAt = _clock;
        }
        r.hoisted = d['v'] == true;
        r.swing = (d['t'] as num?)?.toDouble() ?? 0;
      case 'balsa_vela':
        r.hoisted = d['v'] == true;
      case 'balsa_suelta':
        if (r.pilot == from) r.pilot = null;
    }
    return true;
  }

  void dispose() {
    if (identical(live, this)) live = null;
    game
      ..onRaftFrame = null
      ..helm = null;
    _view.dispose();
  }
}
