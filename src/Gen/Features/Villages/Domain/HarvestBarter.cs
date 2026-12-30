// Traducido de features/villages/domain/harvest_barter.dart.
#nullable disable
namespace Worldloom.Features.Villages.Domain;


/// <summary>
/// Lo que piden y dan los comerciantes por lo que cultivas y pescas, y los
/// encargos de comida («tráeme 5 truchas»). Todo sale del id del aldeano:
/// el mismo aldeano pide siempre lo mismo.
/// </summary>
public static partial class HarvestBarter
{
    /// <summary>Cosecha común que aceptan (lo que crece rápido).</summary>
    public static readonly DartList<string> Crops = D.Build(new DartList<string>(), l1_ =>
    {
        foreach (var p in Plants.All)
        {
            if (p.Rarity == PlantRarity.Common)
            {
                l1_.Add(p.Crop);
            }
        }
    });
    /// <summary>Semillas raras o épicas que dan.</summary>
    public static readonly DartList<string> RareSeeds = D.Build(new DartList<string>(), l2_ =>
    {
        foreach (var p in Plants.All)
        {
            if ((p.Rarity == PlantRarity.Rare) || (p.Rarity == PlantRarity.Epic))
            {
                l2_.Add(p.Seed);
            }
        }
    });
    /// <summary>Peces comunes que aceptan.</summary>
    public static readonly DartList<string> Fish = D.Build(new DartList<string>(), l3_ =>
    {
        foreach (var f in FishCatalog.All)
        {
            if (f.Rarity == FishRarity.Common)
            {
                l3_.Add(f.ItemId);
            }
        }
    });
    /// <summary>Equipo de montura que dan.</summary>
    public static readonly DartList<string> Gear = DartList<string>.Unmodifiable(new string[]
    {
        GearItems.Silla,
        GearItems.Alforjas,
        GearItems.AmuletoAliento,
        GearItems.AmuletoPlaneo,
    });

    public static long _roll(string id, long salt)
    {
        long h = 0x811C9DC5L ^ salt;
        foreach (long c in DartString.CodeUnits(id))
        {
            h = ((h ^ c) * 0x01000193) & 0x7FFFFFFF;
        }
        return h;
    }

    public static T _pick<T>(DartList<T> list, string id, long salt)
    {
        return list[D.Mod(_roll(id, salt), list.Length)];
    }

    /// <summary>
    /// Las dos ofertas de cosecha y pesca de un comerciante: su cosecha por
    /// una semilla rara, y su pescado por equipo de montura.
    /// </summary>
    public static DartList<TradeOffer> Offers(Villager trader)
    {
        return DartList<TradeOffer>.Of(new TradeOffer[]
        {
            new TradeOffer($"{trader.Id}:cosecha", _pick<string>(Crops, trader.Id, 1L), 4 + (D.Mod(_roll(trader.Id, 2L), 3)), _pick<string>(RareSeeds, trader.Id, 3L), 1L),
            new TradeOffer($"{trader.Id}:pesca", _pick<string>(Fish, trader.Id, 4L), 3 + (D.Mod(_roll(trader.Id, 5L), 3)), _pick<string>(Gear, trader.Id, 6L), 1L),
        });
    }

    /// <summary>
    /// Un encargo de comida para [who] («tráeme 5 truchas»), o null si no
    /// le toca (lo decide su id, sin tocar el azar de la aldea).
    /// </summary>
    public static QuestDef Quest(string who)
    {
        if ((D.Mod(_roll(who, 7L), 2)) == 0)
        {
            return null;
        }
        bool byFish = (D.Mod(_roll(who, 8L), 2)) == 0;
        return new QuestDef(id: $"comida:{who}", item: byFish ? _pick<string>(Fish, who, 9L) : _pick<string>(Crops, who, 10L), count: 3 + (D.Mod(_roll(who, 11L), 4)), rewardItem: byFish ? _pick<string>(Gear, who, 12L) : _pick<string>(RareSeeds, who, 13L), rewardCount: 1L);
    }
}
