// Traducido de features/fishing/domain/fish_stock.dart.
#nullable disable
namespace Worldloom.Features.Fishing.Domain;


/// <summary>
/// Un pez de la población de una celda (`pesca_y_cocina.md` §4.2.15): fijo
/// por la semilla, la celda y su ranura. Es el que se ve bajo el agua y el
/// que pica.
/// </summary>
public partial class StockFish
{
    /// <summary>
    /// Id estable (para `fauna.json` y `f8caza`): nunca choca con los
    /// animales (bit 40 arriba).
    /// </summary>
    public readonly long Id;
    public readonly SurfaceCell Cell;
    public readonly long Slot;
    public readonly FishWater Water;
    /// <summary>Especie y tamaño.</summary>
    public readonly FishCatch Fish;
    /// <summary>Su casa: un punto de la superficie del agua (radio de la superficie).</summary>
    public readonly Vector3 Home;

    public StockFish(long id, SurfaceCell cell, long slot, FishWater water, FishCatch fish, Vector3 home)
    {
        this.Id = id;
        this.Cell = cell;
        this.Slot = slot;
        this.Water = water;
        this.Fish = fish;
        this.Home = home;
    }
}

/// <summary>Los números de la población (§4.2.15).</summary>
public static partial class FishStockRule
{
    /// <summary>
    /// Muestras por lado de la celda (4 × 4, cada ~4 u): un laguito de unas
    /// pocas u cae en alguna.
    /// </summary>
    public const long Samples = 4;
    /// <summary>Hondura mínima de una muestra de agua (u).</summary>
    public const double MinDepth = 0.5;
    /// <summary>
    /// Un pez sacado vuelve a los [respawnSec] s de edad del mundo, ± 25 %
    /// (sale del id: cada uno a su tiempo, de a uno).
    /// </summary>
    public const double RespawnSec = 480.0;
    /// <summary>Bit de arriba de los ids de peces.</summary>
    public const long IdBase = 1099511627776;

    /// <summary>Peces por celda toda de agua.</summary>
    public static long CapOf(FishWater w)
    {
        return ((long)(w switch
        {
            var c1_ when c1_ == FishWater.Fresh => 4L,
            var c2_ when c2_ == FishWater.Bay => 5L,
            var c3_ when c3_ == FishWater.Sea => 6L,
            var c4_ when c4_ == FishWater.Deep => 3L,
        }));
    }

    public static double RespawnFor(long id)
    {
        return RespawnSec * (0.75 + 0.5 * ((double)(CreatureGenomeLib.MixSeed(id, 0x5e7L) & 0xffff) / 0xffff));
    }

    public static long IdOf(long worldSeed, SurfaceCell c, long slot)
    {
        return IdBase + (D.Shl((CreatureGenomeLib.MixSeed(worldSeed, c.Face * 1000003 + c.I, c.J, 0xf157L) & 0x3ffffff), 4)) + slot;
    }

    /// <summary>
    /// El tope para [water] con [wet] de [total] muestras de agua: × la
    /// parte de agua, redondeado arriba, al menos 1 si hay agua.
    /// </summary>
    public static long CapFor(FishWater water, long wet, long total)
    {
        if (wet <= 0)
        {
            return 0;
        }
        return System.Math.Max(1L, D.Ceil(((double)(CapOf(water) * wet) / total)));
    }
}

/// <summary>
/// La población de peces por celda (§4.2.15). Pura: todo sale de la
/// semilla, la celda y el agua (igual en cualquier máquina); lo sacado lo
/// lleva `WildState` (`muertos`, como la caza).
/// </summary>
public static partial class FishStock
{

    /// <summary>Los peces de [c] (vivos o no: quien llama mira `WildState.alive`).</summary>
    public static DartList<StockFish> CellFish(long worldSeed, SurfaceGrid grid, SurfaceCell c, WaterGround g, double seaRadius)
    {
        const long n = 4;
        DartList<(Vector3, FishWater, double)> wet = new DartList<(Vector3, FishWater, double)>();
        double deepest = -1.0;
        FishWater cellWater = default;
        for (long a = 0; a < n; a++)
        {
            for (long b = 0; b < n; b++)
            {
                var d = grid.Direction(c, (a + 0.5) / n, (b + 0.5) / n);
                if (!g.IsWater(d))
                {
                    continue;
                }
                double surf = g.SurfaceRadius(d);
                double floor = g.FloorRadius(d);
                double depth = surf - floor;
                if ((!(depth >= FishStockRule.MinDepth)) || (!double.IsFinite(surf)))
                {
                    continue;
                }
                var w = FishCatalog.WaterOf(surfaceAboveSea: surf - seaRadius, depth: depth);
                wet.Add((d * surf, w, depth));
                if (depth > deepest)
                {
                    deepest = depth;
                    cellWater = w;
                }
            }
        }
        if (cellWater is null)
        {
            return new DartList<StockFish>();
        }
        long cap = FishStockRule.CapFor(cellWater, wet.Length, n * n);
        var r = new DartRandom(CreatureGenomeLib.MixSeed(worldSeed, c.Face * 1000003 + c.I, c.J, 0xf158L));
        DartList<StockFish> @out = new DartList<StockFish>();
        for (long slot = 0; slot < cap; slot++)
        {
            var (home, water, _) = wet[r.NextInt(wet.Length)];
            var fish = FishCatalog.Roll(water, night: true, power: 0.0, r1: r.NextDouble(), r2: r.NextDouble(), r3: r.NextDouble());
            @out.Add(new StockFish(id: FishStockRule.IdOf(worldSeed, c, slot), cell: c, slot: slot, water: water, fish: fish, home: home.Clone()));
        }
        return @out;
    }
}
