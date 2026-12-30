// Traducido de features/creatures/domain/creature_regions.dart.
#nullable disable
namespace Worldloom.Features.Creatures.Domain;


/// <summary>
/// Dónde vive cada familia (`criaturas.md` §16.1): las culturas de sus
/// continentes. En un continente de otra cultura sale, pero rara.
/// </summary>
public static partial class CreatureRegions
{
    /// <summary>Peso de una familia fuera de su tierra.</summary>
    public const double Abroad = 0.12;
    public static readonly DartMap<CreatureFamilyId, DartList<CultureId>> Homes = new DartMap<CreatureFamilyId, DartList<CultureId>>
    {
        { CreatureFamilyId.Birds, DartList<CultureId>.Unmodifiable(new CultureId[] { CultureId.China }) },
        { CreatureFamilyId.FoxSpirits, DartList<CultureId>.Unmodifiable(new CultureId[] { CultureId.Japan }) },
        { CreatureFamilyId.Reef, DartList<CultureId>.Unmodifiable(new CultureId[] { CultureId.Polynesia }) },
        { CreatureFamilyId.Frost, DartList<CultureId>.Unmodifiable(new CultureId[] { CultureId.Norse }) },
        { CreatureFamilyId.Jade, DartList<CultureId>.Unmodifiable(new CultureId[] { CultureId.Mesoamerica }) },
        { CreatureFamilyId.Sun, DartList<CultureId>.Unmodifiable(new CultureId[] { CultureId.Egypt }) },
        { CreatureFamilyId.Bronze, DartList<CultureId>.Unmodifiable(new CultureId[] { CultureId.Greek, CultureId.WestEurope }) },
        { CreatureFamilyId.Moss, DartList<CultureId>.Unmodifiable(new CultureId[] { CultureId.Celtic, CultureId.WestEurope }) },
        { CreatureFamilyId.Andes, DartList<CultureId>.Unmodifiable(new CultureId[] { CultureId.Andes }) },
        { CreatureFamilyId.Savanna, DartList<CultureId>.Unmodifiable(new CultureId[] { CultureId.WestAfrica }) },
        { CreatureFamilyId.Temple, DartList<CultureId>.Unmodifiable(new CultureId[] { CultureId.India }) },
        { CreatureFamilyId.River, DartList<CultureId>.Unmodifiable(new CultureId[] { CultureId.China, CultureId.Japan }) },
        { CreatureFamilyId.Winged, DartList<CultureId>.Unmodifiable(new CultureId[] { CultureId.Persia }) },
    };

    /// <summary>
    /// Cuánto pesa [family] en tierra de [culture] (1 en la suya; null:
    /// sin región conocida, todas iguales).
    /// </summary>
    public static double Weight(CreatureFamilyId family, CultureId culture)
    {
        if (culture is null)
        {
            return 1.0;
        }
        return Homes[family].Contains(culture) ? 1.0 : Abroad;
    }
}
