/// `--prueba` (`docs/specs/guia.md` §6): la partida arranca con todo para
/// probar cada sistema y **no guarda** el jugador, sus criaturas, la guía
/// ni los cambios de la fase 3 (así no toca la partida de siempre). Sin el
/// argumento vale false y nada cambia.
abstract final class TestMode {
  static bool on = false;
}
