import 'dart:math' as math;

import '../../inventory/domain/inventory.dart';
import '../../inventory/domain/item_catalog.dart';
import 'creature_family.dart';

/// Las ranuras del equipo de cualquier criatura (`fauna_por_planeta.md`
/// §5): silla, alforjas y dos amuletos. Sirve igual para el ave, una
/// montura de tierra o agua y una compañera que solo te sigue.
enum GearSlot { saddle, bags, amulet }

/// A quién le va una pieza (§5): a cualquiera, por tipo de cuerpo o a una
/// especie del Códice.
enum GearFit { any, flyer, swimmer, species }

/// Lo que importa del cuerpo para el equipo: si vuela, si nada, si se
/// monta y su número del Códice (0: el ave del jugador).
class GearBody {
  const GearBody({
    this.flies = false,
    this.swims = false,
    this.rideable = false,
    this.species = 0,
  });

  /// El ave del jugador: vuela y se monta.
  static const bird = GearBody(flies: true, rideable: true);

  factory GearBody.of(SpeciesDef s) => GearBody(
    flies: s.mount == MountKind.air || s.wings,
    swims:
        s.aquatic ||
        s.mount == MountKind.water ||
        s.mount == MountKind.amphibious,
    rideable: s.rideable,
    species: s.number,
  );

  final bool flies, swims, rideable;
  final int species;
}

/// Lo que cambia el equipo puesto. Todo vale 1 (o 0) sin nada; varias
/// piezas se multiplican. Lo leen la estamina de montura
/// (`loop_criaturas.md` §4.2), el vuelo, el nado y la pelea.
class GearEffects {
  const GearEffects({
    this.sprintCost = 1,
    this.extraSlots = 0,
    this.staminaRegen = 1,
    this.maxStamina = 1,
    this.glideSink = 1,
    this.swimSpeed = 1,
    this.speed = 1,
    this.damage = 1,
    this.damageTaken = 1,
    this.abilityCharge = 1,
    this.recovery = 1,
  });

  /// × de la estamina del impulso (silla: 0,85).
  final double sprintCost;
  final int extraSlots;

  /// × de la recarga de la estamina (amuleto de brío: 1,25).
  final double staminaRegen;

  /// × de la estamina máxima (amuleto de aliento: 1,2).
  final double maxStamina;

  /// × de lo que cae planeando (amuleto de planeo: 0,8).
  final double glideSink;

  /// × de la rapidez nadando (aletas).
  final double swimSpeed;

  /// × de la rapidez corriendo y montada.
  final double speed;

  /// × del daño de sus técnicas.
  final double damage;

  /// × del daño que recibe.
  final double damageTaken;

  /// × de la carga de la habilidad que sueltas (Q).
  final double abilityCharge;

  /// × de la recuperación de aguante fuera de pelea.
  final double recovery;

  GearEffects operator *(GearEffects o) => GearEffects(
    sprintCost: sprintCost * o.sprintCost,
    extraSlots: extraSlots + o.extraSlots,
    staminaRegen: staminaRegen * o.staminaRegen,
    maxStamina: maxStamina * o.maxStamina,
    glideSink: glideSink * o.glideSink,
    swimSpeed: swimSpeed * o.swimSpeed,
    speed: speed * o.speed,
    damage: damage * o.damage,
    damageTaken: damageTaken * o.damageTaken,
    abilityCharge: abilityCharge * o.abilityCharge,
    recovery: recovery * o.recovery,
  );
}

/// Una pieza de equipo: datos fijos.
class GearPiece {
  const GearPiece(
    this.id,
    this.name,
    this.slot,
    this.effect,
    this.fx, {
    this.fit = GearFit.any,
    this.species = 0,
  });

  final String id, name;
  final GearSlot slot;

  /// Qué hace, para el panel.
  final String effect;
  final GearEffects fx;
  final GearFit fit;

  /// Con [GearFit.species]: el número del Códice.
  final int species;

  bool fits(GearBody b) {
    if (slot == GearSlot.saddle && !b.rideable) return false;
    return switch (fit) {
      GearFit.any => true,
      GearFit.flyer => b.flies,
      GearFit.swimmer => b.swims,
      GearFit.species => b.species == species,
    };
  }

  /// Para quién es, para el panel («para voladoras»).
  String get forWhom => switch (fit) {
    GearFit.any => '',
    GearFit.flyer => 'para voladoras',
    GearFit.swimmer => 'para nadadoras',
    GearFit.species => 'solo su especie',
  };
}

/// Los ids y el catálogo (§5). Los de la montura del ave conservan su id
/// (las partidas los guardan); las piezas de compañera de `criaturas.md`
/// §17.7 entran como sillas y amuletos.
abstract final class GearItems {
  static const silla = 'silla_montura';
  static const alforjas = 'alforjas';

  /// El amuleto de brío (antes «de saciedad»). Mismo id por las partidas.
  static const amuletoSaciedad = 'amuleto_saciedad';
  static const amuletoAliento = 'amuleto_aliento';
  static const amuletoPlaneo = 'amuleto_planeo';

  // Por tipo de cuerpo (§5).
  static const arnesVuelo = 'arnes_vuelo';
  static const aletas = 'aletas';

  // De compañera (`criaturas.md` §17.7).
  static const sillaCuero = 'silla_cuero',
      sillaViaje = 'silla_viaje',
      sillaJuncos = 'silla_juncos',
      testeraCorteza = 'testera_corteza',
      petoEscamas = 'peto_escamas',
      cascabel = 'cascabel',
      cintaRoja = 'cinta_roja',
      semillaViva = 'semilla_viva';

  // Por especie: raras del Códice.
  static const yugoBronce = 'yugo_bronce',
      bridasNube = 'bridas_nube',
      veloMarea = 'velo_marea';

  static const amulets = [amuletoSaciedad, amuletoAliento, amuletoPlaneo];

  static const List<GearPiece> all = [
    GearPiece(
      silla,
      'Silla de montura',
      GearSlot.saddle,
      'el impulso gasta 15 % menos',
      GearEffects(sprintCost: 0.85),
    ),
    GearPiece(
      sillaCuero,
      'Silla de cuero',
      GearSlot.saddle,
      'estamina +15 %',
      GearEffects(maxStamina: 1.15),
    ),
    GearPiece(
      sillaViaje,
      'Silla de viaje',
      GearSlot.saddle,
      'rapidez montada +8 %',
      GearEffects(speed: 1.08),
    ),
    GearPiece(
      sillaJuncos,
      'Silla de juncos',
      GearSlot.saddle,
      'recarga la estamina 25 % más rápido',
      GearEffects(staminaRegen: 1.25),
    ),
    GearPiece(
      arnesVuelo,
      'Arnés de vuelo',
      GearSlot.saddle,
      'el impulso gasta 10 % menos y planea más lejos',
      GearEffects(sprintCost: 0.9, glideSink: 0.85),
      fit: GearFit.flyer,
    ),
    GearPiece(
      yugoBronce,
      'Yugo de bronce',
      GearSlot.saddle,
      'recibe 15 % menos daño y estamina +10 %',
      GearEffects(damageTaken: 0.85, maxStamina: 1.1),
      fit: GearFit.species,
      species: 72,
    ),
    GearPiece(
      bridasNube,
      'Bridas de nube',
      GearSlot.saddle,
      'el impulso gasta 20 % menos y planea mucho más lejos',
      GearEffects(sprintCost: 0.8, glideSink: 0.7),
      fit: GearFit.species,
      species: 68,
    ),
    GearPiece(
      veloMarea,
      'Velo de marea',
      GearSlot.amulet,
      'nada 25 % más rápido',
      GearEffects(swimSpeed: 1.25),
      fit: GearFit.species,
      species: 25,
    ),
    GearPiece(
      alforjas,
      'Alforjas',
      GearSlot.bags,
      'casillas para cargar',
      GearEffects(),
    ),
    GearPiece(
      amuletoSaciedad,
      'Amuleto de brío',
      GearSlot.amulet,
      'recarga la estamina 25 % más rápido',
      GearEffects(staminaRegen: 1.25),
    ),
    GearPiece(
      amuletoAliento,
      'Amuleto de aliento',
      GearSlot.amulet,
      '20 % más de aliento',
      GearEffects(maxStamina: 1.2),
    ),
    GearPiece(
      amuletoPlaneo,
      'Amuleto de planeo',
      GearSlot.amulet,
      'planea más lejos',
      GearEffects(glideSink: 0.8),
      fit: GearFit.flyer,
    ),
    GearPiece(
      aletas,
      'Aletas',
      GearSlot.amulet,
      'nada 15 % más rápido',
      GearEffects(swimSpeed: 1.15),
      fit: GearFit.swimmer,
    ),
    GearPiece(
      testeraCorteza,
      'Testera de corteza',
      GearSlot.amulet,
      'recibe 10 % menos daño',
      GearEffects(damageTaken: 0.9),
    ),
    GearPiece(
      petoEscamas,
      'Peto de escamas',
      GearSlot.amulet,
      'recibe 20 % menos daño, rapidez −5 %',
      GearEffects(damageTaken: 0.8, speed: 0.95),
    ),
    GearPiece(
      cascabel,
      'Cascabel',
      GearSlot.amulet,
      'la habilidad que sueltas carga +20 %',
      GearEffects(abilityCharge: 1.2),
    ),
    GearPiece(
      cintaRoja,
      'Cinta roja',
      GearSlot.amulet,
      'daño de sus técnicas +10 %',
      GearEffects(damage: 1.1),
    ),
    GearPiece(
      semillaViva,
      'Semilla viva',
      GearSlot.amulet,
      'recupera aguante el doble fuera de pelea',
      GearEffects(recovery: 2),
    ),
  ];

  static final Map<String, GearPiece> _byId = {for (final g in all) g.id: g};

  static GearPiece? byId(String? id) => id == null ? null : _byId[id];

  static GearSlot? slotOf(String id) => _byId[id]?.slot;

  /// La pieza rara de la especie [number] (premio al estudiarla en el
  /// Códice, §5), o null si no tiene.
  static GearPiece? forSpecies(int number) {
    for (final g in all) {
      if (g.fit == GearFit.species && g.species == number) return g;
    }
    return null;
  }

  /// Las piezas de [slot] que le van a [body].
  static List<GearPiece> options(GearSlot slot, GearBody body) => [
    for (final g in all)
      if (g.slot == slot && g.fits(body)) g,
  ];

  /// Nombre de la ranura, para el panel.
  static String label(GearSlot s) => switch (s) {
    GearSlot.saddle => 'Silla',
    GearSlot.bags => 'Alforjas',
    GearSlot.amulet => 'Amuleto',
  };
}

/// Por qué no se pudo poner una pieza.
enum GearRefusal { notGear, doesNotFit, duplicate }

/// El equipo de una criatura (§5): silla, alforjas, dos amuletos y lo
/// que llevan las alforjas. Uno por criatura (el ave del jugador y cada
/// compañera). Serializable; lee los dos formatos viejos.
class Gear {
  Gear();

  static const amuletSlots = 2;
  static const bagSlots = 10;

  /// Casillas que suma una compañera de carga afuera (`granja.md` §9.2).
  static const helperSlots = 4;

  String? saddle, bagsWorn;
  final List<String?> amulets = List.filled(amuletSlots, null);

  /// Las casillas de las alforjas (solo valen con alforjas puestas). Las
  /// últimas [helperSlots] solo se llenan con [carrier].
  final Inventory bags = Inventory(size: bagSlots + helperSlots);

  /// Va afuera una compañera que carga (la engancha la granja).
  bool carrier = false;

  bool get hasBags => bagsWorn != null;

  bool get isEmpty =>
      saddle == null && bagsWorn == null && amulets.every((a) => a == null);

  /// Lo puesto en [slot] ([index]: el amuleto).
  String? worn(GearSlot slot, [int index = 0]) => switch (slot) {
    GearSlot.saddle => saddle,
    GearSlot.bags => bagsWorn,
    GearSlot.amulet => amulets[index],
  };

  /// Si lleva [id] en alguna ranura.
  bool wears(String id) =>
      saddle == id || bagsWorn == id || amulets.contains(id);

  /// Todo lo puesto.
  Iterable<String> get allWorn => [
    ?saddle,
    ?bagsWorn,
    for (final a in amulets) ?a,
  ];

  /// Pone [id] en [body]. El amuleto va al primer hueco, o a [amulet] si
  /// se dice (o al primero si los dos están llenos). Devuelve lo que se
  /// quitó (vuelve al inventario).
  ({bool ok, String? previous, GearRefusal? why}) equip(
    String id,
    GearBody body, {
    int? amulet,
  }) {
    final p = GearItems.byId(id);
    if (p == null) return (ok: false, previous: null, why: GearRefusal.notGear);
    if (!p.fits(body)) {
      return (ok: false, previous: null, why: GearRefusal.doesNotFit);
    }
    switch (p.slot) {
      case GearSlot.saddle:
        final prev = saddle;
        saddle = id;
        return (ok: true, previous: prev, why: null);
      case GearSlot.bags:
        final prev = bagsWorn;
        bagsWorn = id;
        return (ok: true, previous: prev, why: null);
      case GearSlot.amulet:
        final i = amulet ?? math.max(0, amulets.indexOf(null));
        // Dos iguales no suman: el mismo amuleto, una vez.
        for (var k = 0; k < amuletSlots; k++) {
          if (k != i && amulets[k] == id) {
            return (ok: false, previous: null, why: GearRefusal.duplicate);
          }
        }
        final prev = amulets[i];
        amulets[i] = id;
        return (ok: true, previous: prev, why: null);
    }
  }

  /// Saca lo de [slot] ([index]: el amuleto). Las alforjas con cosas no
  /// se sacan.
  String? unequip(GearSlot slot, [int index = 0]) {
    switch (slot) {
      case GearSlot.saddle:
        final id = saddle;
        saddle = null;
        return id;
      case GearSlot.bags:
        if (!bags.isEmpty) return null;
        final id = bagsWorn;
        bagsWorn = null;
        return id;
      case GearSlot.amulet:
        final id = amulets[index];
        amulets[index] = null;
        return id;
    }
  }

  /// Casillas que se pueden llenar ahora.
  int get openSlots => bagSlots + (carrier ? helperSlots : 0);

  /// Casillas que se muestran: las abiertas y las cerradas que aún tienen
  /// algo.
  int get shownSlots {
    var n = openSlots;
    for (var i = n; i < bags.size; i++) {
      if (bags.slots[i] != null) n = i + 1;
    }
    return n;
  }

  /// Cuántos [id] caben en las alforjas.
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

  /// Todo lo puesto junto.
  GearEffects get effects {
    var fx = GearEffects(extraSlots: hasBags ? openSlots : 0);
    for (final id in allWorn) {
      final p = GearItems.byId(id);
      if (p != null) fx = fx * p.fx;
    }
    return fx;
  }

  /// Lo que da lo puesto, en una línea (para el panel).
  String describe() {
    final out = <String>[
      for (final id in allWorn)
        if (GearItems.byId(id) case final p? when p.slot != GearSlot.bags)
          p.effect,
      if (hasBags) '$openSlots casillas más',
    ];
    return out.isEmpty ? 'Sin equipo' : out.join('  ·  ');
  }

  Map<String, Object?> toJson() => {
    'puesto': {
      'saddle': ?saddle,
      'bags': ?bagsWorn,
      'amuletos': [...amulets],
    },
    'alforjas': bags.toJson(),
  };

  /// Lee el formato de ahora y los dos viejos: el del ave (`MountGear`:
  /// `puesto` con un solo `amulet`) y el de compañera (`CreatureLoadout`:
  /// `saddle`, `armor`, `charm`; la protección y el amuleto pasan a los
  /// dos amuletos).
  void loadJson(Object? m) {
    saddle = null;
    bagsWorn = null;
    amulets.fillRange(0, amuletSlots, null);
    if (m is! Map) return;
    String? known(Object? v) =>
        v is String && GearItems.byId(v) != null ? v : null;
    final p = m['puesto'];
    if (p is Map) {
      saddle = known(p['saddle']);
      bagsWorn = known(p['bags']);
      final list = p['amuletos'];
      if (list is List) {
        for (var i = 0; i < amuletSlots && i < list.length; i++) {
          amulets[i] = known(list[i]);
        }
      } else {
        amulets[0] = known(p['amulet']);
      }
      bags.loadJson(m['alforjas']);
      return;
    }
    // Compañera de antes (`criaturas.md` §17.7).
    saddle = known(m['saddle']);
    amulets[0] = known(m['armor']);
    amulets[1] = known(m['charm']);
  }

  factory Gear.fromJson(Object? m) => Gear()..loadJson(m);
}
