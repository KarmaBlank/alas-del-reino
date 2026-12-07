import '../../creatures/domain/creature_family.dart';
import 'plants.dart';

/// Lo que hace una compañera del establo (`construccion.md` §9).
enum HelpJob { berries, water, light, stones, feathers }

/// Las ayudas del establo: Dart puro, repetibles por tirada.
abstract final class StableHelp {
  /// Cada cuánto (s del reloj del mundo) ayuda cada compañera.
  static const interval = 120.0;

  /// Máximo de compañeras que pasean a la vez por la base.
  static const maxWalking = 4;

  /// Radio del paseo alrededor del establo (u).
  static const roam = 6.0;

  /// Más lejos que esto del dueño, la base «duerme».
  static const awakeReach = 2000.0;

  static Set<HelpJob> jobsFor(Iterable<CreatureElement> elements) => {
        for (final e in elements)
          switch (e) {
            CreatureElement.plant => HelpJob.berries,
            CreatureElement.water => HelpJob.water,
            CreatureElement.fire || CreatureElement.light => HelpJob.light,
            CreatureElement.earth || CreatureElement.stone => HelpJob.stones,
            CreatureElement.wind => HelpJob.feathers,
          },
      };

  /// Lo que trae una vuelta de [jobs] (al primer cofre). [roll] decide las
  /// cosas que salen «a veces». Regar y dar luz no traen nada.
  static Map<String, int> trip(Set<HelpJob> jobs, int roll) {
    final out = <String, int>{};
    void add(String id, int n) => out[id] = (out[id] ?? 0) + n;
    if (jobs.contains(HelpJob.berries)) {
      add('baya', 3);
      if (roll % 3 == 0) add(Plants.pick(roll ~/ 3).seed, 1);
    }
    // Las piedras ahora son «Minar», con el nivel y el vínculo de cada
    // compañera: las trae la granja (`granja.md` §9, `HelperJobs`).
    if (jobs.contains(HelpJob.feathers)) add('pluma', 1);
    // Acicalarse: todas, a veces.
    if ((roll ~/ 31) % 4 == 0) add('pluma', 1);
    return out;
  }

  /// Cuántas vueltas tocan entre [from] y [to] (s del mundo).
  static int tripsBetween(double from, double to) {
    if (to <= from) return 0;
    return (to / interval).floor() - (from / interval).floor();
  }
}
