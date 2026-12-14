import 'dart:async';
import 'dart:io';

import '../domain/codex_research.dart';
import '../domain/creature_family.dart';
import 'codex_hints_controller.dart';
import 'creature_controller.dart';

/// `--foto-codice <carpeta>` (`codice_v2.md` §7): con el mundo cargado,
/// cumple unas tareas del Códice (cruza los hitos de 5 y 20), muestra las
/// pistas y abre el libro en el Códice y en el Diario. Anuncia cada vista
/// en `estado.txt` para la captura de afuera.
abstract final class CodicePhoto {
  /// Carpeta (null: apagado). La pone `main.dart`.
  static String? dir;

  static CreatureController? creatures;
  static CodexHintsController? hints;

  /// El mundo lo pone a true cuando ya cargó los sombreadores.
  static bool Function()? ready;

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
      final c = creatures, h = hints;
      if (c == null || h == null || !(ready?.call() ?? false)) {
        clock = 0;
        return;
      }
      if (clock - at < 4) return;
      at = clock;
      switch (step++) {
        case 0:
          if (clock < 16) {
            step = 0; // que el mundo se asiente
            return;
          }
          // Unas especies vistas cerca y 22 tareas (hitos de 5 y 20).
          final me = c.game.localState.active.position;
          var n = 0;
          for (final s in codexSpecies) {
            if (!s.implemented || n >= 22) continue;
            c.codex.markSeen(s.number, at: [me.x, me.y, me.z]);
            for (final task in CodexResearch.tasksOf(s).take(2)) {
              if (n++ >= 22) break;
              c.researchTask(s.number, task);
            }
          }
          h.finishSurvey();
          h.refresh();
        case 1:
          _write(d, 'estado.txt', '1_pistas');
        case 2:
          c.codexPage.value = 1;
          if (!c.codexOpen.value) c.toggleCodex();
          c.codexPage.value = 1;
        case 3:
          _write(d, 'estado.txt', '2_codice');
        case 4:
          c.codexPage.value = 2;
        case 5:
          _write(d, 'estado.txt', '3_diario');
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
