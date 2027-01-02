#nullable disable
using M = System.Math;
namespace Worldloom.Features.Digging.Domain;

/// <summary>
/// Un tramo de barranco (`cuevas_v2.md` §4.2): una sola operación con sus dos
/// paredes, en vez de esferas apiladas. La pared es de roca en capas: cada
/// estrato sale o se mete lo suyo, con el canto a la vista; los bloques lo
/// quiebran a lo largo y el labio de arriba va gastado. Todo el relieve sale
/// del lugar del mundo y no del tramo, así dos seguidos empalman sin costura.
/// Va en los números de una [DigOp] `carve`: se manda y se compara igual.
/// </summary>
public sealed class Gully
{
    /// <summary>Medio largo, medio ancho de arriba y alturas (sobre el centro) del piso y del suelo en cada punta; repisa (de qué lado y a qué altura) y pendiente del suelo de costado.</summary>
    public readonly record struct Shape(double Angle, double Half, double R0, double R1, double Floor0, double Floor1, double Top0, double Top1, double Side, double Ledge, double Slope);

    /// <summary>Desde esta «fuerza» la operación es un tramo de barranco.</summary>
    public const double Mark = 1L << 46;
    const double Small = 0.08, High = 41, Wide = 0.02;
    /// <summary>Lo ancho del fondo, por lo ancho de arriba; lo que sobresalen los bloques, y lo que se abre el labio (u).</summary>
    const double Bottom = 0.4, Blocks = 1.5, Chips = 0.35, Lip = 1.1, LipDeep = 1.7;

    readonly double _x, _y, _z, _len, _hx, _hy, _hz, _sx, _sy, _sz;
    public readonly Shape S;
    /// <summary>Lo que ocupa hacia arriba y hacia abajo del centro (u).</summary>
    public readonly double Tall;

    Gully(DigOp o)
    {
        long a = (long)(o.Amount - Mark), p = (long)o.Plane - 1;
        double take(ref long v, int bits) { long r = v & ((1L << bits) - 1); v >>= bits; return r; }
        S = new(take(ref p, 12) * M.Tau / 4096, take(ref p, 8) * 0.05, take(ref p, 10) * Wide, take(ref p, 10) * Wide,
            take(ref a, 10) * Small - High, take(ref a, 10) * Small - High, take(ref a, 10) * Small - High, take(ref a, 10) * Small - High,
            take(ref p, 1) * 2 - 1, take(ref p, 7) / 128, (take(ref a, 6) - 32) / 16);
        Tall = M.Max(M.Max(M.Abs(S.Floor0), M.Abs(S.Floor1)), M.Max(S.Top0, S.Top1) + M.Max(S.R0, S.R1)) + 1;
        var c = o.Center; var up = c.Normalized(); var (e, n) = DigCaves._axes(up);
        var h = e * M.Cos(S.Angle) + n * M.Sin(S.Angle); var s = up.Cross(h);
        (_x, _y, _z, _len) = (up.X, up.Y, up.Z, c.Length);
        (_hx, _hy, _hz, _sx, _sy, _sz) = (h.X, h.Y, h.Z, s.X, s.Y, s.Z);
    }

    public static bool Is(DigOp o) => o.Amount >= Mark && o.Amount < Crag.Mark;
    public static Gully Of(DigOp o) => new(o);

    /// <summary>La operación de un tramo centrado en [center] que corre hacia [along].</summary>
    public static DigOp Op(Vector3 center, Vector3 along, Shape s)
    {
        static long put(double v, double unit, int bits) => (long)M.Clamp(M.Round(v / unit), 0, (1 << bits) - 1);
        var (e, n) = DigCaves._axes(center.Normalized());
        double angle = (M.Atan2(along.Dot(n), along.Dot(e)) + M.Tau) % M.Tau;
        long p = 0, a = 0; int at = 0;
        void add(ref long v, long x, int bits) { v |= x << at; at += bits; }
        add(ref p, put(angle, M.Tau / 4096, 13) & 4095, 12); add(ref p, put(s.Half, 0.05, 8), 8);
        add(ref p, put(s.R0, Wide, 10), 10); add(ref p, put(s.R1, Wide, 10), 10);
        add(ref p, s.Side > 0 ? 1 : 0, 1); add(ref p, put(s.Ledge, 1 / 128.0, 7), 7);
        at = 0;
        foreach (var h in new[] { s.Floor0, s.Floor1, s.Top0, s.Top1 }) add(ref a, put(h + High, Small, 10), 10);
        add(ref a, put(s.Slope + 2, 1 / 16.0, 6), 6);
        double tall = M.Max(M.Max(M.Abs(s.Floor0), M.Abs(s.Floor1)), M.Max(s.Top0, s.Top1) + M.Max(s.R0, s.R1)) + 1, flat = s.Half + M.Max(s.R0, s.R1) + Lip + 1;
        return new DigOp(DigOpKind.Carve, center.X, center.Y, center.Z, M.Sqrt(tall * tall + flat * flat), Mark + a, material: DigMaterial.Air, plane: p + 1);
    }

    /// <summary>Distancia (aproximada, nunca de más) a la pared o al piso: &gt; 0 en la roca.</summary>
    public double Distance(double px, double py, double pz, double len)
    {
        double y = len - _len;
        double x = px * _hx + py * _hy + pz * _hz, s = px * _sx + py * _sy + pz * _sz;
        double over = M.Abs(x) - S.Half;
        double flat = over > 0 ? M.Sqrt(over * over + s * s) : M.Abs(s);
        double most = M.Max(S.R0, S.R1) + Lip + 0.5;
        if (flat - most > 1) return flat - most;
        double t = Unit(0.5 + x / (2 * S.Half));
        double r = S.R0 + (S.R1 - S.R0) * t, floor = S.Floor0 + (S.Floor1 - S.Floor0) * t, top = S.Top0 + (S.Top1 - S.Top0) * t;
        if (floor - y > 2) return floor - y - 1;
        double u = Unit((y - floor) / M.Max(1, top - floor));
        // Bajo la repisa, el tajo sigue corrido hacia el otro lado.
        double shift = S.Side * 0.42 * r * Unit((S.Ledge - u) / 0.05);
        double q = s + shift;
        flat = over > 0 ? M.Sqrt(over * over + q * q) : M.Abs(q);
        double rock = Rock(px, py, pz, len);
        // Abajo queda el paso: la roca sobresale menos.
        double w = r * (Bottom + (1 - Bottom) * M.Pow(u, 0.8)) - rock * M.Min(1, r / 4) * (0.35 + 0.65 * Unit(u * 4));
        // El labio, gastado: se abre de a poco hacia el suelo de afuera.
        double lip = Unit(1 - (top + S.Slope * s - y) / LipDeep);
        w += (Lip + 0.5 * rock) * lip * lip;
        // El piso sube hacia las paredes, con los pedazos que cayeron.
        double low = floor + 0.35 * M.Max(0, flat - 0.3 * r) + 0.3 * rock - y;
        return M.Max((flat - w) * 0.85, low * 0.9);
    }

    [System.ThreadStatic] static double _rx, _ry, _rz, _rv;
    /// <summary>Cuánto sobresale la pared en un punto del mundo (u): los estratos más los bloques.</summary>
    public static double Rock(double x, double y, double z, double len)
    {
        if (x == _rx && y == _ry && z == _rz) return _rv;
        // Los estratos, casi horizontales: ondulan con el terreno.
        double beds = (len + 0.9 * M.Sin(x * 0.045 + 1.3) + 0.9 * M.Sin(y * 0.05 + z * 0.037)) / 2.7;
        double f = M.Floor(beds), at = beds - f;
        double bed = Bed((long)f) + (Bed((long)f + 1) - Bed((long)f)) * Smooth(Unit((at - 0.86) / 0.14));
        double v = 1.5 * bed + Blocks * (RockShape.At(x, y, z, 0.42) - 0.3) + Chips * RockShape.At(x, y, z, 1.25);
        (_rx, _ry, _rz) = (x, y, z);
        return _rv = v;
    }

    static double Bed(long i)
    {
        ulong z = (ulong)i * 0x9E3779B97F4A7C15UL; z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL; z ^= z >> 27;
        return (z & 0xFFFF) / 65535.0;
    }
    static double Unit(double x) => x <= 0 ? 0 : x >= 1 ? 1 : x;
    static double Smooth(double x) => x * x * (3 - 2 * x);
}
