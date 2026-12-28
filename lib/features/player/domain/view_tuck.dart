import 'package:vector_math/vector_math.dart';

/// Cuánto se encoge hacia los ojos la vista de 1.ª persona (manos y lo que
/// llevan) para no entrar en el mundo (`combate.md` §18.27). Dart puro.
///
/// Encoger todo alrededor del ojo por un mismo factor no cambia nada en
/// pantalla (cada punto se mueve por su propio rayo): solo lo acerca. Así
/// la mano queda siempre delante del suelo, las paredes y las piedras sin
/// una pasada aparte, y se ve igual que sin encoger.
abstract final class ViewTuck {
  /// Lo más que se encoge: el puño (a ~0,3 u) queda lejos del plano
  /// cercano ajustado (0,035 u).
  static const minimum = 0.2;

  /// Pasos de la búsqueda (precisión ~0,3 %).
  static const steps = 8;

  /// El factor (de [minimum] a 1) para que ningún punto de [points] (en el
  /// mundo, sin encoger) quede dentro de algo sólido ([solid]) al
  /// encogerlo hacia [eye]. 1 si nada toca.
  ///
  /// [ground], si viene, da el alto del suelo bajo un punto como un número
  /// (cuánto está el punto por encima; negativo: enterrado) y se pide una
  /// sola vez por punto y una para el ojo: entre los dos el suelo va
  /// derecho. La búsqueda lee esos números en vez de volver a calcular la
  /// montaña en cada paso (`rendimiento.md` §10.8).
  static double solve(
    Vector3 eye,
    List<Vector3> points,
    bool Function(Vector3 p) solid, {
    double Function(Vector3 p)? ground,
  }) {
    final p = Vector3.zero();
    final atEye = ground?.call(eye) ?? 0;
    final above = [if (ground != null) for (final q in points) ground(q)];
    bool clear(double s) {
      for (var i = 0; i < above.length; i++) {
        if (atEye + (above[i] - atEye) * s < 0) return false;
      }
      for (final q in points) {
        p
          ..setFrom(q)
          ..sub(eye)
          ..scale(s)
          ..add(eye);
        if (solid(p)) return false;
      }
      return true;
    }

    if (clear(1)) return 1;
    if (!clear(minimum)) return minimum;
    var lo = minimum, hi = 1.0;
    for (var i = 0; i < steps; i++) {
      final mid = (lo + hi) / 2;
      if (clear(mid)) {
        lo = mid;
      } else {
        hi = mid;
      }
    }
    return lo;
  }
}
