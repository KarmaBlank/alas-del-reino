#nullable disable
namespace Worldloom.Features.Digging.Data;

/// <summary>
/// Dónde empieza un mundo (`worldgen.md` §22.7): en suelo llano, delante de la boca de una
/// cueva y, si se puede, con la montaña grande detrás. El mundo se muestra solo: nadie
/// tiene que decirle al jugador que hay cuevas. Sale de la semilla, igual para todos.
/// </summary>
public static class StartPlace
{
    public const double Search = 900, MinArea = 7;

    /// <summary>Una boca: dónde está, cuánto mide (u²), hacia dónde baja el suelo y qué tan empinado es.</summary>
    public readonly record struct Mouth(Vector3 At, double Area, Vector3 Down, double Steep);

    public static PlanetConfig Put(PlanetConfig config) => config.Terrain < 3 || config.Start is not null ? config : config.WithStart(Find(config));

    static (Vector3 A, Vector3 B) Axes(Vector3 c)
    {
        var a = c.Cross(System.Math.Abs(c.Y) < 0.9 ? Vector3.Create(0.0, 1.0, 0.0) : Vector3.Create(1.0, 0.0, 0.0)).Normalized();
        return (a, c.Cross(a));
    }

    /// <summary>Las bocas a menos de [range] u de [from].</summary>
    public static List<Mouth> Mouths(PlanetConfig config, Vector3 from, double range)
    {
        var surface = CaveV3SwitchLib.CaveSurfaceOf(config);
        var f = surface.Field;
        double sea = config.Radius, cell = CaveField.EntranceCell;
        var found = new List<Mouth>();
        var c = from * sea;
        long I(double v) => (long)System.Math.Floor(v / cell);
        for (long i = I(c.X - range); i <= I(c.X + range); i++)
            for (long j = I(c.Y - range); j <= I(c.Y + range); j++)
                for (long k = I(c.Z - range); k <= I(c.Z + range); k++)
                {
                    if (f.EntranceSite(i, j, k) is not { } site || site.DistanceTo(c) > range) continue;
                    var d = site.Normalized();
                    if (surface.Ground(d) <= sea + 1) continue;
                    var (a, b) = Axes(d);
                    double area = 0, mu = 0, mv = 0;
                    for (int u = -12; u <= 12; u++)
                        for (int v = -12; v <= 12; v++)
                        {
                            var p = (d + (a * (double)u + b * (double)v) * (1 / sea)).Normalized();
                            double h = surface.Ground(p);
                            if (h <= sea || !surface.OpenAt(p.X * h, p.Y * h, p.Z * h, h)) continue;
                            area++; mu += u; mv += v;
                        }
                    if (area < MinArea) continue;
                    var at = (d + (a * (mu / area) + b * (mv / area)) * (1 / sea)).Normalized();
                    double G(double u, double v) => surface.Ground((at + (a * u + b * v) * (1 / sea)).Normalized());
                    double gu = (G(10, 0) - G(-10, 0)) / 20, gv = (G(0, 10) - G(0, -10)) / 20, steep = System.Math.Sqrt(gu * gu + gv * gv);
                    var down = steep < 1e-6 ? a : (a * -gu + b * -gv).Normalized();
                    found.Add(new Mouth(at, area, down, steep));
                }
        return found;
    }

    static (Vector3 At, Vector3 Look)? Find(PlanetConfig config)
    {
        var s = new TerrainSampler(config);
        double sea = config.Radius;
        var from = TerrainSampler.StartDirection;
        double H(Vector3 d) => s.GroundHeight(d.X, d.Y, d.Z);
        // Si desde [a] (a la altura de los ojos) se ve [b] a [top] u de alto.
        bool Sees(Vector3 a, Vector3 b, double top, int steps, double grass = -0.3, double until = 1)
        {
            double e = H(a) + 0.5, across = (b - a).Length * sea;
            for (int i = 1; i < steps * until; i++)
            {
                double t = i / (double)steps, bend = across * across * t * (1 - t) / (2 * sea);
                if (H((a + (b - a) * t).Normalized()) + bend + (t * across > 3 ? grass : -0.3) > e + (top - e) * t) return false;
            }
            return true;
        }
        bool Dry(Vector3 d)
        {
            double h = H(d);
            return h > 1.5 && h < 60 && !(s.LakeLevel(d.X, d.Y, d.Z) is { } lake && h < lake + 0.5);
        }
        (Vector3 At, double Top)? peak = null;
        double near = double.MaxValue;
        foreach (var m in config.Massifs ?? [])
        {
            var d = Vector3.Create(m.X, m.Y, m.Z);
            double away = System.Math.Acos(System.Math.Clamp(d.Dot(from), -1, 1)) * sea;
            if (away < near) (near, peak) = (away, (d, H(d)));
        }
        if (near > 4500) peak = null;
        // En un bosque cerrado los árboles tapan todo lo que está lejos.
        bool Open(Vector3 d)
        {
            var b = s.Sample(d.X, d.Y, d.Z).Biome;
            return b != Biome.Forest && b != Biome.ColdForest;
        }
        (Vector3 At, Vector3 Look)? best = null;
        double most = double.NegativeInfinity;
        foreach (var m in Mouths(config, from, Search))
        {
            if (s.Plates.ContinentAt(m.At.X, m.At.Y, m.At.Z).Id != s.Plates.StartId) continue;
            var (a, b) = Axes(m.At);
            double mouthTop = H(m.At) + 1;
            foreach (double away in new[] { 20.0, 28.0, 36.0 })
                for (int w = 0; w < 24; w++)
                {
                    double way = w * System.Math.PI / 12;
                    var side = a * System.Math.Cos(way) + b * System.Math.Sin(way);
                    var p = (m.At + side * (away / sea)).Normalized();
                    if (!Dry(p)) continue;
                    var (pa, pb) = Axes(p);
                    double h = H(p), rough = 0;
                    for (int i = 0; i < 8; i++)
                    {
                        double q = i * System.Math.PI / 4;
                        rough = System.Math.Max(rough, System.Math.Abs(H((p + (pa * System.Math.Cos(q) + pb * System.Math.Sin(q)) * (4 / sea)).Normalized()) - h));
                    }
                    if (rough > 1.6) continue;
                    var to = m.At - p;
                    to = (to - p * to.Dot(p)).Normalized();
                    // La boca se abre ladera abajo: ahí hay que pararse.
                    double face = side.Dot(m.Down) * System.Math.Min(m.Steep / 0.35, 1);
                    double score = System.Math.Min(m.Area, 30) + 45 * face - m.At.DistanceTo(from) * sea / Search * 12 - rough * 4;
                    var look = to;
                    if (peak is { } top)
                    {
                        // No se empieza en la falda: desde ahí no se ve entera.
                        if (p.DistanceTo(top.At) * sea < 850) score -= 60;
                        var far = top.At - p;
                        far = (far - p * far.Dot(p)).Normalized();
                        if (far.Dot(to) > 0.72 && Sees(p, top.At, top.Top, 160))
                        {
                            // Que mande en el paisaje: lo alta que se ve desde ahí.
                            double tall = (top.Top - h) / (p.DistanceTo(top.At) * sea);
                            score += 30 + 160 * System.Math.Min(tall, 0.4);
                            // Y no solo la punta: media montaña a la vista.
                            if (Sees(p, top.At, top.Top * 0.5, 160, until: 0.6)) score += 60;
                            foreach (double u in new[] { 0.0, 50, 110 }) if (Open((p + far * (u / sea)).Normalized())) score += 25;
                            look = (to * 0.4 + far * 0.6).Normalized();
                        }
                    }
                    // Que el pasto no la tape.
                    if (Sees(p, m.At, mouthTop, 28, 0.4)) score += 35;
                    if (score <= most || !Sees(p, m.At, mouthTop, 14)) continue;
                    (most, best) = (score, (p, look));
                }
        }
        return best;
    }
}
