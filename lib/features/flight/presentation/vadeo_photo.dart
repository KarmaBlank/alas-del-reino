import 'dart:async';
import 'dart:io';
import 'dart:math' as math;

import 'package:vector_math/vector_math.dart' as vm;

import '../../camp/presentation/camp_controller.dart';
import '../../combat/domain/combat_items.dart';
import '../../planet/domain/sea_waves.dart';
import '../../world/data/planet_flight_world.dart';
import '../domain/flight_state.dart';

/// `--foto-vadeo <carpeta>` (`pesca_y_cocina.md` §5.4.2): con `--prueba`,
/// busca una costa de mar que baje de a poco, pone al viajero con la
/// espada en la mano a cada hondura (tobillo, rodilla, cintura, nadando y
/// en la playa a ras del agua) y saca la foto de costado, cerca de las
/// piernas. Después camina del seco al hondo y vuelve, anotando cada
/// cambio de estado. Cada vista se anuncia en `estado.txt` y lo medido
/// va a `medidas.txt`.
class VadeoPhoto {
  VadeoPhoto._();

  /// Carpeta de las fotos (null: apagado). La pone `main.dart`.
  static String? dir;

  static VadeoPhoto? _run;

  static void start() {
    if (dir == null || _run != null) return;
    final run = _run = VadeoPhoto._();
    var last = DateTime.now();
    Timer.periodic(const Duration(milliseconds: 16), (t) {
      final now = DateTime.now();
      final dt = now.difference(last).inMicroseconds / 1e6;
      last = now;
      if (!run._tick(dt.clamp(0.0, 0.1))) t.cancel();
    });
  }

  /// Las vistas: (nombre, hondura buscada en u; −1: la playa a ras).
  static const _views = [
    ('0_banco_de_arena', -2.0),
    ('1_playa_a_ras_del_mar', -1.0),
    ('1b_playa_con_oleaje', -3.0),
    ('2_agua_al_tobillo', 0.05),
    ('3_vadeo_rodilla', 0.16),
    ('4_vadeo_cintura', 0.26),
    ('5_nadando', 0.6),
  ];

  double _clock = 0, _at = 0;
  int _phase = 0, _view = 0;
  bool _leftFirst = false;
  void Function(double dt)? _hook;
  vm.Vector3? _eye, _look;

  /// La costa: un punto en tierra a ras del mar y hacia dónde baja.
  vm.Vector3? _beach, _toSea;

  /// Hacia el agua en la vista de ahora (la cámara mira desde ahí).
  vm.Vector3? _viewSea;
  WaterStance? _lastStance;
  bool? _lastAfloat;
  double _walkFrom = 0;
  int _changes = 0;

  bool _tick(double dt) {
    final camp = CampController.live;
    if (camp == null) return true;
    final game = camp.game;
    if (!game.loadTimes.containsKey('shaders')) return true;
    _clock += dt;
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
    final w = game.flightWorld;
    final rider = game.localState.rider;
    switch (_phase) {
      case 0:
        if (_clock < 12 || game.localState.mounted) return true;
        if (game.firstPersonAmount > 0.01) {
          if (!_leftFirst) {
            _leftFirst = true;
            game.zoom(1);
          }
          return true;
        }
        if (camp.hudVisible.value) camp.hudVisible.value = false;
        game.weather?.force(0, game.worldTime - 60);
        final inv = camp.inventory;
        if (inv.count(CombatItems.espada) == 0) inv.add(CombatItems.espada, 1);
        final slot = inv.bringToBar(CombatItems.espada,
            swapWith: () => camp.selected.value);
        if (slot != null) camp.select(slot);
        final c = _coast(w, rider.position);
        if (c == null) return _fail('Sin costa de mar que baje de a poco.');
        _beach = c.$1;
        _toSea = c.$2;
        final b = _beach!.normalized();
        _log('Costa: la playa a ${(w.surfaceRadius(b) - w.seaRadius).toStringAsFixed(3)} '
            'u sobre el mar; oleaje ${w.sampler.swell(b.x, b.y, b.z).toStringAsFixed(3)}.');
        _profile(w);
        _next(1);
      case 1:
        // Cada vista: ponerlo, esperar que se asiente y sacar.
        final (name, depth) = _views[_view];
        final t = _clock - _at;
        if (t < 0.05) {
          _viewSea = _toSea;
          final at = depth < -2.5
              ? _surfBeach(w, rider.position)
              : depth < -1.5
                  ? _sandbar(w, rider.position)
                  : (depth < 0 ? _beach! : _spotAt(w, depth));
          if (at == null) {
            _log('$name: no hay agua de ${depth.toStringAsFixed(2)} u en la costa.');
            _advance();
            return true;
          }
          final d = at.normalized();
          rider
            ..position = d * (w.surfaceRadius(d) + 0.12)
            ..forward = _side(d)
            ..speed = 0
            ..climb = 0
            ..mode = MotionMode.grounded
            ..stance = WaterStance.walk
            ..stanceHeld = 0
            ..wadeDepth = 0;
        }
        // De costado, a la altura de las piernas.
        final up = rider.position.normalized();
        final feet = rider.position - up * 0.12;
        _look = feet + up * 0.18;
        _eye = feet + _viewSea! * 1.6 + up * 0.3 - rider.forward * 0.2;
        if (t > 2.5 && _lastShot != name) {
          _shot(name);
          _measure(name, w, rider);
        }
        if (t > 3.2) _advance();
      case 2:
        // Camina del seco al hondo y vuelve: cada cambio de estado.
        final t = _clock - _at;
        if (t < 0.05) {
          final d = _beach!.normalized();
          rider
            ..position = d * (w.surfaceRadius(d) + 0.12)
            ..forward = _toSea!.clone()
            ..speed = 0
            ..mode = MotionMode.grounded;
          _eye = null;
          _lastStance = null;
          _changes = 0;
          _walkFrom = 0;
        }
        final back = t > 9;
        game.debugWalk = (back ? -_toSea! : _toSea!) * 0.5;
        if (_lastStance != rider.stance || _lastAfloat != rider.afloat) {
          if (_lastStance != null) {
            _changes++;
            _log('Caminando (${back ? 'vuelve' : 'entra'}): a los '
                '${(t - _walkFrom).toStringAsFixed(2)} s, ${rider.stance.name}'
                '${rider.afloat ? ' (flota)' : ''}, hondura '
                '${rider.wadeDepth.toStringAsFixed(3)} u.');
          }
          _lastStance = rider.stance;
          _lastAfloat = rider.afloat;
        }
        if (t > 18) {
          game.debugWalk = null;
          _log('Caminando: $_changes cambios de estado en total.');
          _write('estado.txt', 'fin');
          return false;
        }
    }
    return true;
  }

  /// La hondura del agua en [d] (0 en tierra).
  static double _depth(PlanetFlightWorld w, vm.Vector3 d) =>
      w.isWater(d) ? w.surfaceRadius(d) - w.floorRadius(d) : 0;

  /// Lo que se ve y lo que mide: hondura, estado, el agua dibujada contra
  /// los pies.
  void _measure(String name, PlanetFlightWorld w, FlightState rider) {
    final d = rider.position.normalized();
    final r = w.seaRadius;
    final feet = rider.position.length - 0.12;
    final swell = w.sampler.swell(d.x, d.y, d.z);
    final wave = w.surfaceRadius(d) - r;
    _log('$name: hondura ${_depth(w, d).toStringAsFixed(3)} u, '
        'estado ${rider.stance.name}${rider.afloat ? ' (flota)' : ''}, '
        'en el agua ${rider.inWater}; pies a ${(feet - r).toStringAsFixed(3)} u '
        'del nivel del mar, el agua dibujada a ${wave.toStringAsFixed(3)} '
        '(oleaje ${swell.toStringAsFixed(3)}).');
  }

  /// Una playa que da al mar abierto (oleaje ≥ 0,3): tierra a ≤ 0,15 u
  /// sobre el mar con agua a 1,5 u. Ahí las olas (hasta ±1,2 u) tapaban la
  /// arena; anota cuánto suben ahora a 1, 2 y 4 u mar adentro.
  vm.Vector3? _surfBeach(PlanetFlightWorld w, vm.Vector3 from) {
    final up = from.normalized();
    final t = _tangent(up), b = up.cross(t)..normalize();
    final r = w.seaRadius;
    // Grueso cada 25 u (oleaje entre 0,3 y 0,95: cerca de una costa
    // abierta) y, en cada candidato, fino cada 1 u.
    for (var rad = 0.0; rad < 6000; rad += 25) {
      final n = math.max(1, (2 * math.pi * rad / 25).ceil());
      for (var k = 0; k < n; k++) {
        final a = 2 * math.pi * k / n;
        final c = from + t * (rad * math.cos(a)) + b * (rad * math.sin(a));
        final cn = c.normalized();
        final cs = w.sampler.swell(cn.x, cn.y, cn.z);
        if (cs < 0.3 || cs > 0.95) continue;
        for (var fi = -12; fi <= 12; fi++) {
        for (var fj = -12; fj <= 12; fj++) {
        final p = (c + t * fi.toDouble() + b * fj.toDouble()).normalized();
        if (w.sampler.swell(p.x, p.y, p.z) < 0.3) continue;
        if (w.isWater(p)) continue;
        final h = w.surfaceRadius(p) - r;
        if (h < 0 || h > 0.15) continue;
        final pt = p * w.surfaceRadius(p);
        for (var j = 0; j < 8; j++) {
          final ang = j * math.pi / 4;
          final o = t * math.cos(ang) + b * math.sin(ang);
          if (!w.isWater((pt + o * 1.5).normalized())) continue;
          final sw = w.sampler.swell(p.x, p.y, p.z);
          final parts = <String>[];
          for (final s in [1.0, 2.0, 4.0]) {
            final q = (pt + o * s).normalized();
            final dd = w.isWater(q) ? r - w.floorRadius(q) : 0.0;
            parts.add('a $s u (hondura ${dd.toStringAsFixed(2)}): '
                '±${(w.waves.maxHeight * w.sampler.swell(q.x, q.y, q.z) * SeaWaves.shore(dd)).toStringAsFixed(3)}');
          }
          _log('Playa con oleaje: a ${rad.toStringAsFixed(0)} u, la arena a '
              '${h.toStringAsFixed(3)} u sobre el mar, oleaje ${sw.toStringAsFixed(2)}; '
              'sin apagar, las olas llegaban a ±${(w.waves.maxHeight * sw).toStringAsFixed(2)} u. '
              'Ahora: ${parts.join('; ')}.');
          _viewSea = (o - up * o.dot(up))..normalize();
          return pt;
        }
      }
        }
        }
    }
    return null;
  }

  /// Un banco de arena angosto: tierra a ≤ 0,15 u sobre el mar con agua a
  /// los dos lados a ≤ 1 u (como la orilla de las fotos de la pesca).
  vm.Vector3? _sandbar(PlanetFlightWorld w, vm.Vector3 from) {
    final up = from.normalized();
    final t = _tangent(up), b = up.cross(t)..normalize();
    final r = w.seaRadius;
    for (var rad = 0.0; rad < 2500; rad += 2) {
      final n = math.max(1, (2 * math.pi * rad / 2).ceil());
      for (var k = 0; k < n; k++) {
        final a = 2 * math.pi * k / n;
        final p = (from + t * (rad * math.cos(a)) + b * (rad * math.sin(a)))
            .normalized();
        if (w.isWater(p)) continue;
        final h = w.surfaceRadius(p) - r;
        if (h < 0 || h > 0.15) continue;
        final pt = p * w.surfaceRadius(p);
        for (var j = 0; j < 4; j++) {
          final ang = j * math.pi / 4;
          final o = t * math.cos(ang) + b * math.sin(ang);
          if (w.isWater((pt + o * 1.0).normalized()) &&
              w.isWater((pt - o * 1.0).normalized())) {
            final c = <double>[];
            for (final dx in [-0.3, 0.3]) {
              for (final dy in [-0.3, 0.3]) {
                final q = (pt + t * dx + b * dy).normalized();
                c.add(w.floorRadius(q) - r);
              }
            }
            _log('Banco de arena: a ${rad.toStringAsFixed(0)} u, el suelo a '
                '${h.toStringAsFixed(3)} u sobre el mar; las esquinas de una '
                'celda de 0,6 u: ${c.map((e) => e.toStringAsFixed(2)).join(' ')} '
                '(promedio ${(c.reduce((x, y) => x + y) / 4).toStringAsFixed(3)}).');
            _viewSea = (o - up * o.dot(up))..normalize();
            return pt;
          }
        }
      }
    }
    return null;
  }

  /// La hondura a lo largo de la costa, para el registro.
  void _profile(PlanetFlightWorld w) {
    final parts = <String>[];
    for (var s = 0.0; s <= 8; s += 0.5) {
      final d = (_beach! + _toSea! * s).normalized();
      parts.add('${s.toStringAsFixed(1)}:${_depth(w, d).toStringAsFixed(2)}');
    }
    _log('Perfil (u desde la playa: hondura): ${parts.join(' ')}');
  }

  /// El primer punto hacia el mar con [depth] de hondura (± 0,03).
  vm.Vector3? _spotAt(PlanetFlightWorld w, double depth) {
    for (var s = 0.0; s <= 12; s += 0.05) {
      final p = _beach! + _toSea! * s;
      final dd = _depth(w, p.normalized());
      if ((dd - depth).abs() < 0.03) return p;
    }
    return null;
  }

  /// La derecha de quien mira al mar.
  vm.Vector3 _side(vm.Vector3 up) => up.cross(_viewSea!)..normalize();

  /// Una costa de mar (no lago) cerca de [from]: tierra a ≤ 0,15 u sobre
  /// el mar y, hacia un lado, agua que baja de a poco hasta ≥ 0,7 u en
  /// 3–10 u.
  (vm.Vector3, vm.Vector3)? _coast(PlanetFlightWorld w, vm.Vector3 from) {
    final up = from.normalized();
    final t = _tangent(up), b = up.cross(t)..normalize();
    final r = w.seaRadius;
    for (var rad = 0.0; rad < 2000; rad += 4) {
      final n = math.max(1, (2 * math.pi * rad / 4).ceil());
      for (var k = 0; k < n; k++) {
        final a = 2 * math.pi * k / n;
        final p = (from + t * (rad * math.cos(a)) + b * (rad * math.sin(a)))
            .normalized();
        if (w.isWater(p)) continue;
        final h = w.surfaceRadius(p) - r;
        if (h < 0 || h > 0.15) continue;
        if (w.sampler.lakeLevel(p.x, p.y, p.z) != null) continue;
        final pt = p * w.surfaceRadius(p);
        for (var j = 0; j < 8; j++) {
          final ang = j * math.pi / 4;
          final o = t * math.cos(ang) + b * math.sin(ang);
          var last = 0.0, ok = true, deep = false;
          for (var s = 0.5; s <= 10 && ok && !deep; s += 0.25) {
            final q = (pt + o * s).normalized();
            final dd = _depth(w, q);
            if (s > 1.5 && dd <= 0) ok = false;
            if (dd < last - 0.05) ok = false;
            last = math.max(last, dd);
            if (dd >= 0.7) deep = s >= 3;
          }
          if (ok && deep) {
            return (pt, (o - up * o.dot(up))..normalize());
          }
        }
      }
    }
    return null;
  }

  static vm.Vector3 _tangent(vm.Vector3 up) {
    final a = up.x.abs() < 0.9 ? vm.Vector3(1, 0, 0) : vm.Vector3(0, 0, 1);
    return (a - up * a.dot(up))..normalize();
  }

  void _advance() {
    _view++;
    _at = _clock;
    if (_view >= _views.length) _next(2);
  }

  void _next(int phase) {
    _phase = phase;
    _at = _clock;
  }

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
