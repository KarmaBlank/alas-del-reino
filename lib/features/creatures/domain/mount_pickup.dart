/// Montar la compañera a pie y el «viene a recogerte» del silbido
/// (`combate.md` §17.10.5). Dart puro.
abstract final class MountPickup {
  /// Distancia (u, del centro del cuerpo al jugador) desde la que se
  /// monta con E o te monta sola al recogerte.
  static double reach(double size) => 1.2 + 1.6 * size;

  /// A qué distancia al costado del jugador corre cuando viene a
  /// recogerte (u, sobre el suelo). Bien dentro de [reach] aun sumando
  /// la altura del lomo: el punto de seguir de siempre (detrás y al
  /// costado, ~1,1 × (1,5 + 1,2 × tamaño)) queda fuera y nunca llegaba.
  static double gap(double size) => 0.3 * size;

  /// Rapidez (de la de correr) con que viene: a tope lejos, frena al
  /// final para no pasarse.
  static double pace(double d) => (d / 2).clamp(0.3, 1.0);

  /// A cuánto del jinete se aparta la montura al bajarse (u), según su
  /// tamaño [size]: fuera de su cuerpo, así la cámara no queda adentro.
  static double aside(double size) => 0.6 * size + 0.7;
}
