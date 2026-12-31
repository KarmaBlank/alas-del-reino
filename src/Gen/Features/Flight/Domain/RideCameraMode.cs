// Traducido de features/flight/domain/ride_camera_mode.dart.
#nullable disable
namespace Worldloom.Features.Flight.Domain;


/// <summary>
/// 1.ª o 3.ª persona al subir y bajar de una montura
/// (`primera_persona.md` §3.4): al montar cualquier montura (el ave,
/// una criatura de tierra o de agua) se sigue en 1.ª; montado, F3 alterna
/// las vistas (§3.2) y la próxima vez se monta con la última elegida; **a pie siempre 1.ª** y F3 no hace nada (dueño,
/// obra-v3: «si no vas en montura, no se puede pasar a tercera»).
///
/// Dart puro: solo mira los cambios de «montado».
/// </summary>
public partial class RideCameraMode
{
    public bool _riding = false;
    /// <summary>
    /// La vista a pie al bajar: siempre 1.ª (§3.3). Solo el tráiler la
    /// cambia, para sus tomas.
    /// </summary>
    public bool FootFirstPerson = true;
    /// <summary>La vista al montar: 1.ª, o la que dejó F3 la última vez (§3.4).</summary>
    public bool RideFirstPerson = true;

    public bool Riding
    {
        get => _riding;
    }

    /// <summary>Si F3 cambia la vista: solo montado (§3.3).</summary>
    public bool CanCycle
    {
        get => _riding;
    }

    /// <summary>
    /// Cada cuadro, con [riding] (montado o subiendo a cualquier montura) y
    /// la [firstPerson] actual de la cámara. Devuelve la 1.ª persona que hay
    /// que poner, o null si no cambia nada (lo que elija F3 manda).
    /// </summary>
    public bool? Update(bool riding, bool firstPerson)
    {
        if (riding == _riding)
        {
            return null;
        }
        _riding = riding;
        if (riding)
        {
            return RideFirstPerson;
        }
        RideFirstPerson = firstPerson;
        return FootFirstPerson;
    }
}
