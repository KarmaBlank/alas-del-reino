// Traducido de features/flight/domain/flight_world.dart.
#nullable disable
namespace Worldloom.Features.Flight.Domain;


/// <summary>
/// Lo que el vuelo necesita saber del mundo. La física no conoce el ruido
/// ni las mallas: solo hace estas preguntas.
/// </summary>
public interface FlightWorld
{

    /// <summary>Radio del nivel del mar.</summary>
    double SeaRadius { get; }

    /// <summary>
    /// Distancia del centro a lo primero sólido (suelo, o agua si el suelo
    /// queda bajo el mar) en la dirección unitaria dada.
    /// </summary>
    double SurfaceRadius(Vector3 unitDirection);

    /// <summary>
    /// Distancia del centro al suelo de verdad, aunque esté bajo el agua
    /// (el fondo del mar). En tierra firme es igual a [surfaceRadius].
    /// </summary>
    double FloorRadius(Vector3 unitDirection);

    /// <summary>
    /// Dónde apoya un cuerpo de radio [radius] con los pies a [feet]
    /// (`picar.md` §6.2) y si está sobre algo desparejo (picado o de cueva).
    /// </summary>
    (double Radius, bool Rough) Stand(Vector3 unitDirection, double feet, double radius) => (SurfaceRadius(unitDirection), false);

    /// <summary>Si en esa dirección la superficie es agua.</summary>
    bool IsWater(Vector3 unitDirection);

    /// <summary>
    /// Velocidad vertical extra (hacia arriba) que da el aire en [position]:
    /// corrientes ascendentes. 0 en aire quieto.
    /// </summary>
    double Updraft(Vector3 position);

    /// <summary>
    /// Cuánto hay que mover una esfera de radio [radius] en [position] para
    /// sacarla de rocas, troncos y copas (null si no toca nada).
    /// </summary>
    Vector3 ObstaclePush(Vector3 position, double radius);
}
