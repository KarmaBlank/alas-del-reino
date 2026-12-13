import 'dart:math' as math;

import '../../inventory/domain/inventory.dart';
import '../../inventory/domain/item_catalog.dart';

/// Lugares del equipo de montura (`construccion.md` §8).
enum GearSlot { saddle, bags, amulet }

/// Objetos de equipo (ids del catálogo de la fase 3).
abstract final class GearItems {
  static const silla = 'silla_montura';
  static const alforjas = 'alforjas';
  /// El amuleto de brío (antes «de saciedad»: las monturas ya no tienen
  /// hambre, `loop_criaturas.md` §4.3). Mismo id por las partidas.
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

/// Lo que cambia el equipo puesto. Los lee la estamina de la montura
/// (`loop_criaturas.md` §4.2) y las casillas.
class GearEffects {
  const GearEffects({
    this.sprintCost = 1,
    this.extraSlots = 0,
    this.staminaRegen = 1,
    this.maxStamina = 1,
    this.glideSink = 1,
  });

  /// Multiplica la estamina del sprint (silla: 0,85).
  final double sprintCost;
  final int extraSlots;

  /// Multiplica la recarga de la estamina (amuleto de brío: 1,25).
  final double staminaRegen;

  /// Multiplica la estamina máxima (amuleto: 1,2).
  final double maxStamina;

  /// Multiplica lo que cae planeando (amuleto: 0,8).
  final double glideSink;
}

/// El equipo del ave del jugador y sus alforjas.
class MountGear {
  MountGear();

  static const bagSlots = 10;

  /// Casillas que suma una compañera de carga afuera (`granja.md` §9.2).
  static const helperSlots = 4;

  /// Id del objeto puesto en cada lugar.
  final Map<GearSlot, String> worn = {};

  /// Las casillas de las alforjas (solo valen con alforjas puestas). Las
  /// últimas [helperSlots] solo se llenan con [carrier]; si ella se va,
  /// lo que haya ahí se puede sacar pero no se suma más.
  final Inventory bags = Inventory(size: bagSlots + helperSlots);

  /// Va afuera una compañera que carga (la engancha la granja).
  bool carrier = false;

  bool get hasBags => worn.containsKey(GearSlot.bags);

  /// Casillas que se pueden llenar ahora.
  int get openSlots => bagSlots + (carrier ? helperSlots : 0);

  /// Casillas que se muestran: las abiertas y las cerradas que aún
  /// tienen algo.
  int get shownSlots {
    var n = openSlots;
    for (var i = n; i < bags.size; i++) {
      if (bags.slots[i] != null) n = i + 1;
    }
    return n;
  }

  /// Cuántos [id] caben en las alforjas (solo pilas que ya existan en
  /// cualquier casilla y huecos de las abiertas).
  int bagRoom(String id) {
    final cap = Items.of(id).stack;
    var n = 0;
    for (var i = 0; i < bags.size; i++) {
      final s = bags.slots[i];
      if (s == null) {
        if (i < openSlots) n += cap;
      } else if (s.id == id) {
        n += cap - s.count;
      }
    }
    return n;
  }

  /// Guarda [n] de [id] (hasta [bagRoom]); devuelve cuántos entraron.
  int putInBags(String id, int n) {
    final cap = Items.of(id).stack;
    var left = math.min(n, bagRoom(id));
    final put0 = left;
    for (var i = 0; i < bags.size && left > 0; i++) {
      final s = bags.slots[i];
      if (s == null || s.id != id || s.count >= cap) continue;
      final k = math.min(cap - s.count, left);
      bags.slots[i] = s.withCount(s.count + k);
      left -= k;
    }
    for (var i = 0; i < openSlots && left > 0; i++) {
      if (bags.slots[i] != null) continue;
      final k = math.min(cap, left);
      bags.slots[i] = ItemStack(id, k);
      left -= k;
    }
    if (put0 > 0) bags.revision++;
    return put0 - left;
  }

  /// Lo que da lo puesto, en una línea (para el panel del ave).
  String describe() {
    final out = <String>[];
    if (worn.containsKey(GearSlot.saddle)) out.add('correr gasta 15 % menos');
    if (hasBags) out.add('$openSlots casillas más');
    switch (worn[GearSlot.amulet]) {
      case GearItems.amuletoSaciedad:
        out.add('recarga la estamina 25 % más rápido');
      case GearItems.amuletoAliento:
        out.add('20 % más de aliento');
      case GearItems.amuletoPlaneo:
        out.add('planea más lejos');
    }
    return out.isEmpty ? 'Sin equipo' : out.join('  ·  ');
  }

  GearEffects get effects => GearEffects(
        sprintCost: worn.containsKey(GearSlot.saddle) ? 0.85 : 1,
        extraSlots: hasBags ? openSlots : 0,
        staminaRegen:
            worn[GearSlot.amulet] == GearItems.amuletoSaciedad ? 1.25 : 1,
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
