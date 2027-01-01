// Traducido de features/creatures/data/summon_probe.dart.
#nullable disable
namespace Worldloom.Features.Creatures.Data;


/// <summary>
/// [SummonProbe] sobre el mundo del vuelo (`criaturas.md` §7.1.1): el
/// piso cuenta el lomo de un titán y los pedestales; el agua, el mar, los
/// lagos y la que pone el jugador.
/// </summary>
public partial class FlightSummonProbe : SummonProbe
{
    public readonly FlightWorld World;

    /// <summary>
    /// Lo que está más alto que esto (radio, u) es techo y no piso: con un titán del
    /// cielo pasando por encima, su lomo contaba como el suelo y nada cabía.
    /// </summary>
    public double Under = double.PositiveInfinity;

    public FlightSummonProbe(FlightWorld world)
    {
        this.World = world;
    }

    public double Floor(Vector3 dir)
    {
        double f = World.FloorRadius(dir);
        var w = World;
        if (w is PlanetFlightWorld)
        {
            double? top = ((PlanetFlightWorld)w).Raised(dir, Under);
            if ((top is not null) && top.Value > f)
            {
                return top.Value;
            }
        }
        return f;
    }

    public double? Water(Vector3 dir)
    {
        return World.IsWater(dir) ? (double?)(World.SurfaceRadius(dir)) : (double?)(null);
    }

    public bool Blocked(Vector3 p, double r)
    {
        return World.ObstaclePush(p, r) is not null;
    }
}
