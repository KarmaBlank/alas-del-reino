import 'dart:async';
import 'dart:io';
import 'dart:math' as math;
import 'dart:ui' as ui;

import 'package:flutter/scheduler.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../flight/domain/flight_state.dart';
import '../../flight/presentation/follow_camera.dart';
import '../../player/domain/traveler_body.dart';
import '../../resources/data/scenery_tree_source.dart';
import '../../resources/domain/chop_swing.dart';
import '../../resources/domain/resource_nodes.dart';
import '../../resources/domain/world_authority.dart' show angleAround;
import '../../scenery/data/plant_generator.dart';
import '../../scenery/presentation/scenery_renderer.dart';
import 'camp_controller.dart';

/// `--foto-tala <carpeta>` (`recursos.md` §5.11): con `--prueba`, busca el
/// árbol más grueso cerca del inicio, se para delante con el hacha en
/// 1.ª persona y lo tala de verdad (los mismos clics que el jugador). Las
/// vistas: golpe 2 y golpe 5 (en 1.ª y de cerca a la muesca), el árbol
/// cayendo, y el botín en el suelo. Cada vista se anuncia en `estado.txt`
/// (para la captura de afuera) y los ms de raster van a `medidas.txt`.
class TalaPhoto {
  TalaPhoto._();

  /// Carpeta de las fotos (null: apagado). La pone `main.dart`.
  static String? dir;

  /// Solo árboles de esta especie (`--foto-tala-especie oak`), o todos.
  static PlantKind? kind;

  /// A qué altura sobre la base pegarle (`--foto-tala-altura 0.4`,
  /// `recursos.md` §5.13): mira ahí desde los ojos. Null: la de siempre.
  static double? hitAt;

  /// El código de especie de [ResourceNode.species] (pino 0, el resto su
  /// índice + 1, como en `scenery_tree_source.dart`).
  static int _code(PlantKind k) => k == PlantKind.pine ? 0 : k.index + 1;

  static TalaPhoto? _run;

  /// Arranca el recorrido (con su propio reloj: no engancha otro código).
  static void start() {
    if (dir == null || _run != null) return;
    final run = _run = TalaPhoto._();
    var last = DateTime.now();
    Timer.periodic(const Duration(milliseconds: 16), (t) {
      final now = DateTime.now();
      final dt = now.difference(last).inMicroseconds / 1e6;
      last = now;
      if (!run._tick(dt.clamp(0.0, 0.1))) t.cancel();
    });
  }

  double _clock = 0;
  int _phase = 0;
  double _at = 0;
  ResourceNode? _tree;
  SceneryTreeSource? _source;
  vm.Vector3? _toward;
  double _chopFrom = 0;
  int? _felledId;
  double _felledAt = 0;
  bool _hooked = false;
  bool _burst = false;
  vm.Vector3? _eye, _look;
  List<double>? _ms;

  bool _tick(double dt) {
    final camp = CampController.live;
    if (camp == null) return true;
    final game = camp.game;
    // Recién cuando terminó la carga (con los shaders listos).
    if (!game.loadTimes.containsKey('shaders')) return true;
    _clock += dt;
    if (!_hooked) {
      _hooked = true;
      // Cada tajo que conecta (§5.14): qué, a qué altura y de qué lado.
      CampController.hitLog = _log;
      SchedulerBinding.instance.addTimingsCallback(_onTimings);
      final previous = game.onBuildFrame;
      game.onBuildFrame = (dt) {
        previous?.call(dt);
        if (_eye != null) {
          game.followOverride(_eye, (_look! - _eye!)..normalize(), 1);
        }
      };
    }
    final rider = game.localState.rider;
    switch (_phase) {
      case 0:
        // Que cargue el mundo y aparezcan los árboles.
        // Se elige tras buscar lejos (hasta ~285 u): el más grueso.
        if (_clock < 14 || game.localState.mounted) return true;
        _source ??= SceneryTreeSource(game.flightWorld.sampler);
        ResourceNode? best;
        // Cada vez más lejos (el inicio puede ser un prado sin árboles).
        final reach = math.min(45 + 30 * (_clock - 6), 600.0);
        for (final n in _source!.near(rider.position, reach)) {
          if (n.kind != NodeKind.tree || n.height < 3) continue;
          if (kind != null && n.species != _code(kind!)) continue;
          if (game.flightWorld.isWater(n.base.normalized())) continue;
          final r = n.trunkRadius * n.scale;
          if (best == null || r > best.trunkRadius * best.scale) best = n;
        }
        if (best == null) {
          if (_clock > 40) {
            _write('estado.txt', 'fin');
            _log('No encontré un árbol cerca del inicio.');
            return false;
          }
          return true;
        }
        _tree = best;
        final away = rider.position - best.base;
        final flat = away - best.up * away.dot(best.up);
        _toward = (flat.length2 > 1e-6 ? -flat.normalized() : _anyTangent(best.up));
        _log('Árbol ${best.id} (${kind?.name ?? 'cualquiera'}): '
            '${best.height.toStringAsFixed(1)} u de alto, '
            'tronco ${(best.trunkRadius * best.scale).toStringAsFixed(2)} u.');
        _phase = 1;
        _at = _clock;
      case 1:
        // Parado delante, mirando el tronco, en 1.ª persona, hacha en mano.
        _stand(camp);
        camp.select(0);
        if (game.firstPersonAmount < 0.5 && _clock - _at > 0.3) {
          game.zoom(-40);
        }
        // Tras el salto, que cargue la escenografía de cerca.
        if (_clock - _at > 6 && game.firstPersonAmount > 0.99) {
          _aim(camp);
          _phase = 2;
          _at = _clock;
        }
      case 2:
        // Mira a la altura del tajo (§5.13: ahí nace la muesca).
        if (_clock - _at > 0.6) {
          final t = _tree!;
          final eyeH =
              TravelerBody.feetBelowCenter + TravelerBody.eyeAboveCenter();
          final hitH = hitAt ?? t.hitHeight;
          final d = t.trunkRadius * t.scale + 0.42;
          final want = math.atan2(eyeH - hitH, d);
          game.look(0, (want - game.lookPitch) / FollowCamera.sensitivity);
          _phase = 3;
          _at = _clock;
          _chopFrom = _clock;
        }
      case 3:
        // Golpes encadenados hasta el 2.º: foto.
        camp.use();
        if (_clock - _chopFrom > ChopSwing.duration * 1 + 0.6) {
          _log('Mira a ${(hitAt ?? _tree!.hitHeight).toStringAsFixed(2)} u; '
              'la muesca quedó a '
              '${camp.cutHeightOf(_tree!.id)?.toStringAsFixed(2) ?? '-'} u '
              'sobre la base.');
          _logSide(camp);
          _shot('golpe_2');
          _phase = 4;
          _at = _clock;
        }
      case 4:
        if (_clock - _at > 2.2) {
          _closeUp();
          _phase = 5;
          _at = _clock;
        }
      case 5:
        if (_clock - _at > 1.5 && _clock - _at < 2.5) {
          _shot('golpe_2_muesca');
        }
        // Desde detrás del viajero, para ver de qué lado del tronco
        // quedó (el filo barre de derecha a izquierda: a la derecha).
        if (_clock - _at > 2.5) _overShoulder(camp);
        if (_clock - _at > 3.6) _shot('muesca_desde_viajero');
        if (_clock - _at > 4.5) {
          _eye = _look = null;
          game.followOverride(null, null, 0);
          _phase = 6;
          _at = _clock;
        }
      case 6:
        // Del 3.º al 5.º golpe.
        if (_clock - _at < 1) return true;
        _stand(camp);
        if (_clock - _at < 1.4) return true;
        camp.use();
        if (_clock - _at > 1.4 + ChopSwing.duration * 2 + 0.6) {
          _shot('golpe_5');
          _phase = 7;
          _at = _clock;
        }
      case 7:
        if (_clock - _at > 2.2) {
          _closeUp();
          _phase = 8;
          _at = _clock;
        }
      case 8:
        if (_clock - _at > 1.5) _shot('golpe_5_muesca');
        if (_clock - _at > 3.5) {
          _eye = _look = null;
          game.followOverride(null, null, 0);
          _phase = 9;
          _at = _clock;
        }
      case 9:
        // Hasta que cae.
        if (_clock - _at < 1.4) {
          _stand(camp);
          return true;
        }
        final cuts = SceneryRenderer.current?.cuts;
        if (cuts != null && cuts.hasTop(_tree!.id)) {
          _felledId = _tree!.id;
          _felledAt = _clock;
          _log('Cae partido a '
              '${camp.cutHeightOf(_felledId!)?.toStringAsFixed(2) ?? '-'} u '
              'sobre la base (el tocón y el pie del tronco).');
          _ms = [];
          _sideView();
          _phase = 10;
          return true;
        }
        camp.use();
        if (_clock - _at > 30) {
          _log('No cayó en 30 s.');
          _write('estado.txt', 'fin');
          return false;
        }
      case 10:
        if (_clock - _felledAt > 1.1) {
          _shot('cayendo');
          _phase = 11;
        }
      case 11:
        // El momento en que la copa toca el suelo y estalla (§5.11.1).
        if (!_burst &&
            SceneryRenderer.current?.cuts.crown(_felledId!) == null) {
          _burst = true;
          _shot('suelo');
          _log('La copa estalló a los '
              '${(_clock - _felledAt).toStringAsFixed(2)} s de empezar a caer.');
        }
        if (_clock - _felledAt > 3.2) _shot('cayendo_2');
        if (_clock - _felledAt > 4.5) {
          _logMs('caída');
          _lootView(camp);
          _phase = 12;
          _at = _clock;
        }
      case 12:
        if (_clock - _at > 3.5) {
          _shot('botin');
          _reportLoot(camp);
          _phase = 13;
          _at = _clock;
        }
      case 13:
        if (_clock - _at > 2) {
          _stumpView();
          _phase = 14;
          _at = _clock;
        }
      case 14:
        if (_clock - _at > 2) {
          _shot('tocon');
          _phase = 15;
          _at = _clock;
        }
      case 15:
        if (_clock - _at > 2) {
          _eye = _look = null;
          game.followOverride(null, null, 0);
          _log('Árbol ${_felledId ?? '-'} talado.');
          // El cuerpo contra lo caído (§5.15): el tronco entero.
          if (_startPush(camp, short: false)) {
            _phase = 16;
          } else {
            _write('estado.txt', 'fin');
            return false;
          }
          _at = _clock;
        }
      case 16:
        if (_pushTick(camp, 'contra_tronco')) {
          // Partirlo a hachazos hasta que haya leña: parado una vez a su
          // lado (no cada cuadro: el teletransporte lo dejaba en el aire)
          // y mirando su medio.
          _phase = 17;
          _at = _clock;
          // La pose de ahora: el empujón lo corrió.
          _pushLog = camp.logPoses
                  .where((l) => l.id == _pushLogId)
                  .firstOrNull ??
              _pushLog;
          _standAtLog(camp, _pushLog!, 0.35);
          final eyeH =
              TravelerBody.feetBelowCenter + TravelerBody.eyeAboveCenter();
          final want = math.atan2(
            eyeH - _pushLog!.radius,
            _pushLog!.radius + 0.35,
          );
          game.look(0, (want - game.lookPitch) / FollowCamera.sensitivity);
        }
      case 17:
        final wood = camp.logPoses.where((l) => l.short).toList();
        if (wood.isNotEmpty) {
          if (_startPush(camp, short: true)) {
            _phase = 18;
            _at = _clock;
            return true;
          }
        }
        if (_clock - _at > 60) {
          _log('No salió leña en 60 s.');
          _write('estado.txt', 'fin');
          return false;
        }
        // La vista hacia el tronco (girar el cuerpo no gira la cámara).
        if (_clock - _at < 0.5) {
          final l = _pushLog!;
          _aimAt(camp, l.center - camp.game.localState.rider.position);
        } else {
          camp.use();
        }
        if (!_woodDbg && _clock - _at > 3) {
          _woodDbg = true;
          _log('Partiendo: aviso «${camp.prompt.value ?? '-'}».');
        }
      case 18:
        if (_pushTick(camp, 'contra_lena')) {
          _write('estado.txt', 'fin');
          return false;
        }
    }
    return true;
  }

  // ── El cuerpo contra los troncos (§5.15) ─────────────────────────────

  int? _pushLogId;
  ({
    int id,
    bool short,
    vm.Vector3 center,
    vm.Vector3 axis,
    double length,
    double radius,
  })?
  _pushLog;
  vm.Vector3? _pushStart, _pushDir;
  double _minGap = double.infinity;
  bool _pushShot = false, _woodDbg = false;

  /// Elige el tronco (o la leña) más cercano a la base del árbol y para
  /// al viajero a 0,9 u de su medio, de costado, para caminar contra él.
  bool _startPush(CampController camp, {required bool short}) {
    final t = _tree!;
    final logs = camp.logPoses.where((l) => l.short == short).toList()
      ..sort(
        (a, b) =>
            a.center.distanceTo(t.base).compareTo(b.center.distanceTo(t.base)),
      );
    if (logs.isEmpty) {
      _log('No hay ${short ? 'leña' : 'tronco'} para empujar.');
      return false;
    }
    final l = logs.first;
    final up0 = l.center.normalized();
    _log('${short ? 'Leña' : 'Tronco'} ${l.id}: a '
        '${l.center.distanceTo(t.base).toStringAsFixed(2)} u del pie del '
        'árbol, a ${(l.center.length - camp.game.flightWorld.surfaceRadius(up0)).toStringAsFixed(2)} '
        'u del suelo (${logs.length} así).');
    _pushLog = l;
    _pushLogId = l.id;
    _pushStart = l.center.clone();
    _minGap = double.infinity;
    _pushShot = false;
    _standAtLog(camp, l, short ? 0.45 : 0.9);
    final up = l.center.normalized();
    final side = up.cross(l.axis).normalized();
    final me = camp.game.localState.rider.position;
    _pushDir = (side * (side.dot(l.center - me) >= 0 ? 1.0 : -1.0));
    return true;
  }

  /// Parado de costado al tronco [l], a [away] u de su medio, mirándolo.
  void _standAtLog(
    CampController camp,
    ({
      int id,
      bool short,
      vm.Vector3 center,
      vm.Vector3 axis,
      double length,
      double radius,
    })
    l,
    double away,
  ) {
    final game = camp.game;
    final rider = game.localState.rider;
    final up = l.center.normalized();
    final side = up.cross(l.axis).normalized();
    final at = l.center + side * (l.radius + away);
    final u = at.normalized();
    rider.position.setFrom(u * (game.flightWorld.surfaceRadius(u) + 0.12));
    rider.forward = -side;
    rider.speed = 0;
    rider.mode = MotionMode.grounded;
  }

  /// Camina 2,5 s contra el tronco (con la física de verdad, `debugWalk`)
  /// y anota cuánto se metió el cuerpo y cuánto se movió el tronco.
  bool _pushTick(CampController camp, String shot) {
    final game = camp.game;
    final id = _pushLogId!;
    final now = camp.logPoses.where((l) => l.id == id).firstOrNull;
    if (now == null) {
      game.debugWalk = null;
      _log('El tronco $id ya no está.');
      return true;
    }
    final me = game.localState.rider.position;
    final k = (me - now.center)
        .dot(now.axis)
        .clamp(-now.length / 2, now.length / 2);
    final gap = me.distanceTo(now.center + now.axis * k) - now.radius;
    if (_clock - _at > 0.6) _minGap = math.min(_minGap, gap);
    final t = _clock - _at;
    game.debugWalk = t < 3.0 ? _pushDir : null;
    if (t > 1.0 && t < 3.0) {
      // De costado y un poco de arriba, para ver el cuerpo pegado.
      final up = now.center.normalized();
      _eye =
          now.center +
          now.axis * (now.length * 0.5 + 1.6) +
          up * 0.9 -
          _pushDir! * 0.6;
      _look = (me + now.center) / 2;
    }
    if (!_pushShot && t > 2.4) {
      _pushShot = true;
      _shot(shot);
    }
    if (t > 4.5) {
      game.debugWalk = null;
      _eye = _look = null;
      game.followOverride(null, null, 0);
      _log(
        '${now.short ? 'Leña' : 'Tronco'} ${now.length.toStringAsFixed(2)} u '
        '× r ${now.radius.toStringAsFixed(2)}: caminando contra él 2,4 s, '
        'el cuerpo quedó a ${_minGap.toStringAsFixed(3)} u de su '
        'superficie como mucho (radio del cuerpo 0,15: < 0 lo '
        'atravesaría); el tronco se movió '
        '${now.center.distanceTo(_pushStart!).toStringAsFixed(2)} u.',
      );
      return true;
    }
    return false;
  }

  String? _lastShot;

  /// De qué lado del tronco quedó la muesca (§5.14) y desde dónde mira el
  /// viajero: la hoja viene de su derecha, así que la muesca queda
  /// corrida hacia ese lado.
  void _logSide(CampController camp) {
    final t = _tree!;
    final side = SceneryRenderer.current?.cuts.notchSide(t.id);
    if (side == null) return;
    final me = camp.game.localState.rider.position;
    double deg(vm.Vector3 p) => angleAround(t.base, t.up, p) * 180 / math.pi;
    final notch = deg(t.base + side), from = deg(me);
    var off = notch - from;
    while (off > 180) {
      off -= 360;
    }
    while (off < -180) {
      off += 360;
    }
    _log('Muesca hacia ${notch.toStringAsFixed(0)}°; el viajero está a '
        '${from.toStringAsFixed(0)}° (corrida ${off.toStringAsFixed(0)}°).');
  }

  void _shot(String name) {
    if (_lastShot == name) return;
    _lastShot = name;
    _write('estado.txt', name);
  }

  /// Delante del tronco, a tiro de hacha, mirándolo.
  void _stand(CampController camp) {
    final t = _tree!;
    final game = camp.game;
    final rider = game.localState.rider;
    final r = t.trunkRadius * t.scale;
    final at = t.base - _toward! * (r + 0.42);
    final up = at.normalized();
    rider.position.setFrom(up * (game.flightWorld.surfaceRadius(up) + 0.12));
    final f = _toward! - up * _toward!.dot(up);
    rider.forward = f.normalized();
    rider.speed = 0;
    rider.mode = MotionMode.grounded;
  }

  void _aim(CampController camp) => _aimAt(camp, _toward!);

  /// Gira la vista (no solo el cuerpo) hacia [dir].
  void _aimAt(CampController camp, vm.Vector3 dir) {
    final game = camp.game;
    final up = game.localState.rider.position.normalized();
    final h = game.cameraHeading;
    var want = dir - up * dir.dot(up);
    if (h.length2 < 1e-8 || want.length2 < 1e-8) return;
    want = want.normalized();
    final angle = math.atan2(h.cross(want).dot(up), h.dot(want));
    game.look(angle / FollowCamera.sensitivity, 0);
  }

  vm.Vector3 get _side => _tree!.up.cross(_toward!).normalized();

  /// La altura de la muesca o del corte de verdad (§5.13).
  double get _cutY =>
      CampController.live?.cutHeightOf(_tree!.id) ?? hitAt ?? _tree!.hitHeight;

  /// La cámara cerca de la muesca, de costado y un poco arriba.
  void _closeUp() {
    final t = _tree!;
    final r = t.trunkRadius * t.scale;
    final cut = t.base + t.up * _cutY;
    // De frente a la V (la muesca va entre dos raíces, `recursos.md`
    // §5.11), un poco desde arriba.
    final side = SceneryRenderer.current?.cuts.notchSide(t.id) ?? -_toward!;
    _eye = cut + side * (r + 0.4) + t.up * 0.12;
    _look = cut + side * (r * 0.3);
  }

  /// Por encima del hombro del viajero, mirando la altura del corte.
  void _overShoulder(CampController camp) {
    final t = _tree!;
    final rider = camp.game.localState.rider;
    final me = rider.position;
    final up = me.normalized();
    final cut = t.base + t.up * _cutY;
    final back = (cut - me)..sub(up * (cut - me).dot(up));
    back.normalize();
    _eye = me - back * 0.9 + up * 0.35;
    _look = cut;
  }

  /// De costado y lejos, para que quepa el árbol que cae (cae hacia
  /// [_toward], lejos del viajero).
  void _sideView() {
    final t = _tree!;
    _eye = t.base +
        _side * (t.height * 1.1 + 1) +
        t.up * (t.height * 0.45) -
        _toward! * (t.height * 0.15);
    _look = t.base + _toward! * (t.height * 0.4) + t.up * (t.height * 0.25);
  }

  /// Lo que soltó el árbol, de cerca y un poco desde arriba (para ver
  /// que está apoyado); si no hay nada, donde cayó la copa.
  void _lootView(CampController camp) {
    final t = _tree!;
    final near = [
      for (final d in camp.drops.values)
        if (d.position.distanceTo(t.base) < t.height * 1.3) d.position,
    ];
    if (near.isEmpty) {
      _eye = t.base - _toward! * 0.9 + _side * 1.1 + t.up * 1.4;
      _look = t.base + _toward! * (t.height * 0.55);
      return;
    }
    final mid = near.fold(vm.Vector3.zero(), (s, p) => s + p) /
        near.length.toDouble();
    final up = mid.normalized();
    _eye = mid + _side * 0.7 - _toward! * 0.5 + up * 0.45;
    _look = mid;
  }

  void _stumpView() {
    final t = _tree!;
    final cut = t.base + t.up * _cutY;
    _eye = cut - _toward! * 0.55 + _side * 0.35 + t.up * 0.5;
    _look = cut;
  }

  void _reportLoot(CampController camp) {
    final t = _tree!;
    final game = camp.game;
    final near = [
      for (final d in camp.drops.values)
        if (d.position.distanceTo(t.base) < t.height * 1.3) d,
    ];
    final lines = [
      for (final d in near)
        '  ${d.item} ×${d.count}: lo pone el anfitrión a '
            '${(d.position.length - game.flightWorld.surfaceRadius(d.position.normalized())).toStringAsFixed(2)} u '
            'del suelo (lo que se ve cae hasta apoyarse)',
    ];
    _log('Botín: ${near.length} sueltos\n${lines.join('\n')}');
  }

  static vm.Vector3 _anyTangent(vm.Vector3 up) =>
      up.cross(up.y.abs() < 0.9 ? vm.Vector3(0, 1, 0) : vm.Vector3(1, 0, 0))
        ..normalize();

  void _onTimings(List<ui.FrameTiming> list) {
    final ms = _ms;
    if (ms == null) return;
    for (final f in list) {
      ms.add(f.rasterDuration.inMicroseconds / 1000);
    }
  }

  void _logMs(String name) {
    final ms = _ms;
    _ms = null;
    if (ms == null || ms.isEmpty) return;
    ms.sort();
    final avg = ms.reduce((a, b) => a + b) / ms.length;
    final p95 = ms[(ms.length * 0.95).floor().clamp(0, ms.length - 1)];
    _log('$name · raster ${avg.toStringAsFixed(2)} ms (p95 '
        '${p95.toStringAsFixed(2)}) · ${ms.length} cuadros');
  }

  void _log(String text) => _write('medidas.txt', '$text\n', append: true);

  void _write(String file, String text, {bool append = false}) {
    final d = dir;
    if (d == null) return;
    try {
      File('$d${Platform.pathSeparator}$file').writeAsStringSync(text,
          mode: append ? FileMode.append : FileMode.write);
    } on FileSystemException {
      // Sin carpeta.
    }
  }
}
