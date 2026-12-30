// Traducido de features/building/domain/plants.dart.
#nullable disable
namespace Worldloom.Features.Building.Domain;


/// <summary>Rareza de una planta (la de Ecos del Tiempo).</summary>
public sealed partial class PlantRarity : DartEnum
{
    public static readonly PlantRarity Common = new("common", 0);
    public static readonly PlantRarity Rare = new("rare", 1);
    public static readonly PlantRarity Epic = new("epic", 2);
    public static readonly PlantRarity Legendary = new("legendary", 3);

    public static readonly DartList<PlantRarity> Values = DartList<PlantRarity>.Unmodifiable(new PlantRarity[] { Common, Rare, Epic, Legendary });

    private PlantRarity(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>
/// Una planta de maceta (`construccion.md` §10). Datos portados de
/// `farming_catalog.dart` de Ecos del Tiempo (solo lectura): nombre,
/// rareza y segundos de crecimiento. El color es el del fruto o la flor.
/// </summary>
public partial class PlantDef
{
    public readonly string Id;
    public readonly string Name;
    public readonly PlantRarity Rarity;
    public readonly double GrowSec;
    /// <summary>0xRRGGBB del fruto o la flor.</summary>
    public readonly long Color;

    public PlantDef(string id, string name, PlantRarity rarity, double growSec, long color)
    {
        this.Id = id;
        this.Name = name;
        this.Rarity = rarity;
        this.GrowSec = growSec;
        this.Color = color;
    }

    /// <summary>El objeto semilla y el de la cosecha (`item_catalog.dart`).</summary>
    public string Seed
    {
        get => $"semilla_{Id}";
    }

    public string Crop
    {
        get => Id;
    }
}

/// <summary>Las 12 plantas de la fase 9.</summary>
public static partial class Plants
{
    public static readonly DartList<PlantDef> All = DartList<PlantDef>.Unmodifiable(new PlantDef[]
    {
        new PlantDef("nabo_claro", "Nabo del claro", PlantRarity.Common, 150.0, 0xEDE3C4L),
        new PlantDef("trigo_dorado", "Trigo dorado", PlantRarity.Common, 200.0, 0xE3B84AL),
        new PlantDef("papa_piedra", "Papa de piedra", PlantRarity.Common, 240.0, 0xB48A55L),
        new PlantDef("calabaza_sendero", "Calabaza del sendero", PlantRarity.Common, 300.0, 0xE8862EL),
        new PlantDef("helecho_dulce", "Helecho dulce", PlantRarity.Common, 260.0, 0x9BD46AL),
        new PlantDef("frutilla_rocio", "Frutilla de rocío", PlantRarity.Rare, 420.0, 0xD93A4AL),
        new PlantDef("cebolla_cobre", "Cebolla de cobre", PlantRarity.Rare, 480.0, 0xC0703AL),
        new PlantDef("arandano_sombra", "Arándano de sombra", PlantRarity.Rare, 520.0, 0x4A5FB8L),
        new PlantDef("flor_cristal", "Flor de cristal", PlantRarity.Rare, 780.0, 0x9FE0F0L),
        new PlantDef("flor_runica", "Flor rúnica", PlantRarity.Epic, 840.0, 0x9A5AD8L),
        new PlantDef("seta_reloj", "Seta del reloj", PlantRarity.Epic, 960.0, 0xE0A040L),
        new PlantDef("rosa_reloj", "Rosa del Reloj Quieto", PlantRarity.Legendary, 1650.0, 0xF08AB0L),
    });
    public static readonly DartMap<string, PlantDef> _byId = D.Build(new DartMap<string, PlantDef>(), l1_ =>
    {
        foreach (var p in All)
        {
            l1_[p.Id] = p;
        }
    });
    public static readonly DartMap<string, PlantDef> _bySeed = D.Build(new DartMap<string, PlantDef>(), l2_ =>
    {
        foreach (var p in All)
        {
            l2_[p.Seed] = p;
        }
    });

    public static PlantDef Of(string id)
    {
        return _byId[id];
    }

    /// <summary>La planta de la semilla [item] (null si no es semilla).</summary>
    public static PlantDef OfSeed(string item)
    {
        return _bySeed[item];
    }

    /// <summary>
    /// Una planta «al azar» pero repetible: la misma [roll] da la misma.
    /// Las comunes salen más (pesos 6, 3, 1, 0 por rareza: las legendarias
    /// no se encuentran, solo se cosechan de semillas raras).
    /// </summary>
    public static PlantDef Pick(long roll)
    {
        var weights = DartList<long>.Unmodifiable(new long[] { 6L, 3L, 1L, 0L });
        long total = 0;
        foreach (var p in All)
        {
            total += weights[p.Rarity.Index];
        }
        long r = D.Mod(System.Math.Abs(roll), total);
        foreach (var p in All)
        {
            r -= weights[p.Rarity.Index];
            if (r < 0)
            {
                return p;
            }
        }
        return ((PlantDef)(object)All.First);
    }
}

/// <summary>
/// Una maceta con su planta (`construccion.md` §10). El crecimiento sale
/// de la hora de plantar y de los ratos regados: sin estado que avance
/// cuadro a cuadro, así todas las PCs ven lo mismo.
/// </summary>
public partial class PotState
{
    public const double WateredFor = 600.0;
    public const double WateredBoost = 0.5;
    /// <summary>Id de la planta (null: vacía).</summary>
    public string Plant;
    public double PlantedAt;
    /// <summary>Ratos regados [desde, hasta), sin solaparse, en orden.</summary>
    public readonly DartList<(double, double)> Watered;

    public PotState(string plant = null, double plantedAt = 0.0, DartList<(double, double)> watered = null)
    {
        this.Plant = plant;
        this.PlantedAt = plantedAt;
        this.Watered = watered ?? new DartList<(double, double)>();
    }

    public PlantDef Def
    {
        get => (Plant is null) ? (PlantDef)(null) : (PlantDef)(Plants.Of(Plant));
    }

    /// <summary>0..1 de crecida a la hora [now] (el reloj del mundo).</summary>
    public double Growth(double now)
    {
        var d = Def;
        if (d is null)
        {
            return 0.0;
        }
        double t = now - PlantedAt;
        foreach (var it3_ in Watered)
        {
            double a = it3_.Item1;
            double b = it3_.Item2;
            double lo = System.Math.Max(a, PlantedAt);
            double hi = System.Math.Min(b, now);
            if (hi > lo)
            {
                t += (hi - lo) * WateredBoost;
            }
        }
        return D.Clamp((double)(t / d.GrowSec), 0.0, 1.0);
    }

    /// <summary>Etapa: 0 brote, 1 hojas, 2 botón, 3 madura (-1 vacía).</summary>
    public long Stage(double now)
    {
        if (Plant is null)
        {
            return -1;
        }
        double g = Growth(now);
        if (g >= 1L)
        {
            return 3;
        }
        return D.Clamp(D.Floor((g * 3L)), 0L, 2L);
    }

    public bool Ripe(double now)
    {
        return Stage(now) == 3;
    }

    public bool WateredAt(double now)
    {
        return Watered.Any(((double, double) w) => now >= w.Item1 && now < w.Item2);
    }

    /// <summary>Riega desde [now] por [wateredFor] (junta con el rato que ya corre).</summary>
    public void Water(double now)
    {
        double end = now + WateredFor;
        if (Watered.IsNotEmpty && (((double, double))(object)Watered.Last).Item2 >= now)
        {
            (double, double) last = Watered.RemoveLast();
            Watered.Add((last.Item1, System.Math.Max(last.Item2, end)));
        }
        else
        {
            Watered.Add((now, end));
        }
        // Lo viejo (antes de plantar) ya no sirve.
        Watered.RemoveWhere(((double, double) w) => w.Item2 < PlantedAt);
    }

    public void PlantNow(string id, double now)
    {
        Plant = id;
        PlantedAt = now;
        Watered.Clear();
    }

    public void Clear()
    {
        Plant = null;
        Watered.Clear();
    }

    /// <summary>
    /// Lo que da al cosechar: 2 del fruto y 1–2 semillas (1 si es rara o
    /// más); [roll] lo decide de forma repetible.
    /// </summary>
    public static DartMap<string, long> Harvest(PlantDef p, long roll)
    {
        long seeds = (p.Rarity == PlantRarity.Common) ? 1 + (D.Mod(System.Math.Abs(roll), 2)) : 1L;
        return new DartMap<string, long> { { p.Crop, 2L }, { p.Seed, seeds } };
    }

    public DartMap<string, object> ToJson()
    {
        return new DartMap<string, object>
        {
            { "p", Plant },
            { "t", PlantedAt },
            { "r", D.Build(new DartList<DartList<double>>(), l4_ =>
            {
                foreach ((double, double) w in Watered)
                {
                    l4_.Add(DartList<double>.Of(new double[] { w.Item1, w.Item2 }));
                }
            }) },
        };
    }

    public static PotState FromJson(object m)
    {
        if (!(D.IsMap(m)))
        {
            return new PotState();
        }
        return new PotState(plant: (string)D.AsMap<object, object>(m)["p"], plantedAt: ((D.NumOrNull(D.AsMap<object, object>(m)["t"])) is { } t5_ ? t5_ : default(double?)) ?? 0.0, watered: D.Build(new DartList<(double, double)>(), l6_ =>
        {
            foreach (var w in (D.AsList<object>(D.AsMap<object, object>(m)["r"])) ?? new DartList<object>())
            {
                if ((D.IsList(w)) && (D.AsList<object>(w).Length == 2))
                {
                    l6_.Add(((D.Num(D.AsList<object>(w)[0])), (D.Num(D.AsList<object>(w)[1]))));
                }
            }
        }));
    }
}
public static partial class PlantsLib
{

    /// <summary>Mezcla repetible de enteros (para las tiradas de semillas y ayudas).</summary>
    public static long MixRoll(long a, long b = 0, long c = 0)
    {
        long h = 0x2545F491 ^ a;
        foreach (long v in DartList<long>.Of(new long[] { b, c }))
        {
            h = ((h ^ v) * 0x01000193) & 0x7fffffff;
            h ^= D.Shr(h, 13);
        }
        h = (h * 0x5bd1e995) & 0x7fffffff;
        return h ^ (D.Shr(h, 15));
    }
}
