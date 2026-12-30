// Traducido de features/weather/data/planet_weather_region.dart.
#nullable disable
namespace Worldloom.Features.Weather.Data;


/// <summary>
/// El planeta visto por el clima (`clima.md` §2): humedad y temperatura
/// de los ruidos climáticos del generador. El mar abierto es húmedo; los
/// desiertos, secos. Se guarda por zonas de [_grid] u: los ruidos del
/// clima son enormes y así no se recalculan en cada medida.
/// </summary>
public partial class PlanetWeatherRegion : WeatherRegion
{
    public const double _grid = 400.0;
    public readonly TerrainSampler Sampler;
    public readonly DartMap<long, (double Humidity, double Temperature)> _cache = new DartMap<long, (double Humidity, double Temperature)>();

    public PlanetWeatherRegion(TerrainSampler sampler)
    {
        this.Sampler = sampler;
    }

    public (double Humidity, double Temperature) ClimateAt(Vector3 p)
    {
        long gx = D.Round((p.X / _grid));
        long gy = D.Round((p.Y / _grid));
        long gz = D.Round((p.Z / _grid));
        long key = ((gx * 73856093) ^ (gy * 19349663)) ^ (gz * 83492791);
        (double Humidity, double Temperature)? hit = _cache.Get(key);
        if (hit is not null)
        {
            return hit.Value;
        }
        if (_cache.Length > 2048)
        {
            _cache.Clear();
        }
        var d = Vector3.Create(gx * _grid, gy * _grid, gz * _grid);
        if (d.Length2 < 1L)
        {
            d.SetValues(0.0, 1.0, 0.0);
        }
        d.Normalize();
        var c = Sampler.Climate(d.X, d.Y, d.Z);
        // Continentalidad baja: mar abierto (húmedo, de ahí salen las
        // tormentas). En tierra, la humedad del generador (−1..1 → 0..1).
        double sea = _smooth(-0.05, -0.3, c.Continentalness);
        double land = ((D.Clamp((double)c.Humidity, -1.0, 1.0) + 1L) * 0.5);
        (double Humidity, double Temperature) @out = (Humidity: land + (0.85 - land) * sea, Temperature: D.Clamp((double)c.Temperature, -1.0, 1.0));
        return _cache[key] = @out;
    }

    public static double _smooth(double e0, double e1, double x)
    {
        double t = D.Clamp((double)((x - e0) / (e1 - e0)), 0.0, 1.0);
        return t * t * (3L - 2L * t);
    }
}
