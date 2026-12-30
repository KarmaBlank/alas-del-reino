// Traducido de features/sky/domain/breeze.dart.
#nullable disable
namespace Worldloom.Features.Sky.Domain;


public static partial class Breeze
{
    /// <summary>Cada tramo de [slot] s tiene una brisa, en algún lugar de su medio.</summary>
    public const double Slot = 40.0;
    /// <summary>
    /// Margen (s) al principio y al final de cada tramo, para que dos
    /// brisas nunca queden pegadas (la calma más corta es de 16 s).
    /// </summary>
    public const double Margin = 8.0;
    /// <summary>Lo que dura una brisa (s).</summary>
    public const double MinLength = 4.0;
    /// <summary>Lo que dura una brisa (s).</summary>
    public const double MaxLength = 8.0;
    /// <summary>Fuerza en la cumbre de la brisa.</summary>
    public const double MinPeak = 0.6;

    /// <summary>Cuánta brisa hay en [time] (s): 0 calma, hasta 1 en la cumbre.</summary>
    public static double At(double time, long seed = 0)
    {
        long k = D.Floor((time / Slot));
        var (start, length) = Window(k, seed: seed);
        double t = (time - start) / length;
        if (t <= 0L || t >= 1L)
        {
            return 0.0;
        }
        double peak = MinPeak + (1L - MinPeak) * _rand(k, 3L, seed);
        // Sube y baja como un seno al cuadrado: sin esquinas.
        double s = System.Math.Sin(System.Math.PI * t);
        return peak * s * s;
    }

    /// <summary>Dónde empieza (s) y cuánto dura la brisa del tramo [k].</summary>
    public static (double, double) Window(long k, long seed = 0)
    {
        double length = MinLength + (MaxLength - MinLength) * _rand(k, 1L, seed);
        double start = k * Slot + Margin + (Slot - 2L * Margin - length) * _rand(k, 2L, seed);
        return (start, length);
    }

    /// <summary>Un número en 0..1 fijo para el tramo [k] y la tirada [i].</summary>
    public static double _rand(long k, long i, long seed)
    {
        long x = (k * 0x9E3779B1L + i * 0x85EBCA77L + seed * 0xC2B2AE3DL) & 0xffffffffL;
        x ^= D.Shr(x, 16);
        x = (x * 0x7FEB352D) & 0xffffffffL;
        x ^= D.Shr(x, 15);
        x = (x * 0x846CA68BL) & 0xffffffffL;
        x ^= D.Shr(x, 16);
        return (double)x / 0x100000000L;
    }
}
