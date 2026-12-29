import 'dart:async';
import 'dart:io';
import 'dart:math' as math;

import 'package:vector_math/vector_math.dart' as vm;

import '../../camp/domain/local_lights.dart';
import '../../flight/domain/flight_state.dart';
import '../../flight/domain/flight_world.dart';
import '../../world/presentation/world_game.dart';
import '../../creatures/domain/creature_genome.dart';
import '../domain/fauna_species.dart';
import '../domain/game_animals.dart';
import 'wild_controller.dart';

/// `--foto-fauna <carpeta>` (`fauna_por_planeta.md` §8.2): en un llano, el
/// viajero de pie y, a su lado, cada animal quieto, de a uno. La cámara
/// los mira de lado a la misma distancia, para comparar los tamaños.
/// Cada vista va a `estado.txt` (la captura de afuera la toma).
class FaunaPhoto {
  FaunaPhoto(this.dir);

  final String dir;

  /// Carpeta (null: apagado). La pone `main.dart`.
  static String? on;

  /// Arranca el recorrido con su propio reloj.
  static void start() {
    final d = on;
    if (d == null) return;
    final run = FaunaPhoto(d);
    var last = DateTime.now();
    Timer.periodic(const Duration(milliseconds: 16), (t) {
      final now = DateTime.now();
      final dt = (now.difference(last).inMicroseconds / 1e6).clamp(0.0, 0.1);
      last = now;
      if (!run.tick(dt)) t.cancel();
    });
  }

  static const animals = [
    Animals.deer,
    Animals.aurochs,
    Animals.sheep,
    Animals.pig,
    Animals.goat,
    Animals.boar,
    Animals.hen,
    Animals.rabbit,
    Animals.pheasant,
    Animals.fox,
  ];

  double _clock = 0, _at = 0;
  int _phase = 0, _i = 0;
  vm.Vector3? _eye, _look, _spot, _dir;
  void Function(double dt)? _hook;

  /// `--trote` (`fauna_por_planeta.md` §6, (e)): cada animal al trote
  /// (1,3 largos de pata por segundo), la cámara de lado siguiéndolo, y 4
  /// cuadros separados 0,35 s.
  static bool trot = false;

  /// `--huida` (`criaturas.md` §5.2.4): cada animal arranca mirando al
  /// viajero y huye a su rapidez; la cámara de lado lo sigue y saca 3 cuadros
  /// (0,4, 0,9 y 1,4 s).
  static bool flee = false;
  static const fleeShots = [0.4, 0.9, 1.4];
  static const fleeAnimals = [
    Animals.deer,
    Animals.aurochs,
    Animals.boar,
    Animals.pheasant,
    Animals.fox,
    Animals.rabbit,
    Animals.hen,
  ];

  static const trotAnimals = [
    Animals.deer,
    Animals.aurochs,
    Animals.sheep,
    Animals.pig,
    Animals.hen,
  ];

  List<AnimalDef> get _list =>
      flee ? fleeAnimals : (trot ? trotAnimals : animals);

  /// Un paso; false al terminar.
  bool tick(double dt) {
    if (_phase == 9) return false;
    final wild = WildController.live;
    if (wild == null) return true;
    final game = wild.game;
    if (!game.loadTimes.containsKey('shaders')) return true;
    _clock += dt;
    _hookCamera(game);
    if (fires && !_lit) {
      _lit = true;
      wild.camp.lightHooks.add(_askFires);
    }
    if ((trot || flee) && _phase >= 1 && _phase <= 2) return _trot(wild, dt);
    final w = game.flightWorld;
    final r = game.localState.rider;
    switch (_phase) {
      case 0:
        if (_clock < 12) return true;
        if (game.localState.mounted) return true;
        if (game.firstPersonAmount > 0.01) {
          game.zoom(40);
          return true;
        }
        final flat = _flatSpot(w, r.position);
        if (flat == null) {
          _write('estado.txt', 'fin');
          _phase = 9;
          return false;
        }
        _spot = flat.$1;
        _dir = flat.$2;
        _phase = 1;
        _at = _clock;
      case 1:
        // El viajero mirando a +dir; el animal a su lado, a la misma
        // distancia de la cámara, mirando igual (de perfil).
        _stand(w, r, _spot!, _dir!);
        final def = animals[_i];
        final up = _spot!.normalized();
        final side = up.cross(_dir!)..normalize();
        final gap = 0.25 + def.length * 0.6;
        wild.debugPlace(def, _spot! + _dir! * gap, _dir!);
        final mid = _spot! + _dir! * (gap * 0.5) + up * 0.25;
        final d = 1.4 + def.length * 1.2;
        _eye = mid + side * d + up * 0.05;
        _look = mid;
        _phase = 2;
        _at = _clock;
      case 2:
        _stand(w, r, _spot!, _dir!);
        if (_clock - _at > 2.5) {
          _write('estado.txt', '${_i + 1}_${_slug(animals[_i].name)}');
        }
        if (_clock - _at < 3.5) return true;
        wild.debugRemove(990001);
        _i++;
        _phase = _i < animals.length ? 1 : 3;
        _at = _clock;
      case 3:
        _write('estado.txt', 'fin');
        _phase = 9;
    }
    return true;
  }

  /// `ALAS_FOTO_FUEGOS=1`: doce luces de fogata alrededor (el tope de
  /// Alta), para ver que cada animal recibe las suyas (`rendimiento.md`
  /// §10.17).
  static final bool fires = Platform.environment['ALAS_FOTO_FUEGOS'] == '1';
  bool _lit = false;

  void _askFires(LocalLightPicker lights) {
    final spot = _spot, dir = _dir;
    if (spot == null || dir == null) return;
    final up = spot.normalized(), side = up.cross(dir)..normalize();
    for (var i = 0; i < LocalLightPicker.maxLights; i++) {
      final a = i * 2.4, r = 0.9 + i * 0.35;
      lights.ask('foto-fuego-$i')
        ..position.setFrom(spot +
            dir * (0.6 + r * math.cos(a)) +
            side * (r * math.sin(a)) +
            up * 0.35)
        ..range = 2.2
        ..color.setValues(1, i.isEven ? 0.55 : 0.8, 0.25)
        ..intensity = 1.2;
    }
  }

  vm.Vector3? _pos;

  bool _trot(WildController wild, double dt) {
    final game = wild.game;
    final w = game.flightWorld;
    final r = game.localState.rider;
    final def = _list[_i];
    final up0 = _spot!.normalized();
    // El viajero atrás y a un lado: no lo asusta ni tapa.
    _stand(w, r, _spot! - _dir! * 6, _dir!);
    if (_phase == 1) {
      _pos = _spot!.clone();
      // Huyendo, arranca mirando al viajero (de espaldas a donde huye).
      wild.debugPlace(def, _pos!, flee ? -_dir! : _dir!);
      _phase = 2;
      _at = _clock;
    }
    final a = wild.debugAgent(990001);
    if (a == null) return true;
    final s = FaunaSpecies.of(def.kind);
    final leg = s == null ? def.length * 0.4 : CreatureGenome(s, 1).legLength;
    final v = flee ? def.fleeSpeed : leg * 1.3;
    // Arranca de a poco (un segundo) y sigue derecho por el llano; huyendo,
    // el cerebro sale de golpe.
    final t = _clock - _at;
    final speed = flee ? v : v * (t / 1.0).clamp(0.0, 1.0);
    final p = (_pos! + _dir! * (speed * dt)).normalized();
    _pos = p * w.floorRadius(p);
    a.position.setFrom(_pos!);
    a.heading.setFrom(_dir!);
    a.speed = speed;
    final side = up0.cross(_dir!)..normalize();
    final d = 0.35 + def.length * 3.2;
    _look = _pos! + up0 * (def.length * 0.45);
    _eye = _look! + side * d + up0 * 0.03;
    if (flee) {
      // La cámara sigue al cuerpo (no al cerebro) y más lejos.
      final body = wild.debugBodyCenter(990001);
      if (body != null) {
        _look = body + up0 * (def.length * 0.3);
        _eye = _look! + side * (d * 1.6) + up0 * 0.3;
      }
      // Quieta 1 s antes de huir, para que el cuerpo se asiente mirando.
      final ft = t - 1.0;
      if (ft < 0) {
        a.position.setFrom(_spot!);
        _pos!.setFrom(_spot!);
        a.heading.setFrom(-_dir!);
        a.speed = 0;
      }
      for (var k = 0; k < fleeShots.length; k++) {
        if (ft >= fleeShots[k] && (k + 1 == fleeShots.length || ft < fleeShots[k + 1])) {
          _write('estado.txt', '${_i + 1}_${_slug(def.name)}_huida_${k + 1}');
        }
      }
      if (ft < fleeShots.last + 0.5) return true;
    } else {
      final k = ((t - 2.5) / 0.35).floor();
      if (t >= 2.5 && k < 4) {
        _write('estado.txt', '${_i + 1}_${_slug(def.name)}_trote_${k + 1}');
      }
      if (t < 2.5 + 4 * 0.35 + 0.3) return true;
    }
    wild.debugRemove(990001);
    _i++;
    _phase = _i < _list.length ? 1 : 3;
    _at = _clock;
    return true;
  }

  void _hookCamera(WorldGame game) {
    if (_hook != null && identical(game.onBuildFrame, _hook)) return;
    final previous = game.onBuildFrame;
    _hook = (dt) {
      previous?.call(dt);
      if (_eye != null) {
        game.followOverride(_eye, (_look! - _eye!)..normalize(), 1);
      }
    };
    game.onBuildFrame = _hook;
  }

  static void stand(
    FlightWorld w,
    FlightState r,
    vm.Vector3 at,
    vm.Vector3 dir,
  ) => _standAt(w, r, at, dir);

  void _stand(FlightWorld w, FlightState r, vm.Vector3 at, vm.Vector3 dir) =>
      _standAt(w, r, at, dir);

  static void _standAt(
    FlightWorld w,
    FlightState r,
    vm.Vector3 at,
    vm.Vector3 dir,
  ) {
    final up = at.normalized();
    final f = dir - up * dir.dot(up);
    r
      ..position = up * (w.surfaceRadius(up) + 0.3)
      ..forward = f.normalized()
      ..speed = 0
      ..mode = MotionMode.grounded
      ..inWater = false;
  }

  /// Un llano cerca de [from]: 6 u sin agua y con la tierra a ±0,08 u.
  /// Un llano cerca de [from] (también para `--rebano`).
  static (vm.Vector3, vm.Vector3)? flatSpot(FlightWorld w, vm.Vector3 from) =>
      _flatSpotOf(w, from);

  (vm.Vector3, vm.Vector3)? _flatSpot(FlightWorld w, vm.Vector3 from) =>
      _flatSpotOf(w, from);

  static (vm.Vector3, vm.Vector3)? _flatSpotOf(
    FlightWorld w,
    vm.Vector3 from,
  ) {
    final up0 = from.normalized();
    final t0 = _tangent(up0), b0 = up0.cross(t0)..normalize();
    for (var rad = 0.0; rad < 600; rad += 4) {
      final n = math.max(1, (2 * math.pi * rad / 4).ceil());
      for (var k = 0; k < n; k++) {
        final a = 2 * math.pi * k / n;
        final p = from + t0 * (rad * math.cos(a)) + b0 * (rad * math.sin(a));
        final up = p.normalized();
        if (w.isWater(up)) continue;
        final h0 = w.surfaceRadius(up);
        final t = _tangent(up), b = up.cross(t)..normalize();
        for (var j = 0; j < 8; j++) {
          final c = 2 * math.pi * j / 8;
          final dir = t * math.cos(c) + b * math.sin(c);
          final side = up.cross(dir)..normalize();
          var worst = 0.0;
          for (var x = -2.0; x <= 3 && worst <= 0.08; x += 0.5) {
            for (final y in [-0.5, 0.0, 3.0]) {
              final q = (up * h0 + dir * x + side * y).normalized();
              worst = w.isWater(q)
                  ? 99
                  : math.max(worst, (w.surfaceRadius(q) - h0).abs());
            }
          }
          if (worst <= 0.08) return (up * h0, dir);
        }
      }
    }
    return null;
  }

  static vm.Vector3 _tangent(vm.Vector3 up) =>
      up.cross(up.y.abs() < 0.9 ? vm.Vector3(0, 1, 0) : vm.Vector3(1, 0, 0))
        ..normalize();

  static String _slug(String name) => name
      .toLowerCase()
      .replaceAll(RegExp('[áà]'), 'a')
      .replaceAll(RegExp('[éè]'), 'e')
      .replaceAll(RegExp('[íì]'), 'i')
      .replaceAll(RegExp('[óò]'), 'o')
      .replaceAll(RegExp('[úù]'), 'u')
      .replaceAll('ñ', 'n')
      .replaceAll(RegExp('[^a-z0-9]+'), '_');

  void _write(String file, String text) {
    try {
      Directory(dir).createSync(recursive: true);
      File('$dir${Platform.pathSeparator}$file').writeAsStringSync(text);
    } on FileSystemException {
      // Sin carpeta.
    }
  }
}
