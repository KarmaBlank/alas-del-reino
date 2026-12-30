// Traducido de core/session/test_mode.dart.
#nullable disable
namespace Worldloom.Core.Session;


/// <summary>
/// `--prueba` (`docs/specs/guia.md` §6): la partida arranca con todo para
/// probar cada sistema y **no guarda** el jugador, sus criaturas, la guía
/// ni los cambios de la fase 3 (así no toca la partida de siempre). Sin el
/// argumento vale false y nada cambia.
/// </summary>
public static partial class TestMode
{
    public static bool On = false;
}
