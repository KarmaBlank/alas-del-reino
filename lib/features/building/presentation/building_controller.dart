import 'dart:async';
import 'dart:math' as math;

import 'package:flutter/foundation.dart';
import 'package:flutter/services.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../camp/domain/night.dart';
import '../../camp/presentation/camp_controller.dart';
import '../../coop/presentation/coop_controller.dart';
import '../../creatures/data/creature_world_adapter.dart';
import '../../creatures/presentation/creature_controller.dart';
import '../../flight/domain/flight_input.dart';
import '../../interaction/domain/interact_target.dart';
import '../../inventory/domain/inventory.dart';
import '../../inventory/domain/item_catalog.dart';
import '../../loop/data/progress_store.dart';
import '../../loop/domain/shrine_field.dart';
import '../../sky/domain/day_cycle.dart';
import '../../world/presentation/world_game.dart';
import '../data/building_store.dart';
import '../data/piece_records.dart';
import '../domain/base_grid.dart';
import '../domain/build_authority.dart';
import '../domain/build_state.dart';
import '../domain/mount_gear.dart';
import '../domain/pieces.dart';
import '../domain/plants.dart';
import '../domain/stable_help.dart';
import '../domain/travel.dart';
import '../../storage/domain/storage_category.dart';
import '../../storage/presentation/chest_storage.dart';
import 'building_view.dart';
import 'stable_helpers.dart';

/// Qué panel de la fase 9 está abierto.
enum BuildPanel { chest, travel, gear, bags }

/// Una pieza mostrada: su registro, en qué capa y desde cuándo.
class _Shown {
  _Shown(this.base, this.piece, this.born);
  final int base;
  PieceRecord piece;
  final double born;

  /// Animación de entrada (0..1) o de salida (−1: no se va).
  double grow = 1, dying = -1;
  bool shadow = false;
  double plantGrowth = -1;
  bool lit = false;
}

/// La fase 9 en el juego (`construccion.md`): bases, modo construcción con
/// cámara libre, deshacer de la sala, cofres, macetas, establo con
/// compañeras que ayudan, viaje rápido y equipo del ave. Se engancha como
/// la fase 3 (`onBuildFrame`) y usa su inventario.
class BuildingController implements ChestHost {
  BuildingController(this.game, this.coop, this.camp, this.creatures,
      {BuildingStore? store})
      : _store = store ?? BuildingStore() {
    game.onBuildFrame = _frame;
    final previousSpawn = game.spawnSpot;
    game.spawnSpot = () => _travelTo ?? previousSpawn?.call();
    camp.workbenchNear = _workbenchNear;
    // Se incuba junto a una fogata (`criaturas.md` §16.5).
    creatures.campfires = () => [
          for (final p in camp.placed)
            if (p.type == Items.fogata) (p.id, p.position),
        ];
    final previous = coop.onGame;
    coop.onGame = (from, data) {
      if (!_onGame(from, data)) previous?.call(from, data);
    };
    _loadPlayer();
    unawaited(BuildingView.create(game.scene).then((v) {
      if (_disposed) {
        v.dispose();
        return;
      }
      _view = v;
      game.shareSceneryLook(v.material);
      _shownRev = -1;
    }));
  }

  final WorldGame game;
  final CoopController coop;
  final CampController camp;
  final CreatureController creatures;
  final BuildingStore _store;
  static const _cycle = DayCycle();

  // ── Lo que mira la UI ──────────────────────────────────────────────

  /// Modo construcción (B).
  final ValueNotifier<bool> active = ValueNotifier(false);

  /// Sube cuando hay que rearmar la barra o un panel.
  final ValueNotifier<int> revision = ValueNotifier(0);

  /// Aviso de la tecla E (o del modo construcción) abajo.
  final ValueNotifier<String?> hint = ValueNotifier(null);

  /// Panel abierto (cofre, viaje, ave, alforjas).
  final ValueNotifier<BuildPanel?> panel = ValueNotifier(null);

  /// 0..1: negro del viaje rápido.
  final ValueNotifier<double> fade = ValueNotifier(0);

  /// Pieza elegida (índice en [Pieces.all]).
  final ValueNotifier<int> selected = ValueNotifier(0);

  static const pageSize = 9;

  // ── Estado ─────────────────────────────────────────────────────────

  BuildState _state = BuildState();
  late BuildAuthority _authority = _newAuthority();
  int? _seed;
  BuildingView? _view;
  StableWalkers? _walkers;
  bool _disposed = false;
  bool _worldDirty = false, _playerDirty = false;
  double _clock = 0, _worldSaveAt = 0;
  Object? _sessionSeen;
  bool _gotWorld = false;

  final MountGear gear = MountGear();

  /// En qué base está tu establo, por semilla.
  final Map<int, int> _stableBase = {};

  /// Hasta qué hora del mundo ya se contaron las ayudas.
  double _helpedUntil = -1;

  @override
  BuildState get state => _state;
  @override
  Inventory get inventory => camp.inventory;

  String get _me => '${coop.session?.localId ?? 0}';
  bool get _authorityHere => coop.session == null || coop.session!.isHost;
  double get _age => camp.worldAge;

  BuildAuthority _newAuthority() => BuildAuthority(_state, campfireAt: (id) {
        final p = camp.placedById(id);
        return p != null && p.type == Items.fogata ? p.position : null;
      });

  // ── Guardado ───────────────────────────────────────────────────────

  void _loadPlayer() {
    final d = _store.loadPlayer();
    if (d == null) return;
    gear.loadJson(d['equipo']);
    final s = d['establos'];
    if (s is Map) {
      for (final e in s.entries) {
        final k = int.tryParse('${e.key}'), v = e.value;
        if (k != null && v is num) _stableBase[k] = v.toInt();
      }
    }
  }

  void _savePlayer() {
    _playerDirty = false;
    _store.savePlayer({
      'equipo': gear.toJson(),
      'establos': {for (final e in _stableBase.entries) '${e.key}': e.value},
    });
  }

  void _saveWorld() {
    _worldDirty = false;
    final seed = _seed;
    if (seed == null || !_authorityHere) return;
    _store.saveWorld(seed, _state.toJson());
  }

  void _loadPlanet(int seed) {
    if (_seed != null && _worldDirty) _saveWorld();
    _seed = seed;
    _resetState();
    final d = _store.loadWorld(seed);
    if (d != null && coop.session == null) _state.loadJson(d);
    _walkers?.dispose();
    _walkers = StableWalkers(game.scene, FlightCreatureWorld(game.flightWorld));
    _helpedUntil = -1;
  }

  void _resetState() {
    _clearView();
    _state = BuildState();
    _authority = _newAuthority();
    _shownRev = -1;
    revision.value++;
  }

  void dispose() {
    _disposed = true;
    if (_worldDirty) _saveWorld();
    if (_playerDirty) _savePlayer();
    _clearView();
    _view?.dispose();
    _walkers?.dispose();
    game
      ..onBuildFrame = null
      ..followOverride(null, null, 0);
    camp.workbenchNear = null;
    for (final n in [active, revision, hint, panel, fade, selected]) {
      n.dispose();
    }
  }

  // ── El cuadro ──────────────────────────────────────────────────────

  final vm.Vector3 _pos = vm.Vector3.zero();
  vm.Vector3 _up = vm.Vector3(0, 1, 0);
  double _pickT = 0;

  void _frame(double dt) {
    final seed = game.planetSeed;
    if (seed == null) return;
    if (seed != _seed) _loadPlanet(seed);
    _clock += dt;
    _watchSession();
    final rider = game.localState.rider;
    _pos.setFrom(rider.position);
    _up = rider.up;

    _updateFreeCam(dt);
    _pickT -= dt;
    if (_pickT <= 0) {
      _pickT = 1 / 30;
      active.value ? _aimBuild() : _aimUse();
    }
    _updateTravel(dt);
    _updateHelp();
    _syncView(dt);
    _updateGear();
    _walkers?.update(
        dt, creatures.party.stable, _stablePosition(), game.cameraPosition);
    _view?.update(dt, game.cameraPosition);

    if (_worldDirty && _clock - _worldSaveAt > 20) {
      _worldSaveAt = _clock;
      _saveWorld();
    }
    if (_playerDirty) _savePlayer();
  }

  // ── Modo construcción y cámara libre (§5) ─────────────────────────

  double _freeAmount = 0;
  final vm.Vector3 _camEye = vm.Vector3.zero();
  double _camYaw = 0, _camPitch = -0.4;
  int? _activeBase;

  /// Para fundar: la fogata cercana fuera de toda base.
  int? _foundFire;

  BuildBase? get activeBase =>
      _activeBase == null ? null : _state.bases[_activeBase];

  /// B: entra o sale del modo construcción.
  void toggleBuild() {
    if (active.value) {
      active.value = false;
      _ghost = null;
      _view?.showGhost(null, null, false);
      hint.value = null;
      return;
    }
    if (!camp.freeOnFoot || game.localState.mounted) {
      camp.say('Construye a pie');
      return;
    }
    final base = _state.baseAt(_pos, extra: 2);
    _foundFire = null;
    if (base == null) {
      for (final p in camp.placed) {
        if (p.type == Items.fogata &&
            p.position.distanceTo(_pos) < BaseRules.foundReach) {
          _foundFire = p.id;
        }
      }
      if (_foundFire == null) {
        camp.say('Ve junto a una fogata para fundar una base');
        return;
      }
    }
    _activeBase = base?.id;
    // La cámara libre arranca donde está la de seguir, mirando igual.
    _camEye.setFrom(game.cameraPosition);
    final f = _cameraForward();
    final frame = _frameHere();
    final local = vm.Vector3(f.dot(frame.east), f.dot(frame.up), f.dot(frame.north));
    _camYaw = math.atan2(local.z, local.x);
    _camPitch = math.asin(local.y.clamp(-1.0, 1.0)).clamp(-1.4, 1.4);
    active.value = true;
    revision.value++;
  }

  BaseFrame _frameHere() =>
      activeBase?.frame ?? BaseFrame(_pos.clone(), _pos.normalized());

  vm.Vector3 _cameraForward() {
    final m = game.cameraNode.globalTransform;
    return vm.Vector3(m[8], m[9], m[10])..normalize();
  }

  vm.Vector3 get _freeView {
    final f = _frameHere();
    return (f.east * (math.cos(_camYaw) * math.cos(_camPitch)) +
            f.north * (math.sin(_camYaw) * math.cos(_camPitch)) +
            f.up * math.sin(_camPitch))
        .normalized();
  }

  /// Mouse o stick derecho, construyendo.
  void look(double dx, double dy) {
    _camYaw -= dx * 0.0022;
    _camPitch = (_camPitch - dy * 0.0022).clamp(-1.45, 1.45);
  }

  /// Rueda, construyendo: acerca o aleja.
  void wheel(double steps) {
    _camEye.add(_freeView * (-steps * 0.6));
    _clampCam();
  }

  void _updateFreeCam(double dt) {
    final target = active.value ? 1.0 : 0.0;
    _freeAmount = (_freeAmount + (target > _freeAmount ? dt : -dt) / 0.4)
        .clamp(0.0, 1.0);
    if (_freeAmount <= 0) {
      game.followOverride(null, null, 0);
      return;
    }
    if (active.value) {
      final keys = HardwareKeyboard.instance.logicalKeysPressed;
      bool down(LogicalKeyboardKey k) => keys.contains(k);
      final f = _frameHere();
      final view = _freeView;
      final flat = (view - f.up * view.dot(f.up));
      final fwd = flat.length2 > 1e-8 ? flat.normalized() : f.north;
      final right = fwd.cross(f.up)..normalize();
      final move = vm.Vector3.zero();
      if (down(LogicalKeyboardKey.keyW)) move.add(fwd);
      if (down(LogicalKeyboardKey.keyS)) move.sub(fwd);
      if (down(LogicalKeyboardKey.keyD)) move.add(right);
      if (down(LogicalKeyboardKey.keyA)) move.sub(right);
      if (down(LogicalKeyboardKey.keyE)) move.add(f.up);
      if (down(LogicalKeyboardKey.keyQ)) move.sub(f.up);
      final fast = down(LogicalKeyboardKey.shiftLeft) ||
          down(LogicalKeyboardKey.shiftRight);
      if (move.length2 > 0) {
        _camEye.add(move.normalized() * ((fast ? 6.0 : 3.0) * dt));
        _clampCam();
      }
    }
    game.followOverride(_camEye, _freeView, _freeAmount);
  }

  void _clampCam() {
    final f = _frameHere();
    final b = activeBase;
    final reach = (b == null ? 6.0 : _state.radiusOf(b.id)) + 4;
    final l = f.toLocal(_camEye);
    var x = l.x, z = l.z;
    final r = math.sqrt(x * x + z * z);
    if (r > reach) {
      x *= reach / r;
      z *= reach / r;
    }
    var h = l.h.clamp(-20.0, 12.0);
    final p = f.toWorld(x, z, h);
    final d = p.normalized();
    final ground = game.flightWorld.surfaceRadius(d) + 0.2;
    if (p.length < ground) h += ground - p.length;
    _camEye.setFrom(f.toWorld(x, z, h));
  }

  /// Lo que deja el jugador quieto mientras se construye.
  FlightInput filterInput(FlightInput i) =>
      active.value || panel.value != null ? const FlightInput() : i;

  // ── Apuntar y colocar ──────────────────────────────────────────────

  ({String type, vm.Matrix4 m, bool ok, double x, double z, double h,
      double yaw, String? why})? _ghost;
  int? _aimedPiece;
  double _rotate = 0;

  PieceDef get selectedPiece => Pieces.all[selected.value];

  void selectSlot(int i) {
    final page = selected.value ~/ pageSize;
    final k = page * pageSize + i;
    if (k < Pieces.all.length) {
      selected.value = k;
      _rotate = 0;
      revision.value++;
    }
  }

  void nextPage() {
    final pages = (Pieces.all.length / pageSize).ceil();
    final page = (selected.value ~/ pageSize + 1) % pages;
    selected.value = page * pageSize;
    revision.value++;
  }

  void cyclePiece(int dir) {
    final n = Pieces.all.length;
    selected.value = (selected.value + dir + n) % n;
    revision.value++;
  }

  void rotate(int dir) => _rotate += dir * selectedPiece.yawStep;

  /// Rayo desde el centro de la pantalla: la pieza y el punto del suelo.
  ({vm.Vector3? ground, int? piece}) _ray() {
    final eye = game.cameraPosition;
    final dir = _cameraForward();
    // Piezas: caja de cada una en su marco.
    int? hitPiece;
    var best = 30.0;
    final b = activeBase;
    if (b != null) {
      for (final p in _state.piecesOf(b.id)) {
        final t = _rayPiece(b, p, eye, dir);
        if (t != null && t < best) {
          best = t;
          hitPiece = p.id;
        }
      }
    }
    // Suelo: se avanza con pasos según la altura (no lo atraviesa).
    var t = 0.0;
    vm.Vector3? ground;
    for (var k = 0; k < 160 && t < best; k++) {
      final p = eye + dir * t;
      final d = p.normalized();
      final alt = p.length - game.flightWorld.surfaceRadius(d);
      if (alt < 0.01) {
        ground = d * game.flightWorld.surfaceRadius(d);
        break;
      }
      t += (alt * 0.6).clamp(0.02, 1.5);
    }
    if (hitPiece != null && (ground == null || best <= t)) {
      final p = _state.pieces[hitPiece]!;
      return (
        ground: eye + dir * best - dir * 0.01,
        piece: p.id,
      );
    }
    return (ground: ground, piece: null);
  }

  double? _rayPiece(BuildBase b, PieceRecord p, vm.Vector3 eye, vm.Vector3 dir) {
    final m = PieceRecords.matrix(b, p);
    final inv = vm.Matrix4.inverted(m);
    final o = inv.transformed3(eye.clone());
    final d = inv.rotated3(dir.clone());
    final def = p.def;
    final hx = def.snap == Snap.free || def.snap == Snap.vertex
        ? math.max(def.radius, 0.06)
        : BaseRules.cell / 2;
    final hz = def.snap == Snap.edge ? 0.05 : hx;
    final y0 = def.layer == CellLayer.roof ? BaseRules.wallHeight - 0.02 : 0.0;
    final y1 = def.layer == CellLayer.roof
        ? BaseRules.wallHeight + 0.26
        : math.max(def.height, 0.05);
    var t0 = -1e9, t1 = 1e9;
    for (final (oo, dd, lo, hi) in [
      (o.x, d.x, -hx, hx),
      (o.y, d.y, y0, y1),
      (o.z, d.z, -hz, hz),
    ]) {
      if (dd.abs() < 1e-9) {
        if (oo < lo || oo > hi) return null;
        continue;
      }
      var a = (lo - oo) / dd, c = (hi - oo) / dd;
      if (a > c) (a, c) = (c, a);
      t0 = math.max(t0, a);
      t1 = math.min(t1, c);
      if (t0 > t1) return null;
    }
    return t0 > 0 ? t0 : null;
  }

  void _aimBuild() {
    final view = _view;
    if (view == null) return;
    final b = activeBase;
    if (b == null) {
      view.showGhost(null, null, false);
      final fire = _foundFire;
      hint.value = fire != null && camp.placedById(fire) != null
          ? (_state.bases.length >= BaseRules.maxBases
              ? 'Ya hay ${BaseRules.maxBases} bases en este mundo'
              : 'Clic  Fundar una base aquí  ·  B  Salir')
          : 'B  Salir';
      return;
    }
    final hit = _ray();
    _aimedPiece = hit.piece;
    final g = hit.ground;
    if (g == null) {
      _ghost = null;
      view.showGhost(null, null, false);
      hint.value = _aimedPiece != null
          ? 'Clic derecho  Desarmar ${_state.pieces[_aimedPiece]!.def.name.toLowerCase()}'
          : 'Apunta al suelo';
      return;
    }
    final def = selectedPiece;
    final l = b.frame.toLocal(g);
    final s = GridSnap.snap(def, l.x, l.z, _rotate);
    final at = b.frame.toWorld(s.x, s.z);
    final h = _groundH(b, s.x, s.z);
    var why = _state.placementProblem(b.id, def.id, s.x, s.z, s.yaw);
    why ??= _terrainProblem(b, def, s.x, s.z, h);
    var hh = h;
    if (def.layer == CellLayer.roof && def.snap == Snap.cell) hh = _roofH(b, s.x, s.z, h);
    final plan = BuildState.planPayment(
        def.cost, inventory, _state.chestsOf(b.id));
    if (why == null && plan == null) why = 'Te faltan materiales';
    if (at.distanceTo(b.center) > _state.radiusOf(b.id)) why ??= 'Fuera de la base';
    final stack = def.use == PieceUse.chest
        ? _state.chestStackAt(b.id, s.x, s.z)
        : null;
    final gx = stack?.x ?? s.x, gz = stack?.z ?? s.z;
    final gyaw = stack?.yaw ?? s.yaw;
    if (stack != null) hh = stack.h;
    final p = PieceRecord(
        id: 0, base: b.id, type: def.id, x: gx, z: gz, h: hh, yaw: gyaw,
        author: '', born: 0);
    final m = PieceRecords.matrix(b, p);
    _ghost = (type: def.id, m: m, ok: why == null, x: gx, z: gz, h: hh,
        yaw: gyaw, why: why);
    view.showGhost(def.id, m, why == null);
    final undoN = _state.undoTarget() == null ? 0 : _state.undo.length;
    hint.value = '${why ?? 'Clic  Colocar ${def.name.toLowerCase()}'}'
        '${_aimedPiece != null ? '  ·  Clic der.  Desarmar' : ''}'
        '  ·  R  Girar${undoN > 0 ? '  ·  Ctrl+Z  Deshacer' : ''}';
  }

  /// Alto del suelo (sobre el centro de la base) en (x, z).
  double _groundH(BuildBase b, double x, double z) {
    final p = b.frame.toWorld(x, z);
    final d = p.normalized();
    final g = d * game.flightWorld.surfaceRadius(d);
    return b.frame.toLocal(g).h;
  }

  /// Un techo va sobre la pared más alta de su celda.
  double _roofH(BuildBase b, double x, double z, double ground) {
    var h = ground;
    var found = false;
    const c = BaseRules.cell;
    for (final p in _state.piecesOf(b.id)) {
      if (p.def.snap != Snap.edge) continue;
      final dx = (p.x - x).abs(), dz = (p.z - z).abs();
      final onEdge = (dx < 0.01 && (dz - c / 2).abs() < 0.01) ||
          (dz < 0.01 && (dx - c / 2).abs() < 0.01);
      if (!onEdge) continue;
      h = found ? math.max(h, p.h) : p.h;
      found = true;
    }
    return h;
  }

  String? _terrainProblem(BuildBase b, PieceDef def, double x, double z,
      double h) {
    final at = b.frame.toWorld(x, z);
    if (game.flightWorld.isWater(at.normalized())) return 'En el agua no';
    final r = def.snap == Snap.free
        ? math.max(def.radius, 0.05)
        : def.snap == Snap.vertex
            ? def.radius
            : BaseRules.cell / 2;
    var lo = h, hi = h;
    for (final (sx, sz) in [(1, 1), (1, -1), (-1, 1), (-1, -1)]) {
      final gh = _groundH(b, x + sx * r, z + sz * r);
      lo = math.min(lo, gh);
      hi = math.max(hi, gh);
    }
    if ((hi - lo) / (2 * r) > math.tan(BaseRules.maxSlope)) {
      return 'Mucha pendiente';
    }
    return null;
  }

  /// Clic izquierdo construyendo: colocar (o fundar).
  void primary() {
    if (!active.value) return;
    final b = activeBase;
    if (b == null) {
      final fire = _foundFire;
      final p = fire == null ? null : camp.placedById(fire);
      if (p == null) return;
      if (_state.bases.length >= BaseRules.maxBases) {
        camp.say('Ya hay ${BaseRules.maxBases} bases en este mundo');
        return;
      }
      _request({
        'k': 'fundar',
        'f': fire,
        'u': buildVecJson(p.position.normalized()),
      });
      return;
    }
    final g = _ghost;
    if (g == null) return;
    if (!g.ok) {
      camp.say(g.why ?? 'Aquí no se puede');
      return;
    }
    final def = Pieces.of(g.type)!;
    final plan =
        BuildState.planPayment(def.cost, inventory, _state.chestsOf(b.id));
    if (plan == null) {
      camp.say('Te faltan materiales');
      return;
    }
    _request({
      'k': 'construir',
      'b': b.id,
      'o': g.type,
      'x': g.x,
      'z': g.z,
      'h': g.h,
      'g': g.yaw,
      'inv': plan.inv,
      'cofres': {for (final e in plan.chests.entries) '${e.key}': e.value},
    });
  }

  /// Clic derecho construyendo: desarmar lo apuntado.
  void secondary() {
    if (!active.value) return;
    final id = _aimedPiece;
    if (id == null) return;
    final piece = _state.pieces[id];
    final guard = piece == null ? null : _state.dismantleGuard?.call(piece);
    if (guard != null) {
      camp.say(guard);
      return;
    }
    if (!(_state.chests[id]?.isEmpty ?? true)) {
      camp.say('Vacía el cofre primero');
      return;
    }
    if (_state.chestHasAbove(id)) {
      camp.say('Saca primero el cofre de arriba');
      return;
    }
    _request({'k': 'desarmar', 'i': id});
  }

  /// Ctrl + Z: deshace la última acción de la sala que todavía vale.
  void undo() {
    final t = _state.undoTarget();
    if (t == null) {
      camp.say('Nada que deshacer');
      return;
    }
    final e = t.entry;
    final req = <String, Object?>{'k': 'deshacer', 'e': e.id};
    if (!e.placed) {
      final plan = BuildState.planPayment(
          e.piece.def.cost, inventory, _state.chestsOf(e.piece.base));
      if (plan == null) {
        camp.say('Te faltan materiales para deshacer');
        return;
      }
      req['inv'] = plan.inv;
      req['cofres'] = {
        for (final x in plan.chests.entries) '${x.key}': x.value,
      };
    }
    _request(req);
  }

  int get undoCount => _state.undo.length;

  /// Cuántas bases hay fundadas (para la guía, `guia.md`).
  int get baseCount => _state.bases.length;

  // ── Usar piezas a pie (E) ──────────────────────────────────────────

  PieceRecord? _usable;

  void _aimUse() {
    _usable = null;
    if (panel.value != null || !camp.freeOnFoot) {
      if (hint.value != null) hint.value = null;
      return;
    }
    final base = _state.baseAt(_pos);
    String? text;
    if (base != null) {
      var best = 0.6;
      final fwd = game.localState.rider.forward;
      final probe = _pos + fwd * 0.15;
      for (final p in _state.piecesOf(base.id)) {
        final u = p.def.use;
        if (u == PieceUse.none) continue;
        final at = base.frame.toWorld(p.x, p.z, p.h);
        final d = at.distanceTo(probe) - p.def.radius;
        if (d < best) {
          best = d;
          _usable = p;
        }
      }
    }
    final u = _usable;
    if (u != null) {
      // Las acciones con E van en el aviso del objetivo único
      // (`recursos.md` §5.1); aquí quedan solo los avisos sin E.
      final t = _promptFor(u);
      if (t != null && !t.startsWith('E  ')) text = t;
    }
    if (text == null && _canTravelHere() != null) text = 'Y  Viaje rápido';
    // Junto a una fogata y fuera de toda base: cómo fundar (§15).
    if (text == null && base == null && _state.bases.length < BaseRules.maxBases &&
        _state.baseAt(_pos, extra: 2) == null &&
        camp.placed.any((p) =>
            p.type == Items.fogata &&
            p.position.distanceTo(_pos) < BaseRules.foundReach)) {
      text = 'B  Fundar una base aquí';
    }
    if (text == null && _nearBird()) text = 'G  Equipo del ave';
    if (hint.value != text) hint.value = text;
  }

  String? _promptFor(PieceRecord p) {
    switch (p.def.use) {
      case PieceUse.chest:
        return 'E  Abrir cofre  ·  K  Depositar';
      case PieceUse.pot:
        final pot = _state.pots[p.id];
        final def = pot?.def;
        if (pot == null || def == null) {
          return Plants.ofSeed(_handItem ?? '') != null
              ? 'E  Plantar ${Items.of(_handItem!).name.toLowerCase()}'
              : 'Maceta vacía: lleva una semilla en la mano';
        }
        if (pot.ripe(_age)) return 'E  Cosechar ${def.name.toLowerCase()}';
        final pct = (pot.growth(_age) * 100).round();
        return pot.wateredAt(_age)
            ? '${def.name}  $pct %  (regada)'
            : 'E  Regar  ·  ${def.name}  $pct %';
      case PieceUse.stable:
        return _stableBase[_seed] == p.base
            ? 'Establo: tus compañeras viven aquí'
            : 'E  Llevar a tus compañeras aquí';
      case PieceUse.workbench:
        return 'Tab  Fabricar en la mesa de trabajo';
      case PieceUse.kiln:
        return 'Tab  Cocer en el horno (ladrillo, teja, vidrio)';
      case PieceUse.mason:
        return 'Tab  Tallar en la mesa de cantero (sillar)';
      case PieceUse.nest:
        return creatures.incubatorPrompt('nido:${p.id}');
      case PieceUse.altar:
        return onAltar == null
            ? 'Altar de carreras'
            : 'E  Altar de carreras: abrir pistas y correr';
      case PieceUse.lantern:
      case PieceUse.pen: // lo atiende la granja (`granja.md` §6)
      case PieceUse.none:
        return null;
    }
  }

  /// El altar de carreras (`carreras_tierra_agua.md` §5): abre las pistas
  /// cercanas y larga una carrera. Lo engancha la página.
  void Function(vm.Vector3 at)? onAltar;

  String? get _handItem => inventory.slots[camp.selected.value]?.id;

  /// Los muebles con uso que la E puede tomar como objetivo único
  /// (`recursos.md` §5.1): cofre, maceta y establo.
  Iterable<InteractOffer> interactOffers() sync* {
    if (active.value || panel.value != null || !camp.freeOnFoot) return;
    final base = _state.baseAt(_pos, extra: InteractPicker.maxRange);
    if (base == null) return;
    for (final p in _state.piecesOf(base.id)) {
      if (p.def.use == PieceUse.none) continue;
      final label = _promptFor(p);
      if (label == null || !label.startsWith('E  ')) continue;
      final at = base.frame.toWorld(p.x, p.z, p.h);
      final r = p.def.radius;
      yield InteractOffer(
        key: ('pieza', p.id),
        point: at + at.normalized() * (r * 0.6),
        radius: r,
        reach: 0.6,
        label: label,
        name: p.def.name,
        act: () {
          _usable = p;
          return interact();
        },
      );
    }
  }

  /// E a pie: usa la pieza de delante. true si la usó.
  bool interact() {
    if (active.value || panel.value != null) return false;
    final p = _usable;
    if (p == null) return false;
    switch (p.def.use) {
      case PieceUse.chest:
        _chestOpen = p.id;
        storage.opened();
        panel.value = BuildPanel.chest;
        revision.value++;
        return true;
      case PieceUse.pot:
        final pot = _state.pots[p.id];
        if (pot == null) return false;
        if (pot.plant == null) {
          final seed = _handItem;
          if (seed == null || Plants.ofSeed(seed) == null) {
            camp.say('Lleva una semilla en la mano');
            return true;
          }
          _request({'k': 'plantar', 'm': p.id, 'o': seed});
        } else if (pot.ripe(_age)) {
          _request({'k': 'cosechar', 'm': p.id});
        } else if (!pot.wateredAt(_age)) {
          _request({'k': 'regar', 'm': p.id});
        }
        return true;
      case PieceUse.stable:
        final seed = _seed;
        if (seed != null) {
          _stableBase[seed] = p.base;
          _playerDirty = true;
          camp.say('Tus compañeras del establo vivirán aquí');
        }
        return true;
      case PieceUse.nest:
        final b = _state.bases[p.base];
        if (b == null) return false;
        return creatures.incubateAt(
            'nido:${p.id}', b.frame.toWorld(p.x, p.z, p.h) + b.up * 0.15);
      case PieceUse.altar:
        final b = _state.bases[p.base];
        final open = onAltar;
        if (b == null || open == null) return false;
        open(b.frame.toWorld(p.x, p.z, p.h));
        return true;
      default:
        return false;
    }
  }

  // ── Cofres (§21.1 del paraguas) ────────────────────────────────────

  /// El panel de cofres con filtro, orden, pila, nivel y depósito
  /// (`inventario.md`).
  late final ChestStorage storage = ChestStorage(this);

  @override
  vm.Vector3 get playerPos => _pos;

  @override
  int? get openChestId => panel.value == BuildPanel.chest ? _chestOpen : null;

  @override
  set openChestId(int? id) {
    _chestOpen = id;
    revision.value++;
  }

  @override
  void sendRequest(Map<String, Object?> req) => _request(req);

  @override
  void say(String text) => camp.say(text);

  @override
  void sortBag(StorageSort key) => camp.sortBag(key);

  /// K a pie junto a los cofres de la base: depósito rápido
  /// (`inventario.md` §5). false si no hay cofres cerca.
  bool depositNearby() {
    if (active.value || !camp.freeOnFoot) return false;
    if (storage.nearbyChests().isEmpty) return false;
    storage.deposit();
    return true;
  }

  int? _chestOpen;
  final Map<String, int> _pendingDeposit = {};

  Inventory? get openChest => switch (panel.value) {
        BuildPanel.chest => _chestOpen == null ? null : _state.chests[_chestOpen],
        BuildPanel.bags => gear.bags,
        _ => null,
      };

  String get openChestName =>
      panel.value == BuildPanel.bags ? 'Alforjas del ave' : 'Cofre';

  /// Clic en la casilla [i] del cofre o las alforjas: a la mochila.
  @override
  void takeFromChest(int i) {
    final c = openChest;
    final s = c?.slots[i];
    if (c == null || s == null) return;
    if (panel.value == BuildPanel.bags) {
      final left = inventory.add(s.id, s.count);
      c.remove(s.id, s.count - left);
      _playerDirty = true;
      camp.receive(const {});
      revision.value++;
      return;
    }
    final room = inventory.roomFor(s.id);
    final n = math.min(room, s.count);
    if (n <= 0) {
      camp.say('Mochila llena');
      return;
    }
    _request({'k': 'cofre', 'c': _chestOpen, 'o': s.id, 'n': -n});
  }

  /// Clic en la casilla [i] de la mochila: al cofre o a las alforjas.
  @override
  void putInChest(int i) {
    final c = openChest;
    final s = inventory.slots[i];
    if (c == null || s == null) return;
    if (panel.value == BuildPanel.bags) {
      final room = math.min(c.roomFor(s.id), s.count);
      if (room <= 0) return;
      c.add(s.id, room);
      camp.spend({s.id: room});
      _playerDirty = true;
      revision.value++;
      return;
    }
    final pending = _pendingDeposit[s.id] ?? 0;
    final n = math.min(c.roomFor(s.id), inventory.count(s.id) - pending);
    final give = math.min(n, s.count);
    if (give <= 0) return;
    _pendingDeposit[s.id] = pending + give;
    _request({'k': 'cofre', 'c': _chestOpen, 'o': s.id, 'n': give});
  }

  /// «Dejar todo lo que ya hay en el cofre».
  void depositMatching() {
    final c = openChest;
    if (c == null) return;
    final ids = {for (final s in c.slots) if (s != null) s.id};
    for (var i = 0; i < inventory.size; i++) {
      final s = inventory.slots[i];
      if (s != null && ids.contains(s.id) && !s.def.isTool) putInChest(i);
    }
  }

  void closePanel() {
    panel.value = null;
    _chestOpen = null;
    revision.value++;
  }

  // ── Viaje rápido (§7) ──────────────────────────────────────────────

  (vm.Vector3, vm.Vector3)? _travelTo;
  double _travelT = -1;
  TravelSpot? _travelDest;
  ShrineField? _shrines;
  Set<int> _awake = {};
  double _awakeReadAt = -99;

  /// Se puede salir de viaje aquí: la posición del lugar (fogata o
  /// santuario), o null.
  vm.Vector3? _canTravelHere() {
    final sit = camp.sittingAt;
    if (sit != null) return camp.placedById(sit)?.position;
    for (final s in _shrineSpots()) {
      if (s.position.distanceTo(_pos) < TravelRules.shrineReach) {
        return s.position;
      }
    }
    return null;
  }

  List<TravelSpot> _shrineSpots() {
    final seed = _seed;
    if (seed == null) return const [];
    if (_clock - _awakeReadAt > 10) {
      _awakeReadAt = _clock;
      _awake = ProgressStore().load(seed).shrines;
    }
    final field = _shrines ??= ShrineField(
      seed: seed,
      seaRadius: game.flightWorld.seaRadius,
      surfaceRadius: game.flightWorld.surfaceRadius,
      // Los de agua también: se puede viajar a ellos (`coop_loop.md` §4.3).
      seabed: game.flightWorld.floorRadius,
    );
    return [
      for (final id in _awake)
        if (field.at(((id >> 16) & 255) - 128, ((id >> 8) & 255) - 128,
                (id & 255) - 128)
            case final s?)
          TravelSpot('s:$id', 'Santuario', s.position, shrine: true),
    ];
  }

  /// Los destinos desde aquí (para el panel), con su costo.
  List<(TravelSpot, int)> get destinations {
    final from = _canTravelHere();
    if (from == null) return const [];
    final spots = <TravelSpot>[
      for (final p in camp.placed)
        if (p.type == Items.fogata)
          TravelSpot('f:${p.id}', _fireName(p.id, p.position), p.position),
      ..._shrineSpots(),
    ];
    return [
      for (final s in TravelRules.destinations(from, spots))
        (s, TravelRules.cost(from, s.position)),
    ];
  }

  /// Distancia sobre la superficie hasta [spot] (para el panel).
  double distanceTo(TravelSpot spot) =>
      TravelRules.surfaceDistance(_pos, spot.position);

  String _fireName(int id, vm.Vector3 at) {
    for (final b in _state.bases.values) {
      if (b.campfire == id) return b.name;
    }
    final b = _state.baseAt(at);
    return b == null ? 'Fogata' : 'Fogata de ${b.name}';
  }

  /// Y: abre el viaje rápido (en una fogata o un santuario).
  void openTravel() {
    if (panel.value == BuildPanel.travel) {
      closePanel();
      return;
    }
    if (_canTravelHere() == null) {
      camp.say('Siéntate en una fogata o ve a un santuario despierto');
      return;
    }
    panel.value = BuildPanel.travel;
    revision.value++;
  }

  /// Bloquea el viaje (zona de pelea, carrera; fases 6 y 12).
  bool Function()? travelBlocked;

  void travel(TravelSpot to, int cost) {
    if (travelBlocked?.call() ?? false) {
      camp.say('Ahora no se puede viajar');
      return;
    }
    final have = inventory.count(TravelRules.crystal);
    if (have < cost) {
      camp.say('Necesitas $cost ${cost == 1 ? 'cristal' : 'cristales'} de viaje');
      return;
    }
    camp.spend({TravelRules.crystal: cost});
    closePanel();
    _travelDest = to;
    _travelT = 0;
  }

  void _updateTravel(double dt) {
    if (_travelT < 0) return;
    final before = _travelT;
    _travelT += dt;
    // 0,6 s a negro, se aparece, 0,6 s de vuelta.
    if (before < 0.6 && _travelT >= 0.6) {
      final to = _travelDest!;
      final up = to.position.normalized();
      final ref = up.y.abs() < 0.9 ? vm.Vector3(0, 1, 0) : vm.Vector3(1, 0, 0);
      final side = up.cross(ref)..normalize();
      final at = to.position + side * (to.shrine ? 2.5 : 0.45);
      _travelTo = (at, to.position);
      game.respawn();
      _travelTo = null;
    }
    fade.value = _travelT < 0.6
        ? _travelT / 0.6
        : (1 - (_travelT - 0.6) / 0.6).clamp(0.0, 1.0);
    if (_travelT >= 1.2) {
      _travelT = -1;
      fade.value = 0;
      camp.say('Llegaste: ${_travelDest?.name ?? ''}');
    }
  }

  // ── Equipo del ave (§8) ────────────────────────────────────────────

  bool _nearBird() {
    final s = game.localState;
    if (s.mounted) return false;
    return s.bird.body.position.distanceTo(_pos) <
        2 + s.bird.genome.size;
  }

  /// A pie, junto a tu ave (G abre su equipo).
  bool get nearBird => _nearBird();

  /// G: abre el equipo del ave (a pie y cerca de ella).
  void openGear() {
    if (panel.value == BuildPanel.gear || panel.value == BuildPanel.bags) {
      closePanel();
      return;
    }
    if (!_nearBird()) {
      camp.say('Acércate a tu ave');
      return;
    }
    panel.value = BuildPanel.gear;
    revision.value++;
  }

  void openBags() {
    if (!gear.hasBags) return;
    panel.value = BuildPanel.bags;
    revision.value++;
  }

  /// Pone el objeto de la casilla [i] de la mochila.
  void equipFromSlot(int i) {
    final s = inventory.slots[i];
    if (s == null) return;
    final r = gear.equip(s.id);
    if (!r.ok) return;
    camp.spend({s.id: 1});
    final prev = r.previous;
    if (prev != null) camp.receive({prev: 1});
    _playerDirty = true;
    revision.value++;
  }

  void unequip(GearSlot slot) {
    final id = gear.unequip(slot);
    if (id == null) {
      if (slot == GearSlot.bags && gear.hasBags) {
        camp.say('Vacía las alforjas primero');
      }
      return;
    }
    camp.receive({id: 1});
    _playerDirty = true;
    revision.value++;
  }

  static final Map<String, vm.Vector4> _amuletColor = {
    GearItems.amuletoSaciedad: vm.Vector4(0.9, 0.35, 0.4, 1),
    GearItems.amuletoAliento: vm.Vector4(0.45, 0.8, 0.95, 1),
    GearItems.amuletoPlaneo: vm.Vector4(0.6, 0.9, 0.45, 1),
  };

  void _updateGear() {
    final view = _view;
    if (view == null) return;
    final bird = game.viewState.bird;
    final b = bird.body;
    final size = bird.genome.size;
    final up = b.up;
    final fwd = (b.forward - up * b.forward.dot(up));
    if (fwd.length2 < 1e-8) return;
    fwd.normalize();
    final right = fwd.cross(up)..normalize();
    final rot = vm.Quaternion.fromRotation(vm.Matrix3.columns(right, up, fwd));
    final near = b.position.distanceTo(game.cameraPosition) < 60;
    for (final e in view.gear.entries) {
      final worn = gear.worn[e.key];
      final n = e.value;
      n.visible = worn != null && near;
      if (!n.visible) continue;
      final at = switch (e.key) {
        GearSlot.saddle || GearSlot.bags => bird.saddle - up * (0.02 * size),
        GearSlot.amulet => b.position + fwd * (0.35 * size) + up * (0.05 * size),
      };
      n
        ..position = at
        ..rotation = rot
        ..scale = vm.Vector3.all(size);
      if (e.key == GearSlot.amulet && worn != null) {
        view.setAmuletColor(_amuletColor[worn] ?? vm.Vector4(1, 1, 1, 1));
      }
    }
  }

  // ── Establo y ayudas (§9) ──────────────────────────────────────────

  /// La base de tu establo: ahí trabajan tus compañeras también en la
  /// granja (`granja.md` §9).
  BuildBase? get stableBase => _myStableBase;

  /// Deja [items] en el primer cofre de [base] (lo que traen las
  /// ayudantes de la granja; lo que no cabe se queda afuera).
  void helpToChest(int base, Map<String, int> items) {
    if (items.isNotEmpty) _request({'k': 'ayuda', 'b': base, 'o': items});
  }

  BuildBase? get _myStableBase {
    final id = _stableBase[_seed];
    BuildBase? b = id == null ? null : _state.bases[id];
    if (b == null || !_state.hasUse(b.id, PieceUse.stable)) {
      // Por defecto, la del primer establo.
      PieceRecord? first;
      for (final p in _state.pieces.values) {
        if (p.def.use == PieceUse.stable &&
            (first == null || p.id < first.id)) {
          first = p;
        }
      }
      b = first == null ? null : _state.bases[first.base];
    }
    return b;
  }

  vm.Vector3? _stablePosition() {
    final b = _myStableBase;
    if (b == null) return null;
    for (final p in _state.piecesOf(b.id)) {
      if (p.def.use == PieceUse.stable) {
        return b.frame.toWorld(p.x, p.z, p.h);
      }
    }
    return null;
  }

  void _updateHelp() {
    final b = _myStableBase;
    final now = _age;
    if (b == null || creatures.party.stable.isEmpty) {
      _helpedUntil = now;
      return;
    }
    if (_helpedUntil < 0) _helpedUntil = now;
    final trips = StableHelp.tripsBetween(_helpedUntil, now);
    if (trips <= 0) return;
    _helpedUntil = now;
    if (b.center.distanceTo(_pos) > StableHelp.awakeReach) return;
    final items = <String, int>{};
    var water = false;
    for (final c in creatures.party.stable) {
      final jobs = StableHelp.jobsFor(c.species.elements);
      if (jobs.contains(HelpJob.water)) water = true;
      for (var k = 0; k < math.min(trips, 5); k++) {
        final got = StableHelp.trip(
            jobs, mixRoll(c.genome.seed, (now / StableHelp.interval).floor() - k));
        for (final e in got.entries) {
          items[e.key] = (items[e.key] ?? 0) + e.value;
        }
      }
    }
    if (items.isEmpty && !water) return;
    _request({'k': 'ayuda', 'b': b.id, 'o': items, 'regar': water});
  }

  bool _lightHelp(int base) {
    final b = _myStableBase;
    if (b == null || b.id != base) return false;
    for (final c in creatures.party.stable) {
      final jobs = StableHelp.jobsFor(c.species.elements);
      if (jobs.contains(HelpJob.light)) return true;
    }
    return false;
  }

  bool _workbenchNear(vm.Vector3 at) {
    final b = _state.baseAt(at);
    if (b == null) return false;
    for (final p in _state.piecesOf(b.id)) {
      if (p.def.use == PieceUse.workbench &&
          b.frame.toWorld(p.x, p.z, p.h).distanceTo(at) < 2) {
        return true;
      }
    }
    return false;
  }

  // ── Mostrar (§11) ──────────────────────────────────────────────────

  final Map<int, _Shown> _shown = {};
  int _shownRev = -1;
  final Map<int, bool> _baseNear = {};
  double _plantT = 0;
  bool _nightLit = false;

  void _clearView() {
    final v = _view;
    for (final id in _shown.keys) {
      v?.remove(id);
      v?.remove(-id);
    }
    _shown.clear();
    for (final b in _baseNear.keys) {
      game.flightWorld.obstacles.remove(('base', b));
    }
    _baseNear.clear();
  }

  void _syncView(double dt) {
    final v = _view;
    if (v == null) return;
    final cam = game.cameraPosition;
    var changed = _state.revision != _shownRev;

    // Cerca o lejos por base (con margen para no alternar).
    for (final b in _state.bases.values) {
      final d = b.center.distanceTo(cam);
      final was = _baseNear[b.id];
      final near = was == true ? d < 70 : d < 60;
      if (was != near) {
        _baseNear[b.id] = near;
        for (final s in _shown.values) {
          if (s.base == b.id) s.shadow = near;
        }
        changed = true;
      }
    }

    if (changed) {
      _shownRev = _state.revision;
      // Nuevas.
      for (final p in _state.pieces.values) {
        final s = _shown[p.id];
        if (s == null) {
          final fresh = _age - p.born < 2;
          _shown[p.id] = _Shown(p.base, p, v.clock)
            ..grow = fresh ? 0 : 1
            ..shadow = _baseNear[p.base] ?? false;
          if (fresh) {
            final b = _state.bases[p.base];
            if (b != null) {
              v.particles.dust(b.frame.toWorld(p.x, p.z, p.h), b.up);
            }
          }
        }
      }
      // Se van: se achican.
      for (final e in _shown.entries) {
        if (!_state.pieces.containsKey(e.key) && e.value.dying < 0) {
          e.value.dying = 0;
          final b = _state.bases[e.value.base];
          final p = e.value.piece;
          if (b != null) {
            v.particles.dust(b.frame.toWorld(p.x, p.z, p.h), b.up);
          }
        }
      }
      for (final s in _shown.values) {
        _put(v, s);
      }
      // Lo que choca, por base.
      for (final b in _state.bases.values) {
        game.flightWorld.obstacles
            .put(('base', b.id), PieceRecords.solids(b, _state.piecesOf(b.id)));
      }
      for (final id in _baseNear.keys.toList()) {
        if (!_state.bases.containsKey(id)) {
          game.flightWorld.obstacles.remove(('base', id));
          _baseNear.remove(id);
        }
      }
      revision.value++;
    }

    // Animaciones de entrada y salida, pieza por pieza.
    final gone = <int>[];
    for (final e in _shown.entries) {
      final s = e.value;
      if (s.dying >= 0) {
        s.dying += dt / 0.35;
        if (s.dying >= 1) {
          gone.add(e.key);
        } else {
          _put(v, s);
        }
      } else if (s.grow < 1) {
        s.grow = math.min(1, s.grow + dt / 0.4);
        _put(v, s);
      }
    }
    for (final id in gone) {
      _shown.remove(id);
      v.remove(id);
      v.remove(-id);
    }

    // Plantas que crecen y faroles de noche, cada 1 s.
    _plantT -= dt;
    if (_plantT <= 0) {
      _plantT = 1;
      final night = Night.isNight(_cycle, _up, game.worldTime);
      final relight = night != _nightLit;
      _nightLit = night;
      for (final s in _shown.values) {
        if (s.dying >= 0) continue;
        if (s.piece.def.use == PieceUse.pot) {
          final g = _state.pots[s.piece.id]?.growth(_age) ?? -1;
          if ((g - s.plantGrowth).abs() > 0.01) _put(v, s);
        } else if (s.piece.def.use == PieceUse.lantern &&
            (relight || s.lit != (night && _lightHelp(s.base)))) {
          _put(v, s);
        }
      }
    }
  }

  /// Sube la pieza (y su planta) a la capa que toca.
  void _put(BuildingView v, _Shown s) {
    final b = _state.bases[s.base];
    if (b == null) {
      v.remove(s.piece.id);
      v.remove(-s.piece.id);
      return;
    }
    final scale = s.dying >= 0
        ? math.max(0.001, 1 - s.dying)
        : 0.85 + 0.15 * (s.grow * s.grow * (3 - 2 * s.grow));
    final rec = PieceRecords.pieceRecord(b, s.piece, scale: scale);
    if (s.piece.def.use == PieceUse.lantern) {
      s.lit = _nightLit && _lightHelp(s.base);
      final k = _nightLit ? (s.lit ? 1.5 : 1.2) : 1.0;
      rec[20] = k;
      rec[21] = k;
      rec[22] = k;
    }
    v.put(s.piece.id, rec, shadow: s.shadow, born: s.born);
    // La planta de la maceta: la clave negativa.
    final pot = _state.pots[s.piece.id];
    final def = pot?.def;
    if (pot == null || def == null || s.dying >= 0) {
      v.remove(-s.piece.id);
      s.plantGrowth = -1;
      return;
    }
    final g = pot.growth(_age);
    s.plantGrowth = g;
    final recs = PieceRecords.plantRecords(b, s.piece, def, g);
    final all = Float32List(recs.length * recs.first.$2.length);
    for (var i = 0; i < recs.length; i++) {
      all.setAll(i * recs.first.$2.length, recs[i].$2);
    }
    v.putMany(-s.piece.id, all, recs.length, shadow: s.shadow, born: s.born);
  }

  // ── Pedidos y cambios (§12) ────────────────────────────────────────

  void _request(Map<String, Object?> req) {
    final r = {...req, 'j': _me};
    final s = coop.session;
    if (s == null || s.isHost) {
      final changes = _authority.handle(r, _age);
      _applyAll(changes);
      if (s != null && changes.isNotEmpty) {
        s.sendGame({'k': 'f9cambios', 'c': changes});
      }
      if (changes.isEmpty) _refused(r);
    } else {
      s.sendGame({'k': 'f9pedido', 'r': r});
    }
  }

  void _refused(Map<String, Object?> r) {
    if (r['k'] == 'cofre') _pendingDeposit.remove(r['o']);
    switch (r['k']) {
      case 'construir':
        camp.say('No se pudo colocar');
      case 'deshacer':
        camp.say('No se pudo deshacer');
      case 'fundar':
        camp.say('Aquí no se puede fundar una base');
    }
  }

  void _applyAll(List<Map<String, Object?>> changes) {
    for (final c in changes) {
      final s = (c['s'] as num?)?.toInt();
      if (s != null && s <= _state.seq) continue;
      _apply(c);
    }
  }

  void _apply(Map<String, Object?> c) {
    final fx = _state.apply(c, me: _me);
    _worldDirty = true;
    if (c['k'] == 'cofre' && c['j'] == _me) {
      final id = c['o'] as String? ?? '';
      final n = (c['n'] as num?)?.toInt() ?? 0;
      if (n > 0) {
        final left = (_pendingDeposit[id] ?? 0) - n;
        left > 0 ? _pendingDeposit[id] = left : _pendingDeposit.remove(id);
      }
    }
    if (fx.spent.isNotEmpty) camp.spend(fx.spent);
    if (fx.gained.isNotEmpty) camp.receive(fx.gained);
    if (c['j'] == _me) {
      switch (c['k']) {
        case 'fundada':
          _activeBase = (c['b'] as num).toInt();
          _foundFire = null;
          camp.say('Fundaste ${c['nombre']}');
        case 'deshecha':
          break;
      }
    }
    if (c['k'] == 'borrada' && _activeBase == (c['b'] as num?)?.toInt()) {
      _activeBase = null;
      if (active.value) toggleBuild();
    }
    revision.value++;
  }

  void _watchSession() {
    final s = coop.session;
    if (identical(s, _sessionSeen)) return;
    _sessionSeen = s;
    if (s == null) {
      _gotWorld = false;
      return;
    }
    if (!s.isHost) {
      _gotWorld = false;
      s.sendGame({'k': 'f9hola', 'j': '${s.localId}'});
    }
  }

  bool _onGame(int from, Map<String, Object?> d) {
    final k = d['k'];
    if (k is! String || !k.startsWith('f9')) return false;
    final s = coop.session;
    if (s == null) return true;
    switch (k) {
      case 'f9pedido':
        if (!s.isHost) return true;
        final r = (d['r'] as Map?)?.cast<String, Object?>();
        if (r == null) return true;
        final changes = _authority.handle({...r, 'j': '$from'}, _age);
        _applyAll(changes);
        if (changes.isNotEmpty) s.sendGame({'k': 'f9cambios', 'c': changes});
      case 'f9cambios':
        if (s.isHost) return true;
        _applyAll([
          for (final c in (d['c'] as List?) ?? const [])
            (c as Map).cast<String, Object?>(),
        ]);
      case 'f9hola':
        if (!s.isHost) return true;
        s.sendGame({'k': 'f9mundo', 'para': '$from', 'w': _state.toJson()});
      case 'f9mundo':
        if (s.isHost || d['para'] != '${s.localId}' || _gotWorld) return true;
        _gotWorld = true;
        _resetState();
        final w = (d['w'] as Map?)?.cast<String, Object?>();
        if (w != null) _state.loadJson(w);
    }
    return true;
  }
}
