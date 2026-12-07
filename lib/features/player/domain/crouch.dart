import 'dart:math' as math;

/// Agacharse con la C (`primera_persona.md` §10): más bajo, más lento y
/// escondido en el pasto alto y los arbustos. Mantener la C agacha; al
/// soltarla se levanta (si va montado, nadando o en el aire, no se
/// agacha). Todo con un resorte, sin saltos. Dart puro.
class Crouch {
  /// 0 de pie … 1 agachado del todo (con resorte).
  double amount = 0;

  /// Cuánto baja: los ojos quedan a este factor de su altura de pie.
  static const eyeFactor = 0.58;

  /// Rapidez agachado: este factor de la de caminar (correr no suma).
  static const speedFactor = 0.45;

  /// Cuánto tarda en bajar o subir (s, constante del resorte).
  static const _rate = 12.0;

  /// Desde cuánto [amount] cuenta como agachado para las criaturas.
  static const threshold = 0.6;

  /// Avanza [dt]. [held]: la C apretada; [allowed]: a pie, en el suelo y
  /// fuera del agua.
  void step(double dt, {required bool held, required bool allowed}) {
    if (dt <= 0) return;
    final target = held && allowed ? 1.0 : 0.0;
    amount += (target - amount) * (1 - math.exp(-_rate * dt));
    if ((amount - target).abs() < 1e-4) amount = target;
  }

  /// Agachado para las criaturas (oído y escondite).
  bool get crouched => amount >= threshold;

  /// Multiplica la altura de los ojos sobre los pies.
  double get eyeScale => 1 - (1 - eyeFactor) * amount;

  /// Multiplica el largo de la entrada de caminar. Con [boost] (Mayús)
  /// agachado no corre: compensa para quedar en [speedFactor] de caminar.
  double walkScale({
    required bool boost,
    required double walkSpeed,
    required double runSpeed,
  }) {
    final crouched = speedFactor * (boost ? walkSpeed / runSpeed : 1);
    return 1 + (crouched - 1) * amount;
  }

  /// Escondido (`criaturas.md` §5.2.1): agachado dentro de algo que te
  /// tapa. [coverHeight]: alto de lo que te rodea (pasto alto, arbusto;
  /// 0 si nada); [eyeAboveFeet]: alto de tus ojos agachado. Tapa si la
  /// cubierta llega al 80 % de tus ojos.
  static bool hidden({
    required bool crouched,
    required double coverHeight,
    required double eyeAboveFeet,
  }) =>
      crouched && coverHeight > 0 && coverHeight >= eyeAboveFeet * 0.8;
}
