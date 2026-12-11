import 'combat_items.dart';

/// Cómo se ve lo puesto sobre el viajero en 3.ª persona (`combate.md`
/// §18.34): el tono de la armadura sobre el torso, hombreras, cinturón,
/// la capa del manto de plumas y el dije del complemento. Los tonos son
/// los de la figura de la pantalla de personaje (`ui.md` §13.7). Dart
/// puro.
class GearLook {
  const GearLook({
    this.tone,
    this.trim,
    this.pauldrons = false,
    this.belt = false,
    this.cape = false,
    this.pendant = false,
  });

  /// Tono del peto o la cota (rgb 0–1, como los materiales del viajero);
  /// null: ropa de viaje, sin nada encima.
  final (double, double, double)? tone;

  /// Tono de los bordes (hombreras, cinturón, cuello de la capa).
  final (double, double, double)? trim;

  final bool pauldrons, belt, cape, pendant;

  static const none = GearLook();

  /// Lo que se ve con la armadura [armor] y el complemento [trinket].
  static GearLook of(String? armor, String? trinket) {
    final pendant = CombatItems.trinkets.contains(trinket);
    return switch (armor) {
      CombatItems.petoCorteza => GearLook(
          tone: (0.45, 0.3, 0.19),
          trim: (0.3, 0.2, 0.12),
          pauldrons: true,
          pendant: pendant,
        ),
      CombatItems.cotaCuero => GearLook(
          tone: (0.55, 0.36, 0.2),
          trim: (0.28, 0.17, 0.09),
          belt: true,
          pendant: pendant,
        ),
      CombatItems.cotaEscamas => GearLook(
          tone: (0.25, 0.42, 0.38),
          trim: (0.17, 0.28, 0.26),
          pauldrons: true,
          belt: true,
          pendant: pendant,
        ),
      CombatItems.mantoPlumas => GearLook(
          trim: (0.88, 0.82, 0.68),
          cape: true,
          pendant: pendant,
        ),
      _ => GearLook(pendant: pendant),
    };
  }

  /// El mensaje del coop con lo puesto (`f7equipo`).
  static Map<String, Object?> message(String? armor, String? trinket) =>
      {'k': 'f7equipo', 'a': ?armor, 't': ?trinket};

  /// Lee [message]: (armadura, complemento), solo ids conocidos.
  static (String?, String?) read(Map<String, Object?> d) {
    final a = d['a'], t = d['t'];
    return (
      a is String && CombatItems.armors.contains(a) ? a : null,
      t is String && CombatItems.trinkets.contains(t) ? t : null,
    );
  }

  @override
  bool operator ==(Object other) =>
      other is GearLook &&
      other.tone == tone &&
      other.trim == trim &&
      other.pauldrons == pauldrons &&
      other.belt == belt &&
      other.cape == cape &&
      other.pendant == pendant;

  @override
  int get hashCode => Object.hash(tone, trim, pauldrons, belt, cape, pendant);
}
