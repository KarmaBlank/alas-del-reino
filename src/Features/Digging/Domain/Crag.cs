#nullable disable
using M = System.Math;
namespace Worldloom.Features.Digging.Domain;

/// <summary>
/// El peñasco de la boca de una cueva (`cuevas_v2.md` §15.11): una roca en capas
/// que asoma del suelo con la entrada abierta en la cara que da ladera abajo.
/// En terreno llano la boca era una zanja que de frente no se veía; así se la
/// reconoce de lejos sin marcarla. Va en los números de una [DigOp] `carve`,
/// como los barrancos ([Gully]).
/// </summary>
public sealed class Crag
{
    /// <summary>Hacia dónde entra, el suelo (sobre el centro) 7 u atrás, 7 u adelante y su caída de costado.</summary>
    public readonly record struct Shape(double Angle, double Back, double Ahead, double Slope);

    /// <summary>Desde esta «fuerza» la operación es un peñasco.</summary>
    public const double Mark = 1L << 48;
    /// <summary>Lo que alcanza (u), dónde queda su centro adentro de la boca, y lo más que se alza.</summary>
    public const double Reach = 7.8, Inside = 3.2, Tallest = 3.4;
    const double HalfLong = 5.2, HalfWide = 4.9, Arch = 1.5, ArchTall = 1.15, ArchAxis = 0.5, Small = 0.02;

    readonly double _x, _y, _z, _len, _hx, _hy, _hz, _sx, _sy, _sz;
    public readonly Shape S;

    Crag(DigOp o)
    {
        long a = (long)(o.Amount - Mark), p = (long)o.Plane - 1;
        long take(int bits) { long r = a & ((1L << bits) - 1); a >>= bits; return r; }
        S = new(p * M.Tau / 4096, (take(10) - 512) * Small, (take(10) - 512) * Small, (take(8) - 128) / 64.0);
        var c = o.Center; var up = c.Normalized(); var (e, n) = DigCaves._axes(up);
        var h = e * M.Cos(S.Angle) + n * M.Sin(S.Angle); var s = up.Cross(h);
        (_x, _y, _z, _len) = (up.X, up.Y, up.Z, c.Length);
        (_hx, _hy, _hz, _sx, _sy, _sz) = (h.X, h.Y, h.Z, s.X, s.Y, s.Z);
    }

    public static bool Is(DigOp o) => o.Amount >= Mark;
    public static Crag Of(DigOp o) => new(o);

    /// <summary>El de la cueva [g]. [ground]: el radio del suelo natural.</summary>
    public static DigOp Op(Grotto g, System.Func<Vector3, double> ground)
    {
        var mouth = g.Mouth; var along = g.Inward;
        double sea = mouth.Length;
        Vector3 at(double x, double y) => (mouth + along * x + mouth.Normalized().Cross(along) * y).Normalized();
        double G(double x, double y) => ground(at(Inside + x, y)) - sea;
        double mid = G(0, 0), back = mid + (G(-Inside, 0) - mid) * 7 / Inside, ahead = G(7, 0), slope = (G(0, 4) - G(0, -4)) / 8;
        var c = at(Inside, 0) * (sea + mid);
        var (e, n) = DigCaves._axes(c.Normalized());
        long angle = (long)M.Round((M.Atan2(along.Dot(n), along.Dot(e)) + M.Tau) % M.Tau / M.Tau * 4096) & 4095, a = 0; int shift = 0;
        void put(double v, int bits) { a |= (long)M.Clamp(M.Round(v), 0, (1 << bits) - 1) << shift; shift += bits; }
        put((back - mid) / Small + 512, 10); put((ahead - mid) / Small + 512, 10); put(slope * 64 + 128, 8);
        return new DigOp(DigOpKind.Carve, c.X, c.Y, c.Z, Reach, Mark + a, material: DigMaterial.Stone, plane: angle + 1);
    }

    static double Line(double x, double back, double mid, double ahead) => x < 0 ? mid + (back - mid) * -x / 7 : mid + (ahead - mid) * x / 7;

    /// <summary>La densidad [f] con la roca puesta y la entrada abierta.</summary>
    public double Apply(double f, double px, double py, double pz, double len)
    {
        var (x, y, h) = Local(px, py, pz, len);
        return M.Min(M.Max(f, Rock(f, x, y, h, px, py, pz, len)), -Hole(x, y, h, px, py, pz));
    }

    (double X, double Y, double H) Local(double px, double py, double pz, double len)
    {
        double k = _len / len;
        return ((px * _hx + py * _hy + pz * _hz) * k, (px * _sx + py * _sy + pz * _sz) * k, len - _len);
    }

    /// <summary>La roca (&gt; 0 adentro).</summary>
    double Rock(double f, double x, double y, double h, double px, double py, double pz, double len)
    {
        double u = M.Abs(x) / HalfLong, v = M.Abs(y) / HalfWide, flat = M.Pow(u * u * u + v * v * v, 1 / 3.0);
        if (flat > 1.5) return -2;
        // Sobre el pasto, la densidad dice a cuánto está el suelo de verdad: la roca lo sigue.
        double over = h - Line(x, S.Back, 0, S.Ahead) - S.Slope * y, under = f < 0 ? -f : M.Min(0, over);
        double rough = Gully.Rock(px, py, pz, len) - 0.9;
        // Más angosta arriba, y el lomo cae hacia atrás y a los costados.
        double side = (1 - flat) * HalfWide + 0.8 * rough + 0.9 * (RockShape.At(px, py, pz, 0.28) - 0.5) - 0.3 * M.Max(0, under);
        double back = M.Clamp((x + 1) / 6, 0, 1), crest = Tallest * (1 - 0.35 * back * back - 0.3 * v * v * v) - M.Max(0, 0.2 - 0.25 * rough) * M.Clamp(M.Abs(x + 3) / 3 + M.Abs(y) / 3, 0.2, 1);
        return M.Min(M.Min(side, (crest - under) * 0.9), over + 2.5);
    }

    /// <summary>El aire de la entrada (&gt; 0 adentro), que sigue el eje de la garganta.</summary>
    double Hole(double x, double y, double h, double px, double py, double pz)
    {
        double w = x + Inside, axis = ArchAxis - M.Max(0, w) * Grotto.Grade;
        double r = Arch + 0.35 * M.Clamp(-w / 2, 0, 1) + 0.3 * (RockShape.At(px, py, pz, 0.8) - 0.5);
        double dh = h - axis + _mouthUnder;
        // Hacia afuera el piso sigue la ladera: si no, quedaba un escalón en la puerta.
        double fall = w < 0 ? M.Max(0, -S.Back / 7) * -w : 0, room = ArchTall + 0.3 * M.Clamp(w, 0, 4.5) + 0.35 * M.Clamp(-w, 0, 4);
        // El techo baja menos que el piso: de frente se ve hondo y oscuro, no una pared.
        double tall = dh > 0 ? dh * Arch / room : M.Min(0, dh + fall) * Arch / ArchTall;
        return M.Min(r - M.Sqrt(y * y + tall * tall), dh + fall + 0.84);
    }

    /// <summary>La boca está a la altura del suelo en la entrada, no en el centro del peñasco.</summary>
    double _mouthUnder => -Line(-Inside, S.Back, 0, S.Ahead);

    /// <summary>Cuán adentro de la entrada está la pared (0 afuera, 1 al fondo): se oscurece hacia allá.</summary>
    public double Depth(double px, double py, double pz, double len)
    {
        var (x, y, h) = Local(px, py, pz, len);
        if (M.Abs(x) > Reach || Hole(x, y, h, px, py, pz) < -0.45) return 0;
        double t = M.Clamp((x + 5.2) / 3.4, 0, 1);
        return t * t * (3 - 2 * t);
    }

    /// <summary>Si (px, py, pz) toca la entrada: su piso y sus paredes.</summary>
    public bool Opened(double px, double py, double pz, double len)
    {
        var (x, y, h) = Local(px, py, pz, len);
        return Hole(x, y, h, px, py, pz) >= -0.1;
    }
}
