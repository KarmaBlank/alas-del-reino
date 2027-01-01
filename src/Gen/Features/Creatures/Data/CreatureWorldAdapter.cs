// Traducido de features/creatures/data/creature_world_adapter.dart.
#nullable disable
namespace Worldloom.Features.Creatures.Data;


/// <summary>
/// Adaptador (`criaturas.md` §4.7): responde a las criaturas con las
/// mismas preguntas que ya hace el vuelo (`FlightWorld`). En el planeta,
/// [habitatAt] sale del bioma y [cultureAt] de la cultura del continente
/// (§16.1–§16.2); si no, decide por altura.
/// </summary>
public partial class FlightCreatureWorld : CreatureWorld
{
    /// <summary>Hondura máxima del mar con arrecife (u) y de una bahía.</summary>
    public const double ReefDepth = 25.0;
    public const double BayDepth = 6.0;
    /// <summary>Altura sobre el mar desde la que empiezan los picos (u).</summary>
    public const double PeaksAbove = 140.0;
    /// <summary>
    /// Hasta cuánto por encima de su punto un piso alzado cuenta como suelo
    /// (u): un escalón del lomo, no el titán que pasa por arriba.
    /// </summary>
    public const double RaisedReach = 1.5;
    /// <summary>Medio ancho con que apoya una criatura sobre lo picado (`picar.md` §6.2).</summary>
    public const double CreatureFit = 0.3;
    public readonly FlightWorld World;
    /// <summary>
    /// Bioma y cultura ya preguntados, por punto (las ranuras de aparición
    /// caen siempre en los mismos puntos dentro de un ciclo).
    /// </summary>
    public readonly DartMap<long, (Biome, CultureId)> _cache = new DartMap<long, (Biome, CultureId)>();
    /// <summary>
    /// El hábitat por dirección (a ~3 u): el repoblado pregunta lo mismo
    /// cada 2 s por cada casilla cercana y costaba 15–31 ms en un cuadro
    /// (medido con la foto de la cueva, `picar.md` §5).
    /// </summary>
    public readonly DartMap<(long, long, long), Habitat> _habitats = new DartMap<(long, long, long), Habitat>();

    public FlightCreatureWorld(FlightWorld world)
    {
        this.World = world;
    }

    public (Biome, CultureId)? _region(Vector3 d)
    {
        var w = World;
        if (!(w is PlanetFlightWorld))
        {
            return null;
        }
        long key = DartObject.Hash(D.Round((d.X * 4096L)), D.Round((d.Y * 4096L)), D.Round((d.Z * 4096L)));
        (Biome, CultureId)? hit = _cache.Get(key);
        if (hit is not null)
        {
            return hit.Value;
        }
        if (_cache.Length > 6000)
        {
            _cache.Clear();
        }
        var s = ((PlanetFlightWorld)w).Sampler;
        var biome = s.Sample(d.X, d.Y, d.Z).Biome;
        var c = s.Plates.ContinentAt(d.X, d.Y, d.Z);
        (Biome, CultureId) r = (biome, Culture.ForContinent(c, s.Config.Seed));
        _cache[key] = r;
        return r;
    }

    /// <summary>La cultura del continente en [p] (null fuera del planeta).</summary>
    public CultureId CultureAt(Vector3 p)
    {
        return (_region(p.Normalized()) is { } t1_ ? t1_.Item2 : default(CultureId));
    }

    public Vector3 GroundPoint(Vector3 p)
    {
        var d = p.Normalized();
        double floor = FloorAt(d, p.Length);
        // El lomo de un titán o un pedestal (§7.1.1): cuenta como suelo para
        // la que ya está encima (hasta [raisedReach] u abajo de su punto); la
        // que va por el terreno debajo de un titán del cielo no sube a él.
        var w = World;
        if (w is PlanetFlightWorld)
        {
            double? top = ((PlanetFlightWorld)w).Raised(d, p.Length + RaisedReach);
            if ((top is not null) && top.Value > floor && top.Value <= p.Length + RaisedReach)
            {
                return d * top.Value;
            }
        }
        return d * floor;
    }

    /// <summary>
    /// El suelo en [d] para lo que está a [height] del centro: el primero
    /// bajo esa altura ([PlanetFlightWorld.floorRadiusFor], como los
    /// cerebros de los animales). Antes era [FlightWorld.floorRadius], que
    /// en lo picado y en las cuevas mira los pies del viajero: lejos de él
    /// daba la superficie de arriba, y la criatura que caía a una cueva se
    /// iba 14 u para arriba, rebotaba y cruzaba paredes (2026-12-16). Si su
    /// sección aún no tiene malla (NaN), el de antes.
    /// </summary>
    public double FloorAt(Vector3 d, double height)
    {
        var w = World;
        if (w is PlanetFlightWorld)
        {
            double f = ((PlanetFlightWorld)w).FloorRadiusFor(d, height, CreatureFit);
            if (!double.IsNaN(f))
            {
                return f;
            }
        }
        return World.FloorRadius(d);
    }

    /// <summary>
    /// El suelo local con curvatura (`criaturas.md` §4.7.1): seis
    /// consultas a [groundPoint] alrededor de [p], a [reach] u.
    /// </summary>
    public global::Worldloom.Features.Creatures.Domain.Body.LocalGround LocalGround(Vector3 p, double reach = 0.6)
    {
        var d = p.Normalized();
        double water = World.IsWater(d) ? D.Clamp((double)(World.SurfaceRadius(d) - World.FloorRadius(d)), 0.0, 1e4) : 0.0;
        return global::Worldloom.Features.Creatures.Domain.Body.LocalGround.Fit(p, GroundPoint, up: d, reach: reach, waterHeight: water);
    }

    public Habitat HabitatAt(Vector3 p)
    {
        var d = p.Normalized();
        // Sobre un lago de cueva no nace nada, y no se guarda: arriba es otra cosa.
        if (World is PlanetFlightWorld pw && pw.CaveLake?.Invoke(d) is not null) return null;
        (long, long, long) key = (D.Round((d.X * 4096L)), D.Round((d.Y * 4096L)), D.Round((d.Z * 4096L)));
        if (_habitats.ContainsKey(key))
        {
            return _habitats[key];
        }
        if (_habitats.Length > 20000)
        {
            _habitats.Clear();
        }
        return _habitats[key] = _habitatNow(d);
    }

    public Habitat _habitatNow(Vector3 d)
    {
        double floor = World.FloorRadius(d);
        double sea = World.SeaRadius;
        if (World.IsWater(d))
        {
            double depth = sea - floor;
            if (depth <= BayDepth)
            {
                return Habitat.Bay;
            }
            if (depth <= ReefDepth)
            {
                return Habitat.ShallowSea;
            }
            return null;
        }
        double h = floor - sea;
        if (h > PeaksAbove)
        {
            return Habitat.Peaks;
        }
        if (h <= 1.5)
        {
            return null;
        }
        (Biome, CultureId)? region = _region(d);
        if (region is null)
        {
            return Habitat.Forest;
        }
        return ((Habitat)(region.Value.Item1 switch
        {
            var c2_ when c2_ == Biome.Forest => Habitat.Forest,
            var c3_ when c3_ == Biome.Meadow => Habitat.Meadow,
            var c4_ when (c4_ == Biome.DryGrass || c4_ == Biome.Plateau) => Habitat.Dryland,
            var c5_ when ((c5_ == Biome.ColdForest || c5_ == Biome.Tundra) || c5_ == Biome.Snow) => Habitat.Frost,
            var c6_ when c6_ == Biome.Swamp => Habitat.Wetland,
            var c7_ when ((c7_ == Biome.Hills || c7_ == Biome.Rock) || c7_ == Biome.Cliffs) => Habitat.Rocky,
            _ => Habitat.Wetland,
        }));
    }
}
