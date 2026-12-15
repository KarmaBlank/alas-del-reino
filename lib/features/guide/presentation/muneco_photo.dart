import 'dart:async';
import 'dart:io';

import 'package:vector_math/vector_math.dart' as vm;

import '../../camp/presentation/camp_controller.dart';
import '../../combat/presentation/combat_controller.dart';
import '../../flight/domain/flight_state.dart';
import '../data/practice_site.dart';
import '../domain/combat_course.dart';
import 'guide_controller.dart';

/// `--foto-muneco <carpeta>` (`tutorial_combate.md` §3): con `--prueba`,
/// lleva la guía al paso «Pega 3 veces a la diana · esquiva el brazo
/// cuando brille», se para frente al muñeco de brazo y saca: la diana de
/// frente (el brazo colgando), el brazo con el aviso y la esquiva (y el
/// contador después). Cada vista se anuncia en `estado.txt`.
class MunecoPhoto {
  MunecoPhoto._();

  /// Carpeta de las fotos (null: apagado). La pone `main.dart`.
  static String? dir;

  static MunecoPhoto? _run;

  static void start() {
    if (dir == null || _run != null) return;
    final run = _run = MunecoPhoto._();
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
  bool _hooked = false;
  vm.Vector3? _eye, _look;
  vm.Vector3? _arm, _face;
  String? _lastShot;
  double _away = 3.6;

  bool _tick(double dt) {
    final camp = CampController.live;
    final combat = CombatController.live;
    final guide = GuideController.live;
    if (camp == null || combat == null || guide == null) return true;
    final game = camp.game;
    if (!game.loadTimes.containsKey('shaders')) return true;
    if (game.planetSeed == null) return true;
    _clock += dt;
    if (!_hooked) {
      _hooked = true;
      final previous = game.onBuildFrame;
      game.onBuildFrame = (dt) {
        previous?.call(dt);
        if (_eye != null) {
          game.followOverride(_eye, (_look! - _eye!)..normalize(), 1);
        }
      };
    }
    if (_arm != null && _phase < 9) _stand(camp);
    // En 3.ª persona: que se vea el viajero.
    if (_phase >= 1 && game.firstPersonAmount > 0.01) game.zoom(40);
    switch (_phase) {
      case 0:
        if (_clock < 12 || game.localState.mounted) return true;
        final l = PracticeSite.of(game.flightWorld.sampler);
        final d = l.armDummy.normalized();
        _arm = d * game.flightWorld.surfaceRadius(d);
        // El de brazo mira al armero.
        final f = -l.forward;
        _face = (f - d * f.dot(d))..normalize();
        // La guía en el paso 4, con espada y escudo.
        guide.photoCourse(CourseStep.dodge, CourseStyle.shield);
        _log('Muñeco de brazo en $_arm');
        _phase = 1;
        _at = _clock;
      case 1:
        // Lejos (fuera de su alcance): quieto, el brazo cuelga; la diana
        // de frente.
        _away = 3.6;
        _frontView(0.25);
        if (_clock - _at > 5) {
          _shot('diana_de_frente');
          _phase = 2;
          _at = _clock;
        }
      case 2:
        if (_clock - _at > 1.2) {
          // Cerca, a tiro del brazo: despierta.
          _away = 1.3;
          _sideView();
          _phase = 3;
          _at = _clock;
        }
      case 3:
        // El aviso: alzado, temblando y brillando.
        // (La captura de afuera llega ~0,4 s después: se pide al empezar.)
        if (combat.practiceArmWarning > 0.05) {
          _shot('brazo_aviso');
          _phase = 4;
          _at = _clock;
        }
      case 4:
        // Al siguiente aviso, esquiva.
        if (_clock - _at > 1.0 && combat.practiceArmWarning > 0.3) {
          game.dodge();
          _shot('esquiva');
          _phase = 5;
          _at = _clock;
        }
      case 5:
        if (_clock - _at > 1.6) {
          _shot('esquiva_contador');
          _phase = 6;
          _at = _clock;
        }
      case 6:
        if (_clock - _at > 1.0) {
          _shot('fin');
          return false;
        }
    }
    return true;
  }

  /// Parado frente al muñeco, a [_away] u, mirándolo.
  void _stand(CampController camp) {
    if (_phase == 5) return; // que la esquiva se mueva
    final game = camp.game;
    final rider = game.localState.rider;
    final at = _arm! + _face! * _away;
    final up = at.normalized();
    rider.position.setFrom(up * (game.flightWorld.surfaceRadius(up) + 0.12));
    final f = -_face!;
    rider.forward = (f - up * f.dot(up))..normalize();
    rider.speed = 0;
    rider.mode = MotionMode.grounded;
  }

  /// Detrás del viajero, a la altura del pecho del muñeco.
  void _frontView(double side) {
    final up = _arm!.normalized();
    final s = up.cross(_face!)..normalize();
    _eye = _arm! + _face! * 1.5 + up * 0.42 + s * side;
    _look = _arm! + up * 0.36;
  }

  /// De costado y un poco atrás: el viajero, el brazo y el barrido.
  void _sideView() {
    final up = _arm!.normalized();
    final s = up.cross(_face!)..normalize();
    _eye = _arm! + _face! * (_away + 0.9) + s * 1.1 + up * 0.6;
    _look = _arm! + _face! * (_away * 0.45) + up * 0.38;
  }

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
      File('$d${Platform.pathSeparator}$file').writeAsStringSync(text,
          mode: append ? FileMode.append : FileMode.write);
    } on FileSystemException {
      // Sin carpeta.
    }
  }
}
