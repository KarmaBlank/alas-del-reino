import 'creature_family.dart';

/// Las tres casillas de equipo de una criatura (`criaturas.md` §17.7),
/// como las tres del jugador (`combate.md` §6).
enum CreatureSlot {
  /// Para montarla mejor. Solo las montables.
  saddle,

  /// Recibe menos daño.
  armor,

  /// Una pasiva.
  charm,
}

/// Una pieza de equipo de criatura: datos fijos.
class GearItem {
  const GearItem(this.id, this.name, this.slot, this.effect);

  final String id;
  final String name;
  final CreatureSlot slot;

  /// Qué hace, para el menú.
  final String effect;
}

/// El catálogo y las reglas de las casillas (§17.7). Dart puro.
abstract final class CreatureGear {
  static const sillaCuero = 'silla_cuero',
      sillaViaje = 'silla_viaje',
      sillaJuncos = 'silla_juncos',
      testeraCorteza = 'testera_corteza',
      petoEscamas = 'peto_escamas',
      cascabel = 'cascabel',
      cintaRoja = 'cinta_roja',
      semillaViva = 'semilla_viva';

  static const List<GearItem> all = [
    GearItem(
      sillaCuero,
      'Silla de cuero',
      CreatureSlot.saddle,
      'Estamina +15 %',
    ),
    GearItem(
      sillaViaje,
      'Silla de viaje',
      CreatureSlot.saddle,
      'Rapidez montada +8 %',
    ),
    GearItem(
      sillaJuncos,
      'Silla de juncos',
      CreatureSlot.saddle,
      'Recarga la estamina 25 % más rápido',
    ),
    GearItem(
      testeraCorteza,
      'Testera de corteza',
      CreatureSlot.armor,
      'Daño recibido −10 %',
    ),
    GearItem(
      petoEscamas,
      'Peto de escamas',
      CreatureSlot.armor,
      'Daño recibido −20 %, rapidez −5 %',
    ),
    GearItem(
      cascabel,
      'Cascabel',
      CreatureSlot.charm,
      'La habilidad que sueltas carga +20 %',
    ),
    GearItem(
      cintaRoja,
      'Cinta roja',
      CreatureSlot.charm,
      'Daño de sus técnicas +10 %',
    ),
    GearItem(
      semillaViva,
      'Semilla viva',
      CreatureSlot.charm,
      'Recupera aguante el doble fuera de pelea',
    ),
  ];

  static final Map<String, GearItem> _byId = {for (final g in all) g.id: g};

  static GearItem? byId(String? id) => id == null ? null : _byId[id];

  /// Nombre de la casilla, para el menú.
  static String label(CreatureSlot s) => switch (s) {
    CreatureSlot.saddle => 'Silla',
    CreatureSlot.armor => 'Protección',
    CreatureSlot.charm => 'Amuleto',
  };

  /// Si [species] usa esa casilla (la silla, solo las montables).
  static bool slotFits(CreatureSlot slot, SpeciesDef species) =>
      slot != CreatureSlot.saddle || species.rideable;

  /// Si [id] se le puede poner a [species].
  static bool fits(String id, SpeciesDef species) {
    final g = byId(id);
    return g != null && slotFits(g.slot, species);
  }

  /// Las piezas que van en [slot] para [species].
  static List<GearItem> options(CreatureSlot slot, SpeciesDef species) => [
    if (slotFits(slot, species))
      for (final g in all)
        if (g.slot == slot) g,
  ];
}

/// Lo que lleva puesto una compañera: id por casilla. Serializable.
class CreatureLoadout {
  CreatureLoadout([Map<CreatureSlot, String>? worn]) : _worn = {...?worn};

  final Map<CreatureSlot, String> _worn;

  String? operator [](CreatureSlot s) => _worn[s];

  /// Si lleva [id] en alguna casilla.
  bool wears(String id) => _worn.containsValue(id);

  /// Se pone [id] en su casilla. Devuelve (se pudo, lo que se quitó).
  (bool, String?) put(String id, SpeciesDef species) {
    if (!CreatureGear.fits(id, species)) return (false, null);
    final slot = CreatureGear.byId(id)!.slot;
    final old = _worn[slot];
    _worn[slot] = id;
    return (true, old);
  }

  /// Quita lo de [slot]. Devuelve el id (vuelve al inventario) o null.
  String? remove(CreatureSlot slot) => _worn.remove(slot);

  Map<String, Object> toJson() => {
    for (final e in _worn.entries) e.key.name: e.value,
  };

  factory CreatureLoadout.fromJson(Map<String, Object?>? j) {
    final out = CreatureLoadout();
    if (j == null) return out;
    for (final s in CreatureSlot.values) {
      final id = j[s.name];
      final g = id is String ? CreatureGear.byId(id) : null;
      if (g != null && g.slot == s) out._worn[s] = g.id;
    }
    return out;
  }
}
