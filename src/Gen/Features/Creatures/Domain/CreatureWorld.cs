// Traducido de features/creatures/domain/creature_world.dart.
#nullable disable
namespace Worldloom.Features.Creatures.Domain;


/// <summary>
/// Lo que las criaturas necesitan saber del mundo (`criaturas.md` §4.7).
/// Como `FlightWorld`: el cuerpo y el cerebro no conocen el ruido ni las
/// mallas. El planeta la implementa con un adaptador en `world/data/`.
/// </summary>
public interface CreatureWorld
{

    /// <summary>El punto del suelo bajo [p] (el fondo, si hay agua).</summary>
    Vector3 GroundPoint(Vector3 p);

    /// <summary>
    /// Suelo local bajo [p] (punto, normal, curvatura hasta [reach] u y
    /// altura del agua). El cuerpo lo refresca solo (§4.7.1).
    /// </summary>
    global::Worldloom.Features.Creatures.Domain.Body.LocalGround LocalGround(Vector3 p, double reach = 0.6);

    /// <summary>Hábitat en [p] (null: ninguna criatura vive ahí).</summary>
    Habitat HabitatAt(Vector3 p);
}
