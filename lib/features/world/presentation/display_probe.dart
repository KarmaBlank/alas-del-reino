import 'dart:async';
import 'dart:io';
import 'dart:ui' show PlatformDispatcher;

import '../../../core/display/display_controller.dart';
import '../../../core/display/display_mode.dart';
import '../../camp/presentation/camp_controller.dart';

/// `--prueba-pantalla <carpeta>` (`ui.md` §13.3): con `--prueba`, pasa por
/// ventana, pantalla completa, ventana, maximizada, pantalla completa y
/// ventana. En cada paso espera a que se asiente, mide los FPS medios y el
/// tamaño de la vista (`medidas.txt`) y anuncia el paso en `estado.txt`
/// para que la captura de afuera mire la ventana.
class DisplayProbe {
  DisplayProbe._(this.dir);

  final String dir;

  /// Carpeta (null: apagado). La pone `main.dart`.
  static String? on;

  static const steps = [
    DisplayMode.window,
    DisplayMode.fullscreen,
    DisplayMode.window,
    DisplayMode.maximized,
    DisplayMode.fullscreen,
    DisplayMode.window,
  ];

  static void start() {
    final d = on;
    if (d == null) return;
    final run = DisplayProbe._(d);
    var last = DateTime.now();
    Timer.periodic(const Duration(milliseconds: 100), (t) {
      final now = DateTime.now();
      final dt = now.difference(last).inMicroseconds / 1e6;
      last = now;
      if (!run._tick(dt.clamp(0.0, 0.5))) t.cancel();
    });
  }

  double _clock = 0, _at = 0, _sum = 0;
  int _step = -1, _n = 0;
  bool _measuring = false;

  bool _tick(double dt) {
    final camp = CampController.live;
    final display = DisplayController.live;
    if (camp == null || display == null) return true;
    final game = camp.game;
    if (!game.loadTimes.containsKey('shaders')) return true;
    _clock += dt;
    final since = _clock - _at;
    if (_step < 0) {
      if (_clock < 12) return true; // que el mundo termine de asentarse
      _next(display);
      return true;
    }
    if (!_measuring) {
      // 3 s para que el cambio de tamaño y la calidad se asienten.
      if (since < 3) return true;
      _measuring = true;
      _at = _clock;
      _sum = 0;
      _n = 0;
      _write('estado.txt', '${_step}_${steps[_step].key}');
      return true;
    }
    _sum += game.fps.value;
    _n++;
    if (since < 5) return true;
    final view = PlatformDispatcher.instance.views.first.physicalSize;
    _write(
      'medidas.txt',
      'paso $_step ${steps[_step].key}: '
          '${(_sum / _n).toStringAsFixed(1)} FPS medios, '
          'vista ${view.width.round()}×${view.height.round()}, '
          'escala ${game.renderScale.value.toStringAsFixed(2)}\n',
      append: true,
    );
    if (_step + 1 >= steps.length) {
      _write('estado.txt', 'fin');
      return false;
    }
    _next(display);
    return true;
  }

  void _next(DisplayController display) {
    _step++;
    _measuring = false;
    _at = _clock;
    display.set(steps[_step]);
  }

  void _write(String name, String text, {bool append = false}) {
    Directory(dir).createSync(recursive: true);
    File(
      '$dir${Platform.pathSeparator}$name',
    ).writeAsStringSync(text, mode: append ? FileMode.append : FileMode.write);
  }
}
