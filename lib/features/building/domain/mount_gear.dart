import '../../inventory/domain/inventory.dart';

/// Lugares del equipo de montura (`construccion.md` §8).
enum GearSlot { saddle, bags, amulet }

/// Objetos de equipo (ids del catálogo de la fase 3).
abstract final class GearItems {
  static const silla = 'silla_montura';
  static const alforjas = 'alforjas';
  static const amuletoSaciedad = 'amuleto_saciedad';
  static const amuletoAliento = 'amuleto_aliento';
  static const amuletoPlaneo = 'amuleto_planeo';

  static const amulets = [amuletoSaciedad, amuletoAliento, amuletoPlaneo];

  static GearSlot? slotOf(String id) => switch (id) {
        silla => GearSlot.saddle,
        alforjas => GearSlot.bags,
        amuletoSaciedad || amuletoAliento || amuletoPlaneo => GearSlot.amulet,
        _ => null,
      };
}

/// Lo que cambia el equipo puesto. Los lee la estamina y el hambre de la
/// montura cuando existan (§1); las casillas ya valen.
class GearEffects {
  const GearEffects({
    this.sprintCost = 1,
    this.extraSlots = 0,
    this.hungerRate = 1,
    this.maxStamina = 1,
    this.glideSink = 1,
  });

  /// Multiplica la estamina del sprint (silla: 0,85).
  final double sprintCost;
  final int extraSlots;

  /// Multiplica lo que baja la saciedad (amuleto: 0,75).
  final double hungerRate;

  /// Multiplica la estamina máxima (amuleto: 1,2).
  final double maxStamina;

  /// Multiplica lo que cae planeando (amuleto: 0,8).
  final double glideSink;
}

/// El equipo del ave del jugador y sus alforjas.
class MountGear {
  MountGear();

  static const bagSlots = 10;

  /// Id del objeto puesto en cada lugar.
  final Map<GearSlot, String> worn = {};

  /// Las casillas de las alforjas (solo valen con alforjas puestas).
  final Inventory bags = Inventory(size: bagSlots);

  bool get hasBags => worn.containsKey(GearSlot.bags);

  /// Lo que da lo puesto, en una línea (para el panel del ave).
  String describe() {
    final out = <String>[];
    if (worn.containsKey(GearSlot.saddle)) out.add('correr gasta 15 % menos');
    if (hasBags) out.add('$bagSlots casillas más');
    switch (worn[GearSlot.amulet]) {
      case GearItems.amuletoSaciedad:
        out.add('hambre 25 % más lenta');
      case GearItems.amuletoAliento:
        out.add('20 % más de aliento');
      case GearItems.amuletoPlaneo:
        out.add('planea más lejos');
    }
    return out.isEmpty ? 'Sin equipo' : out.join('  ·  ');
  }

  GearEffects get effects => GearEffects(
        sprintCost: worn.containsKey(GearSlot.saddle) ? 0.85 : 1,
        extraSlots: hasBags ? bagSlots : 0,
        hungerRate: worn[GearSlot.amulet] == GearItems.amuletoSaciedad ? 0.75 : 1,
        maxStamina: worn[GearSlot.amulet] == GearItems.amuletoAliento ? 1.2 : 1,
        glideSink: worn[GearSlot.amulet] == GearItems.amuletoPlaneo ? 0.8 : 1,
      );

  /// Pone [id]. Devuelve lo que estaba en ese lugar (vuelve al
  /// inventario), o null. No hace nada si [id] no es equipo.
  ({bool ok, String? previous}) equip(String id) {
    final slot = GearItems.slotOf(id);
    if (slot == null) return (ok: false, previous: null);
    final prev = worn[slot];
    worn[slot] = id;
    return (ok: true, previous: prev);
  }

  /// Saca lo del lugar [slot]. Las alforjas con cosas no se sacan.
  String? unequip(GearSlot slot) {
    if (slot == GearSlot.bags && !bags.isEmpty) return null;
    return worn.remove(slot);
  }

  Map<String, Object?> toJson() => {
        'puesto': {for (final e in worn.entries) e.key.name: e.value},
        'alforjas': bags.toJson(),
      };

  void loadJson(Object? m) {
    worn.clear();
    if (m is! Map) return;
    final p = m['puesto'];
    if (p is Map) {
      for (final s in GearSlot.values) {
        final v = p[s.name];
        if (v is String) worn[s] = v;
      }
    }
    bags.loadJson(m['alforjas']);
  }
}
