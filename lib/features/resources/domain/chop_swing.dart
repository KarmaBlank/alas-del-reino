import 'dart:math' as math;

/// Una pose del tajo (`primera_persona.md` §5.1). Ángulos en radianes.
class ChopPose {
  /// Barrido del hacha alrededor de la vertical del cuerpo: + atrás a la
  /// derecha, 0 al frente, − a la izquierda.
  double sweep = 0;

  /// Cuánto sube el brazo hasta quedar horizontal (0 abajo, 1 horizontal).
  double raise = 0;

  /// Giro del torso (+ a la derecha), acompaña al barrido.
  double twist = 0;
}

/// El tajo horizontal del hacha, de derecha a izquierda a la cintura:
/// carga, tajo con impacto a [impactAt] y rebote si pegó. Las mismas
/// curvas mueven el brazo del viajero (3.ª persona) y las manos de la
/// vista (1.ª). Dart puro, todo fórmula.
abstract final class ChopSwing {
  static const duration = 0.65, impactAt = 0.33;
  static const _loadEnd = 0.25, _slashEnd = 0.35;

  /// Mientras la hoja corta (`recursos.md` §5.14): del fin de la carga al
  /// fin del tajo que sigue de largo. Solo ahí puede tocar algo.
  static const cutFrom = _loadEnd, cutTo = _slashEnd;

  /// Cuánto queda el filo clavado en lo que tocó (s, `recursos.md` §5.18).
  static const stuck = 0.05;

  /// Hacia atrás a la derecha en la carga (70°).
  static const back = 70 * math.pi / 180;

  /// La guardia: el hacha un poco a la derecha, al frente.
  static const guard = 0.25;

  /// El tajo que sigue de largo (fallar) termina aquí, a la izquierda.
  /// Elegido para que el barrido pase por 0 justo en el impacto.
  static final double _end = back - back / _ease3((impactAt - _loadEnd) /
      (_slashEnd - _loadEnd));

  static double _ease3(double u) => u * u * u;
  static double _smooth(double u) {
    final x = u.clamp(0.0, 1.0);
    return x * x * (3 - 2 * x);
  }

  /// El barrido a los [t] s si no pega nada (la hoja que corta).
  static double sweepAt(double t) {
    final p = ChopPose();
    pose(t, false, p);
    return p.sweep;
  }

  /// La pose a los [t] s del golpe; [hit]: pegó (rebota) o falló (sigue
  /// el barrido). [hitAt]: cuándo tocó la hoja (`recursos.md` §5.14; se
  /// queda donde tocó y rebota desde ahí). Fuera de 0..[duration], la
  /// guardia.
  static void pose(double t, bool hit, ChopPose out, {double hitAt = impactAt}) {
    double sweep;
    if (t <= 0 || t >= duration) {
      sweep = guard;
    } else if (t < _loadEnd) {
      sweep = guard + (back - guard) * _smooth(t / _loadEnd);
    } else if (hit && t >= hitAt) {
      // Se clava donde tocó y rebota un 15 % hacia atrás antes de volver
      // a la guardia.
      final at = sweepAt(hitAt.clamp(_loadEnd, _slashEnd).toDouble());
      // El filo queda clavado [stuck] s antes de rebotar (§5.18.3).
      final from = math.min(hitAt + stuck, duration - 0.05);
      final k = math.max(0.0, (t - from) / (duration - from));
      final s = _smooth(k);
      sweep = at * (1 - s) +
          guard * s +
          0.15 * back * math.sin(math.pi * k) * (1 - k);
    } else if (t < _slashEnd) {
      final u = (t - _loadEnd) / (_slashEnd - _loadEnd);
      sweep = back + (_end - back) * _ease3(u);
    } else {
      // Falló: del final del barrido vuelve a la guardia.
      final k = (t - _slashEnd) / (duration - _slashEnd);
      sweep = _end + (guard - _end) * _smooth(k);
    }
    // El brazo sube a horizontal en la carga y baja al terminar.
    final raise = t <= 0 || t >= duration
        ? 0.0
        : _smooth(t / 0.2) * (1 - _smooth((t - 0.45) / 0.2));
    out
      ..sweep = sweep
      ..raise = raise
      ..twist = (sweep - guard) * 0.43 * raise;
  }
}
