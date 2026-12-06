import '../../villages/domain/culture.dart';
import 'creature_family.dart';

/// Dónde vive cada familia (`criaturas.md` §16.1): las culturas de sus
/// continentes. En un continente de otra cultura sale, pero rara.
abstract final class CreatureRegions {
  /// Peso de una familia fuera de su tierra.
  static const abroad = 0.12;

  static const homes = <CreatureFamilyId, List<CultureId>>{
    CreatureFamilyId.birds: [CultureId.china],
    CreatureFamilyId.foxSpirits: [CultureId.japan],
    CreatureFamilyId.reef: [CultureId.polynesia],
    CreatureFamilyId.frost: [CultureId.norse],
    CreatureFamilyId.jade: [CultureId.mesoamerica],
    CreatureFamilyId.sun: [CultureId.egypt],
    CreatureFamilyId.bronze: [CultureId.greek, CultureId.westEurope],
    CreatureFamilyId.moss: [CultureId.celtic, CultureId.westEurope],
    CreatureFamilyId.andes: [CultureId.andes],
    CreatureFamilyId.savanna: [CultureId.westAfrica],
    CreatureFamilyId.temple: [CultureId.india],
    CreatureFamilyId.river: [CultureId.china, CultureId.japan],
    CreatureFamilyId.winged: [CultureId.persia],
  };

  /// Cuánto pesa [family] en tierra de [culture] (1 en la suya; null:
  /// sin región conocida, todas iguales).
  static double weight(CreatureFamilyId family, CultureId? culture) {
    if (culture == null) return 1;
    return homes[family]!.contains(culture) ? 1 : abroad;
  }
}
