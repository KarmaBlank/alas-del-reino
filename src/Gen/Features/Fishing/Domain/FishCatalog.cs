// Traducido de features/fishing/domain/fish_catalog.dart.
#nullable disable
namespace Worldloom.Features.Fishing.Domain;


/// <summary>Rareza de un pez.</summary>
public sealed partial class FishRarity : DartEnum
{
    public static readonly FishRarity Common = new("common", 0, "común", 70.0);
    public static readonly FishRarity Rare = new("rare", 1, "raro", 22.0);
    public static readonly FishRarity Epic = new("epic", 2, "épico", 7.0);
    public static readonly FishRarity Legendary = new("legendary", 3, "legendario", 1.0);

    public static readonly DartList<FishRarity> Values = DartList<FishRarity>.Unmodifiable(new FishRarity[] { Common, Rare, Epic, Legendary });
    public readonly string Label;
    /// <summary>Peso al tirar la rareza (como Ecos).</summary>
    public readonly double Weight;

    public FishRarity(string enumName, long enumIndex, string label, double weight) : base(enumName, enumIndex)
    {
        this.Label = label;
        this.Weight = weight;
    }
}

/// <summary>Qué agua hay bajo la boya o el nadador (§4.3).</summary>
public sealed partial class FishWater : DartEnum
{
    public static readonly FishWater Fresh = new("fresh", 0);
    public static readonly FishWater Bay = new("bay", 1);
    public static readonly FishWater Sea = new("sea", 2);
    public static readonly FishWater Deep = new("deep", 3);

    public static readonly DartList<FishWater> Values = DartList<FishWater>.Unmodifiable(new FishWater[] { Fresh, Bay, Sea, Deep });

    private FishWater(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>Una especie de pez.</summary>
public partial class FishDef
{
    public readonly string Id;
    public readonly string Name;
    public readonly FishWater Water;
    public readonly FishRarity Rarity;
    public readonly long MinCm;
    public readonly long MaxCm;
    /// <summary>Color del lomo (RGB hex), para el cuerpo bajo el agua.</summary>
    public readonly long Color;
    /// <summary>Solo pica de noche.</summary>
    public readonly bool NightOnly;

    public FishDef(string id, string name, FishWater water, FishRarity rarity, long minCm, long maxCm, long color, bool nightOnly = false)
    {
        this.Id = id;
        this.Name = name;
        this.Water = water;
        this.Rarity = rarity;
        this.MinCm = minCm;
        this.MaxCm = maxCm;
        this.Color = color;
        this.NightOnly = nightOnly;
    }

    /// <summary>El objeto del inventario.</summary>
    public string ItemId
    {
        get => $"pez_{Id}";
    }
}

/// <summary>Un pez sacado: su especie y su tamaño.</summary>
public partial class FishCatch
{
    public readonly FishDef Def;
    public readonly long SizeCm;

    public FishCatch(FishDef def, long sizeCm)
    {
        this.Def = def;
        this.SizeCm = sizeCm;
    }
}

public static partial class FishCatalog
{
    public static readonly DartList<FishDef> All = DartList<FishDef>.Unmodifiable(new FishDef[]
    {
        new FishDef("trucha", "Trucha", FishWater.Fresh, FishRarity.Common, minCm: 20L, maxCm: 45L, color: 0x7d8f6aL),
        new FishDef("carpa_dorada", "Carpa dorada", FishWater.Fresh, FishRarity.Rare, minCm: 30L, maxCm: 70L, color: 0xd9a03aL),
        new FishDef("pez_luna", "Pez luna de río", FishWater.Fresh, FishRarity.Epic, minCm: 15L, maxCm: 30L, color: 0xb9c7e8L, nightOnly: true),
        new FishDef("sardina", "Sardina", FishWater.Bay, FishRarity.Common, minCm: 12L, maxCm: 22L, color: 0x8fa7b8L),
        new FishDef("lenguado", "Lenguado", FishWater.Bay, FishRarity.Rare, minCm: 25L, maxCm: 50L, color: 0xa08a68L),
        new FishDef("caballa", "Caballa", FishWater.Sea, FishRarity.Common, minCm: 25L, maxCm: 45L, color: 0x4f7f8fL),
        new FishDef("atun", "Atún real", FishWater.Sea, FishRarity.Rare, minCm: 80L, maxCm: 200L, color: 0x34506eL),
        new FishDef("farol", "Pez farol", FishWater.Deep, FishRarity.Epic, minCm: 30L, maxCm: 60L, color: 0x6a4f8fL, nightOnly: true),
        new FishDef("dragon", "Pez dragón", FishWater.Deep, FishRarity.Legendary, minCm: 120L, maxCm: 260L, color: 0xb8473aL),
    });

    public static FishDef ByItem(string itemId)
    {
        foreach (var f in All)
        {
            if (f.ItemId == itemId)
            {
                return f;
            }
        }
        return null;
    }

    public static bool IsFish(string itemId)
    {
        return DartString.StartsWith(itemId, "pez_");
    }

    /// <summary>
    /// El agua según la superficie y el fondo, medidos sobre el mar (u):
    /// río y lago si la superficie está &gt; 1 u sobre el mar; si no, por la
    /// hondura (§4.3).
    /// </summary>
    public static FishWater WaterOf(double surfaceAboveSea, double depth)
    {
        if (surfaceAboveSea > 1L)
        {
            return FishWater.Fresh;
        }
        if (depth <= 6L)
        {
            return FishWater.Bay;
        }
        if (depth <= 25L)
        {
            return FishWater.Sea;
        }
        return FishWater.Deep;
    }

    /// <summary>Los que pican en [water] a esta hora.</summary>
    public static DartList<FishDef> Biting(FishWater water, bool night)
    {
        return D.Build(new DartList<FishDef>(), l1_ =>
        {
            foreach (var f in All)
            {
                if ((f.Water == water) && ((!f.NightOnly) || night))
                {
                    l1_.Add(f);
                }
            }
        });
    }

    /// <summary>
    /// Tira un pez en [water]. [power] (0–1) es la carga del lance: al
    /// máximo suma 30 % a los no comunes. Si no hay de la rareza que salió,
    /// baja a la siguiente que haya. [r1] y [r2] son dos números al azar
    /// en [0, 1).
    /// </summary>
    public static FishCatch Roll(FishWater water, bool night, double power, double r1, double r2, double r3 = 0.5)
    {
        var pool = Biting(water, night: night);
        if (pool.IsEmpty)
        {
            // Toda agua tiene al menos un común de día; por si acaso.
            var f2 = All.FirstWhere((FishDef f3) => f3.Water == water, orElse: () => All[0]);
            return new FishCatch(f2, _size(f2, r2));
        }
        double bonus = 1L + 0.3 * D.Clamp((double)power, 0.0, 1.0);
        var present = D.Build(new DartSet<FishRarity>(), l2_ =>
        {
            foreach (var f2 in pool)
            {
                l2_.Add(f2.Rarity);
            }
        });
        double total = 0.0;
        foreach (var r in present)
        {
            total += r.Weight * ((r == FishRarity.Common) ? (double)(1L) : (double)(bonus));
        }
        double x = r1 * total;
        var rarity = ((FishRarity)(object)present.First);
        foreach (var r in FishRarity.Values)
        {
            if (!present.Contains(r))
            {
                continue;
            }
            double w = r.Weight * ((r == FishRarity.Common) ? (double)(1L) : (double)(bonus));
            if (x < w)
            {
                rarity = r;
                break;
            }
            x -= w;
            rarity = r;
        }
        var some = D.Build(new DartList<FishDef>(), l3_ =>
        {
            foreach (var f2 in pool)
            {
                if (f2.Rarity == rarity)
                {
                    l3_.Add(f2);
                }
            }
        });
        var f = some[D.Clamp(D.Floor((r3 * some.Length)), 0L, some.Length - 1)];
        return new FishCatch(f, _size(f, r2));
    }

    public static long _size(FishDef f, double r)
    {
        return D.Round((f.MinCm + (f.MaxCm - f.MinCm) * r));
    }
}
