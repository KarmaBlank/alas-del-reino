// Traducido de features/flight/domain/fall_pose.dart.
#nullable disable
namespace Worldloom.Features.Flight.Domain;


/// <summary>
/// Decide si el viajero que cae va como paracaidista o en una caída
/// normal (`loop_criaturas.md` §14): la pose de paracaídas solo aparece
/// cuando ya cayó más de [skydiveDrop] desde lo más alto de la caída. Un
/// salto o bajar de una loma es una caída normal.
///
/// Solo mira la posición, así sirve igual para el jugador local y para
/// los demás en coop (no hace falta mandar nada nuevo por la red).
/// </summary>
public partial class FallPose
{
    /// <summary>Metros (u) de caída desde el punto más alto para pasar a paracaídas.</summary>
    public readonly double SkydiveDrop;
    /// <summary>Radio (distancia al centro del planeta) más alto de esta caída.</summary>
    public double _peak = 0.0;
    public bool _wasFalling = false;
    /// <summary>Cuánto lleva cayendo desde lo más alto (u).</summary>
    public double Drop = 0.0;
    /// <summary>
    /// Si va como paracaidista. Una vez que entra, sigue hasta tocar suelo
    /// o agua (no parpadea si sube un poco con una ráfaga).
    /// </summary>
    public bool Skydiving = false;

    public FallPose(double skydiveDrop = 3.0)
    {
        this.SkydiveDrop = skydiveDrop;
    }

    /// <summary>
    /// Lo llama la vista cada cuadro con el estado del viajero. [riding]:
    /// va montado (no cae).
    /// </summary>
    public void Update(FlightState s, bool riding = false)
    {
        bool falling = s.IsFalling && (!riding);
        double r = s.Position.Length;
        if (!falling)
        {
            _wasFalling = false;
            Drop = 0.0;
            Skydiving = false;
            return;
        }
        if (!_wasFalling)
        {
            _wasFalling = true;
            _peak = r;
        }
        _peak = System.Math.Max(_peak, r);
        Drop = _peak - r;
        if (Drop > SkydiveDrop)
        {
            Skydiving = true;
        }
    }
}
