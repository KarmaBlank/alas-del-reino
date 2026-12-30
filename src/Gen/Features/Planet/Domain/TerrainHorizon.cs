// Traducido de features/planet/domain/terrain_horizon.dart.
#nullable disable
namespace Worldloom.Features.Planet.Domain;


/// <summary>
/// Lo que el terreno tapa alrededor de la cámara (`rendimiento.md` §10.11):
/// por dirección y distancia, un número: la pendiente más alta del terreno
/// hasta ahí. Una cosa que queda entera por debajo de su número no se ve.
///
/// Vale para cualquier ojo a menos de [slack] de [eye]: cada número ya lleva
/// descontado lo que el ojo puede moverse. En duda, no tapa. Dart puro.
/// </summary>
public partial class TerrainHorizon
{
    /// <summary>Direcciones (1,4° cada una) y distancias, cada una 12 % más lejos.</summary>
    public const long Bins = 256;
    /// <summary>Direcciones (1,4° cada una) y distancias, cada una 12 % más lejos.</summary>
    public const long Rings = 37;
    public const double _grow = 1.12;
    public static readonly double _logGrow = System.Math.Log(_grow);
    public readonly Vector3 Eye;
    public readonly double Slack;
    public readonly Vector3 _up;
    public readonly Vector3 _east;
    public readonly Vector3 _north;
    /// <summary>La pendiente que tapa, por dirección × distancia.</summary>
    public readonly float[] _slopes;

    public struct CtorPrivate { }
    public TerrainHorizon(CtorPrivate _, Vector3 eye, double slack, Vector3 _up, Vector3 _east, Vector3 _north, float[] _slopes)
    {
        this.Eye = eye;
        this.Slack = slack;
        this._up = _up;
        this._east = _east;
        this._north = _north;
        this._slopes = _slopes;
    }

    /// <summary>
    /// El terreno de verdad se dibuja con triángulos: lejos, sus cimas quedan
    /// más bajas que la fórmula (medido en `terrain_horizon_test.dart`). Los
    /// anillos llegan a ~470 u: más allá, junto a un acantilado, baja 20 u o
    /// más y ese terreno ya no sirve para tapar.
    /// </summary>
    public static double Margin(double s)
    {
        return (s < 300L) ? 1.2 + 0.004 * s : 8.0;
    }

    public static double _first(double slack)
    {
        return System.Math.Max(8.0, slack * 6L);
    }

    /// <summary>
    /// [ground]: el radio del suelo opaco en una dirección unitaria.
    /// [holes]: centros de lo cavado y las cuevas (x, y, z seguidos): ahí el
    /// terreno de la fórmula no está y no tapa.
    /// </summary>
    public static TerrainHorizon Build(Vector3 eye, double slack, double radius, System.Func<double, double, double, double> ground, double[] holes = null)
    {
        var up = eye.Normalized();
        var east = ((System.Math.Abs(up.Y) < 0.9) ? Vector3.Create(0.0, 1.0, 0.0) : Vector3.Create(1.0, 0.0, 0.0)).Cross(up);
        east.Normalize();
        var north = up.Cross(east);
        double r0 = eye.Length;
        double first = _first(slack);
        double[] height = new double[Bins * Rings];
        double[] dist = new double[Bins * Rings];
        for (long a = 0; a < Bins; a++)
        {
            double t = (a * 2 * System.Math.PI) / Bins;
            double ca = System.Math.Cos(t);
            double sa = System.Math.Sin(t);
            double tx = east.X * ca + north.X * sa;
            double ty = east.Y * ca + north.Y * sa;
            double tz = east.Z * ca + north.Z * sa;
            double s = first;
            for (long k = 0; k < Rings; k++, s *= _grow)
            {
                double o = s / radius;
                double c = System.Math.Cos(o);
                double n = System.Math.Sin(o);
                double g = ground(up.X * c + tx * n, up.Y * c + ty * n, up.Z * c + tz * n);
                dist[a * Rings + k] = g * n;
                height[a * Rings + k] = g * c - r0;
            }
        }
        if (holes is not null)
        {
            for (long i = 0; i + 2 < holes.Length; i += 3L)
            {
                double x = holes[i] - eye.X;
                double y = holes[i + 1] - eye.Y;
                double z = holes[i + 2] - eye.Z;
                double e = x * east.X + y * east.Y + z * east.Z;
                double n = x * north.X + y * north.Y + z * north.Z;
                double s = System.Math.Sqrt(e * e + n * n);
                long k = (s < first) ? 0L : D.Floor((System.Math.Log(s / first) / _logGrow));
                long a = D.Round(((System.Math.Atan2(n, e) * Bins) / (2L * System.Math.PI)));
                for (long j = System.Math.Max(0L, k - 1); j <= k + 2 && j < Rings; j++)
                {
                    // Un trozo cavado mide ~2,4 u.
                    long w = 1 + D.Ceil(((3 * Bins) / (2L * System.Math.PI * System.Math.Max(s, (double)1L))));
                    for (long b = a - w; b <= a + w; b++)
                    {
                        height[(b & (Bins - 1)) * Rings + j] = DartDouble.NegativeInfinity;
                    }
                }
            }
        }
        float[] slopes = new float[Bins * Rings];
        slopes.FillRange(0L, Bins * Rings, DartDouble.NegativeInfinity);
        for (long k = 0; k < Rings; k++)
        {
            double s = first * D.Pow(_grow, k);
            // Cuántas direcciones se corre este punto si el ojo se mueve.
            double turn = (System.Math.Asin(System.Math.Min((double)1L, slack / s)) * Bins) / (2L * System.Math.PI);
            long w = D.Ceil(turn) + 1;
            for (long a = 0; a < Bins; a++)
            {
                double h = DartDouble.Infinity;
                double near = DartDouble.Infinity;
                double far = 0.0;
                for (long b = a - w; b <= a + w; b++)
                {
                    long o2 = (b & (Bins - 1)) * Rings + k;
                    h = System.Math.Min(h, height[o2]);
                    near = System.Math.Min(near, dist[o2]);
                    far = System.Math.Max(far, dist[o2]);
                }
                h -= Margin(s) + slack;
                long o = a * Rings + k;
                double here = (h >= 0L) ? h / (far + slack) : h / (near - slack);
                slopes[o] = (float)((k == 0) ? here : System.Math.Max(here, (double)slopes[o - 1]));
            }
        }
        return new TerrainHorizon(default(TerrainHorizon.CtorPrivate), eye.Clone(), slack, up, east, north, slopes);
    }

    public bool Accepts(Vector3 from)
    {
        return from.DistanceToSquared(Eye) <= Slack * Slack;
    }

    /// <summary>Si la caja del mundo queda entera tapada para todo ojo aceptado.</summary>
    public bool Hides(double x0, double y0, double z0, double x1, double y1, double z1)
    {
        double hx = (x1 - x0) / 2L;
        double hy = (y1 - y0) / 2L;
        double hz = (z1 - z0) / 2L;
        double x = x0 + hx - Eye.X;
        double y = y0 + hy - Eye.Y;
        double z = z0 + hz - Eye.Z;
        double e = x * _east.X + y * _east.Y + z * _east.Z;
        double n = x * _north.X + y * _north.Y + z * _north.Z;
        // La caja como un cilindro parado: su radio y su tapa.
        double wide = Slack + System.Math.Sqrt(System.Math.Min(hx * hx + hy * hy + hz * hz, _reach(_east, hx, hy, hz, 2L) + _reach(_north, hx, hy, hz, 2L)));
        double s = System.Math.Sqrt(e * e + n * n);
        double near = s - wide;
        double first = _first(Slack);
        // Tiene que caber al menos un punto del terreno delante.
        if (near <= first + 3L)
        {
            return false;
        }
        double top = x * _up.X + y * _up.Y + z * _up.Z + _reach(_up, hx, hy, hz, 1L) + Slack + 1L;
        double slope = (top >= 0L) ? top / near : top / (s + wide);
        // El último punto del terreno que queda antes de la caja.
        long k = D.Floor((System.Math.Log((near - 3L) / first) / _logGrow));
        if (k >= Rings)
        {
            k = Rings - 1;
        }
        double half = (System.Math.Asin(System.Math.Min((double)1L, wide / s)) * Bins) / (2L * System.Math.PI);
        if (half > ((double)Bins / 6))
        {
            return false;
        }
        double mid = (System.Math.Atan2(n, e) * Bins) / (2L * System.Math.PI);
        long to = D.Ceil((mid + half));
        for (long a = D.Floor((mid - half)); a <= to; a++)
        {
            if ((double)_slopes[(a & (Bins - 1)) * Rings + k] <= slope)
            {
                return false;
            }
        }
        return true;
    }

    public static double _reach(Vector3 d, double x, double y, double z, long power)
    {
        double r = System.Math.Abs(d.X) * x + System.Math.Abs(d.Y) * y + System.Math.Abs(d.Z) * z;
        return (power == 1) ? r : r * r;
    }
}
