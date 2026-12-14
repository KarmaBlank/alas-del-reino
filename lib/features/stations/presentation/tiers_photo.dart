import 'dart:async';
import 'dart:io';

import '../../camp/presentation/camp_controller.dart';
import '../../digging/domain/dig_materials.dart';
import '../../inventory/presentation/recipe_photo.dart';
import '../domain/metal_items.dart';
import '../domain/tool_tiers.dart';

/// `--foto-tiers <carpeta>` (`progresion_y_automatizacion.md` §2.2 y
/// §3.1): con el mundo cargado, da las herramientas de tier, lingotes y
/// carbón, y pasa por cuatro vistas: la mochila con los íconos, las
/// recetas de cobre, la barra de saciedad a media y con hambre (el
/// aviso). Anuncia cada vista en `estado.txt` para la captura de afuera.
abstract final class TiersPhoto {
  /// Carpeta (null: apagado). La pone `main.dart`.
  static String? dir;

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
            for (final tool in ToolTiers.all) tool.id: 1,
            MetalItems.lingoteCobre: 6,
            MetalItems.lingoteHierro: 6,
            MetalItems.menaHierro: 4,
            DigItems.carbonMineral: 5,
            'carbon': 8,
          });
          if (!camp.open.value) camp.toggleInventory();
        case 1:
          _write(d, 'estado.txt', '1_mochila_tiers');
        case 2:
          RecipePhoto.typed.value = 'cobre';
        case 3:
          _write(d, 'estado.txt', '2_recetas_cobre');
        case 4:
          RecipePhoto.typed.value = null;
          if (camp.open.value) camp.toggleInventory();
          camp.game.hunger.value = 45;
        case 5:
          _write(d, 'estado.txt', '3_saciedad_media');
        case 6:
          camp.game.hunger.value = 0;
        case 7:
          _write(d, 'estado.txt', '4_con_hambre');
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
