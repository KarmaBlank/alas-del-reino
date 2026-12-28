import 'dart:io';
import 'dart:math' as math;
import 'dart:ui' as ui;

import 'package:flutter/scheduler.dart';
import 'package:flutter_scene/scene.dart'
    show AntiAliasingMode, InstanceRange, Occlusion, SceneDepthReuse;
import 'package:vector_math/vector_math.dart' as vm;

import '../../flight/domain/flight_state.dart';
import '../../player/domain/traveler_body.dart';
import '../../trailer/presentation/trailer_capture.dart';
import '../../weather/domain/rain_shelter.dart';
import '../../weather/presentation/shelter_uniforms.dart';
import '../../world/presentation/world_game.dart';
import '../data/folk_records.dart';
import '../domain/folk_house.dart';
import '../domain/routine.dart';
import '../domain/village.dart';
import 'folk_towns.dart';
import 'village_controller.dart';

/// `--foto-pueblo <carpeta>` (`aldeas_y_liga.md` §16.9): con `--prueba`,
/// busca el pueblo cercano con casas de piezas y saca el pueblo de lejos,
/// la plaza, una puerta abriéndose, el interior en 1.ª y en 3.ª persona
/// (de noche, con el farol) y un aldeano entrando a su casa. Cada vista
/// se anuncia en `estado.txt`; los FPS van a `medidas.txt`.
class PuebloPhoto {
  PuebloPhoto({required this.game, required this.villages});

  /// Carpeta de las fotos (null: apagado). La pone `main.dart`.
  static String? dir;

  final WorldGame game;
  final VillageController villages;

  double _clock = 0, _at = 0;
  int _step = 0;
  bool _hooked = false;
  Village? _village;
  Villager? _walker;
  FolkPlan? _home;
  vm.Vector3? _eye, _look;
  final List<double> _ms = [];
  final List<double> _fps = [];

  /// `ALAS_FOTO_LLUVIA=1` (con `WL_CLIMA=lluvia`, `clima.md` §10.11): al
  /// aire libre, desde adentro de la casa mirando por la puerta, y adentro
  /// en 3.ª persona; de día.
  static final _rain = Platform.environment['ALAS_FOTO_LLUVIA'] == '1';

  static List<String> get _shots => _rain
      ? _rainShots
      : _grand
      ? _grandShots
      : _townShots;

  /// `ALAS_FOTO_CASAS=1` (§17.6): las casas con carácter de un pueblo, por
  /// fuera y por dentro.
  static final _grand = Platform.environment['ALAS_FOTO_CASAS'] == '1';
  static const _grandShots = [
    'pueblo_lejos',
    'plaza',
    'fuera_posada',
    'dentro_posada',
    'fuera_herreria',
    'dentro_herreria',
    'fuera_casa_sabio',
    'dentro_casa_sabio',
    'fuera_casa_granja',
    'dentro_casa_granja',
  ];

  static const _rainShots = [
    'lluvia_aire_libre',
    'lluvia_casa_puerta',
    'lluvia_casa_3a',
  ];

  static const _townShots = [
    'pueblo_lejos',
    'plaza',
    'puerta_abriendose',
    'interior_1a_persona',
    'interior_3a_persona',
    'aldeano_entrando',
  ];

  void frame(double dt) {
    _clock += dt;
    if (!_hooked) {
      _hooked = true;
      SchedulerBinding.instance.addTimingsCallback(_onTimings);
    }
    final eye = _eye, look = _look;
    if (eye != null && look != null) {
      game.followOverride(eye, (look - eye)..normalize(), 1);
    }
    if (_step >= 99) return;
    final t = _clock - _at;
    switch (_step) {
      case 0:
        final rider = game.localState.rider;
        if (_clock < 18 ||
            game.localState.mounted ||
            rider.mode != MotionMode.grounded ||
            villages.world == null) {
          return;
        }
        if (!_pick()) return _finish();
        _next();
      case 1:
        // Que carguen las casas, la gente y la escenografía alrededor.
        if (t < 16) return;
        _next();
      default:
        if (_ab) return _compare();
        final shot = _step - 2;
        if (shot >= _shots.length) return _finish();
        final name = _shots[shot];
        if (t < 0.05) _setup(name);
        final wait = switch (name) {
          'puerta_abriendose' => 2.4,
          'aldeano_entrando' => 4.0,
          'pueblo_lejos' => 4.0,
          _ => 3.0,
        };
        if (t > 0.3) _fps.add(game.fps.value);
        if (t > wait) _say(name);
        if (t > wait + 1.6) _next();
    }
  }

  // ── `ALAS_ALDEA_AB=1` (`rendimiento.md` §10.8) ──────────────────────
  // La cámara quieta a varias distancias de la plaza; por cuadros se
  // alternan los modos (nada, sin niveles en cero, además la aldea junta)
  // y se saca la misma vista con cada uno. Las guarda en la
  // misma carpeta.
  // Con `ALAS_ALDEA_AB=tapado` (§10.11), a la altura de los ojos, alrededor
  // de la aldea, con y sin lo que tapa el terreno.
  static final _abWhat = Platform.environment['ALAS_ALDEA_AB'];
  static final _ab = _abWhat == '1' || _hiding;
  static final _hiding = _abWhat == 'tapado' || _once;

  /// `una` (§10.10): los mismos lugares, con la profundidad del color.
  static final _once = _abWhat == 'una';
  static final _abAt = _hiding
      ? const [60.0, 100.0, 150.0, 210.0, 280.0, 360.0, 470.0, 600.0]
      : const [12.0, 46.0, 110.0, 180.0, 300.0];
  static final _modes = _once
      ? const ['hoy', 'fxaa', 'una']
      : _hiding
      ? const ['todo', 'tapado', 'tapado']
      : const ['nada', 'niveles', 'junta'];
  int _abFrame = 0;
  final Set<int> _abSaid = {};
  final List<List<double>> _abMs = [[], [], []], _abDraws = [[], [], []];

  void _mode(int k) {
    if (_once) {
      game.scene.antiAliasingMode =
          k > 0 ? AntiAliasingMode.fxaa : AntiAliasingMode.auto;
      SceneDepthReuse.enabled = k > 1;
      if (_abSaid.add(k)) {
        _log('${_modes[k]}: bordes ${game.scene.effectiveAntiAliasingMode.name}');
      }
      return;
    }
    if (_hiding) {
      Occlusion.enabled = k > 0;
      return;
    }
    InstanceRange.enabled = k > 0;
    FolkTowns.joinFar = k > 1;
  }

  void _compare() {
    final k = _step - 2;
    if (k >= _abAt.length) {
      if (!TrailerCapture.idle) return;
      _mode(2);
      return _finish();
    }
    if (_abFrame == 0) {
      final v = _village!;
      final (e1, e2) = v.basis;
      final up = v.direction;
      final center = up * (game.config!.radius + v.ground);
      _eye = center +
          (e1 * 0.8 + e2 * 0.6).normalized() * _abAt[k] +
          up * (4 + _abAt[k] * 0.3);
      _look = center + up * 1.5;
      if (_hiding) {
        final t = k * 0.8;
        final d = ((e1 * math.cos(t) + e2 * math.sin(t)) * _abAt[k] + center)
          ..normalize();
        _eye = d * (game.flightWorld.floorRadius(d) + 1.2);
        _standAt(_eye! - (_look! - _eye!).normalized() * 3);
      }
    }
    final f = _abFrame++ - 200;
    if (f < 0) return;
    // De a 20 cuadros por modo; los 4 primeros no cuentan.
    if (f < 600) {
      final turn = (f ~/ 20) % 3;
      if (f % 20 == 0) _mode(turn);
      if (f % 20 >= 4) {
        _abMs[turn].add(game.lastLaps['render'] ?? 0);
        _abDraws[turn].add(game.lastLaps['#draws'] ?? 0);
      }
      return;
    }
    // Las fotos: sin nada, juntas y sin nada otra vez (lo que cambia solo).
    final g = f - 600;
    final shot = g ~/ 6;
    if (shot < 4) {
      const order = [0, 2, 1, 0];
      if (g % 6 == 0) _mode(order[shot]);
      if (g % 6 == 4) {
        TrailerCapture.grab(
            name: '${_abAt[k].round()}_$shot${_modes[order[shot]]}');
      }
      return;
    }
    double mid(List<double> v) => ([...v]..sort())[v.length ~/ 2];
    _log('${_abAt[k].round()} u · ${[
      for (var m = 0; m < 3; m++)
        '${_modes[m]} ${mid(_abMs[m]).toStringAsFixed(2)} ms '
            '${mid(_abDraws[m]).round()} dibujos',
    ].join(' · ')}');
    for (final l in [..._abMs, ..._abDraws]) {
      l.clear();
    }
    _abFrame = 0;
    _next();
  }

  void _next() {
    _step++;
    _at = _clock;
  }

  FolkBuilt? get _built {
    final v = _village, h = _home;
    if (v == null || h == null) return null;
    for (final b in villages.folk.builtOf(v.id)) {
      if (identical(b.plan, h)) return b;
    }
    return null;
  }

  bool _pick() {
    final world = villages.world!;
    final r = game.config!.radius;
    final me = game.localState.rider.position.normalized();
    double rank(Village v) => switch (v.kind) {
          VillageKind.town => 0,
          VillageKind.metropolis => 1,
          VillageKind.hamlet => 2,
          _ => 3,
        };
    final near = [
      for (final v in world.villages)
        if (v.inhabited &&
            v.plans.where((p) => p.house != null).length >= 4)
          (math.acos(v.direction.dot(me).clamp(-1.0, 1.0)) * r, v),
    ]..sort((a, b) => a.$1.compareTo(b.$1));
    if (_grand) {
      int kinds(Village v) =>
          {for (final p in v.plans) ?p.house?.grand}.length;
      final most = near.fold(0, (n, e) => math.max(n, kinds(e.$2)));
      near.removeWhere((e) => kinds(e.$2) < most);
    }
    final pool = near.take(8).toList()
      ..sort((a, b) => rank(a.$2).compareTo(rank(b.$2)));
    if (pool.isEmpty) {
      _log('No hay un pueblo con casas de piezas cerca.');
      return false;
    }
    final v = _village = pool.first.$2;
    // El aldeano que vive más cerca de la plaza, en una casa de un piso.
    double best = double.infinity;
    for (final p in v.people) {
      if (!p.indoors || p.night) continue;
      for (final plan in v.plans) {
        final hs = plan.house;
        if (hs == null || hs.floors != 1) continue;
        final at = plan.villagePoint(hs.stand);
        if ((at.xy - p.home.xy).length > 0.01) continue;
        final d = plan.u * plan.u + plan.v * plan.v;
        if (d < best) {
          best = d;
          _walker = p;
          _home = plan;
        }
      }
    }
    final h = _home;
    if (h == null) {
      _log('${v.name}: nadie vive en una casa de un piso.');
      return false;
    }
    final houses = v.plans.where((p) => p.house != null).length;
    _log('${v.kindLabel} ${v.name} · $houses casas de piezas · '
        '${v.people.length} personas · casa de ${_walker!.name}: '
        '${h.house!.style.name}, ${h.house!.width} celdas, '
        '${h.pieces.length} piezas');
    game.setHour(15.5);
    _stand(v.at(0, 3.2, r));
    return true;
  }

  /// Pone al viajero de pie en la dirección [dir].
  void _stand(vm.Vector3 dir) {
    final foot = dir * game.flightWorld.floorRadius(dir);
    game.carry(foot + dir * TravelerBody.feetBelowCenter -
        game.localState.rider.position);
  }

  void _setup(String name) {
    final v = _village!, plan = _home!;
    final r = game.config!.radius;
    final b = _built;
    final f = plan.frame(v, r);
    final hs = plan.house!;
    vm.Vector3 world(double x, double z, double h) => f.toWorld(x, z, h);
    if (name.startsWith('fuera_') || name.startsWith('dentro_')) {
      return _grandShot(name, v, r);
    }
    switch (name) {
      case 'lluvia_aire_libre':
        // Afuera, frente a la casa (la lluvia al aire, para comparar).
        // Al salir por la puerta, mirando afuera (el mismo lugar que mira
        // lluvia_casa_puerta).
        final o = hs.outside;
        _standAt(f.toWorld(o.x, o.z - 1.0, o.h));
        _eye = world(o.x, o.z - 1.0, 0.45);
        _look = world(o.x, o.z - 4.5, 0.3);
      case 'lluvia_casa_puerta':
        // Adentro, pasada la puerta, mirando afuera por ella.
        FolkTowns.doorTime = 0.45;
        final t = hs.threshold, o = hs.outside;
        _standAt(f.toWorld(t.x, t.z + 0.55, 0));
        _eye = world(t.x, t.z + 0.75, 0.42);
        _look = world(o.x, o.z - 2.5, 0.3);
      case 'lluvia_casa_3a':
        _eye = _look = null;
        game.followOverride(null, null, 0);
        game.firstPersonView = false;
        final st = hs.stand;
        _standAt(f.toWorld(st.x, st.z - 0.1, 0));
        final rider = game.localState.rider;
        final toDoor = world(hs.threshold.x, hs.threshold.z, 0) -
            world(st.x, st.z, 0);
        if (toDoor.length2 > 1e-6) rider.forward.setFrom(toDoor.normalized());
      case 'pueblo_lejos':
        final (e1, e2) = v.basis;
        final up = v.direction;
        final center = up * (r + v.ground);
        final away = (e1 * 0.8 + e2 * 0.6)..normalize();
        _eye = center + away * 46 + up * 20;
        _look = center + up * 1.5;
      case 'plaza':
        final up = v.direction;
        final (e1, e2) = v.basis;
        final center = up * (r + v.ground);
        _eye = center + (e1 * 0.7 - e2 * 0.7).normalized() * 11 + up * 4.5;
        _look = center + up * 0.4;
      case 'puerta_abriendose':
        FolkTowns.doorTime = 4;
        // El viajero llega a la puerta; la cámara, de frente y a un lado.
        final o = hs.outside, t = hs.threshold;
        _standAt(f.toWorld(o.x, o.z - 0.3, o.h));
        _eye = world(t.x + 1.3, t.z - 2.6, 1.0);
        _look = world(t.x, t.z, 0.4);
      case 'interior_1a_persona':
        FolkTowns.doorTime = 0.45;
        game.setHour(21.8);
        final t = hs.threshold;
        // Adentro, pasada la puerta, a la altura de los ojos.
        // A un lado del dueño (que está en su lugar, junto a la puerta).
        final side = hs.bed.x > t.x ? -0.45 : 0.45;
        final inX = t.x + side, inZ = t.z + 0.3;
        _standAt(f.toWorld(inX, inZ, 0));
        _eye = world(inX, inZ, 0.42);
        _look = world(hs.bed.x, hs.bed.z, hs.bed.h + 0.1);
      case 'interior_3a_persona':
        // Sin la cámara fija: la de siempre, detrás del viajero, que no
        // atraviesa paredes ni techo (§16.4).
        _eye = _look = null;
        game.followOverride(null, null, 0);
        game.firstPersonView = false;
        final st = hs.stand;
        _standAt(f.toWorld(st.x, st.z - 0.1, 0));
        final rider = game.localState.rider;
        final toBed = world(hs.bed.x, hs.bed.z, 0) - world(st.x, st.z, 0);
        if (toBed.length2 > 1e-6) rider.forward.setFrom(toBed.normalized());
      case 'aldeano_entrando':
        // Al anochecer, unos segundos antes de que llegue a la puerta.
        final p = _walker!;
        final leg = p.legs[2];
        final n = leg.length ~/ 3;
        double seg(int i) {
          final du = leg[i * 3 + 3] - leg[i * 3],
              dv = leg[i * 3 + 4] - leg[i * 3 + 1];
          return math.sqrt(du * du + dv * dv);
        }

        final toDoor = Routine.length(leg) - seg(n - 2) - seg(n - 3);
        final pace = Routine.speed * v.scale;
        final sph = VillageController.secondsPerHour;
        final hour = Routine.homeAt + p.shift + (toDoor / pace - 2.5) / sph;
        game.setHour(hour % 24);
        // El viajero, lejos de la puerta (si no, la abre él).
        final o = hs.outside;
        _standAt(f.toWorld(o.x + 4, o.z - 3, o.h));
        _eye = world(o.x + 1.6, o.z - 2.4, 1.1);
        _look = world(hs.threshold.x, hs.threshold.z, 0.35);
    }
    if (b == null && name != 'pueblo_lejos' && name != 'plaza') {
      _log('$name: la casa todavía no se cargó');
    }
  }

  void _grandShot(String name, Village v, double r) {
    final cut = name.indexOf('_');
    final id = name.substring(cut + 1);
    final plan = v.plans.where((p) => p.house?.grand == id).firstOrNull;
    if (plan == null) {
      _log('$name: este pueblo no tiene');
      return;
    }
    FolkTowns.doorTime = 0.45;
    final f = plan.frame(v, r), hs = plan.house!;
    final t = hs.threshold, o = hs.outside;
    if (name.startsWith('fuera')) {
      _standAt(f.toWorld(o.x, o.z - 0.8, o.h));
      final d = hs.halfDepth + 2.7;
      _eye = f.toWorld(-hs.halfWidth * 0.75, -d, 1.9);
      _look = f.toWorld(0, 0, hs.wallTop * 0.42);
    } else {
      _standAt(f.toWorld(t.x, t.z + 0.35, 0));
      _eye = f.toWorld(t.x, t.z + 0.65, 0.45);
      _look = f.toWorld(hs.bed.x, hs.bed.z, 0.32);
    }
  }

  void _standAt(vm.Vector3 p) {
    final d = p.normalized();
    final floor = math.max(p.length, game.flightWorld.floorRadius(d));
    game.carry(d * (floor + TravelerBody.feetBelowCenter) -
        game.localState.rider.position);
  }

  void _say(String name) {
    if (_said == name) return;
    _said = name;
    final ms = [..._ms]..sort();
    final avg = ms.isEmpty ? 0 : ms.reduce((a, b) => a + b) / ms.length;
    final fps = _fps.isEmpty ? 0 : _fps.reduce((a, b) => a + b) / _fps.length;
    _log('$name · ${fps.toStringAsFixed(0)} FPS · raster '
        '${avg.toStringAsFixed(2)} ms (peor '
        '${ms.isEmpty ? 0 : ms.last.toStringAsFixed(1)}) · casas cargadas '
        '${villages.folk.housesLoaded} · mallas ${villages.folk.liveMeshes} · '
        'hora ${game.hour.value.toStringAsFixed(1)} · techos de lluvia '
        '${ShelterUniforms.takeCost()}${_rainLine()}');
    _ms.clear();
    _fps.clear();
    if (_grand) TrailerCapture.grab(name: name);
    _write('estado.txt', name);
  }

  /// La lluvia y el mapa de techos ahora (para las fotos de §10.11).
  String _rainLine() {
    final w = game.weather;
    if (w == null) return '';
    final sh = w.shelterUniforms.shelter;
    final cam = game.cameraPosition;
    final roofs = sh.map.where((v) => v > RainShelter.encode(0)).length;
    return ' · lluvia ${w.now.rain.toStringAsFixed(2)} · techo sobre la '
        'cámara ${w.shelterUniforms.cameraCover.toStringAsFixed(2)} · '
        'columnas con techo $roofs/${sh.map.length} · gota 1 u arriba '
        '${sh.openAt(cam + cam.normalized()).toStringAsFixed(2)}';
  }

  String? _said;

  void _finish() {
    _step = 99;
    _eye = _look = null;
    FolkTowns.doorTime = 0.45;
    game.followOverride(null, null, 0);
    _write('estado.txt', 'fin');
  }

  void _onTimings(List<ui.FrameTiming> list) {
    for (final f in list) {
      _ms.add(f.rasterDuration.inMicroseconds / 1000);
    }
  }

  void _log(String text) => _write('medidas.txt', '$text\n', append: true);

  void _write(String file, String text, {bool append = false}) {
    final d = dir;
    if (d == null) return;
    try {
      Directory(d).createSync(recursive: true);
      File('$d${Platform.pathSeparator}$file').writeAsStringSync(text,
          mode: append ? FileMode.append : FileMode.write);
    } on FileSystemException {
      // Sin carpeta.
    }
  }
}
