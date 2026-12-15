import 'package:flutter/widgets.dart';

import '../../../core/input/held_keys.dart';

/// La ventana del juego con o sin foco (`ui.md` §13.8). Al perderlo
/// (Alt+Tab, otra ventana al frente) avisa con [onLost] para soltar lo que
/// se mantenía, y las teclas que estaban apretadas dejan de contar
/// ([HeldKeys]) hasta que se suelten o se vuelvan a apretar: Windows no
/// manda su «soltar» si se sueltan en otra ventana, y el viajero seguía
/// caminando solo.
class WindowFocus {
  WindowFocus({required this.onLost});

  /// Al perder el foco: soltar lo que se mantiene (H, V, C, E, F…).
  final VoidCallback onLost;

  /// Si la ventana tiene el foco.
  final ValueNotifier<bool> focused = ValueNotifier(true);

  /// Render sin foco: el mundo quieto (o el coop sin entrada) no necesita
  /// más, y la PC queda libre para lo otro (cuadros por segundo).
  static const awayFrameRate = 10.0;

  /// El paso del primer cuadro al volver (s): sin el salto del tiempo que
  /// estuvo afuera.
  static const resumeStep = 1 / 60;

  AppLifecycleListener? _life;
  bool _back = false;

  void start() {
    _life ??= AppLifecycleListener(onStateChange: _onState);
    HeldKeys.start();
  }

  void dispose() {
    _life?.dispose();
    _life = null;
    focused.dispose();
  }

  /// El paso de este cuadro: el primero al volver, a lo sumo [resumeStep].
  double step(double dt) {
    if (!_back) return dt;
    _back = false;
    return dt < resumeStep ? dt : resumeStep;
  }

  void _onState(AppLifecycleState s) {
    final now = s == AppLifecycleState.resumed;
    if (now == focused.value) return;
    focused.value = now;
    if (now) {
      _back = true;
    } else {
      HeldKeys.forgetAll();
      onLost();
    }
  }
}
