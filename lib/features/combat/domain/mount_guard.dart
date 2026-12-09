import 'dart:math' as math;

/// El aguante de la montura en pelea (`combate.md` §9.2). Dart puro.
/// Montada, una salvaje de su nivel la cansaba en uno o dos golpes: la
/// pelea montada duraba un segundo. Ahora el jinete la cubre: recibe una
/// parte del golpe y nunca más de un tope por golpe, así una pelea
/// normal montado dura 20–30 s o más.
abstract final class MountGuard {
  /// La parte del golpe que recibe la montura montada.
  static const share = 0.35;

  /// El tope por golpe, en fracción de su aguante: hacen falta al menos
  /// 1 / [cap] = 20 golpes para cansarla (con una salvaje que muerde cada
  /// ~2,4 s, ~48 s quieto; antes 0,06 y en el juego avisaba a los 20 s).
  static const cap = 0.05;

  /// Lo que le quita a la montura montada un golpe de [amount] si su
  /// aguante máximo es [maxHp].
  static double taken(double amount, double maxHp) =>
      math.min(amount * share, maxHp * cap);

  /// Con menos de esto (fracción del aguante) avisa que se cansa.
  static const warnAt = 0.3;

  /// Si el aviso tiene que salir: bajó de [warnAt] y no había avisado.
  static bool warn(double fraction, {required bool warned}) =>
      !warned && fraction <= warnAt;

  /// Vuelve a avisar solo si se repuso por encima de esto.
  static const rearmAt = 0.5;

  /// A cuánto del borde de la montura aparece la salvaje de práctica
  /// montado (u, `F6`): del borde, no del jinete.
  static double practiceGap(double size) => 0.6 * size + 6;

  /// Lo mismo en el ave: fuera de la punta del ala ([wingspan] u de
  /// envergadura), 6 u más allá.
  static double birdGap(double wingspan) => wingspan / 2 + 6;
}
