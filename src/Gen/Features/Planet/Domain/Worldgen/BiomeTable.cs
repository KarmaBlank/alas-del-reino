// Traducido de features/planet/domain/worldgen/biome_table.dart.
#nullable disable
namespace Worldloom.Features.Planet.Domain.Worldgen;


/// <summary>Un bioma de tierra y el "clima" donde se da mejor.</summary>
public partial class BiomePoint
{
    public readonly global::Worldloom.Features.Planet.Domain.Biome Biome;
    public readonly LinearColor Color;
    /// <summary>Temperatura ya corregida por altura, en [-1, 1].</summary>
    public readonly double Temperature;
    /// <summary>Humedad en [-1, 1].</summary>
    public readonly double Humidity;
    /// <summary>Altura sobre el mar, en unidades del mundo.</summary>
    public readonly double Altitude;

    public BiomePoint(global::Worldloom.Features.Planet.Domain.Biome biome, LinearColor color, double temperature, double humidity, double altitude)
    {
        this.Biome = biome;
        this.Color = color;
        this.Temperature = temperature;
        this.Humidity = humidity;
        this.Altitude = altitude;
    }
}

/// <summary>
/// Resultado de elegir bioma: el más cercano y el color mezclado de los
/// vecinos (así no hay bordes duros entre biomas).
/// </summary>
public partial class BiomeBlend
{
    public readonly global::Worldloom.Features.Planet.Domain.Biome Biome;
    public readonly LinearColor Color;

    public BiomeBlend(global::Worldloom.Features.Planet.Domain.Biome biome, LinearColor color)
    {
        this.Biome = biome;
        this.Color = color;
    }
}

/// <summary>
/// La tabla de biomas de tierra (`worldgen.md` §2 y §5). Se elige por
/// cercanía en (temperatura, humedad, altura), como el generador
/// multi-ruido, pero con biomas y números propios.
/// </summary>
public static partial class BiomeTable
{
    public static readonly DartList<BiomePoint> Land = DartList<BiomePoint>.Unmodifiable(new BiomePoint[]
    {
        new BiomePoint(Biome.Meadow, BiomePalette.Meadow, temperature: 0.1, humidity: 0.0, altitude: 2.0),
        new BiomePoint(Biome.Meadow, BiomePalette.LushMeadow, temperature: 0.05, humidity: 0.32, altitude: 2.0),
        new BiomePoint(Biome.DryGrass, BiomePalette.DryGrass, temperature: 0.45, humidity: -0.35, altitude: 2.0),
        new BiomePoint(Biome.Plateau, BiomePalette.Plateau, temperature: 0.4, humidity: -0.5, altitude: 25.0),
        new BiomePoint(Biome.Forest, BiomePalette.Forest, temperature: 0.15, humidity: 0.55, altitude: 4.0),
        new BiomePoint(Biome.Swamp, BiomePalette.Swamp, temperature: 0.35, humidity: 0.75, altitude: 0.0),
        new BiomePoint(Biome.ColdForest, BiomePalette.ColdForest, temperature: -0.4, humidity: 0.35, altitude: 10.0),
        new BiomePoint(Biome.Tundra, BiomePalette.Tundra, temperature: -0.5, humidity: -0.3, altitude: 8.0),
        new BiomePoint(Biome.Hills, BiomePalette.Hills, temperature: 0.05, humidity: 0.0, altitude: 25.0),
        new BiomePoint(Biome.Rock, BiomePalette.Rock, temperature: -0.1, humidity: 0.0, altitude: 70.0),
        new BiomePoint(Biome.Snow, BiomePalette.Snow, temperature: -0.95, humidity: 0.0, altitude: 85.0),
    });
    /// <summary>
    /// Cuántas unidades de altura equivalen a un paso de temperatura o
    /// humedad (más chico: la altura pesa más).
    /// </summary>
    public const double _altitudeScale = 35.0;
    /// <summary>Qué tan suave es el paso de un bioma a otro (más grande, más mezcla).</summary>
    public const double _softness = 0.13;
    [System.ThreadStatic] static double[] _d2Own; [System.ThreadStatic] static bool _d2Has;
    public static double[] _d2
    {
        get { if (!_d2Has) { _d2Own = new double[Land.Length]; _d2Has = true; } return _d2Own; }
        set { _d2Own = value; _d2Has = true; }
    }

    public static BiomeBlend Pick(double temperature, double humidity, double altitude)
    {
        double[] d2 = _d2;
        long nearest = 0;
        for (long i = 0; i < Land.Length; i++)
        {
            var p = Land[i];
            double dt = temperature - p.Temperature;
            double dh = humidity - p.Humidity;
            double da = (altitude - p.Altitude) / _altitudeScale;
            d2[i] = dt * dt + dh * dh + da * da;
            if (d2[i] < d2[nearest])
            {
                nearest = i;
            }
        }
        // Pesos relativos al más cercano: nunca se anulan todos.
        double r = 0.0;
        double g = 0.0;
        double b = 0.0;
        double total = 0.0;
        for (long i = 0; i < Land.Length; i++)
        {
            double w = System.Math.Exp((-(d2[i] - d2[nearest])) / (_softness * _softness));
            var c = Land[i].Color;
            r += c.R * w;
            g += c.G * w;
            b += c.B * w;
            total += w;
        }
        return new BiomeBlend(Land[nearest].Biome, new LinearColor(r / total, g / total, b / total));
    }
}
