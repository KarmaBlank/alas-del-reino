import 'dart:async';
import 'dart:io';
import 'dart:math' as math;

import 'package:vector_math/vector_math.dart' as vm;

import '../../camp/presentation/camp_controller.dart';
import '../../flight/domain/flight_state.dart';
import '../../flight/presentation/follow_camera.dart';
import '../../inventory/domain/inventory.dart';
import '../domain/map_items.dart';
import '../domain/map_marks.dart';
import '../domain/map_places.dart';
import 'map_controller.dart';

/// `--foto-mapa <carpeta>` (`mapa_y_marcas.md` §9): con `--prueba`, el
/// minimapa recién empezado y tras un vuelo alto, el mapa grande (cerca y
/// lejos), la vista por el catalejo al poner una marca con haz, y el haz
/// de lejos y de cerca. Cada vista se anuncia en `estado.txt` (para la
/// captura de afuera); los números van a `medidas.txt`.
class MapPhoto {
  MapPhoto._();

  /// Carpeta de las fotos (null: apagado). La pone `main.dart`.
  static String? dir;

  static MapPhoto? _run;

  static void start() {
    if (dir == null || _run != null) return;
    final run = _run = MapPhoto._();
    var last = DateTime.now();
    Timer.periodic(const Duration(milliseconds: 16), (t) {
      final now = DateTime.now();
      final dt = now.difference(last).inMicroseconds / 1e6;
      last = now;
      if (!run._tick(dt.clamp(0.0, 0.1))) t.cancel();
    });
  }

  double _clock = 0, _at = 0, _diag = 0, _shotAt = -99;
  int _phase = 0;
  vm.Vector3? _home, _hold;
  vm.Vector3? _flyDir, _aimF;
  int _leg = 0;
  MapMark? _beamMark;
  String? _lastShot;

  bool _tick(double dt) {
    final camp = CampController.live;
    final map = MapController.live;
    if (camp == null || map == null) return true;
    final game = camp.game;
    if (!game.loadTimes.containsKey('shaders')) return true;
    _clock += dt;
    final rider = game.localState.rider;
    // Sostener al viajero donde lo puse (en lo alto, o quieto).
    final hold = _hold;
    if (hold != null) {
      rider.position.setFrom(hold);
      rider.speed = 0;
    }
    // Tras pedir una foto, nada cambia 1,5 s (la toma es externa).
    if (_clock - _shotAt < 1.5) return true;
    final since = _clock - _at;
    void next() {
      _phase++;
      _at = _clock;
    }

    switch (_phase) {
      case 0:
        if (_clock - _diag > 5) {
          _diag = _clock;
          _log(
            't=${_clock.toStringAsFixed(0)} s: isolate '
            '${map.workerReady ? 'listo' : 'no'}, '
            '${map.explored.value} celdas, error: ${map.lastError ?? '-'}',
          );
        }
        if (_clock < 14 || map.explored.value == 0) return true;
        if (since < 4) return true;
        _home = rider.position.clone();
        _log('Al empezar: ${map.explored.value} celdas cartografiadas.');
        _shot('minimapa_inicio');
        next();
      case 1:
        // Un «vuelo» en lo alto: cinco puntos a 600 u sobre el suelo, cada
        // 600 u, mirando adelante (§3.2: el radio crece con la altura).
        if (since < 1.5) return true;
        final up = _home!.normalized();
        _flyDir ??= () {
          final f = game.cameraHeading - up * game.cameraHeading.dot(up);
          return f.length2 > 1e-6 ? f.normalized() : vm.Vector3(1, 0, 0);
        }();
        if (_leg < 5) {
          final ang = (_leg + 1) * 600 / map.planetRadius;
          final d = (up * math.cos(ang) + _flyDir! * math.sin(ang))
            ..normalize();
          final ground = math.max(
            game.flightWorld.floorRadius(d),
            game.flightWorld.surfaceRadius(d),
          );
          _hold = d * (ground + 600);
          rider.mode = MotionMode.airborne;
          _leg++;
          _at = _clock;
          return true;
        }
        // De vuelta al suelo, al inicio.
        _hold = _home!.clone();
        rider.mode = MotionMode.grounded;
        next();
      case 2:
        // Que el isolate pinte todo lo nuevo.
        if (since < 8) return true;
        _log('Tras el vuelo alto: ${map.explored.value} celdas.');
        _shot('minimapa_vuelo');
        next();
      case 3:
        if (since < 1.5) return true;
        // Abrir el mapa (centrado en ti) y poner dos marcas desde él.
        map.open();
        final p = map.bigProjection;
        final at1 = p.toSphere(250, 120);
        map.icon.value = MarkIcon.casa;
        map.clickAt(at1, 0.0001);
        map.icon.value = MarkIcon.bandera;
        map.clickAt(p.toSphere(-400, 500), 0.0001);
        // Lugares de ejemplo donde ya entraste (§5.3).
        map.places = [
          MapPlace(MapPlaceKind.ciudad, p.toSphere(700, 750), 'Rennota'),
          MapPlace(MapPlaceKind.pueblo, p.toSphere(-800, -300), 'Tirvanel'),
          MapPlace(MapPlaceKind.ruina, p.toSphere(600, -700), 'Ruinas de Oru'),
          MapPlace(MapPlaceKind.santuario, p.toSphere(100, -350)),
        ];
        next();
      case 4:
        if (since < 3) return true;
        // La foto primero; la acción, pasada la espera de la toma.
        if (_lastShot != 'mapa_grande') {
          _shot('mapa_grande');
          return true;
        }
        map.zoomBig(5);
        next();
      case 5:
        if (since < 3) return true;
        if (_lastShot != 'mapa_grande_lejos') {
          _shot('mapa_grande_lejos');
          return true;
        }
        map.close();
        next();
      case 6:
        // El catalejo en la mano, mirando un poco abajo, lejos.
        if (since < 1) return true;
        final inv = camp.inventory;
        inv.add(MapItems.catalejo, 1);
        var slot = inv.slots.indexWhere((s) => s?.id == MapItems.catalejo);
        if (slot >= Inventory.hotbarSize) {
          const bar = Inventory.hotbarSize - 1;
          final tmp = inv.slots[bar];
          inv.slots[bar] = inv.slots[slot];
          inv.slots[slot] = tmp;
          inv.revision++;
          slot = bar;
        }
        camp.select(slot);
        next();
      case 7:
        // Mirar el suelo a ~500 u hacia atrás (al empezar se mira una
        // roca a 3 u).
        final eye = game.cameraPosition;
        final up = eye.normalized();
        final f = _aimF ??=
            -(game.cameraHeading - up * game.cameraHeading.dot(up))
              ..normalize();
        final ang = 500 / map.planetRadius;
        final d = (up * math.cos(ang) + f.normalized() * math.sin(ang))
          ..normalize();
        final target =
            d *
            math.max(
              game.flightWorld.floorRadius(d),
              game.flightWorld.surfaceRadius(d),
            );
        final v = (target - eye)..normalize();
        // Lazo cerrado con la vista real (la cámara no mira donde dice
        // su `lookPitch` en tercera persona): corrige media diferencia.
        final want = -math.asin(v.dot(up).clamp(-1.0, 1.0));
        final cur = -math.asin(game.cameraLook.dot(up).clamp(-1.0, 1.0));
        final h = game.cameraHeading;
        final yaw = math.atan2(h.cross(f).dot(up), h.dot(f));
        final dp = (want - cur) * 0.4;
        game.look(
          yaw * 0.3 / FollowCamera.sensitivity,
          (FollowCamera.invertY ? -dp : dp) / FollowCamera.sensitivity,
        );
        if (since < 3) return true;
        camp.use(); // mirar
        next();
      case 8:
        if (since < 1.2) return true;
        map.icon.value = MarkIcon.gema;
        camp.use(); // marcar
        final marks = map.marks.all;
        _beamMark = marks.isEmpty ? null : marks.last;
        final d = map.spy.value?.distance;
        _log(
          'Catalejo: marca a ${d?.toStringAsFixed(0) ?? '-'} u '
          '(haz: ${_beamMark?.beam}).',
        );
        next();
      case 9:
        if (since < 1) return true;
        _shot('catalejo');
        next();
      case 10:
        if (since < 1.5) return true;
        map.stopSpy();
        next();
      case 11:
        if (since < 1.5) return true;
        _shot('haz_lejos');
        next();
      case 12:
        // A 80 u del haz, mirándolo.
        final m = _beamMark;
        if (m == null) {
          next();
          return true;
        }
        final to = m.dir;
        final from = _home!.normalized();
        var f = to - from;
        f = (f - from * f.dot(from))..normalize();
        final ang = math.max(
          0.0,
          math.acos(from.dot(to).clamp(-1.0, 1.0)) - 80 / map.planetRadius,
        );
        final d = (from * math.cos(ang) + f * math.sin(ang))..normalize();
        _hold =
            d *
            (math.max(
                  game.flightWorld.floorRadius(d),
                  game.flightWorld.surfaceRadius(d),
                ) +
                0.12);
        rider.forward = f;
        rider.mode = MotionMode.grounded;
        next();
      case 13:
        if (since < 3) return true;
        _shot('haz_cerca');
        next();
      case 14:
        if (since < 1.5) return true;
        _hold = null;
        _write('estado.txt', 'fin');
        return false;
    }
    return true;
  }

  void _shot(String name) {
    if (_lastShot == name) return;
    _lastShot = name;
    _shotAt = _clock;
    _write('estado.txt', name);
  }

  void _log(String text) => _write('medidas.txt', '$text\n', append: true);

  void _write(String file, String text, {bool append = false}) {
    final d = dir;
    if (d == null) return;
    try {
      File('$d${Platform.pathSeparator}$file').writeAsStringSync(
        text,
        mode: append ? FileMode.append : FileMode.write,
      );
    } on FileSystemException {
      // Sin carpeta.
    }
  }
}
