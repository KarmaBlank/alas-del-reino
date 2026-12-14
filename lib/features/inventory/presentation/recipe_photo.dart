import 'dart:async';
import 'dart:io';

import 'package:flutter/foundation.dart';

import '../../camp/presentation/camp_controller.dart';

/// `--foto-recetas <carpeta>` (`inventario.md` §2.1): con el mundo
/// cargado, da materiales (que enseñan recetas), abre la mochila y pasa
/// por dos vistas: la lista sin buscar (barra y fundido) y con «palo»
/// escrito. Anuncia cada vista en `estado.txt` para la captura de afuera.
abstract final class RecipePhoto {
  /// Carpeta (null: apagado). La pone `main.dart`.
  static String? dir;

  /// Lo que la mochila escribe en su buscador de recetas.
  static final ValueNotifier<String?> typed = ValueNotifier(null);

  static void start() {
    final d = dir;
    if (d == null) return;
    var clock = 0.0, at = 0.0;
    var step = 0;
    var last = DateTime.now();
    Timer.periodic(const Duration(milliseconds: 100), (t) {
      final now = DateTime.now();
      clock += (now.difference(last).inMicroseconds / 1e6).clamp(0.0, 0.5);
      last = now;
      final camp = CampController.live;
      if (camp == null || !camp.game.loadTimes.containsKey('shaders')) {
        clock = 0;
        return;
      }
      if (clock - at < 4) return;
      at = clock;
      switch (step++) {
        case 0:
          if (clock < 14) {
            step = 0; // que el mundo se asiente
            return;
          }
          camp.receive({
            for (final id in const [
              'madera',
              'palo',
              'hoja',
              'fibra',
              'piedra',
              'pedernal',
              'resina',
              'carbon',
              'cuerda',
              'baya',
              'carne',
              'cuero',
              'hueso',
              'pluma',
            ])
              id: 12,
          });
          if (!camp.open.value) camp.toggleInventory();
        case 1:
          _write(d, 'estado.txt', '1_lista');
        case 2:
          typed.value = 'palo';
        case 3:
          _write(d, 'estado.txt', '2_buscar_palo');
        case 4:
          typed.value = 'PEDERNAL';
        case 5:
          _write(d, 'estado.txt', '3_buscar_pedernal');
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
