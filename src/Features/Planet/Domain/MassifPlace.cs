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
        // La cordillera (terreno 5) ocupa el lugar de la primera montaña: no hace falta buscarla.
        if (config.Terrain >= 5) first = double.PositiveInfinity;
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
        if (config.Terrain >= 5 && Chain(s, config, from) is { } chain) all.Add(chain);
        else if (best is not null && most > 9000) Add(best);
        if (config.Terrain >= 5) { Systems(s, config, all); return config.WithMassifs(all.ToArray()); }
        // Las demás, repartidas por el planeta.
        var rng = new DartRandom(config.Seed * 613 + 11);
        int want = 2 + (int)rng.NextInt(3L);
        for (int tries = 0; tries < 900 && all.Count < want; tries++)
        {
            double y = rng.NextDouble() * 1.7 - 0.85, a = rng.NextDouble() * 2 * System.Math.PI, r = System.Math.Sqrt(1 - y * y);
            var c = Vector3.Create(r * System.Math.Cos(a), y, r * System.Math.Sin(a));
            if (c.Dot(from) > System.Math.Cos(2400 / radius)) continue;
            bool near = false;
            foreach (var m in all) near |= m.Half > 0 ? m.Away(c.X, c.Y, c.Z) < 4500 : c.X * m.X + c.Y * m.Y + c.Z * m.Z > System.Math.Cos(Apart / radius);
            if (!near && Land(c) >= 17) Add(c);
        }
        return config.WithMassifs(all.ToArray());
    }

    /// <summary>
    /// La cordillera (`worldgen.md` §24): de costado al inicio, como un muro al fondo del
    /// valle. Se prueban rumbos, distancias y largos, y gana la que va más por tierra.
    /// </summary>
    static Massif Chain(TerrainSampler s, PlanetConfig config, Vector3 from)
    {
        double radius = config.Radius;
        var a = from.Cross(Vector3.Create(0.0, 1.0, 0.0)).Normalized(); var b = from.Cross(a);
        Massif best = null; double most = double.NegativeInfinity;
        foreach (double away in new[] { 1900.0, 2150, 2500, 3000 })
            for (int i = 0; i < 36; i++)
            {
                double way = i * System.Math.PI / 18, t = away / radius;
                var to = a * System.Math.Cos(way) + b * System.Math.Sin(way);
                var c = (from * System.Math.Cos(t) + to * System.Math.Sin(t)).Normalized();
                // Rumbo de la espina: atravesado a la vista, con algo de sesgo.
                double across = new Massif(1, radius, c.X, c.Y, c.Z, 0, half: 1).Angle(from) + System.Math.PI / 2;
                foreach (double turn in new[] { 0.0, 0.25, -0.25 })
                    foreach (double half in new[] { 3200.0, 2500 })
                    {
                        var m = new Massif(config.Seed * 31, radius, c.X, c.Y, c.Z, 0, half: half, along: across + turn);
                        int land = 0, all = 0;
                        for (double u = -half; u <= half; u += half / 6)
                            for (double v = -1000; v <= 1000; v += 500)
                            {
                                var d = m.Direction(u, v); all++;
                                if (s.GroundHeight(d.X, d.Y, d.Z) > 0.5) land++;
                            }
                        // Y el valle de enfrente, seco: desde ahí se mira.
                        int plain = 0;
                        for (int k = 1; k <= 6; k++)
                        {
                            var d = (from * (1 - k / 14.0) + c * (k / 14.0)).Normalized();
                            if (s.GroundHeight(d.X, d.Y, d.Z) > 0.5) plain++;
                        }
                        double score = land * 1000.0 / all + plain * 40 + half * 0.05 - (away - 1900) * 0.12 - System.Math.Abs(turn) * 40;
                        if (score > most) (most, best) = (score, m);
                    }
            }
        return best;
    }

    /// <summary>Hasta cuántos sistemas de cordilleras lleva un mundo.</summary>
    public const int MostSystems = 20;

    /// <summary>
    /// Los sistemas de cordilleras (§24), por todo el planeta: cada uno, una espina larga y
    /// hasta tres ramales que nacen de ella. De distinto tamaño, y siempre con un valle ancho
    /// hasta el siguiente.
    /// </summary>
    static void Systems(TerrainSampler s, PlanetConfig config, List<Massif> all)
    {
        double radius = config.Radius;
        var rng = new DartRandom(config.Seed * 7919 + 101);
        double Roll(double a, double b) => a + (b - a) * rng.NextDouble();
        // Qué parte de la espina y de sus lados es tierra.
        bool Dry(Massif m, double least)
        {
            int land = 0, seen = 0;
            for (int i = -5; i <= 5; i++) for (int j = -1; j <= 1; j++)
            {
                var d = m.Direction(i * m.Half / 5, j * 700 * m.Scale); seen++;
                if (s.GroundHeight(d.X, d.Y, d.Z) > 0.5) land++;
                else if (seen - land > 33 * (1 - least)) return false;
            }
            return true;
        }
        // Que entre esta y las ajenas quede un valle.
        bool Clear(Massif m, Massif parent)
        {
            foreach (var o in all)
            {
                if (o == parent) continue;
                for (int i = -4; i <= 4; i++)
                {
                    var d = m.Direction(i * m.Half / 4, 0);
                    if (o.Away(d.X, d.Y, d.Z) < (o.Foot + m.Foot) * 1.15) return false;
                }
            }
            return true;
        }
        long Next() => config.Seed * 31 + all.Count;
        void Branches(Massif main)
        {
            int want = 1 + (int)rng.NextInt(3L);
            for (int tries = 0, made = 0; tries < 24 && made < want; tries++)
            {
                double at = Roll(-0.8, 0.8) * main.Half, half = Roll(900, 2100), scale = main.Scale * Roll(0.55, 0.85);
                double way = Roll(0.7, 1.3) * (rng.NextDouble() < 0.5 ? 1 : -1) + (rng.NextDouble() < 0.5 ? System.Math.PI : 0);
                var root = main.Direction(at, 0);
                var c = main.Direction(at + System.Math.Cos(way) * (half + 250), System.Math.Sin(way) * (half + 250));
                double along = new Massif(1, radius, c.X, c.Y, c.Z, 0, half: 1).Angle(Vector3.Create(root.X, root.Y, root.Z));
                var m = new Massif(Next(), radius, c.X, c.Y, c.Z, 0, half: half, along: along, scale: scale);
                if (!Dry(m, 0.7) || !Clear(m, main) || !FarFromStart(m)) continue;
                all.Add(m); made++;
            }
        }
        // La del inicio ya tiene su valle: nada se le planta encima al jugador.
        bool FarFromStart(Massif m) => m.Away(TerrainSampler.StartDirection.X, TerrainSampler.StartDirection.Y, TerrainSampler.StartDirection.Z) > m.Foot + 900;
        if (all.Count > 0) Branches(all[0]);
        for (int tries = 0, made = 1; tries < 2600 && made < MostSystems; tries++)
        {
            double y = Roll(-0.93, 0.93), a = rng.NextDouble() * 2 * System.Math.PI, r = System.Math.Sqrt(1 - y * y);
            var c = Vector3.Create(r * System.Math.Cos(a), y, r * System.Math.Sin(a));
            // Las primeras, las más grandes; después entran las medianas en lo que queda.
            double big = made < 3 ? Roll(0.95, 1.15) : Roll(0.6, 1.0);
            var m = new Massif(Next(), radius, c.X, c.Y, c.Z, 0, half: Roll(1700, 3700), along: rng.NextDouble() * System.Math.PI, scale: big);
            if (!Dry(m, 0.82) || !FarFromStart(m) || !Clear(m, null)) continue;
            all.Add(m); made++; Branches(m);
        }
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
