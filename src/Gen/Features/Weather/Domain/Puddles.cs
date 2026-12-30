// Traducido de features/weather/domain/puddles.dart.
#nullable disable
namespace Worldloom.Features.Weather.Domain;


/// <summary>
/// Dónde se junta el agua al llover (`clima.md` §5, §10.6), como en
/// *Breath of the Wild*: los puntos **planos** y **hundidos** del terreno,
/// más un ruido de la semilla para que no todos los hoyos tengan charco.
/// Se calcula una vez por vértice, en el isolate que ya arma el parche, y
/// viaja en el alfa del color de vértice ([encode]); el shader del terreno
/// dibuja el charco donde esta máscara supera el mojado del clima.
/// </summary>
public static partial class Puddles
{
    /// <summary>
    /// El alfa del color de vértice del terreno es 1 (piedra 0,6, corteza
    /// 0,3). Los charcos usan de 1 a 1 − [alphaRange]: sigue siendo
    /// «terreno» para el shader (&gt; 0,8).
    /// </summary>
    public const double AlphaRange = 0.15;
    /// <summary>Tamaño de las manchas del ruido (u): charcos de 1–3 u.</summary>
    public const double NoiseScale = 3.5;

    /// <summary>
    /// Máscara 0..1 de un vértice.
    /// - [dip]: cuánto más bajo está que el promedio de sus 4 vecinos (u;
    ///   positivo = hoyo).
    /// - [cell]: distancia a los vecinos (u).
    /// - [flatness]: coseno entre la normal y el arriba (1 = plano).
    /// - [height]: altura sobre el mar (u); bajo el agua no hay charcos.
    /// - (x, y, z): posición en el mundo; [seed]: la semilla del planeta.
    /// </summary>
    public static double Mask(double dip, double cell, double flatness, double height, double x, double y, double z, long seed)
    {
        if (height < 0.4)
        {
            return 0.0;
        }
        // Pendiente de menos de ~8°.
        double flat = _smooth(0.975, 0.995, flatness);
        if (flat <= 0L)
        {
            return 0.0;
        }
        // Hoyo: cuánto se hunde respecto del largo de la celda.
        double concave = _smooth(-0.004, 0.03, dip / System.Math.Max(cell, 0.6));
        double n = Noise(x / NoiseScale, y / NoiseScale, z / NoiseScale, seed);
        return D.Clamp((double)(flat * (0.75 * n + 0.6 * concave - 0.35)), 0.0, 1.0);
    }

    /// <summary>La máscara en el alfa del color de vértice.</summary>
    public static double Encode(double mask)
    {
        return 1L - AlphaRange * D.Clamp((double)mask, 0.0, 1.0);
    }

    /// <summary>La máscara desde el alfa (lo que hace el shader).</summary>
    public static double Decode(double alpha)
    {
        return D.Clamp((double)((1L - alpha) / AlphaRange), 0.0, 1.0);
    }

    /// <summary>
    /// Si hay charco con este [wetness] del clima (0..1): la máscara supera
    /// lo que falta de mojado. Seco nunca; empapado, casi todos los hoyos.
    /// </summary>
    public static bool WetAt(double mask, double wetness)
    {
        return mask > 1.02 - 0.95 * wetness;
    }

    /// <summary>Ruido de valor 3D suave en [0, 1], con semilla (Dart puro).</summary>
    public static double Noise(double x, double y, double z, long seed)
    {
        double ix = System.Math.Floor((double)x);
        double iy = System.Math.Floor((double)y);
        double iz = System.Math.Floor((double)z);
        double fx = x - ix;
        double fy = y - iy;
        double fz = z - iz;
        fx = fx * fx * (3L - 2L * fx);
        fy = fy * fy * (3L - 2L * fy);
        fz = fz * fz * (3L - 2L * fz);
        long a = D.ToInt(ix);
        long b = D.ToInt(iy);
        long c = D.ToInt(iz);
        double x00 = _edge(a, b, c, seed, fx);
        double x10 = _edge(a, b + 1, c, seed, fx);
        double x01 = _edge(a, b, c + 1, seed, fx);
        double x11 = _edge(a, b + 1, c + 1, seed, fx);
        return _mix(_mix(x00, x10, fy), _mix(x01, x11, fy), fz);
    }

    public static double _mix(double p, double q, double t)
    {
        return p + (q - p) * t;
    }

    /// <summary>Entre los dos números de la arista en x.</summary>
    public static double _edge(long a, long b, long c, long seed, double t)
    {
        return _mix(_hash(a, b, c, seed), _hash(a + 1, b, c, seed), t);
    }

    public static double _hash(long x, long y, long z, long s)
    {
        long h = (x * 374761393 + y * 668265263 + z * 2147483647 + s * 1274126177) & 0xffffffffL;
        h = ((h ^ (D.Shr(h, 13))) * 1274126177) & 0xffffffffL;
        h = (h ^ (D.Shr(h, 16))) & 0xffffffffL;
        return h / 4294967296.0;
    }

    public static double _smooth(double e0, double e1, double x)
    {
        double t = (x - e0) / (e1 - e0);
        if (t < 0L)
        {
            t = 0.0;
        }
        if (t > 1L)
        {
            t = 1.0;
        }
        return t * t * (3L - 2L * t);
    }
}
