import 'dart:async';
import 'dart:io';

import 'package:vector_math/vector_math.dart' as vm;

import '../../flight/domain/flight_world.dart';
import '../../wildlife/presentation/fauna_photo.dart';
import '../domain/creature_family.dart';
import 'creature_controller.dart';

/// `--foto-pulido <carpeta>` (`criaturas.md` §5.2.3, §17.13.1): en un
/// llano, (1) una salvaje territorial a 7 u con su marca sobre la cabeza,
/// de cerca y desde el hombro; (2) el Cachorro alado domado y afuera: el
/// viajero se aleja 22 u y lo alcanza volando (3 cuadros). Cada vista va
/// a `estado.txt` (la captura de afuera la toma).
class PulidoPhoto {
  PulidoPhoto(this.dir);

  final String dir;

  /// Carpeta (null: apagado). La pone `main.dart`.
  static String? on;

  /// La salvaje que te puede atacar (Lobo de ventisca) y la alada.
  static const hostile = 35, winged = 133;

  static void start() {
    final d = on;
    if (d == null) return;
    final run = PulidoPhoto(d);
    var last = DateTime.now();
    Timer.periodic(const Duration(milliseconds: 16), (t) {
      final now = DateTime.now();
      final dt = (now.difference(last).inMicroseconds / 1e6).clamp(0.0, 0.1);
      last = now;
      if (!run.tick(dt)) t.cancel();
    });
  }

  double _clock = 0, _at = 0;
  int _phase = 0, _shot = 0;
  vm.Vector3? _eye, _look, _spot, _dir;
  String? _key;
  void Function(double dt)? _hook;

  bool tick(double dt) {
    if (_phase == 9) return false;
    final cc = CreatureController.live;
    if (cc == null) return true;
    final game = cc.game;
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
    final r = game.localState.rider;
    SpeciesDef sp(int n) => codexSpecies.firstWhere((s) => s.number == n);
    switch (_phase) {
      case 0:
        if (_clock < 12 || game.localState.mounted) return true;
        if (game.firstPersonAmount > 0.01) {
          game.zoom(40);
          return true;
        }
        final flat = FaunaPhoto.flatSpot(w, r.position);
        if (flat == null) return _end();
        _spot = flat.$1;
        _dir = flat.$2;
        FaunaPhoto.stand(w, r, _spot!, _dir!);
        final at = _ground(w, _spot! + _dir! * 7);
        _key = cc.debugSpawnWild(sp(hostile), at, heading: -_dir!);
        cc.debugHold(_key!);
        _phase = 1;
        _at = _clock;
      case 1:
        // Desde el hombro del viajero, hacia la salvaje.
        FaunaPhoto.stand(w, r, _spot!, _dir!);
        final up = _spot!.normalized();
        final side = up.cross(_dir!)..normalize();
        final b = cc.debugBody(_key!);
        if (b == null) return true;
        _look = b.headPosition;
        _eye = _spot! - _dir! * 1.2 + side * 0.6 + up * 0.9;
        if (_clock - _at > 4 && _shot == 0) {
          _write('1_hostil_hombro');
          _shot = 1;
        }
        // Y de cerca, de lado.
        if (_clock - _at > 5) {
          _eye = b.headPosition + side * 2.2 + up * 0.4 - _dir! * 0.6;
        }
        if (_clock - _at > 6.5 && _shot == 1) {
          _write('2_hostil_cerca');
          _shot = 2;
        }
        if (_clock - _at < 7.5) return true;
        cc.debugRemoveWild(_key!);
        cc.devTame(sp(winged));
        _phase = 2;
        _at = _clock;
      case 2:
        // El cachorro sale a tu lado; esperar a que se asiente.
        FaunaPhoto.stand(w, r, _spot!, _dir!);
        if (_clock - _at < 4) return true;
        _phase = 3;
        _at = _clock;
        _shot = 0;
      case 3:
        // El viajero se aleja 22 u de golpe: el cachorro lo alcanza
        // volando. La cámara de lado sigue al cachorro.
        final far = _ground(w, _spot! + _dir! * 22);
        FaunaPhoto.stand(w, r, far, _dir!);
        final b = cc.debugCompanion;
        if (b == null) {
          if (_clock - _at > 10) return _end();
          return true;
        }
        final up = b.center.normalized();
        final side = up.cross(_dir!)..normalize();
        _look = b.center.clone();
        _eye = b.center + side * 5 + up * 1.0;
        final t = _clock - _at;
        for (final (k, at) in [(0, 0.8), (1, 1.6), (2, 2.4)]) {
          if (_shot == k && t > at) {
            _write('${3 + k}_alado_${b.airborne ? 'vuela' : 'suelo'}');
            _shot = k + 1;
          }
        }
        if (t < 6) return true;
        if (_shot == 3) {
          _write('6_alado_llega_${b.airborne ? 'vuela' : 'suelo'}');
        }
        _phase = 4;
        _at = _clock;
      case 4:
        if (_clock - _at > 1) return _end();
    }
    return true;
  }

  vm.Vector3 _ground(FlightWorld w, vm.Vector3 p) {
    final up = p.normalized();
    return up * w.surfaceRadius(up);
  }

  bool _end() {
    _write('fin');
    _phase = 9;
    return false;
  }

  void _write(String text) {
    try {
      Directory(dir).createSync(recursive: true);
      File('$dir${Platform.pathSeparator}estado.txt').writeAsStringSync(text);
    } on FileSystemException {
      // Sin carpeta.
    }
  }
}
