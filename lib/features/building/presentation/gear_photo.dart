import 'dart:async';
import 'dart:io';

import '../../camp/presentation/camp_controller.dart';
import '../../creatures/domain/gear.dart';
import '../../creatures/presentation/creature_controller.dart';
import 'building_controller.dart';

/// `--foto-equipo <carpeta>` (`fauna_por_planeta.md` §5): con el mundo
/// cargado, da equipo de todo tipo y abre «Equipo de tu criatura» con el
/// ave y con la compañera de prueba. Anuncia cada vista en `estado.txt`
/// para la captura de afuera.
abstract final class GearPhoto {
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
      final b = BuildingController.live;
      final cr = CreatureController.live;
      if (camp == null ||
          b == null ||
          cr == null ||
          !camp.game.loadTimes.containsKey('shaders')) {
        clock = 0;
        return;
      }
      if (clock - at < 3) return;
      at = clock;
      switch (step++) {
        case 0:
          if (clock < 14) {
            step = 0; // que el mundo se asiente
            return;
          }
          b.gear
            ..equip(GearItems.silla, GearBody.bird)
            ..equip(GearItems.alforjas, GearBody.bird)
            ..equip(GearItems.amuletoPlaneo, GearBody.bird)
            ..equip(GearItems.amuletoAliento, GearBody.bird);
          camp.receive({
            GearItems.arnesVuelo: 1,
            GearItems.aletas: 1,
            GearItems.sillaCuero: 1,
            GearItems.cascabel: 1,
            GearItems.cintaRoja: 1,
            GearItems.yugoBronce: 1,
          });
          b.debugOpenGear(null);
        case 1:
          _write(d, '1_equipo_ave');
        case 2:
          b.closePanel();
          final pal = cr.party.out ?? cr.party.party.firstOrNull;
          if (pal == null) {
            step = 4;
            return;
          }
          pal.equip(GearItems.cascabel);
          pal.equip(GearItems.testeraCorteza);
          b.debugOpenGear(pal);
        case 3:
          _write(d, '2_equipo_companera');
        default:
          b.closePanel();
          _write(d, 'fin');
          t.cancel();
      }
    });
  }

  static void _write(String dir, String text) {
    try {
      Directory(dir).createSync(recursive: true);
      File('$dir${Platform.pathSeparator}estado.txt').writeAsStringSync(text);
    } catch (_) {}
  }
}
