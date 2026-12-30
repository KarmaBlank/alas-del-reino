// Traducido de features/combat/presentation/photo_hold.dart.
#nullable disable
namespace Worldloom.Features.Combat.Presentation;


/// <summary>
/// La pausa de las fotos (`combate.md` §18.32): al escribir el nombre de
/// una captura, el combate (flechas, hechizos, chispas, anillos y luces)
/// se queda quieto un momento, para que el script que saca la pantalla
/// alcance lo que se quiso fotografiar (tarda ~0,3–0,5 s). El guion
/// tampoco avanza mientras dura. Fuera de los guiones de fotos no hace
/// nada.
/// </summary>
public static partial class PhotoHold
{
    public static double _left = 0.0;
    /// <summary>Cuánto dura cada pausa (s).</summary>
    public const double Length = 1.1;

    /// <summary>Si está en pausa ahora.</summary>
    public static bool On
    {
        get => _left > 0L;
    }

    /// <summary>Empieza una pausa.</summary>
    public static void Start(double s = 1.1)
    {
        _left = s;
    }

    /// <summary>El paso de tiempo del combate con el real [dt]: 0 en pausa.</summary>
    public static double Pass(double dt)
    {
        if (_left <= 0L)
        {
            return dt;
        }
        _left -= dt;
        return 0.0;
    }
}
