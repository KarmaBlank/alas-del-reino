#nullable disable
namespace Worldloom.Features.Planet.Domain;

/// <summary>
/// Dónde van las montañas grandes (`worldgen.md` §22.2): de 2 a 4 por mundo, tierra
/// adentro; la primera, lo más cerca posible de donde se empieza. Se eligen antes que
/// los puntos de interés, que se acomodan alrededor. Todo sale de la semilla: en coop
/// cada uno las pone en el mismo sitio.
/// </summary>
public static class MassifPlace
{
    /// <summary>Lo más cerca que están dos montañas grandes.</summary>
    const double Apart = 5500;

    public static PlanetConfig Put(PlanetConfig config)
    {
        if (config.Terrain < 2 || config.Massifs is not null) return config;
        var s = new TerrainSampler(config); double radius = config.Radius;
        var from = TerrainSampler.StartDirection;
        Vector3 At(Vector3 c, double away, double way)
        {
            var a = c.Cross(Vector3.Create(0.0, 1.0, 0.0)).Normalized(); var b = c.Cross(a);
            double t = away / radius;
            return (c * System.Math.Cos(t) + (a * System.Math.Cos(way) + b * System.Math.Sin(way)) * System.Math.Sin(t)).Normalized();
        }
        // Cuánto de su sitio es tierra, de 0 a 19.
        int Land(Vector3 c)
        {
            int land = 0;
            for (int k = 0; k < 19; k++)
            {
                var d = k == 0 ? c : At(c, k <= 6 ? 550 : 1150, k * System.Math.PI / (k <= 6 ? 3 : 6));
                if (s.GroundHeight(d.X, d.Y, d.Z) > 0.5) land++;
                else if (k - land > 4) break;
            }
            return land;
        }
        var all = new List<Massif>();
        void Add(Vector3 c) => all.Add(new Massif(config.Seed * 31 + all.Count, radius, c.X, c.Y, c.Z, Side(s, config.Seed * 31 + all.Count, c), broken: config.Terrain >= 4));
        Vector3 best = null; double most = double.NegativeInfinity;
        // Desde el terreno 3, a la vista del inicio (§22.7).
        bool close = config.Terrain >= 3; double first = close ? 1150 : 2400, far = close ? 1.6 : 0.25;
        for (double away = first; away < 12000; away += close ? 150 : 350)
        {
            // Más lejos que esto ya no le gana a la mejor.
            if (most > 17000 - away * far) break;
            int around = (int)(away / 110);
            for (int i = 0; i < around; i++)
            {
                var c = At(from, away, i * 2 * System.Math.PI / around);
                double score = System.Math.Min(Land(c), 17) * 1000 - away * far;
                if (score > most) (most, best) = (score, c);
            }
        }
        if (best is not null && most > 9000) Add(best);
        // Las demás, repartidas por el planeta.
        var rng = new DartRandom(config.Seed * 613 + 11);
        int want = 2 + (int)rng.NextInt(3L);
        for (int tries = 0; tries < 900 && all.Count < want; tries++)
        {
            double y = rng.NextDouble() * 1.7 - 0.85, a = rng.NextDouble() * 2 * System.Math.PI, r = System.Math.Sqrt(1 - y * y);
            var c = Vector3.Create(r * System.Math.Cos(a), y, r * System.Math.Sin(a));
            if (c.Dot(from) > System.Math.Cos(2400 / radius)) continue;
            bool near = false;
            foreach (var m in all) near |= c.X * m.X + c.Y * m.Y + c.Z * m.Z > System.Math.Cos(Apart / radius);
            if (!near && Land(c) >= 17) Add(c);
        }
        return config.WithMassifs(all.ToArray());
    }

    /// <summary>Las columnas, hacia el lado más bajo y seco: en un valle se ven enteras.</summary>
    static double Side(TerrainSampler s, long seed, Vector3 c)
    {
        var plain = new Massif(seed, s.Config.Radius, c.X, c.Y, c.Z);
        double low = double.MaxValue, side = 0;
        for (int i = 0; i < 36; i++)
        {
            double way = i * System.Math.PI / 18, sum = 0;
            foreach (var (away, turn) in new[] { (900.0, 0.0), (1045.0, 0.0), (1045.0, 0.16), (1045.0, -0.16), (1200.0, 0.0), (1350.0, 0.0), (1550.0, 0.0) })
            {
                var d = plain.Direction(System.Math.Cos(way + turn) * away, System.Math.Sin(way + turn) * away);
                double h = s.GroundHeight(d.X, d.Y, d.Z);
                sum += h < 1 ? 25 : h;
            }
            if (sum < low) (low, side) = (sum, way);
        }
        return side;
    }
}
