// Traducido de features/player/domain/gait.dart.
#nullable disable
namespace Worldloom.Features.Player.Domain;


/// <summary>
/// El paso del viajero a pie (`flight.md` «Correr no es caminar rápido»,
/// dueño 2026-12-09). Correr no es caminar con pasos más rápidos: la
/// rapidez sale de una **zancada más larga** con fase en el aire, y la
/// cadencia sube poco (con el doble de rapidez, +20–30 %). Lo usan el
/// dibujo (`traveler_model.dart`) y las pisadas (`audio.md` §10.2): una
/// pisada por apoyo, siempre con la misma fase. Dart puro.
/// </summary>
public static partial class GaitOfGait
{
    /// <summary>Rapidez de caminar (u/s), donde termina la parte lineal.</summary>
    public const double WalkSpeed = 2.2;

    /// <summary>
    /// Ciclos de zancada por segundo (dos pasos por ciclo). Hasta caminar,
    /// como antes (0,6 + 0,5·rapidez: 1,7 a 2,2 u/s); más rápido, crece
    /// con la potencia 0,32 de la rapidez: al doble, × 1,25.
    /// </summary>
    public static double Cycles(double speed)
    {
        double v = System.Math.Abs(speed);
        if (v <= WalkSpeed)
        {
            return 0.6 + 0.5 * v;
        }
        return (0.6 + 0.5 * WalkSpeed) * D.Pow(v / WalkSpeed, 0.32);
    }

    /// <summary>Largo de un paso (u): lo que avanza entre dos apoyos.</summary>
    public static double StepLength(double speed)
    {
        double c = Cycles(speed);
        return (c <= 0L) ? 0.0 : System.Math.Abs(speed) / (2L * c);
    }

    /// <summary>
    /// Amplitud de la zancada (rad, muslo adelante y atrás) según el largo
    /// del paso: 0,45 caminando (0,65 u), hasta 0,95 corriendo.
    /// </summary>
    public static double Swing(double speed)
    {
        return D.Clamp((double)((0.45 * StepLength(speed)) / StepLength(WalkSpeed)), 0.0, 0.95);
    }

    /// <summary>
    /// Parte del ciclo con los dos pies en el aire (0 caminando, ~0,3
    /// corriendo a 4,2): sube y baja el cuerpo en el vuelo.
    /// </summary>
    public static double Flight(double speed)
    {
        return D.Clamp((double)((0.3 * (System.Math.Abs(speed) - WalkSpeed)) / 2L), 0.0, 0.3);
    }
}
