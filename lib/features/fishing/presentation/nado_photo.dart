import 'dart:async';
import 'dart:io';
import 'dart:math' as math;

import 'dart:ui' as ui;

import 'package:flutter/scheduler.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../camp/presentation/camp_controller.dart';
import '../../flight/domain/flight_state.dart';
import '../../flight/domain/flight_world.dart';
import '../../flight/presentation/follow_camera.dart';
import '../../audio/presentation/music_controller.dart';
import '../../planet/domain/terrain_sampler.dart';
import '../../wildlife/presentation/wild_ambient.dart';
import '../../wildlife/presentation/wild_controller.dart';
import '../../world/presentation/world_game.dart';
import '../domain/breath.dart';
import '../domain/fish_school.dart';

/// `--foto-nado <carpeta>` (`pesca_y_cocina.md` §11): con `--prueba`, va
/// al agua honda más cercana y deja que la física lo ponga a flotar; saca
/// la línea del agua de costado (3.ª) y en 1.ª persona, bucea con C hasta
/// el fondo (oxígeno a media y en cero, cuánto duele), y en otro buceo se
/// acerca despacio a un pez de un cardumen hasta tenerlo a mano
/// («Agarrar») y luego se aleja (sin aviso). Cada vista se anuncia en
/// `estado.txt` y lo medido va a `medidas.txt`.
class NadoPhoto {
  NadoPhoto._();

  /// Carpeta de las fotos (null: apagado). La pone `main.dart`.
  static String? dir;

  static NadoPhoto? _run;

  static void start() {
    if (dir == null || _run != null) return;
    // El audio no suena (la prueba va en silencio): se graba en
    // `agua.wav`, sin música, del oleaje al final de los peces, para medir
    // el agua y los plops (`audio.md` §9.6, §10.9.5). No toca los ajustes.
    MusicController.capture = true;
    MusicController.volume = 0;
    final run = _run = NadoPhoto._();
    var last = DateTime.now();
    Timer.periodic(const Duration(milliseconds: 16), (t) {
      final now = DateTime.now();
      final dt = now.difference(last).inMicroseconds / 1e6;
      last = now;
      if (!run._tick(dt.clamp(0.0, 0.1))) t.cancel();
    });
  }

  double _clock = 0, _at = 0;
  int _phase = 0;
  void Function(double dt)? _hook;
  vm.Vector3? _eye, _look;

  /// Agua honda donde flota y su lado (para la cámara de costado).
  vm.Vector3? _side;
  double? _divedAt, _emptyAt, _healthAtEmpty;
  SchoolFish? _fish;
  int _tries = 0;
  bool _logged = false;

  bool _recording = false;

  void _record(bool on, String where) {
    if (on && !_recording) {
      _recording = true;
      _recAt = _clock;
      _recWall = DateTime.now();
      MusicController.startRecording();
    }
    if (!_recording) return;
    _log('audio: $where desde ${(_clock - _recAt).toStringAsFixed(1)} s.');
    if (!on) {
      final t0 = _recWall;
      if (t0 != null) {
        final got = WildAmbient.live?.plops.where((p) => p.$1.isAfter(t0)) ??
            const <(DateTime, double, double)>[];
        final list = got
            .map((p) =>
                '${(p.$1.difference(t0).inMilliseconds / 1000).toStringAsFixed(2)} s '
                '(tamaño ${p.$2.toStringAsFixed(1)}, ganancia ${p.$3.toStringAsFixed(2)})')
            .join('; ');
        _log('audio: ${got.length} plops: $list');
      }
      _recording = false;
      MusicController.stopRecording();
      final path = '$dir${Platform.pathSeparator}agua.wav';
      MusicController.saveRecording(path)
          .then((ok) => _log('audio: agua.wav ${ok ? 'guardado' : 'NO se guardó'}.'));
    }
  }

  double _recAt = 0;
  DateTime? _recWall;
  int _lastPhase = -1;

  bool _tick(double dt) {
    if (_phase != _lastPhase) {
      if (_phase == 14) _record(true, 'mar abierto');
      if (_phase == 15) _record(true, 'orilla con peces');
      if (_phase == 12) _record(false, 'fin');
      _lastPhase = _phase;
    }
    final camp = CampController.live;
    final wild = WildController.live;
    if (camp == null || wild == null) return true;
    final game = camp.game;
    if (!game.loadTimes.containsKey('shaders')) return true;
    _clock += dt;
    if (!_timed) {
      _timed = true;
      SchedulerBinding.instance.addTimingsCallback(_onTimings);
    }
    if (_hook == null || !identical(game.onBuildFrame, _hook)) {
      final previous = game.onBuildFrame;
      _hook = (dt) {
        previous?.call(dt);
        if (_eye != null) {
          game.followOverride(_eye, (_look! - _eye!)..normalize(), 1);
        }
      };
      game.onBuildFrame = _hook;
    }
    // Cielo despejado: con lluvia el mar refleja el gris y no se ve el
    // oleaje (`water.md` §15).
    if (!_clear) {
      _clear = true;
      game.weather?.force(0, game.worldTime - 60);
    }
    final w = game.flightWorld;
    final rider = game.localState.rider;
    final up = rider.position.normalized();
    switch (_phase) {
      case 0:
        // En 3.ª persona y a pie.
        if (_clock < 12 || game.localState.mounted) return true;
        if (game.firstPersonAmount > 0.01) {
          game.zoom(40);
          return true;
        }
        final deep = _deepWater(w, rider.position, 2.5);
        if (deep == null) return _fail('Sin agua honda (≥ 2,5 u) a < 1500 u.');
        final d = deep.normalized();
        _log(
          'Agua de ${(w.surfaceRadius(d) - w.floorRadius(d)).toStringAsFixed(1)} u '
          'de hondo a ${deep.distanceTo(rider.position).toStringAsFixed(0)} u '
          'del inicio.',
        );
        _side = _tangent(d);
        // Encima del agua y quieto: la física lo hunde hasta flotar.
        rider.position.setFrom(d * (w.surfaceRadius(d) + 0.12));
        rider.forward = d.cross(_side!).normalized();
        rider
          ..speed = 0
          ..climb = 0
          ..mode = MotionMode.grounded;
        _phase = 1;
        _at = _clock;
      case 1:
        // Flotando, la cámara de costado a ras del agua.
        final water = w.surfaceRadius(up);
        final me = rider.position;
        _eye = (me - up * (me.length - water - 0.08)) + _side! * 1.3;
        _look = me + up * 0.1;
        if (_clock - _at > 4) {
          _shot('1_nadando_3a_persona');
          if (!_logged) {
            _logged = true;
            _logHeights(game, w);
          }
        }
        if (_clock - _at > 5.5) {
          _eye = _look = null;
          game.followOverride(null, null, 0);
          _phase = 2;
          _at = _clock;
        }
      case 2:
        if (game.firstPersonAmount < 0.5 && _clock - _at > 0.3) game.zoom(-40);
        if (game.firstPersonAmount > 0.99 && _clock - _at > 3) {
          _shot('2_nadando_1a_persona');
          _log(
            '1.ª persona: ojos a ${_aboveWaterText(w, game.cameraPosition)} u del '
            'agua.',
          );
          _phase = 3;
          _at = _clock;
        }
      case 3:
        if (_clock - _at < 1.5) return true;
        if (game.firstPersonAmount > 0.01) {
          game.zoom(40);
          return true;
        }
        // C mantenida: se sumerge y baja hasta el fondo.
        game.crouchHeld = true;
        if (rider.isDiving && _divedAt == null) {
          _divedAt = _clock;
          _log('Bajo el agua a los ${(_clock - _at).toStringAsFixed(1)} s de C.');
        }
        if (_divedAt != null) {
          _frameDiver(rider);
          if (wild.breath.fraction <= 0.5) {
            _shot('3_buceando_oxigeno_a_media');
            _log(
              'Oxígeno a ${(wild.breath.fraction * 100).toStringAsFixed(0)} % a '
              'los ${(_clock - _divedAt!).toStringAsFixed(1)} s bajo el agua; '
              'hondo ${(-_aboveWater(w, rider.position)).toStringAsFixed(2)} u.',
            );
            _phase = 4;
            _at = _clock;
          }
        }
        if (_clock - _at > 40) return _fail('No buceó con C.');
      case 4:
        game.crouchHeld = true;
        _frameDiver(rider);
        if (wild.breath.empty && _emptyAt == null) {
          _emptyAt = _clock;
          _healthAtEmpty = game.health.value;
          _log(
            'Oxígeno en cero a los ${(_clock - _divedAt!).toStringAsFixed(1)} s '
            'bajo el agua (Breath.baseSec = ${Breath.baseSec}).',
          );
        }
        final e = _emptyAt;
        if (e != null && _clock - e > 2.5) _shot('4_oxigeno_en_cero');
        if (e != null && _clock - e > 4) {
          final lost = _healthAtEmpty! - game.health.value;
          _log(
            'Sin oxígeno: −${lost.toStringAsFixed(1)} de vida en '
            '${(_clock - e).toStringAsFixed(1)} s '
            '(${(lost / (_clock - e)).toStringAsFixed(2)}/s; vida '
            '${game.health.value.toStringAsFixed(0)} de 100).',
          );
          // Arriba de un salto (aquí no hay Espacio) y a respirar.
          game.crouchHeld = false;
          _eye = _look = null;
          game.followOverride(null, null, 0);
          final d = rider.position.normalized();
          rider.position.setFrom(d * (w.surfaceRadius(d) + 0.12));
          rider
            ..climb = 0
            ..speed = 0
            ..mode = MotionMode.grounded;
          _phase = 5;
          _at = _clock;
        }
        if (_clock - _at > 45) return _fail('El oxígeno no llegó a cero.');
      case 5:
        if (_clock - _at > 1 && !_refillLogged) {
          _refillLogged = true;
          _log('Al salir: ${(wild.breath.fraction * 100).toStringAsFixed(0)} % '
              'de oxígeno a 1 s.');
        }
        if (_clock - _at < 4.5) return true;
        _log('Al salir: ${(wild.breath.fraction * 100).toStringAsFixed(0)} % '
            'de oxígeno a 4,5 s.');
        // Otro buceo, en 1.ª persona, a buscar un pez.
        if (game.firstPersonAmount < 0.5) game.zoom(-40);
        _divedAt = null;
        _phase = 6;
        _at = _clock;
      case 6:
        game.crouchHeld = !rider.isDiving || _clock - _at < 2.5;
        if (!rider.isDiving) {
          if (_clock - _at > 15) return _fail('No volvió a bucear.');
          return true;
        }
        _divedAt ??= _clock;
        if (_clock - _divedAt! < 2.5) return true;
        game.crouchHeld = false;
        _fish = _nearestFish(wild, rider.position);
        if (_fish == null) {
          if (++_tries > 5) {
            _log('Sin cardúmenes en 5 aguas hondas: sin vista 5.');
            _phase = 8;
            _at = _clock;
            return true;
          }
          // Otra agua honda, más allá; sigue buceando a media agua.
          final far = rider.position + _tangent(up) * 70;
          final deep = _deepWater(w, far, 2.5);
          if (deep == null) return _fail('Sin más agua honda.');
          final d = deep.normalized();
          rider.position.setFrom(
            d * (w.floorRadius(d) + 0.5 * (w.surfaceRadius(d) - w.floorRadius(d))),
          );
          _divedAt = _clock;
          return true;
        }
        final f = _fish!;
        _log('Pez a ${f.position.distanceTo(rider.position).toStringAsFixed(1)} u '
            '(intento ${_tries + 1}).');
        // A 3 u del pez de un salto (fuera de los 1,5 u en que se espanta)
        // y quieto 1,5 s, para que el empujón no cuente como nadar rápido.
        final fu = f.position.normalized();
        var back = rider.position - f.position;
        back -= fu * back.dot(fu);
        if (back.length2 < 1e-8) back = _tangent(fu);
        back.normalize();
        if (f.position.distanceTo(rider.position) > 3) {
          rider.position.setFrom(f.position + back * 3);
        }
        _phase = 7;
        _at = _clock;
      case 7:
        if (_clock - _at < 1.5) {
          game.crouchHeld = false;
          return true;
        }
        // Se acerca despacio (≤ 0,9 u/s: no lo espanta) hasta tenerlo a
        // 0,3 u delante de los ojos.
        game.crouchHeld = false;
        final f = _fish!;
        final eye = game.cameraPosition;
        final look = _camLook(game);
        if (look == null) return true;
        final want = f.position - look * 0.3;
        final step = want - eye;
        final d = step.length;
        final most = 0.9 * dt;
        if (d > most) step.scale(most / d);
        rider.position.add(step);
        rider.speed = 0;
        final prompt = camp.prompt.value ?? '';
        if (prompt.contains('Agarrar') && _clock - _at > 2.5) {
          _shot('5_pez_al_alcance_agarrar');
          if (_lastShot == '5_pez_al_alcance_agarrar' && !_fishLogged) {
            _fishLogged = true;
            // Contra la mirada de la cámara de verdad (`project` usa el ojo
            // de 3.ª persona, guardado antes del fundido a 1.ª).
            final to = (f.position - eye)..normalize();
            final deg = math.acos(to.dot(look).clamp(-1.0, 1.0)) * 180 / math.pi;
            _log(
              'Pez a ${f.position.distanceTo(eye).toStringAsFixed(2)} u de los '
              'ojos, a ${deg.toStringAsFixed(0)}° del centro de la vista '
              '(${deg < 25 ? 'en pantalla' : 'fuera del centro'}); '
              'aviso «$prompt»; oxígeno ${(wild.breath.fraction * 100).toStringAsFixed(0)} %.',
            );
            _phase = 8;
            _at = _clock;
          }
        }
        if (_clock - _at > 20) {
          _log('No llegó al pez en 20 s (aviso «$prompt»).');
          _phase = 8;
          _at = _clock;
        }
      case 8:
        // Se aleja de todos los peces: mirando el agua, sin aviso.
        game.crouchHeld = false;
        final away = _awayFromFish(wild, rider.position);
        if (away != null && rider.isDiving) {
          final step = away * (0.9 * dt);
          rider.position.add(step);
        }
        final near = _nearestFishDist(wild, game.cameraPosition);
        if ((near == null || near > 3) && _clock - _at > 1.5) {
          _shot('6_sin_pez_sin_aviso');
          final prompt = camp.prompt.value;
          _log(
            'Sin pez: el más cerca a '
            '${near == null ? '—' : near.toStringAsFixed(1)} u de los ojos; '
            'aviso ${prompt == null ? 'ninguno' : '«$prompt»'}; '
            '${rider.isDiving ? 'buceando' : 'flotando'}.',
          );
          _phase = 9;
          _at = _clock;
        }
        if (_clock - _at > 20) {
          _shot('6_sin_pez_sin_aviso');
          _log('No se alejó a 3 u de los peces en 20 s '
              '(aviso «${camp.prompt.value}»).');
          _phase = 9;
          _at = _clock;
        }
      case 9:
        if (_clock - _at > 1.5) {
          game.crouchHeld = false;
          _phase = 10;
          _at = _clock;
        }
      case 10:
        // Bajo el agua (`water.md` §6.2): agua de ≥ 12 u para bajar a 10
        // (si no hay, ≥ 7 u y sin la vista a 10).
        final deep = _deepWater(w, rider.position, 12) ??
            _deepWater(w, rider.position, 7);
        if (deep == null) {
          _log('Sin agua de 7 u de hondo: sin vistas de hondura.');
          _write('estado.txt', 'fin');
          return false;
        }
        _deepDir = deep.normalized();
        _log('Agua de ${(w.surfaceRadius(_deepDir!) - w.floorRadius(_deepDir!)).toStringAsFixed(1)} u '
            'para las vistas de hondura.');
        if (game.firstPersonAmount < 0.5) game.zoom(-40);
        _step = 0;
        _phase = 11;
        _at = _clock;
      case 11:
        // Las vistas: a 1, 3 y 5 u, al frente y mirando arriba (1.ª), y a
        // 3 u en 3.ª persona; la cámara cruzando la superficie y a 10 u
        // mirando arriba.
        final views = _depthViews;
        if (_step >= views.length) {
          _phase = 13;
          _step = 0;
          _at = _clock;
          return true;
        }
        final v = views[_step];
        final d = _deepDir!;
        final surface = w.surfaceRadius(d);
        if (v.depth > surface - w.floorRadius(d) - 1) {
          _log('${v.name}: el agua no es tan honda aquí; sin esta vista.');
          _step++;
          _at = _clock;
          return true;
        }
        // Quieto a esa hondura (los ojos a [v.depth] bajo el agua).
        final eyeUp = game.cameraPosition.length - rider.position.length;
        final eye = v.depth;
        rider.position.setFrom(d * (surface - eye - (v.third ? 0.3 : eyeUp)));
        rider
          ..speed = 0
          ..climb = 0
          ..mode = v.depth < 0.05 ? rider.mode : MotionMode.diving;
        wild.breath.left = wild.breath.max;
        if (v.third) {
          if (game.firstPersonAmount > 0.01) game.zoom(40);
          final up = d;
          final side = _tangent(up);
          _eye = rider.position + side * 1.6 + up * 0.5;
          _look = rider.position - up * 0.4;
        } else {
          _eye = _look = null;
          game.followOverride(null, null, 0);
          if (game.firstPersonAmount < 0.5) game.zoom(-40);
          final want = v.pitch;
          if ((game.lookPitch - want).abs() > 0.02) {
            game.look(0, (want - game.lookPitch) / FollowCamera.sensitivity);
          }
        }
        final t = _clock - _at;
        if (t > 2.5 && _ms == null && v.measure) _ms = [];
        if (t > 2.2) _shot(v.name);
        if (t > (v.measure ? 6.5 : 3.2)) {
          final under = game.underwaterAmount;
          _log(
            '${v.name}: ojos a ${(-_aboveWater(w, game.cameraPosition)).toStringAsFixed(2)} u '
            'bajo el agua, bajo el agua ${(under * 100).toStringAsFixed(0)} %, '
            'hondura de la cámara ${game.underwaterDepth.toStringAsFixed(2)} u, '
            'burbujas ${wild.debugBubbles}.',
          );
          if (v.measure) _logMs('raster ${v.name}');
          _step++;
          _at = _clock;
        }
      case 13:
        // La orilla vista desde abajo (`water.md` §6.2.1.2): a 2,5 u de
        // hondo y ~6 u de la tierra, mirando a la orilla (16) y más
        // arriba (17): la tierra, los árboles y el ave, doblados.
        if (_shore == null) {
          final s = _shoreWater(w, rider.position);
          if (s == null) {
            _log('Sin orilla con agua de 3 u: sin vistas de la orilla.');
            _phase = 14;
            _step = 0;
            _at = _clock;
            return true;
          }
          _shore = s;
          _log('Orilla: agua de ${(w.surfaceRadius(s.$1) - w.floorRadius(s.$1)).toStringAsFixed(1)} u, '
              'tierra a 6 u.');
        }
        final (d, o) = _shore!;
        final up = d;
        final surface = w.surfaceRadius(d);
        rider.position.setFrom(d * (surface - 2.8));
        rider
          ..speed = 0
          ..climb = 0
          ..mode = MotionMode.diving;
        wild.breath.left = wild.breath.max;
        if (game.firstPersonAmount > 0.01) game.zoom(40);
        final steep = _step == 0 ? 1.5 : 5.0;
        _eye = d * (surface - 2.5) - o * 1.5;
        _look = d * surface + o * 6 + up * steep;
        final t = _clock - _at;
        final name =
            _step == 0 ? '16_orilla_desde_abajo' : '17_orilla_desde_abajo_arriba';
        if (t > 2.5 && _ms == null && _step == 0) _ms = [];
        if (t > 2.2) _shot(name);
        if (t > (_step == 0 ? 6.5 : 3.2)) {
          if (_step == 0) _logMs('raster $name');
          _step++;
          _at = _clock;
          if (_step > 1) {
            _phase = 14;
            _step = 0;
          }
        }
      case 14:
        // El oleaje (`water.md` §15): desde 2,5 u sobre el mar abierto
        // (oleaje ≥ 0,5; si no hay a ≤ 4000 u, el agua honda de antes),
        // una hoja de 6 cuadros cada 0,7 s mirando al horizonte (18_*),
        // uno contra el sol (19) y uno de cerca.
        if (_sea == null) {
          final sampler = w.sampler;
          _sea = _openSea(w, sampler, rider.position) ?? _deepDir!;
          final s = _sea!;
          _log('Oleaje: marejada ${sampler.swell(s.x, s.y, s.z).toStringAsFixed(2)} '
              'a ${(s * w.surfaceRadius(s)).distanceTo(rider.position).toStringAsFixed(0)} u; '
              'en el agua honda de las otras vistas '
              '${sampler.swell(_deepDir!.x, _deepDir!.y, _deepDir!.z).toStringAsFixed(2)}.');
        }
        final d = _sea!;
        final surface = w.surfaceRadius(d);
        rider.position.setFrom(d * (surface + 0.12));
        rider
          ..mode = MotionMode.grounded
          ..speed = 0
          ..climb = 0;
        final side = _tangent(d);
        final sun = game.sunDirection.clone()..addScaled(d, -game.sunDirection.dot(d));
        final toSun = sun.length2 > 1e-6 ? sun.normalized() : side;
        final along = _step < 6 ? side : toSun;
        final close = _step == 7;
        _eye = d * (surface + (close ? 1.2 : 2.5)) - along * 3;
        _look = d * (surface - 0.5) + along * (close ? 6 : 14);
        final t = _clock - _at;
        if (_step == 0 && t > 2.5 && _ms == null) _ms = [];
        final name = _step < 6
            ? '18_oleaje_${_step + 1}'
            : _step == 6
                ? '19_oleaje_contra_el_sol'
                : '19_oleaje_de_cerca';
        if (t > (_step == 0 ? 2.2 : (_step >= 6 ? 1.5 : 0.7))) {
          _shot(name);
          if (_step == 0 && t < 6.5) return true;
          if (_step == 0) _logMs('raster oleaje');
          _step++;
          _at = _clock;
          if (_step > 7) {
            _phase = 15;
            _step = 0;
          }
        }
      case 15:
        // Los peces a la vista antes de lanzar (`pesca_y_cocina.md`
        // §13.2.1): desde 2,2 u sobre la orilla, mirando al agua; 9 s para
        // que salgan las sombras (20) y 10 s más (21).
        if (_shore == null) {
          _eye = _look = null;
          game.followOverride(null, null, 0);
          _phase = 12;
          _at = _clock;
          return true;
        }
        final (d, o) = _shore!;
        final surface = w.surfaceRadius(d);
        rider.position.setFrom(d * (surface + 0.12));
        rider
          ..mode = MotionMode.grounded
          ..speed = 0
          ..climb = 0;
        _eye = d * (surface + 1.6) + o * 1.0;
        _look = d * surface - o * 4;
        final t = _clock - _at;
        if (_step == 0 && t > 4 && _ms == null) _ms = [];
        final wait = _step == 0 ? 9.0 : 10.0;
        if (t > wait) {
          final name = _step == 0 ? '20_peces_a_la_vista' : '21_peces_mas_tarde';
          _shot(name);
          if (t < wait + 0.6) return true;
          final amb = WildAmbient.live;
          final sh = amb?.shadows.fish.where((f) => f.active).length ?? 0;
          final near = amb?.shadows.fish
                  .where((f) => f.active && f.position.distanceTo(_eye!) < 12)
                  .length ??
              0;
          _log('$name: sombras $sh (a < 12 u de la cámara $near), '
              'patos cazando ${amb?.huntingDucks ?? 0}, '
              'comidos ${amb?.eatenCount ?? 0}, saltos ${amb?.jumpCount ?? 0}, '
              'anillos ${amb?.riseCount ?? 0}.');
          if (_step == 0) _logMs('raster $name');
          _step++;
          _at = _clock;
          if (_step > 1) {
            _eye = _look = null;
            game.followOverride(null, null, 0);
            _phase = 12;
          }
        }
      case 12:
        // El mismo raster en la superficie, flotando y mirando al frente.
        final d = _deepDir!;
        if (_clock - _at < 0.1) {
          rider.position.setFrom(d * (w.surfaceRadius(d) + 0.12));
          rider
            ..mode = MotionMode.grounded
            ..speed = 0
            ..climb = 0;
          final want = 0.0;
          game.look(0, (want - game.lookPitch) / FollowCamera.sensitivity);
        }
        if (_clock - _at > 2.5 && _ms == null) _ms = [];
        if (_clock - _at > 6.5) {
          _logMs('raster flotando al frente (comparar)');
          _write('estado.txt', 'fin');
          _log('Fin.');
          return false;
        }
    }
    return true;
  }

  bool _fishLogged = false, _refillLogged = false, _clear = false;

  vm.Vector3? _deepDir;
  bool _timed = false;
  int _step = 0;
  List<double>? _ms;

  /// Las vistas de hondura (`water.md` §6.2): nombre, hondura de los ojos,
  /// inclinación de la mirada (+ abajo, − arriba), 3.ª persona y si se
  /// mide el raster.
  static const _depthViews = [
    (name: '7_hondo_1u_al_frente', depth: 1.0, pitch: 0.0, third: false, measure: false),
    (name: '8_hondo_1u_arriba', depth: 1.0, pitch: -0.9, third: false, measure: false),
    (name: '9_hondo_3u_al_frente', depth: 3.0, pitch: 0.0, third: false, measure: true),
    (name: '10_hondo_3u_arriba', depth: 3.0, pitch: -0.9, third: false, measure: true),
    (name: '11_hondo_5u_al_frente', depth: 5.0, pitch: 0.0, third: false, measure: false),
    (name: '12_hondo_5u_arriba', depth: 5.0, pitch: -0.9, third: false, measure: true),
    (name: '13_hondo_3u_3a_persona', depth: 3.0, pitch: 0.0, third: true, measure: false),
    (name: '14_cruzando_superficie', depth: 0.02, pitch: 0.0, third: false, measure: false),
    (name: '15_hondo_10u_arriba', depth: 10.0, pitch: -0.9, third: false, measure: true),
  ];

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
    _log('$name · ${avg.toStringAsFixed(2)} ms (p95 '
        '${p95.toStringAsFixed(2)}) · ${ms.length} cuadros');
  }

  /// Alturas sobre el agua (u, + arriba) de cabeza, hombros, pecho y
  /// pies, de la pose que se ve.
  void _logHeights(WorldGame game, FlightWorld w) {
    final t = game.traveler;
    final head = t.head.globalTransform;
    final torso = t.torso.globalTransform;
    final top = head.transformed3(vm.Vector3(0, 0.062, 0));
    final mid = head.transformed3(vm.Vector3(0, 0.024, 0));
    final shoulders = torso.transformed3(vm.Vector3(0, 0.072, 0));
    final chest = torso.transformed3(vm.Vector3(0, 0.045, 0));
    final r = game.localState.rider;
    _log(
      'Flotando (afloat ${r.afloat}, inWater ${r.inWater}) respecto al agua: '
      'coronilla ${_aboveWaterText(w, top)} u, centro de la cabeza '
      '${_aboveWaterText(w, mid)} u, hombros ${_aboveWaterText(w, shoulders)} u, '
      'pecho ${_aboveWaterText(w, chest)} u, centro del cuerpo '
      '${_aboveWaterText(w, r.position)} u.',
    );
  }

  String _aboveWaterText(FlightWorld w, vm.Vector3 p) =>
      _aboveWater(w, p).toStringAsFixed(3);

  double _aboveWater(FlightWorld w, vm.Vector3 p) =>
      p.length - w.surfaceRadius(p.normalized());

  /// De costado y un poco arriba del buzo, bajo el agua.
  void _frameDiver(FlightState r) {
    final up = r.position.normalized();
    final side = _side!;
    _eye = r.position + side * 1.2 + up * 0.35;
    _look = r.position.clone();
  }

  /// Hacia dónde mira la cámara (como el pez a mano, §5.2).
  vm.Vector3? _camLook(WorldGame game) {
    final m = game.cameraNode.globalTransform;
    final f = vm.Vector3(m.storage[8], m.storage[9], m.storage[10]);
    if (f.length2 < 1e-8) return null;
    return f..normalize();
  }

  SchoolFish? _nearestFish(WildController wild, vm.Vector3 from) {
    SchoolFish? best;
    var bestD = double.infinity;
    for (final f in wild.debugFish) {
      if (f.fade < 0.5) continue;
      final d = f.position.distanceToSquared(from);
      if (d < bestD) {
        bestD = d;
        best = f;
      }
    }
    return best;
  }

  double? _nearestFishDist(WildController wild, vm.Vector3 from) {
    final f = _nearestFish(wild, from);
    return f?.position.distanceTo(from);
  }

  /// Dirección (en planta) que aleja de todos los peces cerca.
  vm.Vector3? _awayFromFish(WildController wild, vm.Vector3 from) {
    final up = from.normalized();
    final sum = vm.Vector3.zero();
    for (final f in wild.debugFish) {
      final d = from - f.position;
      final l = d.length;
      if (l < 1e-6 || l > 6) continue;
      sum.addScaled(d, 1 / (l * l));
    }
    sum.sub(up * sum.dot(up));
    if (sum.length2 < 1e-10) return null;
    return sum..normalize();
  }

  (vm.Vector3, vm.Vector3)? _shore;
  vm.Vector3? _sea;

  /// El mar abierto (marejada ≥ 0,5) más cerca de [from], a ≤ 4000 u.
  vm.Vector3? _openSea(FlightWorld w, TerrainSampler s, vm.Vector3 from) {
    final up = from.normalized();
    final t = _tangent(up), b = up.cross(t)..normalize();
    for (var r = 0.0; r < 4000; r += 40) {
      final n = math.max(1, (2 * math.pi * r / 40).ceil());
      for (var k = 0; k < n; k++) {
        final a = 2 * math.pi * k / n;
        final p = (from + t * (r * math.cos(a)) + b * (r * math.sin(a)))
            .normalized();
        if (s.swell(p.x, p.y, p.z) >= 0.5 && w.isWater(p)) return p;
      }
    }
    return null;
  }

  /// Agua de 2,6–6 u de hondo con tierra a 6 u hacia algún lado: la
  /// dirección (unitaria) del punto y hacia dónde queda la tierra.
  (vm.Vector3, vm.Vector3)? _shoreWater(FlightWorld w, vm.Vector3 from) {
    final up = from.normalized();
    final t = _tangent(up), b = up.cross(t)..normalize();
    for (var r = 0.0; r < 1500; r += 6) {
      final n = math.max(1, (2 * math.pi * r / 6).ceil());
      for (var k = 0; k < n; k++) {
        final a = 2 * math.pi * k / n;
        final p = (from + t * (r * math.cos(a)) + b * (r * math.sin(a)))
            .normalized();
        if (!w.isWater(p)) continue;
        final deep = w.surfaceRadius(p) - w.floorRadius(p);
        if (deep < 2.6 || deep > 6) continue;
        final pt = _tangent(p), pb = p.cross(pt)..normalize();
        for (var j = 0; j < 8; j++) {
          final aa = 2 * math.pi * j / 8;
          final o = (pt * math.cos(aa) + pb * math.sin(aa))..normalize();
          final land = (p * w.surfaceRadius(p) + o * 6).normalized();
          final near = (p * w.surfaceRadius(p) + o * 3).normalized();
          if (!w.isWater(land) && w.isWater(near)) return (p, o);
        }
      }
    }
    return null;
  }

  /// El punto de agua con ≥ [depth] u de hondo (y hondo a 6 u a los
  /// cuatro lados) más cerca de [from], en la superficie.
  vm.Vector3? _deepWater(FlightWorld w, vm.Vector3 from, double depth) {
    final up = from.normalized();
    final t = _tangent(up), b = up.cross(t)..normalize();
    for (var r = 0.0; r < 1500; r += 12) {
      final n = math.max(1, (2 * math.pi * r / 12).ceil());
      for (var k = 0; k < n; k++) {
        final a = 2 * math.pi * k / n;
        final p = (from + t * (r * math.cos(a)) + b * (r * math.sin(a)))
            .normalized();
        if (!w.isWater(p)) continue;
        if (w.surfaceRadius(p) - w.floorRadius(p) < depth) continue;
        var open = true;
        for (final o in [t, -t, b, -b]) {
          final p2 = (p * w.surfaceRadius(p) + o * 6).normalized();
          if (!w.isWater(p2) ||
              w.surfaceRadius(p2) - w.floorRadius(p2) < depth * 0.7) {
            open = false;
            break;
          }
        }
        if (!open) continue;
        return p * w.surfaceRadius(p);
      }
    }
    return null;
  }

  static vm.Vector3 _tangent(vm.Vector3 up) =>
      up.cross(up.y.abs() < 0.9 ? vm.Vector3(0, 1, 0) : vm.Vector3(1, 0, 0))
        ..normalize();

  bool _fail(String why) {
    _log(why);
    _write('estado.txt', 'fin');
    return false;
  }

  String? _lastShot;

  void _shot(String name) {
    if (_lastShot == name) return;
    _lastShot = name;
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
