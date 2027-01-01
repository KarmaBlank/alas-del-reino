#nullable disable
using Worldloom.Features.Weather.Domain;
namespace Worldloom.Features.Sky.Domain;

/// <summary>
/// Las nubes pintadas (`clouds.md` §16) para saber si algo está adentro: la
/// misma cuenta que `Heap` en `clouds_raymarch.frag`. Si cambias una, cambia
/// la otra.
/// </summary>
public static class PaintedClouds
{
    /// <summary>Tamaño de los bollos grandes de cada capa (u).</summary>
    public const double LowSize = 66, HighSize = 104;
    /// <summary>Lo alto del domo de la capa alta: torres, no losas.</summary>
    public const double HighThickness = HighClouds.Thickness * 2;
    /// <summary>Tope de la cáscara de la capa alta (sobre el mar).</summary>
    public const double HighTop = HighClouds.Top + 70;

    /// <summary>Cuánto manda la forma pintada donde el aire está así de cargado: la tormenta sigue siendo la de §15.</summary>
    public static double Share(double charge) => 1 - Smooth(0.35, 0.6, charge);

    /// <summary>Densidad de la capa baja en [p] al tiempo [time], con el aire así de cargado: 0 limpio, 1 espesa.</summary>
    public static double Low(CloudField f, Vector3 p, double time, double charge = 0)
    {
        var t = (p.Length - f.InnerRadius) / (f.Top - f.Bottom);
        if (t is <= 0 or >= 1) return 0;
        var q = p + CloudField.Wind * time + f.SeedOffset;
        var c = f.Patch(q);
        return c <= 0.01 ? 0 : Wisps(q, Heap(q, p.Normalized(), c, t, LowSize, f.SeaRadius, charge));
    }

    /// <summary>Densidad de la capa alta.</summary>
    public static double High(HighClouds f, Vector3 p, double time, double charge = 0)
    {
        var h = p.Length - f.SeaRadius;
        if (f.Coverage <= 0 || h <= HighClouds.Bottom || h >= HighTop) return 0;
        var q = p + CloudField.Wind * (time * HighClouds.WindScale) + f._offset;
        var c = f.Patch(q);
        if (c <= 0.01) return 0;
        var t = HighClouds.HeightIn(q, h) * HighClouds.Thickness / HighThickness;
        if (t is <= 0 or >= 1) return 0;
        var body = System.Math.Min(Heap(q, p.Normalized(), c, t, HighSize, f.SeaRadius, charge), Smooth(0, 0.85, c));
        if (body <= 0) return 0;
        var strands = Crest(q / 34.0, 3.1) * 0.6 + Crest(q / 13.0, 8.7) * 0.4;
        body = System.Math.Clamp(body - strands * 0.6 * (1 - body), 0, 1);
        return body * body * (0.3 + 0.5 * body);
    }

    static double Heap(Vector3 q, Vector3 up, double c, double t, double size, double sea, double charge)
    {
        if (t < 0.02) return 0;
        var peak = System.Math.Sqrt(System.Math.Clamp(Puff((q - up * (q.Dot(up) - sea)) / (size * 1.9)) * 1.35, 0, 1));
        var open = Smooth(0.08, 0.3, charge);
        c += (peak - 0.6 - 0.26 * open) * (0.6 + 1.3 * open) * Smooth(0, 0.3, c);
        var body = Smooth(0.02, 0.55, c) * (0.15 + 0.85 * Smooth(0.34, 0.74, peak));
        var depth = body * (0.2 + 0.72 * peak) - t;
        if (depth < -0.5) return 0;
        var s = q / (size * 0.8);
        q += (Vector3.Create(Noise(s), Noise(s + Vector3.Create(9.3, 4.1, 17.7)), Noise(s + Vector3.Create(21.9, 13.3, 6.7))) - Vector3.All(0.5)) * (size * 0.22);
        var big = Puff(q / size);
        var rise = Smooth(0.05, 0.5, t);
        var grow = 0.35 + 0.65 * rise;
        depth += (big - 0.4) * 0.6 * grow;
        var puffs = System.Math.Clamp(0.3 * peak + 0.6 * big + 0.24, 0, 1);
        if (depth < -0.31) return 0;
        if (depth < 0.45)
        {
            var mid = Puff(q / (size * 0.46) + Vector3.All(5.1));
            puffs = System.Math.Clamp(puffs + 0.6 * mid - 0.24, 0, 1);
            depth += (mid - 0.4) * 0.52 * rise * grow;
            if (System.Math.Abs(depth) < 0.2) depth += (Puff(q / (size * 0.17) + Vector3.All(9.4)) - 0.4) * 0.045 * rise * grow;
        }
        var bottom = (t - 0.07) * 1.4 + (puffs - 0.62) * 0.9 + (body - 1) * 0.25;
        return System.Math.Clamp(System.Math.Min(depth * 5, bottom * 2), 0, 1) * Smooth(0, 0.4, c) * Smooth(1, 0.94, t);
    }

    static double Wisps(Vector3 q, double d) => d is <= 0 or >= 0.98 ? d
        : System.Math.Clamp(d - (Crest(q / 13.0, 3.1) * 0.65 + Crest(q / 5.0, 8.7) * 0.35) * 0.65 * (1 - d), 0, 1);

    static double Crest(Vector3 p, double shift) => System.Math.Abs(Noise(p + Vector3.All(shift)) * 2 - 1);
    static double Puff(Vector3 p) => CloudPuffs.Read(p.X / CloudPuffs.Cells, p.Y / CloudPuffs.Cells, p.Z / CloudPuffs.Cells, 0);
    static double Noise(Vector3 p) => CloudPuffs.Read(p.X / CloudPuffs.Waves, p.Y / CloudPuffs.Waves, p.Z / CloudPuffs.Waves, 1);
    static double Smooth(double a, double b, double x) => CloudField._smoothstep(a, b, x);
}
