import 'dart:io';
import 'dart:math' as math;

import 'package:vector_math/vector_math.dart' as vm;

import '../../building/presentation/building_controller.dart';
import '../../camp/presentation/camp_controller.dart';
import '../../flight/domain/flight_state.dart';
import '../../inventory/domain/item_catalog.dart';
import '../../player/domain/traveler_body.dart';
import '../../stations/presentation/station_controller.dart';
import '../../villages/domain/recruit.dart';
import '../../villages/domain/village.dart';
import '../../villages/presentation/village_controller.dart';
import '../../world/presentation/world_game.dart';
import 'farm_controller.dart';

/// `--prueba-recluta <carpeta>` (`aldeas_y_liga.md` §15.7): con
/// `--prueba`, recorre el reclutamiento de punta a punta en el juego de
/// verdad y anota cada paso en `recluta.txt` (BIEN / FALLA):
///
/// 1. funda una base al pie del viajero con mesa, horno, telar, yunque,
///    cofre con materiales y pedidos, y una huerta arada (sin lecho);
/// 2. va al aldeano reclutable más cercano y abre su panel: tiene que
///    estar «Invitar a vivir en tu base»;
/// 3. prueba lo que falta, en orden: amistad (0 de 60), pago (amistad
///    20), aceptar la misión y, con amistad 60, el lecho de la base;
/// 4. pone un lecho en la base y lo invita por amistad: se muda;
/// 5. vuelve a la base: el aldeano aparece y va a trabajar a su estación
///    o a la huerta.
///
/// Cada vista lista escribe su nombre en `estado.txt` para un script de
/// afuera que saca la captura; al final, «fin».
class RecruitProbe {
  RecruitProbe({
    required this.game,
    required this.villages,
    required this.farm,
    required this.building,
    required this.camp,
    required this.stations,
  });

  /// Carpeta de las fotos y del registro; null: sin prueba.
  static String? dir;

  final WorldGame game;
  final VillageController villages;
  final FarmController farm;
  final BuildingController building;
  final CampController camp;
  final StationController stations;

  double _clock = 0, _at = 0;
  int _step = 0;
  bool _shot = false;
  final List<String> _log = [];
  vm.Vector3? _eye, _look;

  int? _base;
  vm.Vector3? _baseFoot;
  final Map<String, int> _ids = {};
  Village? _village;
  Villager? _person;

  /// Las piezas de la base: estaciones en fila mirando al sur y el cofre.
  static const _row = [
    ('mesa_trabajo', -1.6),
    ('horno', -0.8),
    ('telar', 0.0),
    ('yunque', 0.8),
  ];

  // ── El cuadro (después del de la obra: la cámara es la de la prueba) ─

  void frame(double dt) {
    _clock += dt;
    final eye = _eye, look = _look;
    if (eye != null && look != null) {
      game.followOverride(eye, (look - eye)..normalize(), 1);
    }
    if (_step >= 99) return;
    final t = _clock - _at;
    switch (_step) {
      case 0:
        final rider = game.localState.rider;
        if (_clock < 20 ||
            game.localState.mounted ||
            rider.mode != MotionMode.grounded ||
            villages.world == null) {
          return;
        }
        _foundBase();
      case 1:
        // Que la base, el cofre y la huerta entren al mundo.
        if (t < 3) return;
        _goToVillager();
      case 2:
        // Que cargue la aldea alrededor.
        if (t < 8) return;
        _talk();
        _shoot('recluta_1_aldeano', 3);
      case 3:
        _afterShot(t, () {
          _invite();
          _choose('Por amistad');
          _expect('amistad 0', 'Todavía no te conoce');
          _shoot('recluta_2_falta_amistad', 4);
        });
      case 4:
        _afterShot(t, () {
          villages.progress.addFriend(_person!.id, RecruitRules.listenFrom);
          _talk();
          _invite();
          _choose('Pagar');
          _expect('pago con amistad ${RecruitRules.listenFrom}', null);
          _shoot('recluta_3_pago', 5);
        });
      case 5:
        _afterShot(t, () {
          _choose('Misión');
          _expect('aceptar la misión', 'Aceptaste');
          _shoot('recluta_4_mision', 6);
        });
      case 6:
        _afterShot(t, () {
          villages.progress.addFriend(_person!.id, RecruitRules.friendNeeded);
          _talk();
          _invite();
          _choose('Por amistad');
          _expect('amistad 60 sin lecho', 'Necesita un lecho libre');
          _shoot('recluta_5_falta_lecho', 7);
        });
      case 7:
        _afterShot(t, () {
          // El lecho dentro de la base, a 2 u del centro.
          final b = building.state.bases[_base];
          if (b != null) {
            final at = b.frame.toWorld(1.8, 1.8);
            final d = at.normalized();
            camp.placeForProbe(
                Items.lecho, d * game.flightWorld.surfaceRadius(d));
          }
          _step = 8;
          _at = _clock;
        });
      case 8:
        if (t < 1.5) return;
        _talk();
        _invite();
        _choose('Por amistad');
        final moved = farm.isRecruited(_person!.id);
        _note(moved, 'se muda con amistad 60 y un lecho',
            moved ? 'vive en la base' : 'no se mudó · ${_message()}');
        _shoot('recluta_6_se_muda', 9);
      case 9:
        _afterShot(t, () {
          villages.close();
          _goBack();
        });
      case 10:
        // Llega a la base: se lo ve junto a las estaciones.
        if (t < 6) return;
        _lookAtHand('aldeano_llega');
        _shoot('aldeano_llega', 11);
      case 11:
        // Le da tiempo de ir a su estación o a la huerta y trabajar.
        if (t < 30) {
          if (t > 2) _lookAtHand(null);
          return;
        }
        _lookAtHand('aldeano_trabaja');
        _shoot('aldeano_trabaja', 12);
      case 12:
        _afterShot(t, _finish);
    }
  }

  // ── Pasos ──────────────────────────────────────────────────────────

  void _foundBase() {
    final rider = game.localState.rider;
    final foot = rider.position.normalized();
    _baseFoot = foot * game.flightWorld.floorRadius(foot);
    final base = _base = building.placeForPhoto([
      for (final (type, x) in _row) (type, x, 0.0, math.pi),
      ('cofre', 0.0, 0.9, math.pi),
    ]);
    if (base == null) {
      _note(false, 'fundar la base de prueba', 'no se pudo');
      return _finish();
    }
    for (final p in building.state.piecesOf(base)) {
      _ids[p.type] = p.id;
    }
    final chest = building.state.chests[_ids['cofre']];
    for (final (item, n) in const [
      ('mena_cobre', 20),
      ('mena_hierro', 12),
      ('madera', 30),
      ('lana', 12),
      ('palo', 10),
      ('cuero', 6),
      ('lingote_hierro', 6),
      ('cuerda', 8),
      ('fibra', 12),
    ]) {
      chest?.add(item, n);
    }
    camp.receive({
      'mena_cobre': 1,
      'mena_hierro': 1,
      'lana': 1,
      'lingote_hierro': 1,
      'cuerda': 1,
    });
    for (final (station, recipe, n) in const [
      ('horno', 'lingote_hierro', 6),
      ('yunque', 'hacha_hierro', 2),
      ('telar', 'tela', 4),
      ('mesa_trabajo', 'silla_montura', 2),
    ]) {
      final id = _ids[station];
      if (id == null) continue;
      stations.requestFromHelper(
          {'k': 'est_pedir', 'i': id, 'r': recipe, 'n': n});
    }
    // La huerta: 3 × 3 celdas al norte de las estaciones.
    final b = building.state.bases[base]!;
    final till = farm.probeTill(b.frame.toWorld(0, -3.2), 1.3);
    _note(till.ok > 0, 'base con estaciones, cofre y huerta',
        'base ${b.name.isEmpty ? base : b.name}; ${till.ok} de ${till.total} '
        'celdas aradas${till.why == null ? '' : ' (${till.why})'}');
    _step = 1;
    _at = _clock;
  }

  /// El aldeano reclutable más cercano: de preferencia uno de oficio (no
  /// de huerta), así se lo ve en una estación.
  void _goToVillager() {
    final world = villages.world!;
    final r = game.config!.radius;
    final me = game.localState.rider.position.normalized();
    ({Village v, Villager p, double d})? best, crafty;
    for (final v in world.villages) {
      final d = math.acos(v.direction.dot(me).clamp(-1.0, 1.0)) * r;
      for (final p in v.people) {
        if (!RecruitRules.canRecruit(v, p) || p.night) continue;
        if (best == null || d < best.d) best = (v: v, p: p, d: d);
        final farmer =
            RecruitRules.craft(world, v, p) == RecruitCraft.farmer;
        if (!farmer && (crafty == null || d < crafty.d)) {
          crafty = (v: v, p: p, d: d);
        }
      }
    }
    final pick = (crafty != null && crafty.d < (best?.d ?? 0) + 3000)
        ? crafty
        : best;
    if (pick == null) {
      _note(false, 'buscar un aldeano reclutable', 'no hay ninguno');
      return _finish();
    }
    final v = _village = pick.v, p = _person = pick.p;
    final craft = RecruitRules.craftLabel(RecruitRules.craft(world, v, p));
    _note(true, 'aldeano reclutable',
        '${p.name}, ${RecruitRules.trade(v, p)} de ${v.name} '
        '(${v.kindLabel}) a ${(pick.d / 100).round() * 100} u; oficio: $craft');
    // Junto a su lugar en la plaza, mirándolo.
    final spot = v.at(p.plaza.x + 1.6, p.plaza.y, r);
    final who = v.at(p.plaza.x, p.plaza.y, r);
    final foot = spot * game.flightWorld.floorRadius(spot);
    final face = who * game.flightWorld.floorRadius(who);
    _put(foot);
    final up = foot.normalized();
    final away = (foot - face)..sub(up * (foot - face).dot(up));
    if (away.length2 > 1e-6) away.normalize();
    _eye = foot + away * 2.2 + up * 1.5;
    _look = face + up * 0.6;
    _step = 2;
    _at = _clock;
  }

  void _goBack() {
    final foot = _baseFoot;
    final b = building.state.bases[_base];
    if (foot == null || b == null) return _finish();
    _put(b.frame.toWorld(0, 2.6));
    // La cámara ya en la base: la gente se dibuja cerca de la cámara. En
    // 3.ª persona, sin el hacha de la mano delante.
    _lookAtHand(null);
    game.zoom(1);
    _step = 10;
    _at = _clock;
  }

  /// La cámara a la gente contratada de la base (o a la base si no hay).
  void _lookAtHand(String? note) {
    final b = building.state.bases[_base];
    if (b == null) return;
    final hand = farm.handsShown
        .where((s) => s.h.from == _person?.id)
        .firstOrNull;
    final up = b.frame.up;
    final target = hand?.at ?? b.center;
    final toMe = (b.frame.toWorld(0, 2.6) - target)..sub(up * 0.0);
    toMe.sub(up * toMe.dot(up));
    if (toMe.length2 < 1e-6) toMe.setFrom(b.frame.north);
    toMe.normalize();
    _eye = target + toMe * 2.4 + up * 1.1;
    _look = target + up * 0.35;
    if (note == null) return;
    final h = hand?.h;
    _note(
      hand != null,
      note == 'aldeano_llega' ? 'aparece en la base' : 'trabaja en la base',
      h == null
          ? 'no se ve en la base'
          : '${h.name} (${h.trade.name}) · tarea ${h.task} · a '
              '${hand!.at.distanceTo(b.center).toStringAsFixed(1)} u del '
              'centro${_nearStation(hand.at)}',
    );
  }

  String _nearStation(vm.Vector3 at) {
    final b = building.state.bases[_base];
    if (b == null) return '';
    String? best;
    var d = 1.2;
    for (final e in _ids.entries) {
      final p = building.state.pieces[e.value];
      if (p == null) continue;
      final x = b.frame.toWorld(p.x, p.z).distanceTo(at);
      if (x < d) {
        d = x;
        best = e.key;
      }
    }
    return best == null ? '' : ' · junto a: $best';
  }

  // ── El panel ───────────────────────────────────────────────────────

  void _talk() => villages.talkTo(_village!, _person!);

  void _invite() {
    if (!_choose('Invitar a vivir en tu base')) {
      _note(false, 'opción «Invitar a vivir en tu base»', 'no aparece');
    }
  }

  /// Elige la opción del panel que empieza con [label].
  bool _choose(String label) {
    final opts = villages.panel.value?.options ?? const <String>[];
    final i = opts.indexWhere((o) => o.startsWith(label));
    if (i < 0) return false;
    villages.choose(i);
    return true;
  }

  String _message() => villages.panel.value?.message ?? '(sin mensaje)';

  /// Anota el mensaje del panel; BIEN si dice [want] (o si hay alguno,
  /// sin [want]).
  void _expect(String what, String? want) {
    final m = villages.panel.value?.message;
    final ok = m != null && (want == null || m.contains(want));
    _note(ok, what, m ?? '(sin mensaje)');
  }

  // ── Vistas y registro ──────────────────────────────────────────────

  void _shoot(String name, int next) {
    _write('estado.txt', name);
    _shot = true;
    _step = next;
    _at = _clock;
  }

  /// Después de la foto (1,5 s para que el script la saque), sigue.
  void _afterShot(double t, void Function() then) {
    if (_shot && t < 1.5) return;
    _shot = false;
    then();
  }

  void _finish() {
    _eye = _look = null;
    game.followOverride(null, null, 0);
    final bad = _log.where((l) => l.startsWith('FALLA')).length;
    _log.insert(0, 'Prueba de reclutar: ${_log.length - bad} bien, $bad fallas');
    _write('recluta.txt', '${_log.join('\n')}\n');
    _write('estado.txt', 'fin');
    _step = 99;
  }

  void _note(bool ok, String what, String detail) {
    _log.add('${ok ? 'BIEN ' : 'FALLA'}  $what  ·  $detail');
    _write('recluta.txt', '${_log.join('\n')}\n');
  }

  /// Lleva al viajero a [to] (sus pies).
  void _put(vm.Vector3 to) {
    final want = to + to.normalized() * TravelerBody.feetBelowCenter;
    game.carry(want - game.localState.rider.position);
  }

  void _write(String name, String text) {
    final d = dir;
    if (d == null) return;
    try {
      Directory(d).createSync(recursive: true);
      File('$d${Platform.pathSeparator}$name').writeAsStringSync(text);
    } on FileSystemException {
      // Sin carpeta: no hay registro.
    }
  }
}
