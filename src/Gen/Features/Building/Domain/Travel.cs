// Traducido de features/building/domain/travel.dart.
#nullable disable
namespace Worldloom.Features.Building.Domain;


/// <summary>Un lugar al que se puede viajar (`construccion.md` §7).</summary>
public partial class TravelSpot
{
    /// <summary>`f:id` para fogatas, `s:id` para santuarios.</summary>
    public readonly string Key;
    public readonly string Name;
    public readonly Vector3 Position;
    public readonly bool Shrine;

    public TravelSpot(string key, string name, Vector3 position, bool shrine = false)
    {
        this.Key = key;
        this.Name = name;
        this.Position = position;
        this.Shrine = shrine;
    }
}

/// <summary>El costo y las reglas del viaje rápido (§9.8 del paraguas).</summary>
public static partial class TravelRules
{
    /// <summary>Distancia sobre la superficie que paga un cristal (u).</summary>
    public const double PerCrystal = 10000.0;
    /// <summary>A esto de un santuario despierto se puede salir de viaje.</summary>
    public const double ShrineReach = 6.0;
    public const string Crystal = "cristal_viaje";

    /// <summary>Distancia sobre la superficie entre [a] y [b] (arco al radio medio).</summary>
    public static double SurfaceDistance(Vector3 a, Vector3 b)
    {
        double ra = a.Length;
        double rb = b.Length;
        if (ra < 1e-9 || rb < 1e-9)
        {
            return a.DistanceTo(b);
        }
        double cos = D.Clamp((double)(a.Dot(b) / (ra * rb)), -1.0, 1.0);
        return (System.Math.Acos(cos) * (ra + rb)) / 2L;
    }

    /// <summary>
    /// Cristales para ir de [from] a [spot]: a un santuario, gratis; a una
    /// fogata, lo que cueste el camino.
    /// </summary>
    public static long CostTo(Vector3 from, TravelSpot spot)
    {
        return spot.Shrine ? 0L : Cost(from, spot.Position);
    }

    /// <summary>Cristales para ir de [from] a [to]: uno por cada 10 000 u, mínimo 1.</summary>
    public static long Cost(Vector3 from, Vector3 to)
    {
        return System.Math.Max(1L, D.Ceil((SurfaceDistance(from, to) / PerCrystal)));
    }

    /// <summary>
    /// Los destinos, sin el lugar de donde se sale (a menos de 3 u), del más
    /// cercano al más lejano.
    /// </summary>
    public static DartList<TravelSpot> Destinations(Vector3 from, IEnumerable<TravelSpot> all)
    {
        var @out = D.Build(new DartList<TravelSpot>(), l1_ =>
        {
            foreach (var s in all)
            {
                if (s.Position.DistanceTo(from) > 3L)
                {
                    l1_.Add(s);
                }
            }
        });
        @out.Sort((TravelSpot a, TravelSpot b) => D.Compare(a.Position.DistanceTo(from), b.Position.DistanceTo(from)));
        return @out;
    }
}
