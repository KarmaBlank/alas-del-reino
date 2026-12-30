#nullable disable
namespace Worldloom.Features.Menu.Domain;

/// <summary>
/// El paseo de la cámara detrás del menú principal (`menu_principal.md` §2):
/// una vuelta cerrada, a altura suave, por el sitio de mejor vista cerca de
/// [from]. Misma semilla y mismo sitio, mismo paseo.
/// </summary>
public sealed class MenuStroll
{
    public const double Radius = 35.0;
    public const double Speed = 0.9;
    /// <summary>Sobre lo más alto que tiene cerca (u).</summary>
    public const double Height = 5.0;
    /// <summary>La hora en que empieza: luz de tarde.</summary>
    public const double Hour = 16.8;
    /// <summary>Sobre las copas y los techos (u).</summary>
    public const double Over = 2.0;
    const int Count = 96;
    const double Turn = 2 * System.Math.PI;
    /// <summary>Lo que tarda la vuelta (s).</summary>
    public const double Lap = Turn * Radius / Speed;

    readonly Vector3 _center, _east, _north;
    readonly double[] _height;
    readonly double _start;

    /// <summary>
    /// [ground]: el radio de la superficie (con agua) en una dirección. [tops]:
    /// el de la copa o el techo que la cámara podría tocar ahí (0: nada).
    /// </summary>
    public MenuStroll(Vector3 from, System.Func<Vector3, double> ground, System.Func<Vector3, bool> water, System.Func<Vector3, double> tops = null)
    {
        var up = from.Normalized(); var (east, north) = Level(up); var size = from.Length;
        var best = double.NegativeInfinity;
        for (var i = 0; i < 17; i++)
        {
            var far = i == 0 ? 0.0 : i <= 8 ? 20.0 : 45.0; var a = i * Turn / 8;
            var c = (up * size + east * (far * System.Math.Cos(a)) + north * (far * System.Math.Sin(a))).Normalized();
            var s = Score(c, size, ground, water);
            if (s > best) { best = s; _center = c; }
        }
        (_east, _north) = Level(_center);
        _height = Path(_center, _east, _north, size, ground, tops);
        // Empieza donde el horizonte está más abierto.
        var open = double.PositiveInfinity;
        for (var i = 0; i < Count; i += 4)
        {
            var (eye, view) = At(i * Lap / Count); var r = eye.Length; var top = double.NegativeInfinity;
            foreach (var d in new[] { 15.0, 40.0, 90.0, 180.0 }) top = System.Math.Max(top, (ground((eye + view * d).Normalized()) - r) / d);
            if (top < open) { open = top; _start = i * Lap / Count; }
        }
    }

    /// <summary>Dónde está y hacia dónde mira a los [t] segundos.</summary>
    public (Vector3 Eye, Vector3 View) At(double t)
    {
        t += _start;
        var a = t / Lap * Turn; var f = (a / Turn - System.Math.Floor(a / Turn)) * Count; var i = (int)f % Count; f -= System.Math.Floor(f);
        // Cúbica por cuatro puntos: ni la altura ni su pendiente saltan.
        double p0 = _height[(i + Count - 1) % Count], p1 = _height[i], p2 = _height[(i + 1) % Count], p3 = _height[(i + 2) % Count];
        var h = p1 + 0.5 * f * (p2 - p0 + f * (2 * p0 - 5 * p1 + 4 * p2 - p3 + f * (3 * (p1 - p2) + p3 - p0)));
        double c = System.Math.Cos(a), s = System.Math.Sin(a);
        var eye = _center * h; eye.AddScaled(_east, c * Radius); eye.AddScaled(_north, s * Radius);
        eye.Normalize(); var up = eye.Clone(); eye.Scale(h);
        // Adelante y un poco hacia afuera; el giro va y viene despacio.
        var yaw = 0.45 + 0.3 * System.Math.Sin(t * Turn / 70); var pitch = -0.1 + 0.03 * System.Math.Sin(t * Turn / 47);
        var view = _east * (-s * System.Math.Cos(yaw) + c * System.Math.Sin(yaw)) + _north * (c * System.Math.Cos(yaw) + s * System.Math.Sin(yaw));
        view.AddScaled(up, -view.Dot(up)); view.Normalize(); view.Scale(System.Math.Cos(pitch)); view.AddScaled(up, System.Math.Sin(pitch));
        return (eye, view);
    }

    static (Vector3, Vector3) Level(Vector3 up)
    {
        var east = Vector3.Create(0.0, 1.0, 0.0).Cross(up);
        if (east.Length2 < 1e-6) east = Vector3.Create(1.0, 0.0, 0.0);
        east.Normalize();
        return (east, up.Cross(east));
    }

    static Vector3 Ring(Vector3 c, Vector3 e, Vector3 n, double size, double radius, double a) =>
        (c * size + e * (radius * System.Math.Cos(a)) + n * (radius * System.Math.Sin(a))).Normalized();

    static double[] Path(Vector3 c, Vector3 e, Vector3 n, double size, System.Func<Vector3, double> ground, System.Func<Vector3, double> tops)
    {
        var raw = new double[Count]; var h = new double[Count];
        for (var i = 0; i < Count; i++)
            foreach (var r in new[] { Radius, Radius - 3, Radius + 3 })
            {
                var d = Ring(c, e, n, size, r, i * Turn / Count);
                raw[i] = System.Math.Max(raw[i], System.Math.Max(ground(d), (tops?.Invoke(d) ?? 0) + Over - Height));
            }
        // Lo más alto a ±9 u y después un promedio: sube antes de llegar al cerro.
        for (var i = 0; i < Count; i++) for (var k = -4; k <= 4; k++) h[i] = System.Math.Max(h[i], raw[(i + k + Count) % Count]);
        for (var pass = 0; pass < 3; pass++)
        {
            var next = new double[Count];
            for (var i = 0; i < Count; i++) for (var k = -2; k <= 2; k++) next[i] += h[(i + k + Count) % Count] / 5;
            h = next;
        }
        for (var i = 0; i < Count; i++) h[i] += Height;
        return h;
    }

    static double Score(Vector3 c, double size, System.Func<Vector3, double> ground, System.Func<Vector3, bool> water)
    {
        var (e, n) = Level(c); double sum = 0, sum2 = 0, wet = 0, step = 0; var count = 0;
        foreach (var r in new[] { 60.0, 120.0, 240.0 }) for (var i = 0; i < 12; i++)
        {
            var d = Ring(c, e, n, size, r, i * Turn / 12); var h = ground(d) - size;
            sum += h; sum2 += h * h; count++; if (water(d)) wet++;
        }
        double first = 0, last = 0;
        for (var i = 0; i <= 24; i++)
        {
            var h = ground(Ring(c, e, n, size, Radius, i * Turn / 24));
            if (i == 0) first = h; else step = System.Math.Max(step, System.Math.Abs(h - last));
            last = h;
        }
        var relief = System.Math.Sqrt(System.Math.Max(0, sum2 / count - sum / count * (sum / count)));
        return System.Math.Min(relief / 12, 1) + 1 - System.Math.Abs(wet / count - 0.3) / 0.7 - System.Math.Min(step / 9, 1);
    }
}
