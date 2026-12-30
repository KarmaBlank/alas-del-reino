// Traducido de core/math/far_motion.dart.
#nullable disable
namespace Worldloom.Core.Math;


/// <summary>
/// Cada cuánto hay que volver a dibujar algo lejano que se mueve despacio
/// (`rendimiento.md` §10.19): el tiempo en que avanza un quinto de píxel.
/// Más seguido no se nota y cuesta lo mismo que lo cercano.
/// </summary>
public static partial class FarMotion
{
    /// <summary>Píxeles por radián de una pantalla 4K (la más exigente).</summary>
    public const double _pixels = 2000.0;
    /// <summary>`ALAS_LEJOS_SIEMPRE=1`: en cada cuadro, para comparar.</summary>
    public static bool Always = DartPlatform.Environment["ALAS_LEJOS_SIEMPRE"] == "1";

    /// <summary>Segundos entre un dibujo y el siguiente, a [distance] u y [speed] u/s.</summary>
    public static double Period(double distance, double speed)
    {
        return (Always || speed <= 0L) ? 0.0 : (0.2 * distance) / (_pixels * speed);
    }
}
