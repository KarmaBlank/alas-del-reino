// Trueque de cosecha y pesca con los aldeanos (`pesca_y_cocina.md` §6.6).

import '../../building/domain/mount_gear.dart';
import '../../building/domain/plants.dart';
import '../../fishing/domain/fish_catalog.dart';
import 'village.dart';
import 'village_rules.dart';

/// Lo que piden y dan los comerciantes por lo que cultivas y pescas, y los
/// encargos de comida («tráeme 5 truchas»). Todo sale del id del aldeano:
/// el mismo aldeano pide siempre lo mismo.
abstract final class HarvestBarter {
  /// Cosecha común que aceptan (lo que crece rápido).
  static final List<String> crops = [
    for (final p in Plants.all)
      if (p.rarity == PlantRarity.common) p.crop,
  ];

  /// Semillas raras o épicas que dan.
  static final List<String> rareSeeds = [
    for (final p in Plants.all)
      if (p.rarity == PlantRarity.rare || p.rarity == PlantRarity.epic) p.seed,
  ];

  /// Peces comunes que aceptan.
  static final List<String> fish = [
    for (final f in FishCatalog.all)
      if (f.rarity == FishRarity.common) f.itemId,
  ];

  /// Equipo de montura que dan (sin el de saciedad: las monturas no
  /// tienen hambre).
  static const gear = [
    GearItems.silla,
    GearItems.alforjas,
    GearItems.amuletoAliento,
    GearItems.amuletoPlaneo,
  ];

  static int _roll(String id, int salt) {
    var h = 0x811C9DC5 ^ salt;
    for (final c in id.codeUnits) {
      h = ((h ^ c) * 0x01000193) & 0x7FFFFFFF;
    }
    return h;
  }

  static T _pick<T>(List<T> list, String id, int salt) =>
      list[_roll(id, salt) % list.length];

  /// Las dos ofertas de cosecha y pesca de un comerciante: su cosecha por
  /// una semilla rara, y su pescado por equipo de montura.
  static List<TradeOffer> offers(Villager trader) => [
        TradeOffer('${trader.id}:cosecha', _pick(crops, trader.id, 1),
            4 + _roll(trader.id, 2) % 3, _pick(rareSeeds, trader.id, 3), 1),
        TradeOffer('${trader.id}:pesca', _pick(fish, trader.id, 4),
            3 + _roll(trader.id, 5) % 3, _pick(gear, trader.id, 6), 1),
      ];

  /// Un encargo de comida para [who] («tráeme 5 truchas»), o null si no
  /// le toca (lo decide su id, sin tocar el azar de la aldea).
  static QuestDef? quest(String who) {
    if (_roll(who, 7) % 2 == 0) return null;
    final byFish = _roll(who, 8) % 2 == 0;
    return QuestDef(
      id: 'comida:$who',
      item: byFish ? _pick(fish, who, 9) : _pick(crops, who, 10),
      count: 3 + _roll(who, 11) % 4,
      rewardItem:
          byFish ? _pick(gear, who, 12) : _pick(rareSeeds, who, 13),
      rewardCount: 1,
    );
  }
}
