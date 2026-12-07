/// Cómo cae una criatura cansada (`combate.md` §18.13).
enum SurrenderStage {
  /// Se tambalea hacia atrás, todavía de pie.
  reel,

  /// Se le doblan las patas: sentada.
  sink,

  /// En el suelo, rendida.
  down,
}

/// La rendición y el cansancio con peso (§18.13): el último golpe se
/// siente, la caída tiene tres tiempos y, antes, la criatura gastada se
/// nota. Dart puro.
abstract final class Surrender {
  /// Hasta cuándo se tambalea y hasta cuándo se va sentando (s desde
  /// que se cansa).
  static const reelTime = 0.35, sinkTime = 1.0;

  /// Lo que dura y cuánto frena el tiempo el golpe que la cansa.
  static const finalSlow = 0.45, finalSlowScale = 0.25;

  /// Por debajo de esta vida (fracción) se nota gastada.
  static const wornBelow = 0.3;

  static SurrenderStage stageAt(double t) => t < reelTime
      ? SurrenderStage.reel
      : t < sinkTime
          ? SurrenderStage.sink
          : SurrenderStage.down;

  /// Cuánto se nota gastada (0–1) con [hpFraction] de vida.
  static double worn(double hpFraction) =>
      ((wornBelow - hpFraction) / wornBelow).clamp(0.0, 1.0);

  /// Su paso, más lento cuanto más gastada (hasta −25 %).
  static double speedScale(double worn) => 1 - 0.25 * worn.clamp(0.0, 1.0);

  /// Cada cuánto resopla (s): más seguido cuanto más gastada.
  static double breathEvery(double worn) => 1.6 - 0.7 * worn.clamp(0.0, 1.0);

  /// Cuánto baja la cabeza (0–1) gastada; en el suelo, del todo.
  static double headDrop(double worn) => 0.5 * worn.clamp(0.0, 1.0);
}
