import 'dart:async';
import 'dart:io';

import '../../../core/session/test_sandbox.dart';
import '../../camp/presentation/camp_controller.dart';

/// `--foto-guia <carpeta>` (`guia.md` §5): una partida nueva en la guía,
/// como la ve quien empieza. Camina solo, recoge, abre la mochila, mira el
/// santuario y recibe su primera hacha, espada y arco. Anuncia cada vista
/// en `estado.txt` para la captura de afuera. Sin `--prueba` (que regala
/// las herramientas y taparía los avisos): solo corre con el guardado
/// aparte, `APPDATA` en una carpeta vacía y `WORLDLOOM_PRUEBA=1`.
abstract final class GuidePhoto {
  /// Carpeta (null: apagado). La pone `main.dart`.
  static String? dir;

  static void start() {
    final d = dir;
    if (d == null || !TestSandbox.isolated) return;
    var clock = 0.0, at = 0.0, wait = 5.0;
    var step = 0;
    var walk = false;
    var last = DateTime.now();
    Timer.periodic(const Duration(milliseconds: 50), (t) {
      final now = DateTime.now();
      final dt = (now.difference(last).inMicroseconds / 1e6).clamp(0.0, 0.5);
      clock += dt;
      last = now;
      final camp = CampController.live;
      if (camp == null || !camp.game.loadTimes.containsKey('shaders')) {
        clock = 0;
        return;
      }
      if (walk) {
        // Unos pasos hacia adelante (la guía cuenta lo que se mueve).
        final r = camp.game.localState.rider;
        r.position.add(r.forward.normalized() * (3.0 * dt));
      }
      if (clock - at < wait) return;
      at = clock;
      void shot(String name, [double next = 2]) {
        _write(d, 'estado.txt', name);
        wait = next;
      }

      switch (step++) {
        case 0:
          shot('1_bienvenida');
        case 1:
          walk = true;
          wait = 1.5;
        case 2:
          shot('2_camina');
          wait = 6;
        case 3:
          walk = false;
          shot('3_recoge');
        case 4:
          camp.receive({'palo': 8, 'piedra': 8, 'fibra': 8, 'pedernal': 4});
          if (!camp.open.value) camp.toggleInventory();
          wait = 3;
        case 5:
          shot('4_mochila');
        case 6:
          if (camp.open.value) camp.toggleInventory();
          wait = 4;
        case 7:
          shot('5_santuario');
        case 8:
          camp.receive({'hacha_piedra': 1});
          wait = 7;
        case 9:
          shot('6_primera_hacha', 14);
        case 10:
          camp.receive({'espada': 1});
          wait = 8;
        case 11:
          shot('7_primera_espada');
        case 12:
          if (!camp.open.value) camp.toggleInventory();
          wait = 3;
        case 13:
          shot('8_iconos');
        default:
          _write(d, 'estado.txt', 'fin');
          t.cancel();
      }
    });
  }

  static void _write(String dir, String name, String text) {
    try {
      Directory(dir).createSync(recursive: true);
      File('$dir${Platform.pathSeparator}$name').writeAsStringSync(text);
    } catch (_) {}
  }
}
