#nullable disable
namespace Worldloom.Features.Weather.Domain;

/// <summary>
/// El clima alrededor de la cámara, para la placa (`clouds.md` §15): un
/// cuadro chico sobre el suelo con cuán cargado está el aire en cada punto,
/// ahora ([_from]) y dentro de [Window] segundos ([_to]). La placa mezcla los
/// dos, y cada nube usa el clima de su lugar. Es función pura de semilla,
/// hora y lugar, como [WeatherField]: en coop todos ven la misma tormenta.
/// </summary>
public sealed class WeatherMap
{
    /// <summary>Puntos por lado y medio lado (u): uno cada ~195 u, y las celdas del clima miden 2000.</summary>
    public const int Size = 40;
    public const double Half = 3800;
    /// <summary>Cada cuánto cambia el par de cuadros (s).</summary>
    public const double Window = 2;

    /// <summary>
    /// `WL_TORMENTA=distancia,rumbo`: una tormenta puesta ahí para las fotos
    /// (rumbo en grados alrededor de donde se empieza a mirar). Un tercer número
    /// la acerca a esa rapidez (u/s): la tormenta que llega, para ver el paso.
    /// </summary>
    public static (double Far, double Turn, double Speed)? Staged = Read(System.Environment.GetEnvironmentVariable("WL_TORMENTA"));
    Vector3 _stagedWay;
    double _stagedFrom = double.NaN;

    static (double, double, double)? Read(string s)
    {
        if (string.IsNullOrEmpty(s)) return null;
        var p = s.Split(',');
        double N(string x) => double.Parse(x, System.Globalization.CultureInfo.InvariantCulture);
        return (N(p[0]), p.Length > 1 ? N(p[1]) : 0, p.Length > 2 ? N(p[2]) : 0);
    }

    readonly System.Func<Vector3, double, double> _intensity;
    readonly float[] _from = new float[Size * Size], _to = new float[Size * Size];
    readonly float[] _nextFrom = new float[Size * Size], _nextTo = new float[Size * Size];
    double _start = double.NegativeInfinity;
    int _done;
    Vector3 _nextAt, _nextX, _nextY;

    readonly System.Func<Vector3, double> _open;

    public WeatherMap(System.Func<Vector3, double, double> intensity, System.Func<Vector3, double> open = null) => (_intensity, _open) = (intensity, open);

    /// <summary>Cuánto se abre el cielo en [p] por una montaña grande (`MountainSky`).</summary>
    public double Open(Vector3 p) => _open?.Invoke(p) ?? 0;

    /// <summary>El centro (mundo) y los dos ejes del cuadro, sobre el suelo.</summary>
    public Vector3 At { get; private set; } = Vector3.Create(0, 1, 0);
    public Vector3 X { get; private set; } = Vector3.Create(1, 0, 0);
    public Vector3 Y { get; private set; } = Vector3.Create(0, 0, 1);
    /// <summary>Cuánto se pasó del primer cuadro al segundo (0–1).</summary>
    public double Blend { get; private set; }
    /// <summary>Lo más cargado que hay en el cuadro.</summary>
    public double Peak { get; private set; }
    /// <summary>
    /// Lo mismo, pero sube y baja de a poco ([PeakPace] por segundo): de él salen el
    /// alto de la capa y el alcance del dibujo, que valen para todo el cielo. Con el
    /// de arriba, al asomar una tormenta cambiaban de un cuadro al otro (§17).
    /// </summary>
    public double Seen { get; private set; } = double.NaN;
    public const double PeakPace = 0.05;
    double _seenAt;
    /// <summary>Sube cada vez que hay cuadros nuevos.</summary>
    public long Version { get; private set; }
    /// <summary>Los dos cuadros intercalados (ahora, después), fila por fila.</summary>
    public float[] Cells { get; private set; } = new float[Size * Size * 2];

    /// <summary>Cuán cargado está el aire en [p] a la hora [t] (0–1).</summary>
    public double ChargeAt(Vector3 p, double t) => _intensity(p, t);

    /// <summary>
    /// Avanza hasta la hora [t] con la cámara en [eye]. [again]: algo cambió de
    /// golpe (se forzó un clima): se mide todo ya.
    /// </summary>
    public void Update(Vector3 eye, double t, bool again = false)
    {
        var age = t - _start;
        if (again || age < 0 || age > Window * 2 || eye.DistanceTo(At) > Half * 0.4)
        {
            if (eye.DistanceTo(At) > Half * 0.4) (_stagedWay, _stagedFrom) = (null, double.NaN);
            Begin(eye);
            Rows(Size, t);
            Take(t);
            Begin(eye);
            age = 0;
        }
        // De a poco: todas las filas nuevas antes de que termine el tramo.
        Rows((int)System.Math.Ceiling(Size * System.Math.Min(1, age / (Window * 0.8))), _start + Window);
        if (age >= Window)
        {
            Rows(Size, _start + Window);
            Take(_start + Window);
            Begin(eye);
            age = t - _start;
        }
        Blend = System.Math.Clamp(age / Window, 0, 1);
        double room = PeakPace * System.Math.Clamp(t - _seenAt, 0, 1);
        Seen = again || double.IsNaN(Seen) || t < _seenAt || t - _seenAt > 30 ? Peak : Seen + System.Math.Clamp(Peak - Seen, -room, room);
        _seenAt = t;
    }

    void Begin(Vector3 eye)
    {
        _nextAt = eye.Clone();
        var up = eye.Normalized();
        var side = System.Math.Abs(up.Y) < 0.9 ? Vector3.Create(0, 1, 0) : Vector3.Create(1, 0, 0);
        _nextX = (side - up * side.Dot(up)).Normalized();
        _nextY = up.Cross(_nextX).Normalized();
        _done = 0;
    }

    void Rows(int until, double t)
    {
        var radius = _nextAt.Length;
        for (; _done < until; _done++)
            for (var i = 0; i < Size; i++)
            {
                var p = _nextAt + _nextX * (((i + 0.5) / Size * 2 - 1) * Half) + _nextY * (((_done + 0.5) / Size * 2 - 1) * Half);
                p = p.Normalized() * radius;
                _nextFrom[_done * Size + i] = (float)Aloft(p, t);
                _nextTo[_done * Size + i] = (float)Aloft(p, t + Window);
            }
    }

    /// <summary>Lo mismo, como lo ve una nube: bajo cero donde el cielo se abre (`MountainSky`), y con la tormenta puesta para las fotos.</summary>
    public double CloudCharge(Vector3 p, double t) => Aloft(p, t);

    double Aloft(Vector3 p, double t) => _open is null ? Charged(p, t) : MountainSky.Charge(Charged(p, t), _open(p));

    double Charged(Vector3 p, double t)
    {
        var i = _intensity(p, t);
        if (Staged is not { } s) return i;
        _stagedWay ??= _nextX * System.Math.Cos(s.Turn * System.Math.PI / 180) + _nextY * System.Math.Sin(s.Turn * System.Math.PI / 180);
        if (!(t >= _stagedFrom)) _stagedFrom = t;
        var at = _nextAt + _stagedWay * System.Math.Max(0, s.Far - s.Speed * (t - _stagedFrom));
        var d = p.DistanceTo(at.Normalized() * p.Length) / 900;
        return System.Math.Max(i, System.Math.Exp(-d * d * d * d));
    }

    void Take(double start)
    {
        (_start, At, X, Y) = (start, _nextAt, _nextX, _nextY);
        System.Array.Copy(_nextFrom, _from, _from.Length);
        System.Array.Copy(_nextTo, _to, _to.Length);
        var cells = new float[Size * Size * 2];
        double peak = 0;
        for (var i = 0; i < _from.Length; i++)
        {
            (cells[i * 2], cells[i * 2 + 1]) = (_from[i], _to[i]);
            peak = System.Math.Max(peak, System.Math.Max(_from[i], _to[i]));
        }
        (Cells, Peak) = (cells, peak);
        Version++;
    }

    /// <summary>Lo que lee la placa en [p] (la misma cuenta, para las pruebas).</summary>
    public double Read(Vector3 p)
    {
        var d = p.Normalized() * At.Length - At;
        double u = (d.Dot(X) / Half + 1) / 2 * Size - 0.5, v = (d.Dot(Y) / Half + 1) / 2 * Size - 0.5;
        u = System.Math.Clamp(u, 0, Size - 1.001); v = System.Math.Clamp(v, 0, Size - 1.001);
        int i = (int)u, j = (int)v; double a = u - i, b = v - j;
        double At2(int x, int y) => _from[y * Size + x] + (_to[y * Size + x] - _from[y * Size + x]) * Blend;
        return (At2(i, j) * (1 - a) + At2(i + 1, j) * a) * (1 - b) + (At2(i, j + 1) * (1 - a) + At2(i + 1, j + 1) * a) * b;
    }
}

/// <summary>Las nubes según el clima de su lugar (`clouds.md` §15; igual en `clouds_raymarch.frag`).</summary>
public static class CloudWeather
{
    /// <summary>Hasta dónde sube la capa en plena tormenta (u): torres que se ven de lejos.</summary>
    public const double StormTop = 900;
    /// <summary>Alcance del dibujo con cielo limpio y con una tormenta a la vista (u).</summary>
    public const double ClearReach = 1200, StormReach = 3600;

    static double Smooth(double a, double b, double x)
    {
        var t = System.Math.Clamp((x - a) / (b - a), 0, 1);
        return t * t * (3 - 2 * t);
    }

    public static double Top(double clearTop, double i) => clearTop + (StormTop - clearTop) * Smooth(0.6, 0.95, i);
    public static double Lower(double i) => Smooth(0.35, 1, i);
    /// <summary>Hasta dónde se busca nube, según lo más cargado que haya alrededor.</summary>
    public static double Reach(double peak) => ClearReach + (StormReach - ClearReach) * Smooth(0.45, 0.6, peak);
}
