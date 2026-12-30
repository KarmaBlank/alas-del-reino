// Traducido de features/scenery/domain/scenery_presence.dart.
#nullable disable
namespace Worldloom.Features.Scenery.Domain;


/// <summary>
/// Qué queda en pie de la escenografía (`scenery_v2.md` §8): el gancho de
/// la tala (fase 3, `recursos.md`). La escenografía no sabe de recursos:
/// pregunta aquí por cada objeto, con su id estable (`sceneryObjectId`).
///
/// - 1: entero (como lo pone el reparto);
/// - 0: no se dibuja (talado; el tocón lo pinta la fase 3);
/// - entre 0 y 1: rebrotando, a ese tamaño.
///
/// La escenografía vuelve a preguntar solo cuando cambia [revision] (y
/// solo por lo cercano): quien implementa esto la sube con cada cambio.
/// </summary>
public interface SceneryPresence
{

    long Revision { get; }

    double ScaleOf(long id);
}

/// <summary>
/// El suelo picado (`picar.md` §1): las matas y piedras chicas cuya base
/// cae en un hoyo (o bajo lo sumado) no se dibujan; si no, quedarían
/// flotando a la altura del suelo de antes. Se vuelve a preguntar cuando
/// cambia [revision] (y solo por lo cercano).
/// </summary>
public interface SceneryGroundCut
{

    long Revision { get; }

    bool Hides(double x, double y, double z);
}
