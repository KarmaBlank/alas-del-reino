import 'folk.dart';
import 'village.dart';

/// Lo que la gente dice sola, en voz alta, cuando pasas cerca
/// (`aldeas_y_liga.md` §14.4). Una línea corta por vez; nunca la misma
/// dos veces seguidas.
class VillageChatter {
  /// Las líneas posibles de [p] en [v] a la hora [hour].
  static List<String> lines(
    Village v,
    Villager p,
    Folk folk,
    double hour,
  ) {
    final night = hour >= 21 || hour < 6;
    final dusk = hour >= 18 && hour < 21;
    final out = <String>[
      if (night)
        'Shh… ya casi todos duermen.'
      else if (dusk)
        '¡Qué lindo atardecer!'
      else if (hour < 11)
        '¡Buen día, viajero!'
      else
        '¡Buenas tardes!',
      switch (p.role) {
        VillagerRole.trader => '¡Cambio, cambio! Traigan lo que tengan.',
        VillagerRole.sage => 'Los ${folk.name} somos ${folk.trait}.',
        VillagerRole.trainer => '¿Tu compañera pelea? La mía está lista.',
        VillagerRole.master => 'Que venga quien quiera la insignia.',
        VillagerRole.neighbor when p.night => 'Todo tranquilo por aquí.',
        VillagerRole.neighbor when dusk || night =>
          'Hoy rindió el trabajo.',
        VillagerRole.neighbor => 'Hay que terminar antes de que caiga el sol.',
      },
      'Aquí en ${v.name} ${folk.custom}.',
      ...v.rumors,
    ];
    return out;
  }

  /// La línea siguiente: elige con [salt] sin repetir [last].
  static String pick(List<String> lines, int salt, String? last) {
    if (lines.isEmpty) return '';
    var i = salt.abs() % lines.length;
    if (lines.length > 1 && lines[i] == last) i = (i + 1) % lines.length;
    return lines[i];
  }
}
