// Traducido de features/flight/domain/flight_world.dart.
#nullable disable
namespace Worldloom.Features.Flight.Domain;


/// <summary>
/// Las paredes picadas que se pueden trepar (`picar.md` §6). Aparte de
/// [FlightWorld]: solo el mundo del juego las tiene.
/// </summary>
public interface DugWalls
{

    /// <summary>
    /// Hacia dónde mira (de lado, unitario) la pared picada que toca una
    /// esfera de radio [radius] en [position], o null si no hay, si no la
    /// picó nadie o si arriba hay techo.
    /// </summary>
    Vector3 DugWall(Vector3 position, double radius);
}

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
