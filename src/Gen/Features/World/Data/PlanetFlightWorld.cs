// Traducido de features/world/data/planet_flight_world.dart.
#nullable disable
namespace Worldloom.Features.World.Data;


/// <summary>
/// Adaptador: responde a las preguntas del vuelo usando el terreno del
/// planeta y sus corrientes de aire.
/// </summary>
public partial class PlanetFlightWorld : FlightWorld
{
    // La altura natural de los últimos puntos preguntados, cada uno en su
    // casilla numerada (`rendimiento.md` §10.8): el mismo punto se pregunta
    // varias veces por cuadro (suelo, ¿es agua?, fondo) y siempre da lo mismo.
    public const long _slots = 2048;
    public readonly TerrainSampler Sampler;
    /// <summary>Rocas y árboles cercanos (los llena la escenografía al cargarlos).</summary>
    public readonly SceneryObstacles Obstacles = new SceneryObstacles();
    /// <summary>
    /// Lo que solo chocan las criaturas (`criaturas.md` §4.7.5): pisos altos
    /// y techos de la obra (el jinete los pisa). Lo pone la obra.
    /// </summary>
    public readonly SceneryObstacles CreatureObstacles = new SceneryObstacles();
    public readonly ThermalField Thermals;
    /// <summary>
    /// La marejada del mar; [time] avanza con el juego para que el agua (y
    /// lo que flota en ella) suba y baje con las olas.
    /// </summary>
    public readonly SeaWaves Waves;
    public double Time = 0.0;
    /// <summary>
    /// Suelo que camina (el lomo de un colosal, `colosales.md` §9.1): el
    /// radio de su superficie en esa dirección, o null. Lo pone el
    /// controlador de colosales solo mientras el viajero va encima.
    /// </summary>
    public System.Func<Vector3, double?> Deck;
    /// <summary>
    /// Pisos firmes chicos (el pedestal de un santuario, `coop_loop.md`
    /// §4.2): cada uno da el radio de su piso en una dirección, o null fuera
    /// de él. Cada controlador pone el suyo solo mientras el viajero va
    /// encima (así, de costado no te sube de golpe).
    /// </summary>
    public readonly DartMap<object, System.Func<Vector3, double?>> Floors = new DartMap<object, System.Func<Vector3, double?>>();
    /// <summary>
    /// Suelo de voxels picados o puestos (`picar.md` §5): el radio de la
    /// tapa de la columna en esa dirección, o null donde el terreno es el
    /// natural. Lo pone el controlador del picado.
    /// </summary>
    public System.Func<Vector3, double?> VoxelGround;
    /// <summary>
    /// Como [voxelGround] pero para quien tiene los pies a `feet` (los
    /// animales, `fauna_por_planeta.md` §8.1): mira su propia sección, no
    /// la del viajero. NaN: ahí no hay malla todavía.
    /// </summary>
    public System.Func<Vector3, double, double?> VoxelGroundFor;
    /// <summary>
    /// Si el viajero va por una cueva o un túnel debajo del lecho en esa
    /// dirección (`water.md` §22): el agua de arriba no es suya. Sin esto,
    /// al pasar bajo un lago el juego lo creía nadando y lo subía de golpe a
    /// la superficie. Lo pone el controlador del picado.
    /// </summary>
    public System.Func<Vector3, bool> UnderBed;
    /// <summary>
    /// El lago de la cueva donde va el viajero (`water.md` §20): nivel y lecho en
    /// esa dirección, o null. Es agua como la de arriba: se vadea, se nada y se
    /// bucea. Lo pone el controlador del picado.
    /// </summary>
    public System.Func<Vector3, (double Level, double Bed)?> CaveLake;
    /// <summary>
    /// Las paredes de lo picado (`picar.md` §6): cuánto mover una esfera
    /// para sacarla de la roca de un túnel, o null. Lo pone el controlador
    /// del picado. Sin esto un túnel no tenía paredes: el viajero subía
    /// por la curva del piso hasta salir del túnel.
    /// </summary>
    public System.Func<Vector3, double, Vector3> VoxelPush;
    /// <summary>
    /// Agua de celdas (`water.md` §12.5): el radio de su superficie en esa
    /// dirección si es honda para nadar, o null. Lo pone el controlador del
    /// agua líquida.
    /// </summary>
    public System.Func<Vector3, double?> LiquidSurface;
    /// <summary>
    /// Cuerpos grandes que la cámara no atraviesa (`colosales.md` §9.1):
    /// cada uno dice si un punto queda adentro. Los pone el controlador de
    /// colosales mientras el titán está cerca (vayas encima o no).
    /// </summary>
    public readonly DartMap<object, System.Func<Vector3, bool>> CameraSolids = new DartMap<object, System.Func<Vector3, bool>>();
    /// <summary>
    /// Los lomos de los titanes cercanos (`colosales.md` §12.6.4), estén
    /// o no el viajero encima: solo para [raised] (las criaturas). [deck]
    /// sigue siendo el del viajero.
    /// </summary>
    public readonly DartMap<object, System.Func<Vector3, double?>> Decks = new DartMap<object, System.Func<Vector3, double?>>();
    /// <summary>
    /// Si en [d] hay una balsa (`balsa_y_viento.md` §6): ahí manda su
    /// cubierta aunque una cresta la pase. Lo pone el controlador.
    /// </summary>
    public System.Func<Vector3, bool> DryDeck;
    public readonly double[] _slotAt = D.Also(new double[_slots * 4], o1_ => { o1_.FillRange(0L, _slots * 4, DartDouble.Nan); });
    /// <summary>
    /// Lo que se mueve y también ataja el cuerpo: los troncos caídos y la
    /// leña (`recursos.md` §5.15). Lo pone el campamento.
    /// </summary>
    public System.Func<Vector3, double, Vector3> MovablePush;

    public PlanetFlightWorld(TerrainSampler sampler, SeaWaves waves = null)
    {
        this.Sampler = sampler;
        this.Waves = waves ?? SeaWaves.Calm();
        this.Thermals = ThermalField.Generate(seed: sampler.Config.Seed, elevationAt: (Vector3 d) => sampler.Elevation(d.X, d.Y, d.Z), surfaceRadius: (Vector3 d) => sampler.SurfaceRadius(d.X, d.Y, d.Z));
    }

    /// <summary>Si [p] está dentro de la roca o la tierra, sin margen. Lo pone el picado.</summary>
    public System.Func<Vector3, bool> RockAt;

    /// <summary>Si [p] queda dentro de alguno de [cameraSolids].</summary>
    public bool CameraSolid(Vector3 p)
    {
        foreach (var f in CameraSolids.Values)
        {
            if (f(p))
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// Lo que se pisa encima del terreno en [d] (el lomo de un titán, el
    /// pedestal de un santuario), o null: para las criaturas, que caminan
    /// sobre el piso de verdad (`criaturas.md` §7.1.1). Antes el lomo solo
    /// estaba mientras el viajero iba encima: sin él la criatura caía al
    /// terreno de abajo, dentro del titán. Lo que pasa de [under] (radio)
    /// es techo y no cuenta.
    /// </summary>
    public double? Raised(Vector3 d, double under = double.PositiveInfinity)
    {
        double? top = _raised(d);
        if (top > under) top = null;
        foreach (var f in Decks.Values)
        {
            double? h = f(d);
            if ((h is not null) && h.Value <= under && ((top is null) || h.Value > top.Value))
            {
                top = h.Value;
            }
        }
        return top;
    }

    /// <summary>
    /// El agua (o el suelo) sin nada encima al tiempo [t], sin las ondas de
    /// las estelas: donde flota una balsa.
    /// </summary>
    public double WaterRadius(Vector3 d, double t)
    {
        if (CaveLake?.Invoke(d) is { } cave) return System.Math.Max(cave.Level, _caveFloor(d, cave));
        double g = _natural(d, t: t);
        double? w = (LiquidSurface is { } t3_ ? t3_(d) : default(double?));
        return ((w is not null) && w.Value > g) ? w.Value : g;
    }

    /// <summary>Lo más alto de [deck] y [floors] en [d], o null.</summary>
    public double? _raised(Vector3 d)
    {
        double? top = (Deck is { } t4_ ? t4_(d) : default(double?));
        foreach (var f in Floors.Values)
        {
            double? h = f(d);
            if ((h is not null) && ((top is null) || h.Value > top.Value))
            {
                top = h.Value;
            }
        }
        return top;
    }

    public double SeaRadius
    {
        get => Sampler.Config.Radius;
    }

    /// <summary>
    /// El suelo, o la superficie del agua con sus olas. Las olas solo
    /// llegan al mar abierto: un lago queda quieto (ver
    /// [TerrainSampler.swell]); el dibujo del agua usa el mismo valor.
    /// </summary>
    public double SurfaceRadius(Vector3 d)
    {
        double? top = _raised(d);
        if (top is not null)
        {
            if ((DryDeck is { } t5_ ? t5_(d) : default(bool?)) ?? false)
            {
                return top.Value;
            }
            return System.Math.Max(top.Value, _ground(d));
        }
        return _ground(d);
    }

    public (double Radius, bool Rough) Stand(Vector3 d, double feet, double radius)
    {
        double at = SurfaceRadius(d);
        bool rough = VoxelGround?.Invoke(d) is not null;
        // En agua, sobre una pieza o en suelo sin tocar manda la altura de siempre.
        if (!rough || _raised(d) is not null || IsWater(d)) return (at, false);
        return (Worldloom.Features.Digging.Domain.DugFooting.Stand(SurfaceRadius, d, feet, radius), true);
    }

    // El fondo bajo un lago de cueva: lo picado cerca del viajero; más lejos el
    // suelo de voxels es el de afuera, muy por encima, y vale el lecho.
    double _caveFloor(Vector3 d, (double Level, double Bed) lake) =>
        VoxelGround?.Invoke(d) is { } v && v < lake.Level + 2 ? v : lake.Bed;

    public double _ground(Vector3 d)
    {
        if (CaveLake?.Invoke(d) is { } cave) return System.Math.Max(cave.Level, _caveFloor(d, cave));
        double g = _natural(d);
        double? w = (LiquidSurface is { } t6_ ? t6_(d) : default(double?));
        return ((w is not null) && w.Value > g) ? w.Value : g;
    }

    public double _elevation(Vector3 d)
    {
        double x = d.X;
        double y = d.Y;
        double z = d.Z;
        long h = ((D.ToInt((x * 0x1fffffffL)) * 73856093) ^ (D.ToInt((y * 0x1fffffffL)) * 19349663)) ^ (D.ToInt((z * 0x1fffffffL)) * 83492791);
        long o = ((h ^ (D.Shr(h, 15))) & (_slots - 1)) * 4;
        double[] t = _slotAt;
        if ((t[o] == x) && (t[o + 1] == y) && (t[o + 2] == z))
        {
            return t[o + 3];
        }
        double e = Sampler.Elevation(x, y, z);
        t[o] = x;
        t[o + 1] = y;
        t[o + 2] = z;
        return t[o + 3] = e;
    }

    public double _natural(Vector3 d, double? t = default)
    {
        double? v = (VoxelGround is { } t7_ ? t7_(d) : default(double?));
        double e = _elevation(d);
        double r = Sampler.Config.Radius;
        // El fondo: lo picado o puesto, o el terreno natural.
        double floor = v ?? (r + e * Sampler.Config.MaxElevation);
        // Lago de montaña (`worldgen.md` §13.3): el agua está a su nivel sobre
        // cualquier fondo más bajo, también uno picado. Antes lo picado iba
        // primero: cerca de un túnel o de un hoyo junto a la orilla el agua
        // desaparecía y lo que nadaba se caía al fondo y volvía a subir.
        double? lake = Sampler.LakeLevel(d.X, d.Y, d.Z);
        if ((lake is not null) && floor < r + lake.Value)
        {
            return ((UnderBed is { } t8_ ? t8_(d) : default(bool?)) ?? false) ? floor : r + lake.Value;
        }
        if (e > 0L || floor > r)
        {
            return floor;
        }
        // Lo que toca el agua la hace ondular (`water.md` §11): lo que flota
        // se mece al pasar el anillo.
        double ripple = ((t is not null) || Waves.Ripples.Active.IsEmpty) ? 0.0 : Waves.Ripples.Height(d * r, Time);
        double swell = Sampler.Swell(d.X, d.Y, d.Z);
        if (swell <= 0L)
        {
            return r + ripple;
        }
        // Sobre lo bajo se apaga con la hondura (`water.md` §17).
        double depth = (-e) * Sampler.Config.MaxElevation;
        double h = Waves.Surface(d * r, t ?? Time, calm: swell * SeaWaves.Shore(depth), open: SeaWaves.OpenAt(depth));
        return r + System.Math.Min(h, SeaWaves.ShoreCap(depth)) + ripple;
    }

    public double FloorRadius(Vector3 d)
    {
        if (CaveLake?.Invoke(d) is { } cave) return _caveFloor(d, cave);
        return (VoxelGround is { } t9_ ? t9_(d) : default(double?)) ?? (Sampler.Config.Radius + _elevation(d) * Sampler.Config.MaxElevation);
    }

    /// <summary>
    /// El suelo para quien tiene los pies a [feet] ([voxelGroundFor]);
    /// NaN si su sección aún no tiene malla.
    /// </summary>
    public double FloorRadiusFor(Vector3 d, double feet)
    {
        return (VoxelGroundFor is { } t10_ ? t10_(d, feet) : default(double?)) ?? (Sampler.Config.Radius + _elevation(d) * Sampler.Config.MaxElevation);
    }

    /// <summary>[FloorRadiusFor] para un animal de radio [radius]: no se mete donde no cabe.</summary>
    public double FloorRadiusFor(Vector3 d, double feet, double radius)
    {
        double at = FloorRadiusFor(d, feet);
        if (double.IsNaN(at) || (VoxelGroundFor?.Invoke(d, feet) is null)) return at;
        return Worldloom.Features.Digging.Domain.DugFooting.StandQuick(q => FloorRadiusFor(q, feet), d, feet, radius, at);
    }

    public bool IsWater(Vector3 d)
    {
        if (_raised(d) is var s11_ && s11_ is { } t12_ && t12_ is var top && (top > _ground(d) || ((DryDeck is { } t13_ ? t13_(d) : default(bool?)) ?? false)))
        {
            return false;
        }
        if (CaveLake?.Invoke(d) is { } cave) return _caveFloor(d, cave) < cave.Level;
        if ((LiquidSurface is { } t14_ ? t14_(d) : default(double?)) is not null)
        {
            return true;
        }
        double e = _elevation(d);
        double r = Sampler.Config.Radius;
        double? v = (VoxelGround is { } t15_ ? t15_(d) : default(double?));
        double floor = v ?? (r + e * Sampler.Config.MaxElevation);
        // Lo mismo que [_natural]: agua donde su nivel queda sobre el fondo.
        double? lake = Sampler.LakeLevel(d.X, d.Y, d.Z);
        if ((lake is not null) && floor < r + lake.Value)
        {
            return !((UnderBed is { } t16_ ? t16_(d) : default(bool?)) ?? false);
        }
        return e <= 0L && floor <= r;
    }

    public double Updraft(Vector3 position)
    {
        return Thermals.Lift(position);
    }

    public Vector3 ObstaclePush(Vector3 position, double radius)
    {
        var total = Obstacles.Push(position, radius);
        foreach (var extra in DartList<Vector3>.Of(new Vector3[]
        {
            (VoxelPush is { } t17_ ? t17_(position, radius) : default(Vector3)),
            (MovablePush is { } t18_ ? t18_(position, radius) : default(Vector3)),
        }))
        {
            if (extra is null)
            {
                continue;
            }
            total = (total is null) ? extra : total + extra;
        }
        return total;
    }
}
