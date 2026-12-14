import 'dart:async';
import 'dart:io';


import '../../camp/presentation/camp_controller.dart';
import '../../world/presentation/world_game.dart';

/// `--foto-ave <carpeta>` (`rendimiento.md` §4.5): con `--prueba`, el ave
/// posada vista de costado y el viajero a pie en 3.ª y 1.ª persona, de día
/// y de noche, para comparar el look antes y después de un cambio de
/// dibujo. Cada vista se anuncia en `estado.txt` (el script de afuera
/// saca la foto) y lo que pasa va a `medidas.txt`.
class BirdPhoto {
  BirdPhoto._();

  /// Carpeta de las fotos (null: apagado). La pone `main.dart`.
  static String? dir;

  static BirdPhoto? _run;

  static void start() {
    if (dir == null || _run != null) return;
    final run = _run = BirdPhoto._();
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
  _Cam? _cam;
  void Function(double dt)? _hook;

  /// Las vistas, en orden: nombre, hora y qué cámara.
  static const _views = [
    ('1_ave_posada_dia', 11.0, _Cam.bird),
    ('2_viajero_3a_dia', 11.0, _Cam.third),
    ('3_viajero_1a_dia', 11.0, _Cam.first),
    ('4_ave_posada_noche', 22.0, _Cam.bird),
    ('5_viajero_3a_noche', 22.0, _Cam.third),
    ('6_viajero_1a_noche', 22.0, _Cam.first),
  ];

  bool _tick(double dt) {
    final camp = CampController.live;
    if (camp == null) return true;
    final game = camp.game;
    if (!game.loadTimes.containsKey('shaders')) return true;
    _clock += dt;
    // La cámara se pone en cada cuadro (si no, la de seguir la pisa).
    if (_hook == null || !identical(game.onBuildFrame, _hook)) {
      final previous = game.onBuildFrame;
      _hook = (dt) {
        previous?.call(dt);
        final cam = _cam;
        if (cam != null) _aim(game, cam);
      };
      game.onBuildFrame = _hook;
    }
    final t = _clock - _at;
    switch (_phase) {
      case 0:
        if (_clock < 10) return true;
        // A pie: si arranca montado, se baja.
        if (game.localState.mounted) {
          if (t > 2) {
            game.interact();
            _at = _clock;
          }
          return true;
        }
        game.setHour(11);
        game.callBird();
        _log('A pie; llamo al ave.');
        _next(1);
      case 1:
        // Que llegue y se pose.
        if (t > 15) _next(2);
      default:
        final i = _phase - 2;
        if (i >= _views.length) {
          _cam = null;
          game
            ..followOverride(null, null, 0)
            ..firstPersonView = false;
          _write('estado.txt', 'fin');
          return false;
        }
        final (name, hour, cam) = _views[i];
        if (t < 0.1) game.setHour(hour);
        _cam = cam;
        // 3 s para que asiente la cámara, la luz y la foto de afuera.
        if (t > 3) _shot(name);
        if (t > 5.5) _next(_phase + 1);
    }
    return true;
  }

  void _aim(WorldGame game, _Cam cam) {
    switch (cam) {
      case _Cam.bird:
        game.firstPersonView = false;
        final body = game.localState.bird.body;
        final b = body.position;
        final up = b.normalized();
        // De costado, a la altura del lomo.
        final side = up.cross(body.forward)..normalize();
        final eye = b + side * 4.5 + up * 1.4;
        game.followOverride(eye, (b + up * 0.6 - eye)..normalize(), 1);
      case _Cam.third:
        game
          ..followOverride(null, null, 0)
          ..firstPersonView = false;
      case _Cam.first:
        game
          ..followOverride(null, null, 0)
          ..firstPersonView = true;
    }
  }

  void _next(int phase) {
    _phase = phase;
    _at = _clock;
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
      // La carpeta no existe: sin fotos.
    }
  }
}

enum _Cam { bird, third, first }
