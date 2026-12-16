import 'dart:io';
import 'dart:math' as math;

import 'package:flutter/foundation.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../building/domain/build_state.dart';
import '../../building/presentation/building_controller.dart';
import '../../camp/presentation/camp_controller.dart';
import '../../coop/presentation/coop_controller.dart';
import '../../inventory/domain/inventory.dart';
import '../../inventory/domain/recipes.dart';
import '../../world/presentation/world_game.dart';
import '../../digging/domain/dig_materials.dart';
import '../data/station_store.dart';
import '../domain/fuel.dart';
import '../domain/metal_items.dart';
import '../../inventory/domain/item_catalog.dart';
import '../domain/post_sim.dart';
import '../domain/station_authority.dart';
import '../domain/station_state.dart';
import 'station_view.dart';

/// Las estaciones de crafteo (`estaciones.md`): el panel de cada una, su
/// cola compartida en coop y guardada con el mundo, el viajero que
/// trabaja y lo que se ve (barra, fuego, chispas). Se engancha a la obra
/// (`BuildingController`): E en una estación abre su panel.
class StationController {
  StationController(this.game, this.coop, this.camp, this.building,
      {StationStore? store})
      : _store = store ?? StationStore() {
    building.onStation = _open;
    building.afterFrame.add(_frame);
    final previous = coop.onGame;
    coop.onGame = (from, data) {
      if (!_onGame(from, data)) previous?.call(from, data);
    };
    building.panel.addListener(_panelChanged);
  }

  final WorldGame game;
  final CoopController coop;
  final CampController camp;
  final BuildingController building;
  final StationStore _store;

  /// La estación abierta (su pieza), o null.
  final ValueNotifier<int?> opened = ValueNotifier(null);

  /// Sube cuando cambia algo que muestra el panel.
  final ValueNotifier<int> revision = ValueNotifier(0);

  StationState _state = StationState();
  StationAuthority? _authority;
  BuildState? _buildSeen;
  StationView? _view;
  int? _seed;
  bool _dirty = false, _disposed = false;
  double _clock = 0, _saveAt = 0;
  Object? _sessionSeen;
  bool _gotWorld = false;

  StationState get state => _state;
  BuildState get build => building.state;
  Inventory get inventory => camp.inventory;
  String get me => '${coop.session?.localId ?? 0}';
  bool get _authorityHere => coop.session == null || coop.session!.isHost;

  /// Las recetas conocidas de [s].
  List<Recipe> knownOf(Station s) => [
        for (final r in camp.knownRecipes)
          if (r.station == s) r,
      ];

  // ── Pedidos del panel ──────────────────────────────────────────────

  /// Encarga [n] de [r] en la estación abierta: lo que lleves para el
  /// pedido entero va de adelanto (§4).
  void order(Recipe r, int n) {
    final id = opened.value;
    if (id == null) return;
    final inv = <String, int>{};
    for (final e in r.ingredients.entries) {
      final give = inventory.count(e.key).clamp(0, e.value * n);
      if (give > 0) inv[e.key] = give;
    }
    // El combustible que lleves (`Fuel`): el anfitrión toma lo justo.
    final fuel = Fuel.advance(r, n, {
      for (final f in Fuel.values.keys) f: inventory.count(f),
    });
    for (final e in fuel.entries) {
      inv[e.key] = (inv[e.key] ?? 0) + e.value;
    }
    _request({'k': 'est_pedir', 'i': id, 'r': r.id, 'n': n, 'inv': inv});
  }

  /// Un pedido permanente de [r] en la estación abierta: mantener
  /// [keep] en los cofres de la base (`granja.md` §9.7).
  void keep(Recipe r, [int keep = StationRules.defaultKeep]) {
    final id = opened.value;
    if (id == null) return;
    _request({'k': 'est_pedir', 'i': id, 'r': r.id, 'n': 1, 'm': keep});
  }

  /// Un pedido de las ayudantes de la granja (`est_atender`, `granja.md`
  /// §9.7): pasa por el anfitrión como los demás.
  void requestFromHelper(Map<String, Object?> req) => _request(req);

  /// La estación terminó una unidad y la dejó en un cofre (o null): la
  /// ayudante que la atendía lleva el bulto (`granja.md` §9.7).
  void Function(int station, int? chest)? onDone;

  void cancel(int order) {
    final id = opened.value;
    if (id != null) _request({'k': 'est_cancelar', 'i': id, 'o': order});
  }

  void collect() {
    final id = opened.value;
    if (id != null) _request({'k': 'est_recoger', 'i': id});
  }

  void close() {
    if (building.panel.value == BuildPanel.station) building.closePanel();
  }

  /// Faltan materiales para [o] (con su adelanto y los cofres).
  bool waiting(StationQueue q, StationOrder o) =>
      q.unit?.order != o.id && _state.lacks(build, q, o);

  /// Cuánto hay de [item] en la mochila y los cofres de la base de la
  /// estación abierta.
  int available(String item) {
    final p = build.pieces[opened.value ?? -1];
    return build.available(item, inventory, p?.base);
  }

  // ── Abrir y cerrar ─────────────────────────────────────────────────

  bool _open(int id) {
    if (StationState.stationOf(build, id) == null) return false;
    opened.value = id;
    building.panel.value = BuildPanel.station;
    revision.value++;
    return true;
  }

  void _panelChanged() {
    if (building.panel.value != BuildPanel.station && opened.value != null) {
      opened.value = null;
    }
  }

  // ── El cuadro ──────────────────────────────────────────────────────

  bool _attending = false;
  int? _attendingAt;
  double _strokeT = 0, _impactT = -1;

  void _frame(double dt) {
    final seed = game.planetSeed;
    if (seed == null || _disposed) return;
    if (seed != _seed) _loadPlanet(seed);
    if (!identical(build, _buildSeen)) {
      _buildSeen = build;
      _authority = StationAuthority(_state, build, host: me);
    }
    _clock += dt;
    _watchSession();
    _view ??= StationView(game.scene);
    // Los picos de cobre y hierro se blanden como el de piedra
    // (`estaciones.md` §2.1, `progresion_y_automatizacion.md` §2.1): la
    // misma herramienta, que registra el picar.
    final pick = camp.swingTools[DigItems.pico];
    if (pick != null) {
      for (final id in const [MetalItems.picoHierro, MetalItems.picoCobre]) {
        camp.swingTools[id] ??= pick;
      }
    }

    final rev = _state.revision;
    if (_authorityHere) {
      final changes = _authority!.tick(dt);
      _applyAll(changes);
      if (changes.isNotEmpty) {
        coop.session?.sendGame({'k': 'estcambios', 'c': changes});
      }
    } else {
      _state.advance(dt);
    }
    if (_state.revision != rev) revision.value++;

    _updateAttend();
    _updateWork(dt);
    _updateLooks(dt);
    if (photoDir != null) photoB2 ? _photoB2(dt) : _photo(dt);

    if (_dirty && _clock - _saveAt > 20) {
      _saveAt = _clock;
      _save();
    }
  }

  /// Atender: con el panel abierto y a su alcance (§4). Se pide una vez
  /// por cambio.
  void _updateAttend() {
    final id = opened.value;
    final pos = game.localState.rider.position;
    final at = id == null ? null : StationState.positionOf(build, id);
    final want = id != null &&
        at != null &&
        at.distanceTo(pos) <= StationRules.reach + 0.8;
    if (want == _attending && (!want || _attendingAt == id)) return;
    if (_attending && _attendingAt != null) {
      _request({'k': 'est_atender', 'i': _attendingAt, 'on': false});
    }
    _attending = want;
    _attendingAt = want ? id : null;
    if (want) _request({'k': 'est_atender', 'i': id, 'on': true});
  }

  /// El viajero trabaja: un golpe cada tanto mientras la unidad avanza
  /// (§3), con chispas o lascas en el instante del golpe.
  void _updateWork(double dt) {
    final id = _attendingAt;
    final q = id == null ? null : _state.queues[id];
    final kind = id == null ? null : StationState.stationOf(build, id);
    if (q == null || kind == null || q.unit == null || q.speed <= 0) {
      _strokeT = 0;
      _impactT = -1;
      return;
    }
    _strokeT -= dt;
    if (_strokeT <= 0 && camp.workStroke()) {
      _strokeT = switch (kind) {
        Station.anvil || Station.mason => 0.9,
        Station.kiln => 2.0,
        _ => 1.4,
      };
      _impactT = 0.28;
    }
    if (_impactT >= 0) {
      _impactT -= dt;
      if (_impactT < 0) _strokeFx(id!, kind);
    }
  }

  void _strokeFx(int id, Station kind) {
    final view = _view;
    final p = build.pieces[id];
    final b = p == null ? null : build.bases[p.base];
    if (view == null || p == null || b == null) return;
    final top = _modelPoint(b, p, 0, p.def.modelHeight, 0);
    switch (kind) {
      case Station.anvil:
        view.anvilSparks(top, b.up);
      case Station.mason:
        view.chips(top, b.up, stone: true);
      case Station.workbench:
        view.chips(top, b.up, stone: false);
      default:
        break;
    }
  }

  /// Un punto del modelo de la pieza [p] (en unidades de modelo, +z al
  /// frente) en el mundo.
  vm.Vector3 _modelPoint(
      BuildBase b, PieceRecord p, double x, double y, double z) {
    final f = b.frame;
    final ax = f.direction(p.yaw);
    final az = ax.cross(f.up)..normalize();
    final k = p.def.scale;
    return f.toWorld(p.x, p.z, p.h) + ax * (x * k) + f.up * (y * k) + az * (z * k);
  }

  /// La barra sobre la estación más cercana con cola, el fuego de los
  /// hornos y la luz de su boca (§3).
  void _updateLooks(double dt) {
    final view = _view;
    if (view == null) return;
    final cam = game.cameraPosition;
    vm.Vector3? barAt;
    vm.Vector3 barUp = vm.Vector3(0, 1, 0);
    var barH = 0.0, barP = 0.0, best = StationRules.barReach;
    _kilnLights.clear();
    for (final q in _state.queues.values) {
      final p = build.pieces[q.id];
      final b = p == null ? null : build.bases[p.base];
      if (p == null || b == null) continue;
      final at = b.frame.toWorld(p.x, p.z, p.h);
      final d = at.distanceTo(cam);
      final working = q.unit != null && q.speed > 0;
      if (!q.idle && d < best) {
        best = d;
        barAt = at;
        barUp = b.up;
        barH = p.def.height;
        barP = q.unit?.progress ?? 0;
      }
      if (StationRules.ofPiece(p.type) == Station.kiln && d < 25) {
        final rate = working ? 1.0 : (q.idle ? 0.0 : 0.25);
        if (rate > 0) {
          final mouth = _modelPoint(b, p, 0, 0.11, 0.11);
          view.kilnFire(mouth, _modelPoint(b, p, 0, 0.31, 0), b.up, rate, dt);
          _kilnLights.add((q.id, mouth, rate));
        }
      }
    }
    view.bar(barAt, barUp, barH, barP, cam);
    view.update(dt, cam);
  }

  final List<(int, vm.Vector3, double)> _kilnLights = [];

  /// Para la luz local del horno encendido (la engancha la página a
  /// `camp.lightHooks`).
  List<(int, vm.Vector3, double)> get kilnLights => _kilnLights;

  // ── Pedidos y cambios (§5) ─────────────────────────────────────────

  void _request(Map<String, Object?> req) {
    final r = {...req, 'j': me};
    final s = coop.session;
    if (s == null || s.isHost) {
      final a = _authority;
      if (a == null) return;
      final changes = a.handle(r);
      _applyAll(changes);
      if (s != null && changes.isNotEmpty) {
        s.sendGame({'k': 'estcambios', 'c': changes});
      }
      if (changes.isEmpty && r['k'] == 'est_pedir') {
        camp.say('La cola está llena');
      }
    } else {
      s.sendGame({'k': 'estpedido', 'r': r});
    }
  }

  /// Cuenta lo que hizo la base dormida [base] en [seconds] con [crew]
  /// (`progresion_y_automatizacion.md` §4.4). Solo el anfitrión; avisa
  /// lo que salió. Las ayudantes vuelven a elegir después, como siempre.
  /// Devuelve el aviso (null si no hubo nada que avisar).
  String? catchUp(int base, double seconds, Map<int, PostCrew> crew) {
    final a = _authority;
    if (!_authorityHere || a == null || seconds < 1 || crew.isEmpty) {
      return null;
    }
    final all = <Map<String, Object?>>[];
    void run(List<Map<String, Object?>> cs) {
      _applyAll(cs);
      all.addAll(cs);
    }

    void attend(bool on) {
      for (final e in crew.entries) {
        for (final w in e.value.workers) {
          run(a.handle({
            'k': 'est_atender',
            'i': e.key,
            'w': w,
            'on': on,
            if (on && e.value.flames.contains(w)) 'fuego': true,
            'j': me,
          }));
        }
      }
    }

    attend(true);
    PostSim.catchUp(a, base, seconds, apply: (c) => run([c]));
    attend(false);
    final s = coop.session;
    if (s != null && all.isNotEmpty) s.sendGame({'k': 'estcambios', 'c': all});
    final sum = PostSim.summary(all);
    if (sum.made.isEmpty && sum.hauled == 0) return null;
    final parts = [
      for (final e in sum.made.entries) '${Items.of(e.key).name} ×${e.value}',
      if (sum.hauled > 0) 'acarreo ×${sum.hauled}',
    ];
    final notice = 'Mientras no estabas: ${parts.join(', ')}';
    camp.say(notice);
    return notice;
  }

  void _applyAll(List<Map<String, Object?>> changes) {
    for (final c in changes) {
      final fx = _state.apply(c, build, me: me);
      _dirty = true;
      if (fx.spent.isNotEmpty) camp.spend(fx.spent);
      if (fx.gained.isNotEmpty) camp.receive(fx.gained);
      // Los cofres cambiaron: la obra se rearma y se guarda.
      if (c['cofres'] != null ||
          c['c'] != null ||
          c['k'] == 'est_acarreo' ||
          c['k'] == 'est_hacha') {
        building.chestsChanged();
      }
      if (c['k'] == 'est_hecho') {
        onDone?.call((c['i'] as num).toInt(), (c['c'] as num?)?.toInt());
      }
      // El acarreo: quien lo atendía lleva el bulto al cofre de destino.
      if (c['k'] == 'est_acarreo') {
        onDone?.call((c['i'] as num).toInt(), (c['a'] as num?)?.toInt());
      }
    }
    if (changes.isNotEmpty) revision.value++;
  }

  void _watchSession() {
    final s = coop.session;
    if (identical(s, _sessionSeen)) return;
    _sessionSeen = s;
    _attending = false;
    _attendingAt = null;
    if (s == null) {
      _gotWorld = false;
      return;
    }
    if (!s.isHost) {
      _gotWorld = false;
      s.sendGame({'k': 'esthola', 'j': '${s.localId}'});
    }
  }

  bool _onGame(int from, Map<String, Object?> d) {
    final k = d['k'];
    if (k is! String || !k.startsWith('est')) return false;
    final s = coop.session;
    if (s == null) return true;
    switch (k) {
      case 'estpedido':
        if (!s.isHost) return true;
        final r = (d['r'] as Map?)?.cast<String, Object?>();
        final a = _authority;
        if (r == null || a == null) return true;
        final changes = a.handle({...r, 'j': '$from'});
        _applyAll(changes);
        if (changes.isNotEmpty) s.sendGame({'k': 'estcambios', 'c': changes});
      case 'estcambios':
        if (s.isHost) return true;
        _applyAll([
          for (final c in (d['c'] as List?) ?? const [])
            (c as Map).cast<String, Object?>(),
        ]);
      case 'esthola':
        if (!s.isHost) return true;
        s.sendGame({
          'k': 'estmundo',
          'para': '$from',
          'w': _state.toJson(live: true),
        });
      case 'estmundo':
        if (s.isHost || d['para'] != '${s.localId}' || _gotWorld) return true;
        _gotWorld = true;
        final w = (d['w'] as Map?)?.cast<String, Object?>();
        _state = StationState();
        if (w != null) _state.loadJson(w);
        _authority = StationAuthority(_state, build, host: me);
        revision.value++;
    }
    return true;
  }

  // ── Fotos (`--foto-estaciones`, `estaciones.md` §6) ────────────────

  /// Carpeta de las fotos; null: sin recorrido.
  static String? photoDir;

  /// `--b2` (`progresion_y_automatizacion.md` §4.6): en vez del taller,
  /// dos cofres a 5 u. El A, con menas y madera, acarrea al B («Solo
  /// menas»). Vistas: los dos cofres, el panel de A con sus chips, el
  /// panel de B tras la primera vuelta y el aviso de la base dormida
  /// tras una hora (el `catchUp` de verdad).
  static bool photoB2 = false;
  static const _b2Views = [
    'b2_cofres',
    'b2_panel_acarreo',
    'b2_panel_destino',
    'b2_mientras_no_estabas',
  ];

  static const _photoViews = [
    'taller',
    'mesa_trabajo',
    'horno',
    'telar',
    'yunque',
    'mesa_cantero',
    'panel_horno',
  ];

  /// Las piezas del taller de prueba: en fila, de frente al sur.
  static const _photoRow = [
    ('mesa_trabajo', -1.6),
    ('horno', -0.8),
    ('telar', 0.0),
    ('yunque', 0.8),
    ('mesa_cantero', 1.6),
  ];

  double _photoClock = 0, _photoAt = 0, _sparkT = 0;
  int _photoPhase = 0, _photoView = -1;
  bool _photoShot = false, _photoHooked = false;
  int? _photoBase;
  final Map<String, int> _photoIds = {};
  vm.Vector3? _eye, _look;

  void _photoWrite(String name, String text) {
    try {
      File('$photoDir${Platform.pathSeparator}$name').writeAsStringSync(text);
    } catch (_) {}
  }

  void _photo(double dt) {
    _photoClock += dt;
    final rider = game.localState.rider;
    switch (_photoPhase) {
      case 0:
        if (_photoClock < 20 || game.localState.mounted || !rider.isGrounded) {
          return;
        }
        final base = _photoBase = building.placeForPhoto([
          for (final (t, x) in _photoRow) (t, x, 0.0, math.pi),
          ('cofre', 0.0, 0.9, math.pi),
        ]);
        if (base == null) {
          _photoWrite('estado.txt', 'fin');
          _photoPhase = 9;
          return;
        }
        for (final p in build.piecesOf(base)) {
          _photoIds[p.type] = p.id;
        }
        final chest = build.chests[_photoIds['cofre']];
        chest?.add('mena_cobre', 20);
        chest?.add('mena_hierro', 12);
        chest?.add('madera', 20);
        chest?.add('lana', 12);
        chest?.add('palo', 10);
        chest?.add('cuero', 6);
        chest?.add('lingote_hierro', 6);
        chest?.add('piedra', 12);
        chest?.add('cuerda', 8);
        chest?.add('fibra', 8);
        // Que se conozcan las recetas de cada estación.
        camp.receive({
          'mena_cobre': 1,
          'mena_hierro': 1,
          'lana': 1,
          'lingote_hierro': 1,
          'piedra': 1,
          'cuerda': 1,
        });
        for (final (station, recipe, n) in const [
          ('horno', 'lingote_hierro', 5),
          ('horno', 'lingote_cobre', 4),
          ('yunque', 'hacha_hierro', 1),
          ('telar', 'tela', 3),
          ('mesa_trabajo', 'silla_montura', 1),
          ('mesa_cantero', 'sillar', 6),
        ]) {
          _request({'k': 'est_pedir', 'i': _photoIds[station], 'r': recipe,
              'n': n});
        }
        _request({'k': 'est_pedir', 'i': _photoIds['telar'], 'r': 'tela',
            'n': 1, 'm': 20});
        for (final (station, _) in _photoRow) {
          _request({'k': 'est_atender', 'i': _photoIds[station],
              'w': 'c:foto', 'on': true});
        }
        _photoPhase = 1;
        _photoAt = _photoClock;
      case 1:
        if (_photoClock - _photoAt < 3) return;
        _photoPhase = 2;
        _photoNext();
      case 2:
        final t = _photoClock - _photoAt;
        if (!_photoShot && t > 2.5) {
          _photoShot = true;
          _photoWrite('estado.txt', _photoViews[_photoView]);
        } else if (t > 4.5) {
          _photoNext();
        }
    }
    // Chispas y lascas como si alguien golpeara.
    _sparkT -= dt;
    if (_photoPhase >= 1 && _sparkT <= 0) {
      _sparkT = 0.9;
      _strokeFx(_photoIds['yunque'] ?? -1, Station.anvil);
      _strokeFx(_photoIds['mesa_cantero'] ?? -1, Station.mason);
    }
    if (!_photoHooked) {
      // La cámara va al armar el cuadro, después de la del viajero.
      _photoHooked = true;
      final previous = game.onBuildFrame;
      game.onBuildFrame = (dt) {
        previous?.call(dt);
        final eye = _eye, look = _look;
        if (eye != null && look != null) {
          game.followOverride(eye, (look - eye)..normalize(), 1);
        }
      };
    }
  }

  void _photoB2(double dt) {
    _photoClock += dt;
    final rider = game.localState.rider;
    switch (_photoPhase) {
      case 0:
        if (_photoClock < 20 || game.localState.mounted || !rider.isGrounded) {
          return;
        }
        // En 3.ª persona: en 1.ª la cámara de la foto no manda.
        if (game.firstPersonAmount > 0.01) {
          game.zoom(40);
          return;
        }
        final base = _photoBase = building.placeForPhoto([
          ('cofre', -2.5, 0.6, math.pi),
          ('cofre', 2.5, 0.6, math.pi),
        ]);
        if (base == null) {
          _photoWrite('estado.txt', 'fin');
          _photoPhase = 9;
          return;
        }
        final chests = [
          for (final p in build.piecesOf(base))
            if (p.type == 'cofre') p,
        ]..sort((a, b) => a.id.compareTo(b.id));
        if (chests.length < 2) {
          _photoWrite('estado.txt', 'fin');
          _photoPhase = 9;
          return;
        }
        final a = chests[0].id, b = chests[1].id;
        _photoIds['a'] = a;
        _photoIds['b'] = b;
        build.chests[a]
          ?..add('mena_hierro', 60)
          ..add('mena_cobre', 40)
          ..add('madera', 20);
        building.sendRequest({'k': 'cofre_filtro', 'c': b, 'f': 'ores'});
        building.sendRequest({'k': 'cofre_acarreo', 'c': a, 'a': b});
        _request({'k': 'est_atender', 'i': a, 'w': 'c:foto', 'on': true});
        _photoPhase = 1;
        _photoAt = _photoClock;
      case 1:
        if (_photoClock - _photoAt < 2) return;
        _photoPhase = 2;
        _photoNextB2();
      case 2:
        final t = _photoClock - _photoAt;
        final name = _b2Views[_photoView];
        // El destino: después de la primera vuelta (12 s).
        final wait = switch (name) {
          'b2_panel_destino' => 13.0,
          'b2_mientras_no_estabas' => 0.8,
          _ => 2.5,
        };
        if (!_photoShot && t > wait) {
          _photoShot = true;
          _photoWrite('estado.txt', name);
        } else if (t > wait + 2) {
          _photoNextB2();
        }
    }
    if (!_photoHooked) {
      _photoHooked = true;
      final previous = game.onBuildFrame;
      game.onBuildFrame = (dt) {
        previous?.call(dt);
        final eye = _eye, look = _look;
        if (eye != null && look != null) {
          game.followOverride(eye, (look - eye)..normalize(), 1);
        }
      };
    }
  }

  void _photoNextB2() {
    _photoView++;
    _photoAt = _photoClock;
    _photoShot = false;
    final b = build.bases[_photoBase];
    building.closePanel();
    if (_photoView >= _b2Views.length || b == null) {
      _eye = _look = null;
      game.followOverride(null, null, 0);
      _photoWrite('estado.txt', 'fin');
      _photoPhase = 9;
      return;
    }
    final f = b.frame;
    _eye = f.toWorld(0, -3.6, 1.5);
    _look = f.toWorld(0, 0.6, 0.2);
    switch (_b2Views[_photoView]) {
      case 'b2_panel_acarreo':
        building.debugOpenChest(_photoIds['a']!);
      case 'b2_panel_destino':
        building.debugOpenChest(_photoIds['b']!);
      case 'b2_mientras_no_estabas':
        // Lo que dejó de atender al dormirse, una hora después.
        _request({
          'k': 'est_atender',
          'i': _photoIds['a'],
          'w': 'c:foto',
          'on': false,
        });
        final notice = catchUp(_photoBase!, 3600, {
          _photoIds['a']!: (workers: {'c:foto'}, flames: <String>{}),
        });
        final a = build.chests[_photoIds['a']], b = build.chests[_photoIds['b']];
        _photoWrite(
          'medidas.txt',
          'aviso: $notice\nA: ${a?.toJson()}\nB: ${b?.toJson()}\n',
        );
    }
  }

  void _photoNext() {
    _photoView++;
    _photoAt = _photoClock;
    _photoShot = false;
    final b = build.bases[_photoBase];
    if (_photoView >= _photoViews.length || b == null) {
      _eye = _look = null;
      game.followOverride(null, null, 0);
      close();
      _photoWrite('estado.txt', 'fin');
      _photoPhase = 9;
      return;
    }
    final f = b.frame;
    final name = _photoViews[_photoView];
    vm.Vector3 at(double x, double z, double h) => f.toWorld(x, z, h);
    switch (name) {
      case 'taller' || 'panel_horno':
        _eye = at(0, -2.6, 1.2);
        _look = at(0, 0, 0.2);
        if (name == 'panel_horno') _open(_photoIds['horno']!);
      default:
        final x = _photoRow.firstWhere((e) => e.$1 == name).$2;
        _eye = at(x + 0.35, -0.8, 0.55);
        _look = at(x, 0, 0.2);
    }
  }

  // ── Guardado ───────────────────────────────────────────────────────

  void _loadPlanet(int seed) {
    if (_seed != null && _dirty) _save();
    _seed = seed;
    _state = StationState();
    final d = _store.load(seed);
    if (d != null && coop.session == null) _state.loadJson(d);
    _authority = StationAuthority(_state, build, host: me);
    _buildSeen = build;
    revision.value++;
  }

  void _save() {
    _dirty = false;
    final seed = _seed;
    if (seed == null || !_authorityHere) return;
    _store.save(seed, _state.toJson());
  }

  void dispose() {
    _disposed = true;
    if (_dirty) _save();
    building.onStation = null;
    camp.swingTools
      ..remove(MetalItems.picoHierro)
      ..remove(MetalItems.picoCobre);
    building.afterFrame.remove(_frame);
    building.panel.removeListener(_panelChanged);
    _view?.dispose();
    opened.dispose();
    revision.dispose();
  }
}
