import '../../combat/domain/bow_tiers.dart';
import '../../combat/domain/combat_items.dart';
import '../../combat/domain/equipment.dart';
import '../../combat/domain/weapons.dart';
import '../../stations/domain/tool_tiers.dart';

/// Las dos ranuras de la pantalla de personaje (`ui.md` §13.7,
/// `combate.md` §6). La mano es la barra: aquí no va.
enum GearSlot {
  armor('Armadura'),
  trinket('Complemento');

  const GearSlot(this.label);
  final String label;
}

/// Lo que dice la pantalla de personaje. Dart puro: los textos salen de
/// los números de [Equipment], así nunca se desfasan de `combate.md`.
abstract final class CharacterSheet {
  /// La ranura donde va [id], o null si no es equipo.
  static GearSlot? slotOf(String? id) => Equipment.isArmor(id)
      ? GearSlot.armor
      : Equipment.isTrinket(id)
      ? GearSlot.trinket
      : null;

  /// El nombre del objeto.
  static String name(String id) {
    for (final d in CombatItems.all) {
      if (d.id == id) return d.name;
    }
    return id;
  }

  static String _pct(double f) => '${(f * 100).round()} %';

  /// Lo que hace [id] puesto en su ranura, una línea por efecto. Sin
  /// nada en la ranura, lo que eso significa.
  static List<String> effects(GearSlot slot, String? id) {
    if (id == null) {
      return slot == GearSlot.armor
          ? ['Ropa de viaje: no resta daño']
          : ['Sin complemento'];
    }
    final e = Equipment()..wear(id);
    return [
      if (e.damageReduction > 0) 'Resta ${_pct(e.damageReduction)} del daño',
      if (e.walkFactor < 1) 'Caminas ${_pct(1 - e.walkFactor)} más lento',
      if (e.fallFactor < 1) 'Las caídas hacen ${_pct(1 - e.fallFactor)} menos',
      if (e.meleeFactor > 1)
        '+${_pct(e.meleeFactor - 1)} de daño cuerpo a cuerpo',
      if (e.postureRelief > 0)
        'Bloquear sube la postura ${_pct(e.postureRelief)} menos',
      if (e.regenDelay case final d?)
        'La vida vuelve tras ${d.round()} s sin daño (no 5)',
      if (e.abilityFactor > 1)
        'La habilidad de tu criatura carga ${_pct(e.abilityFactor - 1)} más rápido',
      if (e.hawkEye) 'El arco tensa más rápido y la flecha cae la mitad',
    ];
  }

  /// «1,15» (coma decimal, sin ceros de más).
  static String _num(double v) {
    final t = v == v.roundToDouble()
        ? v.toStringAsFixed(0)
        : v.toStringAsFixed(v * 10 == (v * 10).roundToDouble() ? 1 : 2);
    return t.replaceAll('.', ',');
  }

  /// Cómo se lleva un arma, para la tarjeta de la mano.
  static String kindLabel(WeaponKind k) => switch (k) {
    WeaponKind.oneHand => 'A una mano',
    WeaponKind.shield => 'Con escudo',
    WeaponKind.twoHand => 'A dos manos',
    WeaponKind.bow => 'Arco',
    WeaponKind.caster => 'Hechizos',
  };

  /// Cómo pega lo que llevas en la mano ([id] de la casilla elegida de
  /// la barra; null: nada), con los números de [Weapons] (`combate.md`
  /// §4.5). Lo que no es arma pega como los puños.
  static List<String> handLines(String? id) {
    // El arco no golpea: dice cuánto pesa su flecha y qué tan lejos sale.
    if (BowTiers.of(id) case final b?) {
      return [
        'Arco · Daño de la flecha ×${_num(b.damage)}',
        'Velocidad de la flecha: ${_num(b.minSpeed)} a '
            '${_num(b.maxSpeed)} según cuánto tensas',
      ];
    }
    final w = Weapons.of(id);
    if (identical(w, Weapons.fists)) {
      return [
        if (id != null) 'No es un arma: pegas con los puños',
        'Daño ${_num(w.damage)} · Velocidad ×${_num(w.speed)}',
      ];
    }
    return [
      '${kindLabel(w.kind)} · Daño ${_num(w.damage)}',
      'Velocidad ×${_num(w.speed)} · Alcance ${_num(w.reach)}',
    ];
  }

  /// Lo que hace una herramienta por su tier (`ToolTiers`).
  static List<String> _toolLines(ToolTier t) => switch (t.kind) {
    ToolKind.axe => [
      'Tala ×${_num(ToolTiers.power(t.id))}',
    ],
    ToolKind.pick => [
      'Pica ×${_num(ToolTiers.power(t.id))} · '
          '${switch (t.tier) {
            >= ToolTiers.iron => 'Rompe todo, hasta el cristal',
            ToolTiers.copper => 'Rompe hasta el hierro',
            _ => 'Rompe piedra, cobre y carbón',
          }}',
    ],
    ToolKind.hoe => [
      'Ara ${switch (ToolTiers.hoeStamp(t.id, (0, 0)).length) {
        1 => '1 casilla',
        final n => '$n casillas',
      }} por clic',
    ],
    ToolKind.can => [
      'Riega ${ToolTiers.canSide(t.id)}×${ToolTiers.canSide(t.id)} · '
          '${ToolTiers.canCharges(t.id)} cargas',
    ],
  };

  /// Para qué sirve [id], en líneas cortas con sus números: la ficha de
  /// la mochila y el detalle de la receta (`inventario.md` §1). Vacío si
  /// no es equipo, arma ni herramienta. Con [armor] y [trinket] puestos,
  /// dice contra qué se compara.
  static List<String> itemLines(String id, {String? armor, String? trinket}) {
    final slot = slotOf(id);
    if (slot != null) {
      final worn = slot == GearSlot.armor ? armor : trinket;
      return [
        ...effects(slot, id),
        if (worn == id)
          'Lo llevas puesto'
        else if (worn != null)
          'Llevas ${name(worn)}: ${effects(slot, worn).join(', ').toLowerCase()}'
        else
          'Se pone en Esc → Personaje',
      ];
    }
    final tool = ToolTiers.of(id);
    return [
      if (tool != null) ..._toolLines(tool),
      if (!identical(Weapons.of(id), Weapons.fists)) ...handLines(id),
    ];
  }

  /// Lo que se puede poner de la mochila ([count] por id): armaduras
  /// primero, en el orden del catálogo, y solo lo que tienes.
  static List<String> wearables(int Function(String id) count) => [
    for (final id in [...CombatItems.armors, ...CombatItems.trinkets])
      if (count(id) > 0) id,
  ];
}
